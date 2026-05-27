namespace IntentOps.Core.Datasets;

public sealed class IntentDatasetExportPaths
{
    public required string JsonPath { get; init; }
    public required string JsonlPath { get; init; }
    public required string CsvPath { get; init; }
}
