using IntentOps.Contracts.Models;

namespace IntentOps.Core.Training;

public sealed class ModelPackageImportResult
{
    public required ModelManifest Manifest { get; init; }
    public required string ModelPath { get; init; }
    public required string ManifestPath { get; init; }
    public bool WasRenamed { get; init; }
    public string? OriginalModelId { get; init; }
    public bool DatasetExists { get; init; }
}
