using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Evaluation;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Tests.Recommendations;

internal sealed class RecommendationTestContext
{
    private RecommendationTestContext(TempDirectoryFixture fixture, LocalAppDataPathProvider paths)
    {
        Fixture = fixture;
        Paths = paths;
        ProjectId = "project-a";
        Profile = CreateProfile();
    }

    public TempDirectoryFixture Fixture { get; }
    public LocalAppDataPathProvider Paths { get; }
    public string ProjectId { get; }
    public BusinessProfile Profile { get; }

    public static async Task<RecommendationTestContext> CreateAsync()
    {
        TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        RecommendationTestContext context = new(fixture, paths);
        SqliteProjectDatabase database = new(paths.GetProjectDatabasePath(context.ProjectId));
        await database.EnsureCreatedAsync(CancellationToken.None);
        await using SqliteConnection connection = database.OpenConnection();
        await ExecuteAsync(connection, "INSERT INTO imports (id, source_path, source_format, imported_at, conversation_count, message_count) VALUES ('import_1', 'source.csv', 'csv', '2026-05-24T00:00:00Z', 1, 8);");
        await ExecuteAsync(connection, "INSERT INTO conversations (id, import_id) VALUES ('conv_1', 'import_1');");
        await InsertSampleAsync(connection, "sample_unknown_1", "m1", "fraude no cartao preciso de humano", null, 0.31, "none", null, 1, "unknown");
        await InsertSampleAsync(connection, "sample_unknown_2", "m2", "fraude na conta preciso de atendente", null, 0.28, "none", null, 1, "unknown");
        await InsertSampleAsync(connection, "sample_low_1", "m3", "fui cobrado duas vezes quero reembolso", "billing_issue", 0.42, "similarity", null, 0, null);
        await InsertSampleAsync(connection, "sample_low_2", "m4", "cobranca indevida quero reembolso", "billing_issue", 0.49, "similarity", null, 0, null);
        await InsertSampleAsync(connection, "sample_gloss_1", "m5", "chargeback chargeback reembolso", null, 0.4, "none", null, 1, "unknown");
        await InsertSampleAsync(connection, "sample_gloss_2", "m6", "chargeback na fatura", null, 0.4, "none", null, 1, "unknown");
        await InsertSampleAsync(connection, "sample_gloss_3", "m7", "chargeback solicitado", null, 0.4, "none", null, 1, "unknown");
        await InsertSampleAsync(connection, "sample_good", "m8", "quero cancelar assinatura", "cancel_subscription", 0.92, "rule", "cancel_subscription", 1, "confirmed");
        return context;
    }

    public async Task SaveEvaluationAsync()
    {
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory factory = new(Paths, secrets);
        EvaluationRepository repository = new(Paths, new EvaluationIdGenerator(), factory);
        await repository.SaveAsync(ProjectId, "model-a", new EvaluationMetrics
        {
            Accuracy = 0.72,
            MacroF1 = 0.62,
            MicroF1 = 0.72,
            LogLoss = 0.8,
            PerIntentMetrics =
            [
                new PerIntentMetric { Intent = "cancel_subscription", Precision = 0.9, Recall = 0.9, F1 = 0.9, Support = 6, Status = "Strong" },
                new PerIntentMetric { Intent = "billing_issue", Precision = 0.5, Recall = 0.4, F1 = 0.44, Support = 3, Status = "Needs attention" }
            ]
        }, CancellationToken.None);
    }

    public SampleRepository CreateSampleRepository()
    {
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory factory = new(Paths, secrets);
        return new SampleRepository(factory);
    }

    public EvaluationRepository CreateEvaluationRepository()
    {
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory factory = new(Paths, secrets);
        return new EvaluationRepository(Paths, new EvaluationIdGenerator(), factory);
    }

    public void Dispose()
    {
        Fixture.Dispose();
    }

    private static BusinessProfile CreateProfile()
    {
        return new BusinessProfile
        {
            Format = SchemaFormats.BusinessProfile,
            Version = SchemaFormats.BusinessProfileVersion,
            Business = new BusinessInfo { Id = "project-a", Name = "Project A", Industry = "Support", Language = "pt-BR" },
            Intents =
            [
                new IntentDefinition { Id = "cancel_subscription", Name = "Cancel subscription", Examples = ["cancelar assinatura", "encerrar plano", "parar cobranca", "cancelar protecao", "desistir do servico"] },
                new IntentDefinition { Id = "billing_issue", Name = "Billing issue", Examples = ["cobranca duplicada"] }
            ],
            Glossary =
            [
                new GlossaryTerm { Term = "assinatura", Meaning = "Plano contratado" }
            ]
        };
    }

    private static async Task InsertSampleAsync(SqliteConnection connection, string sampleId, string messageId, string text, string? suggestedIntent, double? confidence, string source, string? confirmedIntent, int reviewed, string? action)
    {
        await ExecuteAsync(connection, $"INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful) VALUES ('{messageId}', 'conv_1', '2026-05-24T00:00:00Z', 'customer', $text, 1);", ("$text", text));
        await ExecuteAsync(connection, """
            INSERT INTO samples
                (id, message_id, text, suggested_intent, suggested_confidence, suggested_source, confirmed_intent, reviewed_by_human, review_action, reviewed_at)
            VALUES
                ($id, $messageId, $text, $suggestedIntent, $confidence, $source, $confirmedIntent, $reviewed, $action, $reviewedAt);
            """,
            ("$id", sampleId),
            ("$messageId", messageId),
            ("$text", text),
            ("$suggestedIntent", string.IsNullOrWhiteSpace(suggestedIntent) ? DBNull.Value : suggestedIntent),
            ("$confidence", confidence.HasValue ? confidence.Value : DBNull.Value),
            ("$source", source),
            ("$confirmedIntent", string.IsNullOrWhiteSpace(confirmedIntent) ? DBNull.Value : confirmedIntent),
            ("$reviewed", reviewed),
            ("$action", string.IsNullOrWhiteSpace(action) ? DBNull.Value : action),
            ("$reviewedAt", reviewed == 1 ? "2026-05-24T00:00:00Z" : DBNull.Value));
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql, params (string Name, object Value)[] parameters)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        foreach ((string name, object value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }
}
