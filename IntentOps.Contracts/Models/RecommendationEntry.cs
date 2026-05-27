using IntentOps.Contracts.Enums;

namespace IntentOps.Contracts.Models;

public sealed class RecommendationEntry
{
    public required string Id { get; init; }
    public required RecommendationType Type { get; init; }
    public required RecommendationSeverity Severity { get; init; }
    public required string Title { get; init; }
    public required string Reason { get; init; }
    public required string SuggestedAction { get; init; }
    public int EvidenceCount { get; init; }
    public bool IsActionable { get; init; } = true;
    public IReadOnlyList<string> RelatedIntentIds { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> SampleTexts { get; init; } = Array.Empty<string>();
}
