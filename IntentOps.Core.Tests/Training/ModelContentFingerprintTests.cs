using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Training;

namespace IntentOps.Core.Tests.Training;

public sealed class ModelContentFingerprintTests
{
    [Fact]
    public void Compute_ignores_cosmetic_model_metadata()
    {
        ModelManifest original = Manifest("model-a", "family-a", "Family A", DateTimeOffset.UtcNow);
        ModelManifest renamed = Manifest("model-b", "family-b", "Family B", DateTimeOffset.UtcNow.AddDays(3));

        ModelContentFingerprint.Compute(original, "abc123")
            .Should()
            .Be(ModelContentFingerprint.Compute(renamed, "ABC123"));
    }

    [Fact]
    public void Compute_changes_when_model_hash_changes()
    {
        ModelManifest manifest = Manifest("model-a", "family-a", "Family A", DateTimeOffset.UtcNow);

        ModelContentFingerprint.Compute(manifest, "abc123")
            .Should()
            .NotBe(ModelContentFingerprint.Compute(manifest, "def456"));
    }

    [Fact]
    public void Compute_changes_when_dataset_changes()
    {
        ModelManifest original = Manifest("model-a", "family-a", "Family A", DateTimeOffset.UtcNow, "dataset-a");
        ModelManifest changed = Manifest("model-a", "family-a", "Family A", DateTimeOffset.UtcNow, "dataset-b");

        ModelContentFingerprint.Compute(original, "abc123")
            .Should()
            .NotBe(ModelContentFingerprint.Compute(changed, "abc123"));
    }

    private static ModelManifest Manifest(
        string modelId,
        string familyId,
        string familyName,
        DateTimeOffset createdAt,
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
            DatasetDisplayName = datasetId,
            Notes = "different notes are ignored",
            CreatedAt = createdAt,
            Metrics = new EvaluationMetrics
            {
                Accuracy = 0.8,
                MacroF1 = 0.7,
                MicroF1 = 0.75,
                LogLoss = 0.2
            },
            Intents = ["pricing", "support"]
        };
    }
}
