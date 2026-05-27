using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private const double MinimumTrainTestSplit = 0.05d;
    private const double MaximumTrainTestSplit = 0.5d;
    private const int MinimumRandomSeed = 1;
    private const int MinimumUsefulLength = 1;
    private const int MaximumUsefulLength = 50;
    private const int MinimumSamplesPerIntentValue = 1;
    private const int MaximumSamplesPerIntentValue = 100;
    private const int MinimumRecentProjectsLimit = 1;
    private const int MaximumRecentProjectsLimit = 50;

    private readonly AppSessionState sessionState;
    private readonly ISettingsRepository settingsRepository;
    private readonly IAppPathProvider paths;
    private readonly IFileSystemDialogService fileSystemDialogService;
    private readonly IClipboardService clipboardService;
    private readonly IDialogService dialogService;
    private readonly ILogger<SettingsViewModel> logger;

    private bool isLoading;

    public SettingsViewModel(
        AppSessionState sessionState,
        ISettingsRepository settingsRepository,
        IAppPathProvider paths,
        IFileSystemDialogService fileSystemDialogService,
        IClipboardService clipboardService,
        IDialogService dialogService,
        ILogger<SettingsViewModel> logger)
    {
        this.sessionState = sessionState;
        this.settingsRepository = settingsRepository;
        this.paths = paths;
        this.fileSystemDialogService = fileSystemDialogService;
        this.clipboardService = clipboardService;
        this.dialogService = dialogService;
        this.logger = logger;

        ApplySettings(sessionState.Settings);
    }

    public string Title => "Settings";

    public IReadOnlyList<string> LanguageOptions { get; } = ["en-US", "pt-BR", "es-ES"];

    public string LocalDataPath => paths.AppDataDirectory;

    public string LogsPath => paths.LogsDirectory;

    public string CurrentProjectPath => sessionState.CurrentProjectId is null
        ? "No project open"
        : paths.GetProjectDirectory(sessionState.CurrentProjectId);

    public bool HasCurrentProject => sessionState.CurrentProjectId is not null;

    public bool CanInteract => !IsBusy;

    [ObservableProperty]
    private string preferredLanguage = "en-US";

    [ObservableProperty]
    private double trainTestSplit = 0.2d;

    [ObservableProperty]
    private int randomSeed = 42;

    [ObservableProperty]
    private int minimumUsefulMessageLength = 3;

    [ObservableProperty]
    private int minimumSamplesPerIntent = 3;

    [ObservableProperty]
    private bool autoDetectSourceFormat = true;

    [ObservableProperty]
    private bool ignoreShortMessages = true;

    [ObservableProperty]
    private bool enableDebugLogging = true;

    [ObservableProperty]
    private int recentProjectsLimit = 10;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private bool hasUnsavedChanges;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanInteract))]
    private bool isBusy;

    [RelayCommand]
    private async Task SaveAsync()
    {
        await RunAsync(async () =>
        {
            if (!Validate())
            {
                return;
            }

            UserSettings settings = new()
            {
                SettingsSchemaVersion = sessionState.Settings.SettingsSchemaVersion,
                PreferredLanguage = PreferredLanguage,
                LastOpenedProjectId = sessionState.Settings.LastOpenedProjectId,
                TrainTestSplit = TrainTestSplit,
                RandomSeed = RandomSeed,
                MinimumUsefulMessageLength = MinimumUsefulMessageLength,
                MinimumSamplesPerIntent = MinimumSamplesPerIntent,
                AutoDetectSourceFormat = AutoDetectSourceFormat,
                IgnoreShortMessages = IgnoreShortMessages,
                EnableDebugLogging = EnableDebugLogging,
                LoggingEnabled = EnableDebugLogging,
                RecentProjectsLimit = RecentProjectsLimit
            };

            await settingsRepository.SaveAsync(settings, CancellationToken.None);
            sessionState.Settings = settings;
            HasUnsavedChanges = false;
            StatusMessage = "Settings saved.";
        });
    }

    [RelayCommand]
    private async Task ReloadAsync()
    {
        await RunAsync(async () =>
        {
            UserSettings settings = await settingsRepository.LoadAsync(CancellationToken.None);
            sessionState.Settings = settings;
            ApplySettings(settings);
            HasUnsavedChanges = false;
            StatusMessage = "Settings reloaded.";
        });
    }

    [RelayCommand]
    private void OpenDataFolder()
    {
        RunFileAction(() =>
        {
            fileSystemDialogService.OpenFolder(LocalDataPath);
            StatusMessage = "Local data folder opened.";
        });
    }

    [RelayCommand]
    private void OpenLogsFolder()
    {
        RunFileAction(() =>
        {
            fileSystemDialogService.OpenFolder(LogsPath);
            StatusMessage = "Logs folder opened.";
        });
    }

    [RelayCommand]
    private void OpenCurrentProjectFolder()
    {
        RunFileAction(() =>
        {
            if (!HasCurrentProject)
            {
                ErrorMessage = "Current project folder is not available because no project is open.";
                return;
            }

            fileSystemDialogService.OpenFolder(CurrentProjectPath);
            StatusMessage = "Current project folder opened.";
        });
    }

    [RelayCommand]
    private void CopyDataPath()
    {
        clipboardService.SetText(LocalDataPath);
        StatusMessage = "Local data path copied.";
    }

    [RelayCommand]
    private void CopyProjectPath()
    {
        if (!HasCurrentProject)
        {
            ErrorMessage = "Current project path is not available because no project is open.";
            return;
        }

        clipboardService.SetText(CurrentProjectPath);
        StatusMessage = "Current project path copied.";
    }

    partial void OnPreferredLanguageChanged(string value)
    {
        MarkChanged();
    }

    partial void OnTrainTestSplitChanged(double value)
    {
        MarkChanged();
    }

    partial void OnRandomSeedChanged(int value)
    {
        MarkChanged();
    }

    partial void OnMinimumUsefulMessageLengthChanged(int value)
    {
        MarkChanged();
    }

    partial void OnMinimumSamplesPerIntentChanged(int value)
    {
        MarkChanged();
    }

    partial void OnAutoDetectSourceFormatChanged(bool value)
    {
        MarkChanged();
    }

    partial void OnIgnoreShortMessagesChanged(bool value)
    {
        MarkChanged();
    }

    partial void OnEnableDebugLoggingChanged(bool value)
    {
        MarkChanged();
    }

    partial void OnRecentProjectsLimitChanged(int value)
    {
        MarkChanged();
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            await action();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to run settings action.");
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void RunFileAction(Action action)
    {
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            action();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to run settings file action.");
            string userMessage = UserFacingExceptionMessage.From(exception);
            ErrorMessage = userMessage;
            dialogService.ShowError("IntentOps Studio", userMessage);
        }
    }

    private void ApplySettings(UserSettings settings)
    {
        isLoading = true;
        PreferredLanguage = settings.PreferredLanguage;
        TrainTestSplit = settings.TrainTestSplit;
        RandomSeed = settings.RandomSeed;
        MinimumUsefulMessageLength = settings.MinimumUsefulMessageLength;
        MinimumSamplesPerIntent = settings.MinimumSamplesPerIntent;
        AutoDetectSourceFormat = settings.AutoDetectSourceFormat;
        IgnoreShortMessages = settings.IgnoreShortMessages;
        EnableDebugLogging = settings.EnableDebugLogging;
        RecentProjectsLimit = settings.RecentProjectsLimit;
        isLoading = false;
        OnPropertyChanged(nameof(CurrentProjectPath));
        OnPropertyChanged(nameof(HasCurrentProject));
    }

    private bool Validate()
    {
        if (TrainTestSplit is < MinimumTrainTestSplit or > MaximumTrainTestSplit)
        {
            ErrorMessage = "Train/test split must be between 0.05 and 0.50.";
            return false;
        }

        if (RandomSeed < MinimumRandomSeed)
        {
            ErrorMessage = "Random seed must be greater than zero.";
            return false;
        }

        if (MinimumUsefulMessageLength is < MinimumUsefulLength or > MaximumUsefulLength)
        {
            ErrorMessage = "Minimum useful message length must be between 1 and 50.";
            return false;
        }

        if (MinimumSamplesPerIntent is < MinimumSamplesPerIntentValue or > MaximumSamplesPerIntentValue)
        {
            ErrorMessage = "Minimum samples per intent must be between 1 and 100.";
            return false;
        }

        if (RecentProjectsLimit is < MinimumRecentProjectsLimit or > MaximumRecentProjectsLimit)
        {
            ErrorMessage = "Recent projects limit must be between 1 and 50.";
            return false;
        }

        return true;
    }

    private void MarkChanged()
    {
        if (isLoading)
        {
            return;
        }

        HasUnsavedChanges = true;
        StatusMessage = null;
    }
}
