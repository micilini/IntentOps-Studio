using IntentOps.App.ViewModels;
using IntentOps.App.Views.Dialogs;

namespace IntentOps.App.Services;

public interface IIntentEditorDialogService
{
    IntentEditorDialogResult? ShowIntentDialog(IntentEditViewModel? source);
}
