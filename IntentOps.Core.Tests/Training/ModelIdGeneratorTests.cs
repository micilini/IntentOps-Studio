using FluentAssertions;
using IntentOps.Core.Training;

namespace IntentOps.Core.Tests.Training;

public sealed class ModelIdGeneratorTests
{
    [Theory]
    [InlineData("Olyng baseline model", "olyng_baseline_model")]
    [InlineData(" Olyng--baseline.model ", "olyng_baseline_model")]
    [InlineData("***", "model")]
    [InlineData("", "model")]
    public void CreateSafeFamilyId_normalizes_model_name(string requestedName, string expected)
    {
        ModelIdGenerator generator = new();

        string result = generator.CreateSafeFamilyId(requestedName, "model");

        result.Should().Be(expected);
    }
}
