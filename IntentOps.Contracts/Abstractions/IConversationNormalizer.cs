using IntentOps.Contracts.Models;

namespace IntentOps.Contracts.Abstractions;

public interface IConversationNormalizer
{
    NormalizedMessage Normalize(MessageRecord rawMessage, ConversationRecord conversation);
}
