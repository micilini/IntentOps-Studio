using IntentOps.App.Utilities;
using IntentOps.Core.Datasets;

namespace IntentOps.App.ViewModels;

public sealed class DatasetHistoryItemViewModel
{
    public DatasetHistoryItemViewModel(DatasetHistoryItem item)
    {
        Item = item;
    }

    public DatasetHistoryItem Item { get; }
    public string DatasetId => Item.DatasetId;
    public string DisplayName => Item.DisplayName;
    public string FilePath => Item.FilePath;
    public int SampleCount => Item.SampleCount;
    public int IntentCount => Item.IntentCount;
    public string Language => Item.Language;
    public string CreatedAtText => Item.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
    public string SummaryText => $"{Item.SampleCount} samples - {Item.IntentCount} intents - {Item.Language}";
    public string DisplayNamePreview => TextPreview.Ellipsize(DisplayName, 30);
    public string SummaryPreview => TextPreview.Ellipsize(SummaryText, 80);
}
