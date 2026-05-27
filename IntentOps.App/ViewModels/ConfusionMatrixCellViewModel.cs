using CommunityToolkit.Mvvm.ComponentModel;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class ConfusionMatrixCellViewModel : ObservableObject
{
    public ConfusionMatrixCellViewModel(ConfusionMatrixCell cell, int maxCount)
    {
        ActualIntent = cell.ActualIntent;
        PredictedIntent = cell.PredictedIntent;
        Count = cell.Count;
        CountText = cell.Count.ToString();
        IsCorrect = cell.IsCorrect;
        Intensity = maxCount <= 0 ? 0d : Math.Clamp((double)cell.Count / maxCount, 0d, 1d);
        Tooltip = $"{ActualIntent} predicted as {PredictedIntent}: {Count}";
    }

    public string ActualIntent { get; }
    public string PredictedIntent { get; }
    public int Count { get; }
    public string CountText { get; }
    public bool IsCorrect { get; }
    public double Intensity { get; }
    public string Tooltip { get; }
}
