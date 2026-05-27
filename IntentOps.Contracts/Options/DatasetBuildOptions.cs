namespace IntentOps.Contracts.Options;

public sealed class DatasetBuildOptions
{
    public string? DatasetName { get; init; }
    public int MinExamplesPerIntent { get; init; } = 5;
    public bool DropIntentsBelowMinimum { get; init; }
    public bool BalanceClasses { get; init; }
    public int? MaxSamplesPerIntent { get; init; }
    public string? Notes { get; init; }
}
