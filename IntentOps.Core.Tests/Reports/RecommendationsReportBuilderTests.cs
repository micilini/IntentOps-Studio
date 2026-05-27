using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Reports;
using IntentOps.Core.Reports.Models;

namespace IntentOps.Core.Tests.Reports;

public sealed class RecommendationsReportBuilderTests
{
    [Fact]
    public void Build_includes_recommendation_types()
    {
        string html = new RecommendationsReportBuilder().Build(CreateData());

        html.Should().Contain("ImproveIntent");
    }

    [Fact]
    public void Build_includes_evidence_counts()
    {
        string html = new RecommendationsReportBuilder().Build(CreateData());

        html.Should().Contain(">2<");
    }

    [Fact]
    public void Build_escapes_sample_texts()
    {
        string html = new RecommendationsReportBuilder().Build(CreateData("<script>x</script>"));

        html.Should().NotContain("<script>");
        html.Should().Contain("&lt;script&gt;");
    }

    [Fact]
    public void Build_includes_unknown_samples()
    {
        string html = new RecommendationsReportBuilder().Build(CreateData());

        html.Should().Contain("unknown sample");
    }

    private static RecommendationsReportData CreateData(string sample = "sample")
    {
        return new RecommendationsReportData
        {
            ProjectId = "p",
            ProjectName = "P",
            Recommendations = new RecommendationsReport
            {
                Format = SchemaFormats.Recommendations,
                Version = SchemaFormats.RecommendationsVersion,
                Recommendations =
                [
                    new RecommendationEntry
                    {
                        Id = "rec",
                        Type = RecommendationType.ImproveIntent,
                        Severity = RecommendationSeverity.High,
                        Title = "Improve",
                        Reason = "reason",
                        SuggestedAction = "action",
                        EvidenceCount = 2,
                        SampleTexts = [sample]
                    }
                ]
            },
            Gaps = new GapsReport
            {
                Format = SchemaFormats.Gaps,
                Version = SchemaFormats.GapsVersion,
                UnknownSamples = [new GapEntry { Text = "unknown sample" }]
            }
        };
    }
}
