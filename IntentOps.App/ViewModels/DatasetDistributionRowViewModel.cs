using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class DatasetDistributionRowViewModel
{
    public DatasetDistributionRowViewModel(DatasetIntentDistribution distribution)
    {
        IntentId = distribution.IntentId;
        SampleCount = distribution.SampleCount;
        Percentage = distribution.Percentage;
        PercentageText = $"{distribution.Percentage:0.0}%";
    }

    public string IntentId { get; }
    public int SampleCount { get; }
    public double Percentage { get; }
    public string PercentageText { get; }
}
