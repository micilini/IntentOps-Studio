using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Core.Recommendations;

namespace IntentOps.Core.Tests.Recommendations;

public sealed class HandoffCandidateDetectorTests
{
    [Fact]
    public async Task Suggests_handoff_rule_for_critical_low_confidence_samples()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        HandoffCandidateDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, CancellationToken.None);

        recommendations.Should().Contain(item => item.Type == RecommendationType.HandoffRule && item.EvidenceCount >= 2);
        context.Dispose();
    }

    [Fact]
    public async Task Uses_critical_severity_for_fraud_or_theft_terms()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        HandoffCandidateDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, CancellationToken.None);

        recommendations.Should().Contain(item => item.Severity == RecommendationSeverity.Critical && item.Title.Contains("fraude", StringComparison.Ordinal));
        context.Dispose();
    }

    [Fact]
    public async Task Uses_high_severity_for_billing_cancel_or_human_terms()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        HandoffCandidateDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, CancellationToken.None);

        recommendations.Should().Contain(item => item.Severity == RecommendationSeverity.High && item.Title.Contains("reembolso", StringComparison.Ordinal));
        context.Dispose();
    }

    [Fact]
    public async Task Does_not_suggest_handoff_for_high_confidence_non_critical_samples()
    {
        RecommendationTestContext context = await RecommendationTestContext.CreateAsync();
        HandoffCandidateDetector detector = CreateDetector(context);

        var recommendations = await detector.DetectAsync(context.ProjectId, CancellationToken.None);

        recommendations.Should().NotContain(item => item.SampleTexts.Contains("quero cancelar assinatura"));
        context.Dispose();
    }

    private static HandoffCandidateDetector CreateDetector(RecommendationTestContext context)
    {
        RecommendationTextAnalyzer analyzer = new();
        return new HandoffCandidateDetector(context.CreateSampleRepository(), analyzer, new RecommendationIdGenerator(analyzer));
    }
}
