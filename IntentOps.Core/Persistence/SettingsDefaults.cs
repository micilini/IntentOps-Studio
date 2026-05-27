using IntentOps.Contracts.Options;

namespace IntentOps.Core.Persistence;

public static class SettingsDefaults
{
    public const int SchemaVersion = DefaultValues.SettingsSchemaVersion;
    public const string PreferredLanguage = "en-US";
    public const double TrainTestSplit = DefaultValues.TrainTestSplitFraction;
    public const int RandomSeed = DefaultValues.TrainingSeed;
    public const int MinimumUsefulMessageLength = DefaultValues.MinimumUsefulMessageLength;
    public const int MinimumSamplesPerIntent = DefaultValues.MinimumSamplesPerIntentForTraining;
    public const int RecentProjectsLimit = DefaultValues.RecentProjectsLimit;
}
