using System.Text.Json;
using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Tests.TestInfrastructure;
using IntentOps.Core.Training;

namespace IntentOps.Core.Tests.Training;

public sealed class ModelManifestWriterTests
{
    [Fact]
    public async Task WriteAsync_writes_intentops_model_manifest_format()
    {
        using TempDirectoryFixture fixture = new();
        ModelManifestWriter writer = new();
        string path = Path.Combine(fixture.RootPath, "model.manifest.json");

        await writer.WriteAsync(CreateManifest(), path, CancellationToken.None);

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        document.RootElement.GetProperty("format").GetString().Should().Be(SchemaFormats.ModelManifest);
    }

    [Fact]
    public async Task WriteAsync_uses_camel_case_json()
    {
        using TempDirectoryFixture fixture = new();
        ModelManifestWriter writer = new();
        string path = Path.Combine(fixture.RootPath, "model.manifest.json");

        await writer.WriteAsync(CreateManifest(), path, CancellationToken.None);

        string json = await File.ReadAllTextAsync(path);
        json.Should().Contain("\"modelId\"");
        json.Should().Contain("\"businessProfileId\"");
        json.Should().NotContain("\"ModelId\"");
    }

    [Fact]
    public async Task WriteAsync_preserves_metrics_and_intents()
    {
        using TempDirectoryFixture fixture = new();
        ModelManifestWriter writer = new();
        string path = Path.Combine(fixture.RootPath, "model.manifest.json");

        await writer.WriteAsync(CreateManifest(), path, CancellationToken.None);

        using JsonDocument document = JsonDocument.Parse(await File.ReadAllTextAsync(path));
        document.RootElement.GetProperty("metrics").GetProperty("accuracy").GetDouble().Should().Be(0.82);
        document.RootElement.GetProperty("intents").EnumerateArray().Select(item => item.GetString()).Should().Equal("billing_issue", "cancel_subscription");
    }

    [Fact]
    public async Task WriteAsync_writes_atomically()
    {
        using TempDirectoryFixture fixture = new();
        ModelManifestWriter writer = new();
        string path = Path.Combine(fixture.RootPath, "nested", "model.manifest.json");

        await writer.WriteAsync(CreateManifest(), path, CancellationToken.None);

        File.Exists(path).Should().BeTrue();
        Directory.EnumerateFiles(Path.GetDirectoryName(path)!, "*.tmp").Should().BeEmpty();
    }

    private static ModelManifest CreateManifest()
    {
        return new ModelManifest
        {
            Format = SchemaFormats.ModelManifest,
            Version = SchemaFormats.ModelManifestVersion,
            ModelId = "intent-classifier-v1",
            ModelType = "mlnet-text-classification",
            BusinessProfileId = "securephone-demo",
            DatasetId = "dataset_2026_05_24_001",
            CreatedAt = DateTimeOffset.Parse("2026-05-24T12:00:00Z"),
            Metrics = new EvaluationMetrics
            {
                Accuracy = 0.82,
                MacroF1 = 0.78,
                MicroF1 = 0.82,
                LogLoss = 0.35,
                PerIntentMetrics =
                [
                    new PerIntentMetric { Intent = "billing_issue", Precision = 0.8, Recall = 0.75, F1 = 0.77, Support = 8 }
                ],
                ConfusionMatrix =
                [
                    new ConfusionMatrixCell { ActualIntent = "billing_issue", PredictedIntent = "billing_issue", Count = 8 }
                ]
            },
            Intents = ["billing_issue", "cancel_subscription"]
        };
    }
}
