using System.Collections.ObjectModel;
using IntentOps.App.Utilities;
using IntentOps.Core.Training;

namespace IntentOps.App.ViewModels;

public sealed class ModelFamilyViewModel
{
    public ModelFamilyViewModel(ModelHistoryFamily family)
    {
        Family = family;
        foreach (ModelHistoryRun run in family.Runs)
        {
            Runs.Add(new ModelTrainingRunViewModel(run));
        }
    }

    public ModelHistoryFamily Family { get; }
    public string ModelFamilyId => Family.ModelFamilyId;
    public string ModelFamilyName => Family.ModelFamilyName;
    public ObservableCollection<ModelTrainingRunViewModel> Runs { get; } = new();
    public int RunCount => Runs.Count;
    public ModelTrainingRunViewModel? LatestRun => Runs.FirstOrDefault();
    public string SummaryText => $"{RunCount} training run(s)";
    public string TrainedDatasetsText => string.Join(", ", Runs.Select(run => run.DatasetDisplayName).Distinct(StringComparer.Ordinal));
    public string LatestAccuracyText => LatestRun?.AccuracyText ?? "-";
    public string LatestMacroF1Text => LatestRun?.MacroF1Text ?? "-";
    public string ModelFamilyNamePreview => TextPreview.Ellipsize(ModelFamilyName, 30);
    public string TrainedDatasetsPreview => TextPreview.Ellipsize(TrainedDatasetsText, 80);
}
