using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Reports;
using IntentOps.Core.Reports.Models;

namespace IntentOps.Core.Tests.Reports;

public sealed class DatasetReportBuilderTests
{
    [Fact]
    public void Build_includes_dataset_id_and_total_samples()
    {
        string html = new DatasetReportBuilder().Build(CreateData());

        html.Should().Contain("dataset_1");
        html.Should().Contain("Samples");
    }

    [Fact]
    public void Build_includes_samples_per_intent()
    {
        string html = new DatasetReportBuilder().Build(CreateData());

        html.Should().Contain("billing");
        html.Should().Contain(">1<");
    }

    [Fact]
    public void Build_escapes_sample_text()
    {
        string html = new DatasetReportBuilder().Build(CreateData("<script>alert('x')</script>"));

        html.Should().NotContain("<script>");
        html.Should().Contain("&lt;script&gt;");
    }

    [Fact]
    public void Build_renders_missing_dataset_state()
    {
        string html = new DatasetReportBuilder().Build(new DatasetReportData { ProjectId = "p", ProjectName = "P" });

        html.Should().Contain("Missing dataset");
    }

    private static DatasetReportData CreateData(string text = "billing issue")
    {
        IntentDataset dataset = new()
        {
            Format = SchemaFormats.IntentDataset,
            Version = SchemaFormats.IntentDatasetVersion,
            BusinessProfileId = "business_1",
            DatasetId = "dataset_1",
            Language = "pt-BR",
            Samples = [new IntentDatasetSample { Text = text, Intent = "billing", SourceConversationId = "conv_1", ReviewedByHuman = true }]
        };
        return new DatasetReportData { ProjectId = "p", ProjectName = "P", Dataset = dataset, SamplesPerIntent = new Dictionary<string, int> { ["billing"] = 1 } };
    }
}
