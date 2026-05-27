using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Importers;

public sealed class ConversationImportPreviewService
{
    private const int PreviewMessageCount = 10;

    private readonly ImportSourceDetector sourceDetector;
    private readonly JsonConversationImporter jsonImporter;
    private readonly CsvConversationImporter csvImporter;

    public ConversationImportPreviewService(
        ImportSourceDetector sourceDetector,
        JsonConversationImporter jsonImporter,
        CsvConversationImporter csvImporter)
    {
        this.sourceDetector = sourceDetector;
        this.jsonImporter = jsonImporter;
        this.csvImporter = csvImporter;
    }

    public async Task<ImportPreviewResult> PreviewAsync(string filePath, CancellationToken ct)
    {
        ImportSourceFormat format = sourceDetector.Detect(filePath);
        ImportedConversationBatch batch = format == ImportSourceFormat.Json
            ? await jsonImporter.ImportAsync(filePath, ct)
            : await csvImporter.ImportAsync(filePath, ct);

        MessageRecord[] messages = batch.Conversations
            .SelectMany(conversation => conversation.Messages)
            .OrderBy(message => message.Timestamp)
            .ToArray();

        return new ImportPreviewResult
        {
            FilePath = filePath,
            Format = format,
            ConversationCount = batch.Conversations.Count,
            MessageCount = messages.Length,
            FirstMessageAt = messages.Length == 0 ? null : messages[0].Timestamp,
            LastMessageAt = messages.Length == 0 ? null : messages[^1].Timestamp,
            PreviewMessages = messages.Take(PreviewMessageCount).ToArray(),
            Warnings = batch.Warnings
        };
    }
}
