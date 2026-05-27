namespace IntentOps.Contracts.Models;

public sealed class ProjectMetadata
{
    public required string Id { get; init; }
    public required string Name { get; set; }
    public required string CreatedAt { get; init; }
    public required string LastOpenedAt { get; set; }
    public string? Description { get; set; }
    public string? Language { get; set; }
    public string? Industry { get; set; }
    public ProjectSecurityMetadata? Security { get; set; }
}
