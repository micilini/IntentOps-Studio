using IntentOps.Contracts.Models;

namespace IntentOps.Core.Importers;

public sealed class ImportedConversationBatch
{
    public required IReadOnlyList<ConversationRecord> Conversations { get; init; }
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}
