using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Reports;
using IntentOps.Core.Reports.Models;

namespace IntentOps.Core.Tests.Reports;

public sealed class EvaluationReportBuilderTests
{
    [Fact]
    public void Build_includes_metrics_and_confusion_matrix()
    {
        string html = new EvaluationReportBuilder().Build(CreateData());

        html.Should().Contain("Accuracy");
        html.Should().Contain("Confusion matrix");
    }

    [Fact]
    public void Build_does_not_render_nan_values()
    {
        EvaluationReportData data = new() { ProjectId = "p", ProjectName = "P", Metrics = new EvaluationMetrics { Accuracy = double.NaN, MacroF1 = double.PositiveInfinity, MicroF1 = 0, LogLoss = double.NaN } };

        string html = new EvaluationReportBuilder().Build(data);

        html.Should().NotContain("NaN");
        html.Should().NotContain("Infinity");
    }

    [Fact]
    public void Build_marks_off_diagonal_confusions()
    {
        string html = new EvaluationReportBuilder().Build(CreateData());

        html.Should().Contain("class=\"warn\"");
    }

    [Fact]
    public void Build_renders_missing_evaluation_state()
    {
        string html = new EvaluationReportBuilder().Build(new EvaluationReportData { ProjectId = "p", ProjectName = "P" });

        html.Should().Contain("Missing evaluation");
    }

    private static EvaluationReportData CreateData()
    {
        return new EvaluationReportData
        {
            ProjectId = "p",
            ProjectName = "P",
            Metrics = new EvaluationMetrics
            {
                Accuracy = 0.8,
                MacroF1 = 0.7,
                MicroF1 = 0.8,
                LogLoss = 0.4,
                PerIntentMetrics = [new PerIntentMetric { Intent = "billing", Precision = 1, Recall = 1, F1 = 1, Support = 2 }],
                ConfusionMatrix =
                [
                    new ConfusionMatrixCell { ActualIntent = "billing", PredictedIntent = "billing", Count = 2 },
                    new ConfusionMatrixCell { ActualIntent = "billing", PredictedIntent = "cancel", Count = 1 }
                ]
            }
        };
    }
}
