using IntentOps.Contracts.Models;

namespace IntentOps.Core.Reports.Models;

public sealed class DatasetReportData
{
    public required string ProjectId { get; init; }
    public required string ProjectName { get; init; }
    public string? DatasetFilePath { get; init; }
    public IntentDataset? Dataset { get; init; }
    public IReadOnlyDictionary<string, int> SamplesPerIntent { get; init; } = new Dictionary<string, int>();
    public IReadOnlyList<string> Warnings { get; init; } = Array.Empty<string>();
}
