using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;

namespace IntentOps.App.ViewModels;

public partial class ReviewSamplesViewModel : ObservableObject, IAsyncInitializable
{
    private const int DefaultPageSize = 100;
    private const int FirstPage = 1;

    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly IBusinessProfileRepository businessProfileRepository;
    private readonly SampleRepository sampleRepository;
    private readonly IDialogService dialogService;

    public ReviewSamplesViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        IBusinessProfileRepository businessProfileRepository,
        SampleRepository sampleRepository,
        IDialogService dialogService)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.businessProfileRepository = businessProfileRepository;
        this.sampleRepository = sampleRepository;
        this.dialogService = dialogService;
        Filters = new SamplesFilterViewModel();
        PageSize = DefaultPageSize;
        CurrentPage = FirstPage;
    }

    public SamplesFilterViewModel Filters { get; }
    public ObservableCollection<SampleRowViewModel> Samples { get; } = new();
    public ObservableCollection<IntentOptionViewModel> IntentOptions { get; } = new();
    public bool HasSamples => Samples.Count > 0;
    public bool HasSelection => SelectedCount > 0;
    public bool CanGoPrevious => CurrentPage > FirstPage;
    public bool CanGoNext => CurrentPage < TotalPages;
    public bool CanConfirmSelected => HasSelection;
    public bool CanApplyBulkIntent => HasSelection && !string.IsNullOrWhiteSpace(SelectedBulkIntent?.Id);
    public bool CanDiscardSelected => HasSelection;
    public bool CanContinueToDataset => Total > 0 && Unreviewed == 0 && Confirmed + Corrected > 0;
    public bool HasSelectedSample => SelectedSample is not null;
    public int Accepted => Confirmed + Corrected;
    public int Excluded => Unknown + Discarded;
    public int CurrentSampleNumber => HasSelectedSample ? CurrentSampleIndex + 1 : 0;
    public int FilteredSampleCount => Samples.Count;
    public string CurrentSamplePositionText => HasSelectedSample ? $"Sample {CurrentSampleNumber} of {FilteredSampleCount}" : "No sample selected";
    public bool CanGoPreviousSample => HasSelectedSample && (CurrentSampleIndex > 0 || CanGoPrevious);
    public bool CanGoNextSample => HasSelectedSample && (CurrentSampleIndex < Samples.Count - 1 || CanGoNext);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanContinueToDataset))]
    private int total;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanContinueToDataset))]
    private int unreviewed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanContinueToDataset))]
    [NotifyPropertyChangedFor(nameof(Accepted))]
    private int confirmed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanContinueToDataset))]
    [NotifyPropertyChangedFor(nameof(Accepted))]
    private int corrected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Excluded))]
    private int unknown;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Excluded))]
    private int discarded;

    [ObservableProperty]
    private int reviewed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyPropertyChangedFor(nameof(CanConfirmSelected))]
    [NotifyPropertyChangedFor(nameof(CanApplyBulkIntent))]
    [NotifyPropertyChangedFor(nameof(CanDiscardSelected))]
    private int selectedCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGoPrevious))]
    [NotifyPropertyChangedFor(nameof(CanGoPreviousSample))]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    [NotifyPropertyChangedFor(nameof(CanGoNextSample))]
    private int currentPage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGoNext))]
    [NotifyPropertyChangedFor(nameof(CanGoNextSample))]
    private int totalPages;

    [ObservableProperty]
    private int pageSize;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanApplyBulkIntent))]
    private IntentOptionViewModel? selectedBulkIntent;

    [ObservableProperty]
    private string? statusMessage;

    [ObservableProperty]
    private string? reviewErrorMessage;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedSample))]
    [NotifyPropertyChangedFor(nameof(CurrentSampleNumber))]
    [NotifyPropertyChangedFor(nameof(CurrentSamplePositionText))]
    [NotifyPropertyChangedFor(nameof(CanGoPreviousSample))]
    [NotifyPropertyChangedFor(nameof(CanGoNextSample))]
    private SampleRowViewModel? selectedSample;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentSampleNumber))]
    [NotifyPropertyChangedFor(nameof(CurrentSamplePositionText))]
    [NotifyPropertyChangedFor(nameof(CanGoPreviousSample))]
    [NotifyPropertyChangedFor(nameof(CanGoNextSample))]
    private int currentSampleIndex;

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        await LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            StatusMessage = "Open a project before reviewing samples.";
            return;
        }

        try
        {
            IsBusy = true;
            await EnsureBusinessProfileAsync();
            PopulateIntentOptions();
            await LoadPageAsync();
        }
        catch (Exception exception)
        {
            StatusMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ApplyFiltersAsync()
    {
        CurrentPage = FirstPage;
        await LoadPageAsync();
    }

    [RelayCommand]
    private async Task ClearFiltersAsync()
    {
        Filters.ClearCommand.Execute(null);
        CurrentPage = FirstPage;
        await LoadPageAsync();
    }

    [RelayCommand]
    private async Task PreviousPageAsync()
    {
        if (CanGoPrevious)
        {
            CurrentPage--;
            await LoadPageAsync(true);
        }
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (CanGoNext)
        {
            CurrentPage++;
            await LoadPageAsync();
        }
    }

    [RelayCommand]
    private void BackToDashboard()
    {
        navigationService.NavigateTo<ProjectDashboardViewModel>();
    }

    [RelayCommand]
    private async Task ConfirmSelectedAsSuggestedAsync()
    {
        string[] ids = SelectedIds();
        await sampleRepository.ConfirmSuggestedBulkAsync(RequireProjectId(), ids, CancellationToken.None);
        StatusMessage = "Selected samples confirmed.";
        await LoadPageAsync();
    }

    [RelayCommand]
    private async Task ApplyBulkIntentAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedBulkIntent?.Id))
        {
            StatusMessage = "Select an intent before applying it.";
            return;
        }

        await sampleRepository.UpdateReviewBulkAsync(RequireProjectId(), SelectedIds(), ReviewAction.Corrected, SelectedBulkIntent.Id, CancellationToken.None);
        StatusMessage = "Selected samples updated.";
        await LoadPageAsync();
    }

    [RelayCommand]
    private async Task MarkSelectedUnknownAsync()
    {
        await sampleRepository.UpdateReviewBulkAsync(RequireProjectId(), SelectedIds(), ReviewAction.Unknown, null, CancellationToken.None);
        StatusMessage = "Selected samples marked as unknown.";
        await LoadPageAsync();
    }

    [RelayCommand]
    private async Task DiscardSelectedAsync()
    {
        await sampleRepository.UpdateReviewBulkAsync(RequireProjectId(), SelectedIds(), ReviewAction.Discarded, null, CancellationToken.None);
        StatusMessage = "Selected samples discarded.";
        await LoadPageAsync();
    }

    [RelayCommand]
    private void ImportConversations()
    {
        navigationService.NavigateTo<ImportConversationsViewModel>();
    }

    [RelayCommand]
    private void ContinueToDataset()
    {
        if (!CanContinueToDataset)
        {
            StatusMessage = Unreviewed > 0
                ? $"Review all samples before building a dataset. {Unreviewed} unreviewed remaining."
                : "Confirm or correct at least one sample before building a dataset.";
            return;
        }

        navigationService.NavigateTo<DatasetViewModel>();
    }

    [RelayCommand]
    private void SelectSample(SampleRowViewModel? sample)
    {
        SetCurrentSample(sample);
    }

    [RelayCommand]
    private async Task PreviousSampleAsync()
    {
        if (CurrentSampleIndex > 0)
        {
            SelectSampleAt(CurrentSampleIndex - 1);
            return;
        }

        if (CanGoPrevious)
        {
            CurrentPage--;
            await LoadPageAsync(true);
        }
    }

    [RelayCommand]
    private async Task NextSampleAsync()
    {
        if (CurrentSampleIndex < Samples.Count - 1)
        {
            SelectSampleAt(CurrentSampleIndex + 1);
            return;
        }

        if (CanGoNext)
        {
            CurrentPage++;
            await LoadPageAsync();
        }
    }

    [RelayCommand]
    private async Task ConfirmCurrentIntentAsync()
    {
        if (SelectedSample is null)
        {
            return;
        }

        string? intentId = string.IsNullOrWhiteSpace(SelectedSample.ConfirmedIntent)
            ? SelectedSample.SuggestedIntent
            : SelectedSample.ConfirmedIntent;

        if (string.IsNullOrWhiteSpace(intentId))
        {
            const string message = "Select an intent before confirming this sample.";
            ReviewErrorMessage = message;
            dialogService.ShowError("Intent required", message);
            return;
        }

        ReviewErrorMessage = null;
        await UpdateRowConfirmedIntentAsync(SelectedSample, intentId);
        await AdvanceAfterReviewAsync();
    }

    [RelayCommand]
    private async Task MarkCurrentUnknownAsync()
    {
        if (SelectedSample is null)
        {
            return;
        }

        ReviewErrorMessage = null;
        await MarkRowUnknownAsync(SelectedSample);
        await AdvanceAfterReviewAsync();
    }

    [RelayCommand]
    private async Task DiscardCurrentAsync()
    {
        if (SelectedSample is null)
        {
            return;
        }

        ReviewErrorMessage = null;
        await DiscardRowAsync(SelectedSample);
        await AdvanceAfterReviewAsync();
    }

    [RelayCommand]
    private async Task MarkCurrentUnreviewedAsync()
    {
        if (SelectedSample is null)
        {
            return;
        }

        ReviewErrorMessage = null;
        await MarkRowUnreviewedAsync(SelectedSample);
    }

    public async Task ConfirmRowSuggestedAsync(SampleRowViewModel row)
    {
        if (string.IsNullOrWhiteSpace(row.SuggestedIntent))
        {
            return;
        }

        await sampleRepository.UpdateReviewAsync(RequireProjectId(), row.Id, ReviewAction.Confirmed, row.SuggestedIntent, CancellationToken.None);
        row.ApplyReview(ReviewAction.Confirmed, row.SuggestedIntent);
        await RefreshSummaryAsync();
    }

    public async Task MarkRowUnknownAsync(SampleRowViewModel row)
    {
        await sampleRepository.UpdateReviewAsync(RequireProjectId(), row.Id, ReviewAction.Unknown, null, CancellationToken.None);
        row.ApplyReview(ReviewAction.Unknown, null);
        await RefreshSummaryAsync();
    }

    public async Task DiscardRowAsync(SampleRowViewModel row)
    {
        await sampleRepository.UpdateReviewAsync(RequireProjectId(), row.Id, ReviewAction.Discarded, null, CancellationToken.None);
        row.ApplyReview(ReviewAction.Discarded, null);
        await RefreshSummaryAsync();
    }

    public async Task MarkRowUnreviewedAsync(SampleRowViewModel row)
    {
        await sampleRepository.ClearReviewAsync(RequireProjectId(), row.Id, CancellationToken.None);
        row.ApplyUnreviewed();
        StatusMessage = "Sample returned to unreviewed.";
        await RefreshSummaryAsync();
    }

    public async Task UpdateRowConfirmedIntentAsync(SampleRowViewModel row, string intentId)
    {
        ReviewAction action = string.Equals(row.SuggestedIntent, intentId, StringComparison.Ordinal)
            ? ReviewAction.Confirmed
            : ReviewAction.Corrected;
        await sampleRepository.UpdateReviewAsync(RequireProjectId(), row.Id, action, intentId, CancellationToken.None);
        row.ApplyReview(action, intentId);
        await RefreshSummaryAsync();
    }

    public void UpdateSelectionState()
    {
        SelectedCount = Samples.Count(sample => sample.IsSelected);
    }

    private async Task LoadPageAsync(bool selectLast = false)
    {
        string projectId = RequireProjectId();
        SampleFilter filter = Filters.ToSampleFilter((CurrentPage - FirstPage) * PageSize, PageSize);
        SamplePage page = await sampleRepository.ListAsync(projectId, filter, CancellationToken.None);
        Samples.Clear();
        foreach (SampleRecord sample in page.Items)
        {
            Samples.Add(new SampleRowViewModel(sample, IntentOptions, this));
        }

        Total = page.TotalCount;
        TotalPages = Math.Max(FirstPage, (int)Math.Ceiling((double)Math.Max(0, Total) / PageSize));
        SelectedCount = 0;
        if (Samples.Count == 0)
        {
            SetCurrentSample(null);
        }
        else
        {
            SelectSampleAt(selectLast ? Samples.Count - 1 : 0);
        }

        OnPropertyChanged(nameof(HasSamples));
        OnPropertyChanged(nameof(FilteredSampleCount));
        OnPropertyChanged(nameof(CurrentSamplePositionText));
        OnPropertyChanged(nameof(CanGoPreviousSample));
        OnPropertyChanged(nameof(CanGoNextSample));
        await RefreshSummaryAsync();
    }

    private async Task RefreshSummaryAsync()
    {
        SampleReviewSummary summary = await sampleRepository.GetSummaryAsync(RequireProjectId(), CancellationToken.None);
        Total = summary.Total;
        Unreviewed = summary.Unreviewed;
        Confirmed = summary.Confirmed;
        Corrected = summary.Corrected;
        Unknown = summary.Unknown;
        Discarded = summary.Discarded;
        Reviewed = summary.Reviewed;
        OnPropertyChanged(nameof(Accepted));
        OnPropertyChanged(nameof(Excluded));
        OnPropertyChanged(nameof(CanContinueToDataset));
    }

    private void SelectSampleAt(int index)
    {
        if (index < 0 || index >= Samples.Count)
        {
            SetCurrentSample(null);
            return;
        }

        CurrentSampleIndex = index;
        SetCurrentSample(Samples[index]);
    }

    private void SetCurrentSample(SampleRowViewModel? sample)
    {
        ReviewErrorMessage = null;
        foreach (SampleRowViewModel item in Samples)
        {
            item.IsCurrent = ReferenceEquals(item, sample);
        }

        SelectedSample = sample;
        CurrentSampleIndex = sample is null ? 0 : Samples.IndexOf(sample);
        OnPropertyChanged(nameof(FilteredSampleCount));
        OnPropertyChanged(nameof(CurrentSamplePositionText));
        OnPropertyChanged(nameof(CanGoPreviousSample));
        OnPropertyChanged(nameof(CanGoNextSample));
    }

    private async Task AdvanceAfterReviewAsync()
    {
        int nextUnreviewed = Samples
            .Select((sample, index) => new { sample, index })
            .FirstOrDefault(item => item.index > CurrentSampleIndex && !item.sample.ReviewedByHuman)?.index ?? -1;

        if (nextUnreviewed >= 0)
        {
            SelectSampleAt(nextUnreviewed);
            return;
        }

        int firstUnreviewed = Samples
            .Select((sample, index) => new { sample, index })
            .FirstOrDefault(item => !item.sample.ReviewedByHuman)?.index ?? -1;

        if (firstUnreviewed >= 0)
        {
            SelectSampleAt(firstUnreviewed);
            return;
        }

        if (CanGoNext)
        {
            CurrentPage++;
            await LoadPageAsync();
        }
    }

    private async Task EnsureBusinessProfileAsync()
    {
        if (sessionState.CurrentProjectId is null)
        {
            return;
        }

        sessionState.CurrentBusinessProfile ??= await businessProfileRepository.LoadAsync(sessionState.CurrentProjectId, CancellationToken.None);
        if (sessionState.CurrentBusinessProfile is null)
        {
            StatusMessage = "Business Profile is required before reviewing samples.";
        }
    }

    private void PopulateIntentOptions()
    {
        IntentOptions.Clear();
        Filters.IntentOptions.Clear();
        IntentOptionViewModel all = new(string.Empty, "All intents");
        Filters.IntentOptions.Add(all);
        Filters.SelectedIntent = all;
        foreach (IntentDefinition intent in sessionState.CurrentBusinessProfile?.Intents ?? Array.Empty<IntentDefinition>())
        {
            IntentOptionViewModel option = new(intent.Id, intent.Name);
            IntentOptions.Add(option);
            Filters.IntentOptions.Add(option);
        }

        SelectedBulkIntent = IntentOptions.FirstOrDefault();
    }

    private string[] SelectedIds()
    {
        return Samples.Where(sample => sample.IsSelected).Select(sample => sample.Id).ToArray();
    }

    private string RequireProjectId()
    {
        return sessionState.CurrentProjectId ?? throw new InvalidOperationException("Open a project before reviewing samples.");
    }
}
