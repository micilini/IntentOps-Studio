using IntentOps.Contracts.Models;

namespace IntentOps.Contracts.Abstractions;

public interface IRecommendationsEngine
{
    Task<RecommendationsReport> GenerateAsync(string projectId, BusinessProfile profile, CancellationToken ct);
    Task<RecommendationsReport> GenerateAsync(string projectId, BusinessProfile profile, EvaluationMetrics? metrics, CancellationToken ct);
    Task<GapsReport> GenerateGapsAsync(string projectId, BusinessProfile profile, CancellationToken ct);
}
