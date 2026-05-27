using System.Windows.Input;

namespace IntentOps.App.ViewModels;

public sealed class DashboardStepViewModel
{
    public required int Index { get; init; }
    public required string Title { get; init; }
    public required string Status { get; init; }
    public required string Metric { get; init; }
    public required string Description { get; init; }
    public required string ActionLabel { get; init; }
    public required string Icon { get; init; }
    public required bool IsReady { get; init; }
    public required bool NeedsAttention { get; init; }
    public required bool IsMissing { get; init; }
    public required bool CanExecute { get; init; }
    public ICommand? Command { get; init; }
}
