using IntentOps.Contracts.Schemas;

namespace IntentOps.Contracts.Models;

public sealed class BusinessProfile
{
    public required string Format { get; init; } = SchemaFormats.BusinessProfile;
    public required string Version { get; init; } = SchemaFormats.BusinessProfileVersion;
    public required BusinessInfo Business { get; init; }
    public IReadOnlyList<BusinessProduct> Products { get; init; } = Array.Empty<BusinessProduct>();
    public IReadOnlyList<GlossaryTerm> Glossary { get; init; } = Array.Empty<GlossaryTerm>();
    public IReadOnlyList<IntentDefinition> Intents { get; init; } = Array.Empty<IntentDefinition>();
    public IReadOnlyList<RoutingRule> RoutingRules { get; init; } = Array.Empty<RoutingRule>();
}
