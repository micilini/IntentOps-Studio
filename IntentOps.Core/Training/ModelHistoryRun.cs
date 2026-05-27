using IntentOps.Contracts.Models;

namespace IntentOps.Core.Training;

public sealed class ModelHistoryRun
{
    public required string ModelId { get; init; }
    public required string ModelFamilyId { get; init; }
    public required string ModelFamilyName { get; init; }
    public required string ModelPath { get; init; }
    public required string ManifestPath { get; init; }
    public required string DatasetId { get; init; }
    public required string DatasetDisplayName { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public required EvaluationMetrics Metrics { get; init; }
    public IReadOnlyList<string> Intents { get; init; } = Array.Empty<string>();
    public string? Notes { get; init; }
    public required ModelManifest Manifest { get; init; }
}
