using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Schemas;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Persistence;

public sealed class ProjectRepositoryTests
{
    [Fact]
    public async Task CreateAsync_creates_project_json()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out LocalAppDataPathProvider paths, out _);

        ProjectMetadata project = await repository.CreateAsync("SecurePhone Demo", "Demo project", "pt-BR", "Digital protection", CancellationToken.None);

        File.Exists(Path.Combine(paths.GetProjectDirectory(project.Id), "project.json")).Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_creates_intentops_database()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out LocalAppDataPathProvider paths, out _);

        ProjectMetadata project = await repository.CreateAsync("SecurePhone Demo", null, "pt-BR", null, CancellationToken.None);

        File.Exists(paths.GetProjectDatabasePath(project.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_creates_project_asset_directories()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out LocalAppDataPathProvider paths, out _);

        ProjectMetadata project = await repository.CreateAsync("SecurePhone Demo", null, "pt-BR", null, CancellationToken.None);

        Directory.Exists(paths.GetProjectImportsDirectory(project.Id)).Should().BeTrue();
        Directory.Exists(paths.GetProjectDatasetsDirectory(project.Id)).Should().BeTrue();
        Directory.Exists(paths.GetProjectModelsDirectory(project.Id)).Should().BeTrue();
        Directory.Exists(paths.GetProjectGapsDirectory(project.Id)).Should().BeTrue();
        Directory.Exists(paths.GetProjectRecommendationsDirectory(project.Id)).Should().BeTrue();
        Directory.Exists(paths.GetProjectReportsDirectory(project.Id)).Should().BeTrue();
    }

    [Fact]
    public async Task CreateAsync_adds_project_to_recent_projects()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out _, out RecentProjectsRepository recentProjects);

        ProjectMetadata project = await repository.CreateAsync("SecurePhone Demo", null, "pt-BR", "Digital protection", CancellationToken.None);
        IReadOnlyList<RecentProject> recent = await recentProjects.ListAsync(CancellationToken.None);

        recent.Should().ContainSingle();
        recent[0].ProjectId.Should().Be(project.Id);
        recent[0].Name.Should().Be(project.Name);
        recent[0].Language.Should().Be(project.Language);
        recent[0].Industry.Should().Be(project.Industry);
    }

    [Fact]
    public async Task CreateAsync_generates_slug_without_accents()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out _, out _);

        ProjectMetadata project = await repository.CreateAsync("Café São Paulo", null, "pt-BR", null, CancellationToken.None);

        project.Id.Should().Be("cafe-sao-paulo");
    }

    [Fact]
    public async Task CreateAsync_generates_unique_slug_when_name_repeats()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out _, out _);

        ProjectMetadata first = await repository.CreateAsync("SecurePhone Demo", null, "pt-BR", null, CancellationToken.None);
        ProjectMetadata second = await repository.CreateAsync("SecurePhone Demo", null, "pt-BR", null, CancellationToken.None);

        first.Id.Should().Be("securephone-demo");
        second.Id.Should().Be("securephone-demo-2");
    }

    [Fact]
    public async Task LoadAsync_returns_project_metadata_when_project_exists()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out _, out _);
        ProjectMetadata project = await repository.CreateAsync("SecurePhone Demo", "Demo project", "pt-BR", "Digital protection", CancellationToken.None);

        ProjectMetadata? loaded = await repository.LoadAsync(project.Id, CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(project.Id);
        loaded.Name.Should().Be("SecurePhone Demo");
        loaded.Description.Should().Be("Demo project");
        loaded.Language.Should().Be("pt-BR");
        loaded.Industry.Should().Be("Digital protection");
    }

    [Fact]
    public async Task ListAllAsync_returns_created_projects()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out _, out _);
        ProjectMetadata first = await repository.CreateAsync("SecurePhone Demo", null, "pt-BR", null, CancellationToken.None);
        ProjectMetadata second = await repository.CreateAsync("Support Lab", null, "en-US", null, CancellationToken.None);

        IReadOnlyList<ProjectMetadata> projects = await repository.ListAllAsync(CancellationToken.None);

        projects.Select(project => project.Id).Should().BeEquivalentTo([first.Id, second.Id]);
    }

    [Fact]
    public async Task DeleteAsync_removes_project_directory_and_recent_entry()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out LocalAppDataPathProvider paths, out RecentProjectsRepository recentProjects);
        ProjectMetadata project = await repository.CreateAsync("SecurePhone Demo", null, "pt-BR", null, CancellationToken.None);

        await repository.DeleteAsync(project.Id, CancellationToken.None);
        IReadOnlyList<RecentProject> recent = await recentProjects.ListAsync(CancellationToken.None);

        Directory.Exists(paths.GetProjectDirectory(project.Id)).Should().BeFalse();
        recent.Should().BeEmpty();
    }

    [Fact]
    public async Task SynchronizeBusinessProfileSummaryAsync_updates_metadata_and_recent_project()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out _, out RecentProjectsRepository recentProjects);
        ProjectMetadata project = await repository.CreateAsync("...", "...", "pt-BR", "...", CancellationToken.None);
        BusinessProfile profile = CreateProfile(
            name: "Olyng Academy",
            industry: "Education",
            language: "en-US",
            description: "AI education platform.");

        ProjectMetadata synced = await repository.SynchronizeBusinessProfileSummaryAsync(project.Id, profile, CancellationToken.None);
        ProjectMetadata? loaded = await repository.LoadAsync(project.Id, CancellationToken.None);
        IReadOnlyList<RecentProject> recent = await recentProjects.ListAsync(CancellationToken.None);

        synced.Id.Should().Be(project.Id);
        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(project.Id);
        loaded.Name.Should().Be("Olyng Academy");
        loaded.Description.Should().Be("AI education platform.");
        loaded.Industry.Should().Be("Education");
        loaded.Language.Should().Be("en-US");
        recent[0].ProjectId.Should().Be(project.Id);
        recent[0].Name.Should().Be("Olyng Academy");
        recent[0].Industry.Should().Be("Education");
        recent[0].Language.Should().Be("en-US");
    }

    [Fact]
    public async Task SynchronizeBusinessProfileSummaryAsync_preserves_security_metadata()
    {
        using TempDirectoryFixture fixture = new();
        ProjectRepository repository = CreateRepository(fixture, out _, out _);
        ProjectMetadata project = await repository.CreateAsync(
            "Secure Demo",
            "...",
            "pt-BR",
            "...",
            "correct horse battery staple",
            CancellationToken.None);
        BusinessProfile profile = CreateProfile(
            name: "Secure Academy",
            industry: "Cybersecurity",
            language: "pt-BR",
            description: "Encrypted project profile.");

        ProjectMetadata synced = await repository.SynchronizeBusinessProfileSummaryAsync(project.Id, profile, CancellationToken.None);
        ProjectMetadata? loaded = await repository.LoadAsync(project.Id, CancellationToken.None);

        loaded.Should().NotBeNull();
        loaded!.Security.Should().NotBeNull();
        loaded.Security!.Mode.Should().Be(project.Security!.Mode);
        loaded.Security.Version.Should().Be(project.Security.Version);
        loaded.Security.Kdf.Should().Be(project.Security.Kdf);
        loaded.Security.KdfIterations.Should().Be(project.Security.KdfIterations);
        loaded.Security.SaltBase64.Should().Be(project.Security.SaltBase64);
        synced.Security!.SaltBase64.Should().Be(project.Security.SaltBase64);
    }

    private static BusinessProfile CreateProfile(
        string name,
        string industry,
        string language,
        string? description)
    {
        return new BusinessProfile
        {
            Format = SchemaFormats.BusinessProfile,
            Version = SchemaFormats.BusinessProfileVersion,
            Business = new BusinessInfo
            {
                Id = "business-profile-test",
                Name = name,
                Industry = industry,
                Language = language,
                Description = description
            }
        };
    }

    private static ProjectRepository CreateRepository(
        TempDirectoryFixture fixture,
        out LocalAppDataPathProvider paths,
        out RecentProjectsRepository recentProjects)
    {
        paths = new LocalAppDataPathProvider(fixture.RootPath);
        recentProjects = new RecentProjectsRepository(paths);
        InMemoryProjectDatabaseSecretStore secrets = new();
        ProjectDatabaseFactory databaseFactory = new(paths, secrets);
        return new ProjectRepository(paths, recentProjects, new ProjectDatabaseEncryptionService(), secrets, databaseFactory);
    }
}
