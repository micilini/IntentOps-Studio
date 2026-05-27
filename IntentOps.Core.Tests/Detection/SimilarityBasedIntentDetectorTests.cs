using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Detection;

namespace IntentOps.Core.Tests.Detection;

public sealed class SimilarityBasedIntentDetectorTests
{
    [Fact]
    public void Returns_intent_of_most_similar_example()
    {
        IntentSuggestion? suggestion = new SimilarityBasedIntentDetector().Detect("cobranca duplicada este mes", DetectionTestData.Profile());

        suggestion.Should().NotBeNull();
        suggestion!.IntentId.Should().Be("billing_issue");
    }

    [Fact]
    public void Prepared_detector_returns_intent_of_most_similar_example()
    {
        SimilarityBasedIntentDetector detector = new();
        SimilarityBasedIntentDetector.PreparedSimilarityIntentDetector prepared = detector.Prepare(DetectionTestData.Profile());

        IntentSuggestion? suggestion = prepared.Detect("cobranca duplicada este mes");

        suggestion.Should().NotBeNull();
        suggestion!.IntentId.Should().Be("billing_issue");
        suggestion.Source.Should().Be(IntentOps.Contracts.Enums.IntentDetectionSource.Similarity);
    }

    [Fact]
    public void Returns_null_when_all_similarities_below_threshold()
    {
        DetectionOptions options = new() { LowConfidenceThreshold = 0.99 };

        new SimilarityBasedIntentDetector().Detect("quero cancelar", DetectionTestData.Profile(), options).Should().BeNull();
    }

    [Fact]
    public void Handles_diacritics_correctly()
    {
        IntentSuggestion? suggestion = new SimilarityBasedIntentDetector().Detect("minha protecao digital", DetectionTestData.Profile());

        suggestion.Should().NotBeNull();
        suggestion!.IntentId.Should().Be("cancel_subscription");
    }

    [Fact]
    public void Returns_null_when_profile_has_no_examples()
    {
        BusinessProfile profile = DetectionTestData.Profile(Array.Empty<IntentDefinition>());

        new SimilarityBasedIntentDetector().Detect("cancelar", profile).Should().BeNull();
    }

    [Fact]
    public void Prepared_detector_returns_null_when_profile_has_no_examples()
    {
        BusinessProfile profile = DetectionTestData.Profile(Array.Empty<IntentDefinition>());

        SimilarityBasedIntentDetector.PreparedSimilarityIntentDetector prepared = new SimilarityBasedIntentDetector().Prepare(profile);

        prepared.Detect("cancelar").Should().BeNull();
    }
}
