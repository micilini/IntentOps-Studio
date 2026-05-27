using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public sealed class DatasetWarningViewModel
{
    public DatasetWarningViewModel(DatasetBuildWarning warning)
    {
        Code = warning.Code;
        Message = warning.Message;
        IntentId = warning.IntentId;
    }

    public string Code { get; }
    public string Message { get; }
    public string? IntentId { get; }
}
