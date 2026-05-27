using IntentOps.Contracts.Models;

namespace IntentOps.Core.Detection;

public interface IPreparedIntentDetector
{
    IntentSuggestion? Detect(string text);
}
