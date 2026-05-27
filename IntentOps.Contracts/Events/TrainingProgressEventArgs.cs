namespace IntentOps.Contracts.Events;

public sealed class TrainingProgressEventArgs : EventArgs
{
    public required int ProgressPercent { get; init; }
    public required string Stage { get; init; }
    public required string Message { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}
