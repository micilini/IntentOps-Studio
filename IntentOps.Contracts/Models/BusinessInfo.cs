namespace IntentOps.Contracts.Models;

public sealed class BusinessInfo
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Industry { get; init; }
    public required string Language { get; init; }
    public string? Description { get; init; }
}
