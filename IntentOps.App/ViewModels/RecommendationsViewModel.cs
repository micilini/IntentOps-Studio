using System.Globalization;
using System.IO;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Evaluation;
using IntentOps.Core.Recommendations;
using IntentOps.Core.Training;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class RecommendationsViewModel : ObservableObject, IAsyncInitializable
{
    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IRecommendationsEngine recommendationsEngine;
    private readonly RecommendationExportService exportService;
    private readonly ModelHistoryRepository modelHistoryRepository;
    private readonly IFileDialogService fileDialogService;
    private RecommendationsReport? currentRecommendationsReport;
    private GapsReport? currentGapsReport;
    private EvaluationMetrics? selectedModelMetrics;
    private readonly ILogger<RecommendationsViewModel> logger;
    private string? requestedModelId;
    private string? requestedDatasetId;

    public RecommendationsViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IRecommendationsEngine recommendationsEngine,
        RecommendationExportService exportService,
        ModelHistoryRepository modelHistoryRepository,
        IFileDialogService fileDialogService,
        ILogger<RecommendationsViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.recommendationsEngine = recommendationsEngine;
        this.exportService = exportService;
        this.modelHistoryRepository = modelHistoryRepository;
        this.fileDialogService = fileDialogService;
        this.logger = logger;
        InitializeFilters();
    }

    public ObservableCollection<EvaluationModelOptionViewModel> ModelOptions { get; } = new();
    public ObservableCollection<RecommendationCardViewModel> AllRecommendations { get; } = new();
    public ObservableCollection<RecommendationCardViewModel> FilteredRecommendations { get; } = new();
    public ObservableCollection<GapEntryViewModel> Gaps { get; } = new();
    public ObservableCollection<GapEntryViewModel> FilteredGaps { get; } = new();
    public ObservableCollection<RecommendationTypeFilterOptionViewModel> TypeOptions { get; } = new();
    public ObservableCollection<RecommendationSeverityFilterOptionViewModel> SeverityOptions { get; } = new();

    [ObservableProperty]
    private string? searchText;

    [ObservableProperty]
    private RecommendationTypeFilterOptionViewModel? selectedType;

    [ObservableProperty]
    private RecommendationSeverityFilterOptionViewModel? selectedSeverity;

    [ObservableProperty]
    private bool onlyActionable;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private int totalRecommendations;

    [ObservableProperty]
    private int criticalHandoffCandidates;

    [ObservableProperty]
    private int weakIntents;

    [ObservableProperty]
    private int unknownSamples;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentRecommendationIndexText))]
    [NotifyPropertyChangedFor(nameof(HasCurrentRecommendation))]
    [NotifyPropertyChangedFor(nameof(CanGoToPreviousRecommendation))]
    [NotifyPropertyChangedFor(nameof(CanGoToNextRecommendation))]
    private int currentRecommendationIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentGapIndexText))]
    [NotifyPropertyChangedFor(nameof(HasCurrentGap))]
    [NotifyPropertyChangedFor(nameof(CanGoToPreviousGap))]
    [NotifyPropertyChangedFor(nameof(CanGoToNextGap))]
    private int currentGapIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCurrentRecommendation))]
    private RecommendationCardViewModel? currentRecommendation;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCurrentGap))]
    private GapEntryViewModel? currentGap;

    public bool HasRecommendations => FilteredRecommendations.Count > 0;
    public bool HasGaps => FilteredGaps.Count > 0;
    public bool HasCurrentRecommendation => CurrentRecommendation is not null;
    public bool HasCurrentGap => CurrentGap is not null;
    public string CurrentRecommendationIndexText => FilteredRecommendations.Count == 0
        ? "Recommendation 0 of 0"
        : $"Recommendation {CurrentRecommendationIndex + 1} of {FilteredRecommendations.Count}";
    public string CurrentGapIndexText => FilteredGaps.Count == 0
        ? "Gap 0 of 0"
        : $"Gap {CurrentGapIndex + 1} of {FilteredGaps.Count}";
    public bool CanGoToPreviousRecommendation => FilteredRecommendations.Count > 0 && CurrentRecommendationIndex > 0;
    public bool CanGoToNextRecommendation => FilteredRecommendations.Count > 0 && CurrentRecommendationIndex < FilteredRecommendations.Count - 1;
    public bool CanGoToPreviousGap => FilteredGaps.Count > 0 && CurrentGapIndex > 0;
    public bool CanGoToNextGap => FilteredGaps.Count > 0 && CurrentGapIndex < FilteredGaps.Count - 1;
    public bool HasFilteredRecommendations => FilteredRecommendations.Count > 0;
    public bool HasFilteredGaps => FilteredGaps.Count > 0;
    public bool HasModelOptions => ModelOptions.Count > 0;
    public bool HasNoModelOptions => !HasModelOptions;

    [ObservableProperty]
    private EvaluationModelOptionViewModel? selectedModelOption;

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        RecommendationNavigationParameters? parameters = context.GetParameters<RecommendationNavigationParameters>();
        requestedModelId = parameters?.ModelId;
        requestedDatasetId = parameters?.DatasetId;
        await LoadAsync();
    }

    partial void OnSearchTextChanged(string? value) => ApplyFilters();
    partial void OnSelectedTypeChanged(RecommendationTypeFilterOptionViewModel? value) => ApplyFilters();
    partial void OnSelectedSeverityChanged(RecommendationSeverityFilterOptionViewModel? value) => ApplyFilters();
    partial void OnOnlyActionableChanged(bool value) => ApplyFilters();

    partial void OnSelectedModelOptionChanged(EvaluationModelOptionViewModel? value)
    {
        if (value is not null)
        {
            _ = ApplySelectedModelAsync(value);
        }
    }

    [RelayCommand]
    private Task RefreshAsync()
    {
        return LoadAsync();
    }

    [RelayCommand]
    private async Task ExportRecommendationsAsync()
    {
        if (currentRecommendationsReport is null)
        {
            return;
        }

        string suggestedFileName = $"recommendations-{DateTimeOffset.Now.ToString("yyyy-MM-dd-HH-mm", CultureInfo.InvariantCulture)}.json";
        string? exportPath = fileDialogService.PickRecommendationsExportPath(suggestedFileName);
        if (exportPath is null)
        {
            return;
        }

        try
        {
            string savedPath = await exportService.ExportRecommendationsToFileAsync(exportPath, currentRecommendationsReport, CancellationToken.None);
            StatusMessage = $"Recommendations exported to {Path.GetFileName(savedPath)}.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to export recommendations for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
    }

    [RelayCommand]
    private async Task ExportGapsAsync()
    {
        if (currentGapsReport is null)
        {
            return;
        }

        string suggestedFileName = $"gaps-{DateTimeOffset.Now.ToString("yyyy-MM-dd-HH-mm", CultureInfo.InvariantCulture)}.json";
        string? exportPath = fileDialogService.PickGapsExportPath(suggestedFileName);
        if (exportPath is null)
        {
            return;
        }

        try
        {
            string savedPath = await exportService.ExportGapsToFileAsync(exportPath, currentGapsReport, CancellationToken.None);
            StatusMessage = $"Gaps exported to {Path.GetFileName(savedPath)}.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to export gaps for project {ProjectId}.", sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
    }

    [RelayCommand]
    private void BackToDashboard()
    {
        navigationService.NavigateTo<ProjectDashboardViewModel>();
    }

    [RelayCommand]
    private async Task ContinueToReportsAsync()
    {
        await navigationService.NavigateToAsync<ReportsViewModel>(
            new ReportNavigationParameters(
                SelectedModelOption?.ModelId ?? requestedModelId,
                SelectedModelOption?.DatasetId ?? requestedDatasetId));
    }

    [RelayCommand(CanExecute = nameof(CanGoToPreviousRecommendation))]
    private void PreviousRecommendation()
    {
        SetCurrentRecommendationIndex(CurrentRecommendationIndex - 1);
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextRecommendation))]
    private void NextRecommendation()
    {
        SetCurrentRecommendationIndex(CurrentRecommendationIndex + 1);
    }

    [RelayCommand(CanExecute = nameof(CanGoToPreviousGap))]
    private void PreviousGap()
    {
        SetCurrentGapIndex(CurrentGapIndex - 1);
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextGap))]
    private void NextGap()
    {
        SetCurrentGapIndex(CurrentGapIndex + 1);
    }

    private async Task LoadAsync()
    {
        if (sessionState.CurrentProjectId is null || sessionState.CurrentBusinessProfile is null)
        {
            StatusMessage = "Open a project with a Business Profile before generating recommendations.";
            return;
        }

        try
        {
            IsBusy = true;
            await LoadModelOptionsAsync(sessionState.CurrentProjectId, CancellationToken.None);

            if (ModelOptions.Count > 0)
            {
                EvaluationModelOptionViewModel? selected = requestedModelId is null
                    ? null
                    : ModelOptions.FirstOrDefault(option => option.ModelId == requestedModelId);

                EvaluationModelOptionViewModel? nextSelection = selected ?? ModelOptions.FirstOrDefault();
                if (nextSelection is not null && !ReferenceEquals(SelectedModelOption, nextSelection))
                {
                    SelectedModelOption = nextSelection;
                    return;
                }
            }

            if (SelectedModelOption is null)
            {
                selectedModelMetrics = null;
            }

            await GenerateRecommendationsForCurrentSelectionAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to load recommendations for project {ProjectId}.", sessionState.CurrentProjectId);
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

        OnPropertyChanged(nameof(HasModelOptions));
        OnPropertyChanged(nameof(HasNoModelOptions));
    }

    private async Task ApplySelectedModelAsync(EvaluationModelOptionViewModel option)
    {
        if (sessionState.CurrentProjectId is null || sessionState.CurrentBusinessProfile is null)
        {
            return;
        }

        try
        {
            IsBusy = true;

            requestedModelId = option.ModelId;
            requestedDatasetId = option.DatasetId;
            selectedModelMetrics = option.Run.Metrics;

            await GenerateRecommendationsForCurrentSelectionAsync();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to apply selected model {ModelId} for recommendations in project {ProjectId}.", option.ModelId, sessionState.CurrentProjectId);
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task GenerateRecommendationsForCurrentSelectionAsync()
    {
        if (sessionState.CurrentProjectId is null || sessionState.CurrentBusinessProfile is null)
        {
            return;
        }

        currentRecommendationsReport = await recommendationsEngine.GenerateAsync(
            sessionState.CurrentProjectId,
            sessionState.CurrentBusinessProfile,
            selectedModelMetrics,
            CancellationToken.None);

        currentGapsReport = await recommendationsEngine.GenerateGapsAsync(
            sessionState.CurrentProjectId,
            sessionState.CurrentBusinessProfile,
            CancellationToken.None);

        AllRecommendations.Clear();
        foreach (RecommendationEntry recommendation in currentRecommendationsReport.Recommendations)
        {
            AllRecommendations.Add(new RecommendationCardViewModel(recommendation));
        }

        Gaps.Clear();
        foreach (GapEntry gap in currentGapsReport.UnknownSamples)
        {
            Gaps.Add(new GapEntryViewModel(gap));
        }

        FilteredGaps.Clear();
        TotalRecommendations = AllRecommendations.Count;
        CriticalHandoffCandidates = AllRecommendations.Count(item => item.Type == RecommendationType.HandoffRule && item.Severity == RecommendationSeverity.Critical);
        WeakIntents = AllRecommendations.Count(item => item.Type == RecommendationType.ImproveIntent);
        UnknownSamples = Gaps.Count;
        ApplyFilters();
        StatusMessage = SelectedModelOption is null
            ? "Recommendations ready."
            : $"Recommendations ready for {SelectedModelOption.ModelNamePreview}.";
    }

    private void ApplyFilters()
    {
        ApplyRecommendationFilters();
        ApplyGapFilters();
        SetCurrentRecommendationIndex(0);
        SetCurrentGapIndex(0);
        OnPropertyChanged(nameof(HasRecommendations));
        OnPropertyChanged(nameof(HasGaps));
    }

    private void ApplyRecommendationFilters()
    {
        IEnumerable<RecommendationCardViewModel> query = AllRecommendations;
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string search = SearchText.Trim();
            query = query.Where(item =>
                item.Title.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Reason.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.SuggestedAction.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.RelatedIntentIdsText.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.TypeDisplayText.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.SeverityDisplayText.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.SampleTexts.Any(sample => sample.Contains(search, StringComparison.OrdinalIgnoreCase)));
        }

        if (SelectedType?.Type is RecommendationType type)
        {
            query = query.Where(item => item.Type == type);
        }

        if (SelectedSeverity?.Severity is RecommendationSeverity severity)
        {
            query = query.Where(item => item.Severity == severity);
        }

        if (OnlyActionable)
        {
            query = query.Where(item => item.IsActionable);
        }

        FilteredRecommendations.Clear();
        foreach (RecommendationCardViewModel item in query)
        {
            FilteredRecommendations.Add(item);
        }
    }

    private void ApplyGapFilters()
    {
        IEnumerable<GapEntryViewModel> query = Gaps;
        if (!string.IsNullOrWhiteSpace(SearchText))
        {
            string search = SearchText.Trim();
            query = query.Where(item =>
                item.Text.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.SuggestedIntent.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.Reason.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                item.ConfidenceText.Contains(search, StringComparison.OrdinalIgnoreCase));
        }

        FilteredGaps.Clear();
        foreach (GapEntryViewModel item in query)
        {
            FilteredGaps.Add(item);
        }
    }

    private void SetCurrentRecommendationIndex(int index)
    {
        if (FilteredRecommendations.Count == 0)
        {
            CurrentRecommendationIndex = 0;
            CurrentRecommendation = null;
            NotifyRecommendationNavigator();
            return;
        }

        int safeIndex = Math.Clamp(index, 0, FilteredRecommendations.Count - 1);
        CurrentRecommendationIndex = safeIndex;
        CurrentRecommendation = FilteredRecommendations[safeIndex];
        NotifyRecommendationNavigator();
    }

    private void SetCurrentGapIndex(int index)
    {
        if (FilteredGaps.Count == 0)
        {
            CurrentGapIndex = 0;
            CurrentGap = null;
            NotifyGapNavigator();
            return;
        }

        int safeIndex = Math.Clamp(index, 0, FilteredGaps.Count - 1);
        CurrentGapIndex = safeIndex;
        CurrentGap = FilteredGaps[safeIndex];
        NotifyGapNavigator();
    }

    private void NotifyRecommendationNavigator()
    {
        OnPropertyChanged(nameof(CurrentRecommendationIndexText));
        OnPropertyChanged(nameof(HasCurrentRecommendation));
        OnPropertyChanged(nameof(HasFilteredRecommendations));
        OnPropertyChanged(nameof(CanGoToPreviousRecommendation));
        OnPropertyChanged(nameof(CanGoToNextRecommendation));
        PreviousRecommendationCommand.NotifyCanExecuteChanged();
        NextRecommendationCommand.NotifyCanExecuteChanged();
    }

    private void NotifyGapNavigator()
    {
        OnPropertyChanged(nameof(CurrentGapIndexText));
        OnPropertyChanged(nameof(HasCurrentGap));
        OnPropertyChanged(nameof(HasFilteredGaps));
        OnPropertyChanged(nameof(CanGoToPreviousGap));
        OnPropertyChanged(nameof(CanGoToNextGap));
        PreviousGapCommand.NotifyCanExecuteChanged();
        NextGapCommand.NotifyCanExecuteChanged();
    }

    private void InitializeFilters()
    {
        TypeOptions.Add(new RecommendationTypeFilterOptionViewModel("All types", null));
        foreach (RecommendationType type in Enum.GetValues<RecommendationType>())
        {
            TypeOptions.Add(new RecommendationTypeFilterOptionViewModel(type.ToString(), type));
        }

        SeverityOptions.Add(new RecommendationSeverityFilterOptionViewModel("All severities", null));
        foreach (RecommendationSeverity severity in Enum.GetValues<RecommendationSeverity>())
        {
            SeverityOptions.Add(new RecommendationSeverityFilterOptionViewModel(severity.ToString(), severity));
        }

        SelectedType = TypeOptions[0];
        SelectedSeverity = SeverityOptions[0];
    }
}
