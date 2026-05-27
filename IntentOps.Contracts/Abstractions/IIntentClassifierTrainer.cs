using IntentOps.Contracts.Events;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Contracts.Abstractions;

public interface IIntentClassifierTrainer
{
    Task<TrainingResult> TrainAsync(IntentDataset dataset, TrainingOptions options, IProgress<TrainingProgressEventArgs>? progress, CancellationToken ct);
}
