using System.Windows;
using IntentOps.App.ViewModels;
using IntentOps.App.Views.Dialogs;
using Microsoft.Extensions.DependencyInjection;

namespace IntentOps.App.Services;

public sealed class IntentEditorDialogService : IIntentEditorDialogService
{
    private readonly IServiceProvider serviceProvider;

    public IntentEditorDialogService(IServiceProvider serviceProvider)
    {
        this.serviceProvider = serviceProvider;
    }

    public IntentEditorDialogResult? ShowIntentDialog(IntentEditViewModel? source)
    {
        IntentEditorDialogViewModel viewModel = serviceProvider.GetRequiredService<IntentEditorDialogViewModel>();
        viewModel.Load(source);
        IntentEditorDialog dialog = new(viewModel);

        if (Application.Current?.MainWindow is Window owner)
        {
            dialog.Owner = owner;
        }

        return dialog.ShowDialog() == true ? dialog.Result : null;
    }
}
