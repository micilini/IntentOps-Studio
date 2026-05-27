using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public partial class SampleRowViewModel : ObservableObject
{
    private readonly ReviewSamplesViewModel owner;

    public SampleRowViewModel(SampleRecord sample, IReadOnlyList<IntentOptionViewModel> intentOptions, ReviewSamplesViewModel owner)
    {
        this.owner = owner;
        Id = sample.Id;
        MessageId = sample.MessageId;
        SourceConversationId = sample.SourceConversationId;
        Text = sample.Text;
        SuggestedIntent = sample.SuggestedIntent;
        SuggestedConfidence = sample.SuggestedConfidence;
        SuggestedSource = sample.SuggestedSource;
        reviewedByHuman = sample.ReviewedByHuman;
        reviewAction = sample.ReviewAction;
        confirmedIntent = sample.ConfirmedIntent ?? sample.SuggestedIntent;
        IntentOptions = intentOptions;
    }

    public string Id { get; }
    public string MessageId { get; }
    public string SourceConversationId { get; }
    public string Text { get; }
    public string? SuggestedIntent { get; }
    public double? SuggestedConfidence { get; }
    public string SuggestedIntentText => string.IsNullOrWhiteSpace(SuggestedIntent) ? "Unknown" : SuggestedIntent;
    public string SuggestedConfidenceText => SuggestedConfidence.HasValue ? SuggestedConfidence.Value.ToString("P0") : "-";
    public double SuggestedConfidenceValue => SuggestedConfidence ?? 0d;
    public IntentDetectionSource SuggestedSource { get; }
    public string SuggestedSourceText => SuggestedSource.ToString();
    public bool HasSuggestedIntent => !string.IsNullOrWhiteSpace(SuggestedIntent);
    public IReadOnlyList<IntentOptionViewModel> IntentOptions { get; }
    public string ReviewStatusText => ReviewedByHuman ? ReviewAction?.ToString() ?? "Reviewed" : "Unreviewed";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReviewStatusText))]
    private bool reviewedByHuman;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReviewStatusText))]
    private ReviewAction? reviewAction;

    [ObservableProperty]
    private bool isSelected;

    [ObservableProperty]
    private bool isCurrent;

    [ObservableProperty]
    private string? confirmedIntent;

    partial void OnIsSelectedChanged(bool value)
    {
        owner.UpdateSelectionState();
    }

    partial void OnConfirmedIntentChanged(string? value)
    {
    }

    public void ApplyReview(ReviewAction action, string? confirmed)
    {
        ReviewedByHuman = true;
        ReviewAction = action;
        ConfirmedIntent = confirmed;
        OnPropertyChanged(nameof(ReviewStatusText));
    }

    public void ApplyUnreviewed()
    {
        ReviewedByHuman = false;
        ReviewAction = null;
        ConfirmedIntent = SuggestedIntent;
        OnPropertyChanged(nameof(ReviewStatusText));
    }

    [RelayCommand(CanExecute = nameof(HasSuggestedIntent))]
    private async Task ConfirmSuggestedAsync()
    {
        await owner.ConfirmRowSuggestedAsync(this);
    }

    [RelayCommand]
    private async Task MarkUnknownAsync()
    {
        await owner.MarkRowUnknownAsync(this);
    }

    [RelayCommand]
    private async Task DiscardAsync()
    {
        await owner.DiscardRowAsync(this);
    }

    [RelayCommand]
    private async Task MarkUnreviewedAsync()
    {
        await owner.MarkRowUnreviewedAsync(this);
    }
}
