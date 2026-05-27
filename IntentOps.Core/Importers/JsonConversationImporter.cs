using System.Text.Json;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;

namespace IntentOps.Core.Importers;

public sealed class JsonConversationImporter
{
    private const long MaxJsonConversationExportBytes = 100L * 1024L * 1024L;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public async Task<ImportedConversationBatch> ImportAsync(string filePath, CancellationToken ct)
    {
        if (!File.Exists(filePath))
        {
            throw new ImportValidationException("Conversation export file does not exist.");
        }

        FileInfo fileInfo = new(filePath);
        if (fileInfo.Length > MaxJsonConversationExportBytes)
        {
            throw new ImportValidationException(
                "Conversation export JSON is too large for this version. The current limit is 100 MB. Use a smaller JSON file or import a CSV export instead.");
        }

        await using FileStream stream = File.OpenRead(filePath);
        ConversationExport? export;
        try
        {
            export = await JsonSerializer.DeserializeAsync<ConversationExport>(stream, JsonOptions, ct);
        }
        catch (JsonException exception)
        {
            throw new ImportValidationException($"Conversation export JSON is invalid: {exception.Message}");
        }

        if (export is null)
        {
            throw new ImportValidationException("Conversation export is empty.");
        }

        if (!string.Equals(export.Format, SchemaFormats.ConversationExport, StringComparison.Ordinal))
        {
            throw new ImportValidationException("Conversation export format is not supported.");
        }

        if (!string.Equals(export.Version, SchemaFormats.ConversationExportVersion, StringComparison.Ordinal))
        {
            throw new ImportValidationException("Conversation export version is not supported.");
        }

        if (export.Conversations.Count == 0)
        {
            throw new ImportValidationException("Conversation export does not contain conversations.");
        }

        List<string> warnings = new();
        List<ConversationRecord> conversations = new();

        foreach (ConversationRecord conversation in export.Conversations)
        {
            if (string.IsNullOrWhiteSpace(conversation.ConversationId))
            {
                throw new ImportValidationException("Conversation id is required.");
            }

            List<MessageRecord> messages = new();
            for (int index = 0; index < conversation.Messages.Count; index++)
            {
                MessageRecord message = conversation.Messages[index];
                if (message.Timestamp == default)
                {
                    throw new ImportValidationException($"Message timestamp is required in conversation {conversation.ConversationId}.");
                }

                if (string.IsNullOrWhiteSpace(message.Sender))
                {
                    throw new ImportValidationException($"Message sender is required in conversation {conversation.ConversationId}.");
                }

                if (string.IsNullOrWhiteSpace(message.Text))
                {
                    warnings.Add($"Empty message ignored in conversation {conversation.ConversationId}.");
                    continue;
                }

                string messageId = string.IsNullOrWhiteSpace(message.MessageId)
                    ? $"{conversation.ConversationId}_msg_{index:0000}"
                    : message.MessageId.Trim();

                messages.Add(new MessageRecord
                {
                    MessageId = messageId,
                    Timestamp = message.Timestamp,
                    Sender = message.Sender.Trim(),
                    Text = message.Text,
                    Metadata = message.Metadata
                });
            }

            if (messages.Count == 0)
            {
                warnings.Add($"Conversation {conversation.ConversationId} has no importable messages.");
            }

            conversations.Add(new ConversationRecord
            {
                ConversationId = conversation.ConversationId.Trim(),
                Channel = conversation.Channel,
                StartedAt = conversation.StartedAt,
                EndedAt = conversation.EndedAt,
                Status = conversation.Status,
                Customer = conversation.Customer,
                Messages = messages,
                Outcome = conversation.Outcome
            });
        }

        return new ImportedConversationBatch
        {
            Conversations = conversations,
            Warnings = warnings
        };
    }
}
