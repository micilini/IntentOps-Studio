using FluentAssertions;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Tests.Persistence;

public sealed class ProjectDashboardRepositoryTests
{
    [Fact]
    public async Task Returns_zero_snapshot_for_new_project()
    {
        using TempDirectoryFixture fixture = new();
        ProjectDashboardRepository repository = CreateRepository(fixture);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.ImportCount.Should().Be(0);
        snapshot.MessageCount.Should().Be(0);
        snapshot.HasDataset.Should().BeFalse();
    }

    [Fact]
    public async Task Counts_imports_conversations_messages()
    {
        using TempDirectoryFixture fixture = new();
        ProjectDashboardRepository repository = await CreateSeededRepositoryAsync(fixture);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.ImportCount.Should().Be(1);
        snapshot.ConversationCount.Should().Be(1);
        snapshot.MessageCount.Should().Be(2);
    }

    [Fact]
    public async Task Counts_customer_messages()
    {
        using TempDirectoryFixture fixture = new();
        ProjectDashboardRepository repository = await CreateSeededRepositoryAsync(fixture);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.CustomerMessageCount.Should().Be(1);
    }

    [Fact]
    public async Task Counts_useful_messages()
    {
        using TempDirectoryFixture fixture = new();
        ProjectDashboardRepository repository = await CreateSeededRepositoryAsync(fixture);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.UsefulMessageCount.Should().Be(1);
    }

    [Fact]
    public async Task Counts_samples_and_reviewed_samples()
    {
        using TempDirectoryFixture fixture = new();
        ProjectDashboardRepository repository = await CreateSeededRepositoryAsync(fixture);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.SampleCount.Should().Be(2);
        snapshot.ReviewedSampleCount.Should().Be(1);
    }

    [Fact]
    public async Task Loads_latest_evaluation_metrics_for_active_model()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        ProjectDashboardRepository repository = await CreateSeededRepositoryAsync(fixture);
        await CreateModelFilesAsync(paths, "project-a", "model_1");

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.HasEvaluation.Should().BeTrue();
        snapshot.LatestAccuracy.Should().Be(0.8);
        snapshot.LatestMacroF1.Should().Be(0.7);
    }

    [Fact]
    public async Task Ignores_evaluations_when_model_was_deleted()
    {
        using TempDirectoryFixture fixture = new();
        ProjectDashboardRepository repository = await CreateSeededRepositoryAsync(fixture);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.HasModel.Should().BeFalse();
        snapshot.HasEvaluation.Should().BeFalse();
        snapshot.LatestAccuracy.Should().BeNull();
        snapshot.LatestMacroF1.Should().BeNull();
    }

    [Fact]
    public async Task Detects_dataset_file()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        Directory.CreateDirectory(paths.GetProjectDatasetsDirectory("project-a"));
        await File.WriteAllTextAsync(Path.Combine(paths.GetProjectDatasetsDirectory("project-a"), "dataset.json"), "{}");
        ProjectDashboardRepository repository = CreateRepository(paths);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.HasDataset.Should().BeTrue();
    }

    [Fact]
    public async Task Detects_model_file()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        await CreateModelFilesAsync(paths, "project-a", "model_1");
        ProjectDashboardRepository repository = CreateRepository(paths);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.HasModel.Should().BeTrue();
    }

    [Fact]
    public async Task Detects_reports()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        Directory.CreateDirectory(paths.GetProjectReportsDirectory("project-a"));
        await File.WriteAllTextAsync(Path.Combine(paths.GetProjectReportsDirectory("project-a"), "report.html"), "");
        ProjectDashboardRepository repository = CreateRepository(paths);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.HasReports.Should().BeTrue();
    }

    [Fact]
    public async Task Detects_recommendations_only_when_model_exists()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        await CreateModelFilesAsync(paths, "project-a", "model_1");
        Directory.CreateDirectory(paths.GetProjectRecommendationsDirectory("project-a"));
        await File.WriteAllTextAsync(Path.Combine(paths.GetProjectRecommendationsDirectory("project-a"), "recommendations.json"), "");
        ProjectDashboardRepository repository = CreateRepository(paths);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.HasRecommendations.Should().BeTrue();
    }

    [Fact]
    public async Task Ignores_recommendations_when_model_was_deleted()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        Directory.CreateDirectory(paths.GetProjectRecommendationsDirectory("project-a"));
        await File.WriteAllTextAsync(Path.Combine(paths.GetProjectRecommendationsDirectory("project-a"), "recommendations.json"), "");
        ProjectDashboardRepository repository = CreateRepository(paths);

        ProjectDashboardSnapshot snapshot = await repository.GetSnapshotAsync("project-a", CancellationToken.None);

        snapshot.HasModel.Should().BeFalse();
        snapshot.HasRecommendations.Should().BeFalse();
    }

    private static ProjectDashboardRepository CreateRepository(TempDirectoryFixture fixture)
    {
        return CreateRepository(new LocalAppDataPathProvider(fixture.RootPath));
    }

    private static ProjectDashboardRepository CreateRepository(LocalAppDataPathProvider paths)
    {
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory databaseFactory = new(paths, secrets);
        return new ProjectDashboardRepository(paths, databaseFactory);
    }

    private static async Task<ProjectDashboardRepository> CreateSeededRepositoryAsync(TempDirectoryFixture fixture)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        SqliteProjectDatabase database = new(paths.GetProjectDatabasePath("project-a"));
        await database.EnsureCreatedAsync(CancellationToken.None);
        await using SqliteConnection connection = database.OpenConnection();
        await ExecuteAsync(connection, "INSERT INTO imports (id, source_path, source_format, imported_at, conversation_count, message_count) VALUES ('import_1', 'source.csv', 'csv', '2026-05-24T00:00:00Z', 1, 2);");
        await ExecuteAsync(connection, "INSERT INTO conversations (id, import_id) VALUES ('conv_1', 'import_1');");
        await ExecuteAsync(connection, "INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful) VALUES ('m1', 'conv_1', '2026-05-24T00:00:00Z', 'customer', 'hello', 1);");
        await ExecuteAsync(connection, "INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful) VALUES ('m2', 'conv_1', '2026-05-24T00:00:00Z', 'bot', 'hello', 0);");
        await ExecuteAsync(connection, "INSERT INTO samples (id, message_id, text, reviewed_by_human, review_action) VALUES ('sample_1', 'm1', 'hello', 1, 'confirmed');");
        await ExecuteAsync(connection, "INSERT INTO samples (id, message_id, text, reviewed_by_human) VALUES ('sample_2', 'm2', 'hello', 0);");
        await ExecuteAsync(connection, "INSERT INTO evaluations (id, model_id, created_at, accuracy, macro_f1, micro_f1, log_loss) VALUES ('eval_1', 'model_1', '2026-05-24T00:00:00Z', 0.8, 0.7, 0.8, 0.4);");
        return CreateRepository(paths);
    }

    private static async Task CreateModelFilesAsync(LocalAppDataPathProvider paths, string projectId, string modelId)
    {
        string directory = paths.GetProjectModelsDirectory(projectId);
        Directory.CreateDirectory(directory);

        await File.WriteAllTextAsync(Path.Combine(directory, $"{modelId}.zip"), "model bytes");
        string manifestJson = $$"""
        {
          "format": "intentops.model_manifest",
          "version": "1.0",
          "modelId": "{{modelId}}",
          "modelFamilyId": "family_1",
          "modelFamilyName": "Family 1",
          "displayName": "Family 1",
          "modelType": "mlnet-text-classification",
          "businessProfileId": "project-a",
          "datasetId": "dataset_1",
          "datasetDisplayName": "Dataset 1",
          "createdAt": "2026-05-24T00:00:00Z",
          "metrics": {
            "accuracy": 0.8,
            "macroF1": 0.7,
            "microF1": 0.8,
            "logLoss": 0.4,
            "confusionMatrix": [],
            "perIntentMetrics": []
          },
          "intents": ["course_info"]
        }
        """;

        await File.WriteAllTextAsync(Path.Combine(directory, $"{modelId}.manifest.json"), manifestJson);
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }
}
