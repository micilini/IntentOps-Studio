using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;

namespace IntentOps.Core.Recommendations;

public sealed class RecommendationsEngine : IRecommendationsEngine
{
    private readonly GapDetector gapDetector;
    private readonly WeakIntentDetector weakIntentDetector;
    private readonly HandoffCandidateDetector handoffCandidateDetector;
    private readonly GlossarySuggestionDetector glossarySuggestionDetector;

    public RecommendationsEngine(
        GapDetector gapDetector,
        WeakIntentDetector weakIntentDetector,
        HandoffCandidateDetector handoffCandidateDetector,
        GlossarySuggestionDetector glossarySuggestionDetector)
    {
        this.gapDetector = gapDetector;
        this.weakIntentDetector = weakIntentDetector;
        this.handoffCandidateDetector = handoffCandidateDetector;
        this.glossarySuggestionDetector = glossarySuggestionDetector;
    }

    public Task<RecommendationsReport> GenerateAsync(string projectId, BusinessProfile profile, CancellationToken ct)
    {
        return GenerateAsync(projectId, profile, null, ct);
    }

    public async Task<RecommendationsReport> GenerateAsync(string projectId, BusinessProfile profile, EvaluationMetrics? metrics, CancellationToken ct)
    {
        List<RecommendationEntry> recommendations = new();
        recommendations.AddRange(await weakIntentDetector.DetectAsync(projectId, profile, metrics, ct));
        recommendations.AddRange(await handoffCandidateDetector.DetectAsync(projectId, ct));
        recommendations.AddRange(await glossarySuggestionDetector.DetectAsync(projectId, profile, ct));

        RecommendationEntry[] deduped = recommendations
            .GroupBy(recommendation => recommendation.Id, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderByDescending(recommendation => SeverityRank(recommendation.Severity))
            .ThenBy(recommendation => recommendation.Type)
            .ThenBy(recommendation => recommendation.Title, StringComparer.Ordinal)
            .ToArray();

        return new RecommendationsReport
        {
            Format = SchemaFormats.Recommendations,
            Version = SchemaFormats.RecommendationsVersion,
            ProjectId = projectId,
            ProjectName = profile.Business.Name,
            CreatedAt = DateTimeOffset.UtcNow,
            Recommendations = deduped
        };
    }

    public Task<GapsReport> GenerateGapsAsync(string projectId, BusinessProfile profile, CancellationToken ct)
    {
        return gapDetector.DetectAsync(projectId, profile, ct);
    }

    private static int SeverityRank(RecommendationSeverity severity)
    {
        return severity switch
        {
            RecommendationSeverity.Critical => 4,
            RecommendationSeverity.High => 3,
            RecommendationSeverity.Medium => 2,
            RecommendationSeverity.Low => 1,
            _ => 0
        };
    }
}
