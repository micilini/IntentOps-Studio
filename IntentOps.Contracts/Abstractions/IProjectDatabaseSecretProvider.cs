namespace IntentOps.Contracts.Abstractions;

public interface IProjectDatabaseSecretProvider
{
    string? GetDatabasePassword(string projectId);
}
