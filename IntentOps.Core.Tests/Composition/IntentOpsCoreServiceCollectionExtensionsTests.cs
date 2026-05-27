using FluentAssertions;
using IntentOps.Core.Composition;
using IntentOps.Core.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace IntentOps.Core.Tests.Composition;

public sealed class IntentOpsCoreServiceCollectionExtensionsTests
{
    [Fact]
    public void AddIntentOpsCore_resolves_sample_repository_without_ambiguous_constructor()
    {
        ServiceCollection services = new();
        services.AddIntentOpsCore();

        using ServiceProvider provider = services.BuildServiceProvider();

        Action act = () => provider.GetRequiredService<SampleRepository>();

        act.Should().NotThrow();
    }
}
