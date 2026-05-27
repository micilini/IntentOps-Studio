using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace IntentOps.App.ViewModels;

public sealed class ConfusionMatrixRowViewModel : ObservableObject
{
    public ConfusionMatrixRowViewModel(string actualIntent, IEnumerable<ConfusionMatrixCellViewModel> cells)
    {
        ActualIntent = actualIntent;
        Cells = new ObservableCollection<ConfusionMatrixCellViewModel>(cells);
    }

    public string ActualIntent { get; }
    public ObservableCollection<ConfusionMatrixCellViewModel> Cells { get; }
}
