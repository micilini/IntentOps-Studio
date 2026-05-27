namespace IntentOps.App.ViewModels;

public sealed class ConfidenceFilterOptionViewModel
{
    public ConfidenceFilterOptionViewModel(string label, double? min, double? max)
    {
        Label = label;
        Min = min;
        Max = max;
    }

    public string Label { get; }
    public double? Min { get; }
    public double? Max { get; }
}
