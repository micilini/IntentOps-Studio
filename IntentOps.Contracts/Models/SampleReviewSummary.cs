namespace IntentOps.Contracts.Models;

public sealed class SampleReviewSummary
{
    public int Total { get; init; }
    public int Unreviewed { get; init; }
    public int Confirmed { get; init; }
    public int Corrected { get; init; }
    public int Unknown { get; init; }
    public int Discarded { get; init; }
    public int Reviewed => Confirmed + Corrected + Unknown + Discarded;
}
