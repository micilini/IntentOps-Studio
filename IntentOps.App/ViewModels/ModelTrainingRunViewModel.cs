using IntentOps.App.Utilities;
using IntentOps.Core.Training;

namespace IntentOps.App.ViewModels;

public sealed class ModelTrainingRunViewModel
{
    public ModelTrainingRunViewModel(ModelHistoryRun run)
    {
        Run = run;
    }

    public ModelHistoryRun Run { get; }
    public string ModelId => Run.ModelId;
    public string ModelFamilyId => Run.ModelFamilyId;
    public string ModelFamilyName => Run.ModelFamilyName;
    public string DatasetId => Run.DatasetId;
    public string DatasetDisplayName => Run.DatasetDisplayName;
    public string CreatedAtText => Run.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
    public string AccuracyText => Run.Metrics.Accuracy.ToString("P1");
    public string MacroF1Text => Run.Metrics.MacroF1.ToString("P1");
    public string MicroF1Text => Run.Metrics.MicroF1.ToString("P1");
    public string LogLossText => Run.Metrics.LogLoss.ToString("0.000");
    public string SummaryText => $"{DatasetDisplayName} - {AccuracyText} accuracy - {MacroF1Text} Macro F1";
    public string DatasetDisplayNamePreview => TextPreview.Ellipsize(DatasetDisplayName, 30);
    public string ModelFamilyNamePreview => TextPreview.Ellipsize(ModelFamilyName, 30);
}
