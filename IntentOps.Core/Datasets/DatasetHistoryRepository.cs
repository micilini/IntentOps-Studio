using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Datasets;

public sealed class DatasetHistoryRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IAppPathProvider paths;

    public DatasetHistoryRepository(IAppPathProvider paths)
    {
        this.paths = paths;
    }

    public async Task<IReadOnlyList<DatasetHistoryItem>> LoadHistoryAsync(string projectId, CancellationToken ct)
    {
        string directory = paths.GetProjectDatasetsDirectory(projectId);
        if (!Directory.Exists(directory))
        {
            return Array.Empty<DatasetHistoryItem>();
        }

        List<DatasetHistoryItem> items = new();
        foreach (string filePath in Directory.EnumerateFiles(directory, "*.json"))
        {
            IntentDataset? dataset = await TryLoadAsync(filePath, ct);
            if (dataset is null)
            {
                continue;
            }

            FileInfo info = new(filePath);
            DateTimeOffset createdAt = dataset.CreatedAt == default
                ? new DateTimeOffset(info.LastWriteTimeUtc, TimeSpan.Zero)
                : dataset.CreatedAt;

            items.Add(new DatasetHistoryItem
            {
                DatasetId = dataset.DatasetId,
                DisplayName = string.IsNullOrWhiteSpace(dataset.DisplayName) ? dataset.DatasetId : dataset.DisplayName,
                FilePath = filePath,
                CreatedAt = createdAt,
                SampleCount = dataset.Samples.Count,
                IntentCount = dataset.Samples.Select(sample => sample.Intent).Distinct(StringComparer.Ordinal).Count(),
                Language = dataset.Language
            });
        }

        return items
            .OrderByDescending(item => item.CreatedAt)
            .ThenBy(item => item.DatasetId, StringComparer.Ordinal)
            .ToArray();
    }

    public async Task<IntentDataset?> LoadDatasetAsync(string filePath, CancellationToken ct)
    {
        return await TryLoadAsync(filePath, ct);
    }

    public Task DeleteDatasetAsync(DatasetHistoryItem item, CancellationToken ct)
    {
        string directory = Path.GetDirectoryName(item.FilePath) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
        {
            return Task.CompletedTask;
        }

        foreach (string filePath in Directory.EnumerateFiles(directory, $"{item.DatasetId}.*"))
        {
            ct.ThrowIfCancellationRequested();
            File.Delete(filePath);
        }

        return Task.CompletedTask;
    }

    private static async Task<IntentDataset?> TryLoadAsync(string filePath, CancellationToken ct)
    {
        try
        {
            string json = await File.ReadAllTextAsync(filePath, ct);
            return JsonSerializer.Deserialize<IntentDataset>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }
}
