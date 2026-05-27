namespace IntentOps.Contracts.Options;

public static class DefaultValues
{
    public const string DefaultLanguage = "pt-BR";
    public const int MaxRecentProjects = 10;
    public const int MinimumReviewedSamplesForTraining = 20;
    public const double LowConfidenceThreshold = 0.55;
    public const double MediumConfidenceThreshold = 0.75;
    public const double HighConfidenceThreshold = 0.9;
    public const double TrainTestSplitFraction = 0.2;
    public const int MaximumTrainingIterations = 100;
    public const int TrainingSeed = 42;
    public const int MinimumSamplesPerIntentForTraining = 3;
    public const string DefaultModelIdPrefix = "intent-classifier";
    public const string DefaultTrainerName = "SdcaMaximumEntropy";
    public const int SettingsSchemaVersion = 1;
    public const int MinimumUsefulMessageLength = 3;
    public const int RecentProjectsLimit = 10;
    public const bool AutoDetectSourceFormat = true;
    public const bool IgnoreShortMessages = true;
    public const bool EnableDebugLogging = true;
}
