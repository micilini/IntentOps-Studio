using IntentOps.Contracts.Models;

namespace IntentOps.Core.Reports.Models;

public sealed class EvaluationReportData
{
    public required string ProjectId { get; init; }
    public required string ProjectName { get; init; }
    public EvaluationMetrics? Metrics { get; init; }
    public IReadOnlyList<string> WeakIntents { get; init; } = Array.Empty<string>();
}
