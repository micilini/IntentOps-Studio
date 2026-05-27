using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.Core.Reports;

public sealed class ReportRecentFileScanner
{
    private const int RecentLimit = 50;

    public Task<IReadOnlyList<ReportGenerationResult>> ListRecentAsync(string reportsDirectory, CancellationToken ct)
    {
        if (!Directory.Exists(reportsDirectory))
        {
            return Task.FromResult<IReadOnlyList<ReportGenerationResult>>(Array.Empty<ReportGenerationResult>());
        }

        IReadOnlyList<ReportGenerationResult> reports = Directory.EnumerateFiles(reportsDirectory, "*.html")
            .Select(path => new FileInfo(path))
            .OrderByDescending(file => file.LastWriteTimeUtc)
            .Take(RecentLimit)
            .Select(file => new ReportGenerationResult
            {
                Kind = DetectKind(file.Name),
                FilePath = file.FullName,
                FileName = file.Name,
                CreatedAt = file.LastWriteTimeUtc,
                SizeBytes = file.Length
            })
            .ToArray();
        return Task.FromResult(reports);
    }

    private static ReportKind DetectKind(string fileName)
    {
        if (fileName.StartsWith("import-analysis-", StringComparison.OrdinalIgnoreCase))
        {
            return ReportKind.ImportAnalysis;
        }

        if (fileName.StartsWith("dataset-", StringComparison.OrdinalIgnoreCase))
        {
            return ReportKind.Dataset;
        }

        if (fileName.StartsWith("evaluation-", StringComparison.OrdinalIgnoreCase))
        {
            return ReportKind.Evaluation;
        }

        return ReportKind.Recommendations;
    }
}
