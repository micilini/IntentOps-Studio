using System.Globalization;
using System.Text;

namespace IntentOps.Core.Recommendations;

public sealed class RecommendationTextAnalyzer
{
    private const int MinimumTokenLength = 3;

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "eu", "voce", "meu", "minha", "meus", "minhas", "de", "da", "do", "das", "dos", "para", "por", "com", "sem", "que", "quero", "queria", "preciso", "pode", "tenho", "estou", "nao", "sim", "oi", "ola",
        "me", "mine", "you", "your", "the", "an", "for", "of", "with", "without", "want", "need", "can", "could", "please", "hello", "yes", "no"
    };

    public string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        string normalized = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder builder = new();
        bool previousSpace = false;
        foreach (char character in normalized)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                previousSpace = false;
                continue;
            }

            if (!previousSpace)
            {
                builder.Append(' ');
                previousSpace = true;
            }
        }

        return builder.ToString().Trim();
    }

    public IReadOnlyList<string> Tokenize(string? text)
    {
        return Normalize(text)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(token => token.Length >= MinimumTokenLength && !StopWords.Contains(token))
            .ToArray();
    }

    public IReadOnlyDictionary<string, int> CountTerms(IEnumerable<string> texts)
    {
        Dictionary<string, int> counts = new(StringComparer.Ordinal);
        foreach (string token in texts.SelectMany(Tokenize))
        {
            counts[token] = counts.TryGetValue(token, out int current) ? current + 1 : 1;
        }

        return counts;
    }

    public double Jaccard(IEnumerable<string> left, IEnumerable<string> right)
    {
        HashSet<string> leftSet = left.ToHashSet(StringComparer.Ordinal);
        HashSet<string> rightSet = right.ToHashSet(StringComparer.Ordinal);
        if (leftSet.Count == 0 || rightSet.Count == 0)
        {
            return 0d;
        }

        int intersection = leftSet.Intersect(rightSet).Count();
        int union = leftSet.Union(rightSet).Count();
        return union == 0 ? 0d : (double)intersection / union;
    }
}
