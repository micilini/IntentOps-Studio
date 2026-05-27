namespace IntentOps.Contracts.Models;

public sealed class BusinessProduct
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public string? Description { get; init; }
}
