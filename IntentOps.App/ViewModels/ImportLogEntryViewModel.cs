using System.Globalization;

namespace IntentOps.App.ViewModels;

public sealed class ImportLogEntryViewModel
{
    public ImportLogEntryViewModel(string message)
    {
        TimeText = DateTimeOffset.Now.ToString("HH:mm:ss", CultureInfo.CurrentCulture);
        Message = message;
    }

    public string TimeText { get; }
    public string Message { get; }
}
