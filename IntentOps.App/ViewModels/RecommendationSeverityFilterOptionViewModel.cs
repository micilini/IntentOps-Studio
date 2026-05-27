using IntentOps.Contracts.Enums;

namespace IntentOps.App.ViewModels;

public sealed class RecommendationSeverityFilterOptionViewModel
{
    public RecommendationSeverityFilterOptionViewModel(string label, RecommendationSeverity? severity)
    {
        Label = label;
        Severity = severity;
    }

    public string Label { get; }
    public RecommendationSeverity? Severity { get; }
}
