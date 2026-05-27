namespace IntentOps.Contracts.Options;

public sealed class EvaluationOptions
{
    public double TestFraction { get; init; } = DefaultValues.TrainTestSplitFraction;
    public int Seed { get; init; } = DefaultValues.TrainingSeed;
    public int MinimumSamplesPerIntent { get; init; } = 2;
    public bool GenerateConfusionMatrix { get; init; } = true;
    public string? ProjectId { get; init; }
}
