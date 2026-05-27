using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.App.Views.Dialogs;
using IntentOps.Contracts.Abstractions;
using IntentOps.Contracts.Models;
using IntentOps.Core.Persistence;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public sealed partial class WelcomeViewModel : ObservableObject, IAsyncInitializable
{
    private readonly INavigationService navigationService;
    private readonly AppSessionState sessionState;
    private readonly ProjectRepository projectRepository;
    private readonly RecentProjectsRepository recentProjectsRepository;
    private readonly IAppPathProvider paths;
    private readonly IFileDialogService fileDialogService;
    private readonly INewProjectDialogService newProjectDialogService;
    private readonly IBusinessProfileRepository businessProfileRepository;
    private readonly IDialogService dialogService;
    private readonly IProjectDatabaseSecretStore secretStore;
    private readonly ProjectUnlockService projectUnlockService;
    private readonly ILogger<WelcomeViewModel> logger;

    public WelcomeViewModel(
        INavigationService navigationService,
        AppSessionState sessionState,
        ProjectRepository projectRepository,
        RecentProjectsRepository recentProjectsRepository,
        IAppPathProvider paths,
        IFileDialogService fileDialogService,
        INewProjectDialogService newProjectDialogService,
        IBusinessProfileRepository businessProfileRepository,
        IDialogService dialogService,
        IProjectDatabaseSecretStore secretStore,
        ProjectUnlockService projectUnlockService,
        ILogger<WelcomeViewModel> logger)
    {
        this.navigationService = navigationService;
        this.sessionState = sessionState;
        this.projectRepository = projectRepository;
        this.recentProjectsRepository = recentProjectsRepository;
        this.paths = paths;
        this.fileDialogService = fileDialogService;
        this.newProjectDialogService = newProjectDialogService;
        this.businessProfileRepository = businessProfileRepository;
        this.dialogService = dialogService;
        this.secretStore = secretStore;
        this.projectUnlockService = projectUnlockService;
        this.logger = logger;
    }

    public string Title => "Welcome to IntentOps Studio";

    public string Subtitle => "Operate, evaluate and improve your conversational AI systems fully offline.";

    public ObservableCollection<ProjectCardViewModel> RecentProjects { get; } = new();

    public bool HasRecentProjects => RecentProjects.Count > 0;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string? errorMessage;

    [ObservableProperty]
    private string? statusMessage;

    public async Task InitializeAsync(NavigationContext context, CancellationToken cancellationToken)
    {
        await ReloadRecentProjectsAsync();
    }

    [RelayCommand]
    private async Task NewProjectAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;

        NewProjectDialogResult? result = newProjectDialogService.ShowCreateProjectDialog();
        if (result is null)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ProjectMetadata metadata = await projectRepository.CreateAsync(
                result.Name,
                result.Description,
                result.Language,
                result.Industry,
                result.EncryptDatabase ? result.DatabasePassword : null,
                CancellationToken.None);

            await OpenProjectAsync(metadata.Id);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to create new project.");
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task BrowseProjectAsync()
    {
        ErrorMessage = null;
        StatusMessage = null;
        paths.EnsureDirectories();

        string? filePath = fileDialogService.PickProjectFile(paths.ProjectsDirectory);
        if (filePath is null)
        {
            return;
        }

        if (!string.Equals(Path.GetFileName(filePath), "project.json", StringComparison.OrdinalIgnoreCase))
        {
            ErrorMessage = "Select a valid IntentOps project.json file.";
            return;
        }

        string? parentDirectory = Path.GetDirectoryName(Path.GetFullPath(filePath));
        if (string.IsNullOrWhiteSpace(parentDirectory) || !IsInsideProjectsDirectory(parentDirectory))
        {
            ErrorMessage = "Only projects inside the local IntentOps workspace can be opened.";
            return;
        }

        string projectId = Path.GetFileName(parentDirectory);
        await OpenProjectAsync(projectId);
    }

    [RelayCommand]
    private async Task ImportBusinessProfileAsync()
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = null;
            paths.EnsureDirectories();
            string? filePath = fileDialogService.PickBusinessProfileFile(paths.ProjectsDirectory);

            if (filePath is null)
            {
                return;
            }

            BusinessProfile profile = await businessProfileRepository.ImportFromFileAsync(filePath, CancellationToken.None);
            NewProjectDialogResult? result = newProjectDialogService.ShowCreateProjectDialog();
            if (result is null)
            {
                return;
            }

            ProjectMetadata metadata = await projectRepository.CreateAsync(
                result.Name,
                result.Description ?? profile.Business.Description,
                result.Language,
                result.Industry ?? profile.Business.Industry,
                result.EncryptDatabase ? result.DatabasePassword : null,
                CancellationToken.None);

            await businessProfileRepository.SaveAsync(metadata.Id, profile, CancellationToken.None);
            metadata = await projectRepository.SynchronizeBusinessProfileSummaryAsync(metadata.Id, profile, CancellationToken.None);
            await OpenProjectAsync(metadata.Id);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to import business profile from welcome screen.");
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenRecentAsync(ProjectCardViewModel? project)
    {
        if (project is null)
        {
            return;
        }

        await OpenProjectAsync(project.ProjectId);
    }

    [RelayCommand]
    private async Task DeleteRecentAsync(ProjectCardViewModel? project)
    {
        if (project is null)
        {
            return;
        }

        bool confirmed = dialogService.Confirm(
            "Remove recent project",
            $"Remove '{project.Name}' from the recent projects list?");

        if (!confirmed)
        {
            return;
        }

        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = null;
            await recentProjectsRepository.RemoveAsync(project.ProjectId, CancellationToken.None);
            await ReloadRecentProjectsAsync();
            StatusMessage = "Project removed from recent list.";
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to remove recent project {ProjectId}.", project.ProjectId);
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task RefreshAsync()
    {
        return ReloadRecentProjectsAsync();
    }

    private async Task ReloadRecentProjectsAsync()
    {
        try
        {
            ErrorMessage = null;
            IReadOnlyList<RecentProject> projects = await recentProjectsRepository.ListAsync(CancellationToken.None);
            RecentProjects.Clear();

            foreach (RecentProject project in projects)
            {
                RecentProjects.Add(new ProjectCardViewModel(project));
            }

            OnPropertyChanged(nameof(HasRecentProjects));
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to reload recent projects.");
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
    }

    private async Task OpenProjectAsync(string projectId)
    {
        try
        {
            IsBusy = true;
            ErrorMessage = null;
            StatusMessage = null;

            ProjectMetadata? metadata = await projectRepository.LoadAsync(projectId, CancellationToken.None);
            if (metadata is null)
            {
                ErrorMessage = "Project file could not be loaded.";
                await recentProjectsRepository.RemoveAsync(projectId, CancellationToken.None);
                await ReloadRecentProjectsAsync();
                return;
            }

            ProjectUnlockResult unlock = await projectUnlockService.EnsureUnlockedAsync(metadata, CancellationToken.None);
            if (!unlock.IsUnlocked)
            {
                ErrorMessage = unlock.WasCanceled ? null : unlock.ErrorMessage;
                return;
            }

            metadata.LastOpenedAt = DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            await projectRepository.SaveAsync(metadata, CancellationToken.None);
            await recentProjectsRepository.AddAsync(new RecentProject
            {
                ProjectId = metadata.Id,
                Name = metadata.Name,
                Path = paths.GetProjectDirectory(metadata.Id),
                LastOpenedAt = metadata.LastOpenedAt,
                Industry = metadata.Industry,
                Language = metadata.Language
            }, CancellationToken.None);

            string? previousProjectId = sessionState.CurrentProjectId;
            sessionState.ClearProjectScope();
            if (previousProjectId is not null && previousProjectId != metadata.Id)
            {
                secretStore.ClearDatabasePassword(previousProjectId);
            }

            sessionState.CurrentProjectId = metadata.Id;
            sessionState.CurrentProject = metadata;
            sessionState.Settings.LastOpenedProjectId = metadata.Id;

            await navigationService.NavigateToAsync<ProjectDashboardViewModel>();
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to open project {ProjectId}.", projectId);
            ErrorMessage = UserFacingExceptionMessage.From(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool IsInsideProjectsDirectory(string selectedDirectory)
    {
        string projectsDirectory = Path.GetFullPath(paths.ProjectsDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string fullSelectedDirectory = Path.GetFullPath(selectedDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return fullSelectedDirectory.StartsWith(projectsDirectory, StringComparison.OrdinalIgnoreCase);
    }

}
