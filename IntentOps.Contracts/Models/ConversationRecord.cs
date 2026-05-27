namespace IntentOps.Contracts.Models;

public sealed class ConversationRecord
{
    public required string ConversationId { get; init; }
    public string? Channel { get; init; }
    public DateTimeOffset? StartedAt { get; init; }
    public DateTimeOffset? EndedAt { get; init; }
    public string? Status { get; init; }
    public ConversationCustomer? Customer { get; init; }
    public IReadOnlyList<MessageRecord> Messages { get; init; } = Array.Empty<MessageRecord>();
    public ConversationOutcome? Outcome { get; init; }
}
