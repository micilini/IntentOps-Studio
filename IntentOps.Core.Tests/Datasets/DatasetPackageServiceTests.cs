using System.IO.Compression;
using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Datasets;
using IntentOps.Core.Packaging;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Datasets;

public sealed class DatasetPackageServiceTests
{
    [Fact]
    public async Task ExportAsync_creates_valid_dataset_package_zip()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        DatasetPackageService service = CreateService(paths);
        IntentDataset dataset = IntentDatasetJsonExporterTests.Dataset();
        string packagePath = Path.Combine(fixture.RootPath, "dataset.intentops-dataset.zip");

        DatasetPackageExportResult result = await service.ExportAsync(dataset, packagePath, CancellationToken.None);

        result.PackagePath.Should().Be(packagePath);
        result.DatasetId.Should().Be(dataset.DatasetId);
        File.Exists(packagePath).Should().BeTrue();
        new ZipPackageInspector().Inspect(packagePath).Should().Be(PackageKind.DatasetPackage);

        using ZipArchive archive = ZipFile.OpenRead(packagePath);
        archive.GetEntry("dataset-package.manifest.json").Should().NotBeNull();
        archive.GetEntry("dataset.json").Should().NotBeNull();
    }

    [Fact]
    public async Task ExportAsync_replaces_existing_empty_save_target_with_valid_package()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        DatasetPackageService service = CreateService(paths);
        IntentDataset dataset = IntentDatasetJsonExporterTests.Dataset();
        string packagePath = Path.Combine(fixture.RootPath, "dataset.intentops-dataset.zip");
        await File.WriteAllTextAsync(packagePath, string.Empty);

        await service.ExportAsync(dataset, packagePath, CancellationToken.None);

        new ZipPackageInspector().Inspect(packagePath).Should().Be(PackageKind.DatasetPackage);
    }

    [Fact]
    public async Task ImportAsync_reads_exported_package_and_writes_dataset_files()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        DatasetPackageService service = CreateService(paths);
        IntentDataset dataset = IntentDatasetJsonExporterTests.Dataset();
        string packagePath = Path.Combine(fixture.RootPath, "dataset.intentops-dataset.zip");

        await service.ExportAsync(dataset, packagePath, CancellationToken.None);

        DatasetPackageImportResult result = await service.ImportAsync("project_1", packagePath, CancellationToken.None);

        result.Dataset.DatasetId.Should().Be(dataset.DatasetId);
        result.Dataset.Samples.Should().HaveCount(dataset.Samples.Count);

        string datasetDirectory = paths.GetProjectDatasetsDirectory("project_1");
        File.Exists(Path.Combine(datasetDirectory, $"{dataset.DatasetId}.json")).Should().BeTrue();
        File.Exists(Path.Combine(datasetDirectory, $"{dataset.DatasetId}.jsonl")).Should().BeTrue();
        File.Exists(Path.Combine(datasetDirectory, $"{dataset.DatasetId}.csv")).Should().BeTrue();
    }

    [Fact]
    public async Task ImportAsync_rejects_package_when_dataset_content_already_exists()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        DatasetPackageService service = CreateService(paths);
        IntentDataset dataset = IntentDatasetJsonExporterTests.Dataset();
        string packagePath = Path.Combine(fixture.RootPath, "dataset.intentops-dataset.zip");

        await service.ExportAsync(dataset, packagePath, CancellationToken.None);
        await service.ImportAsync("project_1", packagePath, CancellationToken.None);

        Func<Task> act = () => service.ImportAsync("project_1", packagePath, CancellationToken.None);

        await act.Should()
            .ThrowAsync<DuplicateDatasetPackageException>()
            .WithMessage("*dataset_test*");
    }

    [Fact]
    public async Task ImportAsync_rejects_duplicate_content_even_when_dataset_id_is_different()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        DatasetPackageService service = CreateService(paths);

        IntentDataset original = IntentDatasetJsonExporterTests.Dataset();
        IntentDataset renamedClone = CloneDatasetWithId(original, "dataset_test_clone");

        string originalPackagePath = Path.Combine(fixture.RootPath, "original.intentops-dataset.zip");
        string clonePackagePath = Path.Combine(fixture.RootPath, "clone.intentops-dataset.zip");

        await service.ExportAsync(original, originalPackagePath, CancellationToken.None);
        await service.ExportAsync(renamedClone, clonePackagePath, CancellationToken.None);

        await service.ImportAsync("project_1", originalPackagePath, CancellationToken.None);

        Func<Task> act = () => service.ImportAsync("project_1", clonePackagePath, CancellationToken.None);

        await act.Should()
            .ThrowAsync<DuplicateDatasetPackageException>()
            .WithMessage("*dataset_test*");
    }

    [Fact]
    public async Task ImportAsync_keeps_renaming_same_dataset_id_when_content_is_different()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        DatasetPackageService service = CreateService(paths);

        IntentDataset original = IntentDatasetJsonExporterTests.Dataset();
        IntentDataset differentWithSameId = CloneDatasetWithSamples(
            original,
            [
                new IntentDatasetSample
                {
                    Text = "Quero trocar meu plano",
                    Intent = "change_plan",
                    SourceConversationId = "conv_3",
                    ReviewedByHuman = true
                }
            ]);

        string originalPackagePath = Path.Combine(fixture.RootPath, "original.intentops-dataset.zip");
        string differentPackagePath = Path.Combine(fixture.RootPath, "different.intentops-dataset.zip");

        await service.ExportAsync(original, originalPackagePath, CancellationToken.None);
        await service.ExportAsync(differentWithSameId, differentPackagePath, CancellationToken.None);

        DatasetPackageImportResult first = await service.ImportAsync("project_1", originalPackagePath, CancellationToken.None);
        DatasetPackageImportResult second = await service.ImportAsync("project_1", differentPackagePath, CancellationToken.None);

        first.Dataset.DatasetId.Should().Be("dataset_test");
        second.Dataset.DatasetId.Should().NotBe("dataset_test");
        second.WasRenamed.Should().BeTrue();
    }

    private static IntentDataset CloneDatasetWithId(IntentDataset dataset, string datasetId)
    {
        return new IntentDataset
        {
            Format = dataset.Format,
            Version = dataset.Version,
            BusinessProfileId = dataset.BusinessProfileId,
            DatasetId = datasetId,
            DisplayName = dataset.DisplayName,
            CreatedAt = dataset.CreatedAt,
            Notes = dataset.Notes,
            Language = dataset.Language,
            Samples = dataset.Samples
        };
    }

    private static IntentDataset CloneDatasetWithSamples(IntentDataset dataset, IReadOnlyList<IntentDatasetSample> samples)
    {
        return new IntentDataset
        {
            Format = dataset.Format,
            Version = dataset.Version,
            BusinessProfileId = dataset.BusinessProfileId,
            DatasetId = dataset.DatasetId,
            DisplayName = dataset.DisplayName,
            CreatedAt = dataset.CreatedAt,
            Notes = dataset.Notes,
            Language = dataset.Language,
            Samples = samples
        };
    }

    private static DatasetPackageService CreateService(LocalAppDataPathProvider paths)
    {
        return new DatasetPackageService(
            paths,
            new DatasetIdGenerator(paths),
            new IntentDatasetJsonExporter(),
            new IntentDatasetJsonlExporter(),
            new IntentDatasetCsvExporter());
    }
}
