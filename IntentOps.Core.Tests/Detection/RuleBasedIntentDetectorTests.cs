using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Detection;

namespace IntentOps.Core.Tests.Detection;

public sealed class RuleBasedIntentDetectorTests
{
    [Fact]
    public void Returns_intent_when_example_phrase_matches()
    {
        IntentSuggestion? suggestion = new RuleBasedIntentDetector().Detect("Quero cancelar minha protecao digital hoje", Profile());

        suggestion.Should().NotBeNull();
        suggestion!.IntentId.Should().Be("cancel_subscription");
    }

    [Fact]
    public void Returns_intent_when_keywords_match()
    {
        IntentSuggestion? suggestion = new RuleBasedIntentDetector().Detect("cobranca duplicada no cartao", Profile());

        suggestion.Should().NotBeNull();
        suggestion!.IntentId.Should().Be("billing_issue");
    }

    [Fact]
    public void Returns_null_when_no_intent_matches()
    {
        new RuleBasedIntentDetector().Detect("preciso alterar meu endereco", Profile()).Should().BeNull();
    }

    [Fact]
    public void Confidence_scales_with_number_of_matches()
    {
        RuleBasedIntentDetector detector = new();
        DetectionOptions options = new() { LowConfidenceThreshold = 0.01 };
        double weak = detector.Detect("cancelar", Profile(), options)!.Confidence;
        double strong = detector.Detect("cancelar protecao digital assinatura", Profile(), options)!.Confidence;

        strong.Should().BeGreaterThan(weak);
    }

    [Fact]
    public void Uses_glossary_terms_only_when_related_to_intent()
    {
        BusinessProfile profile = Profile();

        DetectionOptions options = new() { LowConfidenceThreshold = 0.1 };

        IntentSuggestion? related = new RuleBasedIntentDetector().Detect("problema com protecao", profile, options);
        IntentSuggestion? unrelated = new RuleBasedIntentDetector().Detect("vip", profile);

        related.Should().NotBeNull();
        unrelated.Should().BeNull();
    }

    [Fact]
    public void Prepared_detector_matches_direct_rule_detection()
    {
        RuleBasedIntentDetector detector = new();
        BusinessProfile profile = Profile();
        DetectionOptions options = new() { LowConfidenceThreshold = 0.01 };

        IPreparedIntentDetector prepared = detector.Prepare(profile, options);

        IntentSuggestion? direct = detector.Detect("cancelar protecao digital assinatura", profile, options);
        IntentSuggestion? cached = prepared.Detect("cancelar protecao digital assinatura");

        cached.Should().NotBeNull();
        cached!.IntentId.Should().Be(direct!.IntentId);
        cached.Confidence.Should().Be(direct.Confidence);
        cached.Source.Should().Be(direct.Source);
    }

    [Fact]
    public void Prepared_detector_preserves_related_glossary_behavior()
    {
        BusinessProfile profile = Profile();
        DetectionOptions options = new() { LowConfidenceThreshold = 0.1 };

        IPreparedIntentDetector prepared = new RuleBasedIntentDetector().Prepare(profile, options);

        IntentSuggestion? related = prepared.Detect("problema com protecao");
        IntentSuggestion? unrelated = prepared.Detect("vip");

        related.Should().NotBeNull();
        unrelated.Should().BeNull();
    }

    public static BusinessProfile Profile()
    {
        return DetectionTestData.Profile();
    }
}
