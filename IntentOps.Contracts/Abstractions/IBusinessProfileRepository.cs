using IntentOps.Contracts.Models;

namespace IntentOps.Contracts.Abstractions;

public interface IBusinessProfileRepository
{
    Task<BusinessProfile?> LoadAsync(string projectId, CancellationToken ct);
    Task SaveAsync(string projectId, BusinessProfile profile, CancellationToken ct);
    Task<BusinessProfile> ImportFromFileAsync(string filePath, CancellationToken ct);
    Task ExportToFileAsync(BusinessProfile profile, string filePath, CancellationToken ct);
}
