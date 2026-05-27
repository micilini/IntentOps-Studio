namespace IntentOps.Contracts.Models;

public sealed class MessageMetadata
{
    public string? OriginalIntent { get; init; }
    public string? BotIntent { get; init; }
    public double? Confidence { get; init; }
    public bool? FallbackUsed { get; init; }
}
