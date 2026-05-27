using IntentOps.Contracts.Schemas;

namespace IntentOps.Contracts.Models;

public sealed class ConversationExport
{
    public required string Format { get; init; } = SchemaFormats.ConversationExport;
    public required string Version { get; init; } = SchemaFormats.ConversationExportVersion;
    public required ConversationExportSource Source { get; init; }
    public required ConversationBusinessInfo Business { get; init; }
    public IReadOnlyList<ConversationRecord> Conversations { get; init; } = Array.Empty<ConversationRecord>();
}
