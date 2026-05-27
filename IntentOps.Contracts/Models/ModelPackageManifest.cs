using IntentOps.Contracts.Schemas;

namespace IntentOps.Contracts.Models;

public sealed class ModelPackageManifest
{
    public required string Format { get; init; } = SchemaFormats.ModelPackage;
    public required string Version { get; init; } = SchemaFormats.ModelPackageVersion;
    public required string ModelId { get; init; }
    public required string ModelFileName { get; init; }
    public required string ManifestFileName { get; init; }
    public string? ModelFamilyId { get; init; }
    public string? ModelFamilyName { get; init; }
    public string? DatasetId { get; init; }
    public string? DatasetDisplayName { get; init; }
    public string? BusinessProfileId { get; init; }
    public string? ModelSha256 { get; init; }
    public string? ManifestSha256 { get; init; }
    public DateTimeOffset ExportedAt { get; init; } = DateTimeOffset.UtcNow;
}
