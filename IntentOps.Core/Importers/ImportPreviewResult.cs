using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Importers;

public sealed class ImportPreviewResult
{
    public required string FilePath { get; init; }
    public required ImportSourceFormat Format { get; init; }
    public required int ConversationCount { get; init; }
    public required int MessageCount { get; init; }
    public DateTimeOffset? FirstMessageAt { get; init; }
    public DateTimeOffset? LastMessageAt { get; init; }
    public IReadOnlyList<MessageRecord> PreviewMessages { get; init; } = Array.Empty<MessageRecord>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}
