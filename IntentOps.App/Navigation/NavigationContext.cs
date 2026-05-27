namespace IntentOps.App.Navigation;

public sealed class NavigationContext
{
    public NavigationContext(
        Type? sourceViewModelType,
        Type targetViewModelType,
        object? parameters)
    {
        SourceViewModelType = sourceViewModelType;
        TargetViewModelType = targetViewModelType;
        Parameters = parameters;
    }

    public Type? SourceViewModelType { get; }

    public Type TargetViewModelType { get; }

    public object? Parameters { get; }

    public TParameters? GetParameters<TParameters>()
        where TParameters : class
    {
        return Parameters as TParameters;
    }
}
