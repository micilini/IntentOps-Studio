using CommunityToolkit.Mvvm.ComponentModel;

namespace IntentOps.App.Navigation;

public interface INavigationService
{
    ObservableObject? CurrentViewModel { get; }

    event EventHandler<NavigationRequestedEventArgs>? NavigationRequested;
    event EventHandler? CurrentChanged;

    Task NavigateToAsync<TViewModel>(object? parameters = null, CancellationToken cancellationToken = default)
        where TViewModel : ObservableObject;

    void NavigateTo<TViewModel>(object? parameters = null)
        where TViewModel : ObservableObject;
}
