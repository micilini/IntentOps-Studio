namespace IntentOps.Core.Persistence;

public sealed class ProjectDashboardSnapshot
{
    public int ImportCount { get; init; }
    public int ConversationCount { get; init; }
    public int MessageCount { get; init; }
    public int CustomerMessageCount { get; init; }
    public int UsefulMessageCount { get; init; }
    public int SampleCount { get; init; }
    public int ReviewedSampleCount { get; init; }
    public int UnreviewedSampleCount { get; init; }
    public int DatasetSampleCount { get; init; }
    public double? LatestAccuracy { get; init; }
    public double? LatestMacroF1 { get; init; }
    public double? LatestMicroF1 { get; init; }
    public double? LatestLogLoss { get; init; }
    public bool HasBusinessProfile { get; init; }
    public bool HasDataset { get; init; }
    public bool HasModel { get; init; }
    public bool HasEvaluation { get; init; }
    public bool HasRecommendations { get; init; }
    public bool HasReports { get; init; }
}
