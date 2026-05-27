using System.Globalization;
using System.Text.Json;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Detection;
using IntentOps.Core.Normalization;
using IntentOps.Core.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace IntentOps.Core.Importers;

public sealed class ConversationImportService : IConversationImportService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly IAppPathProvider paths;
    private readonly JsonConversationImporter jsonImporter;
    private readonly CsvConversationImporter csvImporter;
    private readonly IConversationNormalizer normalizer;
    private readonly IUsefulMessageFilter usefulMessageFilter;
    private readonly IBusinessProfileRepository businessProfileRepository;
    private readonly SampleGenerationService sampleGenerationService;
    private readonly ProjectDatabaseFactory databaseFactory;
    private readonly ILogger<ConversationImportService> logger;

    public ConversationImportService(
        IAppPathProvider paths,
        JsonConversationImporter jsonImporter,
        CsvConversationImporter csvImporter,
        IConversationNormalizer normalizer,
        IUsefulMessageFilter usefulMessageFilter,
        IBusinessProfileRepository businessProfileRepository,
        SampleGenerationService sampleGenerationService,
        ProjectDatabaseFactory databaseFactory,
        ILogger<ConversationImportService>? logger = null)
    {
        this.paths = paths;
        this.jsonImporter = jsonImporter;
        this.csvImporter = csvImporter;
        this.normalizer = normalizer;
        this.usefulMessageFilter = usefulMessageFilter;
        this.businessProfileRepository = businessProfileRepository;
        this.sampleGenerationService = sampleGenerationService;
        this.databaseFactory = databaseFactory;
        this.logger = logger ?? NullLogger<ConversationImportService>.Instance;
    }

    public async Task<ImportResult> ImportAsync(string projectId, string filePath, ImportSourceFormat format, IImportProgressReporter? reporter, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(projectId))
        {
            throw new ImportValidationException("Project id is required.");
        }

        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            throw new ImportValidationException("Import file does not exist.");
        }

        paths.EnsureDirectories();
        logger.LogInformation(
            "Starting conversation import for project {ProjectId}. Format: {Format}. File: {FileName}.",
            projectId,
            format,
            Path.GetFileName(filePath));

        SqliteProjectDatabase database = databaseFactory.Create(projectId);
        await database.EnsureCreatedAsync(ct);

        reporter?.ReportStage(ImportStage.Parsing, "Parsing source file...");
        reporter?.ReportProgress(5, "Parsing source file...");
        ImportedConversationBatch batch = format == ImportSourceFormat.Json
            ? await jsonImporter.ImportAsync(filePath, ct)
            : await csvImporter.ImportAsync(filePath, ct);

        reporter?.ReportProgress(20, "Source file parsed.");
        reporter?.ReportStage(ImportStage.Normalizing, "Normalizing imported messages...");
        reporter?.ReportProgress(30, "Normalizing imported messages...");

        string importsDirectory = paths.GetProjectImportsDirectory(projectId);
        Directory.CreateDirectory(importsDirectory);
        BusinessProfile? businessProfile = await businessProfileRepository.LoadAsync(projectId, ct);
        if (businessProfile is null)
        {
            logger.LogWarning(
                "Conversation import for project {ProjectId} is running without a business profile. Filtering and suggestions may be limited.",
                projectId);
        }

        await using SqliteConnection connection = database.OpenConnection();
        string importId = await CreateImportIdAsync(connection, ct);
        string copiedSourcePath = await CopySourceFileAsync(filePath, importsDirectory, importId, ct);
        DateTimeOffset importedAt = DateTimeOffset.UtcNow;
        int messageCount = batch.Conversations.Sum(conversation => conversation.Messages.Count);
        logger.LogInformation(
            "Parsed {ConversationCount} conversations and {MessageCount} messages for project {ProjectId}.",
            batch.Conversations.Count,
            messageCount,
            projectId);

        await using SqliteTransaction transaction = connection.BeginTransaction();
        int generatedSamples = 0;
        try
        {
            await PersistImportAsync(connection, transaction, importId, copiedSourcePath, format, importedAt, batch.Conversations.Count, messageCount, ct);
            await using SqliteCommand persistConversationCommand = CreatePersistConversationCommand(connection, transaction);
            await using SqliteCommand persistMessageCommand = CreatePersistMessageCommand(connection, transaction);
            reporter?.ReportProgress(40, "Import row saved.");

            int persistedMessages = 0;
            foreach (ConversationRecord conversation in batch.Conversations)
            {
                ct.ThrowIfCancellationRequested();

                await PersistConversationAsync(persistConversationCommand, importId, conversation, ct);
                foreach (MessageRecord message in conversation.Messages)
                {
                    ct.ThrowIfCancellationRequested();

                    NormalizedMessage normalized = normalizer.Normalize(message, conversation);
                    bool isUseful = usefulMessageFilter.IsUseful(normalized, businessProfile);
                    await PersistMessageAsync(persistMessageCommand, WithUsefulFlag(normalized, isUseful), ct);
                    persistedMessages++;
                }

                int progress = messageCount == 0
                    ? 85
                    : 40 + (int)Math.Round(45d * persistedMessages / messageCount, MidpointRounding.AwayFromZero);
                reporter?.ReportProgress(Math.Min(progress, 85), "Persisting conversations and messages...");
            }

            ct.ThrowIfCancellationRequested();

            reporter?.ReportStage(ImportStage.Filtering, "Filtering useful customer messages...");
            reporter?.ReportProgress(86, "Filtering useful customer messages...");
            reporter?.ReportStage(ImportStage.Detecting, "Detecting suggested intents...");
            reporter?.ReportProgress(88, "Detecting suggested intents...");
            generatedSamples = await sampleGenerationService.GenerateSamplesForImportAsync(
                connection,
                transaction,
                importId,
                businessProfile,
                new DetectionOptions(),
                ct);
            reporter?.ReportProgress(95, $"Generated {generatedSamples} review samples.");

            ct.ThrowIfCancellationRequested();

            await transaction.CommitAsync(ct);
        }
        catch (OperationCanceledException exception)
        {
            logger.LogInformation(exception, "Conversation import {ImportId} for project {ProjectId} was canceled.", importId, projectId);
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Conversation import {ImportId} for project {ProjectId} failed. Rolling back transaction.", importId, projectId);
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }

        reporter?.ReportStage(ImportStage.Done, "Import completed.");
        reporter?.ReportProgress(100, "Import completed.");
        logger.LogInformation(
            "Completed conversation import {ImportId} for project {ProjectId}. Conversations: {ConversationCount}. Messages: {MessageCount}. Generated samples: {GeneratedSamples}.",
            importId,
            projectId,
            batch.Conversations.Count,
            messageCount,
            generatedSamples);

        return new ImportResult
        {
            ImportId = importId,
            ConversationCount = batch.Conversations.Count,
            MessageCount = messageCount,
            CustomerMessageCount = CountSender(batch, "customer"),
            BotMessageCount = CountSender(batch, "bot"),
            AgentMessageCount = CountSender(batch, "agent"),
            Warnings = batch.Warnings
        };
    }

    private static NormalizedMessage WithUsefulFlag(NormalizedMessage message, bool isUseful)
    {
        return new NormalizedMessage
        {
            ConversationId = message.ConversationId,
            MessageId = message.MessageId,
            Timestamp = message.Timestamp,
            Sender = message.Sender,
            Text = message.Text,
            OriginalBotIntent = message.OriginalBotIntent,
            OriginalConfidence = message.OriginalConfidence,
            IsUseful = isUseful
        };
    }

    private static int CountSender(ImportedConversationBatch batch, string sender)
    {
        return batch.Conversations
            .SelectMany(conversation => conversation.Messages)
            .Count(message => string.Equals(SenderKindMapper.ToDatabaseValue(SenderKindMapper.FromText(message.Sender)), sender, StringComparison.Ordinal));
    }

    private static async Task<string> CreateImportIdAsync(SqliteConnection connection, CancellationToken ct)
    {
        string baseId = $"import_{DateTimeOffset.UtcNow:yyyyMMdd_HHmmss}";
        string candidate = baseId;
        int suffix = 2;
        while (await ImportExistsAsync(connection, candidate, ct))
        {
            candidate = $"{baseId}_{suffix}";
            suffix++;
        }

        return candidate;
    }

    private static async Task<bool> ImportExistsAsync(SqliteConnection connection, string importId, CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM imports WHERE id = $id;";
        command.Parameters.AddWithValue("$id", importId);
        object? result = await command.ExecuteScalarAsync(ct);
        return Convert.ToInt32(result, CultureInfo.InvariantCulture) > 0;
    }

    private static async Task<string> CopySourceFileAsync(string filePath, string importsDirectory, string importId, CancellationToken ct)
    {
        string extension = Path.GetExtension(filePath);
        string destination = Path.Combine(importsDirectory, $"{importId}{extension}");
        int suffix = 2;
        while (File.Exists(destination))
        {
            destination = Path.Combine(importsDirectory, $"{importId}_{suffix}{extension}");
            suffix++;
        }

        await using FileStream source = File.OpenRead(filePath);
        await using FileStream target = File.Create(destination);
        await source.CopyToAsync(target, ct);
        return destination;
    }

    private static async Task PersistImportAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string importId,
        string sourcePath,
        ImportSourceFormat format,
        DateTimeOffset importedAt,
        int conversationCount,
        int messageCount,
        CancellationToken ct)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT OR REPLACE INTO imports
                (id, source_path, source_format, imported_at, conversation_count, message_count)
            VALUES
                ($id, $sourcePath, $sourceFormat, $importedAt, $conversationCount, $messageCount);
            """;
        command.Parameters.AddWithValue("$id", importId);
        command.Parameters.AddWithValue("$sourcePath", sourcePath);
        command.Parameters.AddWithValue("$sourceFormat", format == ImportSourceFormat.Json ? "json" : "csv");
        command.Parameters.AddWithValue("$importedAt", importedAt.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$conversationCount", conversationCount);
        command.Parameters.AddWithValue("$messageCount", messageCount);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static SqliteCommand CreatePersistConversationCommand(
        SqliteConnection connection,
        SqliteTransaction transaction)
    {
        SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT OR REPLACE INTO conversations
                (id, import_id, channel, started_at, ended_at, status, customer_id, outcome_json)
            VALUES
                ($id, $importId, $channel, $startedAt, $endedAt, $status, $customerId, $outcomeJson);
            """;

        command.Parameters.Add("$id", SqliteType.Text);
        command.Parameters.Add("$importId", SqliteType.Text);
        command.Parameters.Add("$channel", SqliteType.Text);
        command.Parameters.Add("$startedAt", SqliteType.Text);
        command.Parameters.Add("$endedAt", SqliteType.Text);
        command.Parameters.Add("$status", SqliteType.Text);
        command.Parameters.Add("$customerId", SqliteType.Text);
        command.Parameters.Add("$outcomeJson", SqliteType.Text);
        command.Prepare();
        return command;
    }

    private static SqliteCommand CreatePersistMessageCommand(
        SqliteConnection connection,
        SqliteTransaction transaction)
    {
        SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT OR REPLACE INTO messages
                (id, conversation_id, timestamp, sender, text, bot_intent, confidence, is_useful)
            VALUES
                ($id, $conversationId, $timestamp, $sender, $text, $botIntent, $confidence, $isUseful);
            """;

        command.Parameters.Add("$id", SqliteType.Text);
        command.Parameters.Add("$conversationId", SqliteType.Text);
        command.Parameters.Add("$timestamp", SqliteType.Text);
        command.Parameters.Add("$sender", SqliteType.Text);
        command.Parameters.Add("$text", SqliteType.Text);
        command.Parameters.Add("$botIntent", SqliteType.Text);
        command.Parameters.Add("$confidence", SqliteType.Real);
        command.Parameters.Add("$isUseful", SqliteType.Integer);
        command.Prepare();
        return command;
    }

    private static async Task PersistConversationAsync(
        SqliteCommand command,
        string importId,
        ConversationRecord conversation,
        CancellationToken ct)
    {
        command.Parameters["$id"].Value = conversation.ConversationId;
        command.Parameters["$importId"].Value = importId;
        command.Parameters["$channel"].Value = ToDbValue(conversation.Channel);
        command.Parameters["$startedAt"].Value = ToDbValue(conversation.StartedAt?.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters["$endedAt"].Value = ToDbValue(conversation.EndedAt?.ToString("O", CultureInfo.InvariantCulture));
        command.Parameters["$status"].Value = ToDbValue(conversation.Status);
        command.Parameters["$customerId"].Value = ToDbValue(conversation.Customer?.Id);
        command.Parameters["$outcomeJson"].Value = ToDbValue(conversation.Outcome is null ? null : JsonSerializer.Serialize(conversation.Outcome, JsonOptions));
        await command.ExecuteNonQueryAsync(ct);
    }

    private static async Task PersistMessageAsync(
        SqliteCommand command,
        NormalizedMessage message,
        CancellationToken ct)
    {
        command.Parameters["$id"].Value = message.MessageId;
        command.Parameters["$conversationId"].Value = message.ConversationId;
        command.Parameters["$timestamp"].Value = message.Timestamp.ToString("O", CultureInfo.InvariantCulture);
        command.Parameters["$sender"].Value = SenderKindMapper.ToDatabaseValue(message.Sender);
        command.Parameters["$text"].Value = message.Text;
        command.Parameters["$botIntent"].Value = ToDbValue(message.OriginalBotIntent);
        command.Parameters["$confidence"].Value = ToDbValue(message.OriginalConfidence);
        command.Parameters["$isUseful"].Value = message.IsUseful ? 1 : 0;
        await command.ExecuteNonQueryAsync(ct);
    }

    private static object ToDbValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? DBNull.Value : value;
    }

    private static object ToDbValue(double? value)
    {
        return value.HasValue ? value.Value : DBNull.Value;
    }
}
