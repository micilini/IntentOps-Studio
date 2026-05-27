using FluentAssertions;
using IntentOps.Core.Reports;

namespace IntentOps.Core.Tests.Reports;

public sealed class HtmlEscaperTests
{
    [Fact]
    public void Escape_escapes_script_tags()
    {
        string result = HtmlEscaper.Escape("<script>alert(\"x\")</script>");

        result.Should().NotContain("<script>");
        result.Should().Contain("&lt;script&gt;");
    }

    [Fact]
    public void Escape_escapes_ampersand_quotes_and_apostrophe()
    {
        HtmlEscaper.Escape("& \" '").Should().Be("&amp; &quot; &#39;");
    }

    [Fact]
    public void Escape_returns_empty_for_null()
    {
        HtmlEscaper.Escape(null).Should().BeEmpty();
    }

    [Fact]
    public void EscapeMultiline_converts_line_breaks_to_br()
    {
        HtmlEscaper.EscapeMultiline("one\ntwo").Should().Be("one<br />two");
    }
}
