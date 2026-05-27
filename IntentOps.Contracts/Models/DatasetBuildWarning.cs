namespace IntentOps.Contracts.Models;

public sealed class DatasetBuildWarning
{
    public required string Code { get; init; }
    public required string Message { get; init; }
    public string? IntentId { get; init; }
}
