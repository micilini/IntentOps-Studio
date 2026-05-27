using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.App.ViewModels;

public partial class RecommendationCardViewModel : ObservableObject
{
    public RecommendationCardViewModel(RecommendationEntry recommendation)
    {
        Id = recommendation.Id;
        Type = recommendation.Type;
        Severity = recommendation.Severity;
        Title = recommendation.Title;
        Reason = recommendation.Reason;
        SuggestedAction = recommendation.SuggestedAction;
        EvidenceCount = recommendation.EvidenceCount;
        IsActionable = recommendation.IsActionable;
        RelatedIntentIdsText = recommendation.RelatedIntentIds.Count == 0 ? "No related intents" : string.Join(", ", recommendation.RelatedIntentIds);
        SampleTexts = new ObservableCollection<string>(recommendation.SampleTexts);
        HasSamples = SampleTexts.Count > 0;
        TypeLabel = recommendation.Type.ToString();
        SeverityLabel = recommendation.Severity.ToString();
    }

    public string Id { get; }
    public RecommendationType Type { get; }
    public RecommendationSeverity Severity { get; }
    public string Title { get; }
    public string Reason { get; }
    public string SuggestedAction { get; }
    public int EvidenceCount { get; }
    public bool IsActionable { get; }
    public string RelatedIntentIdsText { get; }
    public ObservableCollection<string> SampleTexts { get; }
    public bool HasSamples { get; }
    public string TypeLabel { get; }
    public string SeverityLabel { get; }
    public bool IsImproveIntent => Type == RecommendationType.ImproveIntent;
    public bool IsCritical => Severity == RecommendationSeverity.Critical;
    public bool IsWarning => Severity is RecommendationSeverity.High or RecommendationSeverity.Medium;
    public string EvidenceCountText => EvidenceCount == 1 ? "1 evidence item" : $"{EvidenceCount} evidence items";
    public string ActionableText => IsActionable ? "Actionable" : "Informational";
    public string TypeDisplayText => Type switch
    {
        RecommendationType.ImproveIntent => "Improve intent",
        RecommendationType.HandoffRule => "Handoff rule",
        RecommendationType.GlossaryUpdate => "Glossary update",
        RecommendationType.NewIntent => "New intent",
        _ => Type.ToString()
    };
    public string SeverityDisplayText => Severity.ToString();
    public string ReasonPreview => IntentOps.App.Utilities.TextPreview.Ellipsize(Reason, 360);
    public string SuggestedActionPreview => IntentOps.App.Utilities.TextPreview.Ellipsize(SuggestedAction, 360);
    public string TitlePreview => IntentOps.App.Utilities.TextPreview.Ellipsize(Title, 80);

    [ObservableProperty]
    private bool areSamplesExpanded;

    [RelayCommand]
    private void ToggleSamples()
    {
        AreSamplesExpanded = !AreSamplesExpanded;
    }
}
