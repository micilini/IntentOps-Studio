using IntentOps.Contracts.Enums;

namespace IntentOps.Contracts.Models;

public sealed class RoutingRule
{
    public required string Intent { get; init; }
    public required RoutingPriority Priority { get; init; }
    public required string RecommendedAction { get; init; }
}
