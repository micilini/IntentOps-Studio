using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Contracts.Abstractions;

public interface IDatasetBuilder
{
    Task<IntentDataset> BuildAsync(
        string projectId,
        BusinessProfile profile,
        DatasetBuildOptions options,
        CancellationToken ct);
}
