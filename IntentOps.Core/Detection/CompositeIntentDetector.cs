using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Core.Detection;

public sealed class CompositeIntentDetector : IBatchIntentDetector
{
    private const double PreferredRuleConfidence = 0.70;
    private const double PreferredSimilarityConfidence = 0.50;

    private readonly RuleBasedIntentDetector ruleDetector;
    private readonly SimilarityBasedIntentDetector similarityDetector;

    public CompositeIntentDetector(RuleBasedIntentDetector ruleDetector, SimilarityBasedIntentDetector similarityDetector)
    {
        this.ruleDetector = ruleDetector;
        this.similarityDetector = similarityDetector;
    }

    public IntentSuggestion? Detect(string text, BusinessProfile profile, DetectionOptions? options = null)
    {
        return Prepare(profile, options).Detect(text);
    }

    public IPreparedIntentDetector Prepare(BusinessProfile profile, DetectionOptions? options = null)
    {
        DetectionOptions effectiveOptions = options ?? new DetectionOptions();
        IPreparedIntentDetector? preparedRule = effectiveOptions.UseRuleDetection
            ? ruleDetector.Prepare(profile, effectiveOptions)
            : null;
        SimilarityBasedIntentDetector.PreparedSimilarityIntentDetector? preparedSimilarity = effectiveOptions.UseSimilarityDetection
            ? similarityDetector.Prepare(profile)
            : null;

        return new PreparedCompositeIntentDetector(preparedRule, preparedSimilarity, effectiveOptions);
    }

    private static IntentSuggestion? ChooseBest(IntentSuggestion? rule, IntentSuggestion? similarity, DetectionOptions effectiveOptions)
    {
        if (rule?.Confidence >= PreferredRuleConfidence)
        {
            return rule;
        }

        if (similarity?.Confidence >= PreferredSimilarityConfidence)
        {
            return similarity;
        }

        IntentSuggestion? best = new[] { rule, similarity }
            .Where(suggestion => suggestion is not null)
            .OrderByDescending(suggestion => suggestion!.Confidence)
            .FirstOrDefault();

        return best?.Confidence >= effectiveOptions.LowConfidenceThreshold ? best : null;
    }

    private sealed class PreparedCompositeIntentDetector : IPreparedIntentDetector
    {
        private readonly IPreparedIntentDetector? preparedRule;
        private readonly SimilarityBasedIntentDetector.PreparedSimilarityIntentDetector? preparedSimilarity;
        private readonly DetectionOptions options;

        public PreparedCompositeIntentDetector(
            IPreparedIntentDetector? preparedRule,
            SimilarityBasedIntentDetector.PreparedSimilarityIntentDetector? preparedSimilarity,
            DetectionOptions options)
        {
            this.preparedRule = preparedRule;
            this.preparedSimilarity = preparedSimilarity;
            this.options = options;
        }

        public IntentSuggestion? Detect(string text)
        {
            IntentSuggestion? rule = preparedRule?.Detect(text);
            IntentSuggestion? similarity = preparedSimilarity?.Detect(text, options);

            return ChooseBest(rule, similarity, options);
        }
    }
}
