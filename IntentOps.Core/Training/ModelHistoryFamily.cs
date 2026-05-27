namespace IntentOps.Core.Training;

public sealed class ModelHistoryFamily
{
    public required string ModelFamilyId { get; init; }
    public required string ModelFamilyName { get; init; }
    public IReadOnlyList<ModelHistoryRun> Runs { get; init; } = Array.Empty<ModelHistoryRun>();
}
