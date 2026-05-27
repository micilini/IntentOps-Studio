namespace IntentOps.Contracts.Models;

public sealed class SamplePage
{
    public IReadOnlyList<SampleRecord> Items { get; init; } = Array.Empty<SampleRecord>();
    public int TotalCount { get; init; }
    public int Offset { get; init; }
    public int Limit { get; init; }
}
