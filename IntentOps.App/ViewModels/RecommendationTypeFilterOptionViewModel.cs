using IntentOps.Contracts.Enums;

namespace IntentOps.App.ViewModels;

public sealed class RecommendationTypeFilterOptionViewModel
{
    public RecommendationTypeFilterOptionViewModel(string label, RecommendationType? type)
    {
        Label = label;
        Type = type;
    }

    public string Label { get; }
    public RecommendationType? Type { get; }
}
