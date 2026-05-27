using IntentOps.Contracts.Schemas;

namespace IntentOps.Contracts.Models;

public sealed class DatasetPackageManifest
{
    public required string Format { get; init; } = SchemaFormats.DatasetPackage;
    public required string Version { get; init; } = SchemaFormats.DatasetPackageVersion;
    public required string DatasetId { get; init; }
    public required string DatasetFileName { get; init; }
    public string? DisplayName { get; init; }
    public string? Notes { get; init; }
    public string? BusinessProfileId { get; init; }
    public string? Language { get; init; }
    public DateTimeOffset ExportedAt { get; init; } = DateTimeOffset.UtcNow;
    public int SampleCount { get; init; }
    public int IntentCount { get; init; }
}
