using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Normalization;

namespace IntentOps.Core.Detection;

public sealed class RuleBasedIntentDetector : IBatchIntentDetector
{
    private const double ExactExampleMatchConfidence = 0.95;
    private const double StrongTokenMatchConfidence = 0.85;
    private const double BaseTokenMatchConfidence = 0.60;
    private const double GlossaryBoost = 0.10;
    private const double StrongTokenMatchRatio = 0.50;

    private readonly TextTokenizer tokenizer = new();

    public IntentSuggestion? Detect(string text, BusinessProfile profile, DetectionOptions? options = null)
    {
        return Prepare(profile, options).Detect(text);
    }

    public IPreparedIntentDetector Prepare(BusinessProfile profile, DetectionOptions? options = null)
    {
        DetectionOptions effectiveOptions = options ?? new DetectionOptions();
        IReadOnlyList<PreparedIntentRule> intents = profile.Intents
            .Select(intent => PrepareIntent(intent, profile))
            .ToArray();

        return new PreparedRuleBasedIntentDetector(effectiveOptions, intents, tokenizer);
    }

    private PreparedIntentRule PrepareIntent(IntentDefinition intent, BusinessProfile profile)
    {
        string intentText = TextCleaner.NormalizeForComparison(string.Join(" ", new[] { intent.Id, intent.Name, intent.Description ?? string.Empty }.Concat(intent.Examples)));
        IReadOnlyList<GlossaryTerm> relatedGlossaryTerms = RelatedGlossaryTerms(intentText, profile).ToArray();

        List<string> texts = new()
        {
            intent.Id,
            intent.Name,
            intent.Description ?? string.Empty
        };
        texts.AddRange(intent.Examples);
        texts.AddRange(relatedGlossaryTerms.Select(term => term.Term));

        string[] normalizedExamples = intent.Examples
            .Select(TextCleaner.NormalizeForComparison)
            .Where(example => example.Length > 0)
            .ToArray();
        HashSet<string> intentTokens = texts
            .SelectMany(tokenizer.Tokenize)
            .ToHashSet(StringComparer.Ordinal);
        HashSet<string> relatedGlossaryTermTokens = relatedGlossaryTerms
            .SelectMany(term => tokenizer.Tokenize(term.Term))
            .ToHashSet(StringComparer.Ordinal);

        return new PreparedIntentRule(intent.Id, normalizedExamples, intentTokens, relatedGlossaryTermTokens);
    }

    private IEnumerable<GlossaryTerm> RelatedGlossaryTerms(string intentText, BusinessProfile profile)
    {
        IReadOnlyList<string> intentTokens = tokenizer.Tokenize(intentText);

        foreach (GlossaryTerm term in profile.Glossary)
        {
            string normalizedTerm = TextCleaner.NormalizeForComparison(term.Term);
            if (normalizedTerm.Length > 0 && intentText.Contains(normalizedTerm, StringComparison.Ordinal))
            {
                yield return term;
                continue;
            }

            IReadOnlyList<string> meaningTokens = tokenizer.Tokenize(term.Meaning);
            if (intentTokens.Intersect(meaningTokens, StringComparer.Ordinal).Any())
            {
                yield return term;
            }
        }
    }

    private sealed class PreparedRuleBasedIntentDetector : IPreparedIntentDetector
    {
        private readonly DetectionOptions effectiveOptions;
        private readonly IReadOnlyList<PreparedIntentRule> intents;
        private readonly TextTokenizer tokenizer;

        public PreparedRuleBasedIntentDetector(
            DetectionOptions effectiveOptions,
            IReadOnlyList<PreparedIntentRule> intents,
            TextTokenizer tokenizer)
        {
            this.effectiveOptions = effectiveOptions;
            this.intents = intents;
            this.tokenizer = tokenizer;
        }

        public IntentSuggestion? Detect(string text)
        {
            string normalizedText = TextCleaner.NormalizeForComparison(text);
            if (normalizedText.Length == 0 || intents.Count == 0)
            {
                return null;
            }

            IReadOnlyList<string> messageTokens = tokenizer.Tokenize(text);
            IntentSuggestion? best = null;

            foreach (PreparedIntentRule intent in intents)
            {
                double score = ScoreIntent(normalizedText, messageTokens, intent);
                if (score >= effectiveOptions.LowConfidenceThreshold && (best is null || score > best.Confidence))
                {
                    best = new IntentSuggestion
                    {
                        IntentId = intent.IntentId,
                        Confidence = Clamp(score),
                        Source = IntentDetectionSource.Rule,
                        Reason = "Rule match"
                    };
                }
            }

            return best;
        }

        private static double ScoreIntent(string normalizedText, IReadOnlyList<string> messageTokens, PreparedIntentRule intent)
        {
            foreach (string example in intent.NormalizedExamples)
            {
                if (normalizedText.Contains(example, StringComparison.Ordinal))
                {
                    return ExactExampleMatchConfidence;
                }
            }

            if (intent.IntentTokens.Count == 0 || messageTokens.Count == 0)
            {
                return 0d;
            }

            int matches = messageTokens.Intersect(intent.IntentTokens, StringComparer.Ordinal).Count();
            if (matches == 0)
            {
                return 0d;
            }

            double ratio = (double)matches / intent.IntentTokens.Count;
            double score = ratio >= StrongTokenMatchRatio ? StrongTokenMatchConfidence : BaseTokenMatchConfidence * ratio;
            if (messageTokens.Intersect(intent.RelatedGlossaryTermTokens, StringComparer.Ordinal).Any())
            {
                score += GlossaryBoost;
            }

            return Clamp(score);
        }
    }

    private sealed record PreparedIntentRule(
        string IntentId,
        IReadOnlyList<string> NormalizedExamples,
        IReadOnlySet<string> IntentTokens,
        IReadOnlySet<string> RelatedGlossaryTermTokens);

    private static double Clamp(double value)
    {
        return Math.Max(0d, Math.Min(1d, value));
    }
}
