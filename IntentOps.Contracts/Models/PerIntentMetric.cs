namespace IntentOps.Contracts.Models;

public sealed class PerIntentMetric
{
    public required string Intent { get; init; }
    public double Precision { get; init; }
    public double Recall { get; init; }
    public double F1 { get; init; }
    public int Support { get; init; }
    public bool IsLowData { get; init; }
    public string? Status { get; init; }
}
