using System.Windows.Input;

namespace IntentOps.App.ViewModels;

public sealed class NavigationActionViewModel
{
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string Icon { get; init; }
    public required bool IsEnabled { get; init; }
    public ICommand? Command { get; init; }
}
