namespace IntentOps.Core.Normalization;

internal static class StopMessagePhrases
{
    private static readonly IReadOnlySet<string> Portuguese = BuildSet(
        "oi",
        "ola",
        "olá",
        "bom dia",
        "boa tarde",
        "boa noite",
        "obrigado",
        "obrigada",
        "valeu",
        "tchau",
        "ok",
        "okay",
        "sim",
        "nao",
        "não",
        "tudo bem",
        "blz",
        "beleza",
        "ahh",
        "hmm",
        "uhum",
        "certo");

    private static readonly IReadOnlySet<string> English = BuildSet(
        "hi",
        "hello",
        "hey",
        "good morning",
        "good afternoon",
        "good evening",
        "thanks",
        "thank you",
        "thx",
        "bye",
        "ok",
        "okay",
        "yes",
        "no",
        "alright",
        "cool");

    private static readonly IReadOnlySet<string> Spanish = BuildSet(
        "hola",
        "buenos dias",
        "buenas tardes",
        "buenas noches",
        "gracias",
        "adios",
        "ok",
        "si",
        "no",
        "vale");

    public static IReadOnlySet<string> ForLanguage(string? language)
    {
        string normalized = TextCleaner.NormalizeForComparison(language);
        return normalized switch
        {
            "en" or "en-us" => English,
            "es" or "es-es" => Spanish,
            _ => Portuguese
        };
    }

    public static bool Contains(string? language, string? text)
    {
        string normalizedText = TextCleaner.NormalizeForComparison(text);
        return normalizedText.Length > 0 && ForLanguage(language).Contains(normalizedText);
    }

    private static IReadOnlySet<string> BuildSet(params string[] phrases)
    {
        return phrases
            .Select(TextCleaner.NormalizeForComparison)
            .ToHashSet(StringComparer.Ordinal);
    }
}
