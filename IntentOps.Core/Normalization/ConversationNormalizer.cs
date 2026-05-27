using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Normalization;

public sealed class ConversationNormalizer : IConversationNormalizer
{
    public NormalizedMessage Normalize(MessageRecord rawMessage, ConversationRecord conversation)
    {
        return new NormalizedMessage
        {
            ConversationId = conversation.ConversationId,
            MessageId = rawMessage.MessageId,
            Timestamp = rawMessage.Timestamp,
            Sender = SenderKindMapper.FromText(rawMessage.Sender),
            Text = TextCleaner.Clean(rawMessage.Text),
            OriginalBotIntent = rawMessage.Metadata?.BotIntent ?? rawMessage.Metadata?.OriginalIntent,
            OriginalConfidence = rawMessage.Metadata?.Confidence,
            IsUseful = true
        };
    }
}
