using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Training;

namespace IntentOps.Core.Tests.Training;

public sealed class TrainingDatasetValidatorTests
{
    [Fact]
    public void Validate_rejects_dataset_with_less_than_minimum_samples()
    {
        TrainingDatasetValidator validator = new();
        IntentDataset dataset = CreateDataset(2, 2);

        TrainingValidationResult result = validator.Validate(dataset, new TrainingOptions { MinimumSamples = 10, MinimumSamplesPerIntent = 1 });

        result.CanTrain.Should().BeFalse();
        result.Errors.Should().Contain(error => error.Contains("at least 10 samples", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_rejects_dataset_with_less_than_two_intents()
    {
        TrainingDatasetValidator validator = new();
        IntentDataset dataset = CreateDataset(1, 6);

        TrainingValidationResult result = validator.Validate(dataset, new TrainingOptions { MinimumSamples = 3, MinimumSamplesPerIntent = 1 });

        result.CanTrain.Should().BeFalse();
        result.Errors.Should().Contain("Dataset requires at least two intents.");
    }

    [Fact]
    public void Validate_rejects_intent_below_minimum_samples_per_intent()
    {
        TrainingDatasetValidator validator = new();
        IntentDataset dataset = CreateDataset(2, 2);

        TrainingValidationResult result = validator.Validate(dataset, new TrainingOptions { MinimumSamples = 4, MinimumSamplesPerIntent = 3 });

        result.CanTrain.Should().BeFalse();
        result.Errors.Should().Contain(error => error.Contains("requires at least 3 samples", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_rejects_blank_text()
    {
        TrainingDatasetValidator validator = new();
        IntentDataset dataset = new()
        {
            Format = SchemaFormats.IntentDataset,
            Version = SchemaFormats.IntentDatasetVersion,
            BusinessProfileId = "business_1",
            DatasetId = "dataset_1",
            Language = "pt-BR",
            Samples =
            [
                new IntentDatasetSample { Text = "", Intent = "intent_a", ReviewedByHuman = true },
                new IntentDatasetSample { Text = "valid text", Intent = "intent_b", ReviewedByHuman = true }
            ]
        };

        TrainingValidationResult result = validator.Validate(dataset, new TrainingOptions { MinimumSamples = 1, MinimumSamplesPerIntent = 1 });

        result.CanTrain.Should().BeFalse();
        result.Errors.Should().Contain("Dataset contains a sample without text.");
    }

    [Fact]
    public void Validate_returns_warning_for_imbalanced_dataset()
    {
        TrainingDatasetValidator validator = new();
        IntentDataset dataset = CreateDataset([("intent_a", 9), ("intent_b", 3)]);

        TrainingValidationResult result = validator.Validate(dataset, new TrainingOptions { MinimumSamples = 6, MinimumSamplesPerIntent = 3 });

        result.CanTrain.Should().BeTrue();
        result.Warnings.Should().Contain("Dataset classes are strongly imbalanced.");
    }

    [Fact]
    public void Validate_accepts_balanced_dataset()
    {
        TrainingDatasetValidator validator = new();
        IntentDataset dataset = CreateDataset(2, 5);

        TrainingValidationResult result = validator.Validate(dataset, new TrainingOptions { MinimumSamples = 10, MinimumSamplesPerIntent = 5 });

        result.CanTrain.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    private static IntentDataset CreateDataset(int intentCount, int samplesPerIntent)
    {
        (string Intent, int Count)[] distribution = Enumerable.Range(1, intentCount)
            .Select(index => ($"intent_{index}", samplesPerIntent))
            .ToArray();
        return CreateDataset(distribution);
    }

    private static IntentDataset CreateDataset(IReadOnlyList<(string Intent, int Count)> distribution)
    {
        List<IntentDatasetSample> samples = new();
        foreach ((string intent, int count) in distribution)
        {
            for (int i = 0; i < count; i++)
            {
                samples.Add(new IntentDatasetSample
                {
                    Text = $"{intent} sample {i}",
                    Intent = intent,
                    SourceConversationId = $"conv_{intent}",
                    ReviewedByHuman = true
                });
            }
        }

        return new IntentDataset
        {
            Format = SchemaFormats.IntentDataset,
            Version = SchemaFormats.IntentDatasetVersion,
            BusinessProfileId = "business_1",
            DatasetId = "dataset_1",
            Language = "pt-BR",
            Samples = samples
        };
    }
}
