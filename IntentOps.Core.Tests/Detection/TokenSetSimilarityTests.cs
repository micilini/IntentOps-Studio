using FluentAssertions;
using IntentOps.Core.Detection;

namespace IntentOps.Core.Tests.Detection;

public sealed class TokenSetSimilarityTests
{
    [Fact]
    public void Jaccard_returns_zero_for_empty_sets()
    {
        TokenSetSimilarity.Jaccard(Array.Empty<string>(), Array.Empty<string>()).Should().Be(0d);
    }

    [Fact]
    public void Jaccard_returns_one_for_equal_sets()
    {
        TokenSetSimilarity.Jaccard(["a", "b"], ["a", "b"]).Should().Be(1d);
    }

    [Fact]
    public void Jaccard_returns_expected_fraction_for_partial_overlap()
    {
        TokenSetSimilarity.Jaccard(["a", "b"], ["b", "c"]).Should().BeApproximately(1d / 3d, 0.0001);
    }
}
