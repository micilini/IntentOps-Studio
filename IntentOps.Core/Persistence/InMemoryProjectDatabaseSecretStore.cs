using System.Collections.Concurrent;
using IntentOps.Contracts.Abstractions;

namespace IntentOps.Core.Persistence;

public sealed class InMemoryProjectDatabaseSecretStore : IProjectDatabaseSecretStore
{
    private readonly ConcurrentDictionary<string, string> passwords = new(StringComparer.Ordinal);

    public string? GetDatabasePassword(string projectId)
    {
        return passwords.TryGetValue(projectId, out string? password) ? password : null;
    }

    public void SetDatabasePassword(string projectId, string databasePassword)
    {
        passwords[projectId] = databasePassword;
    }

    public void ClearDatabasePassword(string projectId)
    {
        passwords.TryRemove(projectId, out _);
    }

    public void ClearAllDatabasePasswords()
    {
        passwords.Clear();
    }
}
