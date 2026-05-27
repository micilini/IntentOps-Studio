using System.Security.Cryptography;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Persistence;

public sealed class ProjectDatabaseEncryptionService
{
    public const string PlainMode = "plain";
    public const string SqlCipherMode = "sqlcipher";
    private const string KdfName = "PBKDF2-HMAC-SHA256";
    private const int KdfIterations = 210_000;
    private const int SaltSizeBytes = 32;
    private const int KeySizeBytes = 32;

    public ProjectSecurityMetadata CreateEncryptedMetadata()
    {
        byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        return new ProjectSecurityMetadata
        {
            Mode = SqlCipherMode,
            Version = "1",
            Kdf = KdfName,
            KdfIterations = KdfIterations,
            SaltBase64 = Convert.ToBase64String(salt)
        };
    }

    public bool IsEncrypted(ProjectMetadata metadata)
    {
        return string.Equals(metadata.Security?.Mode, SqlCipherMode, StringComparison.OrdinalIgnoreCase);
    }

    public string DeriveDatabasePassword(ProjectSecurityMetadata security, string password)
    {
        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Project password is required.");
        }

        if (!string.Equals(security.Mode, SqlCipherMode, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Project is not configured for encrypted storage.");
        }

        if (!string.Equals(security.Kdf, KdfName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Project encryption metadata uses an unsupported KDF.");
        }

        if (security.KdfIterations is null or <= 0)
        {
            throw new InvalidOperationException("Project encryption metadata has invalid KDF iterations.");
        }

        if (string.IsNullOrWhiteSpace(security.SaltBase64))
        {
            throw new InvalidOperationException("Project encryption metadata has an invalid salt.");
        }

        byte[] salt;
        try
        {
            salt = Convert.FromBase64String(security.SaltBase64);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException("Project encryption metadata has an invalid salt.", exception);
        }

        using Rfc2898DeriveBytes pbkdf2 = new(password, salt, security.KdfIterations.Value, HashAlgorithmName.SHA256);
        return Convert.ToHexString(pbkdf2.GetBytes(KeySizeBytes)).ToLowerInvariant();
    }
}
