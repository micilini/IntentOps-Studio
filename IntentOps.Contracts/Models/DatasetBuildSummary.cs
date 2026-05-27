namespace IntentOps.Contracts.Models;

public sealed class DatasetBuildSummary
{
    public required string DatasetId { get; init; }
    public required int TotalSamples { get; init; }
    public required int IntentsCovered { get; init; }
    public required double AverageSamplesPerIntent { get; init; }
    public IReadOnlyList<DatasetIntentDistribution> Distribution { get; init; } = Array.Empty<DatasetIntentDistribution>();
    public IReadOnlyList<DatasetBuildWarning> Warnings { get; init; } = Array.Empty<DatasetBuildWarning>();
}
