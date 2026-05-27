using System.Globalization;
using System.Text;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Detection;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Persistence;

public sealed class SampleRepository
{
    private const int DefaultLimit = 100;
    private const int ListTotalCountOrdinal = 11;
    private const int ConfirmSuggestedChunkSize = 500;
    private const string BaseFromSql = """
        FROM samples s
        INNER JOIN messages m ON m.id = s.message_id
        INNER JOIN conversations c ON c.id = m.conversation_id
        """;

    private readonly ProjectDatabaseFactory databaseFactory;

    public SampleRepository(ProjectDatabaseFactory databaseFactory)
    {
        this.databaseFactory = databaseFactory;
    }

    public async Task<SamplePage> ListAsync(string projectId, SampleFilter filter, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        int offset = Math.Max(0, filter.Offset);
        int limit = filter.Limit <= 0 ? DefaultLimit : filter.Limit;
        await using SqliteConnection connection = OpenConnection(projectId);
        QueryParts query = BuildFilterQuery(filter);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT
                s.id,
                s.message_id,
                m.conversation_id,
                s.text,
                s.suggested_intent,
                s.suggested_confidence,
                s.suggested_source,
                s.confirmed_intent,
                s.reviewed_by_human,
                s.review_action,
                s.reviewed_at,
                COUNT(*) OVER() AS total_count
            {BaseFromSql}
            {query.WhereClause}
            ORDER BY s.reviewed_by_human ASC, s.suggested_confidence DESC, s.id ASC
            LIMIT $limit OFFSET $offset;
            """;
        AddParameters(command, query.Parameters);
        command.Parameters.AddWithValue("$limit", limit);
        command.Parameters.AddWithValue("$offset", offset);

        List<SampleRecord> items = new();
        int total = 0;
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            items.Add(ReadSample(reader));
            total = reader.GetInt32(ListTotalCountOrdinal);
        }

        if (items.Count == 0 && offset > 0)
        {
            total = await CountAsync(projectId, filter, ct);
        }

        return new SamplePage
        {
            Items = items,
            TotalCount = total,
            Offset = offset,
            Limit = limit
        };
    }

    public async Task<int> CountAsync(string projectId, SampleFilter filter, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        await using SqliteConnection connection = OpenConnection(projectId);
        QueryParts query = BuildFilterQuery(filter);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) {BaseFromSql} {query.WhereClause};";
        AddParameters(command, query.Parameters);
        object? result = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }

    public async Task<SampleReviewSummary> GetSummaryAsync(string projectId, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            SELECT
                COUNT(*),
                SUM(CASE WHEN reviewed_by_human = 0 THEN 1 ELSE 0 END),
                SUM(CASE WHEN reviewed_by_human = 1 AND review_action = 'confirmed' THEN 1 ELSE 0 END),
                SUM(CASE WHEN reviewed_by_human = 1 AND review_action = 'corrected' THEN 1 ELSE 0 END),
                SUM(CASE WHEN reviewed_by_human = 1 AND review_action = 'unknown' THEN 1 ELSE 0 END),
                SUM(CASE WHEN reviewed_by_human = 1 AND review_action = 'discarded' THEN 1 ELSE 0 END)
            FROM samples;
            """;
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
        {
            return new SampleReviewSummary();
        }

        return new SampleReviewSummary
        {
            Total = GetInt(reader, 0),
            Unreviewed = GetInt(reader, 1),
            Confirmed = GetInt(reader, 2),
            Corrected = GetInt(reader, 3),
            Unknown = GetInt(reader, 4),
            Discarded = GetInt(reader, 5)
        };
    }

    public async Task<IReadOnlyList<SampleRecord>> ListUnknownAsync(string projectId, int limit, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT
                s.id,
                s.message_id,
                m.conversation_id,
                s.text,
                s.suggested_intent,
                s.suggested_confidence,
                s.suggested_source,
                s.confirmed_intent,
                s.reviewed_by_human,
                s.review_action,
                s.reviewed_at
            {BaseFromSql}
            WHERE s.review_action = 'unknown'
            ORDER BY s.reviewed_at DESC, s.id DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", NormalizeLimit(limit));
        return await ReadSamplesAsync(command, ct);
    }

    public async Task<IReadOnlyList<SampleRecord>> ListLowConfidenceAsync(string projectId, double maxConfidence, int limit, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT
                s.id,
                s.message_id,
                m.conversation_id,
                s.text,
                s.suggested_intent,
                s.suggested_confidence,
                s.suggested_source,
                s.confirmed_intent,
                s.reviewed_by_human,
                s.review_action,
                s.reviewed_at
            {BaseFromSql}
            WHERE s.suggested_confidence IS NOT NULL
              AND s.suggested_confidence <= $maxConfidence
            ORDER BY s.suggested_confidence ASC, s.id DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$maxConfidence", maxConfidence);
        command.Parameters.AddWithValue("$limit", NormalizeLimit(limit));
        return await ReadSamplesAsync(command, ct);
    }

    public async Task<IReadOnlyList<SampleRecord>> ListForRecommendationsAsync(string projectId, int limit, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT
                s.id,
                s.message_id,
                m.conversation_id,
                s.text,
                s.suggested_intent,
                s.suggested_confidence,
                s.suggested_source,
                s.confirmed_intent,
                s.reviewed_by_human,
                s.review_action,
                s.reviewed_at
            {BaseFromSql}
            WHERE s.review_action IN ('unknown', 'corrected', 'confirmed')
               OR s.reviewed_by_human = 0
               OR s.suggested_confidence <= 0.65
            ORDER BY s.reviewed_by_human DESC, s.suggested_confidence ASC, s.id DESC
            LIMIT $limit;
            """;
        command.Parameters.AddWithValue("$limit", NormalizeLimit(limit));
        return await ReadSamplesAsync(command, ct);
    }

    public async Task UpdateReviewAsync(string projectId, string sampleId, ReviewAction action, string? confirmedIntent, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        ValidateSampleId(sampleId);
        ValidateAction(action, confirmedIntent);

        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            UPDATE samples
            SET confirmed_intent = $confirmedIntent,
                reviewed_by_human = 1,
                review_action = $reviewAction,
                reviewed_at = $reviewedAt
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$confirmedIntent", ToDbValue(ShouldClearIntent(action) ? null : confirmedIntent));
        command.Parameters.AddWithValue("$reviewAction", ToDatabaseValue(action));
        command.Parameters.AddWithValue("$reviewedAt", DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$id", sampleId);
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task ClearReviewAsync(string projectId, string sampleId, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        ValidateSampleId(sampleId);

        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            UPDATE samples
            SET confirmed_intent = NULL,
                reviewed_by_human = 0,
                review_action = NULL,
                reviewed_at = NULL
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$id", sampleId);
        await command.ExecuteNonQueryAsync(ct);
    }

    public async Task UpdateReviewBulkAsync(string projectId, IReadOnlyList<string> sampleIds, ReviewAction action, string? confirmedIntent, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        if (sampleIds.Count == 0)
        {
            return;
        }

        ValidateAction(action, confirmedIntent);
        foreach (string sampleId in sampleIds)
        {
            ValidateSampleId(sampleId);
        }

        string? normalizedConfirmedIntent = ShouldClearIntent(action) ? null : confirmedIntent;
        string reviewAction = ToDatabaseValue(action);
        string reviewedAt = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteTransaction transaction = connection.BeginTransaction();
        await using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            UPDATE samples
            SET confirmed_intent = $confirmedIntent,
                reviewed_by_human = 1,
                review_action = $reviewAction,
                reviewed_at = $reviewedAt
            WHERE id = $id;
            """;
        command.Parameters.AddWithValue("$confirmedIntent", ToDbValue(normalizedConfirmedIntent));
        command.Parameters.AddWithValue("$reviewAction", reviewAction);
        command.Parameters.AddWithValue("$reviewedAt", reviewedAt);
        command.Parameters.AddWithValue("$id", string.Empty);
        command.Prepare();

        foreach (string sampleId in sampleIds)
        {
            ct.ThrowIfCancellationRequested();
            command.Parameters["$id"].Value = sampleId;
            await command.ExecuteNonQueryAsync(ct);
        }

        await transaction.CommitAsync(ct);
    }

    public async Task ConfirmSuggestedBulkAsync(string projectId, IReadOnlyList<string> sampleIds, CancellationToken ct)
    {
        ValidateProjectId(projectId);
        if (sampleIds.Count == 0)
        {
            return;
        }

        foreach (string sampleId in sampleIds)
        {
            ValidateSampleId(sampleId);
        }

        string reviewedAt = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);

        await using SqliteConnection connection = OpenConnection(projectId);
        await using SqliteTransaction transaction = connection.BeginTransaction();
        for (int offset = 0; offset < sampleIds.Count; offset += ConfirmSuggestedChunkSize)
        {
            ct.ThrowIfCancellationRequested();

            IReadOnlyList<string> chunk = sampleIds
                .Skip(offset)
                .Take(ConfirmSuggestedChunkSize)
                .ToArray();

            await ConfirmSuggestedChunkAsync(connection, transaction, chunk, reviewedAt, ct);
        }

        await transaction.CommitAsync(ct);
    }

    private static async Task ConfirmSuggestedChunkAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        IReadOnlyList<string> sampleIds,
        string reviewedAt,
        CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;

        StringBuilder inClause = new();
        for (int index = 0; index < sampleIds.Count; index++)
        {
            string parameterName = $"$id{index}";
            if (index > 0)
            {
                inClause.Append(", ");
            }

            inClause.Append(parameterName);
            command.Parameters.AddWithValue(parameterName, sampleIds[index]);
        }

        command.CommandText = $"""
            UPDATE samples
            SET confirmed_intent = suggested_intent,
                reviewed_by_human = 1,
                review_action = 'confirmed',
                reviewed_at = $reviewedAt
            WHERE id IN ({inClause})
              AND suggested_intent IS NOT NULL
              AND suggested_intent <> '';
            """;
        command.Parameters.AddWithValue("$reviewedAt", reviewedAt);
        await command.ExecuteNonQueryAsync(ct);
    }

    private SqliteConnection OpenConnection(string projectId)
    {
        SqliteProjectDatabase database = databaseFactory.Create(projectId);
        return database.OpenConnection();
    }

    private static QueryParts BuildFilterQuery(SampleFilter filter)
    {
        List<string> conditions = new();
        Dictionary<string, object> parameters = new(StringComparer.Ordinal);

        if (!string.IsNullOrWhiteSpace(filter.TextSearch))
        {
            conditions.Add("s.text LIKE $textSearch");
            parameters["$textSearch"] = $"%{filter.TextSearch.Trim()}%";
        }

        if (!string.IsNullOrWhiteSpace(filter.IntentId))
        {
            conditions.Add("COALESCE(s.confirmed_intent, s.suggested_intent) = $intentId");
            parameters["$intentId"] = filter.IntentId.Trim();
        }

        if (filter.MinConfidence.HasValue)
        {
            conditions.Add("s.suggested_confidence >= $minConfidence");
            parameters["$minConfidence"] = filter.MinConfidence.Value;
        }

        if (filter.MaxConfidence.HasValue)
        {
            conditions.Add("s.suggested_confidence <= $maxConfidence");
            parameters["$maxConfidence"] = filter.MaxConfidence.Value;
        }

        if (filter.Source.HasValue)
        {
            conditions.Add("s.suggested_source = $source");
            parameters["$source"] = IntentDetectionSourceMapper.ToDatabaseValue(filter.Source.Value);
        }

        if (filter.Status.HasValue)
        {
            conditions.Add(ToStatusCondition(filter.Status.Value));
        }

        string where = conditions.Count == 0 ? string.Empty : $"WHERE {string.Join(" AND ", conditions)}";
        return new QueryParts(where, parameters);
    }

    private static string ToStatusCondition(ReviewStatus status)
    {
        return status switch
        {
            ReviewStatus.Unreviewed => "s.reviewed_by_human = 0",
            ReviewStatus.Confirmed => "s.reviewed_by_human = 1 AND s.review_action = 'confirmed'",
            ReviewStatus.Corrected => "s.reviewed_by_human = 1 AND s.review_action = 'corrected'",
            ReviewStatus.Unknown => "s.reviewed_by_human = 1 AND s.review_action = 'unknown'",
            ReviewStatus.Discarded => "s.reviewed_by_human = 1 AND s.review_action = 'discarded'",
            _ => "1 = 1"
        };
    }

    private static SampleRecord ReadSample(SqliteDataReader reader)
    {
        return new SampleRecord
        {
            Id = reader.GetString(0),
            MessageId = reader.GetString(1),
            SourceConversationId = reader.GetString(2),
            Text = reader.GetString(3),
            SuggestedIntent = GetNullableString(reader, 4),
            SuggestedConfidence = reader.IsDBNull(5) ? null : reader.GetDouble(5),
            SuggestedSource = IntentDetectionSourceMapper.FromDatabaseValue(GetNullableString(reader, 6)),
            ConfirmedIntent = GetNullableString(reader, 7),
            ReviewedByHuman = reader.GetInt32(8) == 1,
            ReviewAction = FromDatabaseReviewAction(GetNullableString(reader, 9)),
            ReviewedAt = DateTimeOffset.TryParse(GetNullableString(reader, 10), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset reviewedAt)
                ? reviewedAt
                : null
        };
    }

    private static async Task<IReadOnlyList<SampleRecord>> ReadSamplesAsync(SqliteCommand command, CancellationToken ct)
    {
        List<SampleRecord> samples = new();
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            samples.Add(ReadSample(reader));
        }

        return samples;
    }

    private static int NormalizeLimit(int limit)
    {
        return limit <= 0 ? DefaultLimit : limit;
    }

    private static void AddParameters(SqliteCommand command, IReadOnlyDictionary<string, object> parameters)
    {
        foreach ((string key, object value) in parameters)
        {
            command.Parameters.AddWithValue(key, value);
        }
    }

    private static int GetInt(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? 0 : reader.GetInt32(ordinal);
    }

    private static string? GetNullableString(SqliteDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    private static string ToDatabaseValue(ReviewAction action)
    {
        return action switch
        {
            ReviewAction.Confirmed => "confirmed",
            ReviewAction.Corrected => "corrected",
            ReviewAction.Unknown => "unknown",
            ReviewAction.Discarded => "discarded",
            _ => "unknown"
        };
    }

    private static ReviewAction? FromDatabaseReviewAction(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "confirmed" => ReviewAction.Confirmed,
            "corrected" => ReviewAction.Corrected,
            "unknown" => ReviewAction.Unknown,
            "discarded" => ReviewAction.Discarded,
            _ => null
        };
    }

    private static bool ShouldClearIntent(ReviewAction action)
    {
        return action is ReviewAction.Unknown or ReviewAction.Discarded;
    }

    private static void ValidateAction(ReviewAction action, string? confirmedIntent)
    {
        if (action is ReviewAction.Confirmed or ReviewAction.Corrected && string.IsNullOrWhiteSpace(confirmedIntent))
        {
            throw new ArgumentException("Confirmed intent is required for confirmed or corrected reviews.", nameof(confirmedIntent));
        }
    }

    private static void ValidateProjectId(string projectId)
    {
        if (string.IsNullOrWhiteSpace(projectId))
        {
            throw new ArgumentException("Project id is required.", nameof(projectId));
        }
    }

    private static void ValidateSampleId(string sampleId)
    {
        if (string.IsNullOrWhiteSpace(sampleId))
        {
            throw new ArgumentException("Sample id is required.", nameof(sampleId));
        }
    }

    private static object ToDbValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? DBNull.Value : value;
    }

    private sealed record QueryParts(string WhereClause, IReadOnlyDictionary<string, object> Parameters);
}
