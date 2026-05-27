using System.Windows;
using IntentOps.App.ViewModels;
using IntentOps.App.Views.Dialogs;
using IntentOps.Contracts.Models;
using Microsoft.Extensions.DependencyInjection;

namespace IntentOps.App.Services;

public sealed class UnlockProjectDialogService : IUnlockProjectDialogService
{
    private readonly IServiceProvider serviceProvider;

    public UnlockProjectDialogService(IServiceProvider serviceProvider)
    {
        this.serviceProvider = serviceProvider;
    }

    public UnlockProjectDialogResult? ShowUnlockProjectDialog(ProjectMetadata project)
    {
        UnlockProjectDialogViewModel viewModel = serviceProvider.GetRequiredService<UnlockProjectDialogViewModel>();
        viewModel.ProjectName = project.Name;
        UnlockProjectDialog dialog = new(viewModel);

        if (Application.Current?.MainWindow is Window owner)
        {
            dialog.Owner = owner;
        }

        return dialog.ShowDialog() == true ? dialog.Result : null;
    }
}
