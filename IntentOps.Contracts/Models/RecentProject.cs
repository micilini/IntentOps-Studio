namespace IntentOps.Contracts.Models;

public sealed class RecentProject
{
    public required string ProjectId { get; init; }
    public required string Name { get; init; }
    public required string Path { get; init; }
    public required string LastOpenedAt { get; set; }
    public string? Industry { get; init; }
    public string? Language { get; init; }
}
