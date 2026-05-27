using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Views.Dialogs;

namespace IntentOps.App.ViewModels;

public partial class NewProjectDialogViewModel : ObservableObject
{
    public event EventHandler<bool?>? CloseRequested;

    public IReadOnlyList<string> AvailableLanguages { get; } = ["pt-BR", "en-US", "es-ES"];

    public NewProjectDialogResult? Result { get; private set; }

    [ObservableProperty]
    private string name = string.Empty;

    [ObservableProperty]
    private string description = string.Empty;

    [ObservableProperty]
    private string language = "pt-BR";

    [ObservableProperty]
    private string industry = string.Empty;

    [ObservableProperty]
    private bool encryptDatabase = true;

    [ObservableProperty]
    private string databasePassword = string.Empty;

    [ObservableProperty]
    private string confirmDatabasePassword = string.Empty;

    [ObservableProperty]
    private string? errorMessage;

    [RelayCommand]
    private void Create()
    {
        ErrorMessage = null;

        if (string.IsNullOrWhiteSpace(Name))
        {
            ErrorMessage = "Project name is required.";
            return;
        }

        if (Name.Trim().Length < 3)
        {
            ErrorMessage = "Project name must have at least 3 characters.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Language))
        {
            ErrorMessage = "Language is required.";
            return;
        }

        if (EncryptDatabase)
        {
            if (string.IsNullOrWhiteSpace(DatabasePassword))
            {
                ErrorMessage = "Project password is required.";
                return;
            }

            if (DatabasePassword.Length < 10)
            {
                ErrorMessage = "Project password must have at least 10 characters.";
                return;
            }

            if (!string.Equals(DatabasePassword, ConfirmDatabasePassword, StringComparison.Ordinal))
            {
                ErrorMessage = "Project password and confirmation do not match.";
                return;
            }
        }

        Result = new NewProjectDialogResult
        {
            Name = Name.Trim(),
            Description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim(),
            Language = Language.Trim(),
            Industry = string.IsNullOrWhiteSpace(Industry) ? null : Industry.Trim(),
            EncryptDatabase = EncryptDatabase,
            DatabasePassword = EncryptDatabase ? DatabasePassword : null
        };

        CloseRequested?.Invoke(this, true);
    }

    [RelayCommand]
    private void Cancel()
    {
        CloseRequested?.Invoke(this, false);
    }
}
