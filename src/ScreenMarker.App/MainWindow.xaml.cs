using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Native;
using ScreenMarker.App.Settings;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Hotkeys;
using ScreenMarker.Infrastructure.Settings;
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
    private HwndSource? _hwndSource;
    private bool _isThreadMessageHooked;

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
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;

        InitializeComponent();
        DataContext = viewModel;
        ApplyPanelWidth();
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

        var handle = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(handle);
        _hwndSource?.AddHook(WndProc);
        ComponentDispatcher.ThreadFilterMessage += OnThreadFilterMessage;
        _isThreadMessageHooked = true;

        if (WpfApplication.Current.Properties["SkipGlobalHotkeys"] is true)
        {
            return;
        }

        _viewModel.Settings.SetHotkeyWindowHandle(IntPtr.Zero);
        var result = _viewModel.Settings.ApplyCurrentShortcuts();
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
        if (_isThreadMessageHooked)
        {
            ComponentDispatcher.ThreadFilterMessage -= OnThreadFilterMessage;
            _isThreadMessageHooked = false;
        }

        _hotkeyService.HotkeyPressed -= OnHotkeyPressed;
        _viewModel.MinimizePanelRequested -= OnMinimizePanelRequested;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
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
            if (Keyboard.FocusedElement is System.Windows.Controls.TextBox { DataContext: ShortcutSettingViewModel })
            {
                base.OnPreviewKeyDown(e);
                return;
            }

            if (_viewModel.IsSettingsPanelOpen)
            {
                _viewModel.CloseSettingsPanel();
                e.Handled = true;
                return;
            }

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

    private void OnThreadFilterMessage(ref MSG msg, ref bool handled)
    {
        if (_hotkeyService.TryHandleHotkeyMessage(msg.message, msg.wParam))
        {
            handled = true;
        }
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
    }

    private void OnMinimizePanelRequested(object? sender, EventArgs e)
    {
        HidePanelToTray();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.PanelWidth) or nameof(MainViewModel.SettingsPanelWidth) or "")
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)ApplyPanelWidthAndDock);
        }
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

    private void ApplyPanelWidth()
    {
        MinWidth = MainViewModel.ToolbarWidthValue;
        MaxWidth = MainViewModel.ToolbarWidthValue + MainViewModel.ExpandedSettingsWidthValue;
        Width = _viewModel.PanelWidth;
    }

    private void ApplyPanelWidthAndDock()
    {
        ApplyPanelWidth();
        DockToSide();
        KeepToolbarOnTop();
    }

    private void KeepToolbarDockedOnTop()
    {
        DockToSide();
        KeepToolbarOnTop();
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

    private void HidePanelToTray()
    {
        if (!_lifecycle.IsTrayAvailable)
        {
            return;
        }

        Hide();
        WindowState = WindowState.Normal;
    }

    public void OpenSettingsPanel()
    {
        _viewModel.OpenSettingsPanel();
        ApplyPanelWidthAndDock();
    }
}
