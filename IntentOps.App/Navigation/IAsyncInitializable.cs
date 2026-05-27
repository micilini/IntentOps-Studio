namespace IntentOps.App.Navigation;

public interface IAsyncInitializable
{
    Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken);
}
