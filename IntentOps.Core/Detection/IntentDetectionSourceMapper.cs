using IntentOps.Contracts.Enums;

namespace IntentOps.Core.Detection;

public static class IntentDetectionSourceMapper
{
    public static string ToDatabaseValue(IntentDetectionSource source)
    {
        return source switch
        {
            IntentDetectionSource.Rule => "rule",
            IntentDetectionSource.Similarity => "similarity",
            IntentDetectionSource.Model => "model",
            _ => "none"
        };
    }

    public static IntentDetectionSource FromDatabaseValue(string? value)
    {
        return value?.Trim().ToLowerInvariant() switch
        {
            "rule" => IntentDetectionSource.Rule,
            "similarity" => IntentDetectionSource.Similarity,
            "model" => IntentDetectionSource.Model,
            _ => IntentDetectionSource.None
        };
    }
}
