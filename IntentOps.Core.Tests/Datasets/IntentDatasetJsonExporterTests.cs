using System.Text.Json;
using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Datasets;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Datasets;

public sealed class IntentDatasetJsonExporterTests
{
    [Fact]
    public async Task ExportAsync_writes_json_file_with_dataset_id_name()
    {
        using TempDirectoryFixture fixture = new();
        string path = await new IntentDatasetJsonExporter().ExportAsync(Dataset(), fixture.RootPath, CancellationToken.None);

        Path.GetFileName(path).Should().Be("dataset_test.json");
        File.Exists(path).Should().BeTrue();
    }

    [Fact]
    public async Task ExportToFileAsync_writes_correct_format_field()
    {
        using TempDirectoryFixture fixture = new();
        string path = Path.Combine(fixture.RootPath, "out.json");

        await new IntentDatasetJsonExporter().ExportToFileAsync(Dataset(), path, CancellationToken.None);

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        document.RootElement.GetProperty("format").GetString().Should().Be(SchemaFormats.IntentDataset);
    }

    [Fact]
    public async Task ExportToFileAsync_preserves_all_samples()
    {
        using TempDirectoryFixture fixture = new();
        string path = Path.Combine(fixture.RootPath, "out.json");

        await new IntentDatasetJsonExporter().ExportToFileAsync(Dataset(), path, CancellationToken.None);

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        document.RootElement.GetProperty("samples").GetArrayLength().Should().Be(2);
    }

    [Fact]
    public async Task ExportToFileAsync_preserves_accents()
    {
        using TempDirectoryFixture fixture = new();
        string path = Path.Combine(fixture.RootPath, "out.json");

        await new IntentDatasetJsonExporter().ExportToFileAsync(Dataset(), path, CancellationToken.None);

        (await File.ReadAllTextAsync(path)).Should().Contain("proteção");
    }

    internal static IntentDataset Dataset()
    {
        return new IntentDataset
        {
            Format = SchemaFormats.IntentDataset,
            Version = SchemaFormats.IntentDatasetVersion,
            BusinessProfileId = "business_1",
            DatasetId = "dataset_test",
            Language = "pt-BR",
            Samples = [
                new IntentDatasetSample { Text = "Quero cancelar minha proteção", Intent = "cancel_subscription", SourceConversationId = "conv_1", ReviewedByHuman = true },
                new IntentDatasetSample { Text = "Fui cobrado duas vezes", Intent = "billing_issue", SourceConversationId = "conv_2", ReviewedByHuman = true }
            ]
        };
    }
}
