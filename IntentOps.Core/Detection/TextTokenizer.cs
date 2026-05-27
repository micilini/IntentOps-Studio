using System.Globalization;
using System.Text;

namespace IntentOps.Core.Detection;

public sealed class TextTokenizer
{
    private const int MinimumTokenLength = 2;

    public IReadOnlyList<string> Tokenize(string? text)
    {
        string normalized = Normalize(text);
        if (normalized.Length == 0)
        {
            return Array.Empty<string>();
        }

        List<string> tokens = new();
        StringBuilder current = new();
        foreach (char character in normalized)
        {
            if (char.IsLetterOrDigit(character))
            {
                current.Append(character);
                continue;
            }

            AddToken(tokens, current);
        }

        AddToken(tokens, current);
        return tokens.Distinct(StringComparer.Ordinal).ToArray();
    }

    private static void AddToken(ICollection<string> tokens, StringBuilder current)
    {
        if (current.Length >= MinimumTokenLength)
        {
            tokens.Add(current.ToString());
        }

        current.Clear();
    }

    private static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        string decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder builder = new();
        foreach (char character in decomposed)
        {
            if (IsInvisible(character) || CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            builder.Append(character);
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static bool IsInvisible(char character)
    {
        return character is '\u200B' or '\u200C' or '\u200D' or '\uFEFF';
    }
}
