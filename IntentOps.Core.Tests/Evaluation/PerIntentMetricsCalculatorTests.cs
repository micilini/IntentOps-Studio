using FluentAssertions;
using IntentOps.Core.Evaluation;

namespace IntentOps.Core.Tests.Evaluation;

public sealed class PerIntentMetricsCalculatorTests
{
    [Fact]
    public void Calculates_precision_recall_f1()
    {
        PerIntentMetricsCalculator calculator = new();

        var metrics = calculator.Calculate([("billing", "billing"), ("billing", "cancel"), ("cancel", "billing")], ["billing"], minimumSupport: 1);

        metrics[0].Precision.Should().BeApproximately(0.5, 0.0001);
        metrics[0].Recall.Should().BeApproximately(0.5, 0.0001);
        metrics[0].F1.Should().BeApproximately(0.5, 0.0001);
        metrics[0].Support.Should().Be(2);
    }

    [Fact]
    public void Handles_zero_division_without_nan()
    {
        PerIntentMetricsCalculator calculator = new();

        var metrics = calculator.Calculate([], ["billing"], minimumSupport: 1);

        metrics[0].Precision.Should().Be(0);
        metrics[0].Recall.Should().Be(0);
        metrics[0].F1.Should().Be(0);
        metrics[0].Precision.Should().NotBe(double.NaN);
    }

    [Fact]
    public void Marks_low_data_intents()
    {
        PerIntentMetricsCalculator calculator = new();

        var metrics = calculator.Calculate([("billing", "billing")], ["billing"], minimumSupport: 2);

        metrics[0].IsLowData.Should().BeTrue();
        metrics[0].Status.Should().Be("Low data");
    }

    [Fact]
    public void Produces_clear_status_for_weak_intent()
    {
        PerIntentMetricsCalculator calculator = new();

        var metrics = calculator.Calculate([("billing", "cancel"), ("billing", "cancel")], ["billing"], minimumSupport: 2);

        metrics[0].IsLowData.Should().BeFalse();
        metrics[0].Status.Should().Be("Needs attention");
    }
}
