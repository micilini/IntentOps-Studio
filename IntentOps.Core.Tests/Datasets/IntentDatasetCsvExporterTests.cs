using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Datasets;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Datasets;

public sealed class IntentDatasetCsvExporterTests
{
    [Fact]
    public async Task ExportAsync_writes_csv_file_with_header()
    {
        using TempDirectoryFixture fixture = new();
        string path = await new IntentDatasetCsvExporter().ExportAsync(IntentDatasetJsonExporterTests.Dataset(), fixture.RootPath, CancellationToken.None);

        File.ReadLines(path).First().Should().Be("text,intent");
    }

    [Fact]
    public async Task ExportToFileAsync_escapes_quotes_commas_and_newlines()
    {
        using TempDirectoryFixture fixture = new();
        string path = Path.Combine(fixture.RootPath, "out.csv");

        await new IntentDatasetCsvExporter().ExportToFileAsync(new IntentDataset
        {
            Format = SchemaFormats.IntentDataset,
            Version = SchemaFormats.IntentDatasetVersion,
            BusinessProfileId = "business_1",
            DatasetId = "dataset_test",
            Language = "pt-BR",
            Samples = [new IntentDatasetSample { Text = "Texto com \"aspas\", virgula\ne linha", Intent = "intent", ReviewedByHuman = true }]
        }, path, CancellationToken.None);

        (await File.ReadAllTextAsync(path)).Should().Contain("\"Texto com \"\"aspas\"\", virgula");
    }

    [Fact]
    public async Task ExportToFileAsync_preserves_accents()
    {
        using TempDirectoryFixture fixture = new();
        string path = Path.Combine(fixture.RootPath, "out.csv");

        await new IntentDatasetCsvExporter().ExportToFileAsync(IntentDatasetJsonExporterTests.Dataset(), path, CancellationToken.None);

        (await File.ReadAllTextAsync(path)).Should().Contain("proteção");
    }
}
