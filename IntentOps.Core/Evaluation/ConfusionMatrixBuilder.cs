using IntentOps.Contracts.Models;

namespace IntentOps.Core.Evaluation;

public sealed class ConfusionMatrixBuilder
{
    public IReadOnlyList<ConfusionMatrixCell> Build(
        IReadOnlyList<(string Actual, string Predicted)> predictions,
        IReadOnlyList<string> intents,
        bool includeZeroCells)
    {
        ArgumentNullException.ThrowIfNull(predictions);
        ArgumentNullException.ThrowIfNull(intents);

        string[] normalizedIntents = intents
            .Where(intent => !string.IsNullOrWhiteSpace(intent))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(intent => intent, StringComparer.Ordinal)
            .ToArray();

        Dictionary<(string Actual, string Predicted), int> counts = new();
        foreach ((string actual, string predicted) in predictions)
        {
            if (string.IsNullOrWhiteSpace(actual) || string.IsNullOrWhiteSpace(predicted))
            {
                continue;
            }

            (string Actual, string Predicted) key = (actual, predicted);
            counts[key] = counts.TryGetValue(key, out int current) ? current + 1 : 1;
        }

        if (!includeZeroCells)
        {
            return counts
                .OrderBy(pair => pair.Key.Actual, StringComparer.Ordinal)
                .ThenBy(pair => pair.Key.Predicted, StringComparer.Ordinal)
                .Select(pair => new ConfusionMatrixCell
                {
                    ActualIntent = pair.Key.Actual,
                    PredictedIntent = pair.Key.Predicted,
                    Count = pair.Value
                })
                .ToArray();
        }

        List<ConfusionMatrixCell> cells = new();
        foreach (string actual in normalizedIntents)
        {
            foreach (string predicted in normalizedIntents)
            {
                counts.TryGetValue((actual, predicted), out int count);
                cells.Add(new ConfusionMatrixCell
                {
                    ActualIntent = actual,
                    PredictedIntent = predicted,
                    Count = count
                });
            }
        }

        return cells;
    }
}
