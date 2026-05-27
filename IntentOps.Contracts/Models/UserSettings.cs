namespace IntentOps.Contracts.Models;

public sealed class UserSettings
{
    public int SettingsSchemaVersion { get; set; } = 1;
    public string PreferredLanguage { get; set; } = "en-US";
    public string? LastOpenedProjectId { get; set; }
    public double TrainTestSplit { get; set; } = 0.2;
    public int RandomSeed { get; set; } = 42;
    public int MinimumUsefulMessageLength { get; set; } = 3;
    public int MinimumSamplesPerIntent { get; set; } = 3;
    public bool AutoDetectSourceFormat { get; set; } = true;
    public bool IgnoreShortMessages { get; set; } = true;
    public bool EnableDebugLogging { get; set; } = true;
    public bool LoggingEnabled { get; set; } = true;
    public int RecentProjectsLimit { get; set; } = 10;
}
