using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Contracts.Options;

namespace IntentOps.Core.Persistence;

public sealed class RecentProjectsRepository
{
    private readonly IAppPathProvider _paths;

    public RecentProjectsRepository(IAppPathProvider paths)
    {
        _paths = paths;
    }

    public async Task<IReadOnlyList<RecentProject>> ListAsync(CancellationToken ct)
    {
        _paths.EnsureDirectories();
        RecentProjectsDocument document = await LoadDocumentAsync(ct);
        return document.Projects;
    }

    public async Task AddAsync(RecentProject project, CancellationToken ct)
    {
        _paths.EnsureDirectories();
        RecentProjectsDocument document = await LoadDocumentAsync(ct);
        List<RecentProject> projects = document.Projects
            .Where(existing => !string.Equals(existing.ProjectId, project.ProjectId, StringComparison.OrdinalIgnoreCase))
            .Prepend(project)
            .Take(DefaultValues.MaxRecentProjects)
            .ToList();

        await SaveDocumentAsync(new RecentProjectsDocument { Projects = projects }, ct);
    }

    public async Task RemoveAsync(string projectId, CancellationToken ct)
    {
        _paths.EnsureDirectories();
        RecentProjectsDocument document = await LoadDocumentAsync(ct);
        List<RecentProject> projects = document.Projects
            .Where(project => !string.Equals(project.ProjectId, projectId, StringComparison.OrdinalIgnoreCase))
            .ToList();

        await SaveDocumentAsync(new RecentProjectsDocument { Projects = projects }, ct);
    }

    private Task<RecentProjectsDocument> LoadDocumentAsync(CancellationToken ct)
    {
        return JsonFileStorage.LoadOrDefaultAsync(_paths.RecentProjectsFilePath, static () => new RecentProjectsDocument(), ct);
    }

    private Task SaveDocumentAsync(RecentProjectsDocument document, CancellationToken ct)
    {
        return JsonFileStorage.SaveAsync(_paths.RecentProjectsFilePath, document, ct);
    }

    private sealed class RecentProjectsDocument
    {
        public IReadOnlyList<RecentProject> Projects { get; init; } = Array.Empty<RecentProject>();
    }
}
