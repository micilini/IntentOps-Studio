namespace IntentOps.Contracts.Models;

public sealed class IntentDatasetSample
{
    public required string Text { get; init; }
    public required string Intent { get; init; }
    public string? SourceConversationId { get; init; }
    public bool ReviewedByHuman { get; init; }
}
