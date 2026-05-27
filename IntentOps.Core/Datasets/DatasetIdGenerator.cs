using System.Globalization;
using IntentOps.Contracts.Abstractions;

namespace IntentOps.Core.Datasets;

public sealed class DatasetIdGenerator
{
    private const int SequenceWidth = 3;

    private readonly IAppPathProvider paths;

    public DatasetIdGenerator(IAppPathProvider paths)
    {
        this.paths = paths;
    }

    public string Generate(string projectId, string? requestedName = null)
    {
        string directory = paths.GetProjectDatasetsDirectory(projectId);
        Directory.CreateDirectory(directory);

        string? safeName = CreateSafeName(requestedName);
        return string.IsNullOrWhiteSpace(safeName)
            ? GenerateAutomatic(directory)
            : GenerateFromRequestedName(directory, safeName);
    }

    public string GenerateFromBaseName(string directory, string requestedName)
    {
        Directory.CreateDirectory(directory);

        string? safeName = CreateSafeName(requestedName);
        return string.IsNullOrWhiteSpace(safeName)
            ? GenerateAutomatic(directory)
            : GenerateFromRequestedName(directory, safeName);
    }

    private static string GenerateAutomatic(string directory)
    {
        string prefix = $"dataset_{DateTimeOffset.UtcNow:yyyy_MM_dd}_";
        int next = Directory.EnumerateFiles(directory, $"{prefix}*.*")
            .Select(file => Path.GetFileNameWithoutExtension(file))
            .Select(name => TryParseSequence(name, prefix))
            .DefaultIfEmpty(0)
            .Max() + 1;
        return $"{prefix}{next.ToString($"D{SequenceWidth}", CultureInfo.InvariantCulture)}";
    }

    private static string GenerateFromRequestedName(string directory, string safeName)
    {
        if (!DatasetFileExists(directory, safeName))
        {
            return safeName;
        }

        int next = 1;
        while (DatasetFileExists(directory, $"{safeName}_{next.ToString($"D{SequenceWidth}", CultureInfo.InvariantCulture)}"))
        {
            next++;
        }

        return $"{safeName}_{next.ToString($"D{SequenceWidth}", CultureInfo.InvariantCulture)}";
    }

    private static bool DatasetFileExists(string directory, string datasetId)
    {
        return Directory.EnumerateFiles(directory, $"{datasetId}.*").Any();
    }

    private static string? CreateSafeName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        HashSet<char> invalid = Path.GetInvalidFileNameChars().ToHashSet();
        List<char> chars = new();
        bool previousWasSeparator = false;

        foreach (char raw in value.Trim().ToLowerInvariant())
        {
            char current = invalid.Contains(raw) ? '_' : raw;
            if (char.IsWhiteSpace(current) || current == '-' || current == '.')
            {
                current = '_';
            }

            if (!char.IsLetterOrDigit(current) && current != '_')
            {
                continue;
            }

            if (current == '_')
            {
                if (previousWasSeparator)
                {
                    continue;
                }

                previousWasSeparator = true;
            }
            else
            {
                previousWasSeparator = false;
            }

            chars.Add(current);
        }

        string result = new string(chars.ToArray()).Trim('_');
        return string.IsNullOrWhiteSpace(result) ? null : result;
    }

    private static int TryParseSequence(string? value, string prefix)
    {
        if (value is null || !value.StartsWith(prefix, StringComparison.Ordinal))
        {
            return 0;
        }

        string suffix = value[prefix.Length..];
        return int.TryParse(suffix, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : 0;
    }
}
