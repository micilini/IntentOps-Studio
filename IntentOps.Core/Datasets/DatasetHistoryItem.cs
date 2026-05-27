namespace IntentOps.Core.Datasets;

public sealed class DatasetHistoryItem
{
    public required string DatasetId { get; init; }
    public required string DisplayName { get; init; }
    public required string FilePath { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public int SampleCount { get; init; }
    public int IntentCount { get; init; }
    public string Language { get; init; } = "";
}
