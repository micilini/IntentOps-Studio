namespace IntentOps.Core.Detection;

public sealed class TfIdfVectorizer
{
    private readonly TextTokenizer tokenizer = new();

    public TfIdfModel Fit(IReadOnlyList<string> documents)
    {
        Dictionary<string, int> vocabulary = new(StringComparer.Ordinal);
        Dictionary<string, int> documentFrequency = new(StringComparer.Ordinal);

        foreach (string document in documents)
        {
            IReadOnlyList<string> tokens = tokenizer.Tokenize(document);
            foreach (string token in tokens)
            {
                if (!vocabulary.ContainsKey(token))
                {
                    vocabulary[token] = vocabulary.Count;
                }

                documentFrequency[token] = documentFrequency.TryGetValue(token, out int count) ? count + 1 : 1;
            }
        }

        int documentCount = documents.Count;
        Dictionary<string, double> inverseDocumentFrequency = new(StringComparer.Ordinal);
        foreach (string token in vocabulary.Keys)
        {
            int frequency = documentFrequency[token];
            inverseDocumentFrequency[token] = Math.Log((documentCount + 1d) / (frequency + 1d)) + 1d;
        }

        return new TfIdfModel
        {
            Vocabulary = vocabulary,
            InverseDocumentFrequency = inverseDocumentFrequency
        };
    }

    public IReadOnlyDictionary<string, double> Transform(TfIdfModel model, string document)
    {
        IReadOnlyList<string> tokens = tokenizer.Tokenize(document)
            .Where(model.Vocabulary.ContainsKey)
            .ToArray();
        if (tokens.Count == 0)
        {
            return new Dictionary<string, double>(StringComparer.Ordinal);
        }

        Dictionary<string, double> vector = new(StringComparer.Ordinal);
        foreach (string token in tokens)
        {
            vector[token] = vector.TryGetValue(token, out double count) ? count + 1d : 1d;
        }

        foreach (string token in vector.Keys.ToArray())
        {
            vector[token] = vector[token] / tokens.Count * model.InverseDocumentFrequency[token];
        }

        double magnitude = Math.Sqrt(vector.Values.Sum(value => value * value));
        if (magnitude > 0d)
        {
            foreach (string token in vector.Keys.ToArray())
            {
                vector[token] /= magnitude;
            }
        }

        return vector;
    }

    public double CosineSimilarity(IReadOnlyDictionary<string, double> left, IReadOnlyDictionary<string, double> right)
    {
        if (left.Count == 0 || right.Count == 0)
        {
            return 0d;
        }

        double dot = 0d;
        foreach ((string token, double value) in left)
        {
            if (right.TryGetValue(token, out double rightValue))
            {
                dot += value * rightValue;
            }
        }

        return Math.Max(0d, Math.Min(1d, dot));
    }
}

public sealed class TfIdfModel
{
    public required IReadOnlyDictionary<string, int> Vocabulary { get; init; }
    public required IReadOnlyDictionary<string, double> InverseDocumentFrequency { get; init; }
}
