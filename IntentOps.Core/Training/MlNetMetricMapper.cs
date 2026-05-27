using IntentOps.Contracts.Models;
using IntentOps.Core.Evaluation;

namespace IntentOps.Core.Training;

internal static class MlNetMetricMapper
{
    public static IReadOnlyList<PerIntentMetric> BuildPerIntentMetrics(IReadOnlyList<TrainingPredictionRow> rows, IReadOnlyList<string> intents)
    {
        PerIntentMetricsCalculator calculator = new();
        return calculator.Calculate(ToPairs(rows), intents, minimumSupport: 1);
    }

    public static IReadOnlyList<ConfusionMatrixCell> BuildConfusionMatrix(IReadOnlyList<TrainingPredictionRow> rows)
    {
        ConfusionMatrixBuilder builder = new();
        string[] intents = rows.Select(row => row.Intent).Concat(rows.Select(row => row.PredictedLabel)).Distinct(StringComparer.Ordinal).ToArray();
        return builder.Build(ToPairs(rows), intents, includeZeroCells: false);
    }

    private static IReadOnlyList<(string Actual, string Predicted)> ToPairs(IReadOnlyList<TrainingPredictionRow> rows)
    {
        return rows.Select(row => (row.Intent, row.PredictedLabel)).ToArray();
    }
}
