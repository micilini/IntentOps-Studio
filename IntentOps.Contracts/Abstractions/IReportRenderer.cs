using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.Contracts.Abstractions;

public interface IReportRenderer
{
    Task<ReportGenerationResult> RenderImportAnalysisAsync(string projectId, CancellationToken ct);
    Task<ReportGenerationResult> RenderDatasetAsync(string projectId, CancellationToken ct);
    Task<ReportGenerationResult> RenderEvaluationAsync(string projectId, CancellationToken ct);
    Task<ReportGenerationResult> RenderEvaluationAsync(string projectId, string? modelId, CancellationToken ct);
    Task<ReportGenerationResult> RenderRecommendationsAsync(string projectId, BusinessProfile profile, CancellationToken ct);
    Task<ReportGenerationResult> RenderRecommendationsAsync(string projectId, BusinessProfile profile, string? modelId, CancellationToken ct);
    Task<IReadOnlyList<ReportGenerationResult>> ListRecentAsync(string projectId, CancellationToken ct);
}
