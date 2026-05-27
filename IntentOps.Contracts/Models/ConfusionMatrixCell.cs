namespace IntentOps.Contracts.Models;

public sealed class ConfusionMatrixCell
{
    public required string ActualIntent { get; init; }
    public required string PredictedIntent { get; init; }
    public int Count { get; init; }
    public bool IsCorrect => string.Equals(ActualIntent, PredictedIntent, StringComparison.Ordinal);
}
