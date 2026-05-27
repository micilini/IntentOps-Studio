using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Normalization;

namespace IntentOps.Core.Tests.Normalization;

public sealed class UsefulMessageFilterTests
{
    [Fact]
    public void IsUseful_returns_false_for_empty_text()
    {
        IsUseful(Message("")).Should().BeFalse();
    }

    [Fact]
    public void IsUseful_returns_false_for_short_text()
    {
        IsUseful(Message("x")).Should().BeFalse();
    }

    [Fact]
    public void IsUseful_returns_false_for_bot_message()
    {
        IsUseful(Message("quero cancelar", SenderKind.Bot)).Should().BeFalse();
    }

    [Fact]
    public void IsUseful_returns_false_for_agent_message()
    {
        IsUseful(Message("quero cancelar", SenderKind.Agent)).Should().BeFalse();
    }

    [Fact]
    public void IsUseful_returns_false_for_stop_phrase_in_ptbr()
    {
        IsUseful(Message("obrigado"), Profile("pt-BR")).Should().BeFalse();
    }

    [Fact]
    public void IsUseful_returns_false_for_stop_phrase_in_enus()
    {
        IsUseful(Message("thanks"), Profile("en-US")).Should().BeFalse();
    }

    [Fact]
    public void IsUseful_returns_false_for_punctuation_only_text()
    {
        IsUseful(Message("!!!")).Should().BeFalse();
    }

    [Fact]
    public void IsUseful_returns_false_for_emoji_only_text()
    {
        IsUseful(Message("🙂🙂")).Should().BeFalse();
    }

    [Fact]
    public void IsUseful_returns_false_for_too_long_text_by_default()
    {
        string text = new('a', 601);
        IsUseful(Message(text)).Should().BeFalse();
    }

    [Fact]
    public void IsUseful_returns_true_for_too_long_text_when_allowed()
    {
        string text = new('a', 601);
        IsUseful(Message(text), options: new DetectionOptions { AllowLongUsefulMessages = true }).Should().BeTrue();
    }

    [Fact]
    public void IsUseful_returns_true_for_customer_cancel_message()
    {
        IsUseful(Message("quero cancelar minha proteção")).Should().BeTrue();
    }

    [Fact]
    public void IsUseful_returns_true_for_customer_billing_issue_message()
    {
        IsUseful(Message("fui cobrado duas vezes")).Should().BeTrue();
    }

    private static bool IsUseful(NormalizedMessage message, BusinessProfile? profile = null, DetectionOptions? options = null)
    {
        UsefulMessageFilter filter = new();
        return filter.IsUseful(message, profile, options);
    }

    private static NormalizedMessage Message(string text, SenderKind sender = SenderKind.Customer)
    {
        return new NormalizedMessage
        {
            ConversationId = "conv_1",
            MessageId = "msg_1",
            Timestamp = DateTimeOffset.UtcNow,
            Sender = sender,
            Text = text
        };
    }

    private static BusinessProfile Profile(string language)
    {
        return new BusinessProfile
        {
            Format = SchemaFormats.BusinessProfile,
            Version = SchemaFormats.BusinessProfileVersion,
            Business = new BusinessInfo
            {
                Id = "business_1",
                Name = "Business",
                Industry = "Support",
                Language = language
            }
        };
    }
}
