using System.Windows;
using IntentOps.App.ViewModels;

namespace IntentOps.App.Views.Dialogs;

public partial class IntentEditorDialog : Window
{
    private readonly IntentEditorDialogViewModel viewModel;

    public IntentEditorDialog(IntentEditorDialogViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        DataContext = viewModel;
        viewModel.CloseRequested += OnCloseRequested;
        Closed += OnClosed;
    }

    public IntentEditorDialogResult? Result => viewModel.Result;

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
