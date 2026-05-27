using IntentOps.Contracts.Abstractions;

namespace IntentOps.Core.Persistence;

public sealed class LocalAppDataPathProvider : IAppPathProvider
{
    private const string AppDirectoryName = "IntentOpsStudio";
    private const string ProjectsDirectoryName = "projects";
    private const string LogsDirectoryName = "logs";
    private const string SettingsFileName = "settings.json";
    private const string RecentProjectsFileName = "recent.json";
    private const string ProjectDatabaseFileName = "intentops.db";
    private const string BusinessProfileFileName = "business-profile.json";
    private const string ImportsDirectoryName = "imports";
    private const string DatasetsDirectoryName = "datasets";
    private const string ModelsDirectoryName = "models";
    private const string GapsDirectoryName = "gaps";
    private const string RecommendationsDirectoryName = "recommendations";
    private const string ReportsDirectoryName = "reports";

    public LocalAppDataPathProvider()
        : this(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppDirectoryName))
    {
    }

    internal LocalAppDataPathProvider(string appDataDirectory)
    {
        AppDataDirectory = appDataDirectory;
        ProjectsDirectory = Path.Combine(AppDataDirectory, ProjectsDirectoryName);
        LogsDirectory = Path.Combine(AppDataDirectory, LogsDirectoryName);
        SettingsFilePath = Path.Combine(AppDataDirectory, SettingsFileName);
        RecentProjectsFilePath = Path.Combine(AppDataDirectory, RecentProjectsFileName);
    }

    public string AppDataDirectory { get; }
    public string ProjectsDirectory { get; }
    public string LogsDirectory { get; }
    public string SettingsFilePath { get; }
    public string RecentProjectsFilePath { get; }

    public void EnsureDirectories()
    {
        Directory.CreateDirectory(AppDataDirectory);
        Directory.CreateDirectory(ProjectsDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }

    public string GetProjectDirectory(string projectId)
    {
        return Path.Combine(ProjectsDirectory, projectId);
    }

    public string GetProjectDatabasePath(string projectId)
    {
        return Path.Combine(GetProjectDirectory(projectId), ProjectDatabaseFileName);
    }

    public string GetProjectBusinessProfilePath(string projectId)
    {
        return Path.Combine(GetProjectDirectory(projectId), BusinessProfileFileName);
    }

    public string GetProjectImportsDirectory(string projectId)
    {
        return Path.Combine(GetProjectDirectory(projectId), ImportsDirectoryName);
    }

    public string GetProjectDatasetsDirectory(string projectId)
    {
        return Path.Combine(GetProjectDirectory(projectId), DatasetsDirectoryName);
    }

    public string GetProjectModelsDirectory(string projectId)
    {
        return Path.Combine(GetProjectDirectory(projectId), ModelsDirectoryName);
    }

    public string GetProjectGapsDirectory(string projectId)
    {
        return Path.Combine(GetProjectDirectory(projectId), GapsDirectoryName);
    }

    public string GetProjectRecommendationsDirectory(string projectId)
    {
        return Path.Combine(GetProjectDirectory(projectId), RecommendationsDirectoryName);
    }

    public string GetProjectReportsDirectory(string projectId)
    {
        return Path.Combine(GetProjectDirectory(projectId), ReportsDirectoryName);
    }
}
