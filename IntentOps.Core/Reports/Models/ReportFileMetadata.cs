using IntentOps.Contracts.Enums;

namespace IntentOps.Core.Reports.Models;

public sealed class ReportFileMetadata
{
    public required ReportKind Kind { get; init; }
    public required string FilePath { get; init; }
    public required string FileName { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required long SizeBytes { get; init; }
}
