namespace IntentOps.Contracts.Models;

public sealed class ConversationOutcome
{
    public string? FinalResolution { get; init; }
    public bool? HumanHandoff { get; init; }
    public string? CustomerFeedback { get; init; }
    public int? ResolutionTimeSeconds { get; init; }
}
