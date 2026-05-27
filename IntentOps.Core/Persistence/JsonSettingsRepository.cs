using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Core.Persistence;

public sealed class JsonSettingsRepository : ISettingsRepository
{
    private readonly IAppPathProvider _paths;

    public JsonSettingsRepository(IAppPathProvider paths)
    {
        _paths = paths;
    }

    public async Task<UserSettings> LoadAsync(CancellationToken ct)
    {
        _paths.EnsureDirectories();
        UserSettings settings = await JsonFileStorage.LoadOrDefaultAsync(_paths.SettingsFilePath, static () => new UserSettings(), ct);
        return Normalize(settings);
    }

    public Task SaveAsync(UserSettings settings, CancellationToken ct)
    {
        _paths.EnsureDirectories();
        UserSettings normalized = Normalize(settings);
        normalized.LoggingEnabled = normalized.EnableDebugLogging;
        return JsonFileStorage.SaveAsync(_paths.SettingsFilePath, normalized, ct);
    }

    private static UserSettings Normalize(UserSettings settings)
    {
        settings.SettingsSchemaVersion = settings.SettingsSchemaVersion <= 0 ? SettingsDefaults.SchemaVersion : settings.SettingsSchemaVersion;
        settings.PreferredLanguage = string.IsNullOrWhiteSpace(settings.PreferredLanguage) ? SettingsDefaults.PreferredLanguage : settings.PreferredLanguage.Trim();
        settings.TrainTestSplit = double.IsNaN(settings.TrainTestSplit) || double.IsInfinity(settings.TrainTestSplit)
            ? SettingsDefaults.TrainTestSplit
            : Math.Clamp(settings.TrainTestSplit, 0.05d, 0.5d);
        settings.RandomSeed = settings.RandomSeed <= 0 ? SettingsDefaults.RandomSeed : settings.RandomSeed;
        settings.MinimumUsefulMessageLength = settings.MinimumUsefulMessageLength <= 0 ? SettingsDefaults.MinimumUsefulMessageLength : Math.Clamp(settings.MinimumUsefulMessageLength, 1, 50);
        settings.MinimumSamplesPerIntent = settings.MinimumSamplesPerIntent <= 0 ? SettingsDefaults.MinimumSamplesPerIntent : Math.Clamp(settings.MinimumSamplesPerIntent, 1, 100);
        settings.RecentProjectsLimit = settings.RecentProjectsLimit <= 0 ? SettingsDefaults.RecentProjectsLimit : Math.Clamp(settings.RecentProjectsLimit, 1, 50);
        return settings;
    }
}
