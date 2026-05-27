using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class GapEntryViewModel
{
    public GapEntryViewModel(GapEntry gap)
    {
        Text = gap.Text;
        SuggestedIntent = gap.SuggestedIntent ?? "Unknown";
        ConfidenceText = gap.Confidence.HasValue ? gap.Confidence.Value.ToString("P1") : "-";
        Reason = gap.Reason ?? "Gap detected.";
    }

    public string Text { get; }
    public string SuggestedIntent { get; }
    public string ConfidenceText { get; }
    public string Reason { get; }
    public string UnknownSamplePreview => IntentOps.App.Utilities.TextPreview.Ellipsize(Text, 420);
    public string ReasonPreview => IntentOps.App.Utilities.TextPreview.Ellipsize(Reason, 360);
    public string SuggestedIntentPreview => IntentOps.App.Utilities.TextPreview.Ellipsize(SuggestedIntent, 30);
}
