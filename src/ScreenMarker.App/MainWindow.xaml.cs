using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Native;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Hotkeys;
using ScreenMarker.Rendering.Wpf.Input;
using WpfApplication = System.Windows.Application;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;
using WpfMouseButtonEventArgs = System.Windows.Input.MouseButtonEventArgs;
using WpfMessageBox = System.Windows.MessageBox;

namespace ScreenMarker.App;

public partial class MainWindow : Window
{
    private readonly IGlobalHotkeyService _hotkeyService;
    private readonly IOverlayDrawingController _drawingController;
    private readonly AppSettingsProvider _settingsProvider;
    private readonly ApplicationLifecycleService _lifecycle;
    private readonly MainViewModel _viewModel;
    private readonly DispatcherTimer _toolbarZOrderTimer;
    private HwndSource? _hwndSource;

    public MainWindow(
        MainViewModel viewModel,
        IGlobalHotkeyService hotkeyService,
        IOverlayDrawingController drawingController,
        AppSettingsProvider settingsProvider,
        ApplicationLifecycleService lifecycle)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _hotkeyService = hotkeyService ?? throw new ArgumentNullException(nameof(hotkeyService));
        _drawingController = drawingController ?? throw new ArgumentNullException(nameof(drawingController));
        _settingsProvider = settingsProvider ?? throw new ArgumentNullException(nameof(settingsProvider));
        _lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
        _viewModel = viewModel;
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;
        _viewModel.MinimizePanelRequested += OnMinimizePanelRequested;

        InitializeComponent();
        DataContext = viewModel;

        _toolbarZOrderTimer = new DispatcherTimer(DispatcherPriority.ContextIdle)
        {
            Interval = TimeSpan.FromMilliseconds(250),
        };
        _toolbarZOrderTimer.Tick += OnToolbarZOrderTimerTick;
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        DockToSide();
        KeepToolbarOnTop();
    }

    public void InitializeHidden()
    {
        _ = new WindowInteropHelper(this).EnsureHandle();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwndSource = (HwndSource?)PresentationSource.FromVisual(this);
        _hwndSource?.AddHook(WndProc);

        if (WpfApplication.Current.Properties["SkipGlobalHotkeys"] is true)
        {
            return;
        }

        var handle = new WindowInteropHelper(this).Handle;
        var result = _hotkeyService.ApplyShortcuts(handle, _settingsProvider.Current.KeyboardShortcuts);
        if (!result.Succeeded)
        {
            WpfMessageBox.Show(
                string.Join(Environment.NewLine, result.Failures.Select(failure => $"{failure.ActionId}: {failure.Gesture} - {failure.Message}")),
                "ScreenMarker Shortcut Conflict",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _hwndSource?.RemoveHook(WndProc);
        _hotkeyService.HotkeyPressed -= OnHotkeyPressed;
        _viewModel.MinimizePanelRequested -= OnMinimizePanelRequested;
        _toolbarZOrderTimer.Tick -= OnToolbarZOrderTimerTick;
        _toolbarZOrderTimer.Stop();
        _hotkeyService.UnregisterAll();
        base.OnClosed(e);

        if (!_lifecycle.IsShutdownRequested)
        {
            _lifecycle.RequestShutdown();
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (ShouldHideToTray())
        {
            e.Cancel = true;
            Hide();
            WindowState = WindowState.Normal;
            return;
        }

        base.OnClosing(e);
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);

        if (WindowState == WindowState.Minimized && ShouldHideToTray())
        {
            Hide();
            WindowState = WindowState.Normal;
        }
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        DockToSide();
        KeepToolbarOnTop();
    }

    protected override void OnPreviewMouseUp(WpfMouseButtonEventArgs e)
    {
        base.OnPreviewMouseUp(e);
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepToolbarDockedOnTop);
    }

    protected override void OnPreviewKeyDown(WpfKeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            _drawingController.ExitDrawingMode();
            e.Handled = true;
            return;
        }

        if (DataContext is MainViewModel viewModel && viewModel.TrySelectColorShortcut(e.Key))
        {
            e.Handled = true;
            return;
        }

        base.OnPreviewKeyDown(e);
    }

    private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (_hotkeyService.TryHandleHotkeyMessage(message, wParam))
        {
            handled = true;
            return IntPtr.Zero;
        }

        return IntPtr.Zero;
    }

    private void OnHotkeyPressed(object? sender, HotkeyPressedEventArgs e)
    {
        switch (e.ActionId)
        {
            case ToolIds.Freehand:
                _drawingController.ActivateFreehand();
                break;
            case ToolIds.Line:
                _drawingController.ActivateLine();
                break;
            case ToolIds.Arrow:
                _drawingController.ActivateArrow();
                break;
            case ToolIds.Rectangle:
                _drawingController.ActivateRectangle();
                break;
            case ToolIds.Clear:
                _drawingController.Clear();
                break;
            case ToolIds.Undo:
                _drawingController.Undo();
                break;
            case ToolIds.Redo:
                _drawingController.Redo();
                break;
            case ToolIds.Notebook:
                _drawingController.ToggleNotebookMode();
                break;
            case ToolIds.ExitDrawingMode:
                _drawingController.ExitDrawingMode();
                break;
        }

        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepToolbarDockedOnTop);
        EnsureToolbarZOrderTimer();
    }

    private void OnMinimizePanelRequested(object? sender, EventArgs e)
    {
        HidePanelToTray();
    }

    private void OnToolbarZOrderTimerTick(object? sender, EventArgs e)
    {
        if (!IsVisible || !IsOverlayInteractive())
        {
            _toolbarZOrderTimer.Stop();
            return;
        }

        KeepToolbarDockedOnTop();
    }

    private bool ShouldHideToTray()
    {
        return WpfApplication.Current.Properties["IsAutomatedSmokeTest"] is not true
            && !_lifecycle.IsShutdownRequested
            && _lifecycle.IsTrayAvailable
            && _settingsProvider.Current.Behavior.MinimizeToTray;
    }

    private void DockToSide()
    {
        if (!IsLoaded)
        {
            return;
        }

        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - ActualWidth;
        Top = workArea.Top + Math.Max(16, (workArea.Height - ActualHeight) / 2);
    }

    private void KeepToolbarDockedOnTop()
    {
        DockToSide();
        KeepToolbarOnTop();
        EnsureToolbarZOrderTimer();
    }

    private void KeepToolbarOnTop()
    {
        if (!IsLoaded || !IsVisible)
        {
            return;
        }

        Topmost = true;
        WindowZOrderService.PlaceTopmostNoActivate(this);
    }

    private void EnsureToolbarZOrderTimer()
    {
        if (!_toolbarZOrderTimer.IsEnabled && IsVisible && IsOverlayInteractive())
        {
            _toolbarZOrderTimer.Start();
        }
    }

    private bool IsOverlayInteractive()
    {
        var diagnostics = _drawingController.CaptureDiagnostics();
        return diagnostics.ToolMode != OverlayToolMode.Idle || diagnostics.IsNotebookModeEnabled;
    }

    private void HidePanelToTray()
    {
        if (!_lifecycle.IsTrayAvailable)
        {
            return;
        }

        _toolbarZOrderTimer.Stop();
        Hide();
        WindowState = WindowState.Normal;
    }
}
