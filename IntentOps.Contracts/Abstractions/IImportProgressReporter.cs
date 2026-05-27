using IntentOps.Contracts.Enums;

namespace IntentOps.Contracts.Abstractions;

public interface IImportProgressReporter
{
    void ReportStage(ImportStage stage, string message);
    void ReportProgress(int percent, string message);
}
