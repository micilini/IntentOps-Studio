using FluentAssertions;
using IntentOps.Core.Recommendations;

namespace IntentOps.Core.Tests.Recommendations;

public sealed class GapDetectorTests
{
    [Fact]
    public async Task Detects_unknown_review_samples()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        GapDetector detector = new(context.CreateSampleRepository());

        var report = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        report.UnknownSamples.Should().Contain(gap => gap.Text.Contains("fraude", StringComparison.Ordinal));
        context.Dispose();
    }

    [Fact]
    public async Task Preserves_sample_text_and_confidence()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        GapDetector detector = new(context.CreateSampleRepository());

        var report = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        report.UnknownSamples.Should().Contain(gap => gap.Text == "fraude no cartao preciso de humano" && gap.Confidence == 0.31);
        context.Dispose();
    }

    [Fact]
    public async Task Returns_empty_report_when_no_unknown_samples_exist()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        await context.CreateSampleRepository().UpdateReviewBulkAsync(context.ProjectId, ["sample_unknown_1", "sample_unknown_2", "sample_gloss_1", "sample_gloss_2", "sample_gloss_3"], IntentOps.Contracts.Enums.ReviewAction.Discarded, null, CancellationToken.None);
        GapDetector detector = new(context.CreateSampleRepository());

        var report = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        report.UnknownSamples.Should().BeEmpty();
        context.Dispose();
    }

    [Fact]
    public async Task Writes_project_metadata_on_report()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        GapDetector detector = new(context.CreateSampleRepository());

        var report = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        report.ProjectId.Should().Be(context.ProjectId);
        report.ProjectName.Should().Be(context.Profile.Business.Name);
        report.CreatedAt.Should().BeAfter(DateTimeOffset.UtcNow.AddMinutes(-1));
        context.Dispose();
    }
}
