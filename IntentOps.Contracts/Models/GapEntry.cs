namespace IntentOps.Contracts.Models;

public sealed class GapEntry
{
    public required string Text { get; init; }
    public string? SuggestedIntent { get; init; }
    public double? Confidence { get; init; }
    public string? Reason { get; init; }
}
