using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Training;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class ReportsViewModel : ObservableObject, IAsyncInitializable
{
    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IReportRenderer reportRenderer;
    private readonly IAppPathProvider paths;
    private readonly IBusinessProfileRepository businessProfileRepository;
    private readonly ModelHistoryRepository modelHistoryRepository;
    private readonly IDialogService dialogService;
    private readonly ILogger<ReportsViewModel> logger;
    private string? requestedModelId;
    private string? requestedDatasetId;

    public ReportsViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IReportRenderer reportRenderer,
        IAppPathProvider paths,
        IBusinessProfileRepository businessProfileRepository,
        ModelHistoryRepository modelHistoryRepository,
        IDialogService dialogService,
        ILogger<ReportsViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.reportRenderer = reportRenderer;
        this.paths = paths;
        this.businessProfileRepository = businessProfileRepository;
        this.modelHistoryRepository = modelHistoryRepository;
        this.dialogService = dialogService;
        this.logger = logger;
        InitializeCards();
    }

    public ObservableCollection<EvaluationModelOptionViewModel> ModelOptions { get; } = new();
    public ObservableCollection<ReportCardViewModel> ReportCards { get; } = new();
    public ObservableCollection<ReportItemViewModel> RecentReports { get; } = new();
    public bool HasModelOptions => ModelOptions.Count > 0;
    public bool HasNoModelOptions => !HasModelOptions;
    public bool HasSelectedModel => SelectedModelOption is not null;
    public bool CanUseReportWorkspace => HasModelOptions && HasSelectedModel;
    public bool ShowReportWorkspace => CanUseReportWorkspace;
    public bool ShowReportEmptyState => !CanUseReportWorkspace;

    [ObservableProperty]
    private EvaluationModelOptionViewModel? selectedModelOption;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private bool hasRecentReports;

    [ObservableProperty]
    private bool hasBusinessProfile;

    public bool CanGenerateImportAnalysis => !IsBusy && sessionState.CurrentProjectId is not null && CanUseReportWorkspace;
    public bool CanGenerateDataset => !IsBusy && sessionState.CurrentProjectId is not null && CanUseReportWorkspace;
    public bool CanGenerateEvaluation => !IsBusy && sessionState.CurrentProjectId is not null && CanUseReportWorkspace;
    public bool CanGenerateRecommendations => !IsBusy && sessionState.CurrentProjectId is not null && CanUseReportWorkspace && HasBusinessProfile;

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        ReportNavigationParameters? parameters = context.GetParameters<ReportNavigationParameters>();
        requestedModelId = parameters?.ModelId;
        requestedDatasetId = parameters?.DatasetId;
        await RefreshAsync();
    }

    partial void OnIsBusyChanged(bool value)
    {
        NotifyGenerateCommandStates();
    }

    partial void OnHasBusinessProfileChanged(bool value)
    {
        NotifyGenerateCommandStates();
        UpdateCardStates();
    }

    partial void OnSelectedModelOptionChanged(EvaluationModelOptionViewModel? value)
    {
        if (value is not null)
        {
            _ = ApplySelectedModelAsync(value);
        }
        else
        {
            requestedModelId = null;
            requestedDatasetId = null;
        }

        NotifyModelSelectionStateChanged();
        UpdateCardStates();
        NotifyGenerateCommandStates();
    }

    [RelayCommand]
    private void BackToDashboard()
    {
        navigationService.NavigateTo<ProjectDashboardViewModel>();
    }

    [RelayCommand(CanExecute = nameof(CanGenerateImportAnalysis))]
    private Task GenerateImportAnalysisAsync()
    {
        return GenerateAsync(ReportKind.ImportAnalysis);
    }

    [RelayCommand(CanExecute = nameof(CanGenerateDataset))]
    private Task GenerateDatasetAsync()
    {
        return GenerateAsync(ReportKind.Dataset);
    }

    [RelayCommand(CanExecute = nameof(CanGenerateEvaluation))]
    private Task GenerateEvaluationAsync()
    {
        return GenerateAsync(ReportKind.Evaluation);
    }

    [RelayCommand(CanExecute = nameof(CanGenerateRecommendations))]
    private Task GenerateRecommendationsAsync()
    {
        return GenerateAsync(ReportKind.Recommendations);
    }

    [RelayCommand]
    private void OpenReportsFolder()
    {
        if (sessionState.CurrentProjectId is null)
        {
            return;
        }

        string folder = paths.GetProjectReportsDirectory(sessionState.CurrentProjectId);
        Directory.CreateDirectory(folder);
        OpenPath(folder);
    }

    [RelayCommand]
    private void OpenReport(ReportItemViewModel? report)
    {
        if (report is not null && File.Exists(report.FilePath))
        {
            OpenPath(report.FilePath);
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            HasBusinessProfile = false;
            UpdateCardStates();
            NotifyGenerateCommandStates();
            StatusMessage = "Open a project before generating reports.";
            return;
        }

        BusinessProfile? profile = await TryLoadBusinessProfileAsync(sessionState.CurrentProjectId, CancellationToken.None);
        HasBusinessProfile = profile is not null;
        if (profile is not null)
        {
            sessionState.CurrentBusinessProfile = profile;
        }

        await LoadModelOptionsAsync(sessionState.CurrentProjectId, CancellationToken.None);
        IReadOnlyList<ReportGenerationResult> recent = await reportRenderer.ListRecentAsync(sessionState.CurrentProjectId, CancellationToken.None);
        RecentReports.Clear();
        foreach (ReportGenerationResult report in recent)
        {
            RecentReports.Add(new ReportItemViewModel(report));
        }

        HasRecentReports = RecentReports.Count > 0;
        UpdateCardStates();
        NotifyGenerateCommandStates();
        if (!HasBusinessProfile && string.IsNullOrWhiteSpace(StatusMessage))
        {
            StatusMessage = "Recommendations are disabled until the Business Profile is saved.";
        }
    }

    [RelayCommand]
    private async Task ClearReportsAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            StatusMessage = "Open a project before cleaning reports.";
            return;
        }

        if (!HasRecentReports)
        {
            StatusMessage = "There are no reports to clean.";
            return;
        }

        bool confirmed = dialogService.Confirm(
            "Clean generated reports?",
            "This will delete generated HTML reports from this project. This action cannot be undone. Do you want to continue?");

        if (!confirmed)
        {
            return;
        }

        try
        {
            IsBusy = true;
            string folder = paths.GetProjectReportsDirectory(sessionState.CurrentProjectId);

            if (Directory.Exists(folder))
            {
                foreach (string filePath in Directory.EnumerateFiles(folder, "*.html"))
                {
                    File.Delete(filePath);
                }
            }

            await RefreshAsync();
            StatusMessage = "Reports cleaned.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to clean reports for project {ProjectId}.", sessionState.CurrentProjectId);
            string userMessage = UserFacingExceptionMessage.From(exception);
            StatusMessage = userMessage;
            dialogService.ShowError("Clean reports failed", userMessage);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task GenerateAsync(ReportKind kind)
    {
        if (sessionState.CurrentProjectId is null)
        {
            StatusMessage = "Open a project before generating reports.";
            return;
        }

        if (!CanUseReportWorkspace)
        {
            StatusMessage = "Train or import a model before generating reports.";
            return;
        }

        if (kind == ReportKind.Recommendations && !HasBusinessProfile)
        {
            StatusMessage = "Create and save the Business Profile before generating recommendations.";
            return;
        }

        try
        {
            IsBusy = true;
            BusinessProfile? recommendationsProfile = null;
            if (kind == ReportKind.Recommendations)
            {
                recommendationsProfile = await TryLoadProfileAsync();
                if (recommendationsProfile is null)
                {
                    HasBusinessProfile = false;
                    StatusMessage = "Create and save the Business Profile before generating recommendations.";
                    return;
                }
            }

            ReportGenerationResult result = kind switch
            {
                ReportKind.ImportAnalysis => await reportRenderer.RenderImportAnalysisAsync(sessionState.CurrentProjectId, CancellationToken.None),
                ReportKind.Dataset => await reportRenderer.RenderDatasetAsync(sessionState.CurrentProjectId, CancellationToken.None),
                ReportKind.Evaluation => await reportRenderer.RenderEvaluationAsync(sessionState.CurrentProjectId, SelectedModelOption?.ModelId, CancellationToken.None),
                ReportKind.Recommendations => await reportRenderer.RenderRecommendationsAsync(sessionState.CurrentProjectId, recommendationsProfile!, SelectedModelOption?.ModelId, CancellationToken.None),
                _ => throw new InvalidOperationException("Unsupported report kind.")
            };
            await RefreshAsync();
            StatusMessage = $"Report generated: {result.FileName}.";
            OpenPath(result.FilePath);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to generate report {ReportKind} for project {ProjectId}.", kind, sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadModelOptionsAsync(string projectId, CancellationToken ct)
    {
        IReadOnlyList<ModelHistoryFamily> families = await modelHistoryRepository.LoadHistoryAsync(projectId, ct);

        ModelOptions.Clear();
        foreach (ModelHistoryRun run in families.SelectMany(family => family.Runs))
        {
            ModelOptions.Add(new EvaluationModelOptionViewModel(run));
        }

        EvaluationModelOptionViewModel? selected = null;
        if (requestedModelId is not null)
        {
            selected = ModelOptions.FirstOrDefault(option => option.ModelId == requestedModelId);
        }

        SelectedModelOption = selected ?? ModelOptions.FirstOrDefault();

        NotifyModelSelectionStateChanged();
    }

    private async Task<BusinessProfile?> TryLoadBusinessProfileAsync(string projectId, CancellationToken ct)
    {
        if (sessionState.CurrentBusinessProfile is not null)
        {
            return sessionState.CurrentBusinessProfile;
        }

        return await businessProfileRepository.LoadAsync(projectId, ct);
    }

    private Task ApplySelectedModelAsync(EvaluationModelOptionViewModel option)
    {
        requestedModelId = option.ModelId;
        requestedDatasetId = option.DatasetId;
        return Task.CompletedTask;
    }

    private async Task<BusinessProfile?> TryLoadProfileAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            return null;
        }

        BusinessProfile? profile = sessionState.CurrentBusinessProfile ?? await businessProfileRepository.LoadAsync(sessionState.CurrentProjectId, CancellationToken.None);
        if (profile is not null)
        {
            sessionState.CurrentBusinessProfile = profile;
        }

        return profile;
    }

    private void InitializeCards()
    {
        ReportCards.Add(new ReportCardViewModel { Kind = ReportKind.ImportAnalysis, Title = "Import Analysis", Description = "Summarize imports, messages, sender distribution and top intents." });
        ReportCards.Add(new ReportCardViewModel { Kind = ReportKind.Dataset, Title = "Dataset Summary", Description = "Review dataset coverage, samples per intent and sample preview." });
        ReportCards.Add(new ReportCardViewModel { Kind = ReportKind.Evaluation, Title = "Model Evaluation", Description = "Export metrics, per-intent performance and confusion matrix." });
        ReportCards.Add(new ReportCardViewModel { Kind = ReportKind.Recommendations, Title = "Recommendations", Description = "Export recommendations, gaps and suggested actions." });
    }

    private void UpdateCardStates()
    {
        foreach (ReportCardViewModel card in ReportCards)
        {
            bool hasProject = sessionState.CurrentProjectId is not null;
            bool hasModel = CanUseReportWorkspace;

            card.IsReady = card.Kind switch
            {
                ReportKind.Recommendations => hasProject && hasModel && HasBusinessProfile,
                _ => hasProject && hasModel
            };

            card.Status = card.Kind switch
            {
                _ when !hasProject => "Open a project first",
                _ when !hasModel => "Train or import a model first",
                ReportKind.Recommendations when !HasBusinessProfile => "Business Profile required",
                _ => "Ready"
            };
        }
    }

    private void NotifyModelSelectionStateChanged()
    {
        OnPropertyChanged(nameof(HasModelOptions));
        OnPropertyChanged(nameof(HasNoModelOptions));
        OnPropertyChanged(nameof(HasSelectedModel));
        OnPropertyChanged(nameof(CanUseReportWorkspace));
        OnPropertyChanged(nameof(ShowReportWorkspace));
        OnPropertyChanged(nameof(ShowReportEmptyState));
    }

    private void NotifyGenerateCommandStates()
    {
        OnPropertyChanged(nameof(CanGenerateImportAnalysis));
        OnPropertyChanged(nameof(CanGenerateDataset));
        OnPropertyChanged(nameof(CanGenerateEvaluation));
        OnPropertyChanged(nameof(CanGenerateRecommendations));
        GenerateImportAnalysisCommand.NotifyCanExecuteChanged();
        GenerateDatasetCommand.NotifyCanExecuteChanged();
        GenerateEvaluationCommand.NotifyCanExecuteChanged();
        GenerateRecommendationsCommand.NotifyCanExecuteChanged();
    }

    private static void OpenPath(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
    }
}
