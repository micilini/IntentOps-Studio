using IntentOps.Contracts.Models;

namespace IntentOps.Contracts.Abstractions;

public interface ISettingsRepository
{
    Task<UserSettings> LoadAsync(CancellationToken ct);
    Task SaveAsync(UserSettings settings, CancellationToken ct);
}
