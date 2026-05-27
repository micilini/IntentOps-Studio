using FluentAssertions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;
using IntentOps.Core.Persistence;
using IntentOps.Core.Tests.TestInfrastructure;

namespace IntentOps.Core.Tests.Persistence;

public sealed class RecentProjectsRepositoryTests
{
    [Fact]
    public async Task ListAsync_returns_empty_collection_when_file_missing()
    {
        using TempDirectoryFixture fixture = new();
        RecentProjectsRepository repository = CreateRepository(fixture);

        IReadOnlyList<RecentProject> projects = await repository.ListAsync(CancellationToken.None);

        projects.Should().BeEmpty();
    }

    [Fact]
    public async Task AddAsync_adds_new_entry_at_top()
    {
        using TempDirectoryFixture fixture = new();
        RecentProjectsRepository repository = CreateRepository(fixture);

        await repository.AddAsync(MakeRecentProject("project-a"), CancellationToken.None);
        await repository.AddAsync(MakeRecentProject("project-b", 1), CancellationToken.None);
        IReadOnlyList<RecentProject> projects = await repository.ListAsync(CancellationToken.None);

        projects.Select(project => project.ProjectId).Should().Equal("project-b", "project-a");
    }

    [Fact]
    public async Task AddAsync_moves_existing_entry_to_top()
    {
        using TempDirectoryFixture fixture = new();
        RecentProjectsRepository repository = CreateRepository(fixture);

        await repository.AddAsync(MakeRecentProject("project-a"), CancellationToken.None);
        await repository.AddAsync(MakeRecentProject("project-b", 1), CancellationToken.None);
        await repository.AddAsync(MakeRecentProject("project-a", 2, "Project A Updated"), CancellationToken.None);
        IReadOnlyList<RecentProject> projects = await repository.ListAsync(CancellationToken.None);

        projects.Select(project => project.ProjectId).Should().Equal("project-a", "project-b");
        projects.Count(project => project.ProjectId == "project-a").Should().Be(1);
        projects[0].Name.Should().Be("Project A Updated");
    }

    [Fact]
    public async Task AddAsync_keeps_at_most_ten_entries()
    {
        using TempDirectoryFixture fixture = new();
        RecentProjectsRepository repository = CreateRepository(fixture);

        for (int index = 0; index < DefaultValues.MaxRecentProjects + 3; index++)
        {
            await repository.AddAsync(MakeRecentProject($"project-{index}", index), CancellationToken.None);
        }

        IReadOnlyList<RecentProject> projects = await repository.ListAsync(CancellationToken.None);

        projects.Should().HaveCount(DefaultValues.MaxRecentProjects);
        projects.Select(project => project.ProjectId).Should().StartWith($"project-{DefaultValues.MaxRecentProjects + 2}");
    }

    [Fact]
    public async Task RemoveAsync_removes_project_by_id()
    {
        using TempDirectoryFixture fixture = new();
        RecentProjectsRepository repository = CreateRepository(fixture);
        await repository.AddAsync(MakeRecentProject("project-a"), CancellationToken.None);
        await repository.AddAsync(MakeRecentProject("project-b", 1), CancellationToken.None);

        await repository.RemoveAsync("project-a", CancellationToken.None);
        IReadOnlyList<RecentProject> projects = await repository.ListAsync(CancellationToken.None);

        projects.Select(project => project.ProjectId).Should().Equal("project-b");
    }

    [Fact]
    public async Task RemoveAsync_ignores_missing_project_id()
    {
        using TempDirectoryFixture fixture = new();
        RecentProjectsRepository repository = CreateRepository(fixture);
        await repository.AddAsync(MakeRecentProject("project-a"), CancellationToken.None);

        await repository.RemoveAsync("missing-project", CancellationToken.None);
        IReadOnlyList<RecentProject> projects = await repository.ListAsync(CancellationToken.None);

        projects.Select(project => project.ProjectId).Should().Equal("project-a");
    }

    private static RecentProjectsRepository CreateRepository(TempDirectoryFixture fixture)
    {
        return new RecentProjectsRepository(new LocalAppDataPathProvider(fixture.RootPath));
    }

    private static RecentProject MakeRecentProject(string id, int index = 0, string? name = null)
    {
        return new RecentProject
        {
            ProjectId = id,
            Name = name ?? $"Project {index}",
            Path = Path.Combine("projects", id),
            LastOpenedAt = DateTimeOffset.UtcNow.AddMinutes(index).ToString("O"),
            Industry = "Support",
            Language = "en-US"
        };
    }
}
