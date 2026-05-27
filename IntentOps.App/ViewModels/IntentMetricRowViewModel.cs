using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class IntentMetricRowViewModel
{
    public IntentMetricRowViewModel(PerIntentMetric metric)
    {
        Intent = metric.Intent;
        PrecisionText = metric.Precision.ToString("P1");
        RecallText = metric.Recall.ToString("P1");
        F1Text = metric.F1.ToString("P1");
        Support = metric.Support;
    }

    public string Intent { get; }
    public string PrecisionText { get; }
    public string RecallText { get; }
    public string F1Text { get; }
    public int Support { get; }
}
