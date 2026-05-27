using IntentOps.Contracts.Enums;

namespace IntentOps.Contracts.Models;

public sealed class IntentSuggestion
{
    public required string IntentId { get; init; }
    public required double Confidence { get; init; }
    public required IntentDetectionSource Source { get; init; }
    public string? Reason { get; init; }
}
