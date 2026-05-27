using IntentOps.Contracts.Enums;

namespace IntentOps.Contracts.Models;

public sealed class SampleRecord
{
    public required string Id { get; init; }
    public required string MessageId { get; init; }
    public required string SourceConversationId { get; init; }
    public required string Text { get; init; }
    public string? SuggestedIntent { get; init; }
    public double? SuggestedConfidence { get; init; }
    public IntentDetectionSource SuggestedSource { get; init; } = IntentDetectionSource.None;
    public string? ConfirmedIntent { get; init; }
    public bool ReviewedByHuman { get; init; }
    public ReviewAction? ReviewAction { get; init; }
    public DateTimeOffset? ReviewedAt { get; init; }
}
