using IntentOps.Contracts.Schemas;

namespace IntentOps.Contracts.Models;

public sealed class ProjectBackupManifest
{
    public required string Format { get; init; } = SchemaFormats.ProjectBackup;
    public required string Version { get; init; } = SchemaFormats.ProjectBackupVersion;
    public required string ProjectId { get; init; }
    public required string ProjectName { get; init; }
    public string? Description { get; init; }
    public string? Language { get; init; }
    public string? Industry { get; init; }
    public DateTimeOffset ExportedAt { get; init; } = DateTimeOffset.UtcNow;
    public string ProjectRootEntry { get; init; } = "project";
    public string ProjectFileEntry { get; init; } = "project/project.json";
}
