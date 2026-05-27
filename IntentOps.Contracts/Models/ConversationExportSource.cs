namespace IntentOps.Contracts.Models;

public sealed class ConversationExportSource
{
    public required string Platform { get; init; }
    public required string WorkspaceId { get; init; }
    public required DateTimeOffset ExportedAt { get; init; }
}
