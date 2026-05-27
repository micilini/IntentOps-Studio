namespace IntentOps.Contracts.Models;

public sealed class MessageRecord
{
    public required string MessageId { get; init; }
    public required DateTimeOffset Timestamp { get; init; }
    public required string Sender { get; init; }
    public required string Text { get; init; }
    public MessageMetadata? Metadata { get; init; }
}
