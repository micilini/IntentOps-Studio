namespace IntentOps.Core.Persistence;

public sealed class ProjectBackupExportResult
{
    public required string BackupPath { get; init; }
    public required string ProjectId { get; init; }
    public required string ProjectName { get; init; }
}
