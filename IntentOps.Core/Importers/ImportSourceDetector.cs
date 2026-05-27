using IntentOps.Contracts.Enums;

namespace IntentOps.Core.Importers;

public sealed class ImportSourceDetector
{
    public ImportSourceFormat Detect(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ImportValidationException("Import file path is required.");
        }

        if (!File.Exists(filePath))
        {
            throw new ImportValidationException("Import file does not exist.");
        }

        string extension = Path.GetExtension(filePath);
        if (string.Equals(extension, ".json", StringComparison.OrdinalIgnoreCase))
        {
            return ImportSourceFormat.Json;
        }

        if (string.Equals(extension, ".csv", StringComparison.OrdinalIgnoreCase))
        {
            return ImportSourceFormat.Csv;
        }

        string? firstContentLine = File.ReadLines(filePath).FirstOrDefault(line => !string.IsNullOrWhiteSpace(line));
        if (firstContentLine?.TrimStart().StartsWith("{", StringComparison.Ordinal) == true)
        {
            return ImportSourceFormat.Json;
        }

        string? header = firstContentLine?.Trim();
        if (header is not null
            && header.Contains("conversation_id", StringComparison.OrdinalIgnoreCase)
            && header.Contains("text", StringComparison.OrdinalIgnoreCase))
        {
            return ImportSourceFormat.Csv;
        }

        throw new ImportValidationException("Import source format could not be detected.");
    }
}
