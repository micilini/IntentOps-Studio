using System.Windows;
using IntentOps.App.ViewModels;
using IntentOps.App.Views.Dialogs;
using Microsoft.Extensions.DependencyInjection;

namespace IntentOps.App.Services;

public sealed class NewProjectDialogService : INewProjectDialogService
{
    private readonly IServiceProvider serviceProvider;

    public NewProjectDialogService(IServiceProvider serviceProvider)
    {
        this.serviceProvider = serviceProvider;
    }

    public NewProjectDialogResult? ShowCreateProjectDialog()
    {
        NewProjectDialogViewModel viewModel = serviceProvider.GetRequiredService<NewProjectDialogViewModel>();
        NewProjectDialog dialog = new(viewModel);

        if (Application.Current?.MainWindow is Window owner)
        {
            dialog.Owner = owner;
        }

        return dialog.ShowDialog() == true ? dialog.Result : null;
    }
}
