namespace IntentOps.App.Services;

public sealed class ProjectUnlockResult
{
    public bool IsUnlocked { get; init; }
    public bool WasCanceled { get; init; }
    public string? ErrorMessage { get; init; }

    public static ProjectUnlockResult Success()
    {
        return new ProjectUnlockResult { IsUnlocked = true };
    }

    public static ProjectUnlockResult Canceled()
    {
        return new ProjectUnlockResult { WasCanceled = true };
    }

    public static ProjectUnlockResult Failure(string message)
    {
        return new ProjectUnlockResult { ErrorMessage = message };
    }
}
