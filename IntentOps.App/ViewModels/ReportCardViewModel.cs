using CommunityToolkit.Mvvm.ComponentModel;
using IntentOps.Contracts.Enums;

namespace IntentOps.App.ViewModels;

public sealed partial class ReportCardViewModel : ObservableObject
{
    public required ReportKind Kind { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }

    [ObservableProperty]
    private string status = "Missing data";

    [ObservableProperty]
    private bool isReady;
}
