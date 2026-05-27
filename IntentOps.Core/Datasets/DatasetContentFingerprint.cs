using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Datasets;

public static class DatasetContentFingerprint
{
    private static readonly Regex WhitespacePattern = new(@"\s+", RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string Compute(IntentDataset dataset)
    {
        ArgumentNullException.ThrowIfNull(dataset);

        FingerprintPayload payload = new(
            NormalizeScalar(dataset.Language),
            dataset.Samples
                .Select(sample => new FingerprintSample(
                    NormalizeText(sample.Text),
                    NormalizeScalar(sample.Intent),
                    NormalizeNullableScalar(sample.SourceConversationId),
                    sample.ReviewedByHuman))
                .OrderBy(sample => sample.Intent, StringComparer.Ordinal)
                .ThenBy(sample => sample.Text, StringComparer.Ordinal)
                .ThenBy(sample => sample.SourceConversationId, StringComparer.Ordinal)
                .ThenBy(sample => sample.ReviewedByHuman)
                .ToArray());

        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions);
        byte[] hash = SHA256.HashData(bytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return WhitespacePattern.Replace(value.Trim(), " ");
    }

    private static string NormalizeScalar(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
    }

    private static string? NormalizeNullableScalar(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private sealed record FingerprintPayload(string Language, IReadOnlyList<FingerprintSample> Samples);

    private sealed record FingerprintSample(
        string Text,
        string Intent,
        string? SourceConversationId,
        bool ReviewedByHuman);
}
