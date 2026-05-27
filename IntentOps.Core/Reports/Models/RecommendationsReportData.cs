using IntentOps.Contracts.Models;

namespace IntentOps.Core.Reports.Models;

public sealed class RecommendationsReportData
{
    public required string ProjectId { get; init; }
    public required string ProjectName { get; init; }
    public RecommendationsReport? Recommendations { get; init; }
    public GapsReport? Gaps { get; init; }
}
