using IntentOps.App.Views.Dialogs;

namespace IntentOps.App.Services;

public interface INewProjectDialogService
{
    NewProjectDialogResult? ShowCreateProjectDialog();
}
