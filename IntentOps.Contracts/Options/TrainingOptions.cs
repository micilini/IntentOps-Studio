namespace IntentOps.Contracts.Options;

public sealed class TrainingOptions
{
    public double TrainTestSplitFraction { get; init; } = DefaultValues.TrainTestSplitFraction;
    public int Seed { get; init; } = DefaultValues.TrainingSeed;
    public int MaximumTrainingIterations { get; init; } = DefaultValues.MaximumTrainingIterations;
    public int MinimumSamples { get; init; } = DefaultValues.MinimumReviewedSamplesForTraining;
    public int MinimumSamplesPerIntent { get; init; } = DefaultValues.MinimumSamplesPerIntentForTraining;
    public string ModelIdPrefix { get; init; } = DefaultValues.DefaultModelIdPrefix;
    public string TrainerName { get; init; } = DefaultValues.DefaultTrainerName;
    public string? ProjectId { get; init; }
    public string? ModelName { get; init; }
    public string? ModelFamilyId { get; init; }
    public string? ModelFamilyName { get; init; }
    public string? Notes { get; init; }
}
