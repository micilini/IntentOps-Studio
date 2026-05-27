using System.Globalization;
using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Evaluation;
using IntentOps.Core.Persistence;
using IntentOps.Core.Reports.Models;
using IntentOps.Core.Training;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Reports;

public sealed class ReportDataRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IAppPathProvider paths;
    private readonly ProjectRepository projectRepository;
    private readonly EvaluationRepository evaluationRepository;
    private readonly IRecommendationsEngine recommendationsEngine;
    private readonly ModelHistoryRepository modelHistoryRepository;
    private readonly ProjectDatabaseFactory databaseFactory;

    public ReportDataRepository(
        IAppPathProvider paths,
        ProjectRepository projectRepository,
        EvaluationRepository evaluationRepository,
        IRecommendationsEngine recommendationsEngine,
        ModelHistoryRepository modelHistoryRepository,
        ProjectDatabaseFactory databaseFactory)
    {
        this.paths = paths;
        this.projectRepository = projectRepository;
        this.evaluationRepository = evaluationRepository;
        this.recommendationsEngine = recommendationsEngine;
        this.modelHistoryRepository = modelHistoryRepository;
        this.databaseFactory = databaseFactory;
    }

    public async Task<ImportAnalysisReportData> LoadImportAnalysisAsync(string projectId, CancellationToken ct)
    {
        ProjectMetadata? project = await projectRepository.LoadAsync(projectId, ct);
        SqliteProjectDatabase database = databaseFactory.Create(projectId);
        await database.EnsureCreatedAsync(ct);
        await using SqliteConnection connection = database.OpenConnection();
        (int importCount, int conversationCount, int messageCount) = await ReadImportTotalsAsync(connection, ct);
        Dictionary<string, int> senderCounts = await ReadGroupedCountsAsync(connection, "SELECT sender, COUNT(*) FROM messages GROUP BY sender;", ct);
        Dictionary<string, int> usefulnessCounts = await ReadGroupedCountsAsync(connection, "SELECT CAST(is_useful AS TEXT), COUNT(*) FROM messages GROUP BY is_useful;", ct);
        Dictionary<string, int> topIntents = await ReadGroupedCountsAsync(connection, "SELECT COALESCE(confirmed_intent, suggested_intent, 'unknown'), COUNT(*) FROM samples GROUP BY 1 ORDER BY COUNT(*) DESC LIMIT 10;", ct);
        LatestImport latest = await ReadLatestImportAsync(connection, ct);

        return new ImportAnalysisReportData
        {
            ProjectId = projectId,
            ProjectName = project?.Name ?? projectId,
            LatestImportId = latest.Id,
            LatestSourcePath = latest.SourcePath,
            LatestSourceFormat = latest.SourceFormat,
            LatestImportedAt = latest.ImportedAt,
            ImportCount = importCount,
            ConversationCount = conversationCount,
            MessageCount = messageCount,
            CustomerMessageCount = senderCounts.GetValueOrDefault("customer"),
            BotMessageCount = senderCounts.GetValueOrDefault("bot"),
            AgentMessageCount = senderCounts.GetValueOrDefault("agent"),
            UsefulMessageCount = usefulnessCounts.GetValueOrDefault("1"),
            DiscardedMessageCount = usefulnessCounts.GetValueOrDefault("0"),
            TopIntents = topIntents,
            Warnings = importCount == 0 ? ["No imports found for this project."] : Array.Empty<string>()
        };
    }

    public async Task<DatasetReportData> LoadDatasetAsync(string projectId, CancellationToken ct)
    {
        ProjectMetadata? project = await projectRepository.LoadAsync(projectId, ct);
        string datasetsDirectory = paths.GetProjectDatasetsDirectory(projectId);
        string? latestDatasetPath = Directory.Exists(datasetsDirectory)
            ? Directory.EnumerateFiles(datasetsDirectory, "*.json").Select(path => new FileInfo(path)).OrderByDescending(file => file.LastWriteTimeUtc).FirstOrDefault()?.FullName
            : null;
        IntentDataset? dataset = null;
        if (latestDatasetPath is not null)
        {
            string json = await File.ReadAllTextAsync(latestDatasetPath, ct);
            dataset = JsonSerializer.Deserialize<IntentDataset>(json, JsonOptions);
        }

        Dictionary<string, int> samplesPerIntent = dataset?.Samples
            .GroupBy(sample => sample.Intent, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal) ?? new Dictionary<string, int>(StringComparer.Ordinal);
        List<string> warnings = new();
        if (dataset is null)
        {
            warnings.Add("No dataset file found.");
        }
        else if (samplesPerIntent.Count > 1)
        {
            int min = samplesPerIntent.Values.Min();
            int max = samplesPerIntent.Values.Max();
            if (min > 0 && max / (double)min >= 3d)
            {
                warnings.Add("Dataset classes are imbalanced.");
            }
        }

        return new DatasetReportData
        {
            ProjectId = projectId,
            ProjectName = project?.Name ?? projectId,
            DatasetFilePath = latestDatasetPath,
            Dataset = dataset,
            SamplesPerIntent = samplesPerIntent,
            Warnings = warnings
        };
    }

    public Task<EvaluationReportData> LoadEvaluationAsync(string projectId, CancellationToken ct)
    {
        return LoadEvaluationAsync(projectId, null, ct);
    }

    public async Task<EvaluationReportData> LoadEvaluationAsync(string projectId, string? modelId, CancellationToken ct)
    {
        ProjectMetadata? project = await projectRepository.LoadAsync(projectId, ct);
        EvaluationMetrics? metrics = string.IsNullOrWhiteSpace(modelId)
            ? await evaluationRepository.LoadLatestAsync(projectId, ct)
            : await evaluationRepository.LoadByModelIdAsync(projectId, modelId, ct);
        metrics ??= string.IsNullOrWhiteSpace(modelId) ? null : await LoadMetricsFromModelHistoryAsync(projectId, modelId, ct);
        return new EvaluationReportData
        {
            ProjectId = projectId,
            ProjectName = project?.Name ?? projectId,
            Metrics = metrics,
            WeakIntents = metrics?.PerIntentMetrics.Where(metric => metric.F1 < 0.70d || metric.IsLowData).Select(metric => metric.Intent).ToArray() ?? Array.Empty<string>()
        };
    }

    public Task<RecommendationsReportData> LoadRecommendationsAsync(string projectId, BusinessProfile profile, CancellationToken ct)
    {
        return LoadRecommendationsAsync(projectId, profile, null, ct);
    }

    public async Task<RecommendationsReportData> LoadRecommendationsAsync(string projectId, BusinessProfile profile, string? modelId, CancellationToken ct)
    {
        EvaluationMetrics? metrics = string.IsNullOrWhiteSpace(modelId)
            ? await evaluationRepository.LoadLatestAsync(projectId, ct)
            : await evaluationRepository.LoadByModelIdAsync(projectId, modelId, ct);
        metrics ??= string.IsNullOrWhiteSpace(modelId) ? null : await LoadMetricsFromModelHistoryAsync(projectId, modelId, ct);
        RecommendationsReport recommendations = await recommendationsEngine.GenerateAsync(projectId, profile, metrics, ct);
        GapsReport gaps = await recommendationsEngine.GenerateGapsAsync(projectId, profile, ct);
        return new RecommendationsReportData
        {
            ProjectId = projectId,
            ProjectName = profile.Business.Name,
            Recommendations = recommendations,
            Gaps = gaps
        };
    }

    private async Task<EvaluationMetrics?> LoadMetricsFromModelHistoryAsync(string projectId, string modelId, CancellationToken ct)
    {
        IReadOnlyList<ModelHistoryFamily> families = await modelHistoryRepository.LoadHistoryAsync(projectId, ct);
        return families
            .SelectMany(family => family.Runs)
            .FirstOrDefault(run => run.ModelId == modelId)
            ?.Metrics;
    }

    private static async Task<(int ImportCount, int ConversationCount, int MessageCount)> ReadImportTotalsAsync(SqliteConnection connection, CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*), COALESCE(SUM(conversation_count),0), COALESCE(SUM(message_count),0) FROM imports;";
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct)
            ? (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2))
            : (0, 0, 0);
    }

    private static async Task<Dictionary<string, int>> ReadGroupedCountsAsync(SqliteConnection connection, string sql, CancellationToken ct)
    {
        Dictionary<string, int> values = new(StringComparer.OrdinalIgnoreCase);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            values[reader.IsDBNull(0) ? "unknown" : reader.GetString(0)] = reader.GetInt32(1);
        }

        return values;
    }

    private static async Task<LatestImport> ReadLatestImportAsync(SqliteConnection connection, CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT id, source_path, source_format, imported_at FROM imports ORDER BY imported_at DESC, id DESC LIMIT 1;";
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return new LatestImport(null, null, null, null);
        }

        DateTimeOffset? importedAt = DateTimeOffset.TryParse(reader.GetString(3), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsed)
            ? parsed
            : null;
        return new LatestImport(reader.GetString(0), reader.GetString(1), reader.GetString(2), importedAt);
    }

    private sealed record LatestImport(string? Id, string? SourcePath, string? SourceFormat, DateTimeOffset? ImportedAt);
}
