using System.Globalization;
using System.Text;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Importers;

public sealed class CsvConversationImporter
{
    private static readonly Encoding Utf8StrictEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly Encoding Windows1252Encoding = CreateWindows1252Encoding();

    private static readonly string[] RequiredColumns =
    [
        "conversation_id",
        "timestamp",
        "sender",
        "text"
    ];

    public async Task<ImportedConversationBatch> ImportAsync(string filePath, CancellationToken ct)
    {
        if (!File.Exists(filePath))
        {
            throw new ImportValidationException("CSV import file does not exist.");
        }

        CsvReadResult csv = await ReadCsvRecordsAsync(filePath, ct);
        List<CsvRecord> records = csv.Records;
        if (records.Count == 0)
        {
            throw new ImportValidationException("CSV file is empty.");
        }

        CsvRecord headerRecord = records[0];
        Dictionary<string, int> columns = BuildColumnMap(headerRecord.Fields);
        foreach (string requiredColumn in RequiredColumns)
        {
            if (!columns.ContainsKey(requiredColumn))
            {
                throw new ImportValidationException($"CSV required column is missing: {requiredColumn}.");
            }
        }

        List<string> warnings = new();
        if (csv.UsedWindows1252Fallback)
        {
            warnings.Add("CSV file was decoded as Windows-1252 because it was not valid UTF-8. If accents still look wrong, export the file as UTF-8 CSV and import it again.");
        }

        Dictionary<string, ConversationBuilder> conversations = new(StringComparer.OrdinalIgnoreCase);
        bool encodingCorruptionWarningAdded = false;

        for (int index = 1; index < records.Count; index++)
        {
            ct.ThrowIfCancellationRequested();
            CsvRecord record = records[index];
            IReadOnlyList<string> fields = record.Fields;
            int lineNumber = record.LineNumber;
            string conversationId = GetValue(fields, columns, "conversation_id");
            string timestampText = GetValue(fields, columns, "timestamp");
            string senderText = GetValue(fields, columns, "sender");
            string sender = NormalizeSender(senderText);
            string text = GetValue(fields, columns, "text");

            if (!encodingCorruptionWarningAdded
                && (LooksLikeEncodingCorruption(conversationId)
                    || LooksLikeEncodingCorruption(senderText)
                    || LooksLikeEncodingCorruption(text)))
            {
                warnings.Add("Some CSV values look garbled. Check the file encoding and prefer exporting the CSV as UTF-8 before importing again.");
                encodingCorruptionWarningAdded = true;
            }

            if (string.IsNullOrWhiteSpace(conversationId))
            {
                throw new ImportValidationException($"CSV conversation_id is required at line {lineNumber}.");
            }

            if (!DateTimeOffset.TryParse(timestampText, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset timestamp))
            {
                throw new ImportValidationException($"CSV timestamp is invalid at line {lineNumber}.");
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                warnings.Add($"Empty message ignored at line {lineNumber}.");
                continue;
            }

            string messageId = GetValue(fields, columns, "message_id");
            if (string.IsNullOrWhiteSpace(messageId))
            {
                messageId = $"{conversationId}_msg_{lineNumber}";
            }

            string botIntent = GetValue(fields, columns, "bot_intent");
            double? confidence = ParseConfidence(GetValue(fields, columns, "confidence"), lineNumber, warnings);
            MessageMetadata? metadata = string.IsNullOrWhiteSpace(botIntent) && confidence is null
                ? null
                : new MessageMetadata
                {
                    BotIntent = string.IsNullOrWhiteSpace(botIntent) ? null : botIntent,
                    Confidence = confidence
                };

            if (!conversations.TryGetValue(conversationId, out ConversationBuilder? builder))
            {
                builder = new ConversationBuilder(conversationId);
                conversations.Add(conversationId, builder);
            }

            builder.Channel ??= EmptyToNull(GetValue(fields, columns, "channel"));
            builder.CustomerId ??= EmptyToNull(GetValue(fields, columns, "customer_id"));
            builder.HumanHandoff |= ParseBoolean(GetValue(fields, columns, "human_handoff"));
            builder.Resolved |= ParseBoolean(GetValue(fields, columns, "resolved"));
            builder.Messages.Add(new MessageRecord
            {
                MessageId = messageId,
                Timestamp = timestamp,
                Sender = sender,
                Text = text,
                Metadata = metadata
            });
        }

        if (conversations.Count == 0)
        {
            throw new ImportValidationException("CSV file does not contain importable conversations.");
        }

        return new ImportedConversationBatch
        {
            Conversations = conversations.Values.Select(builder => builder.ToRecord()).ToArray(),
            Warnings = warnings
        };
    }

    private static async Task<CsvReadResult> ReadCsvRecordsAsync(string filePath, CancellationToken ct)
    {
        try
        {
            List<CsvRecord> records = await ReadCsvRecordsAsync(filePath, Utf8StrictEncoding, ct);
            return new CsvReadResult(records, "UTF-8", UsedWindows1252Fallback: false);
        }
        catch (DecoderFallbackException)
        {
            List<CsvRecord> records = await ReadCsvRecordsAsync(filePath, Windows1252Encoding, ct);
            return new CsvReadResult(records, "Windows-1252", UsedWindows1252Fallback: true);
        }
    }

    private static async Task<List<CsvRecord>> ReadCsvRecordsAsync(string filePath, Encoding encoding, CancellationToken ct)
    {
        List<CsvRecord> records = new();
        await using FileStream stream = new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 4096, useAsync: true);
        using StreamReader reader = new(stream, encoding, detectEncodingFromByteOrderMarks: true, bufferSize: 4096);

        StringBuilder recordBuilder = new();
        int physicalLineNumber = 0;
        int recordStartLine = 0;
        bool inQuotes = false;

        while (await reader.ReadLineAsync(ct) is { } line)
        {
            ct.ThrowIfCancellationRequested();
            physicalLineNumber++;

            if (recordBuilder.Length == 0 && string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (recordBuilder.Length == 0)
            {
                recordStartLine = physicalLineNumber;
            }
            else
            {
                recordBuilder.Append('\n');
            }

            recordBuilder.Append(line);
            inQuotes = UpdateQuoteState(line, inQuotes);

            if (inQuotes)
            {
                continue;
            }

            AddCsvRecord(records, recordBuilder.ToString(), recordStartLine);
            recordBuilder.Clear();
            recordStartLine = 0;
        }

        if (recordBuilder.Length > 0)
        {
            if (inQuotes)
            {
                throw new ImportValidationException($"CSV quoted field was not closed starting at line {recordStartLine}.");
            }

            AddCsvRecord(records, recordBuilder.ToString(), recordStartLine);
        }

        return records;
    }

    private static Encoding CreateWindows1252Encoding()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Encoding.GetEncoding(1252);
    }

    private static void AddCsvRecord(ICollection<CsvRecord> records, string recordText, int lineNumber)
    {
        if (string.IsNullOrWhiteSpace(recordText))
        {
            return;
        }

        records.Add(new CsvRecord(ParseCsvLine(recordText), lineNumber));
    }

    private static bool UpdateQuoteState(string text, bool inQuotes)
    {
        for (int index = 0; index < text.Length; index++)
        {
            if (text[index] != '"')
            {
                continue;
            }

            if (inQuotes && index + 1 < text.Length && text[index + 1] == '"')
            {
                index++;
                continue;
            }

            inQuotes = !inQuotes;
        }

        return inQuotes;
    }

    private sealed record CsvRecord(IReadOnlyList<string> Fields, int LineNumber);

    private sealed record CsvReadResult(List<CsvRecord> Records, string EncodingName, bool UsedWindows1252Fallback);

    private static Dictionary<string, int> BuildColumnMap(IReadOnlyList<string> headerFields)
    {
        Dictionary<string, int> columns = new(StringComparer.OrdinalIgnoreCase);
        for (int index = 0; index < headerFields.Count; index++)
        {
            string column = headerFields[index].Trim();
            if (!string.IsNullOrWhiteSpace(column))
            {
                columns[column] = index;
            }
        }

        return columns;
    }

    private static string GetValue(IReadOnlyList<string> fields, IReadOnlyDictionary<string, int> columns, string columnName)
    {
        if (!columns.TryGetValue(columnName, out int index) || index >= fields.Count)
        {
            return string.Empty;
        }

        return fields[index].Trim();
    }

    private static string NormalizeSender(string sender)
    {
        string normalized = sender.Trim().ToLowerInvariant();
        return normalized is "customer" or "bot" or "agent" or "system"
            ? normalized
            : "unknown";
    }

    private static bool LooksLikeEncodingCorruption(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value.Contains('\uFFFD')
            || value.Contains("Ã", StringComparison.Ordinal)
            || value.Contains("Â", StringComparison.Ordinal)
            || value.Contains("â€", StringComparison.Ordinal)
            || value.Contains("â€“", StringComparison.Ordinal)
            || value.Contains("â€”", StringComparison.Ordinal);
    }

    private static double? ParseConfidence(string text, int lineNumber, ICollection<string> warnings)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double confidence))
        {
            return confidence;
        }

        warnings.Add($"Invalid confidence ignored at line {lineNumber}.");
        return null;
    }

    private static bool ParseBoolean(string text)
    {
        return bool.TryParse(text, out bool value) && value;
    }

    private static string? EmptyToNull(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static List<string> ParseCsvLine(string line)
    {
        List<string> fields = new();
        StringWriter current = new(CultureInfo.InvariantCulture);
        bool inQuotes = false;

        for (int index = 0; index < line.Length; index++)
        {
            char character = line[index];
            if (character == '"')
            {
                if (inQuotes && index + 1 < line.Length && line[index + 1] == '"')
                {
                    current.Write('"');
                    index++;
                }
                else
                {
                    inQuotes = !inQuotes;
                }
            }
            else if (character == ',' && !inQuotes)
            {
                fields.Add(current.ToString());
                current = new StringWriter(CultureInfo.InvariantCulture);
            }
            else
            {
                current.Write(character);
            }
        }

        fields.Add(current.ToString());
        return fields;
    }

    private sealed class ConversationBuilder
    {
        public ConversationBuilder(string conversationId)
        {
            ConversationId = conversationId;
        }

        public string ConversationId { get; }
        public string? Channel { get; set; }
        public string? CustomerId { get; set; }
        public bool HumanHandoff { get; set; }
        public bool Resolved { get; set; }
        public List<MessageRecord> Messages { get; } = new();

        public ConversationRecord ToRecord()
        {
            DateTimeOffset startedAt = Messages.Min(message => message.Timestamp);
            DateTimeOffset endedAt = Messages.Max(message => message.Timestamp);
            ConversationOutcome? outcome = HumanHandoff || Resolved
                ? new ConversationOutcome
                {
                    HumanHandoff = HumanHandoff,
                    FinalResolution = Resolved ? "resolved" : null
                }
                : null;

            return new ConversationRecord
            {
                ConversationId = ConversationId,
                Channel = Channel,
                StartedAt = startedAt,
                EndedAt = endedAt,
                Status = Resolved ? "resolved" : null,
                Customer = string.IsNullOrWhiteSpace(CustomerId)
                    ? null
                    : new ConversationCustomer { Id = CustomerId },
                Messages = Messages,
                Outcome = outcome
            };
        }
    }
}
