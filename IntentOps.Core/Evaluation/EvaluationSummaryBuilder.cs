using IntentOps.Contracts.Models;

namespace IntentOps.Core.Evaluation;

public sealed class EvaluationSummaryBuilder
{
    private const double StrongMacroF1Threshold = 0.80d;
    private const double WeakMacroF1Threshold = 0.60d;

    public IReadOnlyList<string> BuildInsights(EvaluationMetrics metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);

        List<string> insights = new();
        if (metrics.MacroF1 >= StrongMacroF1Threshold)
        {
            insights.Add("Overall performance is strong.");
        }
        else if (metrics.MacroF1 < WeakMacroF1Threshold)
        {
            insights.Add("Model needs attention before production usage.");
        }

        if (metrics.PerIntentMetrics.Any(metric => metric.IsLowData))
        {
            insights.Add("Some intents have low evaluation support.");
        }

        ConfusionMatrixCell? strongestConfusion = metrics.ConfusionMatrix
            .Where(cell => !cell.IsCorrect && cell.Count > 0)
            .OrderByDescending(cell => cell.Count)
            .FirstOrDefault();

        if (strongestConfusion is not null)
        {
            insights.Add($"Confusion detected between {strongestConfusion.ActualIntent} and {strongestConfusion.PredictedIntent}.");
        }

        if (insights.Count == 0)
        {
            insights.Add("No critical evaluation issues detected.");
        }

        return insights;
    }
}
