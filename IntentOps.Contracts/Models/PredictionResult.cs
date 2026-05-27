namespace IntentOps.Contracts.Models;

public sealed class PredictionResult
{
    public required string Text { get; init; }
    public required string PredictedIntent { get; init; }
    public double Confidence { get; init; }
}
