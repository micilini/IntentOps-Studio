using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class DatasetSamplePreviewViewModel
{
    public DatasetSamplePreviewViewModel(IntentDatasetSample sample)
    {
        Text = sample.Text;
        Intent = sample.Intent;
        SourceConversationId = sample.SourceConversationId ?? string.Empty;
    }

    public string Text { get; }
    public string Intent { get; }
    public string SourceConversationId { get; }
}
