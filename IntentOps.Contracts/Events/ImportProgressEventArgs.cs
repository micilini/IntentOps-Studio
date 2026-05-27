using IntentOps.Contracts.Enums;

namespace IntentOps.Contracts.Events;

public sealed class ImportProgressEventArgs : EventArgs
{
    public required ImportStage Stage { get; init; }
    public required int ProgressPercent { get; init; }
    public required string Message { get; init; }
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;
}
