using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Contracts.Abstractions;

public interface IIntentDetector
{
    IntentSuggestion? Detect(string text, BusinessProfile profile, DetectionOptions? options = null);
}
