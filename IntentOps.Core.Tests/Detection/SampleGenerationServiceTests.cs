using System.Globalization;
using FluentAssertions;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Detection;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Tests.Detection;

public sealed class SampleGenerationServiceTests
{
    [Fact]
    public async Task GenerateSamplesForImportAsync_creates_sample_for_each_useful_message()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture, new FakeDetector(new IntentSuggestion
        {
            IntentId = "billing_issue",
            Confidence = 0.8,
            Source = IntentDetectionSource.Rule
        }));

        int generated = await GenerateAsync(context);

        generated.Should().Be(2);
        int samples = await CountSamplesAsync(context);
        samples.Should().Be(2);
    }

    [Fact]
    public async Task GenerateSamplesForImportAsync_ignores_non_useful_messages()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture, new FakeDetector(null));

        await GenerateAsync(context);

        int count = await ScalarIntAsync(context.Connection, context.Transaction, "SELECT COUNT(*) FROM samples WHERE message_id = 'm3';");
        count.Should().Be(0);
    }

    [Fact]
    public async Task GenerateSamplesForImportAsync_persists_suggested_intent_confidence_and_source()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture, new FakeDetector(new IntentSuggestion
        {
            IntentId = "billing_issue",
            Confidence = 0.82,
            Source = IntentDetectionSource.Similarity
        }));

        await GenerateAsync(context);

        string intent = await ScalarStringAsync(context.Connection, context.Transaction, "SELECT suggested_intent FROM samples WHERE message_id = 'm1';");
        double confidence = await ScalarDoubleAsync(context.Connection, context.Transaction, "SELECT suggested_confidence FROM samples WHERE message_id = 'm1';");
        string source = await ScalarStringAsync(context.Connection, context.Transaction, "SELECT suggested_source FROM samples WHERE message_id = 'm1';");
        intent.Should().Be("billing_issue");
        confidence.Should().BeApproximately(0.82, 0.0001);
        source.Should().Be("similarity");
    }

    [Fact]
    public async Task GenerateSamplesForImportAsync_creates_unknown_sample_when_detector_returns_null()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture, new FakeDetector(null));

        await GenerateAsync(context);

        string source = await ScalarStringAsync(context.Connection, context.Transaction, "SELECT suggested_source FROM samples WHERE message_id = 'm1';");
        object? intent = await ScalarAsync(context.Connection, context.Transaction, "SELECT suggested_intent FROM samples WHERE message_id = 'm1';");
        source.Should().Be("none");
        intent.Should().Be(DBNull.Value);
    }

    [Fact]
    public async Task GenerateSamplesForImportAsync_is_deterministic_for_same_message_id()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture, new FakeDetector(null));

        await GenerateAsync(context);
        await GenerateAsync(context);

        int count = await ScalarIntAsync(context.Connection, context.Transaction, "SELECT COUNT(*) FROM samples WHERE id = 'sample_m1';");
        count.Should().Be(1);
    }

    [Fact]
    public async Task GenerateSamplesForImportAsync_uses_prepared_detector_when_available()
    {
        using TempDirectoryFixture fixture = new();
        PreparedFakeDetector detector = new();
        TestContext context = await CreateContextAsync(fixture, detector);

        await GenerateAsync(context);

        detector.PrepareCalls.Should().Be(1);
        detector.DirectDetectCalls.Should().Be(0);
        detector.Prepared.DetectCalls.Should().Be(2);
    }

    private static async Task<int> GenerateAsync(TestContext context)
    {
        return await context.Service.GenerateSamplesForImportAsync(
            context.Connection,
            context.Transaction,
            "import_1",
            DetectionTestData.Profile(),
            null,
            CancellationToken.None);
    }

    private static async Task<int> CountSamplesAsync(TestContext context)
    {
        return await ScalarIntAsync(context.Connection, context.Transaction, "SELECT COUNT(*) FROM samples;");
    }

    private static async Task<TestContext> CreateContextAsync(TempDirectoryFixture fixture, IIntentDetector detector)
    {
        string dbPath = Path.Combine(fixture.RootPath, "intentops.db");
        SqliteProjectDatabase database = new(dbPath);
        await database.EnsureCreatedAsync(CancellationToken.None);
        SqliteConnection connection = database.OpenConnection();
        SqliteTransaction transaction = connection.BeginTransaction();
        await ExecuteAsync(connection, transaction, "INSERT INTO imports (id, source_path, source_format, imported_at, conversation_count, message_count) VALUES ('import_1', 'source.csv', 'csv', '2026-05-24T00:00:00Z', 1, 3);");
        await ExecuteAsync(connection, transaction, "INSERT INTO conversations (id, import_id) VALUES ('conv_1', 'import_1');");
        await ExecuteAsync(connection, transaction, "INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful) VALUES ('m1', 'conv_1', '2026-05-24T00:00:01Z', 'customer', 'Fui cobrado duas vezes', 1);");
        await ExecuteAsync(connection, transaction, "INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful) VALUES ('m2', 'conv_1', '2026-05-24T00:00:02Z', 'customer', 'Quero cancelar', 1);");
        await ExecuteAsync(connection, transaction, "INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful) VALUES ('m3', 'conv_1', '2026-05-24T00:00:03Z', 'bot', 'Obrigado', 0);");

        return new TestContext(connection, transaction, new SampleGenerationService(detector));
    }

    private static async Task ExecuteAsync(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<object?> ScalarAsync(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        return await command.ExecuteScalarAsync();
    }

    private static async Task<int> ScalarIntAsync(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        object? result = await ScalarAsync(connection, transaction, sql);
        return Convert.ToInt32(result);
    }

    private static async Task<double> ScalarDoubleAsync(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        object? result = await ScalarAsync(connection, transaction, sql);
        return result switch
        {
            double value => value,
            float value => value,
            decimal value => (double)value,
            int value => value,
            long value => value,
            _ => double.Parse(Convert.ToString(result, CultureInfo.InvariantCulture) ?? string.Empty, CultureInfo.InvariantCulture)
        };
    }

    private static async Task<string> ScalarStringAsync(SqliteConnection connection, SqliteTransaction transaction, string sql)
    {
        object? result = await ScalarAsync(connection, transaction, sql);
        return result?.ToString() ?? string.Empty;
    }

    private sealed record TestContext(SqliteConnection Connection, SqliteTransaction Transaction, SampleGenerationService Service);

    private sealed class FakeDetector : IIntentDetector
    {
        private readonly IntentSuggestion? suggestion;

        public FakeDetector(IntentSuggestion? suggestion)
        {
            this.suggestion = suggestion;
        }

        public IntentSuggestion? Detect(string text, BusinessProfile profile, IntentOps.Contracts.Options.DetectionOptions? options = null)
        {
            return suggestion;
        }
    }

    private sealed class PreparedFakeDetector : IBatchIntentDetector
    {
        public int PrepareCalls { get; private set; }
        public int DirectDetectCalls { get; private set; }
        public PreparedFake Prepared { get; } = new();

        public IPreparedIntentDetector Prepare(BusinessProfile profile, IntentOps.Contracts.Options.DetectionOptions? options = null)
        {
            PrepareCalls++;
            return Prepared;
        }

        public IntentSuggestion? Detect(string text, BusinessProfile profile, IntentOps.Contracts.Options.DetectionOptions? options = null)
        {
            DirectDetectCalls++;
            return new IntentSuggestion
            {
                IntentId = "direct",
                Confidence = 0.1,
                Source = IntentDetectionSource.Rule
            };
        }
    }

    private sealed class PreparedFake : IPreparedIntentDetector
    {
        public int DetectCalls { get; private set; }

        public IntentSuggestion? Detect(string text)
        {
            DetectCalls++;
            return new IntentSuggestion
            {
                IntentId = "billing_issue",
                Confidence = 0.8,
                Source = IntentDetectionSource.Similarity
            };
        }
    }
}
