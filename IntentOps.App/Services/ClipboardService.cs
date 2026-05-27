using System.Windows;

namespace IntentOps.App.Services;

public sealed class ClipboardService : IClipboardService
{
    public void SetText(string text)
    {
        Clipboard.SetText(text ?? string.Empty);
    }
}
