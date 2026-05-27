using FluentAssertions;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Detection;
using IntentOps.Core.Importers;
using IntentOps.Core.Normalization;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Tests.Importers;

public sealed class ConversationImportServiceTests
{
    [Fact]
    public async Task Persists_import_row_into_sqlite()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        ImportResult result = await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        int count = await CountAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "imports", "id = $value", result.ImportId);
        count.Should().Be(1);
    }

    [Fact]
    public async Task Persists_conversations_into_sqlite()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        int count = await CountAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "conversations", "id = $value", "conv_1");
        count.Should().Be(1);
    }

    [Fact]
    public async Task Persists_messages_with_normalized_sender()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        string sender = await ScalarStringAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "SELECT sender FROM messages WHERE id = 'm1';");
        sender.Should().Be("customer");
    }

    [Fact]
    public async Task Copies_original_file_to_project_imports_directory()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        ImportResult result = await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        string sourcePath = await ScalarStringAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), $"SELECT source_path FROM imports WHERE id = '{result.ImportId}';");
        Path.GetDirectoryName(sourcePath).Should().Be(context.Paths.GetProjectImportsDirectory(context.Project.Id));
        File.Exists(sourcePath).Should().BeTrue();
    }

    [Fact]
    public async Task Reports_all_stages_in_order()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);
        RecordingReporter reporter = new();

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, reporter, CancellationToken.None);

        reporter.Stages.Should().Equal(
            ImportStage.Parsing,
            ImportStage.Normalizing,
            ImportStage.Filtering,
            ImportStage.Detecting,
            ImportStage.Done);
    }

    [Fact]
    public async Task Returns_import_result_with_counts()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        ImportResult result = await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        result.ConversationCount.Should().Be(1);
        result.MessageCount.Should().Be(4);
        result.CustomerMessageCount.Should().Be(3);
        result.BotMessageCount.Should().Be(1);
    }

    [Fact]
    public async Task Marks_trivial_customer_messages_as_not_useful()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        int isUseful = await ScalarIntAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "SELECT is_useful FROM messages WHERE id = 'm1';");
        isUseful.Should().Be(0);
    }

    [Fact]
    public async Task Marks_business_customer_messages_as_useful()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        int cancelIsUseful = await ScalarIntAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "SELECT is_useful FROM messages WHERE id = 'm2';");
        int billingIsUseful = await ScalarIntAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "SELECT is_useful FROM messages WHERE id = 'm4';");
        cancelIsUseful.Should().Be(1);
        billingIsUseful.Should().Be(1);
    }

    [Fact]
    public async Task Marks_bot_messages_as_not_useful()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        int isUseful = await ScalarIntAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "SELECT is_useful FROM messages WHERE id = 'm3';");
        isUseful.Should().Be(0);
    }

    [Fact]
    public async Task Persists_cleaned_message_text()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        string text = await ScalarStringAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "SELECT text FROM messages WHERE id = 'm1';");
        text.Should().Be("Oi");
    }

    [Fact]
    public async Task ImportAsync_generates_samples_for_useful_messages()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        int count = await CountAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "samples", "1 = $value", 1);
        count.Should().Be(2);
    }

    [Fact]
    public async Task ImportAsync_does_not_generate_samples_for_non_useful_messages()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, null, CancellationToken.None);

        int count = await CountAsync(context.Paths.GetProjectDatabasePath(context.Project.Id), "samples", "message_id = $value", "m1");
        count.Should().Be(0);
    }

    [Fact]
    public async Task ImportAsync_reports_detecting_stage_with_real_detection_message()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);
        RecordingReporter reporter = new();

        await context.Service.ImportAsync(context.Project.Id, context.CsvPath, ImportSourceFormat.Csv, reporter, CancellationToken.None);

        reporter.Messages.Should().Contain("Detecting suggested intents...");
    }

    [Fact]
    public async Task ImportAsync_honors_cancellation_during_persist_loop()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);
        using CancellationTokenSource cts = new();
        CancellingReporter reporter = new(progress =>
        {
            if (progress >= 40)
            {
                cts.Cancel();
            }
        });

        Func<Task> act = () => context.Service.ImportAsync(
            context.Project.Id,
            context.CsvPath,
            ImportSourceFormat.Csv,
            reporter,
            cts.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static async Task<TestContext> CreateContextAsync(TempDirectoryFixture fixture)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        RecentProjectsRepository recentProjects = new(paths);
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory databaseFactory = new(paths, secrets);
        ProjectRepository projectRepository = new(paths, recentProjects, new ProjectDatabaseEncryptionService(), secrets, databaseFactory);
        ProjectMetadata project = await projectRepository.CreateAsync("SecurePhone Demo", null, "pt-BR", "Digital protection", CancellationToken.None);
        JsonBusinessProfileRepository businessProfileRepository = new(paths);
        await businessProfileRepository.SaveAsync(project.Id, new BusinessProfile
        {
            Format = SchemaFormats.BusinessProfile,
            Version = SchemaFormats.BusinessProfileVersion,
            Business = new BusinessInfo
            {
                Id = project.Id,
                Name = project.Name,
                Industry = project.Industry ?? "digital protection",
                Language = project.Language ?? "pt-BR",
                Description = project.Description
            },
            Intents = [
                new IntentDefinition
                {
                    Id = "cancel_subscription",
                    Name = "Cancel subscription",
                    Description = "Cancelar protecao digital",
                    Examples = ["quero cancelar minha protecao digital", "cancelar assinatura"]
                },
                new IntentDefinition
                {
                    Id = "billing_issue",
                    Name = "Billing issue",
                    Description = "Problemas de cobranca",
                    Examples = ["fui cobrado duas vezes", "cobranca duplicada"]
                }
            ],
            Products = Array.Empty<BusinessProduct>(),
            Glossary = Array.Empty<GlossaryTerm>(),
            RoutingRules = Array.Empty<RoutingRule>()
        }, CancellationToken.None);
        string csvPath = Path.Combine(fixture.RootPath, "sample.csv");
        await File.WriteAllTextAsync(csvPath, """
            conversation_id,message_id,timestamp,sender,text,bot_intent,confidence,human_handoff,resolved
            conv_1,m1,2026-05-20T13:40:10Z,Customer,"   Oi   ",,,false,true
            conv_1,m2,2026-05-20T13:40:20Z,Customer,"Quero cancelar minha proteção digital",,,false,true
            conv_1,m3,2026-05-20T13:40:30Z,Bot,"Entendi. Posso ajudar com o cancelamento?",cancel_subscription,0.91,false,true
            conv_1,m4,2026-05-20T13:40:40Z,Customer,"Fui cobrado duas vezes",,,false,true
            """);
        ConversationImportService service = new(
            paths,
            new JsonConversationImporter(),
            new CsvConversationImporter(),
            new ConversationNormalizer(),
            new UsefulMessageFilter(),
            businessProfileRepository,
            new SampleGenerationService(new CompositeIntentDetector(new RuleBasedIntentDetector(), new SimilarityBasedIntentDetector())),
            databaseFactory);

        return new TestContext(paths, project, csvPath, service);
    }

    private static async Task<int> CountAsync(string dbPath, string tableName, string whereClause, object value)
    {
        await using SqliteConnection connection = new($"Data Source={dbPath}");
        await connection.OpenAsync();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {tableName} WHERE {whereClause};";
        command.Parameters.AddWithValue("$value", value);
        object? result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    private static async Task<string> ScalarStringAsync(string dbPath, string sql)
    {
        await using SqliteConnection connection = new($"Data Source={dbPath}");
        await connection.OpenAsync();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        object? result = await command.ExecuteScalarAsync();
        return result?.ToString() ?? string.Empty;
    }

    private static async Task<int> ScalarIntAsync(string dbPath, string sql)
    {
        await using SqliteConnection connection = new($"Data Source={dbPath}");
        await connection.OpenAsync();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        object? result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    private sealed record TestContext(
        LocalAppDataPathProvider Paths,
        ProjectMetadata Project,
        string CsvPath,
        ConversationImportService Service);

    private sealed class RecordingReporter : IImportProgressReporter
    {
        public List<ImportStage> Stages { get; } = new();
        public List<string> Messages { get; } = new();

        public void ReportStage(ImportStage stage, string message)
        {
            Stages.Add(stage);
            Messages.Add(message);
        }

        public void ReportProgress(int percent, string message)
        {
        }
    }

    private sealed class CancellingReporter : IImportProgressReporter
    {
        private readonly Action<int> onProgress;

        public CancellingReporter(Action<int> onProgress)
        {
            this.onProgress = onProgress;
        }

        public void ReportStage(ImportStage stage, string message)
        {
        }

        public void ReportProgress(int percent, string message)
        {
            onProgress(percent);
        }
    }
}
