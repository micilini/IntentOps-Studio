using FluentAssertions;
using IntentOps.Core.Normalization;

namespace IntentOps.Core.Tests.Normalization;

public sealed class TextCleanerTests
{
    [Fact]
    public void Clean_returns_empty_for_null()
    {
        TextCleaner.Clean(null).Should().BeEmpty();
    }

    [Fact]
    public void Clean_trims_leading_and_trailing_spaces()
    {
        TextCleaner.Clean("  Olá William  ").Should().Be("Olá William");
    }

    [Fact]
    public void Clean_collapses_multiple_spaces_tabs_and_newlines()
    {
        TextCleaner.Clean("Olá\t\tWilliam\r\n tudo   bem").Should().Be("Olá William tudo bem");
    }

    [Fact]
    public void Clean_removes_zero_width_characters()
    {
        TextCleaner.Clean("O\u200Bl\u200Cá").Should().Be("Olá");
    }

    [Fact]
    public void NormalizeForComparison_removes_diacritics()
    {
        TextCleaner.NormalizeForComparison("Olá proteção").Should().Be("ola protecao");
    }

    [Fact]
    public void NormalizeForComparison_lowercases_text()
    {
        TextCleaner.NormalizeForComparison("HELLO").Should().Be("hello");
    }
}
