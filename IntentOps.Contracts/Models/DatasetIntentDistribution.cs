namespace IntentOps.Contracts.Models;

public sealed class DatasetIntentDistribution
{
    public required string IntentId { get; init; }
    public required int SampleCount { get; init; }
    public required double Percentage { get; init; }
}
