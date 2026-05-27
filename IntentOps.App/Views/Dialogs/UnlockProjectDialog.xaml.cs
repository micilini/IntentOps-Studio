using System.Windows;
using IntentOps.App.ViewModels;

namespace IntentOps.App.Views.Dialogs;

public partial class UnlockProjectDialog : Window
{
    private readonly UnlockProjectDialogViewModel viewModel;

    public UnlockProjectDialog(UnlockProjectDialogViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        viewModel.CloseRequested += OnCloseRequested;
        Closed += OnClosed;
    }

    public UnlockProjectDialogResult? Result => viewModel.Result;

    private void OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        viewModel.Password = PasswordBox.Password;
    }

    private void OnCloseRequested(object? sender, bool? dialogResult)
    {
        DialogResult = dialogResult;
        Close();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        viewModel.CloseRequested -= OnCloseRequested;
        Closed -= OnClosed;
    }
}
