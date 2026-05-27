using IntentOps.Contracts.Models;

namespace IntentOps.Core.Training;

public interface IModelManifestWriter
{
    Task<string> WriteAsync(ModelManifest manifest, string manifestPath, CancellationToken ct);
}
