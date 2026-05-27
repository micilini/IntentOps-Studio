using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;

namespace IntentOps.Core.Training;

public sealed class ModelPackageExporter
{
    private const string PackageManifestEntryName = "model-package.manifest.json";
    private const string ModelEntryName = "model.zip";
    private const string ModelManifestEntryName = "model.manifest.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IAppPathProvider paths;
    private readonly ModelIdGenerator modelIdGenerator;

    public ModelPackageExporter(IAppPathProvider paths, ModelIdGenerator modelIdGenerator)
    {
        this.paths = paths;
        this.modelIdGenerator = modelIdGenerator;
    }

    public async Task ExportAsync(ModelHistoryRun run, string targetFilePath, CancellationToken ct)
    {
        if (File.Exists(targetFilePath))
        {
            File.Delete(targetFilePath);
        }

        ModelPackageManifest packageManifest = new()
        {
            Format = SchemaFormats.ModelPackage,
            Version = SchemaFormats.ModelPackageVersion,
            ModelId = run.ModelId,
            ModelFileName = ModelEntryName,
            ManifestFileName = ModelManifestEntryName,
            ModelFamilyId = run.ModelFamilyId,
            ModelFamilyName = run.ModelFamilyName,
            DatasetId = run.DatasetId,
            DatasetDisplayName = run.DatasetDisplayName,
            BusinessProfileId = run.Manifest.BusinessProfileId,
            ModelSha256 = await PackageHash.ComputeSha256Async(run.ModelPath, ct),
            ManifestSha256 = await PackageHash.ComputeSha256Async(run.ManifestPath, ct),
            ExportedAt = DateTimeOffset.UtcNow
        };

        using ZipArchive archive = ZipFile.Open(targetFilePath, ZipArchiveMode.Create);

        ZipArchiveEntry packageManifestEntry = archive.CreateEntry(PackageManifestEntryName, CompressionLevel.Optimal);
        await using (Stream stream = packageManifestEntry.Open())
        {
            await JsonSerializer.SerializeAsync(stream, packageManifest, JsonOptions, ct);
        }

        AddFile(archive, run.ModelPath, ModelEntryName, ct);
        AddFile(archive, run.ManifestPath, ModelManifestEntryName, ct);
    }

    public async Task<ModelPackageImportResult> ImportAsync(string projectId, string packagePath, CancellationToken ct)
    {
        if (!File.Exists(packagePath))
        {
            throw new InvalidOperationException("Model package was not found.");
        }

        using ZipArchive archive = ZipFile.OpenRead(packagePath);

        ModelPackageManifest? packageManifest = await TryLoadPackageManifestAsync(archive, ct);
        ZipArchiveEntry manifestEntry = ResolveManifestEntry(archive, packageManifest);
        ZipArchiveEntry modelEntry = ResolveModelEntry(archive, packageManifest);
        await ValidatePackageIntegrityAsync(packageManifest, modelEntry, manifestEntry, ct);

        string importedModelSha256 = !string.IsNullOrWhiteSpace(packageManifest?.ModelSha256)
            ? packageManifest.ModelSha256
            : await PackageHash.ComputeSha256Async(modelEntry, ct);

        ModelManifest? importedManifest;
        await using (Stream manifestStream = manifestEntry.Open())
        {
            importedManifest = await JsonSerializer.DeserializeAsync<ModelManifest>(manifestStream, JsonOptions, ct);
        }

        if (importedManifest is null || importedManifest.Format != SchemaFormats.ModelManifest)
        {
            throw new InvalidOperationException("Invalid model manifest inside the package.");
        }

        if (importedManifest.Version != SchemaFormats.ModelManifestVersion)
        {
            throw new InvalidOperationException("Unsupported model manifest version.");
        }

        string modelsDirectory = paths.GetProjectModelsDirectory(projectId);
        Directory.CreateDirectory(modelsDirectory);

        string? duplicateModelId = await FindDuplicateModelIdAsync(modelsDirectory, importedManifest, importedModelSha256, ct);
        if (duplicateModelId is not null)
        {
            throw new DuplicateModelPackageException(duplicateModelId);
        }

        string originalModelId = importedManifest.ModelId;
        string familyId = string.IsNullOrWhiteSpace(importedManifest.ModelFamilyId)
            ? InferFamilyId(importedManifest.ModelId)
            : importedManifest.ModelFamilyId;

        string finalModelId = ResolveModelId(modelsDirectory, importedManifest.ModelId, familyId);
        bool wasRenamed = !string.Equals(originalModelId, finalModelId, StringComparison.Ordinal);

        ModelManifest finalManifest = new()
        {
            Format = importedManifest.Format,
            Version = importedManifest.Version,
            ModelId = finalModelId,
            ModelFamilyId = familyId,
            ModelFamilyName = string.IsNullOrWhiteSpace(importedManifest.ModelFamilyName) ? familyId : importedManifest.ModelFamilyName,
            DisplayName = string.IsNullOrWhiteSpace(importedManifest.DisplayName) ? importedManifest.ModelFamilyName : importedManifest.DisplayName,
            ModelType = importedManifest.ModelType,
            BusinessProfileId = importedManifest.BusinessProfileId,
            DatasetId = importedManifest.DatasetId,
            DatasetDisplayName = importedManifest.DatasetDisplayName,
            Notes = importedManifest.Notes,
            CreatedAt = importedManifest.CreatedAt == default ? DateTimeOffset.UtcNow : importedManifest.CreatedAt,
            Metrics = importedManifest.Metrics,
            Intents = importedManifest.Intents
        };

        string targetModelPath = Path.Combine(modelsDirectory, $"{finalModelId}.zip");
        string targetManifestPath = Path.Combine(modelsDirectory, $"{finalModelId}.manifest.json");

        await using (Stream modelStream = modelEntry.Open())
        await using (FileStream targetStream = File.Create(targetModelPath))
        {
            await modelStream.CopyToAsync(targetStream, ct);
        }

        await using (FileStream targetManifestStream = File.Create(targetManifestPath))
        {
            await JsonSerializer.SerializeAsync(targetManifestStream, finalManifest, JsonOptions, ct);
        }

        bool datasetExists = DatasetExists(projectId, finalManifest.DatasetId);

        return new ModelPackageImportResult
        {
            Manifest = finalManifest,
            ModelPath = targetModelPath,
            ManifestPath = targetManifestPath,
            WasRenamed = wasRenamed,
            OriginalModelId = wasRenamed ? originalModelId : null,
            DatasetExists = datasetExists
        };
    }

    private static void AddFile(ZipArchive archive, string sourcePath, string entryName, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (!File.Exists(sourcePath))
        {
            throw new FileNotFoundException("Model package file was not found.", sourcePath);
        }

        archive.CreateEntryFromFile(sourcePath, entryName, CompressionLevel.Optimal);
    }

    private static async Task<ModelPackageManifest?> TryLoadPackageManifestAsync(ZipArchive archive, CancellationToken ct)
    {
        ZipArchiveEntry? entry = archive.GetEntry(PackageManifestEntryName);
        if (entry is null)
        {
            return null;
        }

        await using Stream stream = entry.Open();
        ModelPackageManifest? manifest = await JsonSerializer.DeserializeAsync<ModelPackageManifest>(stream, JsonOptions, ct);

        if (manifest is null || manifest.Format != SchemaFormats.ModelPackage)
        {
            throw new InvalidOperationException("Invalid model package manifest.");
        }

        if (manifest.Version != SchemaFormats.ModelPackageVersion)
        {
            throw new InvalidOperationException("Unsupported model package version.");
        }

        return manifest;
    }

    private static ZipArchiveEntry ResolveManifestEntry(ZipArchive archive, ModelPackageManifest? packageManifest)
    {
        if (packageManifest is not null)
        {
            return archive.GetEntry(packageManifest.ManifestFileName)
                ?? throw new InvalidOperationException("Model manifest was not found inside the package.");
        }

        return archive.Entries.FirstOrDefault(entry => entry.FullName.EndsWith(".manifest.json", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("Model manifest was not found inside the package.");
    }

    private static ZipArchiveEntry ResolveModelEntry(ZipArchive archive, ModelPackageManifest? packageManifest)
    {
        if (packageManifest is not null)
        {
            return archive.GetEntry(packageManifest.ModelFileName)
                ?? throw new InvalidOperationException("Model file was not found inside the package.");
        }

        return archive.Entries.FirstOrDefault(entry =>
                entry.FullName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                && !entry.FullName.EndsWith(".intentops-model.zip", StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException("Model file was not found inside the package.");
    }

    private static async Task ValidatePackageIntegrityAsync(
        ModelPackageManifest? packageManifest,
        ZipArchiveEntry modelEntry,
        ZipArchiveEntry manifestEntry,
        CancellationToken ct)
    {
        if (packageManifest is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(packageManifest.ModelSha256))
        {
            string modelHash = await PackageHash.ComputeSha256Async(modelEntry, ct);
            if (!string.Equals(modelHash, packageManifest.ModelSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Model package integrity check failed.");
            }
        }

        if (!string.IsNullOrWhiteSpace(packageManifest.ManifestSha256))
        {
            string manifestHash = await PackageHash.ComputeSha256Async(manifestEntry, ct);
            if (!string.Equals(manifestHash, packageManifest.ManifestSha256, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Model package integrity check failed.");
            }
        }
    }

    private string ResolveModelId(string modelsDirectory, string importedModelId, string familyId)
    {
        if (!ModelFileExists(modelsDirectory, importedModelId))
        {
            return importedModelId;
        }

        return modelIdGenerator.Generate(modelsDirectory, familyId);
    }

    private static bool ModelFileExists(string modelsDirectory, string modelId)
    {
        return File.Exists(Path.Combine(modelsDirectory, $"{modelId}.zip"))
            || File.Exists(Path.Combine(modelsDirectory, $"{modelId}.manifest.json"));
    }

    private bool DatasetExists(string projectId, string datasetId)
    {
        string datasetDirectory = paths.GetProjectDatasetsDirectory(projectId);
        return Directory.Exists(datasetDirectory) && Directory.EnumerateFiles(datasetDirectory, $"{datasetId}.*").Any();
    }

    private static async Task<string?> FindDuplicateModelIdAsync(
        string modelsDirectory,
        ModelManifest importedManifest,
        string importedModelSha256,
        CancellationToken ct)
    {
        if (!Directory.Exists(modelsDirectory))
        {
            return null;
        }

        string importedFingerprint = ModelContentFingerprint.Compute(importedManifest, importedModelSha256);

        foreach (string manifestPath in Directory.EnumerateFiles(modelsDirectory, "*.manifest.json"))
        {
            ct.ThrowIfCancellationRequested();

            ModelManifest? existingManifest = await TryLoadModelManifestAsync(manifestPath, ct);
            if (existingManifest is null || string.IsNullOrWhiteSpace(existingManifest.ModelId))
            {
                continue;
            }

            string existingModelPath = Path.Combine(modelsDirectory, $"{existingManifest.ModelId}.zip");
            if (!File.Exists(existingModelPath))
            {
                continue;
            }

            string existingModelSha256 = await PackageHash.ComputeSha256Async(existingModelPath, ct);
            string existingFingerprint = ModelContentFingerprint.Compute(existingManifest, existingModelSha256);

            if (string.Equals(existingFingerprint, importedFingerprint, StringComparison.Ordinal))
            {
                return existingManifest.ModelId;
            }
        }

        return null;
    }

    private static async Task<ModelManifest?> TryLoadModelManifestAsync(string manifestPath, CancellationToken ct)
    {
        try
        {
            await using FileStream stream = File.OpenRead(manifestPath);
            return await JsonSerializer.DeserializeAsync<ModelManifest>(stream, JsonOptions, ct);
        }
        catch
        {
            return null;
        }
    }

    private static string InferFamilyId(string modelId)
    {
        const string marker = "-v";
        int index = modelId.LastIndexOf(marker, StringComparison.Ordinal);
        return index <= 0 ? modelId : modelId[..index];
    }
}
