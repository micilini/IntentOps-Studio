using System.Windows;
using IntentOps.App.Utilities;
using IntentOps.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace IntentOps.App.Views;

public partial class SplashScreenWindow : Window
{
    private readonly SplashScreenViewModel viewModel;
    private readonly ILogger<SplashScreenWindow> logger;

    public SplashScreenWindow(
        SplashScreenViewModel viewModel,
        ILogger<SplashScreenWindow> logger)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        this.logger = logger;
        DataContext = viewModel;
        viewModel.LoadingComplete += OnLoadingComplete;
        Closed += OnClosed;
    }

    private async void Window_ContentRendered(object sender, EventArgs e)
    {
        try
        {
            await viewModel.InitializeAsync();
        }
        catch (Exception exception)
        {
            logger.LogCritical(exception, "IntentOps Studio failed during splash startup.");
            MessageBox.Show(
                UserFacingExceptionMessage.From(
                    exception,
                    "IntentOps Studio could not finish startup. Check the log for details."),
                "IntentOps Studio startup failed",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Application.Current.Shutdown();
        }
    }

    private void OnLoadingComplete()
    {
        Application.Current.Dispatcher.Invoke(() =>
        {
            MainWindow mainWindow = ((App)Application.Current).Services.GetRequiredService<MainWindow>();
            Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            Close();
        });
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        viewModel.LoadingComplete -= OnLoadingComplete;
        Closed -= OnClosed;
    }
}
