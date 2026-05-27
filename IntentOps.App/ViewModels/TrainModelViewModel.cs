using System.Collections.ObjectModel;
using System.IO;
using System.Windows.Shell;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Events;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Datasets;
using IntentOps.Core.Packaging;
using IntentOps.Core.Training;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class TrainModelViewModel : ObservableObject, ITaskbarProgressSource, IAsyncInitializable, IDisposable
{
    private const string AllDatasetsOptionId = "__all_datasets__";
    private const string NewModelTargetId = "__new_model__";

    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IAppPathProvider paths;
    private readonly IIntentClassifierTrainer trainer;
    private readonly DatasetHistoryRepository datasetHistoryRepository;
    private readonly ModelHistoryRepository modelHistoryRepository;
    private readonly ModelPackageExporter modelPackageExporter;
    private readonly IFileDialogService fileDialogService;
    private readonly ZipPackageInspector packageInspector;
    private readonly IDialogService dialogService;
    private readonly ILogger<TrainModelViewModel> logger;
    private readonly CancellationTokenSource viewModelCancellation = new();
    private CancellationTokenSource? operationCancellation;
    private string? pendingSelectedDatasetId;
    private string? pendingSelectedModelId;

    public TrainModelViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IAppPathProvider paths,
        IIntentClassifierTrainer trainer,
        DatasetHistoryRepository datasetHistoryRepository,
        ModelHistoryRepository modelHistoryRepository,
        ModelPackageExporter modelPackageExporter,
        IFileDialogService fileDialogService,
        ZipPackageInspector packageInspector,
        IDialogService dialogService,
        ILogger<TrainModelViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.paths = paths;
        this.trainer = trainer;
        this.datasetHistoryRepository = datasetHistoryRepository;
        this.modelHistoryRepository = modelHistoryRepository;
        this.modelPackageExporter = modelPackageExporter;
        this.fileDialogService = fileDialogService;
        this.packageInspector = packageInspector;
        this.dialogService = dialogService;
        this.logger = logger;
    }

    public ObservableCollection<DatasetTrainingOptionViewModel> DatasetOptions { get; } = new();
    public ObservableCollection<ModelFamilyViewModel> ModelFamilies { get; } = new();
    public ObservableCollection<ModelTrainingRunViewModel> TrainedDatasetsForSelectedModel { get; } = new();
    public ObservableCollection<ModelTargetOptionViewModel> TargetModelOptions { get; } = new();
    public ObservableCollection<IntentMetricRowViewModel> MetricsRows { get; } = new();
    public ObservableCollection<string> Warnings { get; } = new();
    public bool HasModelHistory => ModelFamilies.Count > 0;
    public bool HasNoModelHistory => !HasModelHistory;
    public int ModelFamilyCount => ModelFamilies.Count;
    public bool HasSelectedRun => SelectedTrainingRun is not null;
    public bool ShowExistingModelPanel => IsUsingExistingModel;
    public bool ShowCreateTrainingRunPanel => !IsUsingExistingModel;
    public int ModelWorkspaceTabIndex
    {
        get => IsUsingExistingModel ? 0 : 1;
        set
        {
            if (value == 0)
            {
                UseExistingModel();
                return;
            }

            CreateNewTrainingRun();
        }
    }

    public bool SelectedRunDatasetExists => SelectedTrainingRun is not null
        && DatasetOptions.Any(option => !option.IsAllDatasets && option.Id == SelectedTrainingRun.DatasetId);
    public bool HasActiveOperation => operationCancellation is not null;
    public bool CanStartOperation => operationCancellation is null;
    public bool CanCancelOperation => operationCancellation is not null && !operationCancellation.IsCancellationRequested;
    public bool CanImportModelPackage => CanStartOperation && sessionState.CurrentProjectId is not null;
    public bool CanExportSelectedModel => CanStartOperation && SelectedTrainingRun is not null;
    public bool CanDeleteSelectedModelRun => CanStartOperation && SelectedTrainingRun is not null;
    public bool CanTrainNewVersionFromSelectedModel => CanStartOperation && SelectedModelFamily is not null;
    public bool CanContinueToEvaluation => HasSelectedRun && SelectedRunDatasetExists && !IsTraining && CanStartOperation;
    public bool HasDuplicateTrainingWarning => !string.IsNullOrWhiteSpace(DuplicateTrainingWarning);
    public bool HasTrainingBlocker => !string.IsNullOrWhiteSpace(TrainingBlockerMessage);
    public bool CanTrain => !IsTraining
        && CanStartOperation
        && ShowCreateTrainingRunPanel
        && GetDatasetsToTrain().Count > 0
        && string.IsNullOrWhiteSpace(TrainingBlockerMessage);
    public string MinMaxSamplesPerIntentText => $"{MinSamplesPerIntent} / {MaxSamplesPerIntent}";
    public string SelectedModelTitlePreview => TextPreview.Ellipsize(SelectedModelTitle, 30);
    public string DatasetIdPreview => TextPreview.Ellipsize(DatasetId, 30);
    public string SelectedDatasetTitle => SelectedDatasetOption?.DisplayName ?? "No dataset selected";

    [ObservableProperty]
    private DatasetTrainingOptionViewModel? selectedDatasetOption;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTrainNewVersionFromSelectedModel))]
    [NotifyCanExecuteChangedFor(nameof(TrainNewVersionFromSelectedModelCommand))]
    private ModelFamilyViewModel? selectedModelFamily;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedRun))]
    [NotifyPropertyChangedFor(nameof(SelectedRunDatasetExists))]
    [NotifyPropertyChangedFor(nameof(CanContinueToEvaluation))]
    [NotifyPropertyChangedFor(nameof(CanExportSelectedModel))]
    [NotifyPropertyChangedFor(nameof(CanDeleteSelectedModelRun))]
    [NotifyCanExecuteChangedFor(nameof(ExportSelectedModelCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedModelRunCommand))]
    [NotifyCanExecuteChangedFor(nameof(ContinueToEvaluationCommand))]
    private ModelTrainingRunViewModel? selectedTrainingRun;

    [ObservableProperty]
    private ModelTargetOptionViewModel? selectedTargetModelOption;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowExistingModelPanel))]
    [NotifyPropertyChangedFor(nameof(ShowCreateTrainingRunPanel))]
    [NotifyPropertyChangedFor(nameof(CanTrain))]
    [NotifyCanExecuteChangedFor(nameof(TrainLocalModelCommand))]
    private bool isUsingExistingModel = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDuplicateTrainingWarning))]
    private string? duplicateTrainingWarning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTrainingBlocker))]
    [NotifyPropertyChangedFor(nameof(CanTrain))]
    [NotifyCanExecuteChangedFor(nameof(TrainLocalModelCommand))]
    private string? trainingBlockerMessage;

    [ObservableProperty]
    private string modelName = "Intent classifier";

    [ObservableProperty]
    private string? notes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedModelTitlePreview))]
    private string selectedModelTitle = "No model selected";

    [ObservableProperty]
    private string selectedModelSubtitle = "Select or train a model to continue.";

    [ObservableProperty]
    private string selectedDatasetAlreadyTrainedText = "No";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DatasetIdPreview))]
    private string datasetId = "No dataset";

    [ObservableProperty]
    private int totalSamples;

    [ObservableProperty]
    private int intentsCovered;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MinMaxSamplesPerIntentText))]
    private int minSamplesPerIntent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MinMaxSamplesPerIntentText))]
    private int maxSamplesPerIntent;

    [ObservableProperty]
    private int testSplitPercent = 20;

    [ObservableProperty]
    private int seed = DefaultValues.TrainingSeed;

    [ObservableProperty]
    private int maxIterations = DefaultValues.MaximumTrainingIterations;

    [ObservableProperty]
    private int minimumSamples = DefaultValues.MinimumReviewedSamplesForTraining;

    [ObservableProperty]
    private int minimumSamplesPerIntent = DefaultValues.MinimumSamplesPerIntentForTraining;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTrain))]
    [NotifyPropertyChangedFor(nameof(CanContinueToEvaluation))]
    [NotifyPropertyChangedFor(nameof(CanCancelOperation))]
    [NotifyCanExecuteChangedFor(nameof(CancelOperationCommand))]
    [NotifyCanExecuteChangedFor(nameof(TrainLocalModelCommand))]
    [NotifyCanExecuteChangedFor(nameof(ContinueToEvaluationCommand))]
    private bool isTraining;

    [ObservableProperty]
    private int progressValue;

    [ObservableProperty]
    private TaskbarItemProgressState taskbarProgressState = TaskbarItemProgressState.None;

    [ObservableProperty]
    private double taskbarProgressValue;

    [ObservableProperty]
    private string currentStage = "Ready";

    [ObservableProperty]
    private string currentMessage = "Ready to train local model.";

    [ObservableProperty]
    private string? statusMessage;

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        TrainingNavigationParameters? parameters = context.GetParameters<TrainingNavigationParameters>();
        if (!string.IsNullOrWhiteSpace(parameters?.SelectedDatasetId))
        {
            pendingSelectedDatasetId = parameters.SelectedDatasetId;
        }

        if (!string.IsNullOrWhiteSpace(parameters?.SelectedModelId))
        {
            pendingSelectedModelId = parameters.SelectedModelId;
        }

        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(
            viewModelCancellation.Token,
            cancellationToken);

        await LoadAsync(linked.Token);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanContinueToEvaluation))]
    [NotifyPropertyChangedFor(nameof(HasSelectedRun))]
    private bool hasResult;

    [ObservableProperty]
    private string accuracyText = "-";

    [ObservableProperty]
    private string macroF1Text = "-";

    [ObservableProperty]
    private string microF1Text = "-";

    [ObservableProperty]
    private string logLossText = "-";

    partial void OnSelectedDatasetOptionChanged(DatasetTrainingOptionViewModel? value)
    {
        RefreshDatasetSummary();
        RefreshDuplicateState();
        OnPropertyChanged(nameof(SelectedDatasetTitle));
    }

    partial void OnSelectedModelFamilyChanged(ModelFamilyViewModel? value)
    {
        RefreshRunsForSelectedModel();
    }

    partial void OnSelectedTrainingRunChanged(ModelTrainingRunViewModel? value)
    {
        if (value is not null)
        {
            _ = ApplySelectedRunAsync(value);
        }
    }

    partial void OnSelectedTargetModelOptionChanged(ModelTargetOptionViewModel? value)
    {
        if (value?.Family is not null)
        {
            ModelName = value.Family.ModelFamilyName;
        }

        RefreshDuplicateState();
    }

    partial void OnIsUsingExistingModelChanged(bool value)
    {
        RefreshDuplicateState();
        OnPropertyChanged(nameof(ShowExistingModelPanel));
        OnPropertyChanged(nameof(ShowCreateTrainingRunPanel));
        OnPropertyChanged(nameof(ModelWorkspaceTabIndex));
    }

    partial void OnProgressValueChanged(int value)
    {
        if (operationCancellation is not null && IsTraining)
        {
            SetTaskbarProgress(TaskbarItemProgressState.Normal, value / 100d);
        }
    }

    [RelayCommand]
    private void UseExistingModel()
    {
        IsUsingExistingModel = true;
    }

    [RelayCommand]
    private void CreateNewTrainingRun()
    {
        IsUsingExistingModel = false;
        SelectedTargetModelOption ??= TargetModelOptions.FirstOrDefault();
        RefreshDuplicateState();
    }

    [RelayCommand(CanExecute = nameof(CanExecuteTrainNewVersionFromSelectedModel))]
    private void TrainNewVersionFromSelectedModel()
    {
        if (SelectedModelFamily is null)
        {
            StatusMessage = "Select an existing model before creating a new training version.";
            return;
        }

        ModelTargetOptionViewModel? target = TargetModelOptions.FirstOrDefault(option =>
            option.Family?.ModelFamilyId == SelectedModelFamily.ModelFamilyId);

        if (target is null)
        {
            StatusMessage = "The selected model is not available as a training target.";
            return;
        }

        IsUsingExistingModel = false;
        SelectedTargetModelOption = target;
        ModelName = SelectedModelFamily.ModelFamilyName;
        StatusMessage = $"Preparing a new training run for {SelectedModelFamily.ModelFamilyName}.";
        RefreshDuplicateState();
    }

    [RelayCommand(CanExecute = nameof(CanCancelOperation))]
    private void CancelOperation()
    {
        if (operationCancellation is null || operationCancellation.IsCancellationRequested)
        {
            return;
        }

        operationCancellation.Cancel();
        CurrentStage = "Cancelling";
        CurrentMessage = "Cancellation requested. IntentOps will stop after the current safe step.";
        StatusMessage = "Cancelling current operation...";
        RefreshOperationCancellationState();
    }

    [RelayCommand(CanExecute = nameof(CanExecuteTrainLocalModel))]
    private async Task TrainLocalModelAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            StatusMessage = "Open a project before training a model.";
            return;
        }

        IReadOnlyList<DatasetTrainingOptionViewModel> datasetsToTrain = GetDatasetsToTrain();
        if (datasetsToTrain.Count == 0)
        {
            dialogService.ShowInfo("Training already exists", TrainingBlockerMessage ?? "The selected dataset already trained this model.");
            return;
        }

        CancellationTokenSource? operation = TryBeginCancellableOperation();
        if (operation is null)
        {
            return;
        }

        CancellationToken ct = operation.Token;

        try
        {
            IsTraining = true;
            HasResult = false;
            Warnings.Clear();
            MetricsRows.Clear();
            ProgressValue = 0;
            SetTaskbarProgress(TaskbarItemProgressState.Normal, 0);

            ModelTargetOptionViewModel? target = SelectedTargetModelOption;
            string? targetFamilyId = target?.Family?.ModelFamilyId;
            string? targetFamilyName = target?.Family?.ModelFamilyName;
            string? modelName = TextPreview.Clamp(ModelName, 30);
            string? notes = TextPreview.Clamp(Notes, 200);

            if (target is null || target.IsNewModel)
            {
                targetFamilyName = string.IsNullOrWhiteSpace(modelName) ? "Intent classifier" : modelName;
                targetFamilyId = null;
            }

            TrainingResult? latestResult = null;

            for (int index = 0; index < datasetsToTrain.Count; index++)
            {
                DatasetTrainingOptionViewModel datasetOption = datasetsToTrain[index];
                ct.ThrowIfCancellationRequested();
                if (datasetOption.FilePath is null)
                {
                    continue;
                }

                IntentDataset? dataset = await datasetHistoryRepository.LoadDatasetAsync(datasetOption.FilePath, ct);
                if (dataset is null)
                {
                    continue;
                }

                CurrentStage = $"Dataset {index + 1}/{datasetsToTrain.Count}";
                CurrentMessage = $"Training with {datasetOption.DisplayName}...";

                TrainingOptions options = new()
                {
                    ProjectId = sessionState.CurrentProjectId,
                    TrainTestSplitFraction = Math.Clamp(TestSplitPercent / 100d, 0.05d, 0.5d),
                    Seed = Seed,
                    MaximumTrainingIterations = MaxIterations,
                    MinimumSamples = MinimumSamples,
                    MinimumSamplesPerIntent = MinimumSamplesPerIntent,
                    ModelName = modelName,
                    ModelFamilyId = targetFamilyId,
                    ModelFamilyName = targetFamilyName,
                    Notes = notes
                };

                Progress<TrainingProgressEventArgs> progress = new(evt =>
                {
                    int datasetBase = (int)Math.Round(index / (double)datasetsToTrain.Count * 100d);
                    int datasetSpan = Math.Max(1, 100 / datasetsToTrain.Count);
                    ProgressValue = Math.Min(100, datasetBase + (int)Math.Round(evt.ProgressPercent / 100d * datasetSpan));
                    CurrentStage = evt.Stage;
                    CurrentMessage = $"{datasetOption.DisplayName}: {evt.Message}";
                });

                TrainingResult result = await Task.Run(
                    () => trainer.TrainAsync(dataset, options, progress, ct),
                    ct);
                latestResult = result;
                targetFamilyId ??= result.Manifest.ModelFamilyId;
                targetFamilyName ??= result.Manifest.ModelFamilyName;
            }

            if (latestResult is null)
            {
                StatusMessage = "No dataset was available for training.";
                return;
            }

            pendingSelectedModelId = latestResult.ModelId;
            pendingSelectedDatasetId = latestResult.DatasetId;
            ApplyResult(latestResult);
            StatusMessage = datasetsToTrain.Count == 1
                ? "Model trained and selected."
                : $"{datasetsToTrain.Count} training run(s) created and the latest model was selected.";
            SetTaskbarProgress(TaskbarItemProgressState.Normal, 1);

            await LoadModelHistoryAsync(sessionState.CurrentProjectId, ct);
            SelectRunByModelId(latestResult.ModelId);
            IsUsingExistingModel = true;
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Training cancelled for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = "Training cancelled.";
            CurrentStage = "Cancelled";
            CurrentMessage = "Training was cancelled before completion.";
            SetTaskbarProgress(TaskbarItemProgressState.Paused, ProgressValue / 100d);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Training failed for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
            SetTaskbarProgress(TaskbarItemProgressState.Error, ProgressValue / 100d);
        }
        finally
        {
            IsTraining = false;
            EndCancellableOperation(operation);
            RefreshDuplicateState();
        }
    }

    [RelayCommand]
    private void OpenModelsFolder()
    {
        if (sessionState.CurrentProjectId is null)
        {
            return;
        }

        string folder = paths.GetProjectModelsDirectory(sessionState.CurrentProjectId);
        Directory.CreateDirectory(folder);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = folder,
            UseShellExecute = true
        });
    }

    [RelayCommand(CanExecute = nameof(CanExecuteSelectedModelRunOperation))]
    private async Task ExportSelectedModelAsync()
    {
        if (SelectedTrainingRun is null)
        {
            StatusMessage = "Select a trained model before exporting.";
            return;
        }

        await ExportModelRunAsync(SelectedTrainingRun);
    }

    [RelayCommand(CanExecute = nameof(CanExecuteModelRunOperation))]
    private async Task ExportModelRunAsync(ModelTrainingRunViewModel? run)
    {
        if (run is null)
        {
            return;
        }

        string suggestedFileName = $"{run.ModelId}.intentops-model.zip";
        string? targetPath = fileDialogService.PickModelExportPath(suggestedFileName);
        if (targetPath is null)
        {
            return;
        }

        CancellationTokenSource? operation = TryBeginCancellableOperation();
        if (operation is null)
        {
            return;
        }

        CancellationToken ct = operation.Token;

        try
        {
            await modelPackageExporter.ExportAsync(run.Run, targetPath, ct);
            StatusMessage = "Model package exported.";
            SetTaskbarProgress(TaskbarItemProgressState.Normal, 1);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Model export cancelled for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = "Model export cancelled.";
            SetTaskbarProgress(TaskbarItemProgressState.Paused, TaskbarProgressValue);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Model export failed for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
            SetTaskbarProgress(TaskbarItemProgressState.Error, TaskbarProgressValue);
        }
        finally
        {
            EndCancellableOperation(operation);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteStartableOperation))]
    private async Task ImportModelPackageAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            StatusMessage = "Open a project before importing a trained model.";
            return;
        }

        string? packagePath = fileDialogService.OpenModelPackageFile();
        if (packagePath is null)
        {
            return;
        }

        PackageKind packageKind = packageInspector.Inspect(packagePath);
        if (packageKind != PackageKind.ModelPackage)
        {
            ShowWrongModelPackageMessage(packageKind);
            return;
        }

        CancellationTokenSource? operation = TryBeginCancellableOperation();
        if (operation is null)
        {
            return;
        }

        CancellationToken ct = operation.Token;

        try
        {
            IsTraining = true;
            ModelPackageImportResult result = await modelPackageExporter.ImportAsync(sessionState.CurrentProjectId, packagePath, ct);

            await LoadModelHistoryAsync(sessionState.CurrentProjectId, ct);
            SelectRunByModelId(result.Manifest.ModelId);
            IsUsingExistingModel = true;

            if (!result.DatasetExists)
            {
                StatusMessage = "Model imported, but its related dataset is missing in this project. Import the dataset before opening Evaluation.";
            }
            else if (result.WasRenamed)
            {
                StatusMessage = $"Model imported as {result.Manifest.ModelId}.";
            }
            else
            {
                StatusMessage = "Model imported and selected.";
            }

            SetTaskbarProgress(TaskbarItemProgressState.Normal, 1);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Model import cancelled for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = "Model import cancelled.";
            CurrentStage = "Cancelled";
            CurrentMessage = "Model import was cancelled before completion.";
            SetTaskbarProgress(TaskbarItemProgressState.Paused, TaskbarProgressValue);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Model import failed for project {ProjectId}.", sessionState.CurrentProjectId);
            string userMessage = UserFacingExceptionMessage.From(exception);
            StatusMessage = userMessage;
            dialogService.ShowError("Model import failed", userMessage);
            SetTaskbarProgress(TaskbarItemProgressState.Error, TaskbarProgressValue);
        }
        finally
        {
            IsTraining = false;
            EndCancellableOperation(operation);
            RefreshDuplicateState();
        }
    }

    private void ShowWrongModelPackageMessage(PackageKind packageKind)
    {
        string message = packageKind switch
        {
            PackageKind.DatasetPackage => "This file is a dataset package. Open Dataset and use Import dataset instead.",
            PackageKind.ProjectBackup => "This file is a full project backup. Use Restore on the Project Dashboard instead.",
            _ => "This ZIP is not a valid IntentOps trained model package."
        };

        dialogService.ShowError("Invalid model package", message);
    }

    [RelayCommand(CanExecute = nameof(CanExecuteSelectedModelRunOperation))]
    private async Task DeleteSelectedModelRunAsync()
    {
        if (SelectedTrainingRun is null)
        {
            StatusMessage = "Select a trained model before deleting.";
            return;
        }

        ModelTrainingRunViewModel runToDelete = SelectedTrainingRun;
        bool confirmed = dialogService.Confirm(
            "Delete trained model?",
            $"This will delete \"{runToDelete.ModelId}\" and its manifest from this project. This action cannot be undone. Do you want to continue?");

        if (!confirmed)
        {
            return;
        }

        CancellationTokenSource? operation = TryBeginCancellableOperation();
        if (operation is null)
        {
            return;
        }

        CancellationToken ct = operation.Token;

        try
        {
            await modelHistoryRepository.DeleteRunAsync(runToDelete.Run, ct);

            if (SelectedTrainingRun?.ModelId == runToDelete.ModelId)
            {
                pendingSelectedModelId = null;
                HasResult = false;
                SelectedModelTitle = "No model selected";
                SelectedModelSubtitle = "Select or train a model to continue.";
                MetricsRows.Clear();
                Warnings.Clear();
            }

            StatusMessage = "Trained model deleted.";
            await ReloadModelSelectionAfterDeleteAsync(ct);
            SetTaskbarProgress(TaskbarItemProgressState.Normal, 1);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Selected model deletion cancelled for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = "Model deletion cancelled.";
            SetTaskbarProgress(TaskbarItemProgressState.Paused, TaskbarProgressValue);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Selected model deletion failed for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
            SetTaskbarProgress(TaskbarItemProgressState.Error, TaskbarProgressValue);
        }
        finally
        {
            EndCancellableOperation(operation);
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteModelFamilyOperation))]
    private async Task DeleteModelFamilyAsync(ModelFamilyViewModel? family)
    {
        if (family is null)
        {
            return;
        }

        bool confirmed = dialogService.Confirm(
            "Delete model?",
            $"This will delete \"{family.ModelFamilyName}\" and all of its training runs from this project. This action cannot be undone. Do you want to continue?");

        if (!confirmed)
        {
            return;
        }

        CancellationTokenSource? operation = TryBeginCancellableOperation();
        if (operation is null)
        {
            return;
        }

        CancellationToken ct = operation.Token;

        try
        {
            await modelHistoryRepository.DeleteFamilyAsync(family.Family, ct);

            bool deletesActiveModel = family.Runs.Any(run => run.ModelId == SelectedTrainingRun?.ModelId);
            if (SelectedModelFamily == family || deletesActiveModel)
            {
                pendingSelectedModelId = null;
                SelectedTrainingRun = null;
                HasResult = false;
                SelectedModelTitle = "No model selected";
                SelectedModelSubtitle = "Select or train a model to continue.";
                MetricsRows.Clear();
                Warnings.Clear();
            }

            StatusMessage = "Model deleted.";
            await ReloadModelSelectionAfterDeleteAsync(ct);
            SetTaskbarProgress(TaskbarItemProgressState.Normal, 1);
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Model family deletion cancelled for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = "Model deletion cancelled.";
            SetTaskbarProgress(TaskbarItemProgressState.Paused, TaskbarProgressValue);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Model family deletion failed for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
            SetTaskbarProgress(TaskbarItemProgressState.Error, TaskbarProgressValue);
        }
        finally
        {
            EndCancellableOperation(operation);
        }
    }

    [RelayCommand]
    private void BackToDashboard()
    {
        navigationService.NavigateTo<ProjectDashboardViewModel>();
    }

    [RelayCommand(CanExecute = nameof(CanExecuteContinueToEvaluation))]
    private async Task ContinueToEvaluationAsync()
    {
        if (SelectedTrainingRun is null)
        {
            StatusMessage = "Select or train a model before opening Evaluation.";
            return;
        }

        if (!SelectedRunDatasetExists)
        {
            StatusMessage = "Import the related dataset before opening Evaluation.";
            return;
        }

        await navigationService.NavigateToAsync<EvaluationViewModel>(
            new EvaluationNavigationParameters(
                SelectedTrainingRun.ModelId,
                SelectedTrainingRun.DatasetId));
    }

    private async Task ReloadModelSelectionAfterDeleteAsync(CancellationToken ct)
    {
        if (sessionState.CurrentProjectId is null)
        {
            return;
        }

        await LoadModelHistoryAsync(sessionState.CurrentProjectId, ct);
        SelectedModelFamily = ModelFamilies.FirstOrDefault();
        SelectedTrainingRun = SelectedModelFamily?.Runs.FirstOrDefault();

        if (SelectedTrainingRun is null)
        {
            pendingSelectedModelId = null;
            HasResult = false;
            SelectedModelTitle = "No model selected";
            SelectedModelSubtitle = "Select or train a model to continue.";
            MetricsRows.Clear();
            Warnings.Clear();
        }

        RefreshDuplicateState();
        OnPropertyChanged(nameof(HasSelectedRun));
        OnPropertyChanged(nameof(CanContinueToEvaluation));
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        if (sessionState.CurrentProjectId is null)
        {
            CurrentMessage = "Open a project before training a model.";
            return;
        }

        try
        {
            await LoadDatasetOptionsAsync(sessionState.CurrentProjectId, ct);
            await LoadModelHistoryAsync(sessionState.CurrentProjectId, ct);
            RefreshDatasetSummary();

            if (!string.IsNullOrWhiteSpace(pendingSelectedModelId))
            {
                SelectRunByModelId(pendingSelectedModelId);
            }

            if (SelectedTrainingRun is null && ModelFamilies.Count > 0)
            {
                SelectedModelFamily = ModelFamilies.First();
                SelectedTrainingRun = SelectedModelFamily.Runs.FirstOrDefault();
            }
            else
            {
                IsUsingExistingModel = false;
            }
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Loading train model view was cancelled for project {ProjectId}.", sessionState.CurrentProjectId);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load train model view for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
    }

    private async Task LoadDatasetOptionsAsync(string projectId, CancellationToken ct)
    {
        IReadOnlyList<DatasetHistoryItem> history = await datasetHistoryRepository.LoadHistoryAsync(projectId, ct);
        DatasetOptions.Clear();

        if (history.Count > 1)
        {
            DatasetOptions.Add(new DatasetTrainingOptionViewModel(
                AllDatasetsOptionId,
                "All available datasets",
                $"{history.Count} datasets - {history.Sum(item => item.SampleCount)} samples",
                null,
                history.Sum(item => item.SampleCount),
                history.Select(item => item.IntentCount).DefaultIfEmpty(0).Max(),
                true));
        }

        foreach (DatasetHistoryItem item in history)
        {
            DatasetOptions.Add(new DatasetTrainingOptionViewModel(
                item.DatasetId,
                item.DisplayName,
                $"{item.SampleCount} samples - {item.IntentCount} intents - {item.Language}",
                item.FilePath,
                item.SampleCount,
                item.IntentCount,
                false));
        }

        DatasetTrainingOptionViewModel? selected = null;
        if (pendingSelectedDatasetId is not null)
        {
            selected = DatasetOptions.FirstOrDefault(option => option.Id == pendingSelectedDatasetId);
        }

        SelectedDatasetOption = selected ?? DatasetOptions.FirstOrDefault();
        OnPropertyChanged(nameof(SelectedRunDatasetExists));
        OnPropertyChanged(nameof(CanContinueToEvaluation));
    }

    private async Task LoadModelHistoryAsync(string projectId, CancellationToken ct)
    {
        IReadOnlyList<ModelHistoryFamily> history = await modelHistoryRepository.LoadHistoryAsync(projectId, ct);
        TrainingModelHistoryContent content = TrainingModelHistoryBuilder.Build(history, NewModelTargetId);

        ModelFamilies.Clear();
        TargetModelOptions.Clear();
        TrainedDatasetsForSelectedModel.Clear();

        foreach (ModelFamilyViewModel family in content.Families)
        {
            ModelFamilies.Add(family);
        }

        foreach (ModelTargetOptionViewModel option in content.TargetOptions)
        {
            TargetModelOptions.Add(option);
        }

        SelectedTargetModelOption = TargetModelOptions.FirstOrDefault();
        OnPropertyChanged(nameof(HasModelHistory));
        OnPropertyChanged(nameof(HasNoModelHistory));
        OnPropertyChanged(nameof(ModelFamilyCount));
        RefreshDuplicateState();
    }

    private IReadOnlyList<DatasetTrainingOptionViewModel> GetSelectedDatasetOptions()
    {
        if (SelectedDatasetOption is null)
        {
            return Array.Empty<DatasetTrainingOptionViewModel>();
        }

        if (SelectedDatasetOption.IsAllDatasets)
        {
            return DatasetOptions.Where(option => !option.IsAllDatasets).ToArray();
        }

        return new[] { SelectedDatasetOption };
    }

    private void RefreshDatasetSummary()
    {
        IReadOnlyList<DatasetTrainingOptionViewModel> selected = GetSelectedDatasetOptions();
        if (selected.Count == 0)
        {
            DatasetId = "No dataset";
            TotalSamples = 0;
            IntentsCovered = 0;
            MinSamplesPerIntent = 0;
            MaxSamplesPerIntent = 0;
            CurrentMessage = "Build a dataset before training a model.";
            SelectedDatasetAlreadyTrainedText = "No";
            return;
        }

        DatasetId = SelectedDatasetOption?.DisplayName ?? selected[0].DisplayName;
        TotalSamples = selected.Sum(item => item.SampleCount);
        IntentsCovered = selected.Max(item => item.IntentCount);

        MinSamplesPerIntent = 0;
        MaxSamplesPerIntent = 0;

        SelectedDatasetAlreadyTrainedText = GetDatasetAlreadyTrainedText(selected);
    }

    private string GetDatasetAlreadyTrainedText(IReadOnlyList<DatasetTrainingOptionViewModel> selected)
    {
        int count = selected.Count(dataset => ModelFamilies.Any(family => family.Runs.Any(run => run.DatasetId == dataset.Id)));
        return count == 0 ? "No" : $"{count} run(s)";
    }

    private void RefreshRunsForSelectedModel()
    {
        TrainedDatasetsForSelectedModel.Clear();

        if (SelectedModelFamily is null)
        {
            SelectedTrainingRun = null;
            return;
        }

        foreach (ModelTrainingRunViewModel run in SelectedModelFamily.Runs)
        {
            TrainedDatasetsForSelectedModel.Add(run);
        }

        SelectedTrainingRun = TrainedDatasetsForSelectedModel.FirstOrDefault();
    }

    private async Task ApplySelectedRunAsync(ModelTrainingRunViewModel run)
    {
        try
        {
            if (sessionState.CurrentProjectId is null)
            {
                return;
            }

            pendingSelectedModelId = run.ModelId;
            pendingSelectedDatasetId = run.DatasetId;

            DatasetTrainingOptionViewModel? datasetOption = DatasetOptions.FirstOrDefault(option => option.Id == run.DatasetId);
            if (datasetOption?.FilePath is not null)
            {
                IntentDataset? dataset = await datasetHistoryRepository.LoadDatasetAsync(datasetOption.FilePath, viewModelCancellation.Token);
                if (dataset is not null)
                {
                    SelectedDatasetOption = datasetOption;
                }
            }
            else
            {
                pendingSelectedDatasetId = null;
            }

            HasResult = true;
            SelectedModelTitle = run.ModelFamilyName;
            SelectedModelSubtitle = $"{run.ModelId} - {run.DatasetDisplayName}";
            AccuracyText = run.AccuracyText;
            MacroF1Text = run.MacroF1Text;
            MicroF1Text = run.MicroF1Text;
            LogLossText = run.LogLossText;
            Warnings.Clear();
            MetricsRows.Clear();
            foreach (PerIntentMetric metric in run.Run.Metrics.PerIntentMetrics)
            {
                MetricsRows.Add(new IntentMetricRowViewModel(metric));
            }

            StatusMessage = SelectedRunDatasetExists
                ? null
                : "The selected model points to a dataset that is not available in this project.";
            OnPropertyChanged(nameof(HasSelectedRun));
            OnPropertyChanged(nameof(SelectedRunDatasetExists));
            OnPropertyChanged(nameof(CanContinueToEvaluation));
        }
        catch (OperationCanceledException)
        {
            logger.LogInformation("Loading selected training run dataset was cancelled for project {ProjectId}.", sessionState.CurrentProjectId);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load selected training run dataset for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
    }

    private void RefreshDuplicateState()
    {
        DuplicateTrainingWarning = null;
        TrainingBlockerMessage = null;

        if (IsUsingExistingModel)
        {
            OnPropertyChanged(nameof(CanTrain));
            return;
        }

        IReadOnlyList<DatasetTrainingOptionViewModel> selected = GetSelectedDatasetOptions();
        if (selected.Count == 0)
        {
            TrainingBlockerMessage = "Select a dataset before training.";
            OnPropertyChanged(nameof(CanTrain));
            return;
        }

        ModelFamilyViewModel? targetFamily = SelectedTargetModelOption?.Family;
        if (targetFamily is null)
        {
            OnPropertyChanged(nameof(CanTrain));
            return;
        }

        int alreadyTrained = selected.Count(dataset => targetFamily.Runs.Any(run => run.DatasetId == dataset.Id));
        int missing = selected.Count - alreadyTrained;

        if (alreadyTrained == selected.Count)
        {
            TrainingBlockerMessage = $"{SelectedDatasetOption?.DisplayName ?? "This dataset"} already trained {targetFamily.ModelFamilyName}. Select another dataset, choose another model, or create a brand-new model.";
        }
        else if (alreadyTrained > 0)
        {
            DuplicateTrainingWarning = $"{alreadyTrained} selected dataset(s) already trained {targetFamily.ModelFamilyName}. IntentOps will train only the {missing} missing dataset(s).";
        }

        OnPropertyChanged(nameof(HasDuplicateTrainingWarning));
        OnPropertyChanged(nameof(HasTrainingBlocker));
        OnPropertyChanged(nameof(CanTrain));
    }

    private IReadOnlyList<DatasetTrainingOptionViewModel> GetDatasetsToTrain()
    {
        IReadOnlyList<DatasetTrainingOptionViewModel> selected = GetSelectedDatasetOptions();
        ModelFamilyViewModel? targetFamily = SelectedTargetModelOption?.Family;

        if (targetFamily is null)
        {
            return selected;
        }

        return selected
            .Where(dataset => targetFamily.Runs.All(run => run.DatasetId != dataset.Id))
            .ToArray();
    }

    private void SelectRunByModelId(string modelId)
    {
        foreach (ModelFamilyViewModel family in ModelFamilies)
        {
            ModelTrainingRunViewModel? run = family.Runs.FirstOrDefault(item => item.ModelId == modelId);
            if (run is null)
            {
                continue;
            }

            SelectedModelFamily = family;
            SelectedTrainingRun = run;
            return;
        }
    }

    private void ApplyResult(TrainingResult result)
    {
        HasResult = true;
        SelectedModelTitle = string.IsNullOrWhiteSpace(result.Manifest.ModelFamilyName)
            ? result.ModelId
            : result.Manifest.ModelFamilyName;
        SelectedModelSubtitle = $"{result.ModelId} - {result.Manifest.DatasetDisplayName ?? result.DatasetId}";
        AccuracyText = result.Metrics.Accuracy.ToString("P1");
        MacroF1Text = result.Metrics.MacroF1.ToString("P1");
        MicroF1Text = result.Metrics.MicroF1.ToString("P1");
        LogLossText = result.Metrics.LogLoss.ToString("0.000");
        Warnings.Clear();
        MetricsRows.Clear();
        foreach (string warning in result.Warnings)
        {
            Warnings.Add(warning);
        }

        foreach (PerIntentMetric metric in result.Metrics.PerIntentMetrics)
        {
            MetricsRows.Add(new IntentMetricRowViewModel(metric));
        }

        OnPropertyChanged(nameof(HasSelectedRun));
        OnPropertyChanged(nameof(CanContinueToEvaluation));
    }

    private bool CanExecuteStartableOperation() => CanStartOperation;

    private bool CanExecuteTrainLocalModel() => CanTrain;

    private bool CanExecuteTrainNewVersionFromSelectedModel() => CanTrainNewVersionFromSelectedModel;

    private bool CanExecuteSelectedModelRunOperation() => CanStartOperation && SelectedTrainingRun is not null;

    private bool CanExecuteModelRunOperation(ModelTrainingRunViewModel? run) => CanStartOperation && run is not null;

    private bool CanExecuteModelFamilyOperation(ModelFamilyViewModel? family) => CanStartOperation && family is not null;

    private bool CanExecuteContinueToEvaluation() => CanContinueToEvaluation;

    private CancellationTokenSource? TryBeginCancellableOperation()
    {
        if (operationCancellation is not null)
        {
            StatusMessage = "Finish or cancel the current operation before starting another one.";
            RefreshOperationCancellationState();
            return null;
        }

        operationCancellation = new CancellationTokenSource();
        SetTaskbarProgress(TaskbarItemProgressState.Indeterminate, 0);
        RefreshOperationCancellationState();
        return operationCancellation;
    }

    private void EndCancellableOperation(CancellationTokenSource operation)
    {
        if (ReferenceEquals(operationCancellation, operation))
        {
            operationCancellation.Dispose();
            operationCancellation = null;
            RefreshOperationCancellationState();
            return;
        }

        operation.Dispose();
    }

    private void RefreshOperationCancellationState()
    {
        OnPropertyChanged(nameof(HasActiveOperation));
        OnPropertyChanged(nameof(CanStartOperation));
        OnPropertyChanged(nameof(CanCancelOperation));
        OnPropertyChanged(nameof(CanImportModelPackage));
        OnPropertyChanged(nameof(CanExportSelectedModel));
        OnPropertyChanged(nameof(CanDeleteSelectedModelRun));
        OnPropertyChanged(nameof(CanTrainNewVersionFromSelectedModel));
        OnPropertyChanged(nameof(CanTrain));
        OnPropertyChanged(nameof(CanContinueToEvaluation));

        CancelOperationCommand.NotifyCanExecuteChanged();
        TrainLocalModelCommand.NotifyCanExecuteChanged();
        TrainNewVersionFromSelectedModelCommand.NotifyCanExecuteChanged();
        ImportModelPackageCommand.NotifyCanExecuteChanged();
        ExportSelectedModelCommand.NotifyCanExecuteChanged();
        ExportModelRunCommand.NotifyCanExecuteChanged();
        DeleteSelectedModelRunCommand.NotifyCanExecuteChanged();
        DeleteModelFamilyCommand.NotifyCanExecuteChanged();
        ContinueToEvaluationCommand.NotifyCanExecuteChanged();
    }

    private void SetTaskbarProgress(TaskbarItemProgressState state, double value)
    {
        TaskbarProgressState = state;
        TaskbarProgressValue = Math.Clamp(value, 0d, 1d);
    }

    public void Dispose()
    {
        viewModelCancellation.Cancel();
        viewModelCancellation.Dispose();

        operationCancellation?.Cancel();
        operationCancellation?.Dispose();
        operationCancellation = null;
    }
}
