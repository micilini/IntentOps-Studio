using IntentOps.Contracts.Enums;

namespace IntentOps.Contracts.Models;

public sealed class SampleFilter
{
    public string? TextSearch { get; init; }
    public string? IntentId { get; init; }
    public double? MinConfidence { get; init; }
    public double? MaxConfidence { get; init; }
    public IntentDetectionSource? Source { get; init; }
    public ReviewStatus? Status { get; init; }
    public int Offset { get; init; }
    public int Limit { get; init; }
}
