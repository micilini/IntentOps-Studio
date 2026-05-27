using CommunityToolkit.Mvvm.ComponentModel;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public partial class RoutingRuleEditViewModel : ObservableObject
{
    public RoutingRuleEditViewModel()
    {
    }

    public RoutingRuleEditViewModel(RoutingRule rule)
    {
        Intent = rule.Intent;
        Priority = rule.Priority;
        RecommendedAction = rule.RecommendedAction;
    }

    [ObservableProperty]
    private string intent = string.Empty;

    [ObservableProperty]
    private RoutingPriority priority = RoutingPriority.Medium;

    [ObservableProperty]
    private string recommendedAction = string.Empty;

    public RoutingRule ToModel()
    {
        return new RoutingRule
        {
            Intent = Intent.Trim(),
            Priority = Priority,
            RecommendedAction = RecommendedAction.Trim()
        };
    }
}
