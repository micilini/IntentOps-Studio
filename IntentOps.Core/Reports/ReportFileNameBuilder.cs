using System.Globalization;
using IntentOps.Contracts.Enums;

namespace IntentOps.Core.Reports;

public sealed class ReportFileNameBuilder
{
    public string Build(ReportKind kind, DateTimeOffset createdAt)
    {
        string prefix = kind switch
        {
            ReportKind.ImportAnalysis => "import-analysis",
            ReportKind.Dataset => "dataset",
            ReportKind.Evaluation => "evaluation",
            ReportKind.Recommendations => "recommendations",
            _ => "report"
        };

        return $"{prefix}-{createdAt.UtcDateTime.ToString("yyyy-MM-dd-HH-mm", CultureInfo.InvariantCulture)}.html";
    }
}
