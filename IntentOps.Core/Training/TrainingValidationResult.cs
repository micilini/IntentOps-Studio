namespace IntentOps.Core.Training;

public sealed class TrainingValidationResult
{
    public bool CanTrain { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}
