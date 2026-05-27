using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Core.Normalization;

public sealed class UsefulMessageFilter : IUsefulMessageFilter
{
    public bool IsUseful(NormalizedMessage message, BusinessProfile? profile, DetectionOptions? options = null)
    {
        DetectionOptions effectiveOptions = options ?? new DetectionOptions();
        string text = TextCleaner.Clean(message.Text);

        if (text.Length == 0)
        {
            return false;
        }

        if (effectiveOptions.IgnoreNonCustomerMessages && message.Sender != SenderKind.Customer)
        {
            return false;
        }

        if (text.Length < effectiveOptions.MinimumUsefulMessageLength)
        {
            return false;
        }

        if (!effectiveOptions.AllowLongUsefulMessages && text.Length > effectiveOptions.MaximumUsefulMessageLength)
        {
            return false;
        }

        if (effectiveOptions.IgnorePunctuationOnlyMessages && !HasLetterOrDigit(text))
        {
            return false;
        }

        string language = profile?.Business.Language ?? "pt-BR";
        if (effectiveOptions.IgnoreStopMessages && StopMessagePhrases.Contains(language, text))
        {
            return false;
        }

        return true;
    }

    private static bool HasLetterOrDigit(string text)
    {
        foreach (char character in text)
        {
            if (char.IsLetterOrDigit(character))
            {
                return true;
            }
        }

        return false;
    }
}
