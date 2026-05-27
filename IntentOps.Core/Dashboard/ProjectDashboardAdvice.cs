namespace IntentOps.Core.Dashboard;

public sealed class ProjectDashboardAdvice
{
    public required string NextActionKey { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required string ActionLabel { get; init; }
}
