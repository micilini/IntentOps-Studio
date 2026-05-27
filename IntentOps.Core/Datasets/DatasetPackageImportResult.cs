using IntentOps.Contracts.Models;

namespace IntentOps.Core.Datasets;

public sealed class DatasetPackageImportResult
{
    public required IntentDataset Dataset { get; init; }
    public required string JsonPath { get; init; }
    public required string JsonlPath { get; init; }
    public required string CsvPath { get; init; }
    public bool WasRenamed { get; init; }
    public string? OriginalDatasetId { get; init; }
}
