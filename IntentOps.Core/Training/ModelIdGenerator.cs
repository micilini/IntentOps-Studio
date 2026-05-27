using System.Globalization;

namespace IntentOps.Core.Training;

public sealed class ModelIdGenerator
{
    private const string VersionSeparator = "-v";

    public string CreateSafeFamilyId(string? requestedName, string fallbackPrefix)
    {
        string source = string.IsNullOrWhiteSpace(requestedName) ? fallbackPrefix : requestedName.Trim();
        HashSet<char> invalid = Path.GetInvalidFileNameChars().ToHashSet();
        List<char> chars = new();
        bool previousWasSeparator = false;

        foreach (char raw in source.ToLowerInvariant())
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
        return string.IsNullOrWhiteSpace(result) ? fallbackPrefix : result;
    }

    public string Generate(string modelsDirectory, string prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new ArgumentException("Model id prefix is required.", nameof(prefix));
        }

        Directory.CreateDirectory(modelsDirectory);
        int next = Directory.EnumerateFiles(modelsDirectory, $"{prefix}{VersionSeparator}*.*")
            .Select(path => Path.GetFileNameWithoutExtension(path))
            .Select(name => ParseVersion(name, prefix))
            .DefaultIfEmpty(0)
            .Max() + 1;
        return $"{prefix}{VersionSeparator}{next.ToString(CultureInfo.InvariantCulture)}";
    }

    private static int ParseVersion(string? fileNameWithoutExtension, string prefix)
    {
        if (fileNameWithoutExtension is null)
        {
            return 0;
        }

        string marker = $"{prefix}{VersionSeparator}";
        int index = fileNameWithoutExtension.IndexOf(marker, StringComparison.Ordinal);
        if (index < 0)
        {
            return 0;
        }

        string version = fileNameWithoutExtension[(index + marker.Length)..];
        if (version.EndsWith(".manifest", StringComparison.Ordinal))
        {
            version = version[..^".manifest".Length];
        }

        return int.TryParse(version, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : 0;
    }
}
