namespace IntentOps.Contracts.Models;

public sealed class ProjectSecurityMetadata
{
    public string Mode { get; init; } = "plain";
    public string Version { get; init; } = "1";
    public string? Kdf { get; init; }
    public int? KdfIterations { get; init; }
    public string? SaltBase64 { get; init; }
}
