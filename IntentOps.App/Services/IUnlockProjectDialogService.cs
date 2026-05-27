using IntentOps.App.Views.Dialogs;
using IntentOps.Contracts.Models;

namespace IntentOps.App.Services;

public interface IUnlockProjectDialogService
{
    UnlockProjectDialogResult? ShowUnlockProjectDialog(ProjectMetadata project);
}
