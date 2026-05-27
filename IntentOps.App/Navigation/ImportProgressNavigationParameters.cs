using IntentOps.Contracts.Enums;

namespace IntentOps.App.Navigation;

public sealed record ImportProgressNavigationParameters(
    string FilePath,
    ImportSourceFormat SourceFormat,
    bool DetectIntentsAutomatically);
