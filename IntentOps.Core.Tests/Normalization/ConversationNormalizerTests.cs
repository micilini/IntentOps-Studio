using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Normalization;

namespace IntentOps.Core.Tests.Normalization;

public sealed class ConversationNormalizerTests
{
    [Fact]
    public void Normalize_maps_customer_sender_to_customer()
    {
        Normalize("customer").Sender.Should().Be(SenderKind.Customer);
    }

    [Fact]
    public void Normalize_maps_user_sender_to_customer()
    {
        Normalize("user").Sender.Should().Be(SenderKind.Customer);
    }

    [Fact]
    public void Normalize_maps_bot_sender_to_bot()
    {
        Normalize("assistant").Sender.Should().Be(SenderKind.Bot);
    }

    [Fact]
    public void Normalize_maps_agent_sender_to_agent()
    {
        Normalize("atendente").Sender.Should().Be(SenderKind.Agent);
    }

    [Fact]
    public void Normalize_maps_unknown_sender_to_unknown()
    {
        Normalize("visitor").Sender.Should().Be(SenderKind.Unknown);
    }

    [Fact]
    public void Normalize_preserves_conversation_id_message_id_and_timestamp()
    {
        DateTimeOffset timestamp = DateTimeOffset.Parse("2026-05-20T13:40:10Z");
        NormalizedMessage message = Normalize("customer", timestamp: timestamp);

        message.ConversationId.Should().Be("conv_1");
        message.MessageId.Should().Be("msg_1");
        message.Timestamp.Should().Be(timestamp);
    }

    [Fact]
    public void Normalize_cleans_text()
    {
        Normalize("customer", "  Quero   cancelar  ").Text.Should().Be("Quero cancelar");
    }

    [Fact]
    public void Normalize_preserves_original_intent_from_originalIntent()
    {
        Normalize("bot", metadata: new MessageMetadata { OriginalIntent = "cancel" }).OriginalBotIntent.Should().Be("cancel");
    }

    [Fact]
    public void Normalize_prefers_botIntent_when_available()
    {
        Normalize("bot", metadata: new MessageMetadata { OriginalIntent = "old", BotIntent = "new" }).OriginalBotIntent.Should().Be("new");
    }

    [Fact]
    public void Normalize_preserves_confidence()
    {
        Normalize("bot", metadata: new MessageMetadata { Confidence = 0.87 }).OriginalConfidence.Should().Be(0.87);
    }

    private static NormalizedMessage Normalize(
        string sender,
        string text = "Hello",
        DateTimeOffset? timestamp = null,
        MessageMetadata? metadata = null)
    {
        ConversationNormalizer normalizer = new();
        ConversationRecord conversation = new()
        {
            ConversationId = "conv_1"
        };
        MessageRecord message = new()
        {
            MessageId = "msg_1",
            Timestamp = timestamp ?? DateTimeOffset.UtcNow,
            Sender = sender,
            Text = text,
            Metadata = metadata
        };

        return normalizer.Normalize(message, conversation);
    }
}
