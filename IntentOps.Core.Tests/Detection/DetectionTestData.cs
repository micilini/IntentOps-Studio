using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;

namespace IntentOps.Core.Tests.Detection;

internal static class DetectionTestData
{
    public static BusinessProfile Profile(IReadOnlyList<IntentDefinition>? intents = null)
    {
        return new BusinessProfile
        {
            Format = SchemaFormats.BusinessProfile,
            Version = SchemaFormats.BusinessProfileVersion,
            Business = new BusinessInfo
            {
                Id = "business_1",
                Name = "SecurePhone",
                Industry = "Digital protection",
                Language = "pt-BR"
            },
            Intents = intents ?? [
                new IntentDefinition
                {
                    Id = "cancel_subscription",
                    Name = "Cancel subscription",
                    Description = "Cancelar protecao digital assinatura",
                    Examples = [
                        "quero cancelar minha protecao digital",
                        "cancelar assinatura",
                        "nao quero mais protecao"
                    ]
                },
                new IntentDefinition
                {
                    Id = "billing_issue",
                    Name = "Billing issue",
                    Description = "Problemas de cobranca",
                    Examples = [
                        "fui cobrado duas vezes",
                        "cobranca duplicada",
                        "problema na fatura"
                    ]
                }
            ],
            Glossary = [
                new GlossaryTerm
                {
                    Term = "protecao",
                    Meaning = "assinatura digital"
                },
                new GlossaryTerm
                {
                    Term = "vip",
                    Meaning = "cliente premium"
                }
            ]
        };
    }
}
