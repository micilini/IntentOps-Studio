using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;

namespace IntentOps.Core.Recommendations;

public sealed class HandoffCandidateDetector
{
    private const double LowConfidenceThreshold = 0.55d;
    private const int LowConfidenceLimit = 300;
    private const int MinimumEvidenceCount = 2;

    private static readonly string[] CriticalTerms = ["roubo", "roubado", "fraude", "golpe", "stolen", "theft", "fraud", "scam"];
    private static readonly string[] HighTerms = ["reembolso", "estorno", "humano", "atendente", "pessoa", "suporte", "cancelar", "cancelamento", "cobranca", "cobrado", "contestar", "processo", "advogado", "refund", "human", "agent", "person", "support", "cancel", "billing", "charged", "lawyer"];

    private readonly SampleRepository sampleRepository;
    private readonly RecommendationTextAnalyzer analyzer;
    private readonly RecommendationIdGenerator idGenerator;

    public HandoffCandidateDetector(SampleRepository sampleRepository, RecommendationTextAnalyzer analyzer, RecommendationIdGenerator idGenerator)
    {
        this.sampleRepository = sampleRepository;
        this.analyzer = analyzer;
        this.idGenerator = idGenerator;
    }

    public async Task<IReadOnlyList<RecommendationEntry>> DetectAsync(string projectId, CancellationToken ct)
    {
        IReadOnlyList<SampleRecord> samples = await sampleRepository.ListLowConfidenceAsync(projectId, LowConfidenceThreshold, LowConfidenceLimit, ct);
        List<(SampleRecord Sample, string Term, RecommendationSeverity Severity)> matches = new();
        foreach (SampleRecord sample in samples)
        {
            string normalized = analyzer.Normalize(sample.Text);
            string? term = CriticalTerms.FirstOrDefault(normalized.Contains);
            if (term is not null)
            {
                matches.Add((sample, term, RecommendationSeverity.Critical));
                continue;
            }

            term = HighTerms.FirstOrDefault(normalized.Contains);
            if (term is not null)
            {
                matches.Add((sample, term, RecommendationSeverity.High));
            }
        }

        return matches
            .GroupBy(match => match.Term, StringComparer.Ordinal)
            .Where(group => group.Count() >= MinimumEvidenceCount)
            .Select(group =>
            {
                RecommendationSeverity severity = group.Any(item => item.Severity == RecommendationSeverity.Critical) ? RecommendationSeverity.Critical : RecommendationSeverity.High;
                return new RecommendationEntry
                {
                    Id = idGenerator.Generate("handoff", group.Key),
                    Type = RecommendationType.HandoffRule,
                    Severity = severity,
                    Title = $"Add handoff rule for {group.Key}",
                    Reason = $"{group.Count()} low confidence messages mention {group.Key}.",
                    SuggestedAction = $"Add a routing rule to human_review when messages mention {group.Key}.",
                    EvidenceCount = group.Count(),
                    RelatedIntentIds = group.Select(item => item.Sample.SuggestedIntent).Where(intent => !string.IsNullOrWhiteSpace(intent)).Distinct(StringComparer.Ordinal).ToArray()!,
                    SampleTexts = group.Select(item => item.Sample.Text).Take(5).ToArray()
                };
            })
            .ToArray();
    }
}
