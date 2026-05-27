using FluentAssertions;
using IntentOps.Core.Recommendations;

namespace IntentOps.Core.Tests.Recommendations;

public sealed class GlossarySuggestionDetectorTests
{
    [Fact]
    public async Task Suggests_glossary_update_for_recurrent_unknown_terms()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        GlossarySuggestionDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        recommendations.Should().Contain(item => item.Title.Contains("chargeback", StringComparison.Ordinal));
        context.Dispose();
    }

    [Fact]
    public async Task Does_not_suggest_terms_already_in_glossary()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        GlossarySuggestionDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        recommendations.Should().NotContain(item => item.Title.Contains("assinatura", StringComparison.Ordinal));
        context.Dispose();
    }

    [Fact]
    public async Task Ignores_short_tokens_and_stopwords()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        GlossarySuggestionDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        recommendations.Should().NotContain(item => item.Title.Contains("quero", StringComparison.Ordinal));
        context.Dispose();
    }

    [Fact]
    public async Task Limits_number_of_glossary_recommendations()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        GlossarySuggestionDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        recommendations.Should().HaveCountLessThanOrEqualTo(10);
        context.Dispose();
    }

    private static GlossarySuggestionDetector CreateDetector(RecommendationTestContext context)
    {
        RecommendationTextAnalyzer analyzer = new();
        return new GlossarySuggestionDetector(context.CreateSampleRepository(), analyzer, new RecommendationIdGenerator(analyzer));
    }
}
