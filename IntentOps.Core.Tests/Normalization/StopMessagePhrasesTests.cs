using FluentAssertions;
using IntentOps.Core.Normalization;

namespace IntentOps.Core.Tests.Normalization;

public sealed class StopMessagePhrasesTests
{
    [Fact]
    public void Contains_returns_true_for_oi_in_ptbr()
    {
        StopMessagePhrases.Contains("pt-BR", "oi").Should().BeTrue();
    }

    [Fact]
    public void Contains_returns_true_for_ola_without_accent_in_ptbr()
    {
        StopMessagePhrases.Contains("pt-BR", "ola").Should().BeTrue();
    }

    [Fact]
    public void Contains_returns_true_for_hello_in_enus()
    {
        StopMessagePhrases.Contains("en-US", "hello").Should().BeTrue();
    }

    [Fact]
    public void Contains_returns_true_for_hola_in_es()
    {
        StopMessagePhrases.Contains("es", "hola").Should().BeTrue();
    }

    [Fact]
    public void Contains_uses_ptbr_fallback_for_unknown_language()
    {
        StopMessagePhrases.Contains("de-DE", "obrigado").Should().BeTrue();
    }

    [Fact]
    public void Contains_returns_false_for_business_intent_text()
    {
        StopMessagePhrases.Contains("pt-BR", "quero cancelar minha proteção").Should().BeFalse();
    }
}
