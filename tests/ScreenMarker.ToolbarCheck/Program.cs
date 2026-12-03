using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Extensions.DependencyInjection;
using ScreenMarker.App;
using ScreenMarker.App.Composition;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Dialogs;
using ScreenMarker.App.Tray;
using ScreenMarker.App.Navigation;
using ScreenMarker.App.Startup;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.Settings;
using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Hotkeys;
using ScreenMarker.Infrastructure.Settings;
using ScreenMarker.Infrastructure.Startup;
using ScreenMarker.Infrastructure.Storage;
using ScreenMarker.Rendering.Wpf.Input;
using Drawing = System.Drawing;
using System.Windows.Threading;
using Forms = System.Windows.Forms;

namespace ScreenMarker.ToolbarCheck;

internal static class Program
{
    private const long NoActivate = 0x08000000;
    private const long Layered = 0x00080000;
    private const uint LeftDown = 0x0002;
    private const uint LeftUp = 0x0004;
    private const uint ForegroundEvent = 3;
    private const int ChangeFixturePaletteMessage = 0x8001;

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--fixture" or "--fixture-normal"])
        {
            RunFixture(topmost: args[0] == "--fixture");
            return 0;
        }

        if (args is ["--check-default-shortcuts"])
        {
            using var service = new GlobalHotkeyService(new Win32GlobalHotkeyNativeMethods());
            var result = service.ApplyShortcuts(0, AppSettings.CreateDefault().KeyboardShortcuts);
            Console.WriteLine($"Default registrations: {result.Succeeded}");
            foreach (var failure in result.Failures)
            {
                Console.WriteLine($"{failure.ActionId}: {failure.Gesture} - {failure.Message}");
            }

            return result.Succeeded ? 0 : 1;
        }

        var appearance = args.LastOrDefault() switch
        {
            "--light" => AppearanceMode.Light,
            "--dark" => AppearanceMode.Dark,
            _ => AppearanceMode.System,
        };
        if (appearance != AppearanceMode.System)
        {
            args = args[..^1];
        }

        var shellOnly = args is ["--shell-capture", _];
        var motionOnly = args is ["--motion"] or ["--motion", _];
        var guideOnly = args is ["--onboarding"] or ["--onboarding", _];
        var memoryOnly = args is ["--idle-memory"];
        var captureDirectory = args is ["--capture" or "--shell-capture" or "--motion" or "--onboarding", var directory] ? directory : null;
        var drawingOnly = args is ["--drawing"];
        if (args.Length != 0 && captureDirectory is null && !drawingOnly && !motionOnly && !guideOnly && !memoryOnly)
        {
            Console.Error.WriteLine("Usage: ScreenMarker.ToolbarCheck [--capture DIRECTORY | --shell-capture DIRECTORY | --drawing | --motion [DIRECTORY] | --onboarding [DIRECTORY] | --idle-memory] [--light | --dark]");
            return 2;
        }

        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };

        app.Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("pack://application:,,,/ScreenMarker;component/Themes/LiquidGlass.xaml"),
        });
        app.Properties["SkipGlobalHotkeys"] = true;
        app.Properties["EnableAltWheelProbe"] = !motionOnly && !guideOnly && !memoryOnly;
        app.Properties["IsAutomatedSmokeTest"] = true;
        var exitCode = 1;
        using var services = CreateServices();
        var settingsProvider = services.GetRequiredService<AppSettingsProvider>();
        var settings = settingsProvider.Current;
        settingsProvider.Update(settings with { Appearance = settings.Appearance with { Mode = appearance } });

        _ = app.Dispatcher.InvokeAsync(async () =>
        {
            try
            {
                if (memoryOnly)
                {
                    await MeasureIdleAsync(app, services);
                }
                else
                {
                    await VerifyAsync(app, services, captureDirectory, drawingOnly, shellOnly, motionOnly, guideOnly);
                }

                exitCode = 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
            }
            finally
            {
                app.Shutdown(exitCode);
            }
        });

        return app.Run();
    }

    private static async Task VerifyAsync(
        Application app, ServiceProvider services, string? captureDirectory, bool drawingOnly, bool shellOnly, bool motionOnly, bool guideOnly)
    {
        using var fixture = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, guideOnly ? "--fixture-normal" : "--fixture")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
        }) ?? throw new InvalidOperationException("Could not start the foreground fixture.");

        var cursorSaved = GetCursorPos(out var savedCursor);
        try
        {
            var foreground = await FindFixtureAsync(fixture);
            var lifecycle = services.GetRequiredService<ApplicationLifecycleService>();
            var toolbar = services.GetRequiredService<MainWindow>();
            var viewModel = (MainViewModel)toolbar.DataContext;
            app.MainWindow = toolbar;
            lifecycle.AttachMainWindow(toolbar);
            lifecycle.SetTrayAvailable(true);
            if (guideOnly)
            {
                await VerifyGettingStartedAsync(app, services, toolbar, viewModel, captureDirectory);
                return;
            }

            if (shellOnly)
            {
                await VerifyShellAsync(app, services, foreground, captureDirectory!);
                return;
            }

            if (motionOnly)
            {
                await VerifyMotionAsync(app, services, toolbar, foreground, captureDirectory);
                return;
            }

            if (drawingOnly)
            {
                toolbar.ShowNavigation();
                await SettleAsync();
                await VerifyDrawingAsync(toolbar, foreground, services.GetRequiredService<IOverlayDrawingController>());
                return;
            }

            toolbar.InitializeHidden();
            var hwnd = new WindowInteropHelper(toolbar).Handle;
            var dpi = GetDpiForWindow(hwnd);
            var workArea = Bounds(foreground);
            var center = new NativePoint(workArea.Left + workArea.Width / 2, workArea.Top + workArea.Height / 2);
            VerifyPlacement();
            var activatedWhileCollapsed = false;
            var allowSettingsActivation = false;
            WinEventCallback callback = (_, _, handle, _, _, _, _) =>
            {
                if (handle == hwnd && !allowSettingsActivation)
                {
                    activatedWhileCollapsed = true;
                }
            };
            var hook = SetWinEventHook(ForegroundEvent, ForegroundEvent, 0, callback, 0, 0, 0);
            Require(hook != 0, "The Win32 foreground event hook could not be installed.");
            const ushort leftAlt = 0xA4;
            const ushort f24 = 0x87;
            try
            {
                Require(!IsWindowVisible(hwnd), "The navigation wheel opened before Alt was held.");
                Require(SetCursorPos(center.X, center.Y), "Could not center the test pointer.");
                SendKey(leftAlt, false);
                SendKey(leftAlt, true);
                await SettleAsync();
                Require(!IsWindowVisible(hwnd), "A brief Alt tap opened the wheel.");

                SendKey(leftAlt, false);
                SendKey(f24, false);
                SendKey(f24, true);
                await SettleAsync();
                Require(!IsWindowVisible(hwnd), "A chord with Alt opened the wheel.");
                SendKey(leftAlt, true);
                await SettleAsync();

                SendKey(leftAlt, false);
                await SettleAsync();
                Require(IsWindowVisible(hwnd), "Holding Alt did not show the wheel.");
                var style = GetWindowLongPtr(hwnd, -20).ToInt64();
                Require((style & NoActivate) != 0 && (style & Layered) != 0,
                    "The navigation wheel must be layered and must suppress activation.");
                Require(GetForegroundWindow() == foreground, "Showing the navigation wheel stole foreground focus.");
                Console.WriteLine($"DPI: {dpi} ({dpi * 100 / 96}%); foreground fixture: 0x{foreground:X}; wheel: 0x{hwnd:X}; extended style: 0x{style:X}");

                var swatches = Buttons(toolbar).Where(button => button.Command == viewModel.ColorCommand).ToArray();
                Require(swatches.Length == 9, "Expected all nine quick colors.");
                var before = viewModel.SelectedColorHex;
                Click(swatches.First(button => button.CommandParameter is ColorPaletteItem item && item.Hex != before), hwnd);
                await SettleAsync();
                Require(viewModel.SelectedColorHex != before, "The physical click did not select a quick color.");
                Require(GetForegroundWindow() == foreground, "A color click stole foreground focus.");

                var bounds = Bounds(hwnd);
                Require(workArea.Contains(bounds), "The radial wheel extends outside the desktop work area.");
                Require(Buttons(toolbar).Count(button => button.Command == viewModel.ThicknessCommand) == 4, "Expected all four thickness controls.");
                Require(Buttons(toolbar).Count(button => button is WheelSegment) == 6, "Expected six tool segments.");
                SendKey(leftAlt, true);
                await SettleAsync();
                Require(!IsWindowVisible(hwnd), "Releasing Alt did not dismiss the wheel.");
                Require(GetForegroundWindow() == foreground, "Dismissing the wheel stole foreground focus.");

                if (captureDirectory is not null)
                {
                    Directory.CreateDirectory(captureDirectory);
                    Require(SetCursorPos(center.X, center.Y), "Could not reset the test pointer.");
                    SendKey(leftAlt, false);
                    await SettleAsync();
                    await CaptureAsync(captureDirectory, "01-wheel-cool", Bounds(hwnd));
                    SendKey(leftAlt, true);
                    await SettleAsync();
                    Require(PostMessage(foreground, ChangeFixturePaletteMessage, 0, 0), "Could not change the fixture palette.");
                    await SettleAsync();
                }

                for (var index = 0; index < 3; index++)
                {
                    Require(SetCursorPos(center.X, center.Y), "Could not reset the test pointer.");
                    SendKey(leftAlt, false);
                    await SettleAsync();
                    Require(IsWindowVisible(hwnd), "The wheel did not reappear when Alt was held again.");
                    if (index == 0 && captureDirectory is not null)
                    {
                        await CaptureAsync(captureDirectory, "02-wheel-warm", Bounds(hwnd));
                    }

                    var settings = Buttons(toolbar).Single(button => button.Command == viewModel.SettingsCommand && button.IsVisible);
                    allowSettingsActivation = true;
                    Click(settings, hwnd);
                    await SettleAsync();
                    SendKey(leftAlt, true);
                    await SettleAsync();
                    Require(viewModel.IsSettingsPanelOpen && IsWindowVisible(hwnd), "Settings did not stay open after Alt release.");
                    Require((GetWindowLongPtr(hwnd, -20).ToInt64() & NoActivate) == 0, "Settings does not permit intentional keyboard focus.");
                    Require(Bounds(hwnd).Width > bounds.Width, "The center button did not expand the same HWND.");
                    Require(GetForegroundWindow() == hwnd, "The deliberate Settings click did not give Settings keyboard focus.");
                    if (index == 0)
                    {
                        await VerifySettingsAsync(toolbar, viewModel, hwnd, captureDirectory);
                    }

                    viewModel.CloseSettingsPanel();
                    await SettleAsync();
                    Require(!IsWindowVisible(hwnd) && GetForegroundWindow() == foreground,
                        "Closing Settings did not dismiss it and restore the foreground fixture.");
                    allowSettingsActivation = false;
                }

                Require(!activatedWhileCollapsed, "The wheel briefly became foreground during a passive interaction.");
                Console.WriteLine("PASS: Alt hold/release, non-activating swatch click, six tools, nine colors, four thicknesses, and three Settings expand/close cycles.");
            }
            finally
            {
                SendKey(leftAlt, true);
                UnhookWinEvent(hook);
                GC.KeepAlive(callback);
            }
        }
        finally
        {
            if (cursorSaved)
            {
                _ = SetCursorPos(savedCursor.X, savedCursor.Y);
            }

            if (!fixture.HasExited)
            {
                fixture.CloseMainWindow();
                if (!fixture.WaitForExit(1500))
                {
                    fixture.Kill();
                }
            }
        }
    }

    private static async Task MeasureIdleAsync(Application app, ServiceProvider services)
    {
        var toolbar = services.GetRequiredService<MainWindow>();
        var lifecycle = services.GetRequiredService<ApplicationLifecycleService>();
        app.MainWindow = toolbar;
        lifecycle.AttachMainWindow(toolbar);
        services.GetRequiredService<TrayIconService>().Initialize(AppSettings.CreateDefault());
        toolbar.InitializeHidden();
        await Task.Delay(1000);
        using var process = Process.GetCurrentProcess();
        Console.WriteLine($"Private memory {process.PrivateMemorySize64 / 1048576.0:F2} MiB; working set {process.WorkingSet64 / 1048576.0:F2} MiB");
    }

    private static async Task VerifyGettingStartedAsync(Application app, ServiceProvider services, MainWindow toolbar,
        MainViewModel viewModel, string? captureDirectory)
    {
        toolbar.InitializeHidden();
        var guide = services.GetRequiredService<GettingStartedService>();
        Require(guide.ShouldShow, "The guide did not detect an empty profile.");
        guide.Show();
        await SettleAsync();
        var welcome = app.Windows.OfType<GettingStartedWindow>().Single();
        Require(welcome.Title == "Getting started with Markio" && ((TextBlock)welcome.FindName("BrandName")).Text == "Markio"
            && ((TextBlock)welcome.FindName("Description")).Text.Contains("When Markio is tucked away", StringComparison.Ordinal),
            "The first-run guide did not show Markio consistently.");
        VerifyThemeContrast(app);
        var hwnd = new WindowInteropHelper(welcome).Handle;
        Require(GetForegroundWindow() == hwnd && !toolbar.IsVisible, "The guide did not open as the first foreground window.");
        if (captureDirectory is not null)
        {
            Directory.CreateDirectory(captureDirectory);
            await CaptureAsync(captureDirectory, "getting-started", Bounds(hwnd));
        }

        var next = (Button)welcome.FindName("NextButton");
        Click(next, hwnd);
        await SettleAsync();
        var heading = (TextBlock)welcome.FindName("Heading");
        Require(heading.Text == "Pick a tool and draw", "The guide did not advance to wheel instructions.");
        Click((Button)welcome.FindName("BackButton"), hwnd);
        await SettleAsync();
        Require(heading.Text == "Mark up your screen", "Back did not return to the first page.");
        Click(next, hwnd);
        await SettleAsync();
        Click(next, hwnd);
        await SettleAsync();
        var canvas = (InkCanvas)welcome.FindName("PracticeCanvas");
        Require(canvas.IsVisible, "The practice canvas did not appear on the final page.");
        var from = canvas.PointToScreen(new Point(24, 25));
        Require(SetCursorPos((int)from.X, (int)from.Y), "Could not move onto the practice canvas.");
        SendMouse(LeftDown);
        try
        {
            for (var index = 1; index <= 30; index++)
            {
                Require(SetCursorPos((int)from.X + index * 2, (int)from.Y + index / 2), "Could not draw practice ink.");
                await Task.Delay(7);
            }
        }
        finally
        {
            SendMouse(LeftUp);
        }

        await SettleAsync();
        Require(canvas.Strokes.Count == 1 && services.GetRequiredService<IOverlayDrawingController>().CurrentState.Elements.Count == 0,
            "Practice ink did not stay inside the walkthrough.");
        if (captureDirectory is not null)
        {
            await CaptureAsync(captureDirectory, "practice", Bounds(hwnd));
        }

        var originalWidth = welcome.Width;
        welcome.Width = welcome.MinWidth;
        await SettleAsync();
        Require(((FrameworkElement)welcome.FindName("ArtworkPane")).Visibility == Visibility.Collapsed,
            "The compact guide did not make room for all its controls.");
        welcome.Width = originalWidth;
        await SettleAsync();
        Click(next, hwnd);
        await SettleAsync();
        var reloaded = new GettingStartedService(services.GetRequiredService<SettingsPathProvider>(),
            services.GetRequiredService<AppSettingsProvider>());
        Require(!reloaded.ShouldShow, "The completed guide would reappear at next launch.");
        toolbar.OpenSettingsPanel();
        await SettleAsync();
        Require(toolbar.Title == "Markio" && Visuals<TextBlock>(toolbar).Any(text => text.Text == "Markio Settings"),
            "The Settings panel did not display Markio.");
        viewModel.Settings.ShowGettingStartedCommand.Execute(null);
        await SettleAsync();
        var replay = app.Windows.OfType<GettingStartedWindow>().Single();
        Require(replay.Owner == toolbar, "Reopening the guide from Settings did not place it above the Settings window.");
        Click((Button)replay.FindName("SkipButton"), new WindowInteropHelper(replay).Handle);
        await SettleAsync();
        Require(!app.Windows.OfType<GettingStartedWindow>().Any(), "Skip did not dismiss the guide.");
        Console.WriteLine("PASS: First-run guide, Back and Next, isolated practice ink, completion persistence, replay, and Skip.");
    }

    private static async Task VerifyMotionAsync(
        Application app, ServiceProvider services, MainWindow toolbar, nint foreground, string? directory)
    {
        var backdrop = Bounds(foreground);
        using (var sample = DesktopGlass.Sample(new Drawing.Rectangle(backdrop.Left + backdrop.Width / 4,
            backdrop.Top + backdrop.Height / 4, backdrop.Width / 2, backdrop.Height / 2)))
        {
            Require(sample is not null && sample.Size == new Drawing.Size(42, 42)
                && sample.GetPixel(21, 4) != sample.GetPixel(21, 37), "The glass sample did not capture the two fixture colors.");
        }

        await toolbar.ShowNavigationAsync();
        await SettleAsync();
        VerifyThemeContrast(app);
        var hwnd = new WindowInteropHelper(toolbar).Handle;
        var wheel = Visuals<NavigationWheel>(toolbar).Single();
        var segments = Buttons(wheel).OfType<WheelSegment>().ToArray();
        Require(segments.Length == 6, "Expected six tools in the wheel.");

        NativePoint OnWheel(double x, double y)
        {
            var screen = wheel.PointToScreen(new Point(x, y));
            return new NativePoint((int)Math.Round(screen.X), (int)Math.Round(screen.Y));
        }

        for (var index = 0; index < segments.Length; index++)
        {
            var angle = (NavigationWheel.StartAngle + (index + 0.5) * (NavigationWheel.SweepAngle / segments.Length)) * Math.PI / 180;
            foreach (var radius in new[] { 46, 105, 146 })
            {
                var point = OnWheel(184 + radius * Math.Cos(angle), 169 + radius * Math.Sin(angle));
                Require(WindowFromPoint(point) == hwnd && SetCursorPos(point.X, point.Y), "The wedge edge was not hit-testable.");
                await Task.Delay(120);
                Require(segments[index].IsMouseOver && GetForegroundWindow() == foreground,
                    $"Wedge {index + 1} did not hover at its off-icon point or acquired foreground focus.");
            }
        }

        var gap = OnWheel(184, 216);
        Require(WindowFromPoint(gap) == foreground, "The transparent gap blocked the foreground fixture.");
        var seamAngle = (NavigationWheel.StartAngle + 4 * NavigationWheel.SweepAngle / segments.Length) * Math.PI / 180;
        var seam = OnWheel(184 + 104 * Math.Cos(seamAngle), 169 + 104 * Math.Sin(seamAngle));
        Require(WindowFromPoint(seam) == hwnd && SetCursorPos(seam.X, seam.Y), "The seam between Arrow and Rectangle blocked selection.");
        await SettleAsync();
        Require(segments[3].IsMouseOver || segments[4].IsMouseOver, "Neither tool hovered at the seam.");

        var angleForRectangle = (NavigationWheel.StartAngle + 4.5 * (NavigationWheel.SweepAngle / segments.Length)) * Math.PI / 180;
        var rectangleNearHub = OnWheel(184 + 46 * Math.Cos(angleForRectangle), 169 + 46 * Math.Sin(angleForRectangle));
        Require(SetCursorPos(rectangleNearHub.X, rectangleNearHub.Y), "Could not position the pointer between Settings and Rectangle.");
        await SettleAsync();
        if (directory is not null)
        {
            Directory.CreateDirectory(directory);
            await CaptureAsync(directory, "wheel-hub-hover", Bounds(hwnd));
        }

        ClickAt(rectangleNearHub, hwnd);
        await SettleAsync();
        var drawing = services.GetRequiredService<IOverlayDrawingController>();
        Require(drawing.ToolMode == OverlayToolMode.Rectangle && !IsWindowVisible(hwnd),
            "Clicking next to Settings did not select Rectangle and dismiss the wheel.");
        drawing.ExitDrawingMode();
        await SettleAsync();
        Require(GetForegroundWindow() == foreground, "Exiting the tool did not restore the fixture.");

        var provider = services.GetRequiredService<AppSettingsProvider>();
        var hotkeys = services.GetRequiredService<IGlobalHotkeyService>();
        var shortcuts = new Dictionary<string, HotkeyGesture>
        {
            [ToolIds.Undo] = new(HotkeyKey.F10, HotkeyModifiers.Control | HotkeyModifiers.Shift),
            [ToolIds.Rectangle] = new(HotkeyKey.F11, HotkeyModifiers.Control | HotkeyModifiers.Shift),
        };
        provider.Update(provider.Current with { KeyboardShortcuts = shortcuts });
        Require(hotkeys.ApplyShortcuts(0, shortcuts).Succeeded, "The probe shortcuts could not be registered.");

        SendProbeShortcut(0x79);
        await SettleAsync();
        var badge = app.Windows.OfType<ShortcutFeedback>().Single();
        Require(badge.IsVisible && AutomationProperties.GetName(badge) == "Nothing to undo, Ctrl+Shift+F10",
            "The Undo shortcut did not show its outcome and chord.");
        var badgeHandle = new WindowInteropHelper(badge).Handle;
        var bounds = Bounds(badgeHandle);
        var badgePoint = new NativePoint(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        Require(GetForegroundWindow() == foreground && WindowFromPoint(badgePoint) == foreground,
            "The shortcut badge acquired foreground focus or blocked the pointer.");

        SendProbeShortcut(0x7A);
        await SettleAsync();
        Require(drawing.ToolMode == OverlayToolMode.Rectangle && badge.IsVisible
            && AutomationProperties.GetName(badge) == "Rectangle, Ctrl+Shift+F11",
            "The next shortcut did not immediately replace the badge and select Rectangle.");
        if (directory is not null)
        {
            await CaptureAsync(directory, "shortcut-feedback", Bounds(badgeHandle));
        }

        SendKey(0x32, false);
        SendKey(0x32, true);
        await SettleAsync();
        Require(badge.IsVisible && AutomationProperties.GetName(badge) == "Blue, 2",
            "The drawing overlay's number-key shortcut did not show its color.");
        await Task.Delay(1050);
        Require(!badge.IsVisible, "The feedback badge did not dismiss itself.");
        drawing.ExitDrawingMode();
        await SettleAsync();
        Require(GetForegroundWindow() == foreground, "The final drawing shortcut did not restore focus.");
        Console.WriteLine("PASS: All six sectors work from the hub to the rim, the seam and inner Rectangle target work, and native shortcuts give click-through feedback.");
    }

    private static void VerifyThemeContrast(Application app)
    {
        static double Luminance(Color color)
        {
            static double Linear(byte channel)
            {
                var encoded = channel / 255.0;
                return encoded <= 0.04045 ? encoded / 12.92 : Math.Pow((encoded + 0.055) / 1.055, 2.4);
            }

            return Linear(color.R) * 0.2126 + Linear(color.G) * 0.7152 + Linear(color.B) * 0.0722;
        }

        foreach (var (ink, fill) in new[]
        {
            ("GlassTextBrush", "GlassPanelBrush"),
            ("GlassMutedTextBrush", "GlassPanelBrush"),
            ("GlassSelectedTextBrush", "GlassSelectedBrush"),
            ("GlassPrimaryTextBrush", "GlassPrimaryBrush"),
            ("GlassPrimaryTextBrush", "GlassPrimaryHoverBrush"),
            ("GlassPrimaryTextBrush", "GlassPrimaryPressedBrush"),
        })
        {
            var first = Luminance(((SolidColorBrush)app.FindResource(ink)).Color);
            var second = Luminance(((SolidColorBrush)app.FindResource(fill)).Color);
            var contrast = (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
            Require(contrast >= 4.5, $"The theme's {ink}/{fill} contrast was {contrast:F2}:1.");
        }
    }

    private static void SendProbeShortcut(ushort key)
    {
        SendKey(0x11, false);
        SendKey(0x10, false);
        try
        {
            SendKey(key, false);
            SendKey(key, true);
        }
        finally
        {
            SendKey(0x10, true);
            SendKey(0x11, true);
        }
    }

    private static void VerifyPlacement()
    {
        var workArea = new Drawing.Rectangle(0, 0, 1920, 1032);
        var corners = new[] { new Drawing.Point(0, 0), new Drawing.Point(1919, 1031) };
        foreach (var scale in new[] { 1.0, 1.25, 1.5, 2.0 })
        {
            foreach (var anchor in corners)
            {
                var wheel = NavigationPlacement.Fit(anchor, workArea, 368, 368, 0.46, scale);
                var settings = NavigationPlacement.Fit(anchor, workArea, 660, 644, 0.5, scale);
                Require(workArea.Contains(wheel.Bounds) && workArea.Contains(settings.Bounds),
                    $"The layout calculation exceeded the work area at {scale:P0}.");
            }
        }

        Console.WriteLine("PASS: Edge placement calculation at 100%, 125%, 150%, and 200%.");
    }

    private static async Task VerifyShellAsync(Application app, ServiceProvider services, nint foreground, string directory)
    {
        Directory.CreateDirectory(directory);
        var tray = services.GetRequiredService<TrayIconService>();
        tray.Initialize(AppSettings.CreateDefault());
        var menu = tray.ContextMenu ?? throw new InvalidOperationException("The tray menu was not created.");
        Require(menu.AccessibleName == "Markio", "The tray menu did not use the Markio name.");
        var workArea = Bounds(foreground);
        var center = new Drawing.Point(workArea.Left + workArea.Width / 2, workArea.Top + workArea.Height / 2);
        Require(SetCursorPos(center.X, center.Y), "Could not position the test cursor.");
        menu.Show(center);
        await SettleAsync();
        Require(menu.Visible, "The notification-area menu did not appear.");
        Require(menu.Items.OfType<Forms.ToolStripMenuItem>().Select(item => item.Text)
            .SequenceEqual(["Resume Drawing", "Settings", "Clear Drawings", "Exit"]), "The menu action list changed.");
        menu.Items[0].Select();
        await SettleAsync();
        await CaptureAsync(directory, "01-tray-menu", Bounds(menu.Handle));
        menu.Close();

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(550) };
        timer.Tick += async (_, _) =>
        {
            timer.Stop();
            var notice = app.Windows.OfType<GlassNotice>().SingleOrDefault(window => window.IsVisible);
            try
            {
                Require(notice is not null, "The themed notice did not appear.");
                notice!.Topmost = true;
                _ = notice.Activate();
                await SettleAsync();
                var noticeHandle = new WindowInteropHelper(notice).Handle;
                var noticeBounds = Bounds(noticeHandle);
                Require(WindowFromPoint(new NativePoint(noticeBounds.Left + noticeBounds.Width / 2,
                    noticeBounds.Top + noticeBounds.Height / 2)) == noticeHandle, "The notice is obscured by the test fixture.");
                await CaptureAsync(directory, "02-notice", noticeBounds);
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                notice?.Close();
            }
        };
        timer.Start();
        GlassNotice.ShowMessage("Markio Shortcut Conflict",
            "Redo (Alt+Z) could not be registered because another app is using it.", MessageBoxImage.Warning);
        await completion.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Console.WriteLine("PASS: The four-action notification-area menu and native-caption notice both rendered.");
    }

    private static async Task VerifySettingsAsync(Window toolbar, MainViewModel viewModel, nint hwnd, string? captureDirectory)
    {
        var tabControl = Visuals<TabControl>(toolbar).Single(control => control.IsVisible);
        Require(tabControl.Items.Count == 4, "Expected four Settings tabs.");
        if (captureDirectory is not null)
        {
            await CaptureAsync(captureDirectory, "03-settings-general", Bounds(hwnd));
        }

        var settings = viewModel.Settings;
        var oldAutoSave = settings.AutoSaveSettings;
        var oldAppearance = settings.AppearanceMode;
        settings.AutoSaveSettings = false;
        try
        {
            var theme = Visuals<ComboBox>(toolbar).Single(control => control.IsVisible);
            theme.ApplyTemplate();
            Require(theme.Template.FindName("PART_Popup", theme) is System.Windows.Controls.Primitives.Popup,
                "The appearance combo box is missing its popup.");
            Click(theme, hwnd);
            await SettleAsync();
            Require(theme.IsDropDownOpen, "The appearance combo box did not open.");
            SendKey(0x1B, false);
            SendKey(0x1B, true);
            await SettleAsync();
            Require(viewModel.IsSettingsPanelOpen && !theme.IsDropDownOpen,
                "Escape should close the combo box before closing Settings.");
            var thickness = Visuals<Slider>(toolbar).First(control => control.IsVisible);
            Require(thickness.Template.FindName("PART_Track", thickness) is System.Windows.Controls.Primitives.Track,
                "The appearance slider is missing its track.");

            var drawingTab = (TabItem)tabControl.Items[1];
            Click(drawingTab, hwnd);
            await SettleAsync();
            Require(drawingTab.IsSelected, "The Drawing tab did not select.");
            if (captureDirectory is not null)
            {
                await CaptureAsync(captureDirectory, "04-settings-drawing", Bounds(hwnd));
            }

            var shortcutsTab = (TabItem)tabControl.Items[2];
            Click(shortcutsTab, hwnd);
            await SettleAsync();
            Require(shortcutsTab.IsSelected && Visuals<ListView>(toolbar).Any(control => control.IsVisible),
                "The Shortcuts tab did not show its action list.");
            if (captureDirectory is not null)
            {
                await CaptureAsync(captureDirectory, "05-settings-shortcuts", Bounds(hwnd));
            }

            var systemTab = (TabItem)tabControl.Items[3];
            Click(systemTab, hwnd);
            await SettleAsync();
            Require(systemTab.IsSelected, "The System tab did not select.");
            if (captureDirectory is not null)
            {
                await CaptureAsync(captureDirectory, "06-settings-system", Bounds(hwnd));
                settings.AppearanceMode = AppearanceMode.Dark;
                Click((TabItem)tabControl.Items[0], hwnd);
                await SettleAsync();
                await CaptureAsync(captureDirectory, "07-settings-dark", Bounds(hwnd));
            }
        }
        finally
        {
            settings.AppearanceMode = oldAppearance;
            settings.AutoSaveSettings = oldAutoSave;
        }
    }

    private static async Task VerifyDrawingAsync(Window toolbar, nint foreground, IOverlayDrawingController drawing)
    {
        var viewModel = (MainViewModel)toolbar.DataContext;
        var hwnd = new WindowInteropHelper(toolbar).Handle;
        var pen = Buttons(toolbar).Single(button => button.Command == viewModel.PenCommand);
        Click(pen, hwnd);
        await SettleAsync();
        Require(drawing.IsInputCaptureActive, "The Pen click did not activate the drawing input shield.");

        var screen = Bounds(foreground);
        var x = screen.Left + screen.Width / 4;
        var y = screen.Top + screen.Height / 3;
        var point = new NativePoint(x, y);
        var overlay = WindowFromPoint(point);
        Require(overlay != 0 && overlay != hwnd && overlay != foreground, "The Pen input shield does not own the drawing point.");
        Require(SetCursorPos(x, y), "Could not position the drawing cursor.");
        await Task.Delay(40);

        var background = ReadPixel(point);
        var timer = Stopwatch.StartNew();
        SendMouse(LeftDown);
        try
        {
            while (ReadPixel(point) == background && timer.ElapsedMilliseconds < 1000)
            {
                await Task.Delay(4);
            }

            Require(timer.ElapsedMilliseconds < 1000, "The mouse-down dot did not appear.");
            Console.WriteLine($"Mouse-down to sampled ink: {timer.ElapsedMilliseconds} ms");

            for (var step = 1; step <= 72; step++)
            {
                var offset = (int)(28 * Math.Sin(step / 9.0));
                Require(SetCursorPos(x + step * 6, y + offset), "Could not advance the drawing pointer.");
                await Task.Delay(8);
            }
        }
        finally
        {
            SendMouse(LeftUp);
        }

        await SettleAsync();
        var diagnostics = drawing.CaptureDiagnostics();
        Require(diagnostics.ElementCount == 1 && diagnostics.TotalPointCount > 24,
            "The retained renderer did not finalize the continuous freehand stroke.");
        Console.WriteLine($"PASS: Continuous freehand stroke finalized with {diagnostics.TotalPointCount} points.");

        var fineY = y + 120;
        Require(SetCursorPos(x, fineY), "Could not position the pointer for the fine stroke.");
        await Task.Delay(35);
        SendMouse(LeftDown);
        try
        {
            var priorOffset = 0;
            for (var step = 1; step <= 64; step++)
            {
                // Horizontal and vertical one-pixel steps form a curve without diagonal jumps.
                var offset = step <= 32 ? step : 64 - step;
                Require(SetCursorPos(x + step, fineY + priorOffset),
                    "Could not advance the fine stroke horizontally.");
                await Task.Delay(12);
                Require(SetCursorPos(x + step, fineY + offset), "Could not advance the fine stroke vertically.");
                await Task.Delay(12);
                priorOffset = offset;
            }
        }
        finally
        {
            SendMouse(LeftUp);
        }

        await SettleAsync();
        var fineStroke = drawing.CurrentState.Elements.OfType<FreehandStrokeElement>().Last();
        Require(fineStroke.Points.Count > 20 && fineStroke.Points.Max(sample => sample.Y) - fineStroke.Points[0].Y >= 25,
            "The fine stroke lost its turn while the pointer moved in one-pixel steps.");
        Console.WriteLine($"PASS: The one-pixel-step stroke retained its turn and {fineStroke.Points.Count} points.");
        viewModel.ExitDrawingCommand.Execute(null);
        await SettleAsync();
        Require(!drawing.IsInputCaptureActive, "The drawing shield did not exit.");
        Require(GetForegroundWindow() == foreground, "The external fixture did not regain its foreground state after drawing.");
    }

    private static Drawing.Color ReadPixel(NativePoint point)
    {
        using var bitmap = new Drawing.Bitmap(1, 1);
        using var graphics = Drawing.Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(point.X, point.Y, 0, 0, new Drawing.Size(1, 1));
        return bitmap.GetPixel(0, 0);
    }

    private static ServiceProvider CreateServices()
    {
        return ScreenMarkerHost.BuildServiceProvider(services =>
        {
            services.AddSingleton<ISettingsStore, InMemorySettingsStore>();
            services.AddSingleton<IStartupRegistrationService, ProbeStartupRegistration>();
            services.AddSingleton<IUserDataPathProvider>(
                new UserDataPathProvider(Path.Combine(Path.GetTempPath(), "ScreenMarker.ToolbarCheck", Guid.NewGuid().ToString("N"))));
        });
    }

    private sealed class InMemorySettingsStore : ISettingsStore
    {
        private AppSettings _settings = AppSettings.CreateDefault();

        public Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(_settings);

        public Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default)
        {
            _settings = settings;
            return Task.CompletedTask;
        }
    }

    private sealed class ProbeStartupRegistration : IStartupRegistrationService
    {
        public string RunValueName => "ScreenMarker.ToolbarCheck";

        public StartupRegistrationState GetState(string executablePath) => new(false, false, null);

        public void Apply(bool startWithWindows, string executablePath)
        {
        }
    }

    private static async Task<nint> FindFixtureAsync(Process fixture)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            fixture.Refresh();
            if (fixture.MainWindowHandle is var handle && handle != 0)
            {
                var bounds = Bounds(handle);
                var center = new NativePoint(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
                if (WindowFromPoint(center) == handle)
                {
                    if (GetForegroundWindow() != handle)
                    {
                        ClickAt(center, handle);
                        await SettleAsync();
                    }

                    if (GetForegroundWindow() == handle)
                    {
                        return handle;
                    }
                }
            }

            await Task.Delay(50);
        }

        throw new InvalidOperationException("Could not establish the test fixture as the foreground window.");
    }

    private static IEnumerable<Button> Buttons(DependencyObject root) => Visuals<Button>(root);

    private static IEnumerable<T> Visuals<T>(DependencyObject root) where T : DependencyObject
    {
        if (root is T control)
        {
            yield return control;
        }

        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            foreach (var child in Visuals<T>(VisualTreeHelper.GetChild(root, index)))
            {
                yield return child;
            }
        }
    }

    private static void Click(FrameworkElement button, nint expectedWindow)
    {
        var pointInButton = button is WheelSegment segment
            ? new Point(segment.Shape.Bounds.X + segment.Shape.Bounds.Width / 2, segment.Shape.Bounds.Y + segment.Shape.Bounds.Height / 2)
            : new Point(button.ActualWidth / 2, button.ActualHeight / 2);
        var point = button.PointToScreen(pointInButton);
        ClickAt(new NativePoint((int)Math.Round(point.X), (int)Math.Round(point.Y)), expectedWindow);
    }

    private static void ClickAt(NativePoint point, nint expectedWindow)
    {
        Require(WindowFromPoint(point) == expectedWindow, "The test button is obscured. Keep the desktop clear while the check runs.");
        Require(SetCursorPos(point.X, point.Y), "Could not position the test cursor.");
        SendMouse(LeftDown, LeftUp);
    }

    private static void SendMouse(params uint[] events)
    {
        var input = events.Select(flags => new Input { Data = new InputData { Mouse = new MouseInput { Flags = flags } } }).ToArray();
        Require(SendInput((uint)input.Length, input, Marshal.SizeOf<Input>()) == input.Length,
            "Windows did not inject all requested mouse events.");
    }

    private static void SendKey(ushort key, bool release)
    {
        Input[] input = [new() { Type = 1, Data = new InputData { Keyboard = new KeyInput
        {
            VirtualKey = key,
            Flags = release ? 2u : 0u,
        } } }];
        Require(SendInput(1, input, Marshal.SizeOf<Input>()) == 1, "Windows did not inject the test key.");
    }

    private static Task CaptureAsync(string directory, string name, Drawing.Rectangle bounds)
    {
        var left = Math.Max(0, bounds.X - 20);
        return Task.Run(() => SaveFrame(Path.Combine(directory, name + ".png"),
            Drawing.Rectangle.FromLTRB(left, Math.Max(0, bounds.Y - 18), bounds.Right + 20, bounds.Bottom + 18)));
    }

    private static void SaveFrame(string path, Drawing.Rectangle bounds)
    {
        _ = DwmFlush();
        using var image = new Drawing.Bitmap(bounds.Width, bounds.Height);
        using var graphics = Drawing.Graphics.FromImage(image);
        graphics.CopyFromScreen(bounds.Location, Drawing.Point.Empty, bounds.Size);
        image.Save(path, Drawing.Imaging.ImageFormat.Png);
    }

    private static Task SettleAsync() => Task.Delay(275);

    private static Drawing.Rectangle Bounds(nint hwnd)
    {
        Require(GetWindowRect(hwnd, out var bounds), "Could not read window bounds.");
        return Drawing.Rectangle.FromLTRB(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom);
    }

    private static void RunFixture(bool topmost)
    {
        var app = new Application();
        var fixture = new Window
        {
            Title = "ScreenMarker Acrylic Test Fixture",
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            WindowState = WindowState.Maximized,
            Topmost = topmost,
            Background = CreatePalette(warm: false),
        };
        fixture.SourceInitialized += (_, _) =>
        {
            var source = (HwndSource)PresentationSource.FromVisual(fixture);
            source.AddHook((nint _, int message, nint _, nint _, ref bool handled) =>
            {
                if (message == ChangeFixturePaletteMessage)
                {
                    fixture.Background = CreatePalette(warm: true);
                    handled = true;
                }

                return 0;
            });
        };
        app.Run(fixture);
    }

    private static Brush CreatePalette(bool warm)
    {
        var palette = new LinearGradientBrush { StartPoint = new Point(0.13, 0), EndPoint = new Point(0.84, 1) };
        var colors = warm
            ? new[] { (69, 43, 78), (155, 102, 149), (230, 164, 126), (68, 51, 106) }
            : new[] { (37, 34, 73), (94, 89, 151), (137, 156, 187), (70, 72, 124) };
        for (var index = 0; index < colors.Length; index++)
        {
            var (red, green, blue) = colors[index];
            var color = Color.FromRgb((byte)red, (byte)green, (byte)blue);
            palette.GradientStops.Add(new GradientStop(color, index / (colors.Length - 1.0)));
        }

        palette.Freeze();
        return palette;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private delegate void WinEventCallback(nint hook, uint eventId, nint window, int objectId, int childId, uint thread, uint timestamp);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct NativePoint(int X, int Y);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRectangle
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputData Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputData
    {
        [FieldOffset(0)] public MouseInput Mouse;
        [FieldOffset(0)] public KeyInput Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyInput
    {
        public ushort VirtualKey, ScanCode;
        public uint Flags, Time;
        public nuint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X, Y;
        public uint Data, Flags, Time;
        public nuint ExtraInfo;
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern nint GetWindowLongPtr(nint window, int index);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint window);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out NativeRectangle rectangle);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(NativePoint point);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll")] private static extern bool PostMessage(nint window, int message, nint wParam, nint lParam);
    [DllImport("user32.dll")] private static extern nint SetWinEventHook(uint eventMin, uint eventMax,
        nint module, WinEventCallback callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(nint hook);
    [DllImport("dwmapi.dll")] private static extern int DwmFlush();
}
