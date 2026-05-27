using System.Windows;

namespace IntentOps.App.Services;

public sealed class DialogService : IDialogService
{
    public void ShowInfo(string title, string message)
    {
        Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void ShowError(string title, string message)
    {
        Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public bool Confirm(string title, string message)
    {
        return Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
    }

    private static MessageBoxResult Show(
        string message,
        string title,
        MessageBoxButton buttons,
        MessageBoxImage image)
    {
        Window? owner = GetOwner();

        return owner is null
            ? MessageBox.Show(
                message,
                title,
                buttons,
                image)
            : MessageBox.Show(owner, message, title, buttons, image);
    }

    private static Window? GetOwner()
    {
        Window? mainWindow = Application.Current?.MainWindow;

        if (mainWindow is null)
        {
            return null;
        }

        return mainWindow.IsLoaded && mainWindow.IsVisible
            ? mainWindow
            : null;
    }
}
