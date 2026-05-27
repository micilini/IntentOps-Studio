namespace IntentOps.App.ViewModels;

public sealed class DashboardMetricCardViewModel
{
    public required string Title { get; init; }
    public required string Value { get; init; }
    public required string Caption { get; init; }
    public required string Icon { get; init; }
    public required string Severity { get; init; }
}
