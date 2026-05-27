using System.Globalization;
using System.Text;

namespace IntentOps.Core.Normalization;

public static class TextCleaner
{
    public static string Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        StringBuilder builder = new();
        bool previousWasWhiteSpace = true;

        foreach (char character in text)
        {
            if (IsZeroWidth(character) || char.IsControl(character) && !char.IsWhiteSpace(character))
            {
                continue;
            }

            if (char.IsWhiteSpace(character))
            {
                if (!previousWasWhiteSpace)
                {
                    builder.Append(' ');
                    previousWasWhiteSpace = true;
                }

                continue;
            }

            builder.Append(character);
            previousWasWhiteSpace = false;
        }

        return builder.ToString().Trim();
    }

    public static string NormalizeForComparison(string? text)
    {
        string cleaned = Clean(text);
        if (cleaned.Length == 0)
        {
            return string.Empty;
        }

        string normalized = cleaned.Normalize(NormalizationForm.FormD);
        StringBuilder builder = new();

        foreach (char character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(character));
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    private static bool IsZeroWidth(char character)
    {
        return character is '\u200B' or '\u200C' or '\u200D' or '\uFEFF';
    }
}
