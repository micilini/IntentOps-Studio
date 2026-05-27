using System.ComponentModel;
using System.Windows.Shell;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IAppPathProvider paths;
    private readonly IFileSystemDialogService fileSystemDialogService;
    private readonly IDialogService dialogService;
    private readonly ILogger<MainWindowViewModel> logger;
    private INotifyPropertyChanged? taskbarProgressNotifier;
    private INotifyPropertyChanged? currentViewModelNotifier;

    [ObservableProperty]
    private ObservableObject? currentViewModel;

    [ObservableProperty]
    private TaskbarItemProgressState taskbarProgressState = TaskbarItemProgressState.None;

    [ObservableProperty]
    private double taskbarProgressValue;

    public MainWindowViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IAppPathProvider paths,
        IFileSystemDialogService fileSystemDialogService,
        IDialogService dialogService,
        ILogger<MainWindowViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.paths = paths;
        this.fileSystemDialogService = fileSystemDialogService;
        this.dialogService = dialogService;
        this.logger = logger;
        this.navigationService.CurrentChanged += OnCurrentChanged;
    }

    public bool CanOpenCurrentProjectFolder =>
        sessionState.CurrentProjectId is not null
        && (CurrentViewModel is not ProjectDashboardViewModel dashboard || dashboard.CanUseProjectActions);

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (CurrentViewModel is null)
        {
            await navigationService.NavigateToAsync<WelcomeViewModel>(cancellationToken: cancellationToken);
        }
    }

    [RelayCommand]
    private async Task NavigateHomeAsync()
    {
        sessionState.ClearProjectScope();
        OnPropertyChanged(nameof(CanOpenCurrentProjectFolder));
        await navigationService.NavigateToAsync<WelcomeViewModel>();
    }

    [RelayCommand]
    private async Task NavigateProjectsAsync()
    {
        sessionState.ClearProjectScope();
        OnPropertyChanged(nameof(CanOpenCurrentProjectFolder));
        await navigationService.NavigateToAsync<WelcomeViewModel>();
    }

    [RelayCommand]
    private async Task NavigateSettingsAsync()
    {
        await navigationService.NavigateToAsync<SettingsViewModel>();
    }

    [RelayCommand]
    private void OpenCurrentProjectFolder()
    {
        if (sessionState.CurrentProjectId is null)
        {
            dialogService.ShowInfo("IntentOps Studio", "Current project folder is not available because no project is open.");
            return;
        }

        try
        {
            fileSystemDialogService.OpenFolder(paths.GetProjectDirectory(sessionState.CurrentProjectId));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to open current project folder.");
            dialogService.ShowError("IntentOps Studio", UserFacingExceptionMessage.From(exception));
        }
    }

    private void OnCurrentChanged(object? sender, EventArgs e)
    {
        if (taskbarProgressNotifier is not null)
        {
            taskbarProgressNotifier.PropertyChanged -= OnTaskbarProgressSourcePropertyChanged;
            taskbarProgressNotifier = null;
        }

        if (currentViewModelNotifier is not null)
        {
            currentViewModelNotifier.PropertyChanged -= OnCurrentViewModelPropertyChanged;
            currentViewModelNotifier = null;
        }

        CurrentViewModel = navigationService.CurrentViewModel;

        if (CurrentViewModel is ITaskbarProgressSource && CurrentViewModel is INotifyPropertyChanged notifier)
        {
            taskbarProgressNotifier = notifier;
            taskbarProgressNotifier.PropertyChanged += OnTaskbarProgressSourcePropertyChanged;
        }

        if (CurrentViewModel is INotifyPropertyChanged currentNotifier)
        {
            currentViewModelNotifier = currentNotifier;
            currentViewModelNotifier.PropertyChanged += OnCurrentViewModelPropertyChanged;
        }

        RefreshTaskbarProgress();
        OnPropertyChanged(nameof(CanOpenCurrentProjectFolder));
    }

    private void OnCurrentViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName)
            || e.PropertyName == nameof(ProjectDashboardViewModel.CanUseProjectActions))
        {
            OnPropertyChanged(nameof(CanOpenCurrentProjectFolder));
        }
    }

    private void OnTaskbarProgressSourcePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName)
            || e.PropertyName == nameof(ITaskbarProgressSource.TaskbarProgressState)
            || e.PropertyName == nameof(ITaskbarProgressSource.TaskbarProgressValue))
        {
            RefreshTaskbarProgress();
        }
    }

    private void RefreshTaskbarProgress()
    {
        if (CurrentViewModel is not ITaskbarProgressSource progressSource)
        {
            TaskbarProgressState = TaskbarItemProgressState.None;
            TaskbarProgressValue = 0;
            return;
        }

        TaskbarProgressState = progressSource.TaskbarProgressState;
        TaskbarProgressValue = Math.Clamp(progressSource.TaskbarProgressValue, 0d, 1d);
    }
}
