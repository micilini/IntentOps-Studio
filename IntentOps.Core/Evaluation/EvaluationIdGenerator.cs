using System.Globalization;

namespace IntentOps.Core.Evaluation;

public sealed class EvaluationIdGenerator
{
    public string Generate(DateTimeOffset now)
    {
        return $"eval_{now.UtcDateTime.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture)}";
    }
}
