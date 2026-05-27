using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Core.Detection;

public interface IBatchIntentDetector : IIntentDetector
{
    IPreparedIntentDetector Prepare(BusinessProfile profile, DetectionOptions? options = null);
}
