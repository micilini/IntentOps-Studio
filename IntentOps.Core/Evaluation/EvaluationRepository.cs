using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Evaluation;

public sealed class EvaluationRepository
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IAppPathProvider paths;
    private readonly EvaluationIdGenerator idGenerator;
    private readonly ProjectDatabaseFactory databaseFactory;

    public EvaluationRepository(IAppPathProvider paths, EvaluationIdGenerator idGenerator, ProjectDatabaseFactory databaseFactory)
    {
        this.paths = paths;
        this.idGenerator = idGenerator;
        this.databaseFactory = databaseFactory;
    }

    public async Task<EvaluationMetrics> SaveAsync(string projectId, string modelId, EvaluationMetrics metrics, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        ValidateModelId(modelId);
        ArgumentNullException.ThrowIfNull(metrics);

        DateTimeOffset createdAt = DateTimeOffset.UtcNow;
        await using SqliteConnection connection = OpenConnection(projectId);
        string evaluationId = await GenerateUniqueIdAsync(connection, createdAt, ct);
        EvaluationMetrics normalized = WithPersistenceFields(metrics, evaluationId, modelId, createdAt);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO evaluations
                (id, model_id, created_at, accuracy, macro_f1, micro_f1, log_loss, confusion_matrix_json, per_intent_metrics_json)
            VALUES
                ($id, $modelId, $createdAt, $accuracy, $macroF1, $microF1, $logLoss, $confusionMatrixJson, $perIntentMetricsJson);
            """;
        command.Parameters.AddWithValue("$id", normalized.EvaluationId);
        command.Parameters.AddWithValue("$modelId", normalized.ModelId);
        command.Parameters.AddWithValue("$createdAt", normalized.CreatedAt!.Value.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$accuracy", normalized.Accuracy);
        command.Parameters.AddWithValue("$macroF1", normalized.MacroF1);
        command.Parameters.AddWithValue("$microF1", normalized.MicroF1);
        command.Parameters.AddWithValue("$logLoss", normalized.LogLoss);
        command.Parameters.AddWithValue("$confusionMatrixJson", JsonSerializer.Serialize(normalized.ConfusionMatrix, JsonOptions));
        command.Parameters.AddWithValue("$perIntentMetricsJson", JsonSerializer.Serialize(normalized.PerIntentMetrics, JsonOptions));
        await command.ExecuteNonQueryAsync(ct);
        return normalized;
    }

    public async Task<EvaluationMetrics?> LoadLatestAsync(string projectId, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, model_id, created_at, accuracy, macro_f1, micro_f1, log_loss, confusion_matrix_json, per_intent_metrics_json
            FROM evaluations
            ORDER BY created_at DESC, id DESC
            LIMIT 1;
            """;
        return await ReadSingleAsync(command, ct);
    }

    public async Task<EvaluationMetrics?> LoadByModelIdAsync(string projectId, string modelId, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        ValidateModelId(modelId);
        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT id, model_id, created_at, accuracy, macro_f1, micro_f1, log_loss, confusion_matrix_json, per_intent_metrics_json
            FROM evaluations
            WHERE model_id = $modelId
            ORDER BY created_at DESC, id DESC
            LIMIT 1;
            """;
        command.Parameters.AddWithValue("$modelId", modelId);
        return await ReadSingleAsync(command, ct);
    }

    public async Task<int> CountAsync(string projectId, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM evaluations;";
        object? result = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    private SqliteConnection OpenConnection(string projectId)
    {
        SqliteProjectDatabase database = databaseFactory.Create(projectId);
        return database.OpenConnection();
    }

    private async Task<string> GenerateUniqueIdAsync(SqliteConnection connection, DateTimeOffset createdAt, CancellationToken ct)
    {
        string baseId = idGenerator.Generate(createdAt);
        string id = baseId;
        int suffix = 2;
        while (await ExistsAsync(connection, id, ct))
        {
            id = $"{baseId}_{suffix.ToString("000", CultureInfo.InvariantCulture)}";
            suffix++;
        }

        return id;
    }

    private static async Task<bool> ExistsAsync(SqliteConnection connection, string id, CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM evaluations WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        object? result = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture) > 0;
    }

    private static async Task<EvaluationMetrics?> ReadSingleAsync(SqliteCommand command, CancellationToken ct)
    {
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(ct);
        return await reader.ReadAsync(ct) ? ReadMetrics(reader) : null;
    }

    private static EvaluationMetrics ReadMetrics(SqliteDataReader reader)
    {
        string createdAtText = reader.GetString(2);
        DateTimeOffset createdAt = DateTimeOffset.TryParse(createdAtText, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsed)
            ? parsed
            : DateTimeOffset.MinValue;

        return new EvaluationMetrics
        {
            EvaluationId = reader.GetString(0),
            ModelId = reader.GetString(1),
            CreatedAt = createdAt,
            Accuracy = Sanitize(reader.GetDouble(3)),
            MacroF1 = Sanitize(reader.GetDouble(4)),
            MicroF1 = Sanitize(reader.GetDouble(5)),
            LogLoss = Sanitize(reader.GetDouble(6)),
            ConfusionMatrix = DeserializeList<ConfusionMatrixCell>(reader.IsDBNull(7) ? null : reader.GetString(7)),
            PerIntentMetrics = DeserializeList<PerIntentMetric>(reader.IsDBNull(8) ? null : reader.GetString(8))
        };
    }

    private static EvaluationMetrics WithPersistenceFields(EvaluationMetrics metrics, string evaluationId, string modelId, DateTimeOffset createdAt)
    {
        return new EvaluationMetrics
        {
            EvaluationId = evaluationId,
            ModelId = modelId,
            CreatedAt = createdAt,
            Accuracy = Sanitize(metrics.Accuracy),
            MacroF1 = Sanitize(metrics.MacroF1),
            MicroF1 = Sanitize(metrics.MicroF1),
            LogLoss = Sanitize(metrics.LogLoss),
            PerIntentMetrics = metrics.PerIntentMetrics.Select(metric => new PerIntentMetric
            {
                Intent = metric.Intent,
                Precision = Sanitize(metric.Precision),
                Recall = Sanitize(metric.Recall),
                F1 = Sanitize(metric.F1),
                Support = metric.Support,
                IsLowData = metric.IsLowData,
                Status = metric.Status
            }).ToArray(),
            ConfusionMatrix = metrics.ConfusionMatrix.ToArray()
        };
    }

    private static IReadOnlyList<T> DeserializeList<T>(string? json)
    {
        return string.IsNullOrWhiteSpace(json)
            ? Array.Empty<T>()
            : JsonSerializer.Deserialize<IReadOnlyList<T>>(json, JsonOptions) ?? Array.Empty<T>();
    }

    private static double Sanitize(double value)
    {
        return double.IsNaN(value) || double.IsInfinity(value) ? 0d : value;
    }

    private static void ValidateProjectId(string projectId)
    {
        if (string.IsNullOrWhiteSpace(projectId))
        {
            throw new ArgumentException("Project id is required.", nameof(projectId));
        }
    }

    private static void ValidateModelId(string modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId))
        {
            throw new ArgumentException("Model id is required.", nameof(modelId));
        }
    }
}
