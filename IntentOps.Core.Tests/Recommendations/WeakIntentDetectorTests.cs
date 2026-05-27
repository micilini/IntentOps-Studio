using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Core.Recommendations;

namespace IntentOps.Core.Tests.Recommendations;

public sealed class WeakIntentDetectorTests
{
    [Fact]
    public async Task Suggests_improve_intent_when_f1_is_low()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        await context.SaveEvaluationAsync();
        WeakIntentDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        recommendations.Should().Contain(item => item.Type == RecommendationType.ImproveIntent && item.RelatedIntentIds.Contains("billing_issue") && item.Reason.Contains("F1", StringComparison.Ordinal));
        context.Dispose();
    }

    [Fact]
    public async Task Suggests_improve_intent_when_support_is_low()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        await context.SaveEvaluationAsync();
        WeakIntentDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        recommendations.Should().Contain(item => item.Reason.Contains("support", StringComparison.Ordinal));
        context.Dispose();
    }

    [Fact]
    public async Task Suggests_improve_intent_when_business_profile_has_few_examples()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        WeakIntentDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        recommendations.Should().Contain(item => item.RelatedIntentIds.Contains("billing_issue") && item.Reason.Contains("few examples", StringComparison.Ordinal));
        context.Dispose();
    }

    [Fact]
    public async Task Does_not_generate_duplicate_recommendations_for_same_intent()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        await context.SaveEvaluationAsync();
        WeakIntentDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, context.Profile, CancellationToken.None);

        recommendations.Where(item => item.RelatedIntentIds.Contains("billing_issue")).Should().ContainSingle();
        context.Dispose();
    }

    [Fact]
    public async Task Returns_empty_when_metrics_and_examples_are_healthy()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        BusinessProfile profile = new()
        {
            Format = context.Profile.Format,
            Version = context.Profile.Version,
            Business = context.Profile.Business,
            Intents =
            [
                new IntentDefinition { Id = "healthy", Name = "Healthy", Examples = ["one", "two", "three", "four", "five"] }
            ]
        };
        await context.CreateEvaluationRepository().SaveAsync(context.ProjectId, "model-b", new EvaluationMetrics
        {
            Accuracy = 0.9,
            MacroF1 = 0.9,
            MicroF1 = 0.9,
            LogLoss = 0.1,
            PerIntentMetrics = [new PerIntentMetric { Intent = "healthy", Precision = 1, Recall = 1, F1 = 0.9, Support = 10 }]
        }, CancellationToken.None);
        WeakIntentDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, profile, CancellationToken.None);

        recommendations.Should().BeEmpty();
        context.Dispose();
    }

    private static WeakIntentDetector CreateDetector(RecommendationTestContext context)
    {
        RecommendationTextAnalyzer analyzer = new();
        return new WeakIntentDetector(context.CreateEvaluationRepository(), new RecommendationIdGenerator(analyzer));
    }
}
