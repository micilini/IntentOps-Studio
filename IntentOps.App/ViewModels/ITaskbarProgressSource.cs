using System.Windows.Shell;

namespace IntentOps.App.ViewModels;

public interface ITaskbarProgressSource
{
    TaskbarItemProgressState TaskbarProgressState { get; }

    double TaskbarProgressValue { get; }
}
