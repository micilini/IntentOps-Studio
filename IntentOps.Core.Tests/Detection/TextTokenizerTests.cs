using FluentAssertions;
using IntentOps.Core.Detection;

namespace IntentOps.Core.Tests.Detection;

public sealed class TextTokenizerTests
{
    [Fact]
    public void Tokenize_removes_diacritics()
    {
        new TextTokenizer().Tokenize("proteção").Should().Contain("protecao");
    }

    [Fact]
    public void Tokenize_converts_to_lowercase()
    {
        new TextTokenizer().Tokenize("Quero CANCELAR").Should().Equal("quero", "cancelar");
    }

    [Fact]
    public void Tokenize_ignores_short_tokens()
    {
        new TextTokenizer().Tokenize("a eu cancelar").Should().Equal("eu", "cancelar");
    }

    [Fact]
    public void Tokenize_returns_distinct_tokens()
    {
        new TextTokenizer().Tokenize("cancelar cancelar proteção").Should().Equal("cancelar", "protecao");
    }
}
