using IntentOps.Contracts.Models;

namespace IntentOps.Core.Evaluation;

public sealed class PerIntentMetricsCalculator
{
    private const double WeakF1Threshold = 0.60d;

    public IReadOnlyList<PerIntentMetric> Calculate(
        IReadOnlyList<(string Actual, string Predicted)> predictions,
        IReadOnlyList<string> intents,
        int minimumSupport)
    {
        ArgumentNullException.ThrowIfNull(predictions);
        ArgumentNullException.ThrowIfNull(intents);

        return intents
            .Where(intent => !string.IsNullOrWhiteSpace(intent))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(intent => intent, StringComparer.Ordinal)
            .Select(intent =>
            {
                int truePositive = predictions.Count(row => row.Actual == intent && row.Predicted == intent);
                int falsePositive = predictions.Count(row => row.Actual != intent && row.Predicted == intent);
                int falseNegative = predictions.Count(row => row.Actual == intent && row.Predicted != intent);
                int support = predictions.Count(row => row.Actual == intent);
                double precision = Divide(truePositive, truePositive + falsePositive);
                double recall = Divide(truePositive, truePositive + falseNegative);
                double f1 = precision + recall == 0d ? 0d : 2d * precision * recall / (precision + recall);
                bool lowData = support < minimumSupport;
                string status = lowData ? "Low data" : f1 < WeakF1Threshold ? "Needs attention" : "Strong";

                return new PerIntentMetric
                {
                    Intent = intent,
                    Precision = Sanitize(precision),
                    Recall = Sanitize(recall),
                    F1 = Sanitize(f1),
                    Support = support,
                    IsLowData = lowData,
                    Status = status
                };
            })
            .ToArray();
    }

    private static double Divide(int numerator, int denominator)
    {
        return denominator == 0 ? 0d : (double)numerator / denominator;
    }

    private static double Sanitize(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value) ? 0d : value;
    }
}
