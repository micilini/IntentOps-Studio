using IntentOps.Contracts.Schemas;

namespace IntentOps.Contracts.Models;

public sealed class GapsReport
{
    public required string Format { get; init; } = SchemaFormats.Gaps;
    public required string Version { get; init; } = SchemaFormats.GapsVersion;
    public string? ProjectId { get; init; }
    public string? ProjectName { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public IReadOnlyList<GapEntry> UnknownSamples { get; init; } = Array.Empty<GapEntry>();
}
