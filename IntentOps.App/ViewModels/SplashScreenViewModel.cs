using CommunityToolkit.Mvvm.ComponentModel;
using IntentOps.App.Services;
using IntentOps.Contracts;
using IntentOps.Contracts.Abstractions;
using IntentOps.Core.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.ViewModels;

public partial class SplashScreenViewModel : ObservableObject
{
    private readonly IAppPathProvider pathProvider;
    private readonly ISettingsRepository settingsRepository;
    private readonly RecentProjectsRepository recentProjectsRepository;
    private readonly AppSessionState sessionState;
    private readonly IServiceProvider services;
    private readonly ILogger<SplashScreenViewModel> logger;

    public SplashScreenViewModel(
        IAppPathProvider pathProvider,
        ISettingsRepository settingsRepository,
        RecentProjectsRepository recentProjectsRepository,
        AppSessionState sessionState,
        IServiceProvider services,
        ILogger<SplashScreenViewModel> logger)
    {
        this.pathProvider = pathProvider;
        this.settingsRepository = settingsRepository;
        this.recentProjectsRepository = recentProjectsRepository;
        this.sessionState = sessionState;
        this.services = services;
        this.logger = logger;
    }

    public event Action? LoadingComplete;

    public string ApplicationVersion => ProductInfo.DisplayVersion;

    [ObservableProperty]
    private int progressValue;

    [ObservableProperty]
    private string loadingMessage = "Starting IntentOps Studio...";

    public async Task InitializeAsync()
    {
        logger.LogInformation("Starting IntentOps Studio splash initialization.");
        await RunStartupStepAsync(
            "Preparing local workspace...",
            20,
            () =>
            {
                pathProvider.EnsureDirectories();
                return Task.CompletedTask;
            });

        await RunStartupStepAsync(
            "Loading user preferences...",
            45,
            async () =>
            {
                sessionState.Settings = await settingsRepository.LoadAsync(CancellationToken.None);
            });

        await RunStartupStepAsync(
            "Reading recent projects...",
            65,
            async () =>
            {
                _ = await recentProjectsRepository.ListAsync(CancellationToken.None);
            });

        await RunStartupStepAsync(
            "Preparing navigation shell...",
            90,
            () =>
            {
                _ = services.GetRequiredService<global::IntentOps.App.MainWindow>();
                return Task.CompletedTask;
            });

        await RunStartupStepAsync(
            "Ready.",
            100,
            static () => Task.CompletedTask);

        LoadingComplete?.Invoke();
        logger.LogInformation("Completed IntentOps Studio splash initialization.");
    }

    private async Task RunStartupStepAsync(
        string message,
        int progress,
        Func<Task> work)
    {
        LoadingMessage = message;
        await Task.Yield();

        await work();

        ProgressValue = progress;
        await Task.Yield();
    }
}
