using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Evaluation;
using IntentOps.Core.Training;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class EvaluationViewModel : ObservableObject, IAsyncInitializable
{
    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IIntentClassifierEvaluator evaluator;
    private readonly EvaluationRepository evaluationRepository;
    private readonly EvaluationSummaryBuilder summaryBuilder;
    private readonly IAppPathProvider paths;
    private readonly ModelHistoryRepository modelHistoryRepository;
    private readonly ILogger<EvaluationViewModel> logger;
    private string? requestedModelId;
    private string? requestedDatasetId;

    public EvaluationViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IIntentClassifierEvaluator evaluator,
        EvaluationRepository evaluationRepository,
        EvaluationSummaryBuilder summaryBuilder,
        IAppPathProvider paths,
        ModelHistoryRepository modelHistoryRepository,
        ILogger<EvaluationViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.evaluator = evaluator;
        this.evaluationRepository = evaluationRepository;
        this.summaryBuilder = summaryBuilder;
        this.paths = paths;
        this.modelHistoryRepository = modelHistoryRepository;
        this.logger = logger;
    }

    public ObservableCollection<EvaluationModelOptionViewModel> ModelOptions { get; } = new();
    public ObservableCollection<PerIntentMetricRowViewModel> PerIntentMetrics { get; } = new();
    public ObservableCollection<string> ConfusionIntents { get; } = new();
    public ObservableCollection<ConfusionMatrixRowViewModel> ConfusionRows { get; } = new();
    public ObservableCollection<EvaluationInsightViewModel> Insights { get; } = new();
    public bool HasModelOptions => ModelOptions.Count > 0;
    public bool HasNoModelOptions => !HasModelOptions;

    [ObservableProperty]
    private EvaluationModelOptionViewModel? selectedModelOption;

    [ObservableProperty]
    private string accuracyText = "-";

    [ObservableProperty]
    private string macroF1Text = "-";

    [ObservableProperty]
    private string microF1Text = "-";

    [ObservableProperty]
    private string logLossText = "-";

    [ObservableProperty]
    private string modelId = "No model";

    [ObservableProperty]
    private string datasetId = "No dataset";

    [ObservableProperty]
    private string createdAtText = "-";

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private bool hasEvaluation;

    [ObservableProperty]
    private bool hasConfusionMatrix;

    [ObservableProperty]
    private bool isBusy;

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        EvaluationNavigationParameters? parameters = context.GetParameters<EvaluationNavigationParameters>();
        requestedModelId = parameters?.ModelId;
        requestedDatasetId = parameters?.DatasetId;
        await LoadAsync();
    }

    partial void OnSelectedModelOptionChanged(EvaluationModelOptionViewModel? value)
    {
        if (value is not null)
        {
            _ = ApplySelectedModelAsync(value);
        }
    }

    [RelayCommand]
    private void BackToDashboard()
    {
        navigationService.NavigateTo<ProjectDashboardViewModel>();
    }

    [RelayCommand]
    private void GoToTrainModel()
    {
        navigationService.NavigateTo<TrainModelViewModel>(
            new TrainingNavigationParameters(requestedDatasetId, SelectedModelOption?.ModelId ?? requestedModelId));
    }

    [RelayCommand]
    private async Task ContinueToRecommendationsAsync()
    {
        await navigationService.NavigateToAsync<RecommendationsViewModel>(
            new RecommendationNavigationParameters(
                SelectedModelOption?.ModelId ?? requestedModelId,
                SelectedModelOption?.DatasetId ?? requestedDatasetId));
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

    private async Task LoadAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            StatusMessage = "Open a project before viewing evaluation.";
            return;
        }

        try
        {
            IsBusy = true;
            await LoadModelOptionsAsync(sessionState.CurrentProjectId, CancellationToken.None);

            if (ModelOptions.Count == 0)
            {
                StatusMessage = "Train or import a local model before opening evaluation.";
                HasEvaluation = false;
                return;
            }

            EvaluationModelOptionViewModel? selected = null;
            if (requestedModelId is not null)
            {
                selected = ModelOptions.FirstOrDefault(option => option.ModelId == requestedModelId);
            }

            SelectedModelOption = selected ?? ModelOptions.FirstOrDefault();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load evaluation for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
            HasEvaluation = false;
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

        OnPropertyChanged(nameof(HasModelOptions));
        OnPropertyChanged(nameof(HasNoModelOptions));
    }

    private async Task ApplySelectedModelAsync(EvaluationModelOptionViewModel option)
    {
        if (sessionState.CurrentProjectId is null)
        {
            return;
        }

        try
        {
            IsBusy = true;

            EvaluationMetrics metrics = option.Run.Metrics;
            EvaluationMetrics? persisted = await evaluationRepository.LoadByModelIdAsync(sessionState.CurrentProjectId, option.ModelId, CancellationToken.None);
            if (persisted is null)
            {
                persisted = await evaluationRepository.SaveAsync(sessionState.CurrentProjectId, option.ModelId, metrics, CancellationToken.None);
            }

            ApplyMetrics(persisted, option);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to apply selected model {ModelId} for evaluation in project {ProjectId}.", option.ModelId, sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
            HasEvaluation = false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyMetrics(EvaluationMetrics metrics, EvaluationModelOptionViewModel? option = null)
    {
        HasEvaluation = true;
        AccuracyText = FormatPercent(metrics.Accuracy);
        MacroF1Text = FormatPercent(metrics.MacroF1);
        MicroF1Text = FormatPercent(metrics.MicroF1);
        LogLossText = Sanitize(metrics.LogLoss).ToString("0.000", CultureInfo.InvariantCulture);
        ModelId = option?.ModelId ?? metrics.ModelId ?? requestedModelId ?? "Unknown model";
        DatasetId = option?.DatasetDisplayName ?? requestedDatasetId ?? "Unknown dataset";
        CreatedAtText = metrics.CreatedAt?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture)
            ?? option?.CreatedAtText
            ?? "-";
        PerIntentMetrics.Clear();
        ConfusionIntents.Clear();
        ConfusionRows.Clear();
        Insights.Clear();
        HasConfusionMatrix = false;

        foreach (PerIntentMetric metric in metrics.PerIntentMetrics)
        {
            PerIntentMetrics.Add(new PerIntentMetricRowViewModel(metric));
        }

        BuildConfusionMatrix(metrics);
        foreach (string insight in summaryBuilder.BuildInsights(metrics))
        {
            Insights.Add(new EvaluationInsightViewModel(insight));
        }

        StatusMessage = option is null
            ? "Evaluation ready."
            : $"Evaluation ready for {option.ModelNamePreview}.";
    }

    private void BuildConfusionMatrix(EvaluationMetrics metrics)
    {
        string[] intents = metrics.ConfusionMatrix
            .Select(cell => cell.ActualIntent)
            .Concat(metrics.ConfusionMatrix.Select(cell => cell.PredictedIntent))
            .Where(intent => !string.IsNullOrWhiteSpace(intent))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(intent => intent, StringComparer.Ordinal)
            .ToArray();
        int maxCount = metrics.ConfusionMatrix.Count == 0 ? 0 : metrics.ConfusionMatrix.Max(cell => cell.Count);
        foreach (string intent in intents)
        {
            ConfusionIntents.Add(intent);
        }

        foreach (string actual in intents)
        {
            List<ConfusionMatrixCellViewModel> cells = new();
            foreach (string predicted in intents)
            {
                ConfusionMatrixCell cell = metrics.ConfusionMatrix.FirstOrDefault(item => item.ActualIntent == actual && item.PredictedIntent == predicted)
                    ?? new ConfusionMatrixCell { ActualIntent = actual, PredictedIntent = predicted, Count = 0 };
                cells.Add(new ConfusionMatrixCellViewModel(cell, maxCount));
            }

            ConfusionRows.Add(new ConfusionMatrixRowViewModel(actual, cells));
        }

        HasConfusionMatrix = ConfusionRows.Count > 0;
    }

    private static string FormatPercent(double value)
    {
        return Sanitize(value).ToString("P1", CultureInfo.CurrentCulture);
    }

    private static double Sanitize(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value) ? 0d : value;
    }
}
