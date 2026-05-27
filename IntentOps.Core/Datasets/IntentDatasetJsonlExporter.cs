using System.Text.Json;
using System.Text.Encodings.Web;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Datasets;

public sealed class IntentDatasetJsonlExporter : IIntentDatasetExporter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public string Extension => ".jsonl";

    public async Task<string> ExportAsync(IntentDataset dataset, string targetDirectory, CancellationToken ct)
    {
        string path = Path.Combine(targetDirectory, $"{dataset.DatasetId}{Extension}");
        await ExportToFileAsync(dataset, path, ct);
        return path;
    }

    public async Task ExportToFileAsync(IntentDataset dataset, string filePath, CancellationToken ct)
    {
        IEnumerable<string> lines = dataset.Samples.Select(sample => JsonSerializer.Serialize(new
        {
            text = sample.Text,
            intent = sample.Intent
        }, JsonOptions));
        await AtomicFileWriter.WriteTextAsync(filePath, string.Join(Environment.NewLine, lines), ct);
    }
}
