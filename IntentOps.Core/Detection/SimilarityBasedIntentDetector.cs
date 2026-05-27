using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Normalization;

namespace IntentOps.Core.Detection;

public sealed class SimilarityBasedIntentDetector
{
    private readonly TfIdfVectorizer vectorizer = new();

    public PreparedSimilarityIntentDetector Prepare(BusinessProfile profile)
    {
        List<ExampleDocument> examples = profile.Intents
            .SelectMany(intent => intent.Examples.Select(example => new ExampleDocument(intent.Id, example)))
            .Where(example => !string.IsNullOrWhiteSpace(example.Text))
            .ToList();

        if (profile.Intents.Count == 0 || examples.Count == 0)
        {
            return PreparedSimilarityIntentDetector.Empty(vectorizer);
        }

        TfIdfModel model = vectorizer.Fit(examples.Select(example => example.Text).ToArray());
        List<PreparedExampleDocument> preparedExamples = examples
            .Select(example => new PreparedExampleDocument(
                example.IntentId,
                vectorizer.Transform(model, example.Text)))
            .Where(example => example.Vector.Count > 0)
            .ToList();

        return new PreparedSimilarityIntentDetector(vectorizer, model, preparedExamples);
    }

    public IntentSuggestion? Detect(string text, BusinessProfile profile, DetectionOptions? options = null)
    {
        return Prepare(profile).Detect(text, options);
    }

    private sealed record ExampleDocument(string IntentId, string Text);

    internal sealed record PreparedExampleDocument(string IntentId, IReadOnlyDictionary<string, double> Vector);

    public sealed class PreparedSimilarityIntentDetector
    {
        private readonly TfIdfVectorizer vectorizer;
        private readonly TfIdfModel? model;
        private readonly IReadOnlyList<PreparedExampleDocument> examples;

        internal PreparedSimilarityIntentDetector(
            TfIdfVectorizer vectorizer,
            TfIdfModel? model,
            IReadOnlyList<PreparedExampleDocument> examples)
        {
            this.vectorizer = vectorizer;
            this.model = model;
            this.examples = examples;
        }

        internal static PreparedSimilarityIntentDetector Empty(TfIdfVectorizer vectorizer)
        {
            return new PreparedSimilarityIntentDetector(vectorizer, null, Array.Empty<PreparedExampleDocument>());
        }

        public IntentSuggestion? Detect(string text, DetectionOptions? options = null)
        {
            DetectionOptions effectiveOptions = options ?? new DetectionOptions();
            if (model is null || examples.Count == 0 || TextCleaner.Clean(text).Length == 0)
            {
                return null;
            }

            IReadOnlyDictionary<string, double> messageVector = vectorizer.Transform(model, text);
            if (messageVector.Count == 0)
            {
                return null;
            }

            IntentSuggestion? best = null;
            foreach (PreparedExampleDocument example in examples)
            {
                double score = vectorizer.CosineSimilarity(messageVector, example.Vector);
                if (score >= effectiveOptions.LowConfidenceThreshold && (best is null || score > best.Confidence))
                {
                    best = new IntentSuggestion
                    {
                        IntentId = example.IntentId,
                        Confidence = score,
                        Source = IntentDetectionSource.Similarity,
                        Reason = "Similarity match"
                    };
                }
            }

            return best;
        }
    }
}
