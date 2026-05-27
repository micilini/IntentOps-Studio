using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;
using IntentOps.Core.Recommendations;

namespace IntentOps.Core.Tests.Recommendations;

public sealed class RecommendationsEngineTests
{
    [Fact]
    public async Task Combines_recommendations_from_all_detectors()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        await context.SaveEvaluationAsync();
        RecommendationsEngine engine = CreateEngine(context);

        RecommendationsReport report = await engine.GenerateAsync(context.ProjectId, context.Profile, CancellationToken.None);

        report.Recommendations.Should().Contain(item => item.Type == RecommendationType.ImproveIntent);
        report.Recommendations.Should().Contain(item => item.Type == RecommendationType.HandoffRule);
        report.Recommendations.Should().Contain(item => item.Type == RecommendationType.GlossaryUpdate);
        context.Dispose();
    }

    [Fact]
    public async Task Sorts_by_severity_then_type_then_title()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        await context.SaveEvaluationAsync();
        RecommendationsEngine engine = CreateEngine(context);

        RecommendationsReport report = await engine.GenerateAsync(context.ProjectId, context.Profile, CancellationToken.None);

        report.Recommendations.First().Severity.Should().Be(RecommendationSeverity.Critical);
        context.Dispose();
    }

    [Fact]
    public async Task Does_not_generate_duplicate_recommendations()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        await context.SaveEvaluationAsync();
        RecommendationsEngine engine = CreateEngine(context);

        RecommendationsReport report = await engine.GenerateAsync(context.ProjectId, context.Profile, CancellationToken.None);

        report.Recommendations.Select(item => item.Id).Should().OnlyHaveUniqueItems();
        context.Dispose();
    }

    [Fact]
    public async Task Returns_empty_report_when_no_signals_exist()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        BusinessProfile profile = new()
        {
            Format = context.Profile.Format,
            Version = context.Profile.Version,
            Business = context.Profile.Business,
            Intents = [new IntentDefinition { Id = "healthy", Name = "Healthy", Examples = ["one", "two", "three", "four", "five"] }]
        };
        SqliteProjectDatabase database = new(context.Paths.GetProjectDatabasePath("empty-project"));
        await database.EnsureCreatedAsync(CancellationToken.None);
        RecommendationsEngine engine = CreateEngine(context);

        RecommendationsReport report = await engine.GenerateAsync("empty-project", profile, CancellationToken.None);

        report.Recommendations.Should().BeEmpty();
        context.Dispose();
    }

    [Fact]
    public async Task Fills_project_id_project_name_and_created_at()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        RecommendationsEngine engine = CreateEngine(context);

        RecommendationsReport report = await engine.GenerateAsync(context.ProjectId, context.Profile, CancellationToken.None);

        report.ProjectId.Should().Be(context.ProjectId);
        report.ProjectName.Should().Be(context.Profile.Business.Name);
        report.CreatedAt.Should().BeAfter(DateTimeOffset.UtcNow.AddMinutes(-1));
        context.Dispose();
    }

    private static RecommendationsEngine CreateEngine(RecommendationTestContext context)
    {
        RecommendationTextAnalyzer analyzer = new();
        RecommendationIdGenerator idGenerator = new(analyzer);
        return new RecommendationsEngine(
            new GapDetector(context.CreateSampleRepository()),
            new WeakIntentDetector(context.CreateEvaluationRepository(), idGenerator),
            new HandoffCandidateDetector(context.CreateSampleRepository(), analyzer, idGenerator),
            new GlossarySuggestionDetector(context.CreateSampleRepository(), analyzer, idGenerator));
    }
}
