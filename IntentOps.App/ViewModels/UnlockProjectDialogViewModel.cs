using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Views.Dialogs;

namespace IntentOps.App.ViewModels;

public partial class UnlockProjectDialogViewModel : ObservableObject
{
    public event EventHandler<bool?>? CloseRequested;

    [ObservableProperty]
    private string projectName = "project";

    [ObservableProperty]
    private string password = string.Empty;

    [ObservableProperty]
    private string? errorMessage;

    public UnlockProjectDialogResult? Result { get; private set; }

    [RelayCommand]
    private void Unlock()
    {
        ErrorMessage = null;
        if (string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Project password is required.";
            return;
        }

        Result = new UnlockProjectDialogResult { Password = Password };
        CloseRequested?.Invoke(this, true);
    }

    [RelayCommand]
    private void Cancel()
    {
        CloseRequested?.Invoke(this, false);
    }
}
