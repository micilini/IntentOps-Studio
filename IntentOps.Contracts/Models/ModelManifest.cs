using IntentOps.Contracts.Schemas;

namespace IntentOps.Contracts.Models;

public sealed class ModelManifest
{
    public required string Format { get; init; } = SchemaFormats.ModelManifest;
    public required string Version { get; init; } = SchemaFormats.ModelManifestVersion;
    public required string ModelId { get; init; }
    public string? ModelFamilyId { get; init; }
    public string? ModelFamilyName { get; init; }
    public string? DisplayName { get; init; }
    public required string ModelType { get; init; }
    public required string BusinessProfileId { get; init; }
    public required string DatasetId { get; init; }
    public string? DatasetDisplayName { get; init; }
    public string? Notes { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required EvaluationMetrics Metrics { get; init; }
    public IReadOnlyList<string> Intents { get; init; } = Array.Empty<string>();
}
