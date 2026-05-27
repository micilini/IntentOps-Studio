using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Contracts.Abstractions;

public interface IUsefulMessageFilter
{
    bool IsUseful(NormalizedMessage message, BusinessProfile? profile, DetectionOptions? options = null);
}
