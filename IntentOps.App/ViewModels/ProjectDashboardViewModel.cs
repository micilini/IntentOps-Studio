using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Dashboard;
using IntentOps.Core.Packaging;
using IntentOps.Core.Persistence;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class ProjectDashboardViewModel : ObservableObject, IAsyncInitializable
{
    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IBusinessProfileRepository businessProfileRepository;
    private readonly SampleRepository sampleRepository;
    private readonly ProjectDashboardRepository dashboardRepository;
    private readonly ProjectDashboardAdvisor dashboardAdvisor;
    private readonly IAppPathProvider paths;
    private readonly IFileSystemDialogService fileSystemDialogService;
    private readonly ProjectBackupService projectBackupService;
    private readonly IFileDialogService fileDialogService;
    private readonly IDialogService dialogService;
    private readonly ZipPackageInspector packageInspector;
    private readonly ProjectUnlockService projectUnlockService;
    private readonly ILogger<ProjectDashboardViewModel> logger;
    private SampleReviewSummary sampleSummary = new();
    private ProjectDashboardSnapshot snapshot = new();
    private BusinessProfileReadiness profileReadiness = BusinessProfileReadiness.From(null);

    public ProjectDashboardViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IBusinessProfileRepository businessProfileRepository,
        SampleRepository sampleRepository,
        ProjectDashboardRepository dashboardRepository,
        ProjectDashboardAdvisor dashboardAdvisor,
        IAppPathProvider paths,
        IFileSystemDialogService fileSystemDialogService,
        ProjectBackupService projectBackupService,
        IFileDialogService fileDialogService,
        IDialogService dialogService,
        ZipPackageInspector packageInspector,
        ProjectUnlockService projectUnlockService,
        ILogger<ProjectDashboardViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.businessProfileRepository = businessProfileRepository;
        this.sampleRepository = sampleRepository;
        this.dashboardRepository = dashboardRepository;
        this.dashboardAdvisor = dashboardAdvisor;
        this.paths = paths;
        this.fileSystemDialogService = fileSystemDialogService;
        this.projectBackupService = projectBackupService;
        this.fileDialogService = fileDialogService;
        this.dialogService = dialogService;
        this.packageInspector = packageInspector;
        this.projectUnlockService = projectUnlockService;
        this.logger = logger;
    }

    public ObservableCollection<DashboardMetricCardViewModel> Metrics { get; } = new();

    public ObservableCollection<DashboardStepViewModel> Steps { get; } = new();

    public ObservableCollection<NavigationActionViewModel> QuickActions { get; } = new();

    public string ProjectName => FirstNonEmpty(
        sessionState.CurrentBusinessProfile?.Business.Name,
        sessionState.CurrentProject?.Name) ?? "Project";

    public string ProjectDescription => FirstNonEmpty(
        sessionState.CurrentBusinessProfile?.Business.Description,
        sessionState.CurrentProject?.Description) ?? "Local offline workspace";

    public string Language => FirstNonEmpty(
        sessionState.CurrentBusinessProfile?.Business.Language,
        sessionState.CurrentProject?.Language) ?? "Not set";

    public string Industry => FirstNonEmpty(
        sessionState.CurrentBusinessProfile?.Business.Industry,
        sessionState.CurrentProject?.Industry) ?? "Not set";

    public string LastOpenedAtText => "Current session";

    public string BusinessProfileStatus
    {
        get
        {
            if (sessionState.CurrentBusinessProfile is null)
            {
                return "Not configured";
            }

            if (!profileReadiness.IsReady)
            {
                return profileReadiness.Summary;
            }

            BusinessProfile profile = sessionState.CurrentBusinessProfile;
            return $"Ready ({profile.Products.Count} products, {profile.Intents.Count} intents, {profile.Glossary.Count} glossary terms, {profile.RoutingRules.Count} routing rules)";
        }
    }

    public string ImportsStatus => snapshot.ImportCount == 0 ? "No imports" : $"{snapshot.ImportCount} imports";

    public string DatasetStatus => ProjectDashboardContentBuilder.GetDatasetStatus(snapshot, sampleSummary);

    public string ModelStatus => ProjectDashboardContentBuilder.GetModelStatus(snapshot);

    public bool CanEditBusinessProfile => CanUseProjectActions;

    public bool CanImportConversations => CanUseProjectActions && profileReadiness.IsReady;

    public bool CanReviewSamples => CanUseProjectActions && (sampleSummary.Total > 0 || snapshot.SampleCount > 0);

    public bool CanGenerateDataset => CanUseProjectActions
        && sampleSummary.Total > 0
        && sampleSummary.Unreviewed == 0
        && sampleSummary.Confirmed + sampleSummary.Corrected > 0;

    public bool CanTrainModel => CanUseProjectActions && snapshot.HasDataset;

    public bool CanViewEvaluation => CanUseProjectActions && snapshot.HasModel;

    public bool CanViewRecommendations => CanUseProjectActions && snapshot.HasModel;

    public bool CanViewReports => CanUseProjectActions;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public bool CanUseProjectActions => IsProjectAccessible && sessionState.CurrentProjectId is not null;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUseProjectActions))]
    [NotifyCanExecuteChangedFor(nameof(OpenProjectFolderCommand))]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportFullBackupCommand))]
    [NotifyCanExecuteChangedFor(nameof(RestoreBackupCommand))]
    private bool isProjectAccessible = true;

    [ObservableProperty]
    private string nextBestActionTitle = "Open a project";

    [ObservableProperty]
    private string nextBestActionDescription = "Choose or create a project to begin.";

    [ObservableProperty]
    private string nextBestActionLabel = "Back to home";

    [ObservableProperty]
    private ICommand? nextBestActionCommand;

    [ObservableProperty]
    private string nextBestActionKicker = "Next best action";

    [ObservableProperty]
    private bool nextBestActionIsBlocking;

    [ObservableProperty]
    private string nextBestActionIcon = "ArrowRightCircleOutline";

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        await LoadDashboardStateAsync();
    }

    [RelayCommand]
    private async Task BackToHomeAsync()
    {
        sessionState.ClearProjectScope();
        await navigationService.NavigateToAsync<WelcomeViewModel>();
    }

    [RelayCommand]
    private void EditBusinessProfile()
    {
        navigationService.NavigateTo<BusinessProfileViewModel>();
    }

    [RelayCommand]
    private void ImportConversations()
    {
        navigationService.NavigateTo<ImportConversationsViewModel>();
    }

    [RelayCommand]
    private void ReviewSamples()
    {
        navigationService.NavigateTo<ReviewSamplesViewModel>();
    }

    [RelayCommand]
    private void GenerateDataset()
    {
        navigationService.NavigateTo<DatasetViewModel>();
    }

    [RelayCommand]
    private void TrainModel()
    {
        navigationService.NavigateTo<TrainModelViewModel>();
    }

    [RelayCommand]
    private void ViewEvaluation()
    {
        navigationService.NavigateTo<EvaluationViewModel>();
    }

    [RelayCommand]
    private void ViewRecommendations()
    {
        navigationService.NavigateTo<RecommendationsViewModel>();
    }

    [RelayCommand]
    private void ViewReports()
    {
        navigationService.NavigateTo<ReportsViewModel>();
    }

    [RelayCommand(CanExecute = nameof(CanUseProjectActions))]
    private async Task RefreshAsync()
    {
        if (!CanUseProjectActions)
        {
            return;
        }

        await LoadDashboardStateAsync();
    }

    [RelayCommand(CanExecute = nameof(CanUseProjectActions))]
    private void OpenProjectFolder()
    {
        ErrorMessage = null;
        StatusMessage = null;
        if (!CanUseProjectActions)
        {
            return;
        }

        if (sessionState.CurrentProjectId is null)
        {
            ErrorMessage = "Current project folder is not available because no project is open.";
            return;
        }

        try
        {
            fileSystemDialogService.OpenFolder(paths.GetProjectDirectory(sessionState.CurrentProjectId));
            StatusMessage = "Current project folder opened.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to open project folder for project {ProjectId}.", sessionState.CurrentProjectId);
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseProjectActions))]
    private async Task ExportFullBackupAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;
        if (!CanUseProjectActions)
        {
            return;
        }

        if (sessionState.CurrentProjectId is null || sessionState.CurrentProject is null)
        {
            ErrorMessage = "Open a project before exporting a backup.";
            return;
        }

        string safeProjectName = TextPreview.Ellipsize(sessionState.CurrentProject.Name, 30)
            .Replace("...", string.Empty, StringComparison.Ordinal)
            .Replace(' ', '_');
        string suggestedFileName = $"{safeProjectName}.intentops-backup.zip";
        string? backupPath = fileDialogService.PickProjectBackupExportPath(suggestedFileName);
        if (backupPath is null)
        {
            return;
        }

        try
        {
            await projectBackupService.ExportAsync(sessionState.CurrentProjectId, backupPath, CancellationToken.None);
            StatusMessage = "Project backup exported.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to export full backup for project {ProjectId}.", sessionState.CurrentProjectId);
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
    }

    [RelayCommand(CanExecute = nameof(CanUseProjectActions))]
    private async Task RestoreBackupAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;
        if (!CanUseProjectActions)
        {
            return;
        }

        if (sessionState.CurrentProjectId is null || sessionState.CurrentProject is null)
        {
            const string message = "Open a project before restoring a backup.";
            ErrorMessage = message;
            dialogService.ShowError("Restore failed", message);
            return;
        }

        string? backupPath = fileDialogService.OpenProjectBackupFile();
        if (backupPath is null)
        {
            return;
        }

        PackageKind packageKind = packageInspector.Inspect(backupPath);
        if (packageKind != PackageKind.ProjectBackup)
        {
            ShowWrongProjectBackupMessage(packageKind);
            return;
        }

        bool confirmed = dialogService.Confirm(
            "Restore current project?",
            "This backup will overwrite the current project data. The backup must belong to the same project. This action cannot be undone. Do you want to continue?");

        if (!confirmed)
        {
            return;
        }

        try
        {
            string currentProjectId = sessionState.CurrentProjectId;
            ProjectBackupRestoreResult result = await projectBackupService.RestoreIntoProjectAsync(currentProjectId, backupPath, CancellationToken.None);

            sessionState.ClearProjectScope();
            sessionState.CurrentProjectId = result.Project.Id;
            sessionState.CurrentProject = result.Project;

            StatusMessage = "Project restored from backup.";
            await LoadDashboardStateAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to restore backup for project {ProjectId}.", sessionState.CurrentProjectId);
            string userMessage = UserFacingExceptionMessage.From(exception);
            ErrorMessage = userMessage;
            dialogService.ShowError("Restore failed", userMessage);
        }
    }

    private void ShowWrongProjectBackupMessage(PackageKind packageKind)
    {
        string message = packageKind switch
        {
            PackageKind.DatasetPackage => "This file is a dataset package. Open Dataset and use Import dataset instead.",
            PackageKind.ModelPackage => "This file is a trained model package. Open Train Model and use Import model instead.",
            _ => "This ZIP is not a valid IntentOps project backup."
        };

        dialogService.ShowError("Invalid project backup", message);
    }

    private async Task LoadDashboardStateAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            SetProjectUnavailable("No project is open. Go back to home and choose a project.");
            return;
        }

        try
        {
            ErrorMessage = null;
            StatusMessage = null;
            IsProjectAccessible = true;
            if (sessionState.CurrentProject is not null)
            {
                ProjectUnlockResult unlock = await projectUnlockService.EnsureUnlockedAsync(sessionState.CurrentProject, CancellationToken.None);
                if (!unlock.IsUnlocked)
                {
                    SetProjectUnavailable(unlock.WasCanceled
                        ? "Project unlock was canceled. Open the project again when you are ready."
                        : unlock.ErrorMessage);
                    return;
                }
            }

            BusinessProfile? profile = await businessProfileRepository.LoadAsync(sessionState.CurrentProjectId, CancellationToken.None);
            sessionState.CurrentBusinessProfile = profile;
            profileReadiness = BusinessProfileReadiness.From(profile);
            snapshot = await dashboardRepository.GetSnapshotAsync(sessionState.CurrentProjectId, CancellationToken.None);
            sampleSummary = await sampleRepository.GetSummaryAsync(sessionState.CurrentProjectId, CancellationToken.None);
            RebuildDashboard();
            RaiseDashboardProperties();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load dashboard state for project {ProjectId}.", sessionState.CurrentProjectId);
            SetProjectUnavailable(UserFacingExceptionMessage.From(exception));
        }
    }

    private void SetProjectUnavailable(string? message)
    {
        IsProjectAccessible = false;
        StatusMessage = null;
        ErrorMessage = string.IsNullOrWhiteSpace(message)
            ? "This project is unavailable. Go back to home and open it again."
            : message;

        sampleSummary = new SampleReviewSummary();
        snapshot = new ProjectDashboardSnapshot();
        profileReadiness = BusinessProfileReadiness.From(null);
        sessionState.CurrentBusinessProfile = null;

        Metrics.Clear();
        Steps.Clear();
        QuickActions.Clear();

        NextBestActionTitle = "Project unavailable";
        NextBestActionDescription = "IntentOps could not open this project database safely. Return to Home and choose a valid project or restore a valid backup.";
        NextBestActionLabel = "Back to home";
        NextBestActionCommand = BackToHomeCommand;
        NextBestActionIsBlocking = true;
        NextBestActionKicker = "Action required";
        NextBestActionIcon = "AlertCircleOutline";

        RaiseDashboardProperties();
    }

    private void RebuildDashboard()
    {
        ProjectDashboardAdvice advice = dashboardAdvisor.GetAdvice(snapshot, profileReadiness);
        NextBestActionTitle = advice.Title;
        NextBestActionDescription = advice.Description;
        NextBestActionLabel = advice.ActionLabel;
        NextBestActionCommand = ResolveCommand(advice.NextActionKey);
        NextBestActionIsBlocking = advice.NextActionKey == "business-profile";
        NextBestActionKicker = NextBestActionIsBlocking ? "Action required" : "Next best action";
        NextBestActionIcon = NextBestActionIsBlocking ? "AlertCircleOutline" : "ArrowRightCircleOutline";

        Metrics.Clear();
        Metrics.Add(CreateMetric("Conversations", snapshot.ConversationCount.ToString(), $"{snapshot.ImportCount} imports", "ForumOutline", "Info"));
        Metrics.Add(CreateMetric("Customer messages", snapshot.CustomerMessageCount.ToString(), $"{snapshot.MessageCount} total messages", "AccountOutline", "Info"));
        Metrics.Add(CreateMetric("Useful messages", snapshot.UsefulMessageCount.ToString(), "Ready for sample generation", "ChartTimelineVariant", "Success"));
        Metrics.Add(CreateMetric("Samples", snapshot.SampleCount.ToString(), $"{snapshot.ReviewedSampleCount} reviewed", "DatabaseOutline", "Info"));
        Metrics.Add(CreateMetric("Reviewed samples", snapshot.ReviewedSampleCount.ToString(), "Confirmed or corrected", "ChartTimelineVariant", "Success"));
        Metrics.Add(CreateMetric("Latest Macro F1", FormatPercent(snapshot.LatestMacroF1), "Latest evaluation", "ChartTimelineVariant", snapshot.LatestMacroF1 is >= 0.7d ? "Success" : "Warning"));

        Steps.Clear();
        Steps.Add(CreateStep(1, "Business Profile", profileReadiness.IsReady, sessionState.CurrentBusinessProfile is not null && !profileReadiness.IsReady, BusinessProfileStatus, "Products, intents, glossary and routing rules", "Open", "Domain", EditBusinessProfileCommand, CanEditBusinessProfile));
        Steps.Add(CreateStep(2, "Imported Conversations", snapshot.ImportCount > 0, false, $"{snapshot.ConversationCount} conversations", "JSON or CSV chatbot exports", "Import", "Import", ImportConversationsCommand, CanImportConversations));
        Steps.Add(CreateStep(
            3,
            "Reviewed Samples",
            sampleSummary.Total > 0 && sampleSummary.Unreviewed == 0 && sampleSummary.Confirmed + sampleSummary.Corrected > 0,
            sampleSummary.Unreviewed > 0,
            ProjectDashboardContentBuilder.GetReviewSamplesStepMetric(snapshot, sampleSummary),
            "Human review for dataset quality",
            "Review",
            "ChartTimelineVariant",
            ReviewSamplesCommand,
            CanReviewSamples));
        Steps.Add(CreateStep(4, "Dataset", snapshot.HasDataset, false, DatasetStatus, "Training-ready exports", "Build", "DatabaseOutline", GenerateDatasetCommand, CanGenerateDataset));
        Steps.Add(CreateStep(5, "Trained Model", snapshot.HasModel, false, ModelStatus, "Local ML.NET classifier", "Train", "Brain", TrainModelCommand, CanTrainModel));
        Steps.Add(CreateStep(
            6,
            "Evaluation",
            snapshot.HasEvaluation,
            snapshot.HasModel && !snapshot.HasEvaluation,
            snapshot.HasEvaluation ? FormatPercent(snapshot.LatestMacroF1) : snapshot.HasModel ? "Open to generate metrics" : "-",
            "Metrics and confusion matrix",
            "Open",
            "ChartTimelineVariant",
            ViewEvaluationCommand,
            CanViewEvaluation));
        Steps.Add(CreateStep(
            7,
            "Recommendations",
            snapshot.HasRecommendations,
            snapshot.HasModel && !snapshot.HasRecommendations,
            snapshot.HasRecommendations ? "Recommendations ready" : snapshot.HasModel ? "Generate improvement actions" : "Train a model first",
            "Improvement actions from gaps and evaluation signals",
            "Open",
            "LightbulbOutline",
            ViewRecommendationsCommand,
            CanViewRecommendations));
        Steps.Add(CreateStep(
            8,
            "Reports",
            snapshot.HasReports,
            false,
            snapshot.HasReports ? "Reports ready" : "No reports yet",
            "Offline HTML exports for review and sharing",
            "Open",
            "FolderOutline",
            ViewReportsCommand,
            CanViewReports));

        QuickActions.Clear();
        QuickActions.Add(CreateAction("Business Profile", "Edit intents, glossary and routing rules.", "Domain", CanEditBusinessProfile, EditBusinessProfileCommand));
        QuickActions.Add(CreateAction("Import Conversations", "Bring new chatbot exports into the project.", "Import", CanImportConversations, ImportConversationsCommand));
        QuickActions.Add(CreateAction("Review Samples", "Confirm and correct generated samples.", "ChartTimelineVariant", CanReviewSamples, ReviewSamplesCommand));
        QuickActions.Add(CreateAction("Dataset", "Build JSON, JSONL and CSV datasets.", "DatabaseOutline", CanGenerateDataset, GenerateDatasetCommand));
        QuickActions.Add(CreateAction("Train Classifier", "Train the local ML.NET model.", "Brain", CanTrainModel, TrainModelCommand));
        QuickActions.Add(CreateAction("Evaluation", "Review model metrics and confusion matrix.", "ChartTimelineVariant", CanViewEvaluation, ViewEvaluationCommand));
        QuickActions.Add(CreateAction("Recommendations", "Review improvement actions and detected gaps.", "LightbulbOutline", CanViewRecommendations, ViewRecommendationsCommand));
        QuickActions.Add(CreateAction("Reports", "Generate offline HTML reports.", "FolderOutline", CanViewReports, ViewReportsCommand));
    }

    private ICommand? ResolveCommand(string key)
    {
        return key switch
        {
            "business-profile" => EditBusinessProfileCommand,
            "import" => ImportConversationsCommand,
            "review" => ReviewSamplesCommand,
            "dataset" => GenerateDatasetCommand,
            "train" => TrainModelCommand,
            "evaluation" => ViewEvaluationCommand,
            "recommendations" => ViewRecommendationsCommand,
            "reports" => ViewReportsCommand,
            _ => ViewReportsCommand
        };
    }

    private static DashboardMetricCardViewModel CreateMetric(string title, string value, string caption, string icon, string severity)
    {
        return new DashboardMetricCardViewModel
        {
            Title = title,
            Value = value,
            Caption = caption,
            Icon = icon,
            Severity = severity
        };
    }

    private static DashboardStepViewModel CreateStep(
        int index,
        string title,
        bool ready,
        bool needsAttention,
        string metric,
        string description,
        string actionLabel,
        string icon,
        ICommand? command,
        bool canExecute)
    {
        return new DashboardStepViewModel
        {
            Index = index,
            Title = title,
            Status = ready ? "Ready" : needsAttention ? "Needs attention" : "Missing",
            Metric = metric,
            Description = description,
            ActionLabel = actionLabel,
            Icon = icon,
            IsReady = ready,
            NeedsAttention = needsAttention,
            IsMissing = !ready && !needsAttention,
            CanExecute = canExecute,
            Command = command
        };
    }

    private static NavigationActionViewModel CreateAction(string title, string description, string icon, bool isEnabled, ICommand? command)
    {
        return new NavigationActionViewModel
        {
            Title = title,
            Description = description,
            Icon = icon,
            IsEnabled = isEnabled,
            Command = command
        };
    }

    private static string FormatPercent(double? value)
    {
        if (value is null)
        {
            return "-";
        }

        return value.Value.ToString("P0");
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (string? value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return null;
    }

    private void RaiseDashboardProperties()
    {
        OnPropertyChanged(nameof(ProjectName));
        OnPropertyChanged(nameof(ProjectDescription));
        OnPropertyChanged(nameof(Language));
        OnPropertyChanged(nameof(Industry));
        OnPropertyChanged(nameof(BusinessProfileStatus));
        OnPropertyChanged(nameof(ImportsStatus));
        OnPropertyChanged(nameof(DatasetStatus));
        OnPropertyChanged(nameof(ModelStatus));
        OnPropertyChanged(nameof(CanUseProjectActions));
        OnPropertyChanged(nameof(CanEditBusinessProfile));
        OnPropertyChanged(nameof(CanImportConversations));
        OnPropertyChanged(nameof(CanReviewSamples));
        OnPropertyChanged(nameof(CanGenerateDataset));
        OnPropertyChanged(nameof(CanTrainModel));
        OnPropertyChanged(nameof(CanViewEvaluation));
        OnPropertyChanged(nameof(CanViewRecommendations));
        OnPropertyChanged(nameof(CanViewReports));
    }
}
