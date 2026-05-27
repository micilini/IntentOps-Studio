namespace IntentOps.App.Navigation;

public sealed class NavigationRequestedEventArgs : EventArgs
{
    public NavigationRequestedEventArgs(Type sourceViewModelType, Type targetViewModelType)
    {
        SourceViewModelType = sourceViewModelType;
        TargetViewModelType = targetViewModelType;
    }

    public Type SourceViewModelType { get; }
    public Type TargetViewModelType { get; }
    public bool Cancel { get; set; }
}
