using IntentOps.Contracts.Abstractions;

namespace IntentOps.Core.Persistence;

public sealed class ProjectDatabaseFactory
{
    private readonly IAppPathProvider paths;
    private readonly IProjectDatabaseSecretProvider secrets;

    public ProjectDatabaseFactory(IAppPathProvider paths, IProjectDatabaseSecretProvider secrets)
    {
        this.paths = paths;
        this.secrets = secrets;
    }

    public SqliteProjectDatabase Create(string projectId)
    {
        return new SqliteProjectDatabase(
            paths.GetProjectDatabasePath(projectId),
            secrets.GetDatabasePassword(projectId));
    }
}
