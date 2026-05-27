using FluentAssertions;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Persistence;

public sealed class LocalAppDataPathProviderTests
{
    [Fact]
    public void EnsureDirectories_creates_app_data_directory()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider provider = new(fixture.RootPath);

        provider.EnsureDirectories();

        Directory.Exists(provider.AppDataDirectory).Should().BeTrue();
    }

    [Fact]
    public void EnsureDirectories_creates_projects_directory()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider provider = new(fixture.RootPath);

        provider.EnsureDirectories();

        Directory.Exists(provider.ProjectsDirectory).Should().BeTrue();
    }

    [Fact]
    public void EnsureDirectories_creates_logs_directory()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider provider = new(fixture.RootPath);

        provider.EnsureDirectories();

        Directory.Exists(provider.LogsDirectory).Should().BeTrue();
    }

    [Fact]
    public void GetProjectDirectory_returns_subdirectory_under_projects()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider provider = new(fixture.RootPath);

        string result = provider.GetProjectDirectory("project-a");

        result.Should().Be(Path.Combine(provider.ProjectsDirectory, "project-a"));
    }

    [Fact]
    public void GetProjectDatabasePath_returns_intentops_db_under_project_directory()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider provider = new(fixture.RootPath);

        string result = provider.GetProjectDatabasePath("project-a");

        result.Should().Be(Path.Combine(provider.GetProjectDirectory("project-a"), "intentops.db"));
    }

    [Fact]
    public void GetProjectBusinessProfilePath_returns_business_profile_json_under_project_directory()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider provider = new(fixture.RootPath);

        string result = provider.GetProjectBusinessProfilePath("project-a");

        result.Should().Be(Path.Combine(provider.GetProjectDirectory("project-a"), "business-profile.json"));
    }

    [Fact]
    public void GetProject_asset_directories_are_under_project_directory()
    {
        using TempDirectoryFixture fixture = new();
        LocalAppDataPathProvider provider = new(fixture.RootPath);
        string projectDirectory = provider.GetProjectDirectory("project-a");

        provider.GetProjectImportsDirectory("project-a").Should().Be(Path.Combine(projectDirectory, "imports"));
        provider.GetProjectDatasetsDirectory("project-a").Should().Be(Path.Combine(projectDirectory, "datasets"));
        provider.GetProjectModelsDirectory("project-a").Should().Be(Path.Combine(projectDirectory, "models"));
        provider.GetProjectGapsDirectory("project-a").Should().Be(Path.Combine(projectDirectory, "gaps"));
        provider.GetProjectRecommendationsDirectory("project-a").Should().Be(Path.Combine(projectDirectory, "recommendations"));
        provider.GetProjectReportsDirectory("project-a").Should().Be(Path.Combine(projectDirectory, "reports"));
    }
}
