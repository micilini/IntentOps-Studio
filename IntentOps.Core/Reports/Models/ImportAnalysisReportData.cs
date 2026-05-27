namespace IntentOps.Core.Reports.Models;

public sealed class ImportAnalysisReportData
{
    public required string ProjectId { get; init; }
    public required string ProjectName { get; init; }
    public string? LatestImportId { get; init; }
    public string? LatestSourcePath { get; init; }
    public string? LatestSourceFormat { get; init; }
    public DateTimeOffset? LatestImportedAt { get; init; }
    public int ImportCount { get; init; }
    public int ConversationCount { get; init; }
    public int MessageCount { get; init; }
    public int CustomerMessageCount { get; init; }
    public int BotMessageCount { get; init; }
    public int AgentMessageCount { get; init; }
    public int UsefulMessageCount { get; init; }
    public int DiscardedMessageCount { get; init; }
    public IReadOnlyDictionary<string, int> TopIntents { get; init; } = new Dictionary<string, int>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}
