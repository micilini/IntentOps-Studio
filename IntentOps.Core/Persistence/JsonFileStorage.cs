using System.Text.Json;

namespace IntentOps.Core.Persistence;

internal static class JsonFileStorage
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static async Task<T> LoadOrDefaultAsync<T>(
        string filePath,
        Func<T> fallbackFactory,
        CancellationToken ct)
    {
        if (!File.Exists(filePath))
        {
            return fallbackFactory();
        }

        try
        {
            await using FileStream stream = File.OpenRead(filePath);
            T? value = await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, ct);
            return value is null ? fallbackFactory() : value;
        }
        catch (JsonException)
        {
            return fallbackFactory();
        }
        catch (IOException)
        {
            return fallbackFactory();
        }
        catch (NotSupportedException)
        {
            return fallbackFactory();
        }
    }

    public static async Task SaveAsync<T>(
        string filePath,
        T value,
        CancellationToken ct)
    {
        string? directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = $"{filePath}.tmp";

        try
        {
            await using (FileStream stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, value, JsonOptions, ct);
            }

            File.Move(tempPath, filePath, true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }
}
