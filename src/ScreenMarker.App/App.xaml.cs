using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.App.Composition;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Settings;
using ScreenMarker.App.Startup;
using ScreenMarker.App.Tray;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Infrastructure.Settings;
using ScreenMarker.Infrastructure.Startup;
using ScreenMarker.Rendering.Wpf.Input;
using ScreenMarker.Rendering.Wpf.Overlay;
using WpfMessageBox = System.Windows.MessageBox;

namespace ScreenMarker.App;

public partial class App : System.Windows.Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _ = StartAsync(e.Args);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }

    private async Task StartAsync(IReadOnlyCollection<string> arguments)
    {
        var options = StartupOptions.Parse(arguments);
        Properties["SkipGlobalHotkeys"] = options.IsAutomatedSmokeTest;
        Properties["IsAutomatedSmokeTest"] = options.IsAutomatedSmokeTest;

        try
        {
            _serviceProvider = ScreenMarkerHost.BuildServiceProvider();

            var singleInstanceService = _serviceProvider.GetRequiredService<ISingleInstanceService>();
            if (!options.IsAutomatedSmokeTest && !singleInstanceService.TryAcquire())
            {
                await singleInstanceService.SignalExistingInstanceAsync().ConfigureAwait(true);
                Shutdown(exitCode: 0);
                return;
            }

            var appSettings = await _serviceProvider.GetRequiredService<ISettingsStore>()
                .LoadAsync()
                .ConfigureAwait(true);
            _serviceProvider.GetRequiredService<AppSettingsProvider>().Update(appSettings);
            var drawingController = _serviceProvider.GetRequiredService<IOverlayDrawingController>();
            drawingController.CurrentStyle = new DrawingStyle(
                appSettings.Appearance.PenColor,
                appSettings.Appearance.PenThickness,
                appSettings.Appearance.PenOpacity);
            drawingController.SetHistoryLimit(appSettings.History.MaximumUndoActions);

            if (!options.IsAutomatedSmokeTest)
            {
                _serviceProvider.GetRequiredService<IStartupRegistrationService>()
                    .Apply(appSettings.Behavior.StartWithWindows, GetCurrentExecutablePath());
            }

            var lifecycle = _serviceProvider.GetRequiredService<ApplicationLifecycleService>();
            if (!options.IsAutomatedSmokeTest)
            {
                singleInstanceService.ActivationRequested += (_, _) =>
                {
                    Dispatcher.InvokeAsync(lifecycle.RestoreMainWindow);
                };
            }

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            MainWindow = mainWindow;
            lifecycle.AttachMainWindow(mainWindow);
            if (!options.IsAutomatedSmokeTest)
            {
                singleInstanceService.StartListening();
            }

            var shouldCreateTray = !options.IsAutomatedSmokeTest || options.IsTraySmokeTest;
            if (shouldCreateTray)
            {
                _serviceProvider.GetRequiredService<TrayIconService>().Initialize(appSettings);
            }

            if (options.IsNotebookSmokeTest)
            {
                _serviceProvider.GetRequiredService<IOverlayDrawingController>().EnterNotebookMode();
            }
            else if (options.IsOverlaySmokeTest)
            {
                _serviceProvider.GetRequiredService<IOverlayCoordinator>().ShowOverlays();
            }

            var launchHidden = options.IsTraySmokeTest
                || options.IsMinimizedRequested
                || (!options.IsAutomatedSmokeTest && appSettings.Behavior.LaunchMinimized);

            if (launchHidden)
            {
                mainWindow.InitializeHidden();
            }
            else
            {
                mainWindow.Show();
            }

            if (options.IsSettingsSmokeTest)
            {
                _serviceProvider.GetRequiredService<SettingsWindowService>().Show(mainWindow);
            }

            if (options.IsAutomatedSmokeTest)
            {
                var timer = new DispatcherTimer
                {
                    Interval = options.IsOverlaySmokeTest || options.IsNotebookSmokeTest || options.IsTraySmokeTest || options.IsSettingsSmokeTest
                        ? TimeSpan.FromMilliseconds(750)
                        : TimeSpan.FromMilliseconds(1),
                };

                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    lifecycle.RequestShutdown();
                };
                timer.Start();
            }
        }
        catch (Exception ex)
        {
            if (options.IsAutomatedSmokeTest)
            {
                Console.Error.WriteLine(ex);
            }
            else
            {
                WpfMessageBox.Show(
                    $"ScreenMarker could not start.{Environment.NewLine}{Environment.NewLine}{ex.Message}",
                    "ScreenMarker Startup Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }

            Shutdown(exitCode: 1);
        }
    }

    private static string GetCurrentExecutablePath()
    {
        return Environment.ProcessPath
            ?? Process.GetCurrentProcess().MainModule?.FileName
            ?? throw new InvalidOperationException("Unable to resolve the current executable path.");
    }
}
