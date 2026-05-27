using FluentAssertions;
using IntentOps.Core.Evaluation;

namespace IntentOps.Core.Tests.Evaluation;

public sealed class ConfusionMatrixBuilderTests
{
    [Fact]
    public void Builds_diagonal_counts()
    {
        ConfusionMatrixBuilder builder = new();

        var cells = builder.Build([("billing", "billing"), ("billing", "billing")], ["billing"], includeZeroCells: false);

        cells.Should().ContainSingle(cell => cell.ActualIntent == "billing" && cell.PredictedIntent == "billing" && cell.Count == 2);
    }

    [Fact]
    public void Builds_off_diagonal_counts()
    {
        ConfusionMatrixBuilder builder = new();

        var cells = builder.Build([("billing", "cancel")], ["billing", "cancel"], includeZeroCells: false);

        cells.Should().ContainSingle(cell => cell.ActualIntent == "billing" && cell.PredictedIntent == "cancel" && cell.Count == 1 && !cell.IsCorrect);
    }

    [Fact]
    public void Includes_zero_cells_for_missing_pairs_when_required()
    {
        ConfusionMatrixBuilder builder = new();

        var cells = builder.Build([("billing", "billing")], ["billing", "cancel"], includeZeroCells: true);

        cells.Should().HaveCount(4);
        cells.Should().Contain(cell => cell.ActualIntent == "cancel" && cell.PredictedIntent == "billing" && cell.Count == 0);
    }

    [Fact]
    public void Ignores_empty_actual_or_predicted_values()
    {
        ConfusionMatrixBuilder builder = new();

        var cells = builder.Build([("", "billing"), ("billing", ""), ("billing", "billing")], ["billing"], includeZeroCells: false);

        cells.Should().ContainSingle();
        cells[0].Count.Should().Be(1);
    }
}
