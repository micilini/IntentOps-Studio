using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Datasets;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Tests.Datasets;

public sealed class DatasetBuilderTests
{
    [Fact]
    public async Task BuildAsync_only_includes_confirmed_and_corrected_samples()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        IntentDataset dataset = await context.Builder.BuildAsync(context.ProjectId, Profile(), new DatasetBuildOptions { MinExamplesPerIntent = 0 }, CancellationToken.None);

        dataset.Samples.Select(sample => sample.Intent).Should().BeEquivalentTo(["cancel_subscription", "billing_issue", "billing_issue", "billing_issue", "billing_issue", "billing_issue", "billing_issue"]);
    }

    [Fact]
    public async Task BuildAsync_excludes_unknown_discarded_and_unreviewed_samples()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        IntentDataset dataset = await context.Builder.BuildAsync(context.ProjectId, Profile(), new DatasetBuildOptions { MinExamplesPerIntent = 0 }, CancellationToken.None);

        dataset.Samples.Should().NotContain(sample => sample.Text.Contains("unknown", StringComparison.OrdinalIgnoreCase));
        dataset.Samples.Should().NotContain(sample => sample.Text.Contains("discarded", StringComparison.OrdinalIgnoreCase));
        dataset.Samples.Should().NotContain(sample => sample.Text.Contains("unreviewed", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task BuildAsync_drops_intents_below_minimum_when_option_is_enabled()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        IntentDataset dataset = await context.Builder.BuildAsync(context.ProjectId, Profile(), new DatasetBuildOptions { MinExamplesPerIntent = 5, DropIntentsBelowMinimum = true }, CancellationToken.None);

        dataset.Samples.Should().OnlyContain(sample => sample.Intent == "billing_issue");
    }

    [Fact]
    public async Task BuildAsync_keeps_intents_below_minimum_with_warning_when_drop_is_disabled()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        IntentDataset dataset = await context.Builder.BuildAsync(context.ProjectId, Profile(), new DatasetBuildOptions { MinExamplesPerIntent = 5 }, CancellationToken.None);

        dataset.Samples.Should().Contain(sample => sample.Intent == "cancel_subscription");
        context.Builder.LastWarnings.Should().Contain(warning => warning.IntentId == "cancel_subscription");
    }

    [Fact]
    public async Task BuildAsync_balances_classes_using_max_samples_per_intent()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        IntentDataset dataset = await context.Builder.BuildAsync(context.ProjectId, Profile(), new DatasetBuildOptions { MinExamplesPerIntent = 0, BalanceClasses = true, MaxSamplesPerIntent = 2 }, CancellationToken.None);

        dataset.Samples.GroupBy(sample => sample.Intent).Should().OnlyContain(group => group.Count() <= 2);
    }

    [Fact]
    public async Task BuildAsync_balances_classes_using_smallest_class_when_max_is_null()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        IntentDataset dataset = await context.Builder.BuildAsync(context.ProjectId, Profile(), new DatasetBuildOptions { MinExamplesPerIntent = 0, BalanceClasses = true }, CancellationToken.None);

        dataset.Samples.GroupBy(sample => sample.Intent).Should().OnlyContain(group => group.Count() == 1);
    }

    [Fact]
    public async Task BuildAsync_assigns_incremental_dataset_id()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);
        string firstId = $"dataset_{DateTimeOffset.UtcNow:yyyy_MM_dd}_001";
        Directory.CreateDirectory(context.Paths.GetProjectDatasetsDirectory(context.ProjectId));
        await File.WriteAllTextAsync(Path.Combine(context.Paths.GetProjectDatasetsDirectory(context.ProjectId), $"{firstId}.json"), "{}");

        IntentDataset dataset = await context.Builder.BuildAsync(context.ProjectId, Profile(), new DatasetBuildOptions { MinExamplesPerIntent = 0 }, CancellationToken.None);

        dataset.DatasetId.Should().EndWith("_002");
    }

    [Fact]
    public async Task BuildAsync_deduplicates_same_text_and_intent()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        IntentDataset dataset = await context.Builder.BuildAsync(context.ProjectId, Profile(), new DatasetBuildOptions { MinExamplesPerIntent = 0 }, CancellationToken.None);

        dataset.Samples.Count(sample => sample.Text == "Fui cobrado duas vezes" && sample.Intent == "billing_issue").Should().Be(1);
    }

    private static async Task<TestContext> CreateContextAsync(TempDirectoryFixture fixture)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        string projectId = "project_1";
        SqliteProjectDatabase database = new(paths.GetProjectDatabasePath(projectId));
        await database.EnsureCreatedAsync(CancellationToken.None);
        await using SqliteConnection connection = database.OpenConnection();
        await ExecuteAsync(connection, "INSERT INTO imports (id, source_path, source_format, imported_at, conversation_count, message_count) VALUES ('import_1', 'source.csv', 'csv', '2026-05-24T00:00:00Z', 1, 12);");
        await ExecuteAsync(connection, "INSERT INTO conversations (id, import_id) VALUES ('conv_1', 'import_1');");
        for (int index = 1; index <= 11; index++)
        {
            await ExecuteAsync(connection, $"INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful) VALUES ('m{index}', 'conv_1', '2026-05-24T00:00:{index:D2}Z', 'customer', 'text {index}', 1);");
        }

        await InsertSampleAsync(connection, "s1", "m1", "Quero cancelar", "cancel_subscription", "confirmed");
        await InsertSampleAsync(connection, "s2", "m2", "Fui cobrado duas vezes", "billing_issue", "confirmed");
        await InsertSampleAsync(connection, "s3", "m3", "Fui cobrado duas vezes", "billing_issue", "confirmed");
        await InsertSampleAsync(connection, "s4", "m4", "Cobranca duplicada", "billing_issue", "corrected");
        await InsertSampleAsync(connection, "s5", "m5", "Fatura errada", "billing_issue", "confirmed");
        await InsertSampleAsync(connection, "s6", "m6", "Valor indevido", "billing_issue", "confirmed");
        await InsertSampleAsync(connection, "s7", "m7", "Cobrado novamente", "billing_issue", "confirmed");
        await InsertSampleAsync(connection, "s8", "m8", "Debito duplicado", "billing_issue", "confirmed");
        await InsertSampleAsync(connection, "s9", "m9", "unknown sample", "billing_issue", "unknown");
        await InsertSampleAsync(connection, "s10", "m10", "discarded sample", "billing_issue", "discarded");
        await ExecuteAsync(connection, "INSERT INTO samples (id, message_id, text, suggested_source, reviewed_by_human) VALUES ('s11', 'm11', 'unreviewed sample', 'none', 0);");

        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory factory = new(paths, secrets);
        return new TestContext(projectId, paths, new DatasetBuilder(paths, new DatasetIdGenerator(paths), factory));
    }

    private static async Task InsertSampleAsync(SqliteConnection connection, string id, string messageId, string text, string intent, string action)
    {
        await ExecuteAsync(connection, $"INSERT INTO samples (id, message_id, text, suggested_source, confirmed_intent, reviewed_by_human, review_action, reviewed_at) VALUES ('{id}', '{messageId}', '{text}', 'rule', '{intent}', 1, '{action}', '2026-05-24T00:00:00Z');");
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static BusinessProfile Profile()
    {
        return new BusinessProfile
        {
            Format = SchemaFormats.BusinessProfile,
            Version = SchemaFormats.BusinessProfileVersion,
            Business = new BusinessInfo
            {
                Id = "business_1",
                Name = "Business",
                Industry = "Support",
                Language = "pt-BR"
            }
        };
    }

    private sealed record TestContext(string ProjectId, LocalAppDataPathProvider Paths, DatasetBuilder Builder);
}
