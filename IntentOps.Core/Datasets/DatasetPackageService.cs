using System.IO.Compression;
using System.Text.Encodings.Web;
using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;

namespace IntentOps.Core.Datasets;

public sealed class DatasetPackageService
{
    private const string ManifestEntryName = "dataset-package.manifest.json";
    private const string DatasetEntryName = "dataset.json";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IAppPathProvider paths;
    private readonly DatasetIdGenerator idGenerator;
    private readonly IntentDatasetJsonExporter jsonExporter;
    private readonly IntentDatasetJsonlExporter jsonlExporter;
    private readonly IntentDatasetCsvExporter csvExporter;

    public DatasetPackageService(
        IAppPathProvider paths,
        DatasetIdGenerator idGenerator,
        IntentDatasetJsonExporter jsonExporter,
        IntentDatasetJsonlExporter jsonlExporter,
        IntentDatasetCsvExporter csvExporter)
    {
        this.paths = paths;
        this.idGenerator = idGenerator;
        this.jsonExporter = jsonExporter;
        this.jsonlExporter = jsonlExporter;
        this.csvExporter = csvExporter;
    }

    public async Task<DatasetPackageExportResult> ExportAsync(IntentDataset dataset, string packagePath, CancellationToken ct)
    {
        if (File.Exists(packagePath))
        {
            File.Delete(packagePath);
        }

        DatasetPackageManifest manifest = new()
        {
            Format = SchemaFormats.DatasetPackage,
            Version = SchemaFormats.DatasetPackageVersion,
            DatasetId = dataset.DatasetId,
            DatasetFileName = DatasetEntryName,
            DisplayName = dataset.DisplayName,
            Notes = dataset.Notes,
            BusinessProfileId = dataset.BusinessProfileId,
            Language = dataset.Language,
            ExportedAt = DateTimeOffset.UtcNow,
            SampleCount = dataset.Samples.Count,
            IntentCount = dataset.Samples.Select(sample => sample.Intent).Distinct(StringComparer.Ordinal).Count()
        };

        using ZipArchive archive = ZipFile.Open(packagePath, ZipArchiveMode.Create);

        ZipArchiveEntry manifestEntry = archive.CreateEntry(ManifestEntryName, CompressionLevel.Optimal);
        await using (Stream stream = manifestEntry.Open())
        {
            await JsonSerializer.SerializeAsync(stream, manifest, JsonOptions, ct);
        }

        ZipArchiveEntry datasetEntry = archive.CreateEntry(DatasetEntryName, CompressionLevel.Optimal);
        await using (Stream stream = datasetEntry.Open())
        {
            await JsonSerializer.SerializeAsync(stream, dataset, JsonOptions, ct);
        }

        return new DatasetPackageExportResult
        {
            PackagePath = packagePath,
            DatasetId = dataset.DatasetId
        };
    }

    public async Task<DatasetPackageImportResult> ImportAsync(string projectId, string packagePath, CancellationToken ct)
    {
        if (!File.Exists(packagePath))
        {
            throw new InvalidOperationException("Dataset package was not found.");
        }

        using ZipArchive archive = ZipFile.OpenRead(packagePath);

        ZipArchiveEntry manifestEntry = archive.GetEntry(ManifestEntryName)
            ?? throw new InvalidOperationException("Dataset package manifest was not found.");

        DatasetPackageManifest? manifest;
        await using (Stream manifestStream = manifestEntry.Open())
        {
            manifest = await JsonSerializer.DeserializeAsync<DatasetPackageManifest>(manifestStream, JsonOptions, ct);
        }

        if (manifest is null || manifest.Format != SchemaFormats.DatasetPackage)
        {
            throw new InvalidOperationException("Invalid dataset package manifest.");
        }

        if (manifest.Version != SchemaFormats.DatasetPackageVersion)
        {
            throw new InvalidOperationException("Unsupported dataset package version.");
        }

        string datasetEntryName = string.IsNullOrWhiteSpace(manifest.DatasetFileName)
            ? DatasetEntryName
            : manifest.DatasetFileName;

        ZipArchiveEntry datasetEntry = archive.GetEntry(datasetEntryName)
            ?? throw new InvalidOperationException("Dataset file was not found inside the package.");

        IntentDataset? imported;
        await using (Stream datasetStream = datasetEntry.Open())
        {
            imported = await JsonSerializer.DeserializeAsync<IntentDataset>(datasetStream, JsonOptions, ct);
        }

        if (imported is null || imported.Format != SchemaFormats.IntentDataset)
        {
            throw new InvalidOperationException("Invalid dataset file inside the package.");
        }

        if (imported.Version != SchemaFormats.IntentDatasetVersion)
        {
            throw new InvalidOperationException("Unsupported dataset version.");
        }

        string originalDatasetId = imported.DatasetId;
        string targetDirectory = paths.GetProjectDatasetsDirectory(projectId);
        Directory.CreateDirectory(targetDirectory);

        string? duplicateDatasetId = await FindDuplicateDatasetIdAsync(targetDirectory, imported, ct);
        if (duplicateDatasetId is not null)
        {
            throw new DuplicateDatasetPackageException(duplicateDatasetId);
        }

        string finalDatasetId = ResolveDatasetId(targetDirectory, imported);
        bool wasRenamed = !string.Equals(originalDatasetId, finalDatasetId, StringComparison.Ordinal);

        IntentDataset finalDataset = new()
        {
            Format = imported.Format,
            Version = imported.Version,
            BusinessProfileId = imported.BusinessProfileId,
            DatasetId = finalDatasetId,
            DisplayName = imported.DisplayName,
            CreatedAt = imported.CreatedAt == default ? DateTimeOffset.UtcNow : imported.CreatedAt,
            Notes = imported.Notes,
            Language = imported.Language,
            Samples = imported.Samples
        };

        string jsonPath = await jsonExporter.ExportAsync(finalDataset, targetDirectory, ct);
        string jsonlPath = await jsonlExporter.ExportAsync(finalDataset, targetDirectory, ct);
        string csvPath = await csvExporter.ExportAsync(finalDataset, targetDirectory, ct);

        return new DatasetPackageImportResult
        {
            Dataset = finalDataset,
            JsonPath = jsonPath,
            JsonlPath = jsonlPath,
            CsvPath = csvPath,
            WasRenamed = wasRenamed,
            OriginalDatasetId = wasRenamed ? originalDatasetId : null
        };
    }

    private string ResolveDatasetId(string targetDirectory, IntentDataset dataset)
    {
        if (!DatasetFileExists(targetDirectory, dataset.DatasetId))
        {
            return dataset.DatasetId;
        }

        string requestedName = string.IsNullOrWhiteSpace(dataset.DisplayName)
            ? dataset.DatasetId
            : dataset.DisplayName;

        return idGenerator.GenerateFromBaseName(targetDirectory, requestedName);
    }

    private static bool DatasetFileExists(string directory, string datasetId)
    {
        return Directory.Exists(directory) && Directory.EnumerateFiles(directory, $"{datasetId}.*").Any();
    }

    private static async Task<string?> FindDuplicateDatasetIdAsync(string directory, IntentDataset imported, CancellationToken ct)
    {
        if (!Directory.Exists(directory))
        {
            return null;
        }

        string importedFingerprint = DatasetContentFingerprint.Compute(imported);

        foreach (string filePath in Directory.EnumerateFiles(directory, "*.json"))
        {
            ct.ThrowIfCancellationRequested();

            IntentDataset? existing = await TryLoadDatasetAsync(filePath, ct);
            if (existing is null)
            {
                continue;
            }

            string existingFingerprint = DatasetContentFingerprint.Compute(existing);
            if (string.Equals(existingFingerprint, importedFingerprint, StringComparison.Ordinal))
            {
                return existing.DatasetId;
            }
        }

        return null;
    }

    private static async Task<IntentDataset?> TryLoadDatasetAsync(string filePath, CancellationToken ct)
    {
        try
        {
            await using FileStream stream = File.OpenRead(filePath);
            return await JsonSerializer.DeserializeAsync<IntentDataset>(stream, JsonOptions, ct);
        }
        catch
        {
            return null;
        }
    }
}
