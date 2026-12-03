using System.ComponentModel;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ScreenMarker.App.Navigation;
using ScreenMarker.App.Themes;
using Forms = System.Windows.Forms;
using System.Windows.Threading;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Dialogs;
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

namespace ScreenMarker.App;

public partial class MainWindow : Window
{
    private const int WmActivate = 0x0006;
    private const int WmMouseActivate = 0x0021;
    private const int MouseActivateNoActivate = 3;
    private const int WmKeyDown = 0x0100;
    private const int WmSysKeyDown = 0x0104;
    private const int WindowActivationInactive = 0;
    private const double SettingsWidth = 660;
    private const double SettingsHeight = 644;

    private readonly IGlobalHotkeyService _hotkeyService;
    private readonly IEscapeKeyCaptureService _escapeKeyCaptureService;
    private readonly IOverlayDrawingController _drawingController;
    private readonly AppSettingsProvider _settingsProvider;
    private readonly IForegroundWindowService _foregroundWindowService;
    private readonly ApplicationLifecycleService _lifecycle;
    private readonly MainViewModel _viewModel;
    private HwndSource? _hwndSource;
    private readonly HoldAltGesture _altGesture;
    private System.Drawing.Point? _navigationAnchor;
    private bool _openedByAlt;
    private bool _navigationDismissing;
    private ShortcutFeedback? _shortcutFeedback;
    private DispatcherOperation? _pendingShortcutFeedback;
    private int _navigationRequest;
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
        _drawingController.PaletteShortcutSelected += OnPaletteShortcutSelected;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        _viewModel.Settings.PropertyChanged += OnSettingsAppearanceChanged;
        SystemEvents.UserPreferenceChanged += OnSystemAppearanceChanged;

        _altGesture = new HoldAltGesture(Dispatcher);
        _altGesture.HoldStarted += OnAltHoldStarted;
        _altGesture.HoldEnded += OnAltHoldEnded;
        _altGesture.EscapePressed += OnNavigationEscape;
        InitializeComponent();
        DataContext = viewModel;
        Wheel.ToolInvoked += OnWheelToolInvoked;
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        KeepNavigationOnTop();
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
        UpdateNavigationActivationBehavior();
        ComponentDispatcher.ThreadFilterMessage += OnThreadFilterMessage;
        _isThreadMessageHooked = true;

        if (WpfApplication.Current.Properties["EnableAltWheelProbe"] is true
            || WpfApplication.Current.Properties["SkipGlobalHotkeys"] is not true)
        {
            _ = _altGesture.Start();
        }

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
            GlassNotice.ShowMessage(
                $"{_viewModel.ProductName} Shortcut Conflict",
                string.Join(Environment.NewLine, result.Failures.Select(failure => $"{failure.ActionId}: {failure.Gesture} - {failure.Message}")),
                MessageBoxImage.Warning);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _globalHotkeysInitialized = false;
        ++_navigationRequest;
        _altGesture.Dispose();
        Wheel.ToolInvoked -= OnWheelToolInvoked;
        _altGesture.HoldStarted -= OnAltHoldStarted;
        _altGesture.HoldEnded -= OnAltHoldEnded;
        _altGesture.EscapePressed -= OnNavigationEscape;
        _hwndSource?.RemoveHook(WndProc);
        if (_isThreadMessageHooked)
        {
            ComponentDispatcher.ThreadFilterMessage -= OnThreadFilterMessage;
            _isThreadMessageHooked = false;
        }

        _hotkeyService.HotkeyPressed -= OnHotkeyPressed;
        _escapeKeyCaptureService.EscapePressed -= OnEscapeKeyCaptured;
        _drawingController.InputCaptureStateChanged -= OnInputCaptureStateChanged;
        _drawingController.PaletteShortcutSelected -= OnPaletteShortcutSelected;
        _pendingShortcutFeedback?.Abort();
        _shortcutFeedback?.Close();
        _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        _viewModel.Settings.PropertyChanged -= OnSettingsAppearanceChanged;
        SystemEvents.UserPreferenceChanged -= OnSystemAppearanceChanged;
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
            HideNavigation();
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
            HideNavigation();
            WindowState = WindowState.Normal;
        }
    }

    protected override void OnPreviewMouseUp(WpfMouseButtonEventArgs e)
    {
        base.OnPreviewMouseUp(e);
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepNavigationOnTop);
    }

    protected override void OnPreviewMouseWheel(WpfMouseWheelEventArgs e)
    {
        if (!_viewModel.IsSettingsPanelOpen && _viewModel.AdjustThicknessFromMouseWheel(e.Delta))
        {
            e.Handled = true;
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepNavigationOnTop);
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
        if (message == WmMouseActivate && !_viewModel.IsSettingsPanelOpen)
        {
            handled = true;
            return MouseActivateNoActivate;
        }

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
        _settingsProvider.Current.KeyboardShortcuts.TryGetValue(e.ActionId, out var gesture);
        InvokeShortcutAction(e.ActionId, gesture);
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepNavigationOnTop);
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
            if (_viewModel.IsSettingsPanelOpen && !_drawingController.IsInputCaptureActive && IsSettingsDropdownOpen())
            {
                return false;
            }

            if (_viewModel.IsSettingsPanelOpen)
            {
                _viewModel.CloseSettingsPanel();
            }

            var wasDrawing = _drawingController.IsInputCaptureActive;
            _drawingController.ExitDrawingMode();
            HideNavigation();
            if (wasDrawing)
            {
                QueueFeedback(NavigationGlyph.ForAction(ToolIds.ExitDrawingMode)!, "Esc");
            }
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepNavigationOnTop);
            return true;
        }

        if (!IsTextInputFocused() && Keyboard.Modifiers == ModifierKeys.None && _viewModel.TrySelectColorShortcut(key))
        {
            if (OverlayColorPalette.TryGetShortcutNumber(key, out var number))
            {
                ShowPaletteFeedback(number);
            }

            return true;
        }

        if (TryCreateGesture(key, Keyboard.Modifiers, out var gesture)
            && TryFindActionForGesture(gesture, out var actionId))
        {
            InvokeShortcutAction(actionId, gesture);
            Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, (Action)KeepNavigationOnTop);
            return true;
        }

        return false;
    }

    private bool TryFindActionForGesture(HotkeyGesture gesture, out string actionId)
    {
        if (gesture.IsRetired)
        {
            actionId = string.Empty;
            return false;
        }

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

    private void InvokeShortcutAction(string actionId, HotkeyGesture? gesture)
    {
        var glyph = NavigationGlyph.ForAction(actionId);
        if (glyph is null)
        {
            return;
        }

        if (!_viewModel.IsSettingsPanelOpen)
        {
            HideNavigation(animate: false);
        }

        var label = glyph.Label;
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
                label = _drawingController.Undo() ? "Undo" : "Nothing to undo";
                break;
            case ToolIds.Redo:
                label = _drawingController.Redo() ? "Redo" : "Nothing to redo";
                break;
            case ToolIds.Notebook:
                _drawingController.ToggleNotebookMode();
                label = _drawingController.IsNotebookModeEnabled ? "Notebook on" : "Notebook off";
                break;
            case ToolIds.ExitDrawingMode:
                _drawingController.ExitDrawingMode();
                break;
        }

        QueueFeedback(glyph with { Label = label }, gesture?.ToString() ?? "Shortcut");
    }

    private void OnPaletteShortcutSelected(object? sender, int number) => ShowPaletteFeedback(number);

    private void ShowPaletteFeedback(int number)
    {
        var color = _viewModel.ColorPalette.First(item => item.ShortcutNumber == number);
        QueueFeedback(new NavigationGlyph(color.Name, string.Empty), number.ToString(), color.Brush);
    }

    private void QueueFeedback(NavigationGlyph glyph, string gesture, System.Windows.Media.Brush? color = null)
    {
        _pendingShortcutFeedback?.Abort();
        _pendingShortcutFeedback = Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () =>
        {
            _pendingShortcutFeedback = null;
            if (_lifecycle.IsShutdownRequested || Dispatcher.HasShutdownStarted)
            {
                return;
            }

            if (_shortcutFeedback is null)
            {
                _ = ApplyAppearance();
                _shortcutFeedback = new ShortcutFeedback();
            }

            _shortcutFeedback.Present(glyph.Label, gesture, color is null ? glyph.Path : null, color);
        });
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

    private static bool IsSettingsDropdownOpen() => Keyboard.FocusedElement switch
    {
        System.Windows.Controls.ComboBox combo => combo.IsDropDownOpen,
        System.Windows.Controls.ComboBoxItem item =>
            System.Windows.Controls.ItemsControl.ItemsControlFromItemContainer(item) is System.Windows.Controls.ComboBox { IsDropDownOpen: true },
        _ => System.Windows.Input.Mouse.Captured is System.Windows.Controls.ComboBox { IsDropDownOpen: true },
    };

    private static bool IsTextInputFocused()
    {
        return Keyboard.FocusedElement is System.Windows.Controls.TextBox;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (nameof(MainViewModel.IsSettingsPanelOpen) or ""))
        {
            return;
        }

        UpdateNavigationActivationBehavior();
        if (_viewModel.IsSettingsPanelOpen)
        {
            PresentSettings();
        }
        else
        {
            HideNavigation();
        }
    }

    private void UpdateNavigationActivationBehavior()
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

    public void ShowNavigation() => _ = ShowNavigationAsync();

    public Task ShowNavigationAsync() => PresentNavigationAsync(openedByAlt: false);

    public void OpenSettingsPanel() => _viewModel.OpenSettingsPanel();

    private async Task PresentNavigationAsync(bool openedByAlt)
    {
        if (_viewModel.IsSettingsPanelOpen)
        {
            return;
        }

        if (_navigationDismissing)
        {
            FinishHideNavigation();
        }

        _openedByAlt = openedByAlt;
        _viewModel.RefreshNavigationSelection();
        var request = ++_navigationRequest;
        if (IsVisible)
        {
            Wheel.SelectTool(_drawingController.ToolMode, _drawingController.IsNotebookModeEnabled);
            KeepNavigationOnTop();
            return;
        }

        _navigationAnchor = Forms.Cursor.Position;
        var position = NavigationPlacement.CenteredAt(_navigationAnchor.Value,
            NavigationWheel.Diameter, NavigationWheel.Diameter, 169.0 / NavigationWheel.Diameter);
        var useGlass = ApplyAppearance();
        var image = useGlass ? await Task.Run(() => DesktopGlass.Capture(position.Bounds)) : null;
        if (request != _navigationRequest)
        {
            return;
        }

        SettingsSurface.Visibility = Visibility.Collapsed;
        WheelViewport.Visibility = Visibility.Visible;
        Wheel.SelectTool(_drawingController.ToolMode, _drawingController.IsNotebookModeEnabled);
        Wheel.SetBackdrop(image);
        ApplyPlacement(position);
        Wheel.PlayEntrance();
        Show();
        KeepNavigationOnTop();
    }

    private void PresentSettings()
    {
        SettingsContent.Content ??= new SettingsPanel { DataContext = _viewModel.Settings };
        ++_navigationRequest;
        if (_navigationDismissing)
        {
            ResetDismissal();
        }
        _openedByAlt = false;
        _navigationAnchor ??= Forms.Cursor.Position;
        _ = ApplyAppearance();
        Wheel.StopEntrance();
        Wheel.SetBackdrop(null);
        var position = NavigationPlacement.CenteredAt(_navigationAnchor.Value, SettingsWidth, SettingsHeight, 0.5);
        WheelViewport.Visibility = Visibility.Collapsed;
        SettingsSurface.Visibility = Visibility.Visible;
        ApplyPlacement(position);
        AnimateSurface(SettingsSurface, 0.94, 220);
        if (!IsVisible)
        {
            Show();
        }

        KeepNavigationOnTop();
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (IsVisible && _viewModel.IsSettingsPanelOpen)
            {
                _ = Activate();
                _ = CloseSettingsButton.Focus();
            }
        });
    }

    private bool ApplyAppearance() =>
        NavigationAppearance.Apply(_viewModel.Settings.AppearanceMode, _viewModel.Settings.UseWindowsAccent);

    private void OnSettingsAppearanceChanged(object? sender, PropertyChangedEventArgs e) => RefreshVisibleAppearance();

    private void RefreshVisibleAppearance()
    {
        if (!ApplyAppearance() && IsVisible)
        {
            Wheel.SetBackdrop(null);
        }
    }

    private void OnSystemAppearanceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        _ = Dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)RefreshVisibleAppearance);
    }

    private void ApplyPlacement(NavigationPlacement position)
    {
        Width = position.Width;
        Height = position.Height;
        WindowZOrderService.MoveWithoutActivation(this, position.Bounds);
    }

    private static void AnimateSurface(FrameworkElement surface, double initialScale, int milliseconds)
    {
        if (!SystemParameters.ClientAreaAnimation)
        {
            surface.BeginAnimation(OpacityProperty, null);
            surface.RenderTransform = Transform.Identity;
            return;
        }

        var scale = new ScaleTransform(1, 1);
        surface.RenderTransformOrigin = new System.Windows.Point(0.5, 0.5);
        surface.RenderTransform = scale;
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, NavigationMotion.EaseTo(1, milliseconds, initialScale));
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, NavigationMotion.EaseTo(1, milliseconds, initialScale));
        surface.BeginAnimation(OpacityProperty, NavigationMotion.EaseTo(1, milliseconds, 0.35));
    }

    private void OnAltHoldStarted(object? sender, EventArgs e) => _ = PresentNavigationAsync(openedByAlt: true);

    private void OnAltHoldEnded(object? sender, EventArgs e)
    {
        if (_openedByAlt && !_viewModel.IsSettingsPanelOpen)
        {
            HideNavigation();
        }
    }

    private void OnNavigationEscape(object? sender, EventArgs e)
    {
        if (!_viewModel.IsSettingsPanelOpen && IsVisible)
        {
            HideNavigation();
        }
    }

    private void OnWheelToolInvoked(object? sender, EventArgs e) => HideNavigation(animate: false);

    private void KeepNavigationOnTop()
    {
        if (IsLoaded && IsVisible && !_navigationDismissing)
        {
            WindowZOrderService.PlaceTopmostNoActivate(this);
        }
    }

    private void HideNavigation(bool animate = true)
    {
        if (_navigationDismissing)
        {
            if (!animate)
            {
                FinishHideNavigation();
            }

            return;
        }

        var request = ++_navigationRequest;
        _openedByAlt = false;
        _navigationAnchor = null;
        if (_viewModel.IsSettingsPanelOpen)
        {
            _viewModel.CloseSettingsPanel();
            return;
        }

        if (!IsVisible)
        {
            return;
        }

        if (!animate || _drawingController.IsInputCaptureActive
            || WindowState != WindowState.Normal || !SystemParameters.ClientAreaAnimation)
        {
            FinishHideNavigation();
            return;
        }

        _navigationDismissing = true;
        WindowZOrderService.SetPointerPassthrough(this, true);
        var surface = SettingsSurface.IsVisible ? (FrameworkElement)SettingsSurface : WheelViewport;
        var fade = NavigationMotion.EaseTo(0, 135);
        fade.Completed += (_, _) =>
        {
            if (request == _navigationRequest && _navigationDismissing)
            {
                FinishHideNavigation();
            }
        };
        surface.BeginAnimation(OpacityProperty, fade);
    }

    private void FinishHideNavigation()
    {
        Hide();
        Wheel.StopEntrance();
        Wheel.SetBackdrop(null);
        ResetDismissal();
    }

    private void ResetDismissal()
    {
        _navigationDismissing = false;
        WheelViewport.BeginAnimation(OpacityProperty, null);
        SettingsSurface.BeginAnimation(OpacityProperty, null);
        WindowZOrderService.SetPointerPassthrough(this, false);
    }
}
