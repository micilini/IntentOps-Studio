namespace IntentOps.Contracts.Abstractions;

public interface IProjectDatabaseSecretStore : IProjectDatabaseSecretProvider
{
    void SetDatabasePassword(string projectId, string databasePassword);

    void ClearDatabasePassword(string projectId);

    void ClearAllDatabasePasswords();
}
