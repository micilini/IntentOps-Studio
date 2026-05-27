using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;

namespace IntentOps.Core.Recommendations;

public sealed class GlossarySuggestionDetector
{
    private const int RecommendationLimit = 10;
    private const int MinimumOccurrences = 3;
    private const int SampleLimit = 300;

    private readonly SampleRepository sampleRepository;
    private readonly RecommendationTextAnalyzer analyzer;
    private readonly RecommendationIdGenerator idGenerator;

    public GlossarySuggestionDetector(SampleRepository sampleRepository, RecommendationTextAnalyzer analyzer, RecommendationIdGenerator idGenerator)
    {
        this.sampleRepository = sampleRepository;
        this.analyzer = analyzer;
        this.idGenerator = idGenerator;
    }

    public async Task<IReadOnlyList<RecommendationEntry>> DetectAsync(string projectId, BusinessProfile profile, CancellationToken ct)
    {
        IReadOnlyList<SampleRecord> samples = await sampleRepository.ListForRecommendationsAsync(projectId, SampleLimit, ct);
        HashSet<string> existingTerms = profile.Glossary.Select(term => analyzer.Normalize(term.Term)).ToHashSet(StringComparer.Ordinal);
        IReadOnlyDictionary<string, int> counts = analyzer.CountTerms(samples.Select(sample => sample.Text));
        return counts
            .Where(pair => pair.Value >= MinimumOccurrences && !existingTerms.Contains(pair.Key))
            .OrderByDescending(pair => pair.Value)
            .ThenBy(pair => pair.Key, StringComparer.Ordinal)
            .Take(RecommendationLimit)
            .Select(pair => new RecommendationEntry
            {
                Id = idGenerator.Generate("glossary", pair.Key),
                Type = RecommendationType.GlossaryUpdate,
                Severity = RecommendationSeverity.Medium,
                Title = $"Add glossary term {pair.Key}",
                Reason = $"Term appears {pair.Value} times in reviewed or low confidence samples.",
                SuggestedAction = "Add the term to the Business Profile glossary with a clear definition.",
                EvidenceCount = pair.Value,
                SampleTexts = samples.Where(sample => analyzer.Tokenize(sample.Text).Contains(pair.Key)).Select(sample => sample.Text).Take(5).ToArray()
            })
            .ToArray();
    }
}
