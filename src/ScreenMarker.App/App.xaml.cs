using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.App.Composition;
using ScreenMarker.App.Dialogs;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Settings;
using ScreenMarker.App.Startup;
using ScreenMarker.App.Tray;
using ScreenMarker.Core.Application;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.Settings;
using ScreenMarker.Infrastructure.Diagnostics;
using ScreenMarker.Infrastructure.Settings;
using ScreenMarker.Infrastructure.Startup;
using ScreenMarker.Rendering.Wpf.Diagnostics;
using ScreenMarker.Rendering.Wpf.Input;
using ScreenMarker.Rendering.Wpf.Monitors;
using ScreenMarker.Rendering.Wpf.Overlay;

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
            drawingController.ConfigureFreehandInput(
                appSettings.Drawing.MinimumPointDistance,
                appSettings.Drawing.SmoothingEnabled,
                appSettings.Drawing.SmoothingStrength);
            drawingController.ConfigurePreviewFrameRate(appSettings.Rendering.ActiveFrameRateLimit);

            if (appSettings.Rendering.DiagnosticsEnabled)
            {
                await TryWriteStartupDiagnosticsAsync(appSettings, drawingController).ConfigureAwait(true);
            }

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

            var gettingStarted = _serviceProvider.GetRequiredService<GettingStartedService>();
            var showGettingStarted = !options.IsAutomatedSmokeTest && !options.IsMinimizedRequested && gettingStarted.ShouldShow;
            var launchHidden = showGettingStarted || options.IsTraySmokeTest || options.IsMinimizedRequested
                || (!options.IsAutomatedSmokeTest && appSettings.Behavior.LaunchMinimized);

            if (launchHidden)
            {
                mainWindow.InitializeHidden();
            }
            else
            {
                await mainWindow.ShowNavigationAsync().ConfigureAwait(true);
            }

            if (showGettingStarted)
            {
                gettingStarted.Show();
            }

            if (options.IsSettingsSmokeTest)
            {
                mainWindow.OpenSettingsPanel();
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
            await TryWriteStartupFailureDiagnosticsAsync(ex).ConfigureAwait(true);

            if (options.IsAutomatedSmokeTest)
            {
                Console.Error.WriteLine(ex);
            }
            else
            {
                GlassNotice.ShowMessage(
                    $"{ScreenMarkerIdentity.DisplayName} Startup Error",
                    $"{ScreenMarkerIdentity.DisplayName} could not start.{Environment.NewLine}{Environment.NewLine}{ex.Message}",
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

    private async Task TryWriteStartupDiagnosticsAsync(
        AppSettings appSettings,
        IOverlayDrawingController drawingController)
    {
        if (_serviceProvider is null)
        {
            return;
        }

        try
        {
            var renderingDiagnostics = _serviceProvider.GetRequiredService<IRenderingDiagnosticsProvider>().Capture();
            var overlayDiagnostics = drawingController.CaptureDiagnostics();
            var monitors = _serviceProvider.GetRequiredService<IMonitorEnumerator>().GetMonitors();
            using var process = Process.GetCurrentProcess();

            var properties = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["app.version"] = typeof(App).Assembly.GetName().Version?.ToString() ?? "unknown",
                ["process.id"] = process.Id.ToString(CultureInfo.InvariantCulture),
                ["process.architecture"] = RuntimeInformation.ProcessArchitecture.ToString(),
                ["process.workingSetBytes"] = process.WorkingSet64.ToString(CultureInfo.InvariantCulture),
                ["gc.totalMemoryBytes"] = GC.GetTotalMemory(forceFullCollection: false).ToString(CultureInfo.InvariantCulture),
                ["environment.processorCount"] = Environment.ProcessorCount.ToString(CultureInfo.InvariantCulture),
                ["rendering.tier"] = renderingDiagnostics.Tier.ToString(CultureInfo.InvariantCulture),
                ["rendering.usesHardwareAcceleration"] = renderingDiagnostics.UsesHardwareAcceleration.ToString(CultureInfo.InvariantCulture),
                ["settings.rendering.quality"] = appSettings.Rendering.Quality.ToString(),
                ["settings.rendering.preferHardwareAcceleration"] = appSettings.Rendering.PreferHardwareAcceleration.ToString(CultureInfo.InvariantCulture),
                ["settings.rendering.activeFrameRateLimit"] = appSettings.Rendering.ActiveFrameRateLimit.ToString(CultureInfo.InvariantCulture),
                ["drawing.elementCount"] = overlayDiagnostics.ElementCount.ToString(CultureInfo.InvariantCulture),
                ["drawing.totalPointCount"] = overlayDiagnostics.TotalPointCount.ToString(CultureInfo.InvariantCulture),
                ["drawing.toolMode"] = overlayDiagnostics.ToolMode.ToString(),
                ["drawing.notebookMode"] = overlayDiagnostics.IsNotebookModeEnabled.ToString(CultureInfo.InvariantCulture),
                ["monitor.count"] = monitors.Count.ToString(CultureInfo.InvariantCulture),
            };

            for (var index = 0; index < monitors.Count; index++)
            {
                AddMonitorDiagnostics(properties, index, monitors[index]);
            }

            await _serviceProvider.GetRequiredService<IDiagnosticsLogWriter>()
                .AppendEntryAsync("startup", properties)
                .ConfigureAwait(true);
        }
        catch (Exception ex) when (IsRecoverableDiagnosticsFailure(ex))
        {
            Debug.WriteLine($"{ScreenMarkerIdentity.DisplayName} diagnostics logging failed: {ex.Message}");
        }
    }

    private async Task TryWriteStartupFailureDiagnosticsAsync(Exception exception)
    {
        if (_serviceProvider is null)
        {
            return;
        }

        try
        {
            await _serviceProvider.GetRequiredService<IDiagnosticsLogWriter>()
                .AppendEntryAsync(
                    "startup.failure",
                    new Dictionary<string, string>(StringComparer.Ordinal)
                    {
                        ["exception.type"] = exception.GetType().FullName ?? exception.GetType().Name,
                        ["exception.hresult"] = exception.HResult.ToString(CultureInfo.InvariantCulture),
                        ["exception.message"] = exception.Message,
                    })
                .ConfigureAwait(true);
        }
        catch (Exception ex) when (IsRecoverableDiagnosticsFailure(ex))
        {
            Debug.WriteLine($"{ScreenMarkerIdentity.DisplayName} startup failure logging failed: {ex.Message}");
        }
    }

    private static void AddMonitorDiagnostics(
        Dictionary<string, string> properties,
        int index,
        DisplayMonitor monitor)
    {
        properties[$"monitor.{index}.device"] = monitor.DeviceName;
        properties[$"monitor.{index}.primary"] = monitor.IsPrimary.ToString(CultureInfo.InvariantCulture);
        properties[$"monitor.{index}.dpiScale"] = FormattableString.Invariant($"{monitor.DpiScaleX:0.###},{monitor.DpiScaleY:0.###}");
        properties[$"monitor.{index}.boundsPixels"] = FormatRect(monitor.BoundsPixels);
        properties[$"monitor.{index}.boundsDip"] = FormatRect(monitor.BoundsDeviceIndependent);
    }

    private static string FormatRect(CanvasRect rect)
    {
        return FormattableString.Invariant($"{rect.X:0.###},{rect.Y:0.###},{rect.Width:0.###},{rect.Height:0.###}");
    }

    private static bool IsRecoverableDiagnosticsFailure(Exception exception)
    {
        return exception is IOException
            or UnauthorizedAccessException
            or System.ComponentModel.Win32Exception
            or InvalidOperationException;
    }
}
