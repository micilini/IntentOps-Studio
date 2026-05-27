using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Datasets;

namespace IntentOps.Core.Tests.Datasets;

public sealed class DatasetContentFingerprintTests
{
    [Fact]
    public void Compute_returns_same_hash_for_same_content_with_different_dataset_metadata()
    {
        IntentDataset original = IntentDatasetJsonExporterTests.Dataset();
        IntentDataset clone = new()
        {
            Format = original.Format,
            Version = original.Version,
            BusinessProfileId = original.BusinessProfileId,
            DatasetId = "another_id",
            DisplayName = "Another name",
            CreatedAt = DateTimeOffset.UtcNow.AddDays(10),
            Notes = "Different notes",
            Language = original.Language,
            Samples = original.Samples.Reverse().ToArray()
        };

        DatasetContentFingerprint.Compute(clone)
            .Should()
            .Be(DatasetContentFingerprint.Compute(original));
    }

    [Fact]
    public void Compute_returns_different_hash_when_samples_change()
    {
        IntentDataset original = IntentDatasetJsonExporterTests.Dataset();
        IntentDataset changed = new()
        {
            Format = original.Format,
            Version = original.Version,
            BusinessProfileId = original.BusinessProfileId,
            DatasetId = original.DatasetId,
            DisplayName = original.DisplayName,
            CreatedAt = original.CreatedAt,
            Notes = original.Notes,
            Language = original.Language,
            Samples =
            [
                new IntentDatasetSample
                {
                    Text = "Quero falar com suporte humano",
                    Intent = "human_support",
                    SourceConversationId = "conv_10",
                    ReviewedByHuman = true
                }
            ]
        };

        DatasetContentFingerprint.Compute(changed)
            .Should()
            .NotBe(DatasetContentFingerprint.Compute(original));
    }
}
