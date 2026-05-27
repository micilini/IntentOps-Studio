using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Shell;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class ImportProgressViewModel : ObservableObject, IImportProgressReporter, ITaskbarProgressSource, IAsyncInitializable, IDisposable
{
    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IConversationImportService importService;
    private readonly SampleRepository sampleRepository;
    private readonly ILogger<ImportProgressViewModel> logger;
    private readonly CancellationTokenSource cancellation = new();
    private string? importFilePath;
    private ImportSourceFormat? importSourceFormat;
    private bool detectIntentsAutomatically;
    private bool isDisposed;
    private bool isCancellationDisposed;

    public ImportProgressViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IConversationImportService importService,
        SampleRepository sampleRepository,
        ILogger<ImportProgressViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.importService = importService;
        this.sampleRepository = sampleRepository;
        this.logger = logger;
    }

    public ObservableCollection<ImportLogEntryViewModel> LogEntries { get; } = new();

    [ObservableProperty]
    private string fileName = "Import file";

    [ObservableProperty]
    private int overallProgress;

    [ObservableProperty]
    private TaskbarItemProgressState taskbarProgressState = TaskbarItemProgressState.None;

    [ObservableProperty]
    private double taskbarProgressValue;

    [ObservableProperty]
    private string currentMessage = "Preparing import...";

    [ObservableProperty]
    private bool isRunning = true;

    [ObservableProperty]
    private bool isCompleted;

    [ObservableProperty]
    private bool canCancel = true;

    [ObservableProperty]
    private bool canContinue;

    [ObservableProperty]
    private string parsingStageState = "Pending";

    [ObservableProperty]
    private string normalizingStageState = "Pending";

    [ObservableProperty]
    private string filteringStageState = "Pending";

    [ObservableProperty]
    private string detectingStageState = "Pending";

    [ObservableProperty]
    private string doneStageState = "Pending";

    [ObservableProperty]
    private string? statusMessage;

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        ImportProgressNavigationParameters? parameters = context.GetParameters<ImportProgressNavigationParameters>();
        if (parameters is null)
        {
            StatusMessage = "Import details were not provided. Please choose a file again.";
            await navigationService.NavigateToAsync<ImportConversationsViewModel>(cancellationToken: cancellationToken);
            return;
        }

        importFilePath = parameters.FilePath;
        importSourceFormat = parameters.SourceFormat;
        detectIntentsAutomatically = parameters.DetectIntentsAutomatically;
        FileName = Path.GetFileName(importFilePath);

        await RunImportAsync();
    }

    public void ReportStage(ImportStage stage, string message)
    {
        Dispatch(() =>
        {
            SetStageState(stage, "Running");
            CurrentMessage = message;
            LogEntries.Add(new ImportLogEntryViewModel(message));
        });
    }

    public void ReportProgress(int percent, string message)
    {
        Dispatch(() =>
        {
            OverallProgress = percent;
            CurrentMessage = message;
            SetTaskbarProgress(TaskbarItemProgressState.Normal, percent / 100d);
            if (percent >= 100)
            {
                SetStageState(ImportStage.Done, "Done");
            }
        });
    }

    [RelayCommand]
    private void Cancel()
    {
        if (!CanCancel || isCancellationDisposed)
        {
            return;
        }

        cancellation.Cancel();
    }

    [RelayCommand]
    private async Task ContinueAsync()
    {
        if (sessionState.CurrentProjectId is not null)
        {
            SampleReviewSummary summary = await sampleRepository.GetSummaryAsync(sessionState.CurrentProjectId, CancellationToken.None);
            if (summary.Total > 0)
            {
                navigationService.NavigateTo<ReviewSamplesViewModel>();
                return;
            }
        }

        navigationService.NavigateTo<ProjectDashboardViewModel>();
    }

    [RelayCommand]
    private void BackToDashboard()
    {
        if (IsRunning)
        {
            StatusMessage = "Wait until the import finishes or cancel it before leaving this screen.";
            return;
        }

        navigationService.NavigateTo<ProjectDashboardViewModel>();
    }

    private async Task RunImportAsync()
    {
        try
        {
            if (sessionState.CurrentProjectId is null || importFilePath is null || importSourceFormat is null)
            {
                throw new InvalidOperationException("Import context is incomplete.");
            }

            SetTaskbarProgress(TaskbarItemProgressState.Indeterminate, 0);

            ImportResult result = await importService.ImportAsync(
                sessionState.CurrentProjectId,
                importFilePath,
                importSourceFormat.Value,
                this,
                cancellation.Token);

            StatusMessage = $"Import completed: {result.ConversationCount} conversations and {result.MessageCount} messages.";
            LogEntries.Add(new ImportLogEntryViewModel(StatusMessage));
            OverallProgress = 100;
            SetTaskbarProgress(TaskbarItemProgressState.Normal, 1);
            SetStageState(ImportStage.Done, "Done");
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Conversation import was canceled for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = "Import cancelled.";
            LogEntries.Add(new ImportLogEntryViewModel(StatusMessage));
            SetTaskbarProgress(TaskbarItemProgressState.Paused, OverallProgress / 100d);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Conversation import failed for project {ProjectId}.", sessionState.CurrentProjectId);
            string userMessage = UserFacingExceptionMessage.From(exception);
            StatusMessage = userMessage;
            LogEntries.Add(new ImportLogEntryViewModel(userMessage));
            SetTaskbarProgress(TaskbarItemProgressState.Error, OverallProgress / 100d);
        }
        finally
        {
            IsRunning = false;
            IsCompleted = true;
            CanCancel = false;
            CanContinue = true;
            DisposeCancellation();
        }
    }

    public void Dispose()
    {
        if (isDisposed)
        {
            return;
        }

        isDisposed = true;

        if (!isCancellationDisposed && !cancellation.IsCancellationRequested)
        {
            cancellation.Cancel();
        }

        if (!IsRunning)
        {
            DisposeCancellation();
        }
    }

    private void DisposeCancellation()
    {
        if (isCancellationDisposed)
        {
            return;
        }

        cancellation.Dispose();
        isCancellationDisposed = true;
    }

    private void SetTaskbarProgress(TaskbarItemProgressState state, double value)
    {
        TaskbarProgressState = state;
        TaskbarProgressValue = Math.Clamp(value, 0d, 1d);
    }

    private void SetStageState(ImportStage stage, string state)
    {
        if (state == "Running")
        {
            if (stage > ImportStage.Parsing)
            {
                ParsingStageState = "Done";
            }

            if (stage > ImportStage.Normalizing)
            {
                NormalizingStageState = "Done";
            }

            if (stage > ImportStage.Filtering)
            {
                FilteringStageState = "Done";
            }

            if (stage > ImportStage.Detecting)
            {
                DetectingStageState = "Done";
            }
        }

        switch (stage)
        {
            case ImportStage.Parsing:
                ParsingStageState = state;
                break;
            case ImportStage.Normalizing:
                NormalizingStageState = state;
                break;
            case ImportStage.Filtering:
                FilteringStageState = state;
                break;
            case ImportStage.Detecting:
                DetectingStageState = state;
                break;
            case ImportStage.Done:
                ParsingStageState = "Done";
                NormalizingStageState = "Done";
                FilteringStageState = "Done";
                DetectingStageState = "Done";
                DoneStageState = state;
                break;
        }
    }

    private static void Dispatch(Action action)
    {
        Application? application = Application.Current;
        if (application is null || application.Dispatcher.CheckAccess())
        {
            action();
            return;
        }

        application.Dispatcher.Invoke(action);
    }
}
