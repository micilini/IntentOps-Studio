using IntentOps.Contracts.Enums;
using IntentOps.Contracts.Models;

namespace IntentOps.Contracts.Abstractions;

public interface IConversationImportService
{
    Task<ImportResult> ImportAsync(string projectId, string filePath, ImportSourceFormat format, IImportProgressReporter? reporter, CancellationToken ct);
}
