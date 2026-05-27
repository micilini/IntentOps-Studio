using System.Text.Json;
using FluentAssertions;
using IntentOps.Core.Datasets;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Datasets;

public sealed class IntentDatasetJsonlExporterTests
{
    [Fact]
    public async Task ExportAsync_writes_one_line_per_sample()
    {
        using TempDirectoryFixture fixture = new();
        string path = await new IntentDatasetJsonlExporter().ExportAsync(IntentDatasetJsonExporterTests.Dataset(), fixture.RootPath, CancellationToken.None);

        File.ReadAllLines(path).Should().HaveCount(2);
    }

    [Fact]
    public async Task Each_line_is_valid_json()
    {
        using TempDirectoryFixture fixture = new();
        string path = await new IntentDatasetJsonlExporter().ExportAsync(IntentDatasetJsonExporterTests.Dataset(), fixture.RootPath, CancellationToken.None);

        foreach (string line in File.ReadAllLines(path))
        {
            using JsonDocument document = JsonDocument.Parse(line);
            document.RootElement.GetProperty("text").GetString().Should().NotBeNull();
        }
    }

    [Fact]
    public async Task Jsonl_lines_only_contain_text_and_intent()
    {
        using TempDirectoryFixture fixture = new();
        string path = await new IntentDatasetJsonlExporter().ExportAsync(IntentDatasetJsonExporterTests.Dataset(), fixture.RootPath, CancellationToken.None);

        using JsonDocument document = JsonDocument.Parse(File.ReadLines(path).First());
        document.RootElement.EnumerateObject().Select(property => property.Name).Should().BeEquivalentTo(["text", "intent"]);
    }

    [Fact]
    public async Task ExportToFileAsync_preserves_accents()
    {
        using TempDirectoryFixture fixture = new();
        string path = Path.Combine(fixture.RootPath, "out.jsonl");

        await new IntentDatasetJsonlExporter().ExportToFileAsync(IntentDatasetJsonExporterTests.Dataset(), path, CancellationToken.None);

        (await File.ReadAllTextAsync(path)).Should().Contain("proteção");
    }
}
