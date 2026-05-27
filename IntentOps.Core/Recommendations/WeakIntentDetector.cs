using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Evaluation;

namespace IntentOps.Core.Recommendations;

public sealed class WeakIntentDetector
{
    private const double CriticalF1Threshold = 0.60d;
    private const double WeakF1Threshold = 0.70d;
    private const double WatchF1Threshold = 0.80d;
    private const int MinimumSupport = 5;
    private const int MinimumExamplesPerIntent = 5;

    private readonly EvaluationRepository evaluationRepository;
    private readonly RecommendationIdGenerator idGenerator;

    public WeakIntentDetector(EvaluationRepository evaluationRepository, RecommendationIdGenerator idGenerator)
    {
        this.evaluationRepository = evaluationRepository;
        this.idGenerator = idGenerator;
    }

    public async Task<IReadOnlyList<RecommendationEntry>> DetectAsync(string projectId, BusinessProfile profile, CancellationToken ct)
    {
        EvaluationMetrics? metrics = await evaluationRepository.LoadLatestAsync(projectId, ct);
        return Detect(projectId, profile, metrics);
    }

    public Task<IReadOnlyList<RecommendationEntry>> DetectAsync(string projectId, BusinessProfile profile, EvaluationMetrics? metrics, CancellationToken ct)
    {
        return Task.FromResult<IReadOnlyList<RecommendationEntry>>(Detect(projectId, profile, metrics));
    }

    private IReadOnlyList<RecommendationEntry> Detect(string projectId, BusinessProfile profile, EvaluationMetrics? metrics)
    {
        Dictionary<string, PerIntentMetric> metricByIntent = metrics?.PerIntentMetrics.ToDictionary(metric => metric.Intent, StringComparer.Ordinal) ?? new Dictionary<string, PerIntentMetric>(StringComparer.Ordinal);
        List<RecommendationEntry> recommendations = new();

        foreach (IntentDefinition intent in profile.Intents)
        {
            metricByIntent.TryGetValue(intent.Id, out PerIntentMetric? metric);
            bool lowF1 = metric is not null && metric.F1 < WatchF1Threshold;
            bool lowSupport = metric is not null && metric.Support < MinimumSupport;
            bool fewExamples = intent.Examples.Count < MinimumExamplesPerIntent;
            if (!lowF1 && !lowSupport && !fewExamples)
            {
                continue;
            }

            RecommendationSeverity severity = metric?.F1 < CriticalF1Threshold ? RecommendationSeverity.High : metric?.F1 < WeakF1Threshold ? RecommendationSeverity.High : RecommendationSeverity.Medium;
            string reason = BuildReason(metric, fewExamples);
            recommendations.Add(new RecommendationEntry
            {
                Id = idGenerator.Generate("improve_intent", intent.Id),
                Type = RecommendationType.ImproveIntent,
                Severity = severity,
                Title = $"Improve intent {intent.Name}",
                Reason = reason,
                SuggestedAction = "Add more reviewed examples and refine training phrases for this intent.",
                EvidenceCount = metric?.Support ?? intent.Examples.Count,
                RelatedIntentIds = [intent.Id],
                SampleTexts = intent.Examples.Take(3).ToArray()
            });
        }

        return recommendations;
    }

    private static string BuildReason(PerIntentMetric? metric, bool fewExamples)
    {
        List<string> parts = new();
        if (metric is not null)
        {
            if (metric.F1 < WatchF1Threshold)
            {
                parts.Add($"F1 is {metric.F1:P1}");
            }

            if (metric.Support < MinimumSupport)
            {
                parts.Add($"evaluation support is {metric.Support}");
            }
        }

        if (fewExamples)
        {
            parts.Add("business profile has few examples");
        }

        return string.Join("; ", parts);
    }
}
