using System.Windows;
using IntentOps.App.ViewModels;

namespace IntentOps.App.Views.Dialogs;

public partial class NewProjectDialog : Window
{
    private readonly NewProjectDialogViewModel viewModel;

    public NewProjectDialog(NewProjectDialogViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        viewModel.CloseRequested += OnCloseRequested;
        Closed += OnClosed;
    }

    public NewProjectDialogResult? Result => viewModel.Result;

    private void OnCloseRequested(object? sender, bool? dialogResult)
    {
        DialogResult = dialogResult;
        Close();
    }

    private void OnDatabasePasswordChanged(object sender, RoutedEventArgs e)
    {
        viewModel.DatabasePassword = DatabasePasswordBox.Password;
    }

    private void OnConfirmDatabasePasswordChanged(object sender, RoutedEventArgs e)
    {
        viewModel.ConfirmDatabasePassword = ConfirmDatabasePasswordBox.Password;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        viewModel.CloseRequested -= OnCloseRequested;
        Closed -= OnClosed;
    }
}
