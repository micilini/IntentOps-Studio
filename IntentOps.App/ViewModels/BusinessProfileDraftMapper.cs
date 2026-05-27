using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;

namespace IntentOps.App.ViewModels;

internal static class BusinessProfileDraftMapper
{
    public static BusinessProfile BuildProfile(
        string projectId,
        string name,
        string industry,
        string language,
        string? description,
        IEnumerable<ProductEditViewModel> products,
        IEnumerable<IntentEditViewModel> intents,
        IEnumerable<GlossaryTermEditViewModel> glossary,
        IEnumerable<RoutingRuleEditViewModel> routingRules)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("Business name is required.");
        }

        if (string.IsNullOrWhiteSpace(industry))
        {
            throw new InvalidOperationException("Industry is required.");
        }

        if (string.IsNullOrWhiteSpace(language))
        {
            throw new InvalidOperationException("Language is required.");
        }

        return new BusinessProfile
        {
            Format = SchemaFormats.BusinessProfile,
            Version = SchemaFormats.BusinessProfileVersion,
            Business = new BusinessInfo
            {
                Id = projectId,
                Name = name.Trim(),
                Industry = industry.Trim(),
                Language = language.Trim(),
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
            },
            Products = products
                .Where(product => !IsEmpty(product.Id, product.Name, product.Description))
                .Select(product => product.ToModel())
                .ToArray(),
            Intents = intents
                .Where(intent => !IsEmpty(intent.Id, intent.Name, intent.Description) || intent.Examples.Count > 0)
                .Select(intent => intent.ToModel())
                .ToArray(),
            Glossary = glossary
                .Where(term => !IsEmpty(term.Term, term.Meaning))
                .Select(term => term.ToModel())
                .ToArray(),
            RoutingRules = routingRules
                .Where(rule => !IsEmpty(rule.Intent, rule.RecommendedAction))
                .Select(rule => rule.ToModel())
                .ToArray()
        };
    }

    private static bool IsEmpty(params string?[] values)
    {
        return values.All(string.IsNullOrWhiteSpace);
    }
}
