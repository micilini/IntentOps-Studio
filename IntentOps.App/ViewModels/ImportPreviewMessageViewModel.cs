using System.Globalization;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class ImportPreviewMessageViewModel
{
    public ImportPreviewMessageViewModel(MessageRecord message)
    {
        TimestampText = message.Timestamp.ToLocalTime().ToString("g", CultureInfo.CurrentCulture);
        Sender = message.Sender;
        Text = message.Text;
        IntentText = message.Metadata?.BotIntent ?? message.Metadata?.OriginalIntent ?? "None";
        ConfidenceText = message.Metadata?.Confidence is null
            ? "-"
            : message.Metadata.Confidence.Value.ToString("P0", CultureInfo.CurrentCulture);
    }

    public string TimestampText { get; }
    public string Sender { get; }
    public string Text { get; }
    public string IntentText { get; }
    public string ConfidenceText { get; }
}
