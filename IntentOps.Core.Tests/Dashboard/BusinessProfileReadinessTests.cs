using FluentAssertions;
using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Dashboard;

namespace IntentOps.Core.Tests.Dashboard;

public sealed class BusinessProfileReadinessTests
{
    [Fact]
    public void Returns_not_ready_when_profile_is_null()
    {
        BusinessProfileReadiness readiness = BusinessProfileReadiness.From(null);

        readiness.IsReady.Should().BeFalse();
        readiness.MissingParts.Should().Contain(["business info", "products", "intents with examples", "glossary", "routing rules"]);
    }

    [Fact]
    public void Returns_not_ready_when_only_product_exists()
    {
        BusinessProfile profile = CreateProfile(includeIntent: false, includeGlossary: false, includeRouting: false);

        BusinessProfileReadiness readiness = BusinessProfileReadiness.From(profile);

        readiness.IsReady.Should().BeFalse();
        readiness.HasProducts.Should().BeTrue();
        readiness.MissingParts.Should().Contain(["intents with examples", "glossary", "routing rules"]);
    }

    [Fact]
    public void Returns_not_ready_when_intent_has_no_examples()
    {
        BusinessProfile profile = CreateProfile(includeIntentExample: false);

        BusinessProfileReadiness readiness = BusinessProfileReadiness.From(profile);

        readiness.IsReady.Should().BeFalse();
        readiness.HasIntents.Should().BeFalse();
        readiness.MissingParts.Should().Contain("intents with examples");
    }

    [Fact]
    public void Returns_ready_when_profile_has_product_intent_example_glossary_and_routing()
    {
        BusinessProfile profile = CreateProfile();

        BusinessProfileReadiness readiness = BusinessProfileReadiness.From(profile);

        readiness.IsReady.Should().BeTrue();
        readiness.Summary.Should().Be("Ready");
    }

    [Fact]
    public void Reports_missing_parts()
    {
        BusinessProfile profile = CreateProfile(includeProduct: false, includeGlossary: false);

        BusinessProfileReadiness readiness = BusinessProfileReadiness.From(profile);

        readiness.Summary.Should().Be("Missing products, glossary");
    }

    private static BusinessProfile CreateProfile(
        bool includeProduct = true,
        bool includeIntent = true,
        bool includeIntentExample = true,
        bool includeGlossary = true,
        bool includeRouting = true)
    {
        return new BusinessProfile
        {
            Format = SchemaFormats.BusinessProfile,
            Version = SchemaFormats.BusinessProfileVersion,
            Business = new BusinessInfo
            {
                Id = "securephone-demo",
                Name = "SecurePhone",
                Industry = "Telecom",
                Language = "en-US"
            },
            Products = includeProduct
                ? [new BusinessProduct { Id = "premium_plan", Name = "Premium Plan" }]
                : [],
            Intents = includeIntent
                ? [new IntentDefinition { Id = "billing_question", Name = "Billing question", Examples = includeIntentExample ? ["I was charged twice"] : [] }]
                : [],
            Glossary = includeGlossary
                ? [new GlossaryTerm { Term = "SLA", Meaning = "Response time agreement" }]
                : [],
            RoutingRules = includeRouting
                ? [new RoutingRule { Intent = "billing_question", Priority = RoutingPriority.High, RecommendedAction = "Route to billing team" }]
                : []
        };
    }
}
