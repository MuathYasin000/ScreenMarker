using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Native;
using ScreenMarker.App.Settings;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Hotkeys;
using ScreenMarker.Infrastructure.Settings;
using ScreenMarker.Infrastructure.Windows;
using ScreenMarker.Rendering.Wpf.Input;
using WpfApplication = System.Windows.Application;
using WpfKeyEventArgs = System.Windows.Input.KeyEventArgs;
using WpfMouseButtonEventArgs = System.Windows.Input.MouseButtonEventArgs;
using WpfMouseWheelEventArgs = System.Windows.Input.MouseWheelEventArgs;
using WpfMessageBox = System.Windows.MessageBox;

namespace ScreenMarker.App;

public partial class MainWindow : Window
{
    private const int WmActivate = 0x0006;
    private const int WmKeyDown = 0x0100;
    private const int WmSysKeyDown = 0x0104;
    private const int WindowActivationInactive = 0;

    private readonly IGlobalHotkeyService _hotkeyService;
    private readonly IEscapeKeyCaptureService _escapeKeyCaptureService;
    private readonly IOverlayDrawingController _drawingController;
    private readonly AppSettingsProvider _settingsProvider;
    private readonly IForegroundWindowService _foregroundWindowService;
    private readonly ApplicationLifecycleService _lifecycle;
    private readonly MainViewModel _viewModel;
    private HwndSource? _hwndSource;
    private bool _isThreadMessageHooked;
    private bool _globalHotkeysInitialized;
    private IntPtr _lastExternalForegroundWindow;
    private IntPtr _foregroundWindowBeforeInputCapture;

    public MainWindow(
        MainViewModel viewModel,
        IGlobalHotkeyService hotkeyService,
        IEscapeKeyCaptureService escapeKeyCaptureService,
        IOverlayDrawingController drawingController,
        AppSettingsProvider settingsProvider,
        IForegroundWindowService foregroundWindowService,
        ApplicationLifecycleService lifecycle)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _hotkeyService = hotkeyService ?? throw new ArgumentNullException(nameof(hotkeyService));
        _escapeKeyCaptureService = escapeKeyCaptureService ?? throw new ArgumentNullException(nameof(escapeKeyCaptureService));
        _drawingController = drawingController ?? throw new ArgumentNullException(nameof(drawingController));
        _settingsProvider = settingsProvider ?? throw new ArgumentNullException(nameof(settingsProvider));
        _foregroundWindowService = foregroundWindowService ?? throw new ArgumentNullException(nameof(foregroundWindowService));
        _lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
        _viewModel = viewModel;
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;
        _escapeKeyCaptureService.EscapePressed += OnEscapeKeyCaptured;
        _drawingController.InputCaptureStateChanged += OnInputCaptureStateChanged;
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
        UpdateToolbarActivationBehavior();
        ComponentDispatcher.ThreadFilterMessage += OnThreadFilterMessage;
        _isThreadMessageHooked = true;

        if (WpfApplication.Current.Properties["SkipGlobalHotkeys"] is true)
        {
            return;
        }

        _viewModel.Settings.SetHotkeyWindowHandle(IntPtr.Zero);
        var result = _viewModel.Settings.ApplyCurrentShortcuts();
        _globalHotkeysInitialized = true;
        UpdateEscapeHotkeyCapture();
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
        _globalHotkeysInitialized = false;
        _hwndSource?.RemoveHook(WndProc);
        if (_isThreadMessageHooked)
        {
            ComponentDispatcher.ThreadFilterMessage -= OnThreadFilterMessage;
            _isThreadMessageHooked = false;
        }

        _hotkeyService.HotkeyPressed -= OnHotkeyPressed;
        _escapeKeyCaptureService.EscapePressed -= OnEscapeKeyCaptured;
        _drawingController.InputCaptureStateChanged -= OnInputCaptureStateChanged;
        _viewModel.MinimizePanelRequested -= OnMinimizePanelRequested;
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _escapeKeyCaptureService.TrySetEnabled(false);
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

    protected override void OnPreviewMouseWheel(WpfMouseWheelEventArgs e)
    {
        if (IsPointerOverToolbar(e) && _viewModel.AdjustThicknessFromMouseWheel(e.Delta))
        {
            e.Handled = true;
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepToolbarDockedOnTop);
            return;
        }

        base.OnPreviewMouseWheel(e);
    }

    protected override void OnPreviewKeyDown(WpfKeyEventArgs e)
    {
        if (TryHandleLocalKey(NormalizeKey(e)))
        {
            e.Handled = true;
            return;
        }

        base.OnPreviewKeyDown(e);
    }

    protected override void OnPreviewGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnPreviewGotKeyboardFocus(e);
        if (IsShortcutCaptureElement(e.NewFocus))
        {
            _escapeKeyCaptureService.TrySetEnabled(false);
        }
    }

    protected override void OnPreviewLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnPreviewLostKeyboardFocus(e);
        if (IsShortcutCaptureElement(e.OldFocus) && !IsShortcutCaptureElement(e.NewFocus))
        {
            UpdateEscapeHotkeyCapture();
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmActivate
            && (wParam.ToInt64() & 0xFFFF) != WindowActivationInactive
            && _foregroundWindowService.IsRestorableExternalWindow(lParam))
        {
            _lastExternalForegroundWindow = lParam;
        }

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
            return;
        }

        if (TryHandleLocalKeyboardMessage(msg.message, msg.wParam))
        {
            handled = true;
        }
    }

    private void OnHotkeyPressed(object? sender, HotkeyPressedEventArgs e)
    {
        InvokeShortcutAction(e.ActionId);
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepToolbarDockedOnTop);
    }

    private void OnEscapeKeyCaptured(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Send, () =>
        {
            if (_drawingController.IsInputCaptureActive)
            {
                TryHandleLocalKey(Key.Escape);
            }
        });
    }

    private void OnInputCaptureStateChanged(object? sender, EventArgs e)
    {
        UpdateEscapeHotkeyCapture();

        if (_drawingController.IsInputCaptureActive)
        {
            CaptureForegroundWindowBeforeInput();
        }
        else
        {
            RestoreForegroundWindowAfterInput();
        }
    }

    private void CaptureForegroundWindowBeforeInput()
    {
        var windowHandle = _foregroundWindowService.CaptureExternalForegroundWindow(_lastExternalForegroundWindow);
        if (windowHandle != IntPtr.Zero)
        {
            _lastExternalForegroundWindow = windowHandle;
            _foregroundWindowBeforeInputCapture = windowHandle;
        }
    }

    private void RestoreForegroundWindowAfterInput()
    {
        var windowHandle = _foregroundWindowBeforeInputCapture;
        _foregroundWindowBeforeInputCapture = IntPtr.Zero;
        if (windowHandle == IntPtr.Zero)
        {
            return;
        }

        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (!_drawingController.IsInputCaptureActive)
            {
                _foregroundWindowService.TryRestoreForegroundWindow(windowHandle);
            }
        });
    }

    private void UpdateEscapeHotkeyCapture()
    {
        if (_globalHotkeysInitialized)
        {
            _escapeKeyCaptureService.TrySetEnabled(_drawingController.IsInputCaptureActive);
        }
    }

    private bool TryHandleLocalKeyboardMessage(int message, IntPtr wParam)
    {
        if (message is not WmKeyDown and not WmSysKeyDown)
        {
            return false;
        }

        var key = KeyInterop.KeyFromVirtualKey(wParam.ToInt32());
        return TryHandleLocalKey(key);
    }

    private bool TryHandleLocalKey(Key key)
    {
        if (key == Key.None || IsShortcutCaptureFocused())
        {
            return false;
        }

        if (key == Key.Escape)
        {
            if (_viewModel.IsSettingsPanelOpen)
            {
                _viewModel.CloseSettingsPanel();
            }

            _drawingController.ExitDrawingMode();
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepToolbarDockedOnTop);
            return true;
        }

        if (!IsTextInputFocused() && Keyboard.Modifiers == ModifierKeys.None && _viewModel.TrySelectColorShortcut(key))
        {
            return true;
        }

        if (TryCreateGesture(key, Keyboard.Modifiers, out var gesture)
            && TryFindActionForGesture(gesture, out var actionId))
        {
            InvokeShortcutAction(actionId);
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepToolbarDockedOnTop);
            return true;
        }

        return false;
    }

    private bool TryFindActionForGesture(HotkeyGesture gesture, out string actionId)
    {
        foreach (var (candidateActionId, candidateGesture) in _settingsProvider.Current.KeyboardShortcuts)
        {
            if (candidateGesture == gesture)
            {
                actionId = candidateActionId;
                return true;
            }
        }

        actionId = string.Empty;
        return false;
    }

    private void InvokeShortcutAction(string actionId)
    {
        switch (actionId)
        {
            case ToolIds.Freehand:
                _drawingController.ActivateFreehand();
                break;
            case ToolIds.Eraser:
                _drawingController.ActivateEraser();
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
    }

    private static bool TryCreateGesture(Key key, ModifierKeys keyboardModifiers, out HotkeyGesture gesture)
    {
        gesture = HotkeyGesture.None;
        if (!TryMapKey(key, out var hotkeyKey))
        {
            return false;
        }

        var modifiers = HotkeyModifiers.None;
        if (keyboardModifiers.HasFlag(ModifierKeys.Control))
        {
            modifiers |= HotkeyModifiers.Control;
        }

        if (keyboardModifiers.HasFlag(ModifierKeys.Alt))
        {
            modifiers |= HotkeyModifiers.Alt;
        }

        if (keyboardModifiers.HasFlag(ModifierKeys.Shift))
        {
            modifiers |= HotkeyModifiers.Shift;
        }

        if (keyboardModifiers.HasFlag(ModifierKeys.Windows))
        {
            modifiers |= HotkeyModifiers.Windows;
        }

        gesture = new HotkeyGesture(hotkeyKey, modifiers);
        return true;
    }

    private static bool TryMapKey(Key key, out HotkeyKey hotkeyKey)
    {
        hotkeyKey = key switch
        {
            Key.A => HotkeyKey.A,
            Key.B => HotkeyKey.B,
            Key.C => HotkeyKey.C,
            Key.D => HotkeyKey.D,
            Key.E => HotkeyKey.E,
            Key.F => HotkeyKey.F,
            Key.G => HotkeyKey.G,
            Key.H => HotkeyKey.H,
            Key.I => HotkeyKey.I,
            Key.J => HotkeyKey.J,
            Key.K => HotkeyKey.K,
            Key.L => HotkeyKey.L,
            Key.M => HotkeyKey.M,
            Key.N => HotkeyKey.N,
            Key.O => HotkeyKey.O,
            Key.P => HotkeyKey.P,
            Key.Q => HotkeyKey.Q,
            Key.R => HotkeyKey.R,
            Key.S => HotkeyKey.S,
            Key.T => HotkeyKey.T,
            Key.U => HotkeyKey.U,
            Key.V => HotkeyKey.V,
            Key.W => HotkeyKey.W,
            Key.X => HotkeyKey.X,
            Key.Y => HotkeyKey.Y,
            Key.Z => HotkeyKey.Z,
            Key.D0 => HotkeyKey.D0,
            Key.D1 => HotkeyKey.D1,
            Key.D2 => HotkeyKey.D2,
            Key.D3 => HotkeyKey.D3,
            Key.D4 => HotkeyKey.D4,
            Key.D5 => HotkeyKey.D5,
            Key.D6 => HotkeyKey.D6,
            Key.D7 => HotkeyKey.D7,
            Key.D8 => HotkeyKey.D8,
            Key.D9 => HotkeyKey.D9,
            Key.NumPad0 => HotkeyKey.NumPad0,
            Key.NumPad1 => HotkeyKey.NumPad1,
            Key.NumPad2 => HotkeyKey.NumPad2,
            Key.NumPad3 => HotkeyKey.NumPad3,
            Key.NumPad4 => HotkeyKey.NumPad4,
            Key.NumPad5 => HotkeyKey.NumPad5,
            Key.NumPad6 => HotkeyKey.NumPad6,
            Key.NumPad7 => HotkeyKey.NumPad7,
            Key.NumPad8 => HotkeyKey.NumPad8,
            Key.NumPad9 => HotkeyKey.NumPad9,
            Key.F1 => HotkeyKey.F1,
            Key.F2 => HotkeyKey.F2,
            Key.F3 => HotkeyKey.F3,
            Key.F4 => HotkeyKey.F4,
            Key.F5 => HotkeyKey.F5,
            Key.F6 => HotkeyKey.F6,
            Key.F7 => HotkeyKey.F7,
            Key.F8 => HotkeyKey.F8,
            Key.F9 => HotkeyKey.F9,
            Key.F10 => HotkeyKey.F10,
            Key.F11 => HotkeyKey.F11,
            Key.F12 => HotkeyKey.F12,
            Key.Escape => HotkeyKey.Escape,
            _ => HotkeyKey.None,
        };

        return hotkeyKey != HotkeyKey.None;
    }

    private static Key NormalizeKey(WpfKeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        return key == Key.ImeProcessed ? e.ImeProcessedKey : key;
    }

    private static bool IsShortcutCaptureFocused()
    {
        return IsShortcutCaptureElement(Keyboard.FocusedElement);
    }

    private static bool IsShortcutCaptureElement(IInputElement? element)
    {
        return element is System.Windows.Controls.TextBox { DataContext: ShortcutSettingViewModel };
    }

    private static bool IsTextInputFocused()
    {
        return Keyboard.FocusedElement is System.Windows.Controls.TextBox;
    }

    private void OnMinimizePanelRequested(object? sender, EventArgs e)
    {
        HidePanelToTray();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsSettingsPanelOpen) or "")
        {
            UpdateToolbarActivationBehavior();
        }

        if (e.PropertyName is nameof(MainViewModel.PanelWidth) or nameof(MainViewModel.SettingsPanelWidth) or "")
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Render, (Action)ApplyPanelWidthAndDock);
        }
    }

    private void UpdateToolbarActivationBehavior()
    {
        if (_viewModel.IsSettingsPanelOpen)
        {
            var externalWindow = _foregroundWindowService.CaptureExternalForegroundWindow(_lastExternalForegroundWindow);
            if (externalWindow != IntPtr.Zero)
            {
                _lastExternalForegroundWindow = externalWindow;
            }
        }

        WindowZOrderService.SetActivationEnabled(this, _viewModel.IsSettingsPanelOpen);

        if (!_viewModel.IsSettingsPanelOpen
            && !_drawingController.IsInputCaptureActive
            && _lastExternalForegroundWindow != IntPtr.Zero)
        {
            var windowHandle = _lastExternalForegroundWindow;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
                _foregroundWindowService.TryRestoreForegroundWindow(windowHandle));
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

    private bool IsPointerOverToolbar(WpfMouseWheelEventArgs e)
    {
        if (ActualWidth <= 0)
        {
            return true;
        }

        var point = e.GetPosition(this);
        return point.X >= ActualWidth - _viewModel.ToolbarWidth;
    }

    public void OpenSettingsPanel()
    {
        _viewModel.OpenSettingsPanel();
        ApplyPanelWidthAndDock();
    }
}
