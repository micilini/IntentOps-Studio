using IntentOps.Contracts.Enums;

namespace IntentOps.Core.Normalization;

internal static class SenderKindMapper
{
    public static SenderKind FromText(string? sender)
    {
        string normalized = TextCleaner.NormalizeForComparison(sender);
        return normalized switch
        {
            "customer" or "user" or "client" or "cliente" => SenderKind.Customer,
            "bot" or "assistant" or "ai" => SenderKind.Bot,
            "agent" or "human" or "attendant" or "atendente" or "humano" => SenderKind.Agent,
            "system" => SenderKind.System,
            _ => SenderKind.Unknown
        };
    }

    public static string ToDatabaseValue(SenderKind sender)
    {
        return sender switch
        {
            SenderKind.Customer => "customer",
            SenderKind.Bot => "bot",
            SenderKind.Agent => "agent",
            SenderKind.System => "system",
            _ => "unknown"
        };
    }
}
