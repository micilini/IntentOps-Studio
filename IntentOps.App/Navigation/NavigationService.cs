using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.Navigation;

public sealed class NavigationService : INavigationService
{
    private readonly IServiceProvider serviceProvider;
    private readonly ILogger<NavigationService> logger;

    public NavigationService(IServiceProvider serviceProvider, ILogger<NavigationService> logger)
    {
        this.serviceProvider = serviceProvider;
        this.logger = logger;
    }

    public ObservableObject? CurrentViewModel { get; private set; }

    public event EventHandler<NavigationRequestedEventArgs>? NavigationRequested;
    public event EventHandler? CurrentChanged;

    public async Task NavigateToAsync<TViewModel>(object? parameters = null, CancellationToken cancellationToken = default)
        where TViewModel : ObservableObject
    {
        ObservableObject? previousViewModel = CurrentViewModel;
        Type targetViewModelType = typeof(TViewModel);

        if (parameters is null && previousViewModel?.GetType() == targetViewModelType)
        {
            return;
        }

        if (previousViewModel is not null)
        {
            NavigationRequestedEventArgs args = new(previousViewModel.GetType(), targetViewModelType);
            NavigationRequested?.Invoke(this, args);

            if (args.Cancel)
            {
                return;
            }
        }

        ObservableObject nextViewModel = serviceProvider.GetRequiredService<TViewModel>();
        NavigationContext context = new(previousViewModel?.GetType(), targetViewModelType, parameters);

        CurrentViewModel = nextViewModel;
        CurrentChanged?.Invoke(this, EventArgs.Empty);

        if (previousViewModel is IDisposable disposable)
        {
            disposable.Dispose();
        }

        if (nextViewModel is IAsyncInitializable initializable)
        {
            await initializable.InitializeAsync(context, cancellationToken);
        }
    }

    public void NavigateTo<TViewModel>(object? parameters = null)
        where TViewModel : ObservableObject
    {
        _ = NavigateToAndLogAsync<TViewModel>(parameters);
    }

    private async Task NavigateToAndLogAsync<TViewModel>(object? parameters)
        where TViewModel : ObservableObject
    {
        try
        {
            await NavigateToAsync<TViewModel>(parameters);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Navigation to {ViewModel} failed.", typeof(TViewModel).Name);
        }
    }
}
