using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Datasets;
using IntentOps.Core.Packaging;
using IntentOps.Core.Persistence;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class DatasetViewModel : ObservableObject, IAsyncInitializable
{
    private const int PreviewLimit = 20;

    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IAppPathProvider paths;
    private readonly IDatasetBuilder datasetBuilder;
    private readonly DatasetBuildAnalyzer analyzer;
    private readonly IntentDatasetJsonExporter jsonExporter;
    private readonly IntentDatasetJsonlExporter jsonlExporter;
    private readonly IntentDatasetCsvExporter csvExporter;
    private readonly IFileDialogService fileDialogService;
    private readonly SampleRepository sampleRepository;
    private readonly DatasetHistoryRepository datasetHistoryRepository;
    private readonly DatasetPackageService datasetPackageService;
    private readonly ZipPackageInspector packageInspector;
    private readonly IDialogService dialogService;
    private readonly ILogger<DatasetViewModel> logger;

    public DatasetViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IAppPathProvider paths,
        IDatasetBuilder datasetBuilder,
        DatasetBuildAnalyzer analyzer,
        IntentDatasetJsonExporter jsonExporter,
        IntentDatasetJsonlExporter jsonlExporter,
        IntentDatasetCsvExporter csvExporter,
        IFileDialogService fileDialogService,
        SampleRepository sampleRepository,
        DatasetHistoryRepository datasetHistoryRepository,
        DatasetPackageService datasetPackageService,
        ZipPackageInspector packageInspector,
        IDialogService dialogService,
        ILogger<DatasetViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.paths = paths;
        this.datasetBuilder = datasetBuilder;
        this.analyzer = analyzer;
        this.jsonExporter = jsonExporter;
        this.jsonlExporter = jsonlExporter;
        this.csvExporter = csvExporter;
        this.fileDialogService = fileDialogService;
        this.sampleRepository = sampleRepository;
        this.datasetHistoryRepository = datasetHistoryRepository;
        this.datasetPackageService = datasetPackageService;
        this.packageInspector = packageInspector;
        this.dialogService = dialogService;
        this.logger = logger;
    }

    public ObservableCollection<DatasetDistributionRowViewModel> Distribution { get; } = new();
    public ObservableCollection<DatasetWarningViewModel> Warnings { get; } = new();
    public ObservableCollection<DatasetSamplePreviewViewModel> PreviewSamples { get; } = new();
    public ObservableCollection<DatasetHistoryItemViewModel> DatasetHistory { get; } = new();
    public bool HasDataset => CurrentDataset is not null;
    public bool ShowSelectedDatasetDetails => HasDataset && !IsBuildPanelVisible;
    public bool CanExport => ShowSelectedDatasetDetails;
    public bool CanContinueToTraining => HasDataset && !IsBusy;
    public bool CanBalanceWithMaxSamples => BalanceClasses;
    public bool HasDatasetHistory => DatasetHistory.Count > 0;
    public bool HasNoDatasetHistory => !HasDatasetHistory;
    public bool ShowBuildPanel => IsBuildPanelVisible || HasNoDatasetHistory;
    public bool ShowDatasetViewer => HasDatasetHistory && !IsBuildPanelVisible;
    public bool HasWarnings => Warnings.Count > 0;
    public bool HasNoWarnings => !HasWarnings;
    public string BuildDatasetButtonText => HasDataset ? "Create dataset version" : "Build dataset";
    public string SelectedDatasetTitlePreview => TextPreview.Ellipsize(SelectedDatasetTitle, 30);

    [ObservableProperty]
    private int minExamplesPerIntent = 5;

    [ObservableProperty]
    private string? datasetName;

    [ObservableProperty]
    private bool dropIntentsBelowMinimum;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanBalanceWithMaxSamples))]
    private bool balanceClasses;

    [ObservableProperty]
    private int? maxSamplesPerIntent;

    [ObservableProperty]
    private string? notes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDataset))]
    [NotifyPropertyChangedFor(nameof(ShowSelectedDatasetDetails))]
    [NotifyPropertyChangedFor(nameof(CanExport))]
    [NotifyPropertyChangedFor(nameof(CanContinueToTraining))]
    [NotifyPropertyChangedFor(nameof(BuildDatasetButtonText))]
    private IntentDataset? currentDataset;

    [ObservableProperty]
    private int totalSamples;

    [ObservableProperty]
    private int intentsCovered;

    [ObservableProperty]
    private string averageSamplesPerIntentText = "0.0";

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanContinueToTraining))]
    private bool isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowBuildPanel))]
    [NotifyPropertyChangedFor(nameof(ShowDatasetViewer))]
    [NotifyPropertyChangedFor(nameof(ShowSelectedDatasetDetails))]
    [NotifyPropertyChangedFor(nameof(CanExport))]
    private bool isBuildPanelVisible;

    [ObservableProperty]
    private DatasetHistoryItemViewModel? selectedDatasetHistoryItem;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedDatasetTitlePreview))]
    private string selectedDatasetTitle = "No dataset selected";

    [ObservableProperty]
    private string selectedDatasetSubtitle = "Create a dataset to continue.";

    [ObservableProperty]
    private string selectedDatasetCreatedAt = "-";

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        await LoadDatasetHistoryAsync();
    }

    partial void OnSelectedDatasetHistoryItemChanged(DatasetHistoryItemViewModel? value)
    {
        _ = SelectDatasetFromHistoryAsync(value);
    }

    [RelayCommand]
    private async Task BuildDatasetAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            StatusMessage = "Open a project before building a dataset.";
            return;
        }

        if (sessionState.CurrentBusinessProfile is null)
        {
            StatusMessage = "Business Profile is required before building a dataset.";
            return;
        }

        try
        {
            IsBusy = true;
            SampleReviewSummary reviewSummary = await sampleRepository.GetSummaryAsync(sessionState.CurrentProjectId, CancellationToken.None);

            if (reviewSummary.Total == 0)
            {
                StatusMessage = "Import and review samples before building a dataset.";
                return;
            }

            if (reviewSummary.Unreviewed > 0)
            {
                StatusMessage = $"Review all samples before building a dataset. {reviewSummary.Unreviewed} unreviewed remaining.";
                return;
            }

            if (reviewSummary.Confirmed + reviewSummary.Corrected == 0)
            {
                StatusMessage = "Confirm or correct at least one sample before building a dataset.";
                return;
            }

            if (HasDataset && !dialogService.Confirm(
                    "Create a new dataset version?",
                    "A dataset is already selected. Building again will create a new dataset version and keep the previous one in history. Do you want to continue?"))
            {
                return;
            }

            string? datasetName = TextPreview.Clamp(DatasetName, 30);
            string? notes = TextPreview.Clamp(Notes, 200);

            DatasetBuildOptions options = new()
            {
                DatasetName = datasetName,
                MinExamplesPerIntent = Math.Max(0, MinExamplesPerIntent),
                DropIntentsBelowMinimum = DropIntentsBelowMinimum,
                BalanceClasses = BalanceClasses,
                MaxSamplesPerIntent = MaxSamplesPerIntent,
                Notes = notes
            };
            IntentDataset dataset = await datasetBuilder.BuildAsync(sessionState.CurrentProjectId, sessionState.CurrentBusinessProfile, options, CancellationToken.None);
            string targetDirectory = paths.GetProjectDatasetsDirectory(sessionState.CurrentProjectId);
            await jsonExporter.ExportAsync(dataset, targetDirectory, CancellationToken.None);
            await jsonlExporter.ExportAsync(dataset, targetDirectory, CancellationToken.None);
            await csvExporter.ExportAsync(dataset, targetDirectory, CancellationToken.None);
            IReadOnlyList<DatasetBuildWarning> warnings = datasetBuilder is DatasetBuilder concreteBuilder
                ? concreteBuilder.LastWarnings
                : Array.Empty<DatasetBuildWarning>();
            DatasetBuildSummary summary = analyzer.Analyze(dataset, warnings);
            ApplySummary(dataset, summary);
            StatusMessage = "Dataset generated and selected.";
            await LoadDatasetHistoryAsync();
            SelectedDatasetHistoryItem = DatasetHistory.FirstOrDefault(item => item.DatasetId == dataset.DatasetId);
            IsBuildPanelVisible = false;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to build dataset for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportJsonAsync()
    {
        await ExportAsync(jsonExporter);
    }

    [RelayCommand]
    private async Task ExportJsonlAsync()
    {
        await ExportAsync(jsonlExporter);
    }

    [RelayCommand]
    private async Task ExportCsvAsync()
    {
        await ExportAsync(csvExporter);
    }

    [RelayCommand]
    private void BackToDashboard()
    {
        navigationService.NavigateTo<ProjectDashboardViewModel>();
    }

    [RelayCommand]
    private async Task ContinueToTrainingAsync()
    {
        if (!HasDataset)
        {
            StatusMessage = "Build a dataset before continuing to training.";
            return;
        }

        await navigationService.NavigateToAsync<TrainModelViewModel>(
            new TrainingNavigationParameters(CurrentDataset?.DatasetId));
    }

    [RelayCommand]
    private async Task ExportDatasetPackageAsync()
    {
        if (CurrentDataset is null)
        {
            StatusMessage = "Select a dataset before exporting a package.";
            return;
        }

        string safeName = TextPreview.Ellipsize(CurrentDataset.DisplayName ?? CurrentDataset.DatasetId, 30)
            .Replace("...", string.Empty, StringComparison.Ordinal)
            .Replace(' ', '_');
        string suggestedFileName = $"{safeName}.intentops-dataset.zip";
        string? packagePath = fileDialogService.PickDatasetPackageExportPath(suggestedFileName);
        if (packagePath is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            await datasetPackageService.ExportAsync(CurrentDataset, packagePath, CancellationToken.None);
            StatusMessage = "Dataset package exported.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to export dataset package for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ImportDatasetPackageAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            StatusMessage = "Open a project before importing a dataset.";
            return;
        }

        string? packagePath = fileDialogService.OpenDatasetPackageFile();
        if (packagePath is null)
        {
            return;
        }

        PackageKind packageKind = packageInspector.Inspect(packagePath);
        if (packageKind != PackageKind.DatasetPackage)
        {
            ShowWrongDatasetPackageMessage(packageKind);
            return;
        }

        try
        {
            IsBusy = true;
            DatasetPackageImportResult result = await datasetPackageService.ImportAsync(sessionState.CurrentProjectId, packagePath, CancellationToken.None);

            CurrentDataset = result.Dataset;

            DatasetBuildSummary summary = analyzer.Analyze(result.Dataset, Array.Empty<DatasetBuildWarning>());
            ApplySummary(result.Dataset, summary);

            await LoadDatasetHistoryAsync();

            DatasetHistoryItemViewModel? imported = DatasetHistory.FirstOrDefault(item => item.DatasetId == result.Dataset.DatasetId);
            if (imported is not null)
            {
                SelectedDatasetHistoryItem = imported;
            }

            IsBuildPanelVisible = false;
            StatusMessage = result.WasRenamed
                ? $"Dataset imported as {TextPreview.Ellipsize(result.Dataset.DatasetId, 30)}."
                : "Dataset imported and selected.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to import dataset package for project {ProjectId}.", sessionState.CurrentProjectId);
            string userMessage = UserFacingExceptionMessage.From(exception);
            StatusMessage = userMessage;
            dialogService.ShowError("Dataset import failed", userMessage);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowWrongDatasetPackageMessage(PackageKind packageKind)
    {
        string message = packageKind switch
        {
            PackageKind.ModelPackage => "This file is a trained model package. Open Train Model and use Import model instead.",
            PackageKind.ProjectBackup => "This file is a full project backup. Use Restore on the Project Dashboard instead.",
            _ => "This ZIP is not a valid IntentOps dataset package."
        };

        dialogService.ShowError("Invalid dataset package", message);
    }

    [RelayCommand]
    private void CreateNewDataset()
    {
        IsBuildPanelVisible = true;
        DatasetName = null;
        Notes = null;
        StatusMessage = "Create a new dataset version from the current reviewed samples.";
    }

    [RelayCommand]
    private void CancelCreateDataset()
    {
        if (DatasetHistory.Count == 0)
        {
            return;
        }

        IsBuildPanelVisible = false;
        StatusMessage = null;
    }

    [RelayCommand]
    private async Task DeleteSelectedDatasetAsync()
    {
        if (SelectedDatasetHistoryItem is null)
        {
            StatusMessage = "Select a dataset before deleting.";
            return;
        }

        bool confirmed = dialogService.Confirm(
            "Delete dataset?",
            $"This will delete \"{SelectedDatasetHistoryItem.DisplayName}\" and its export files from this project. This action cannot be undone. Do you want to continue?");

        if (!confirmed)
        {
            return;
        }

        try
        {
            IsBusy = true;
            string deletedDatasetId = SelectedDatasetHistoryItem.DatasetId;
            await datasetHistoryRepository.DeleteDatasetAsync(SelectedDatasetHistoryItem.Item, CancellationToken.None);

            if (CurrentDataset?.DatasetId == deletedDatasetId)
            {
                CurrentDataset = null;
                SelectedDatasetTitle = "No dataset selected";
                SelectedDatasetSubtitle = "Create a dataset to continue.";
                SelectedDatasetCreatedAt = "-";
                Distribution.Clear();
                Warnings.Clear();
                PreviewSamples.Clear();
                TotalSamples = 0;
                IntentsCovered = 0;
                AverageSamplesPerIntentText = "0.0";
                OnPropertyChanged(nameof(HasWarnings));
                OnPropertyChanged(nameof(HasNoWarnings));
            }

            StatusMessage = "Dataset deleted.";
            await LoadDatasetHistoryAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to delete dataset {DatasetId} for project {ProjectId}.", SelectedDatasetHistoryItem?.DatasetId, sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ExportAsync(IIntentDatasetExporter exporter)
    {
        if (CurrentDataset is null)
        {
            StatusMessage = "Build a dataset before exporting.";
            return;
        }

        string suggested = $"{CurrentDataset.DatasetId}{exporter.Extension}";
        string? filePath = fileDialogService.PickDatasetExportPath(exporter.Extension, suggested);
        if (filePath is null)
        {
            return;
        }

        await exporter.ExportToFileAsync(CurrentDataset, filePath, CancellationToken.None);
        StatusMessage = $"Dataset exported to {filePath}.";
    }

    private async Task LoadDatasetHistoryAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            return;
        }

        try
        {
            IReadOnlyList<DatasetHistoryItem> history = await datasetHistoryRepository.LoadHistoryAsync(sessionState.CurrentProjectId, CancellationToken.None);
            DatasetHistory.Clear();
            foreach (DatasetHistoryItem item in history)
            {
                DatasetHistory.Add(new DatasetHistoryItemViewModel(item));
            }

            NotifyHistoryStateChanged();

            DatasetHistoryItemViewModel? selected = null;
            if (CurrentDataset?.DatasetId is not null)
            {
                selected = DatasetHistory.FirstOrDefault(item => item.DatasetId == CurrentDataset.DatasetId);
            }

            selected ??= DatasetHistory.FirstOrDefault();
            SelectedDatasetHistoryItem = selected;
            IsBuildPanelVisible = DatasetHistory.Count == 0;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load dataset history for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
    }

    private async Task SelectDatasetFromHistoryAsync(DatasetHistoryItemViewModel? value)
    {
        if (value is null)
        {
            return;
        }

        try
        {
            IntentDataset? dataset = await datasetHistoryRepository.LoadDatasetAsync(value.FilePath, CancellationToken.None);
            if (dataset is null)
            {
                StatusMessage = "Could not load the selected dataset.";
                return;
            }

            DatasetBuildSummary summary = analyzer.Analyze(dataset, Array.Empty<DatasetBuildWarning>());
            ApplySummary(dataset, summary);
            SelectedDatasetTitle = string.IsNullOrWhiteSpace(dataset.DisplayName) ? dataset.DatasetId : dataset.DisplayName;
            SelectedDatasetSubtitle = $"{dataset.DatasetId} - {dataset.Samples.Count} samples";
            SelectedDatasetCreatedAt = dataset.CreatedAt == default ? "-" : dataset.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            StatusMessage = null;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to select dataset from history for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
    }

    private void ApplySummary(IntentDataset dataset, DatasetBuildSummary summary)
    {
        CurrentDataset = dataset;
        TotalSamples = summary.TotalSamples;
        IntentsCovered = summary.IntentsCovered;
        AverageSamplesPerIntentText = summary.AverageSamplesPerIntent.ToString("0.0");
        Distribution.Clear();
        foreach (DatasetIntentDistribution item in summary.Distribution)
        {
            Distribution.Add(new DatasetDistributionRowViewModel(item));
        }

        Warnings.Clear();
        foreach (DatasetBuildWarning warning in summary.Warnings)
        {
            Warnings.Add(new DatasetWarningViewModel(warning));
        }

        OnPropertyChanged(nameof(HasWarnings));
        OnPropertyChanged(nameof(HasNoWarnings));

        PreviewSamples.Clear();
        foreach (IntentDatasetSample sample in dataset.Samples.Take(PreviewLimit))
        {
            PreviewSamples.Add(new DatasetSamplePreviewViewModel(sample));
        }

        OnPropertyChanged(nameof(CanContinueToTraining));
        OnPropertyChanged(nameof(BuildDatasetButtonText));
    }

    private void NotifyHistoryStateChanged()
    {
        OnPropertyChanged(nameof(HasDatasetHistory));
        OnPropertyChanged(nameof(HasNoDatasetHistory));
        OnPropertyChanged(nameof(ShowBuildPanel));
        OnPropertyChanged(nameof(ShowDatasetViewer));
        OnPropertyChanged(nameof(ShowSelectedDatasetDetails));
        OnPropertyChanged(nameof(CanExport));
    }
}
