namespace IntentOps.Contracts.Models;

public sealed class TrainingResult
{
    public required string ModelId { get; init; }
    public required string ModelPath { get; init; }
    public required string ManifestPath { get; init; }
    public required string DatasetId { get; init; }
    public required ModelManifest Manifest { get; init; }
    public required EvaluationMetrics Metrics { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
    public required DateTimeOffset StartedAt { get; init; }
    public required DateTimeOffset FinishedAt { get; init; }
}
