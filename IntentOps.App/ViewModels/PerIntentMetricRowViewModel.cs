using CommunityToolkit.Mvvm.ComponentModel;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class PerIntentMetricRowViewModel : ObservableObject
{
    public PerIntentMetricRowViewModel(PerIntentMetric metric)
    {
        Intent = metric.Intent;
        PrecisionText = FormatPercent(metric.Precision);
        RecallText = FormatPercent(metric.Recall);
        F1Text = FormatPercent(metric.F1);
        SupportText = metric.Support.ToString();
        Status = metric.Status ?? "Unknown";
        IsLowData = metric.IsLowData;
    }

    public string Intent { get; }
    public string PrecisionText { get; }
    public string RecallText { get; }
    public string F1Text { get; }
    public string SupportText { get; }
    public string Status { get; }
    public bool IsLowData { get; }

    private static string FormatPercent(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value) ? "0.0%" : value.ToString("P1");
    }
}
