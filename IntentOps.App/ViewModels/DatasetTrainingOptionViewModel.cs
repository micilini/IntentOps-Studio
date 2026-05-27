using IntentOps.App.Utilities;

namespace IntentOps.App.ViewModels;

public sealed class DatasetTrainingOptionViewModel
{
    public DatasetTrainingOptionViewModel(
        string id,
        string displayName,
        string summaryText,
        string? filePath,
        int sampleCount,
        int intentCount,
        bool isAllDatasets)
    {
        Id = id;
        DisplayName = displayName;
        SummaryText = summaryText;
        FilePath = filePath;
        SampleCount = sampleCount;
        IntentCount = intentCount;
        IsAllDatasets = isAllDatasets;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string SummaryText { get; }
    public string? FilePath { get; }
    public int SampleCount { get; }
    public int IntentCount { get; }
    public bool IsAllDatasets { get; }
    public string DisplayNamePreview => TextPreview.Ellipsize(DisplayName, 30);
}
