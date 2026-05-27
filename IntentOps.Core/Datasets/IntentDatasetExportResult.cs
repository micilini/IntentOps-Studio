using IntentOps.Contracts.Models;

namespace IntentOps.Core.Datasets;

public sealed class IntentDatasetExportResult
{
    public required IntentDataset Dataset { get; init; }
    public required IntentDatasetExportPaths Paths { get; init; }
    public required DatasetBuildSummary Summary { get; init; }
}
