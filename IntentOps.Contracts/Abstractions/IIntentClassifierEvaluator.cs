using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Contracts.Abstractions;

public interface IIntentClassifierEvaluator
{
    Task<EvaluationMetrics> EvaluateAsync(string modelPath, IntentDataset dataset, EvaluationOptions options, CancellationToken ct);
}
