using System.IO.Compression;
using System.Security.Cryptography;

namespace IntentOps.Core.Training;

public static class PackageHash
{
    public static async Task<string> ComputeSha256Async(string filePath, CancellationToken ct)
    {
        await using FileStream stream = File.OpenRead(filePath);
        return await ComputeSha256Async(stream, ct);
    }

    public static async Task<string> ComputeSha256Async(ZipArchiveEntry entry, CancellationToken ct)
    {
        await using Stream stream = entry.Open();
        return await ComputeSha256Async(stream, ct);
    }

    private static async Task<string> ComputeSha256Async(Stream stream, CancellationToken ct)
    {
        using SHA256 sha256 = SHA256.Create();
        byte[] hash = await sha256.ComputeHashAsync(stream, ct);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
