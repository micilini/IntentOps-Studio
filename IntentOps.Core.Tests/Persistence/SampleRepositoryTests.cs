using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Tests.Persistence;

public sealed class SampleRepositoryTests
{
    [Fact]
    public async Task ListAsync_returns_samples_joining_source_conversation_id()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter(), CancellationToken.None);

        page.Items.Should().Contain(sample => sample.Id == "sample_m1" && sample.SourceConversationId == "conv_1");
    }

    [Fact]
    public async Task ListAsync_respects_text_search_filter()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter { TextSearch = "cancelar" }, CancellationToken.None);

        page.Items.Should().ContainSingle();
        page.Items[0].Id.Should().Be("sample_m1");
    }

    [Fact]
    public async Task ListAsync_respects_intent_filter_using_confirmed_or_suggested_intent()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter { IntentId = "billing_issue" }, CancellationToken.None);

        page.Items.Select(sample => sample.Id).Should().BeEquivalentTo(["sample_m2", "sample_m3"]);
    }

    [Fact]
    public async Task ListAsync_respects_confidence_range()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter { MinConfidence = 0.8, MaxConfidence = 1.0 }, CancellationToken.None);

        page.Items.Select(sample => sample.Id).Should().Contain("sample_m1");
        page.Items.Should().OnlyContain(sample => sample.SuggestedConfidence >= 0.8);
    }

    [Fact]
    public async Task ListAsync_respects_source_filter()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter { Source = IntentDetectionSource.Similarity }, CancellationToken.None);

        page.Items.Should().ContainSingle();
        page.Items[0].Id.Should().Be("sample_m2");
    }

    [Fact]
    public async Task ListAsync_respects_status_filter_unreviewed()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter { Status = ReviewStatus.Unreviewed }, CancellationToken.None);

        page.Items.Should().ContainSingle();
        page.Items[0].Id.Should().Be("sample_m1");
    }

    [Fact]
    public async Task ListAsync_respects_status_filter_confirmed()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter { Status = ReviewStatus.Confirmed }, CancellationToken.None);

        page.Items.Should().ContainSingle();
        page.Items[0].Id.Should().Be("sample_m2");
    }

    [Fact]
    public async Task ListAsync_applies_limit_and_offset()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter { Limit = 1, Offset = 1 }, CancellationToken.None);

        page.Items.Should().ContainSingle();
        page.TotalCount.Should().Be(5);
    }

    [Fact]
    public async Task ListAsync_returns_total_count_when_offset_is_beyond_last_page()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(
            context.ProjectId,
            new SampleFilter { Limit = 2, Offset = 999 },
            CancellationToken.None);

        page.Items.Should().BeEmpty();
        page.TotalCount.Should().Be(5);
        page.Offset.Should().Be(999);
        page.Limit.Should().Be(2);
    }

    [Fact]
    public async Task ListAsync_returns_zero_total_when_filter_matches_no_samples()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SamplePage page = await context.Repository.ListAsync(
            context.ProjectId,
            new SampleFilter { TextSearch = "does-not-exist" },
            CancellationToken.None);

        page.Items.Should().BeEmpty();
        page.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task CountAsync_returns_filtered_count()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        int count = await context.Repository.CountAsync(context.ProjectId, new SampleFilter { Source = IntentDetectionSource.Rule }, CancellationToken.None);

        count.Should().Be(2);
    }

    [Fact]
    public async Task GetSummaryAsync_returns_all_status_counts()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        SampleReviewSummary summary = await context.Repository.GetSummaryAsync(context.ProjectId, CancellationToken.None);

        summary.Total.Should().Be(5);
        summary.Unreviewed.Should().Be(1);
        summary.Confirmed.Should().Be(1);
        summary.Corrected.Should().Be(1);
        summary.Unknown.Should().Be(1);
        summary.Discarded.Should().Be(1);
        summary.Reviewed.Should().Be(4);
    }

    [Fact]
    public async Task UpdateReviewAsync_persists_confirmed_intent()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Repository.UpdateReviewAsync(context.ProjectId, "sample_m1", ReviewAction.Confirmed, "cancel_subscription", CancellationToken.None);

        SampleRecord sample = await LoadSampleAsync(context, "sample_m1");
        sample.ReviewedByHuman.Should().BeTrue();
        sample.ReviewAction.Should().Be(ReviewAction.Confirmed);
        sample.ConfirmedIntent.Should().Be("cancel_subscription");
    }

    [Fact]
    public async Task UpdateReviewAsync_persists_corrected_intent()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Repository.UpdateReviewAsync(context.ProjectId, "sample_m1", ReviewAction.Corrected, "billing_issue", CancellationToken.None);

        SampleRecord sample = await LoadSampleAsync(context, "sample_m1");
        sample.ReviewAction.Should().Be(ReviewAction.Corrected);
        sample.ConfirmedIntent.Should().Be("billing_issue");
    }

    [Fact]
    public async Task UpdateReviewAsync_marks_unknown_without_confirmed_intent()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Repository.UpdateReviewAsync(context.ProjectId, "sample_m1", ReviewAction.Unknown, null, CancellationToken.None);

        SampleRecord sample = await LoadSampleAsync(context, "sample_m1");
        sample.ReviewAction.Should().Be(ReviewAction.Unknown);
        sample.ConfirmedIntent.Should().BeNull();
    }

    [Fact]
    public async Task UpdateReviewAsync_marks_discarded_without_confirmed_intent()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Repository.UpdateReviewAsync(context.ProjectId, "sample_m1", ReviewAction.Discarded, null, CancellationToken.None);

        SampleRecord sample = await LoadSampleAsync(context, "sample_m1");
        sample.ReviewAction.Should().Be(ReviewAction.Discarded);
        sample.ConfirmedIntent.Should().BeNull();
    }

    [Fact]
    public async Task UpdateReviewBulkAsync_updates_all_sample_ids()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Repository.UpdateReviewBulkAsync(context.ProjectId, ["sample_m1", "sample_m5"], ReviewAction.Corrected, "billing_issue", CancellationToken.None);

        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter { Status = ReviewStatus.Corrected }, CancellationToken.None);
        page.Items.Select(sample => sample.Id).Should().Contain(["sample_m1", "sample_m5"]);
    }

    [Fact]
    public async Task ConfirmSuggestedBulkAsync_sets_confirmed_intent_from_suggested_intent()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Repository.ConfirmSuggestedBulkAsync(context.ProjectId, ["sample_m1"], CancellationToken.None);

        SampleRecord sample = await LoadSampleAsync(context, "sample_m1");
        sample.ConfirmedIntent.Should().Be("cancel_subscription");
        sample.ReviewAction.Should().Be(ReviewAction.Confirmed);
    }

    [Fact]
    public async Task ConfirmSuggestedBulkAsync_ignores_samples_without_suggested_intent()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        await context.Repository.ConfirmSuggestedBulkAsync(context.ProjectId, ["sample_m5"], CancellationToken.None);

        SampleRecord sample = await LoadSampleAsync(context, "sample_m5");
        sample.ReviewedByHuman.Should().BeTrue();
        sample.ReviewAction.Should().Be(ReviewAction.Discarded);
        sample.ConfirmedIntent.Should().BeNull();
    }

    [Fact]
    public async Task ConfirmSuggestedBulkAsync_batches_more_than_sqlite_parameter_limit()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);
        IReadOnlyList<string> ids = await InsertBulkSuggestedSamplesAsync(context, 1200);

        await context.Repository.ConfirmSuggestedBulkAsync(context.ProjectId, ids, CancellationToken.None);

        int confirmed = await CountSamplesAsync(context, "review_action = 'confirmed' AND confirmed_intent = 'billing_issue'");
        confirmed.Should().BeGreaterThanOrEqualTo(1200);
    }

    private static async Task<SampleRecord> LoadSampleAsync(TestContext context, string sampleId)
    {
        SamplePage page = await context.Repository.ListAsync(context.ProjectId, new SampleFilter(), CancellationToken.None);
        return page.Items.Single(sample => sample.Id == sampleId);
    }

    private static async Task<TestContext> CreateContextAsync(TempDirectoryFixture fixture)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        string projectId = "project_1";
        SqliteProjectDatabase database = new(paths.GetProjectDatabasePath(projectId));
        await database.EnsureCreatedAsync(CancellationToken.None);
        await using SqliteConnection connection = database.OpenConnection();
        await ExecuteAsync(connection, "INSERT INTO imports (id, source_path, source_format, imported_at, conversation_count, message_count) VALUES ('import_1', 'source.csv', 'csv', '2026-05-24T00:00:00Z', 1, 5);");
        await ExecuteAsync(connection, "INSERT INTO conversations (id, import_id) VALUES ('conv_1', 'import_1');");
        await InsertMessageAsync(connection, "m1", "Quero cancelar minha protecao");
        await InsertMessageAsync(connection, "m2", "Fui cobrado duas vezes");
        await InsertMessageAsync(connection, "m3", "Minha fatura veio errada");
        await InsertMessageAsync(connection, "m4", "Texto unknown");
        await InsertMessageAsync(connection, "m5", "sample sem sugestao");
        await InsertSampleAsync(connection, "sample_m1", "m1", "Quero cancelar minha protecao", "cancel_subscription", 0.91, "rule", null, 0, null);
        await InsertSampleAsync(connection, "sample_m2", "m2", "Fui cobrado duas vezes", "billing_issue", 0.72, "similarity", "billing_issue", 1, "confirmed");
        await InsertSampleAsync(connection, "sample_m3", "m3", "Minha fatura veio errada", "cancel_subscription", 0.62, "rule", "billing_issue", 1, "corrected");
        await InsertSampleAsync(connection, "sample_m4", "m4", "Texto unknown", null, null, "none", null, 1, "unknown");
        await InsertSampleAsync(connection, "sample_m5", "m5", "sample sem sugestao", null, null, "none", null, 1, "discarded");

        return new TestContext(projectId, paths.GetProjectDatabasePath(projectId), CreateSampleRepository(paths));
    }

    private static SampleRepository CreateSampleRepository(LocalAppDataPathProvider paths)
    {
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory factory = new(paths, secrets);
        return new SampleRepository(factory);
    }

    private static async Task InsertMessageAsync(SqliteConnection connection, string id, string text)
    {
        await ExecuteAsync(connection, $"INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful) VALUES ('{id}', 'conv_1', '2026-05-24T00:00:00Z', 'customer', '{text}', 1);");
    }

    private static async Task InsertSampleAsync(SqliteConnection connection, string id, string messageId, string text, string? suggestedIntent, double? confidence, string source, string? confirmedIntent, int reviewed, string? action)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO samples
                (id, message_id, text, suggested_intent, suggested_confidence, suggested_source, confirmed_intent, reviewed_by_human, review_action, reviewed_at)
            VALUES
                ($id, $messageId, $text, $suggestedIntent, $confidence, $source, $confirmedIntent, $reviewed, $action, $reviewedAt);
            """;
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$messageId", messageId);
        command.Parameters.AddWithValue("$text", text);
        command.Parameters.AddWithValue("$suggestedIntent", string.IsNullOrWhiteSpace(suggestedIntent) ? DBNull.Value : suggestedIntent);
        command.Parameters.AddWithValue("$confidence", confidence.HasValue ? confidence.Value : DBNull.Value);
        command.Parameters.AddWithValue("$source", source);
        command.Parameters.AddWithValue("$confirmedIntent", string.IsNullOrWhiteSpace(confirmedIntent) ? DBNull.Value : confirmedIntent);
        command.Parameters.AddWithValue("$reviewed", reviewed);
        command.Parameters.AddWithValue("$action", string.IsNullOrWhiteSpace(action) ? DBNull.Value : action);
        command.Parameters.AddWithValue("$reviewedAt", reviewed == 1 ? "2026-05-24T00:00:00Z" : DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<IReadOnlyList<string>> InsertBulkSuggestedSamplesAsync(TestContext context, int count)
    {
        List<string> ids = new(capacity: count);
        await using SqliteConnection connection = new($"Data Source={context.DatabasePath}");
        await connection.OpenAsync();
        await using SqliteTransaction transaction = connection.BeginTransaction();

        await using SqliteCommand messageCommand = connection.CreateCommand();
        messageCommand.Transaction = transaction;
        messageCommand.CommandText = """
            INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful)
            VALUES ($id, 'conv_1', '2026-05-24T00:00:00Z', 'customer', $text, 1);
            """;
        messageCommand.Parameters.AddWithValue("$id", string.Empty);
        messageCommand.Parameters.AddWithValue("$text", string.Empty);
        messageCommand.Prepare();

        await using SqliteCommand sampleCommand = connection.CreateCommand();
        sampleCommand.Transaction = transaction;
        sampleCommand.CommandText = """
            INSERT INTO samples
                (id, message_id, text, suggested_intent, suggested_confidence, suggested_source, reviewed_by_human)
            VALUES
                ($id, $messageId, $text, 'billing_issue', 0.8, 'rule', 0);
            """;
        sampleCommand.Parameters.AddWithValue("$id", string.Empty);
        sampleCommand.Parameters.AddWithValue("$messageId", string.Empty);
        sampleCommand.Parameters.AddWithValue("$text", string.Empty);
        sampleCommand.Prepare();

        for (int index = 0; index < count; index++)
        {
            string messageId = $"bulk_message_{index}";
            string sampleId = $"bulk_sample_{index}";
            string text = $"Bulk sample {index}";

            messageCommand.Parameters["$id"].Value = messageId;
            messageCommand.Parameters["$text"].Value = text;
            await messageCommand.ExecuteNonQueryAsync();

            sampleCommand.Parameters["$id"].Value = sampleId;
            sampleCommand.Parameters["$messageId"].Value = messageId;
            sampleCommand.Parameters["$text"].Value = text;
            await sampleCommand.ExecuteNonQueryAsync();

            ids.Add(sampleId);
        }

        await transaction.CommitAsync();
        return ids;
    }

    private static async Task<int> CountSamplesAsync(TestContext context, string whereClause)
    {
        await using SqliteConnection connection = new($"Data Source={context.DatabasePath}");
        await connection.OpenAsync();
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM samples WHERE {whereClause};";
        object? result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    private sealed record TestContext(string ProjectId, string DatabasePath, SampleRepository Repository);
}
