using System.Text.Json;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Training;

public static class ModelContentFingerprint
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string Compute(ModelManifest manifest, string modelSha256)
    {
        ArgumentNullException.ThrowIfNull(manifest);

        FingerprintPayload payload = new(
            Normalize(manifest.Format),
            Normalize(manifest.Version),
            Normalize(manifest.ModelType),
            Normalize(manifest.BusinessProfileId),
            Normalize(manifest.DatasetId),
            NormalizeNullable(manifest.DatasetDisplayName),
            NormalizeHash(modelSha256),
            new FingerprintMetrics(
                manifest.Metrics.Accuracy,
                manifest.Metrics.MacroF1,
                manifest.Metrics.MicroF1,
                manifest.Metrics.LogLoss),
            manifest.Intents
                .Select(Normalize)
                .Where(value => value.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToArray());

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);
        byte[] hash = System.Security.Cryptography.SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string Normalize(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string NormalizeHash(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToLowerInvariant();
    }

    private sealed record FingerprintPayload(
        string Format,
        string Version,
        string ModelType,
        string BusinessProfileId,
        string DatasetId,
        string? DatasetDisplayName,
        string ModelSha256,
        FingerprintMetrics Metrics,
        IReadOnlyList<string> Intents);

    private sealed record FingerprintMetrics(
        double Accuracy,
        double MacroF1,
        double MicroF1,
        double LogLoss);
}
