using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Training;

public sealed class ModelHistoryRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IAppPathProvider paths;

    public ModelHistoryRepository(IAppPathProvider paths)
    {
        this.paths = paths;
    }

    public async Task<IReadOnlyList<ModelHistoryFamily>> LoadHistoryAsync(string projectId, CancellationToken ct)
    {
        string directory = paths.GetProjectModelsDirectory(projectId);
        if (!Directory.Exists(directory))
        {
            return Array.Empty<ModelHistoryFamily>();
        }

        List<ModelHistoryRun> runs = new();
        foreach (string manifestPath in Directory.EnumerateFiles(directory, "*.manifest.json"))
        {
            ModelManifest? manifest = await TryLoadAsync(manifestPath, ct);
            if (manifest is null || string.IsNullOrWhiteSpace(manifest.ModelId))
            {
                continue;
            }

            string modelPath = Path.Combine(directory, $"{manifest.ModelId}.zip");
            if (!File.Exists(modelPath))
            {
                continue;
            }

            string familyId = string.IsNullOrWhiteSpace(manifest.ModelFamilyId)
                ? InferFamilyId(manifest.ModelId)
                : manifest.ModelFamilyId;
            string familyName = string.IsNullOrWhiteSpace(manifest.ModelFamilyName)
                ? familyId
                : manifest.ModelFamilyName;

            runs.Add(new ModelHistoryRun
            {
                ModelId = manifest.ModelId,
                ModelFamilyId = familyId,
                ModelFamilyName = familyName,
                ModelPath = modelPath,
                ManifestPath = manifestPath,
                DatasetId = manifest.DatasetId,
                DatasetDisplayName = string.IsNullOrWhiteSpace(manifest.DatasetDisplayName) ? manifest.DatasetId : manifest.DatasetDisplayName,
                CreatedAt = manifest.CreatedAt,
                Metrics = manifest.Metrics,
                Intents = manifest.Intents,
                Notes = manifest.Notes,
                Manifest = manifest
            });
        }

        return runs
            .GroupBy(run => run.ModelFamilyId, StringComparer.Ordinal)
            .Select(group =>
            {
                ModelHistoryRun latest = group.OrderByDescending(run => run.CreatedAt).First();
                return new ModelHistoryFamily
                {
                    ModelFamilyId = group.Key,
                    ModelFamilyName = latest.ModelFamilyName,
                    Runs = group
                        .OrderByDescending(run => run.CreatedAt)
                        .ThenBy(run => run.ModelId, StringComparer.Ordinal)
                        .ToArray()
                };
            })
            .OrderByDescending(family => family.Runs.Max(run => run.CreatedAt))
            .ThenBy(family => family.ModelFamilyName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public TrainingResult ToTrainingResult(ModelHistoryRun run)
    {
        return new TrainingResult
        {
            ModelId = run.ModelId,
            ModelPath = run.ModelPath,
            ManifestPath = run.ManifestPath,
            DatasetId = run.DatasetId,
            Manifest = run.Manifest,
            Metrics = run.Metrics,
            Warnings = Array.Empty<string>(),
            StartedAt = run.CreatedAt,
            FinishedAt = run.CreatedAt
        };
    }

    public Task DeleteRunAsync(ModelHistoryRun run, CancellationToken ct)
    {
        DeleteIfExists(run.ModelPath, ct);
        DeleteIfExists(run.ManifestPath, ct);
        return Task.CompletedTask;
    }

    public Task DeleteFamilyAsync(ModelHistoryFamily family, CancellationToken ct)
    {
        foreach (ModelHistoryRun run in family.Runs)
        {
            ct.ThrowIfCancellationRequested();
            DeleteIfExists(run.ModelPath, ct);
            DeleteIfExists(run.ManifestPath, ct);
        }

        return Task.CompletedTask;
    }

    private static async Task<ModelManifest?> TryLoadAsync(string manifestPath, CancellationToken ct)
    {
        try
        {
            string json = await File.ReadAllTextAsync(manifestPath, ct);
            return JsonSerializer.Deserialize<ModelManifest>(json, JsonOptions);
        }
        catch
        {
            return null;
        }
    }

    private static string InferFamilyId(string modelId)
    {
        const string marker = "-v";
        int index = modelId.LastIndexOf(marker, StringComparison.Ordinal);
        return index <= 0 ? modelId : modelId[..index];
    }

    private static void DeleteIfExists(string filePath, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
    }
}
