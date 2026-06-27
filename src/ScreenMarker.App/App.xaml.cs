using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.App.Composition;
using ScreenMarker.App.Startup;
using ScreenMarker.Rendering.Wpf.Input;
using ScreenMarker.Rendering.Wpf.Overlay;

namespace ScreenMarker.App;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var options = StartupOptions.Parse(e.Args);
        Properties["SkipGlobalHotkeys"] = options.IsAutomatedSmokeTest;

        try
        {
            _serviceProvider = ScreenMarkerHost.BuildServiceProvider();

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;

            if (options.IsNotebookSmokeTest)
            {
                _serviceProvider.GetRequiredService<IOverlayDrawingController>().EnterNotebookMode();
            }
            else if (options.IsOverlaySmokeTest)
            {
                _serviceProvider.GetRequiredService<IOverlayCoordinator>().ShowOverlays();
            }

            if (options.IsAutomatedSmokeTest)
            {
                var timer = new DispatcherTimer
                {
                    Interval = options.IsOverlaySmokeTest || options.IsNotebookSmokeTest
                        ? TimeSpan.FromMilliseconds(750)
                        : TimeSpan.FromMilliseconds(1),
                };

                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    mainWindow.Close();
                    Shutdown(exitCode: 0);
                };
                timer.Start();
            }

            mainWindow.Show();
        }
        catch (Exception ex)
        {
            if (options.IsAutomatedSmokeTest)
            {
                Console.Error.WriteLine(ex);
            }
            else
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
