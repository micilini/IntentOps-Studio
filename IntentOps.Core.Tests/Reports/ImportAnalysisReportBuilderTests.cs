using FluentAssertions;
using IntentOps.Core.Reports;
using IntentOps.Core.Reports.Models;

namespace IntentOps.Core.Tests.Reports;

public sealed class ImportAnalysisReportBuilderTests
{
    [Fact]
    public void Build_includes_message_distribution()
    {
        string html = new ImportAnalysisReportBuilder().Build(new ImportAnalysisReportData { ProjectId = "p", ProjectName = "P", CustomerMessageCount = 2, BotMessageCount = 1 });

        html.Should().Contain("Customer");
        html.Should().Contain(">2<");
    }

    [Fact]
    public void Build_escapes_latest_source_path()
    {
        string html = new ImportAnalysisReportBuilder().Build(new ImportAnalysisReportData { ProjectId = "p", ProjectName = "P", LatestSourcePath = "<script>x</script>" });

        html.Should().NotContain("<script>");
        html.Should().Contain("&lt;script&gt;");
    }

    [Fact]
    public void Build_renders_missing_data_state_when_no_imports()
    {
        string html = new ImportAnalysisReportBuilder().Build(new ImportAnalysisReportData { ProjectId = "p", ProjectName = "P", Warnings = ["No imports found for this project."] });

        html.Should().Contain("No imports found");
    }
}
