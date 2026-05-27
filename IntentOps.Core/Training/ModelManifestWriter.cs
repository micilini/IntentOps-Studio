using System.Text.Encodings.Web;
using System.Text.Json;
using IntentOps.Contracts.Models;
using IntentOps.Core.Datasets;

namespace IntentOps.Core.Training;

public sealed class ModelManifestWriter : IModelManifestWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public async Task<string> WriteAsync(ModelManifest manifest, string manifestPath, CancellationToken ct)
    {
        await AtomicFileWriter.WriteTextAsync(manifestPath, JsonSerializer.Serialize(manifest, JsonOptions), ct);
        return manifestPath;
    }
}
