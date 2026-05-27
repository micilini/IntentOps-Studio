using IntentOps.App.Logging;
using IntentOps.App.Navigation;
using IntentOps.App.Services;
using IntentOps.App.ViewModels;
using IntentOps.App.Views;
using IntentOps.App.Views.Dialogs;
using IntentOps.Core.Composition;
using IntentOps.Contracts.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.Composition;

internal static class ServiceRegistration
{
    public static void ConfigureServices(HostBuilderContext context, IServiceCollection services)
    {
        services.AddIntentOpsCore();
        services.RemoveAll<IProjectDatabaseSecretProvider>();
        services.RemoveAll<IProjectDatabaseSecretStore>();
        services.AddSingleton<ProjectDatabaseSecretStore>();
        services.AddSingleton<IProjectDatabaseSecretProvider>(sp => sp.GetRequiredService<ProjectDatabaseSecretStore>());
        services.AddSingleton<IProjectDatabaseSecretStore>(sp => sp.GetRequiredService<ProjectDatabaseSecretStore>());
        services.AddSingleton<ILoggerProvider, IntentOpsFileLoggerProvider>();

        services.AddLogging(builder =>
        {
            builder.SetMinimumLevel(LogLevel.Information);
            builder.AddDebug();
        });

        services.AddSingleton<AppSessionState>();
        services.AddSingleton<IFileDialogService, FileDialogService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IClipboardService, ClipboardService>();
        services.AddSingleton<IFileSystemDialogService, FileSystemDialogService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<INewProjectDialogService, NewProjectDialogService>();
        services.AddSingleton<IUnlockProjectDialogService, UnlockProjectDialogService>();
        services.AddSingleton<ProjectUnlockService>();
        services.AddSingleton<IIntentEditorDialogService, IntentEditorDialogService>();
        services.AddSingleton<INavigationService, NavigationService>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<MainWindow>();
        services.AddTransient<SplashScreenViewModel>();
        services.AddTransient<SplashScreenWindow>();
        services.AddTransient<WelcomeViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<ProjectDashboardViewModel>();
        services.AddTransient<NewProjectDialogViewModel>();
        services.AddTransient<UnlockProjectDialogViewModel>();
        services.AddTransient<BusinessProfileViewModel>();
        services.AddTransient<ImportConversationsViewModel>();
        services.AddTransient<ImportProgressViewModel>();
        services.AddTransient<ReviewSamplesViewModel>();
        services.AddTransient<DatasetViewModel>();
        services.AddTransient<TrainModelViewModel>();
        services.AddTransient<EvaluationViewModel>();
        services.AddTransient<RecommendationsViewModel>();
        services.AddTransient<ReportsViewModel>();
        services.AddTransient<IntentEditorDialogViewModel>();
        services.AddTransient<IntentEditorDialog>();
        services.AddTransient<UnlockProjectDialog>();
    }
}
