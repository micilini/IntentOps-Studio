using IntentOps.Contracts.Models;

namespace IntentOps.Core.Dashboard;

public sealed class BusinessProfileReadiness
{
    public bool HasBusinessInfo { get; init; }
    public bool HasProducts { get; init; }
    public bool HasIntents { get; init; }
    public bool HasGlossary { get; init; }
    public bool HasRoutingRules { get; init; }
    public IReadOnlyList<string> MissingParts { get; init; } = Array.Empty<string>();

    public bool IsReady => HasBusinessInfo && HasProducts && HasIntents && HasGlossary && HasRoutingRules;

    public string Summary => IsReady
        ? "Ready"
        : $"Missing {string.Join(", ", MissingParts)}";

    public static BusinessProfileReadiness From(BusinessProfile? profile)
    {
        bool hasBusinessInfo = profile is not null
            && !string.IsNullOrWhiteSpace(profile.Business.Name)
            && !string.IsNullOrWhiteSpace(profile.Business.Industry)
            && !string.IsNullOrWhiteSpace(profile.Business.Language);

        bool hasProducts = profile?.Products.Any(product =>
            !string.IsNullOrWhiteSpace(product.Id)
            && !string.IsNullOrWhiteSpace(product.Name)) == true;

        bool hasIntents = profile?.Intents.Any(intent =>
            !string.IsNullOrWhiteSpace(intent.Id)
            && !string.IsNullOrWhiteSpace(intent.Name)
            && intent.Examples.Any(example => !string.IsNullOrWhiteSpace(example))) == true;

        bool hasGlossary = profile?.Glossary.Any(term =>
            !string.IsNullOrWhiteSpace(term.Term)
            && !string.IsNullOrWhiteSpace(term.Meaning)) == true;

        bool hasRoutingRules = profile?.RoutingRules.Any(rule =>
            !string.IsNullOrWhiteSpace(rule.Intent)
            && !string.IsNullOrWhiteSpace(rule.RecommendedAction)) == true;

        List<string> missingParts = new();

        if (!hasBusinessInfo)
        {
            missingParts.Add("business info");
        }

        if (!hasProducts)
        {
            missingParts.Add("products");
        }

        if (!hasIntents)
        {
            missingParts.Add("intents with examples");
        }

        if (!hasGlossary)
        {
            missingParts.Add("glossary");
        }

        if (!hasRoutingRules)
        {
            missingParts.Add("routing rules");
        }

        return new BusinessProfileReadiness
        {
            HasBusinessInfo = hasBusinessInfo,
            HasProducts = hasProducts,
            HasIntents = hasIntents,
            HasGlossary = hasGlossary,
            HasRoutingRules = hasRoutingRules,
            MissingParts = missingParts
        };
    }
}
