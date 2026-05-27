using IntentOps.Contracts.Schemas;

namespace IntentOps.Contracts.Models;

public sealed class RecommendationsReport
{
    public required string Format { get; init; } = SchemaFormats.Recommendations;
    public required string Version { get; init; } = SchemaFormats.RecommendationsVersion;
    public string? ProjectId { get; init; }
    public string? ProjectName { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyList<RecommendationEntry> Recommendations { get; init; } = Array.Empty<RecommendationEntry>();
}
