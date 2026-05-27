using System.Text;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Datasets;

public sealed class IntentDatasetCsvExporter : IIntentDatasetExporter
{
    public string Extension => ".csv";

    public async Task<string> ExportAsync(IntentDataset dataset, string targetDirectory, CancellationToken ct)
    {
        string path = Path.Combine(targetDirectory, $"{dataset.DatasetId}{Extension}");
        await ExportToFileAsync(dataset, path, ct);
        return path;
    }

    public async Task ExportToFileAsync(IntentDataset dataset, string filePath, CancellationToken ct)
    {
        StringBuilder builder = new();
        builder.AppendLine("text,intent");
        foreach (IntentDatasetSample sample in dataset.Samples)
        {
            builder.Append(Escape(sample.Text));
            builder.Append(',');
            builder.Append(Escape(sample.Intent));
            builder.AppendLine();
        }

        await AtomicFileWriter.WriteTextAsync(filePath, builder.ToString(), ct);
    }

    private static string Escape(string value)
    {
        bool mustQuote = value.Contains(',', StringComparison.Ordinal) || value.Contains('"', StringComparison.Ordinal) || value.Contains('\n', StringComparison.Ordinal) || value.Contains('\r', StringComparison.Ordinal);
        string escaped = value.Replace("\"", "\"\"", StringComparison.Ordinal);
        return mustQuote ? $"\"{escaped}\"" : escaped;
    }
}
