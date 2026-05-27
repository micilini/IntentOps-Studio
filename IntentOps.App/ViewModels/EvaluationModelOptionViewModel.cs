using IntentOps.App.Utilities;
using IntentOps.Core.Training;

namespace IntentOps.App.ViewModels;

public sealed class EvaluationModelOptionViewModel
{
    public EvaluationModelOptionViewModel(ModelHistoryRun run)
    {
        Run = run;
    }

    public ModelHistoryRun Run { get; }
    public string ModelId => Run.ModelId;
    public string ModelFamilyName => Run.ModelFamilyName;
    public string DatasetId => Run.DatasetId;
    public string DatasetDisplayName => Run.DatasetDisplayName;
    public string CreatedAtText => Run.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
    public string DisplayName => $"{Run.ModelFamilyName} - {Run.DatasetDisplayName} - {Run.ModelId}";
    public string DisplayNamePreview => TextPreview.Ellipsize(DisplayName, 80);
    public string ModelNamePreview => TextPreview.Ellipsize(Run.ModelFamilyName, 30);
    public string DatasetNamePreview => TextPreview.Ellipsize(Run.DatasetDisplayName, 30);
}
