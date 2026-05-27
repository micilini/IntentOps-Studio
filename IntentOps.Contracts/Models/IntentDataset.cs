using IntentOps.Contracts.Schemas;

namespace IntentOps.Contracts.Models;

public sealed class IntentDataset
{
    public required string Format { get; init; } = SchemaFormats.IntentDataset;
    public required string Version { get; init; } = SchemaFormats.IntentDatasetVersion;
    public required string BusinessProfileId { get; init; }
    public required string DatasetId { get; init; }
    public string? DisplayName { get; init; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public string? Notes { get; init; }
    public required string Language { get; init; }
    public IReadOnlyList<IntentDatasetSample> Samples { get; init; } = Array.Empty<IntentDatasetSample>();
}
