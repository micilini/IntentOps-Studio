namespace IntentOps.Contracts.Abstractions;

public interface IAppPathProvider
{
    string AppDataDirectory { get; }
    string ProjectsDirectory { get; }
    string LogsDirectory { get; }
    string SettingsFilePath { get; }
    string RecentProjectsFilePath { get; }

    void EnsureDirectories();
    string GetProjectDirectory(string projectId);
    string GetProjectDatabasePath(string projectId);
    string GetProjectBusinessProfilePath(string projectId);
    string GetProjectImportsDirectory(string projectId);
    string GetProjectDatasetsDirectory(string projectId);
    string GetProjectModelsDirectory(string projectId);
    string GetProjectGapsDirectory(string projectId);
    string GetProjectRecommendationsDirectory(string projectId);
    string GetProjectReportsDirectory(string projectId);
}
