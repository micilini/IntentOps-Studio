using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;

namespace IntentOps.Core.Persistence;

public sealed class ProjectBackupService
{
    private const string ManifestEntryName = "project-backup.manifest.json";
    private const string ProjectRootEntryName = "project";
    private const string ProjectFileName = "project.json";
    private const string DateTimeRoundTripFormat = "O";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IAppPathProvider paths;
    private readonly ProjectRepository projectRepository;
    private readonly RecentProjectsRepository recentProjectsRepository;

    public ProjectBackupService(
        IAppPathProvider paths,
        ProjectRepository projectRepository,
        RecentProjectsRepository recentProjectsRepository)
    {
        this.paths = paths;
        this.projectRepository = projectRepository;
        this.recentProjectsRepository = recentProjectsRepository;
    }

    public async Task<ProjectBackupExportResult> ExportAsync(string projectId, string backupPath, CancellationToken ct)
    {
        ProjectMetadata metadata = await projectRepository.LoadAsync(projectId, ct)
            ?? throw new InvalidOperationException("Project metadata was not found.");

        string projectDirectory = paths.GetProjectDirectory(projectId);
        if (!Directory.Exists(projectDirectory))
        {
            throw new InvalidOperationException("Project folder was not found.");
        }

        if (File.Exists(backupPath))
        {
            File.Delete(backupPath);
        }

        ProjectBackupManifest manifest = new()
        {
            Format = SchemaFormats.ProjectBackup,
            Version = SchemaFormats.ProjectBackupVersion,
            ProjectId = metadata.Id,
            ProjectName = metadata.Name,
            Description = metadata.Description,
            Language = metadata.Language,
            Industry = metadata.Industry,
            ExportedAt = DateTimeOffset.UtcNow,
            ProjectRootEntry = ProjectRootEntryName,
            ProjectFileEntry = $"{ProjectRootEntryName}/{ProjectFileName}"
        };

        using ZipArchive archive = ZipFile.Open(backupPath, ZipArchiveMode.Create);

        ZipArchiveEntry manifestEntry = archive.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);
        await using (Stream manifestStream = manifestEntry.Open())
        {
            await JsonSerializer.SerializeAsync(manifestStream, manifest, JsonOptions, ct);
        }

        foreach (string filePath in Directory.EnumerateFiles(projectDirectory, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();

            string relativePath = Path.GetRelativePath(projectDirectory, filePath).Replace('\\', '/');
            string entryName = $"{ProjectRootEntryName}/{relativePath}";
            AddFile(archive, filePath, entryName, ct);
        }

        return new ProjectBackupExportResult
        {
            BackupPath = backupPath,
            ProjectId = metadata.Id,
            ProjectName = metadata.Name
        };
    }

    public async Task<ProjectBackupRestoreResult> RestoreAsync(string backupPath, CancellationToken ct)
    {
        if (!File.Exists(backupPath))
        {
            throw new InvalidOperationException("Project backup was not found.");
        }

        paths.EnsureDirectories();

        string tempDirectory = Path.Combine(Path.GetTempPath(), $"intentops-restore-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDirectory);

        try
        {
            using ZipArchive archive = ZipFile.OpenRead(backupPath);
            ProjectBackupManifest manifest = await ReadManifestAsync(archive, ct);
            ValidateManifest(manifest);

            ExtractProjectEntriesSafely(archive, tempDirectory, manifest.ProjectRootEntry, ct);

            string extractedProjectDirectory = Path.Combine(tempDirectory, manifest.ProjectRootEntry);
            string extractedProjectFile = Path.Combine(extractedProjectDirectory, ProjectFileName);

            if (!File.Exists(extractedProjectFile))
            {
                throw new InvalidOperationException("Project metadata was not found inside the backup.");
            }

            ProjectMetadata? importedMetadata = await LoadMetadataAsync(extractedProjectFile, ct);
            if (importedMetadata is null)
            {
                throw new InvalidOperationException("Project metadata inside the backup is invalid.");
            }

            string originalProjectId = importedMetadata.Id;
            string targetProjectId = GetAvailableProjectId(importedMetadata.Id);
            bool wasRenamed = !string.Equals(originalProjectId, targetProjectId, StringComparison.OrdinalIgnoreCase);

            string targetDirectory = paths.GetProjectDirectory(targetProjectId);
            Directory.CreateDirectory(targetDirectory);

            CopyDirectory(extractedProjectDirectory, targetDirectory, ct);

            string timestamp = DateTimeOffset.UtcNow.ToString(DateTimeRoundTripFormat, CultureInfo.InvariantCulture);
            ProjectMetadata restoredMetadata = new()
            {
                Id = targetProjectId,
                Name = importedMetadata.Name,
                Description = importedMetadata.Description,
                Language = importedMetadata.Language,
                Industry = importedMetadata.Industry,
                CreatedAt = importedMetadata.CreatedAt,
                LastOpenedAt = timestamp,
                Security = CloneSecurityMetadata(importedMetadata.Security)
            };

            await projectRepository.SaveAsync(restoredMetadata, ct);
            await recentProjectsRepository.AddAsync(new RecentProject
            {
                ProjectId = restoredMetadata.Id,
                Name = restoredMetadata.Name,
                Path = targetDirectory,
                LastOpenedAt = restoredMetadata.LastOpenedAt,
                Industry = restoredMetadata.Industry,
                Language = restoredMetadata.Language
            }, ct);

            return new ProjectBackupRestoreResult
            {
                Project = restoredMetadata,
                ProjectDirectory = targetDirectory,
                WasRenamed = wasRenamed,
                OriginalProjectId = wasRenamed ? originalProjectId : null
            };
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, true);
            }
        }
    }

    public async Task<ProjectBackupRestoreResult> RestoreIntoProjectAsync(string currentProjectId, string backupPath, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(currentProjectId))
        {
            throw new InvalidOperationException("Open a project before restoring a backup.");
        }

        if (!File.Exists(backupPath))
        {
            throw new InvalidOperationException("Project backup was not found.");
        }

        string tempDirectory = Path.Combine(Path.GetTempPath(), $"intentops-restore-{Guid.NewGuid():N}");
        string rollbackDirectory = Path.Combine(Path.GetTempPath(), $"intentops-rollback-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDirectory);

        try
        {
            using ZipArchive archive = ZipFile.OpenRead(backupPath);
            ProjectBackupManifest manifest = await ReadManifestAsync(archive, ct);
            ValidateManifest(manifest);

            ExtractProjectEntriesSafely(archive, tempDirectory, manifest.ProjectRootEntry, ct);

            string extractedProjectDirectory = Path.Combine(tempDirectory, manifest.ProjectRootEntry);
            string extractedProjectFile = Path.Combine(extractedProjectDirectory, ProjectFileName);

            if (!File.Exists(extractedProjectFile))
            {
                throw new InvalidOperationException("Project metadata was not found inside the backup.");
            }

            ProjectMetadata? importedMetadata = await LoadMetadataAsync(extractedProjectFile, ct);
            if (importedMetadata is null)
            {
                throw new InvalidOperationException("Project metadata inside the backup is invalid.");
            }

            if (!string.Equals(manifest.ProjectId, currentProjectId, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(importedMetadata.Id, currentProjectId, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"This backup belongs to project \"{importedMetadata.Id}\" and cannot be restored into the current project \"{currentProjectId}\".");
            }

            string targetDirectory = paths.GetProjectDirectory(currentProjectId);
            if (!Directory.Exists(targetDirectory))
            {
                throw new InvalidOperationException("Current project folder was not found.");
            }

            CopyDirectory(targetDirectory, rollbackDirectory, ct);

            try
            {
                ReplaceDirectoryContents(extractedProjectDirectory, targetDirectory, ct);
            }
            catch
            {
                ReplaceDirectoryContents(rollbackDirectory, targetDirectory, ct);
                throw;
            }

            string timestamp = DateTimeOffset.UtcNow.ToString(DateTimeRoundTripFormat, CultureInfo.InvariantCulture);
            ProjectMetadata restoredMetadata = new()
            {
                Id = currentProjectId,
                Name = importedMetadata.Name,
                Description = importedMetadata.Description,
                Language = importedMetadata.Language,
                Industry = importedMetadata.Industry,
                CreatedAt = importedMetadata.CreatedAt,
                LastOpenedAt = timestamp,
                Security = CloneSecurityMetadata(importedMetadata.Security)
            };

            await projectRepository.SaveAsync(restoredMetadata, ct);
            await recentProjectsRepository.AddAsync(new RecentProject
            {
                ProjectId = restoredMetadata.Id,
                Name = restoredMetadata.Name,
                Path = targetDirectory,
                LastOpenedAt = restoredMetadata.LastOpenedAt,
                Industry = restoredMetadata.Industry,
                Language = restoredMetadata.Language
            }, ct);

            return new ProjectBackupRestoreResult
            {
                Project = restoredMetadata,
                ProjectDirectory = targetDirectory,
                WasRenamed = false,
                OriginalProjectId = null
            };
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, true);
            }

            if (Directory.Exists(rollbackDirectory))
            {
                Directory.Delete(rollbackDirectory, true);
            }
        }
    }

    private static void AddFile(ZipArchive archive, string sourcePath, string entryName, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        ZipArchiveEntry entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
        using FileStream source = new(sourcePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using Stream target = entry.Open();
        source.CopyTo(target);
    }

    private static async Task<ProjectBackupManifest> ReadManifestAsync(ZipArchive archive, CancellationToken ct)
    {
        ZipArchiveEntry manifestEntry = archive.GetEntry(ManifestEntryName)
            ?? throw new InvalidOperationException("Project backup manifest was not found.");

        await using Stream stream = manifestEntry.Open();
        ProjectBackupManifest? manifest = await JsonSerializer.DeserializeAsync<ProjectBackupManifest>(stream, JsonOptions, ct);

        return manifest ?? throw new InvalidOperationException("Project backup manifest is invalid.");
    }

    private static void ValidateManifest(ProjectBackupManifest manifest)
    {
        if (manifest.Format != SchemaFormats.ProjectBackup)
        {
            throw new InvalidOperationException("Invalid project backup manifest.");
        }

        if (manifest.Version != SchemaFormats.ProjectBackupVersion)
        {
            throw new InvalidOperationException("Unsupported project backup version.");
        }
    }

    private static async Task<ProjectMetadata?> LoadMetadataAsync(string filePath, CancellationToken ct)
    {
        string json = await File.ReadAllTextAsync(filePath, ct);
        return JsonSerializer.Deserialize<ProjectMetadata>(json, JsonOptions);
    }

    private static ProjectSecurityMetadata CloneSecurityMetadata(ProjectSecurityMetadata? security)
    {
        if (security is null)
        {
            return new ProjectSecurityMetadata
            {
                Mode = ProjectDatabaseEncryptionService.PlainMode,
                Version = "1"
            };
        }

        return new ProjectSecurityMetadata
        {
            Mode = security.Mode,
            Version = security.Version,
            Kdf = security.Kdf,
            KdfIterations = security.KdfIterations,
            SaltBase64 = security.SaltBase64
        };
    }

    private static void ExtractProjectEntriesSafely(ZipArchive archive, string tempDirectory, string projectRootEntry, CancellationToken ct)
    {
        string normalizedRoot = projectRootEntry.Trim('/').Replace('\\', '/');
        string fullTempPath = Path.GetFullPath(tempDirectory);

        foreach (ZipArchiveEntry entry in archive.Entries)
        {
            ct.ThrowIfCancellationRequested();

            string entryName = entry.FullName.Replace('\\', '/');
            if (!entryName.StartsWith($"{normalizedRoot}/", StringComparison.Ordinal))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.Name))
            {
                continue;
            }

            string relativeName = entryName[(normalizedRoot.Length + 1)..];
            string targetPath = Path.GetFullPath(Path.Combine(tempDirectory, normalizedRoot, relativeName));

            if (!targetPath.StartsWith(fullTempPath, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Project backup contains an invalid file path.");
            }

            string? targetDirectory = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrWhiteSpace(targetDirectory))
            {
                Directory.CreateDirectory(targetDirectory);
            }

            entry.ExtractToFile(targetPath, true);
        }
    }

    private static void CopyDirectory(string sourceDirectory, string targetDirectory, CancellationToken ct)
    {
        Directory.CreateDirectory(targetDirectory);

        foreach (string directory in Directory.EnumerateDirectories(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();

            string relative = Path.GetRelativePath(sourceDirectory, directory);
            Directory.CreateDirectory(Path.Combine(targetDirectory, relative));
        }

        foreach (string file in Directory.EnumerateFiles(sourceDirectory, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();

            string relative = Path.GetRelativePath(sourceDirectory, file);
            string targetPath = Path.Combine(targetDirectory, relative);
            string? targetParent = Path.GetDirectoryName(targetPath);

            if (!string.IsNullOrWhiteSpace(targetParent))
            {
                Directory.CreateDirectory(targetParent);
            }

            File.Copy(file, targetPath, true);
        }
    }

    private static void ReplaceDirectoryContents(string sourceDirectory, string targetDirectory, CancellationToken ct)
    {
        Directory.CreateDirectory(targetDirectory);

        foreach (string file in Directory.EnumerateFiles(targetDirectory, "*", SearchOption.AllDirectories))
        {
            ct.ThrowIfCancellationRequested();
            File.Delete(file);
        }

        foreach (string directory in Directory.EnumerateDirectories(targetDirectory, "*", SearchOption.AllDirectories)
                     .OrderByDescending(path => path.Length))
        {
            ct.ThrowIfCancellationRequested();

            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, true);
            }
        }

        CopyDirectory(sourceDirectory, targetDirectory, ct);
    }

    private string GetAvailableProjectId(string requestedProjectId)
    {
        string safeBase = CreateSafeProjectId(requestedProjectId);
        string projectId = safeBase;
        int suffix = 2;

        while (Directory.Exists(paths.GetProjectDirectory(projectId)))
        {
            projectId = $"{safeBase}-{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }

        return projectId;
    }

    private static string CreateSafeProjectId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "project";
        }

        string normalized = value.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder builder = new();
        bool previousWasHyphen = false;

        foreach (char character in normalized)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                previousWasHyphen = false;
                continue;
            }

            if (char.IsWhiteSpace(character) || character == '-' || character == '_')
            {
                if (!previousWasHyphen && builder.Length > 0)
                {
                    builder.Append('-');
                    previousWasHyphen = true;
                }
            }
        }

        string slug = builder.ToString().Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? "project" : slug;
    }
}
