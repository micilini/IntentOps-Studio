using System.IO.Compression;
using System.Text.Json;
using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using IntentOps.Core.Training;

namespace IntentOps.Core.Tests.Training;

public sealed class ModelPackageExporterTests
{
    [Fact]
    public async Task ExportAsync_writes_sha256_hashes_to_package_manifest()
    {
        using TempDirectoryFixture fixture = new();
        ModelHistoryRun run = await CreateRunAsync(fixture);
        string packagePath = Path.Combine(fixture.RootPath, "export.intentops-model.zip");
        ModelPackageExporter exporter = CreateExporter(fixture);

        await exporter.ExportAsync(run, packagePath, CancellationToken.None);

        using ZipArchive archive = ZipFile.OpenRead(packagePath);
        ZipArchiveEntry manifestEntry = archive.GetEntry("model-package.manifest.json")!;
        await using Stream stream = manifestEntry.Open();
        ModelPackageManifest manifest = (await JsonSerializer.DeserializeAsync<ModelPackageManifest>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
            CancellationToken.None))!;

        manifest.ModelSha256.Should().Be(await PackageHash.ComputeSha256Async(run.ModelPath, CancellationToken.None));
        manifest.ManifestSha256.Should().Be(await PackageHash.ComputeSha256Async(run.ManifestPath, CancellationToken.None));
    }

    [Fact]
    public async Task ImportAsync_accepts_package_when_hashes_match()
    {
        using TempDirectoryFixture fixture = new();
        ModelHistoryRun run = await CreateRunAsync(fixture);
        string packagePath = Path.Combine(fixture.RootPath, "export.intentops-model.zip");
        ModelPackageExporter exporter = CreateExporter(fixture);
        await exporter.ExportAsync(run, packagePath, CancellationToken.None);

        ModelPackageImportResult result = await exporter.ImportAsync("project-a", packagePath, CancellationToken.None);

        result.Manifest.ModelId.Should().Be("model-a");
        File.Exists(result.ModelPath).Should().BeTrue();
        File.Exists(result.ManifestPath).Should().BeTrue();
    }

    [Fact]
    public async Task ImportAsync_rejects_package_when_model_hash_does_not_match()
    {
        using TempDirectoryFixture fixture = new();
        ModelHistoryRun run = await CreateRunAsync(fixture);
        string packagePath = Path.Combine(fixture.RootPath, "export.intentops-model.zip");
        ModelPackageExporter exporter = CreateExporter(fixture);
        await exporter.ExportAsync(run, packagePath, CancellationToken.None);
        CorruptModelEntry(packagePath);

        Func<Task> act = () => exporter.ImportAsync("project-a", packagePath, CancellationToken.None);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Model package integrity check failed.");
    }

    [Fact]
    public async Task ImportAsync_rejects_package_when_same_model_already_exists()
    {
        using TempDirectoryFixture fixture = new();
        ModelHistoryRun run = await CreateRunAsync(fixture);
        string packagePath = Path.Combine(fixture.RootPath, "export.intentops-model.zip");
        ModelPackageExporter exporter = CreateExporter(fixture);

        await exporter.ExportAsync(run, packagePath, CancellationToken.None);
        await exporter.ImportAsync("project-a", packagePath, CancellationToken.None);

        Func<Task> act = () => exporter.ImportAsync("project-a", packagePath, CancellationToken.None);

        await act.Should()
            .ThrowAsync<DuplicateModelPackageException>()
            .WithMessage("*model-a*");
    }

    [Fact]
    public async Task ImportAsync_rejects_same_model_content_even_when_model_id_is_different()
    {
        using TempDirectoryFixture fixture = new();
        ModelHistoryRun original = await CreateRunAsync(fixture);
        ModelHistoryRun clone = await CreateRunAsync(
            fixture,
            sourceFolderName: "clone",
            modelId: "model-b",
            familyId: "family-b",
            familyName: "Family B",
            modelBytes: "model bytes",
            datasetId: "dataset-a");

        string originalPackagePath = Path.Combine(fixture.RootPath, "original.intentops-model.zip");
        string clonePackagePath = Path.Combine(fixture.RootPath, "clone.intentops-model.zip");
        ModelPackageExporter exporter = CreateExporter(fixture);

        await exporter.ExportAsync(original, originalPackagePath, CancellationToken.None);
        await exporter.ExportAsync(clone, clonePackagePath, CancellationToken.None);

        await exporter.ImportAsync("project-a", originalPackagePath, CancellationToken.None);

        Func<Task> act = () => exporter.ImportAsync("project-a", clonePackagePath, CancellationToken.None);

        await act.Should()
            .ThrowAsync<DuplicateModelPackageException>()
            .WithMessage("*model-a*");
    }

    [Fact]
    public async Task ImportAsync_keeps_renaming_same_model_id_when_model_content_is_different()
    {
        using TempDirectoryFixture fixture = new();
        ModelHistoryRun original = await CreateRunAsync(fixture);
        ModelHistoryRun different = await CreateRunAsync(
            fixture,
            sourceFolderName: "different",
            modelId: "model-a",
            familyId: "family-a",
            familyName: "Family A",
            modelBytes: "different model bytes",
            datasetId: "dataset-b");

        string originalPackagePath = Path.Combine(fixture.RootPath, "original.intentops-model.zip");
        string differentPackagePath = Path.Combine(fixture.RootPath, "different.intentops-model.zip");
        ModelPackageExporter exporter = CreateExporter(fixture);

        await exporter.ExportAsync(original, originalPackagePath, CancellationToken.None);
        await exporter.ExportAsync(different, differentPackagePath, CancellationToken.None);

        ModelPackageImportResult first = await exporter.ImportAsync("project-a", originalPackagePath, CancellationToken.None);
        ModelPackageImportResult second = await exporter.ImportAsync("project-a", differentPackagePath, CancellationToken.None);

        first.Manifest.ModelId.Should().Be("model-a");
        second.Manifest.ModelId.Should().NotBe("model-a");
        second.WasRenamed.Should().BeTrue();
    }

    private static ModelPackageExporter CreateExporter(TempDirectoryFixture fixture)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        paths.EnsureDirectories();
        return new ModelPackageExporter(paths, new ModelIdGenerator());
    }

    private static async Task<ModelHistoryRun> CreateRunAsync(
        TempDirectoryFixture fixture,
        string sourceFolderName = "source",
        string modelId = "model-a",
        string familyId = "family-a",
        string familyName = "Family A",
        string modelBytes = "model bytes",
        string datasetId = "dataset-a")
    {
        string sourceDirectory = Path.Combine(fixture.RootPath, sourceFolderName);
        Directory.CreateDirectory(sourceDirectory);
        string modelPath = Path.Combine(sourceDirectory, $"{modelId}.zip");
        string manifestPath = Path.Combine(sourceDirectory, $"{modelId}.manifest.json");
        await File.WriteAllTextAsync(modelPath, modelBytes);
        ModelManifest manifest = CreateManifest(modelId, familyId, familyName, datasetId);
        await File.WriteAllTextAsync(manifestPath, JsonSerializer.Serialize(manifest));

        return new ModelHistoryRun
        {
            ModelId = manifest.ModelId,
            ModelFamilyId = manifest.ModelFamilyId!,
            ModelFamilyName = manifest.ModelFamilyName!,
            ModelPath = modelPath,
            ManifestPath = manifestPath,
            DatasetId = manifest.DatasetId,
            DatasetDisplayName = manifest.DatasetDisplayName!,
            CreatedAt = manifest.CreatedAt,
            Metrics = manifest.Metrics,
            Intents = manifest.Intents,
            Manifest = manifest
        };
    }

    private static ModelManifest CreateManifest(
        string modelId = "model-a",
        string familyId = "family-a",
        string familyName = "Family A",
        string datasetId = "dataset-a")
    {
        return new ModelManifest
        {
            Format = SchemaFormats.ModelManifest,
            Version = SchemaFormats.ModelManifestVersion,
            ModelId = modelId,
            ModelFamilyId = familyId,
            ModelFamilyName = familyName,
            DisplayName = familyName,
            ModelType = "mlnet",
            BusinessProfileId = "business-a",
            DatasetId = datasetId,
            DatasetDisplayName = datasetId == "dataset-a" ? "Dataset A" : "Dataset B",
            CreatedAt = DateTimeOffset.UtcNow,
            Metrics = new EvaluationMetrics
            {
                Accuracy = 0.8,
                MacroF1 = 0.7,
                MicroF1 = 0.75,
                LogLoss = 0.2
            },
            Intents = ["billing_issue"]
        };
    }

    private static void CorruptModelEntry(string packagePath)
    {
        string tempPath = $"{packagePath}.tmp";
        using (ZipArchive source = ZipFile.OpenRead(packagePath))
        using (ZipArchive target = ZipFile.Open(tempPath, ZipArchiveMode.Create))
        {
            foreach (ZipArchiveEntry entry in source.Entries)
            {
                ZipArchiveEntry next = target.CreateEntry(entry.FullName);
                using Stream targetStream = next.Open();
                if (entry.FullName == "model.zip")
                {
                    using StreamWriter writer = new(targetStream);
                    writer.Write("corrupted");
                    continue;
                }

                using Stream sourceStream = entry.Open();
                sourceStream.CopyTo(targetStream);
            }
        }

        File.Delete(packagePath);
        File.Move(tempPath, packagePath);
    }
}
