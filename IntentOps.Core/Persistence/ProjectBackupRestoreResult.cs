using IntentOps.Contracts.Models;

namespace IntentOps.Core.Persistence;

public sealed class ProjectBackupRestoreResult
{
    public required ProjectMetadata Project { get; init; }
    public required string ProjectDirectory { get; init; }
    public bool WasRenamed { get; init; }
    public string? OriginalProjectId { get; init; }
}
