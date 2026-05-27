using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Detection;

namespace IntentOps.Core.Tests.Detection;

public sealed class CompositeIntentDetectorTests
{
    [Fact]
    public void Prefers_rule_when_high_confidence()
    {
        IntentSuggestion? suggestion = Detector().Detect("quero cancelar minha protecao digital", DetectionTestData.Profile());

        suggestion.Should().NotBeNull();
        suggestion!.Source.Should().Be(IntentOps.Contracts.Enums.IntentDetectionSource.Rule);
    }

    [Fact]
    public void Falls_back_to_similarity_when_rule_is_null()
    {
        BusinessProfile profile = DetectionTestData.Profile([
            new IntentDefinition
            {
                Id = "billing_issue",
                Name = "Billing",
                Description = null,
                Examples = ["fatura duplicada cartao"]
            }
        ]);

        IntentSuggestion? suggestion = Detector().Detect("duplicada", profile);

        suggestion.Should().NotBeNull();
        suggestion!.Source.Should().Be(IntentOps.Contracts.Enums.IntentDetectionSource.Similarity);
    }

    [Fact]
    public void Returns_null_when_both_detectors_are_below_threshold()
    {
        Detector().Detect("alterar endereco", DetectionTestData.Profile()).Should().BeNull();
    }

    [Fact]
    public void Honors_use_rule_detection_option()
    {
        DetectionOptions options = new() { UseRuleDetection = false };

        IntentSuggestion? suggestion = Detector().Detect("quero cancelar minha protecao digital", DetectionTestData.Profile(), options);

        suggestion.Should().NotBeNull();
        suggestion!.Source.Should().Be(IntentOps.Contracts.Enums.IntentDetectionSource.Similarity);
    }

    [Fact]
    public void Honors_use_similarity_detection_option()
    {
        DetectionOptions options = new() { UseSimilarityDetection = false };

        IntentSuggestion? suggestion = Detector().Detect("quero cancelar minha protecao digital", DetectionTestData.Profile(), options);

        suggestion.Should().NotBeNull();
        suggestion!.Source.Should().Be(IntentOps.Contracts.Enums.IntentDetectionSource.Rule);
    }

    [Fact]
    public void Prepared_detector_uses_prepared_rule_detection()
    {
        DetectionOptions options = new()
        {
            UseSimilarityDetection = false
        };

        IPreparedIntentDetector prepared = Detector().Prepare(DetectionTestData.Profile(), options);

        IntentSuggestion? suggestion = prepared.Detect("quero cancelar minha protecao digital");

        suggestion.Should().NotBeNull();
        suggestion!.Source.Should().Be(IntentOps.Contracts.Enums.IntentDetectionSource.Rule);
        suggestion.IntentId.Should().Be("cancel_subscription");
    }

    private static CompositeIntentDetector Detector()
    {
        return new CompositeIntentDetector(new RuleBasedIntentDetector(), new SimilarityBasedIntentDetector());
    }
}
