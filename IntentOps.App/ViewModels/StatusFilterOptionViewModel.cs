using IntentOps.Contracts.Enums;

namespace IntentOps.App.ViewModels;

public sealed class StatusFilterOptionViewModel
{
    public StatusFilterOptionViewModel(string label, ReviewStatus? status)
    {
        Label = label;
        Status = status;
    }

    public string Label { get; }
    public ReviewStatus? Status { get; }
}
