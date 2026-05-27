namespace IntentOps.Contracts.Models;

public sealed class ImportResult
{
    public required string ImportId { get; init; }
    public int ConversationCount { get; init; }
    public int MessageCount { get; init; }
    public int CustomerMessageCount { get; init; }
    public int BotMessageCount { get; init; }
    public int AgentMessageCount { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}
