using System.Globalization;
using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Persistence;

public sealed class ProjectDashboardRepository
{
    private readonly IAppPathProvider paths;
    private readonly ProjectDatabaseFactory databaseFactory;

    public ProjectDashboardRepository(IAppPathProvider paths, ProjectDatabaseFactory databaseFactory)
    {
        this.paths = paths;
        this.databaseFactory = databaseFactory;
    }

    public async Task<ProjectDashboardSnapshot> GetSnapshotAsync(string projectId, CancellationToken ct)
    {
        SqliteProjectDatabase database = databaseFactory.Create(projectId);
        await database.EnsureCreatedAsync(ct);
        await using SqliteConnection connection = database.OpenConnection();

        string modelsDirectory = paths.GetProjectModelsDirectory(projectId);
        IReadOnlyList<string> activeModelIds = GetActiveModelIds(modelsDirectory);
        bool hasModel = activeModelIds.Count > 0;
        bool hasEvaluation = hasModel && await CountEvaluationsForModelsAsync(connection, activeModelIds, ct) > 0;

        return new ProjectDashboardSnapshot
        {
            ImportCount = await CountAsync(connection, "SELECT COUNT(*) FROM imports;", ct),
            ConversationCount = await CountAsync(connection, "SELECT COUNT(*) FROM conversations;", ct),
            MessageCount = await CountAsync(connection, "SELECT COUNT(*) FROM messages;", ct),
            CustomerMessageCount = await CountAsync(connection, "SELECT COUNT(*) FROM messages WHERE sender = 'customer';", ct),
            UsefulMessageCount = await CountAsync(connection, "SELECT COUNT(*) FROM messages WHERE is_useful = 1;", ct),
            SampleCount = await CountAsync(connection, "SELECT COUNT(*) FROM samples;", ct),
            ReviewedSampleCount = await CountAsync(connection, "SELECT COUNT(*) FROM samples WHERE reviewed_by_human = 1 AND review_action IN ('confirmed','corrected');", ct),
            UnreviewedSampleCount = await CountAsync(connection, "SELECT COUNT(*) FROM samples WHERE reviewed_by_human = 0;", ct),
            DatasetSampleCount = await CountDatasetSamplesAsync(connection, ct),
            LatestAccuracy = hasEvaluation ? await ReadLatestEvaluationMetricForModelsAsync(connection, activeModelIds, "accuracy", ct) : null,
            LatestMacroF1 = hasEvaluation ? await ReadLatestEvaluationMetricForModelsAsync(connection, activeModelIds, "macro_f1", ct) : null,
            LatestMicroF1 = hasEvaluation ? await ReadLatestEvaluationMetricForModelsAsync(connection, activeModelIds, "micro_f1", ct) : null,
            LatestLogLoss = hasEvaluation ? await ReadLatestEvaluationMetricForModelsAsync(connection, activeModelIds, "log_loss", ct) : null,
            HasBusinessProfile = File.Exists(paths.GetProjectBusinessProfilePath(projectId)),
            HasDataset = HasAnyFile(paths.GetProjectDatasetsDirectory(projectId), "*.json") || HasAnyFile(paths.GetProjectDatasetsDirectory(projectId), "*.jsonl"),
            HasModel = hasModel,
            HasEvaluation = hasEvaluation,
            HasRecommendations = hasModel && HasAnyFile(paths.GetProjectRecommendationsDirectory(projectId), "*.json"),
            HasReports = HasAnyFile(paths.GetProjectReportsDirectory(projectId), "*.html")
        };
    }

    private static async Task<int> CountAsync(SqliteConnection connection, string sql, CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        object? result = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    private static async Task<int> CountDatasetSamplesAsync(SqliteConnection connection, CancellationToken ct)
    {
        return await CountAsync(connection, "SELECT COUNT(*) FROM samples WHERE reviewed_by_human = 1 AND review_action IN ('confirmed','corrected');", ct);
    }

    private static IReadOnlyList<string> GetActiveModelIds(string modelsDirectory)
    {
        if (!Directory.Exists(modelsDirectory))
        {
            return Array.Empty<string>();
        }

        List<string> modelIds = new();
        foreach (string manifestPath in Directory.EnumerateFiles(modelsDirectory, "*.manifest.json"))
        {
            ModelManifest? manifest = TryLoadModelManifest(manifestPath);
            if (manifest is null || string.IsNullOrWhiteSpace(manifest.ModelId))
            {
                continue;
            }

            string modelPath = Path.Combine(modelsDirectory, $"{manifest.ModelId}.zip");
            if (!File.Exists(modelPath))
            {
                continue;
            }

            modelIds.Add(manifest.ModelId);
        }

        return modelIds;
    }

    private static ModelManifest? TryLoadModelManifest(string manifestPath)
    {
        try
        {
            string json = File.ReadAllText(manifestPath);
            return JsonSerializer.Deserialize<ModelManifest>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch
        {
            return null;
        }
    }

    private static async Task<int> CountEvaluationsForModelsAsync(SqliteConnection connection, IReadOnlyList<string> modelIds, CancellationToken ct)
    {
        if (modelIds.Count == 0)
        {
            return 0;
        }

        await using SqliteCommand command = connection.CreateCommand();
        AddModelIdFilter(command, modelIds, "SELECT COUNT(*) FROM evaluations WHERE model_id IN ({0});");
        object? result = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    private static async Task<double?> ReadLatestEvaluationMetricForModelsAsync(
        SqliteConnection connection,
        IReadOnlyList<string> modelIds,
        string column,
        CancellationToken ct)
    {
        if (modelIds.Count == 0)
        {
            return null;
        }

        string safeColumn = column switch
        {
            "accuracy" => "accuracy",
            "macro_f1" => "macro_f1",
            "micro_f1" => "micro_f1",
            "log_loss" => "log_loss",
            _ => throw new ArgumentOutOfRangeException(nameof(column), column, "Unsupported evaluation metric column.")
        };

        await using SqliteCommand command = connection.CreateCommand();
        AddModelIdFilter(
            command,
            modelIds,
            $"SELECT {safeColumn} FROM evaluations WHERE model_id IN ({{0}}) ORDER BY created_at DESC LIMIT 1;");

        object? result = await command.ExecuteScalarAsync(ct);
        if (result is null || result == DBNull.Value)
        {
            return null;
        }

        double value = result switch
        {
            double numericValue => numericValue,
            float numericValue => numericValue,
            decimal numericValue => (double)numericValue,
            int numericValue => numericValue,
            long numericValue => numericValue,
            _ => double.Parse(Convert.ToString(result, CultureInfo.InvariantCulture) ?? string.Empty, CultureInfo.InvariantCulture)
        };

        return double.IsNaN(value) || double.IsInfinity(value) ? null : value;
    }

    private static void AddModelIdFilter(SqliteCommand command, IReadOnlyList<string> modelIds, string sqlFormat)
    {
        string[] parameterNames = modelIds
            .Select((_, index) => $"$modelId{index.ToString(CultureInfo.InvariantCulture)}")
            .ToArray();

        command.CommandText = string.Format(CultureInfo.InvariantCulture, sqlFormat, string.Join(", ", parameterNames));

        for (int index = 0; index < modelIds.Count; index++)
        {
            command.Parameters.AddWithValue(parameterNames[index], modelIds[index]);
        }
    }

    private static bool HasAnyFile(string directoryPath, string searchPattern)
    {
        return Directory.Exists(directoryPath) && Directory.EnumerateFiles(directoryPath, searchPattern).Any();
    }
}
