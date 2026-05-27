using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using IntentOps.App.Composition;
using IntentOps.App.Services;
using IntentOps.App.Utilities;
using IntentOps.App.Views;
using IntentOps.Contracts.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IntentOps.App;

public partial class App : Application
{
    private const string AppMutexName = @"Local\IntentOpsStudio";
    private const string ApplicationTitle = "IntentOps Studio";

    private static Mutex? appMutex;

    private IHost? host;
    private int hasShownUnhandledExceptionMessage;

    public IServiceProvider Services =>
        host?.Services ?? throw new InvalidOperationException("Host not initialized.");

    protected override async void OnStartup(StartupEventArgs e)
    {
        appMutex = new Mutex(true, AppMutexName, out bool createdNew);

        if (!createdNew)
        {
            bool activatedExistingInstance = SingleInstanceWindowActivator.TryActivateExistingInstance(ApplicationTitle);

            appMutex.Dispose();
            appMutex = null;

            if (!activatedExistingInstance)
            {
                MessageBox.Show(
                    "IntentOps Studio is already running.",
                    ApplicationTitle,
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }

            Shutdown();
            return;
        }

        base.OnStartup(e);
        RegisterGlobalExceptionHandlers();

        try
        {
            host = Host.CreateDefaultBuilder()
                .ConfigureServices(ServiceRegistration.ConfigureServices)
                .Build();

            await host.StartAsync();

            SplashScreenWindow splashScreenWindow = Services.GetRequiredService<SplashScreenWindow>();
            splashScreenWindow.Show();
        }
        catch (Exception exception)
        {
            LogStartupFailure(exception);
            MessageBox.Show(
                UserFacingExceptionMessage.From(
                    exception,
                    "IntentOps Studio could not start. Check the log for details."),
                "IntentOps Studio startup failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown();
        }
    }

    private void LogStartupFailure(Exception exception)
    {
        Debug.WriteLine("IntentOps Studio failed during startup.");
        Debug.WriteLine(exception);

        try
        {
            ILogger<App>? logger = host?.Services.GetService<ILogger<App>>();
            logger?.LogCritical(exception, "IntentOps Studio failed during startup.");
        }
        catch (Exception loggingException)
        {
            Debug.WriteLine("IntentOps Studio failed to write startup failure to the logger.");
            Debug.WriteLine(loggingException);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (host is not null)
        {
            try
            {
                ISettingsRepository settingsRepository = host.Services.GetRequiredService<ISettingsRepository>();
                AppSessionState sessionState = host.Services.GetRequiredService<AppSessionState>();
                await settingsRepository.SaveAsync(sessionState.Settings, CancellationToken.None);
            }
            catch (Exception exception)
            {
                LogSettingsSaveFailure(exception);
            }

            UnregisterGlobalExceptionHandlers();

            await host.StopAsync(TimeSpan.FromSeconds(5));
            host.Dispose();
        }

        appMutex?.Dispose();
        appMutex = null;

        base.OnExit(e);
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
    }

    private void UnregisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException -= OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
        TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogGlobalUnhandledException(e.Exception, "Unhandled UI thread exception.");
        ShowGlobalUnhandledExceptionMessage(e.Exception);
        e.Handled = true;
    }

    private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        Exception? exception = e.ExceptionObject as Exception;
        LogGlobalUnhandledException(
            exception,
            $"Unhandled application domain exception. Is terminating: {e.IsTerminating}.",
            e.ExceptionObject);

        if (!e.IsTerminating)
        {
            ShowGlobalUnhandledExceptionMessage(exception);
        }
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogGlobalUnhandledException(e.Exception, "Unobserved task exception.");
        e.SetObserved();
        ShowGlobalUnhandledExceptionMessage(e.Exception);
    }

    private void LogGlobalUnhandledException(Exception? exception, string message, object? details = null)
    {
        Debug.WriteLine(message);

        if (exception is not null)
        {
            Debug.WriteLine(exception);
        }
        else if (details is not null)
        {
            Debug.WriteLine(details);
        }

        try
        {
            ILogger<App>? logger = host?.Services.GetService<ILogger<App>>();

            if (exception is not null)
            {
                logger?.LogCritical(exception, "{Message}", message);
            }
            else
            {
                logger?.LogCritical("{Message} Details: {Details}", message, details?.ToString());
            }
        }
        catch (Exception loggingException)
        {
            Debug.WriteLine("IntentOps Studio failed to write a global exception to the logger.");
            Debug.WriteLine(loggingException);
        }
    }

    private void ShowGlobalUnhandledExceptionMessage(Exception? exception)
    {
        if (Interlocked.Exchange(ref hasShownUnhandledExceptionMessage, 1) == 1)
        {
            return;
        }

        try
        {
            string message = exception is null
                ? "IntentOps Studio hit an unexpected problem. Check the log for details."
                : UserFacingExceptionMessage.From(
                    exception,
                    "IntentOps Studio hit an unexpected problem. Check the log for details.");

            void ShowMessage()
            {
                Window? owner = MainWindow;
                if (owner is not null && owner.IsVisible)
                {
                    MessageBox.Show(
                        owner,
                        message,
                        "IntentOps Studio error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error);
                    return;
                }

                MessageBox.Show(
                    message,
                    "IntentOps Studio error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }

            if (Dispatcher.CheckAccess())
            {
                ShowMessage();
            }
            else
            {
                Dispatcher.Invoke(ShowMessage);
            }
        }
        catch (Exception messageException)
        {
            Debug.WriteLine("IntentOps Studio failed to show a global exception message.");
            Debug.WriteLine(messageException);
        }
    }

    private void LogSettingsSaveFailure(Exception exception)
    {
        Debug.WriteLine("IntentOps Studio failed to save user settings during shutdown.");
        Debug.WriteLine(exception);

        try
        {
            ILogger<App>? logger = host?.Services.GetService<ILogger<App>>();
            logger?.LogError(exception, "Failed to save user settings during application shutdown.");
        }
        catch (Exception loggingException)
        {
            Debug.WriteLine("IntentOps Studio failed to write the shutdown settings error to the logger.");
            Debug.WriteLine(loggingException);
        }
    }
}
