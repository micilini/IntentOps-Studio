using FluentAssertions;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Evaluation;
using IntentOps.Core.Persistence;
using IntentOps.Core.Recommendations;
using IntentOps.Core.Reports;
using IntentOps.Core.Tests.TestInfrastructure;
using IntentOps.Core.Training;
using Microsoft.Data.Sqlite;

namespace IntentOps.Core.Tests.Reports;

public sealed class HtmlReportRendererTests
{
    [Fact]
    public async Task RenderImportAnalysisAsync_writes_single_html_file()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        ReportGenerationResult result = await context.Renderer.RenderImportAnalysisAsync(context.ProjectId, CancellationToken.None);

        File.Exists(result.FilePath).Should().BeTrue();
        Directory.EnumerateFiles(context.Paths.GetProjectReportsDirectory(context.ProjectId), "*.html").Should().ContainSingle();
    }

    [Fact]
    public async Task RenderImportAnalysisAsync_includes_app_version()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        ReportGenerationResult result = await context.Renderer.RenderImportAnalysisAsync(context.ProjectId, CancellationToken.None);

        string html = await File.ReadAllTextAsync(result.FilePath);
        html.Should().Contain("v1.0.0");
    }

    [Fact]
    public async Task RenderImportAnalysisAsync_includes_inline_css()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        ReportGenerationResult result = await context.Renderer.RenderImportAnalysisAsync(context.ProjectId, CancellationToken.None);

        string html = await File.ReadAllTextAsync(result.FilePath);
        html.Should().Contain("<style>");
        html.Should().Contain("#0B1020");
    }

    [Fact]
    public async Task RenderImportAnalysisAsync_does_not_include_external_links()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);

        ReportGenerationResult result = await context.Renderer.RenderImportAnalysisAsync(context.ProjectId, CancellationToken.None);

        string html = await File.ReadAllTextAsync(result.FilePath);
        html.Should().NotContain("<script");
        html.Should().NotContain("http://");
        html.Should().NotContain("https://");
        html.Should().NotContain("<link");
    }

    [Fact]
    public async Task ListRecentAsync_returns_html_reports_ordered_by_created_desc()
    {
        using TempDirectoryFixture fixture = new();
        TestContext context = await CreateContextAsync(fixture);
        await context.Renderer.RenderImportAnalysisAsync(context.ProjectId, CancellationToken.None);
        await Task.Delay(1100);
        await context.Renderer.RenderDatasetAsync(context.ProjectId, CancellationToken.None);

        IReadOnlyList<ReportGenerationResult> recent = await context.Renderer.ListRecentAsync(context.ProjectId, CancellationToken.None);

        recent.Should().HaveCount(2);
        recent[0].FileName.Should().StartWith("dataset-");
    }

    private static async Task<TestContext> CreateContextAsync(TempDirectoryFixture fixture)
    {
        LocalAppDataPathProvider paths = new(fixture.RootPath);
        RecentProjectsRepository recent = new(paths);
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory factory = new(paths, secrets);
        ProjectRepository projectRepository = new(paths, recent, new ProjectDatabaseEncryptionService(), secrets, factory);
        ProjectMetadata project = await projectRepository.CreateAsync("Report Demo", "Demo", "pt-BR", "Support", CancellationToken.None);
        SqliteProjectDatabase database = new(paths.GetProjectDatabasePath(project.Id));
        await using SqliteConnection connection = database.OpenConnection();
        await ExecuteAsync(connection, "INSERT INTO imports (id, source_path, source_format, imported_at, conversation_count, message_count) VALUES ('import_1', '<script>x</script>', 'csv', '2026-05-24T00:00:00Z', 1, 1);");
        await ExecuteAsync(connection, "INSERT INTO conversations (id, import_id) VALUES ('conv_1', 'import_1');");
        await ExecuteAsync(connection, "INSERT INTO messages (id, conversation_id, timestamp, sender, text, is_useful) VALUES ('m1', 'conv_1', '2026-05-24T00:00:00Z', 'customer', 'hello', 1);");
        await ExecuteAsync(connection, "INSERT INTO samples (id, message_id, text, suggested_intent, suggested_confidence, suggested_source, reviewed_by_human) VALUES ('sample_m1', 'm1', 'hello', 'greeting', 0.9, 'rule', 0);");
        HtmlReportRenderer renderer = CreateRenderer(paths, projectRepository);
        return new TestContext(project.Id, paths, renderer);
    }

    private static HtmlReportRenderer CreateRenderer(LocalAppDataPathProvider paths, ProjectRepository projectRepository)
    {
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory factory = new(paths, secrets);
        EvaluationRepository evaluationRepository = new(paths, new EvaluationIdGenerator(), factory);
        SampleRepository sampleRepository = new(factory);
        RecommendationTextAnalyzer analyzer = new();
        RecommendationIdGenerator idGenerator = new(analyzer);
        IRecommendationsEngine engine = new RecommendationsEngine(
            new GapDetector(sampleRepository),
            new WeakIntentDetector(evaluationRepository, idGenerator),
            new HandoffCandidateDetector(sampleRepository, analyzer, idGenerator),
            new GlossarySuggestionDetector(sampleRepository, analyzer, idGenerator));
        ReportDataRepository dataRepository = new(paths, projectRepository, evaluationRepository, engine, new ModelHistoryRepository(paths), factory);
        return new HtmlReportRenderer(paths, dataRepository, new ReportTemplateProvider(), new ReportFileNameBuilder(), new ImportAnalysisReportBuilder(), new DatasetReportBuilder(), new EvaluationReportBuilder(), new RecommendationsReportBuilder(), new ReportRecentFileScanner());
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync();
    }

    private sealed record TestContext(string ProjectId, LocalAppDataPathProvider Paths, HtmlReportRenderer Renderer);
}
