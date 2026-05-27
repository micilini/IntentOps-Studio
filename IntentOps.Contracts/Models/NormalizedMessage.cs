using IntentOps.Contracts.Enums;

namespace IntentOps.Contracts.Models;

public sealed class NormalizedMessage
{
    public required string ConversationId { get; init; }
    public required string MessageId { get; init; }
    public required DateTimeOffset Timestamp { get; init; }
    public required SenderKind Sender { get; init; }
    public required string Text { get; init; }
    public string? OriginalBotIntent { get; init; }
    public double? OriginalConfidence { get; init; }
    public bool IsUseful { get; init; } = true;
}
