using System.Text.Json;
using System.Text.Encodings.Web;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Datasets;

public sealed class IntentDatasetJsonExporter : IIntentDatasetExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string Extension => ".json";

    public async Task<string> ExportAsync(IntentDataset dataset, string targetDirectory, CancellationToken ct)
    {
        string path = Path.Combine(targetDirectory, $"{dataset.DatasetId}{Extension}");
        await ExportToFileAsync(dataset, path, ct);
        return path;
    }

    public async Task ExportToFileAsync(IntentDataset dataset, string filePath, CancellationToken ct)
    {
        await AtomicFileWriter.WriteTextAsync(filePath, JsonSerializer.Serialize(dataset, JsonOptions), ct);
    }
}
