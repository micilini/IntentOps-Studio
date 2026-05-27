using System.Globalization;
using System.Text;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Persistence;

public sealed class ProjectRepository
{
    private const string ProjectFileName = "project.json";
    private const string DefaultProjectSlug = "project";
    private const string DateTimeRoundTripFormat = "O";
    private const int MinimumProjectNameLength = 3;
    private const int FirstDuplicateSuffix = 2;

    private readonly IAppPathProvider _paths;
    private readonly RecentProjectsRepository _recentProjects;
    private readonly ProjectDatabaseEncryptionService encryptionService;
    private readonly IProjectDatabaseSecretStore secretStore;
    private readonly ProjectDatabaseFactory databaseFactory;

    public ProjectRepository(
        IAppPathProvider paths,
        RecentProjectsRepository recentProjects,
        ProjectDatabaseEncryptionService encryptionService,
        IProjectDatabaseSecretStore secretStore,
        ProjectDatabaseFactory databaseFactory)
    {
        _paths = paths;
        _recentProjects = recentProjects;
        this.encryptionService = encryptionService;
        this.secretStore = secretStore;
        this.databaseFactory = databaseFactory;
    }

    public Task<ProjectMetadata> CreateAsync(
        string name,
        string? description,
        string language,
        string? industry,
        CancellationToken ct)
    {
        return CreateAsync(name, description, language, industry, databasePassword: null, ct);
    }

    public async Task<ProjectMetadata> CreateAsync(
        string name,
        string? description,
        string language,
        string? industry,
        string? databasePassword,
        CancellationToken ct)
    {
        string trimmedName = ValidateProjectName(name);
        _paths.EnsureDirectories();

        string projectId = GetAvailableProjectId(CreateSlug(trimmedName));
        Directory.CreateDirectory(_paths.GetProjectDirectory(projectId));
        Directory.CreateDirectory(_paths.GetProjectImportsDirectory(projectId));
        Directory.CreateDirectory(_paths.GetProjectDatasetsDirectory(projectId));
        Directory.CreateDirectory(_paths.GetProjectModelsDirectory(projectId));
        Directory.CreateDirectory(_paths.GetProjectGapsDirectory(projectId));
        Directory.CreateDirectory(_paths.GetProjectRecommendationsDirectory(projectId));
        Directory.CreateDirectory(_paths.GetProjectReportsDirectory(projectId));

        string timestamp = DateTimeOffset.UtcNow.ToString(DateTimeRoundTripFormat, CultureInfo.InvariantCulture);
        bool encryptDatabase = !string.IsNullOrWhiteSpace(databasePassword);
        ProjectMetadata metadata = new()
        {
            Id = projectId,
            Name = trimmedName,
            Description = description,
            Language = language,
            Industry = industry,
            CreatedAt = timestamp,
            LastOpenedAt = timestamp,
            Security = encryptDatabase
                ? encryptionService.CreateEncryptedMetadata()
                : new ProjectSecurityMetadata { Mode = ProjectDatabaseEncryptionService.PlainMode, Version = "1" }
        };

        if (encryptDatabase)
        {
            string derivedPassword = encryptionService.DeriveDatabasePassword(metadata.Security!, databasePassword!);
            secretStore.SetDatabasePassword(projectId, derivedPassword);
        }

        await SaveAsync(metadata, ct);
        await databaseFactory.Create(projectId).EnsureCreatedAsync(ct);
        await _recentProjects.AddAsync(new RecentProject
        {
            ProjectId = metadata.Id,
            Name = metadata.Name,
            Path = _paths.GetProjectDirectory(metadata.Id),
            LastOpenedAt = metadata.LastOpenedAt,
            Industry = metadata.Industry,
            Language = metadata.Language
        }, ct);

        return metadata;
    }

    public Task<ProjectMetadata?> LoadAsync(
        string projectId,
        CancellationToken ct)
    {
        string metadataPath = GetProjectMetadataPath(projectId);
        return JsonFileStorage.LoadOrDefaultAsync<ProjectMetadata?>(metadataPath, static () => null, ct);
    }

    public Task SaveAsync(
        ProjectMetadata metadata,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(metadata.Id))
        {
            throw new ArgumentException("Project id is required.", nameof(metadata));
        }

        _paths.EnsureDirectories();
        Directory.CreateDirectory(_paths.GetProjectDirectory(metadata.Id));
        return JsonFileStorage.SaveAsync(GetProjectMetadataPath(metadata.Id), metadata, ct);
    }

    public async Task<ProjectMetadata> SynchronizeBusinessProfileSummaryAsync(
        string projectId,
        BusinessProfile profile,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(projectId))
        {
            throw new ArgumentException("Project id is required.", nameof(projectId));
        }

        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(profile.Business);

        ProjectMetadata metadata = await LoadAsync(projectId, ct)
            ?? throw new InvalidOperationException("Project file could not be loaded.");

        metadata.Name = NormalizeRequiredSummaryValue(profile.Business.Name, metadata.Name);
        metadata.Description = NormalizeOptionalSummaryValue(profile.Business.Description);
        metadata.Language = NormalizeRequiredSummaryValue(profile.Business.Language, metadata.Language ?? "pt-BR");
        metadata.Industry = NormalizeOptionalSummaryValue(profile.Business.Industry);

        await SaveAsync(metadata, ct);
        await _recentProjects.AddAsync(new RecentProject
        {
            ProjectId = metadata.Id,
            Name = metadata.Name,
            Path = _paths.GetProjectDirectory(metadata.Id),
            LastOpenedAt = metadata.LastOpenedAt,
            Industry = metadata.Industry,
            Language = metadata.Language
        }, ct);

        return metadata;
    }

    public async Task<IReadOnlyList<ProjectMetadata>> ListAllAsync(
        CancellationToken ct)
    {
        _paths.EnsureDirectories();
        List<ProjectMetadata> projects = new();

        foreach (string directory in Directory.EnumerateDirectories(_paths.ProjectsDirectory))
        {
            ct.ThrowIfCancellationRequested();
            string projectId = Path.GetFileName(directory);
            ProjectMetadata? metadata = await LoadAsync(projectId, ct);
            if (metadata is not null)
            {
                projects.Add(metadata);
            }
        }

        return projects
            .OrderBy(project => TryParseDate(project.LastOpenedAt, out DateTimeOffset _) ? 0 : 1)
            .ThenByDescending(project => TryParseDate(project.LastOpenedAt, out DateTimeOffset parsed) ? parsed : DateTimeOffset.MinValue)
            .ToList();
    }

    public async Task DeleteAsync(
        string projectId,
        CancellationToken ct)
    {
        string projectDirectory = _paths.GetProjectDirectory(projectId);
        if (Directory.Exists(projectDirectory))
        {
            Directory.Delete(projectDirectory, true);
        }

        await _recentProjects.RemoveAsync(projectId, ct);
    }

    private static string ValidateProjectName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Project name is required.", nameof(name));
        }

        string trimmedName = name.Trim();
        if (trimmedName.Length < MinimumProjectNameLength)
        {
            throw new ArgumentException("Project name is too short.", nameof(name));
        }

        return trimmedName;
    }

    private static string NormalizeRequiredSummaryValue(string? value, string fallback)
    {
        string? trimmed = NormalizeOptionalSummaryValue(value);
        return string.IsNullOrWhiteSpace(trimmed) ? fallback : trimmed;
    }

    private static string? NormalizeOptionalSummaryValue(string? value)
    {
        string? trimmed = value?.Trim();
        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private string GetAvailableProjectId(string slug)
    {
        string projectId = slug;
        int suffix = FirstDuplicateSuffix;

        while (Directory.Exists(_paths.GetProjectDirectory(projectId)))
        {
            projectId = $"{slug}-{suffix.ToString(CultureInfo.InvariantCulture)}";
            suffix++;
        }

        return projectId;
    }

    private static string CreateSlug(string value)
    {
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

            if (char.IsWhiteSpace(character) || character == '-')
            {
                if (!previousWasHyphen && builder.Length > 0)
                {
                    builder.Append('-');
                    previousWasHyphen = true;
                }
            }
        }

        string slug = builder.ToString().Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? DefaultProjectSlug : slug;
    }

    private string GetProjectMetadataPath(string projectId)
    {
        return Path.Combine(_paths.GetProjectDirectory(projectId), ProjectFileName);
    }

    private static bool TryParseDate(string value, out DateTimeOffset parsed)
    {
        return DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out parsed);
    }
}
