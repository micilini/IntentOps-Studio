using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Detection;

public sealed class SampleGenerationService
{
    private readonly IIntentDetector intentDetector;

    public SampleGenerationService(IIntentDetector intentDetector)
    {
        this.intentDetector = intentDetector;
    }

    public async Task<int> GenerateSamplesForImportAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string importId,
        BusinessProfile? profile,
        DetectionOptions? options,
        CancellationToken ct)
    {
        IReadOnlyList<UsefulMessage> messages = await LoadUsefulMessagesAsync(connection, transaction, importId, ct);
        IPreparedIntentDetector? preparedDetector = profile is null
            ? null
            : PrepareDetector(profile, options);

        foreach (UsefulMessage message in messages)
        {
            IntentSuggestion? suggestion = profile is null
                ? null
                : preparedDetector?.Detect(message.Text) ?? intentDetector.Detect(message.Text, profile, options);
            await PersistSampleAsync(connection, transaction, message, suggestion, ct);
        }

        return messages.Count;
    }

    private IPreparedIntentDetector? PrepareDetector(BusinessProfile profile, DetectionOptions? options)
    {
        return intentDetector is IBatchIntentDetector batchIntentDetector
            ? batchIntentDetector.Prepare(profile, options)
            : null;
    }

    private static async Task<IReadOnlyList<UsefulMessage>> LoadUsefulMessagesAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string importId,
        CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT m.id, m.text
            FROM messages m
            INNER JOIN conversations c ON c.id = m.conversation_id
            WHERE c.import_id = $importId
              AND m.is_useful = 1
            ORDER BY m.timestamp, m.id;
            """;
        command.Parameters.AddWithValue("$importId", importId);

        List<UsefulMessage> messages = new();
        await using SqliteDataReader reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            messages.Add(new UsefulMessage(reader.GetString(0), reader.GetString(1)));
        }

        return messages;
    }

    private static async Task PersistSampleAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        UsefulMessage message,
        IntentSuggestion? suggestion,
        CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT OR REPLACE INTO samples
                (id, message_id, text, suggested_intent, suggested_confidence, suggested_source,
                 confirmed_intent, reviewed_by_human, review_action, reviewed_at)
            VALUES
                ($id, $messageId, $text, $suggestedIntent, $suggestedConfidence, $suggestedSource,
                 NULL, 0, NULL, NULL);
            """;
        command.Parameters.AddWithValue("$id", CreateSampleId(message.MessageId));
        command.Parameters.AddWithValue("$messageId", message.MessageId);
        command.Parameters.AddWithValue("$text", message.Text);
        command.Parameters.AddWithValue("$suggestedIntent", ToDbValue(suggestion?.IntentId));
        command.Parameters.AddWithValue("$suggestedConfidence", ToDbValue(suggestion?.Confidence));
        command.Parameters.AddWithValue("$suggestedSource", IntentDetectionSourceMapper.ToDatabaseValue(suggestion?.Source ?? IntentDetectionSource.None));
        await command.ExecuteNonQueryAsync(ct);
    }

    private static string CreateSampleId(string messageId)
    {
        string sanitized = new(messageId.Select(character => char.IsLetterOrDigit(character) ? character : '_').ToArray());
        return $"sample_{sanitized}";
    }

    private static object ToDbValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? DBNull.Value : value;
    }

    private static object ToDbValue(double? value)
    {
        return value.HasValue ? value.Value : DBNull.Value;
    }

    private sealed record UsefulMessage(string MessageId, string Text);
}
