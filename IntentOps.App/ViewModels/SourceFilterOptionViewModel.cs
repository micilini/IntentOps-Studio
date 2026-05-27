using IntentOps.Contracts.Enums;

namespace IntentOps.App.ViewModels;

public sealed class SourceFilterOptionViewModel
{
    public SourceFilterOptionViewModel(string label, IntentDetectionSource? source)
    {
        Label = label;
        Source = source;
    }

    public string Label { get; }
    public IntentDetectionSource? Source { get; }
}
