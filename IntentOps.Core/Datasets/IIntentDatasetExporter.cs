using IntentOps.Contracts.Models;

namespace IntentOps.Core.Datasets;

public interface IIntentDatasetExporter
{
    string Extension { get; }

    Task<string> ExportAsync(IntentDataset dataset, string targetDirectory, CancellationToken ct);

    Task ExportToFileAsync(IntentDataset dataset, string filePath, CancellationToken ct);
}
