using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.App.Composition;
using ScreenMarker.App.Startup;

namespace ScreenMarker.App;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var options = StartupOptions.Parse(e.Args);

        try
        {
            _serviceProvider = ScreenMarkerHost.BuildServiceProvider();

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;

            if (options.IsSmokeTest)
            {
                Dispatcher.BeginInvoke(() =>
                {
                    mainWindow.Close();
                    Shutdown(exitCode: 0);
                });
            }

            mainWindow.Show();
        }
        catch (Exception ex)
        {
            if (!options.IsSmokeTest)
            {
                MessageBox.Show(
                    $"ScreenMarker could not start.{Environment.NewLine}{Environment.NewLine}{ex.Message}",
                    "ScreenMarker Startup Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }

            Shutdown(exitCode: 1);
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}
