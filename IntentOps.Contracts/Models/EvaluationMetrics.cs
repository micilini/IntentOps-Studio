namespace IntentOps.Contracts.Models;

public sealed class EvaluationMetrics
{
    public string? EvaluationId { get; init; }
    public string? ModelId { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public double Accuracy { get; init; }
    public double MacroF1 { get; init; }
    public double MicroF1 { get; init; }
    public double LogLoss { get; init; }
    public IReadOnlyList<PerIntentMetric> PerIntentMetrics { get; init; } = Array.Empty<PerIntentMetric>();
    public IReadOnlyList<ConfusionMatrixCell> ConfusionMatrix { get; init; } = Array.Empty<ConfusionMatrixCell>();
}
