using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public partial class SamplesFilterViewModel : ObservableObject
{
    public SamplesFilterViewModel()
    {
        ConfidenceOptions.Add(new ConfidenceFilterOptionViewModel("All confidence", null, null));
        ConfidenceOptions.Add(new ConfidenceFilterOptionViewModel("Low (< 0.50)", null, 0.5));
        ConfidenceOptions.Add(new ConfidenceFilterOptionViewModel("Medium (0.50 - 0.80)", 0.5, 0.8));
        ConfidenceOptions.Add(new ConfidenceFilterOptionViewModel("High (> 0.80)", 0.8, null));
        SourceOptions.Add(new SourceFilterOptionViewModel("All sources", null));
        SourceOptions.Add(new SourceFilterOptionViewModel("Rule", IntentDetectionSource.Rule));
        SourceOptions.Add(new SourceFilterOptionViewModel("Similarity", IntentDetectionSource.Similarity));
        SourceOptions.Add(new SourceFilterOptionViewModel("Model", IntentDetectionSource.Model));
        SourceOptions.Add(new SourceFilterOptionViewModel("None", IntentDetectionSource.None));
        StatusOptions.Add(new StatusFilterOptionViewModel("All statuses", null));
        StatusOptions.Add(new StatusFilterOptionViewModel("Unreviewed", ReviewStatus.Unreviewed));
        StatusOptions.Add(new StatusFilterOptionViewModel("Confirmed", ReviewStatus.Confirmed));
        StatusOptions.Add(new StatusFilterOptionViewModel("Corrected", ReviewStatus.Corrected));
        StatusOptions.Add(new StatusFilterOptionViewModel("Unknown", ReviewStatus.Unknown));
        StatusOptions.Add(new StatusFilterOptionViewModel("Discarded", ReviewStatus.Discarded));
        SelectedConfidence = ConfidenceOptions[0];
        SelectedSource = SourceOptions[0];
        SelectedStatus = StatusOptions[0];
    }

    public ObservableCollection<IntentOptionViewModel> IntentOptions { get; } = new();
    public ObservableCollection<ConfidenceFilterOptionViewModel> ConfidenceOptions { get; } = new();
    public ObservableCollection<SourceFilterOptionViewModel> SourceOptions { get; } = new();
    public ObservableCollection<StatusFilterOptionViewModel> StatusOptions { get; } = new();

    [ObservableProperty]
    private string textSearch = string.Empty;

    [ObservableProperty]
    private IntentOptionViewModel? selectedIntent;

    [ObservableProperty]
    private ConfidenceFilterOptionViewModel selectedConfidence;

    [ObservableProperty]
    private SourceFilterOptionViewModel selectedSource;

    [ObservableProperty]
    private StatusFilterOptionViewModel selectedStatus;

    public SampleFilter ToSampleFilter(int offset, int limit)
    {
        return new SampleFilter
        {
            TextSearch = string.IsNullOrWhiteSpace(TextSearch) ? null : TextSearch,
            IntentId = string.IsNullOrWhiteSpace(SelectedIntent?.Id) ? null : SelectedIntent.Id,
            MinConfidence = SelectedConfidence.Min,
            MaxConfidence = SelectedConfidence.Max,
            Source = SelectedSource.Source,
            Status = SelectedStatus.Status,
            Offset = offset,
            Limit = limit
        };
    }

    [RelayCommand]
    private void Clear()
    {
        TextSearch = string.Empty;
        SelectedIntent = IntentOptions.FirstOrDefault();
        SelectedConfidence = ConfidenceOptions[0];
        SelectedSource = SourceOptions[0];
        SelectedStatus = StatusOptions[0];
    }
}
