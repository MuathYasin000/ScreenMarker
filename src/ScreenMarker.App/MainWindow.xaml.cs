using System.Windows;
using System.Windows.Interop;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Core.Settings;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Hotkeys;
using ScreenMarker.Rendering.Wpf.Input;

namespace ScreenMarker.App;

public partial class MainWindow : Window
{
    private readonly IGlobalHotkeyService _hotkeyService;
    private readonly IOverlayDrawingController _drawingController;
    private HwndSource? _hwndSource;

    public MainWindow(
        MainViewModel viewModel,
        IGlobalHotkeyService hotkeyService,
        IOverlayDrawingController drawingController)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _hotkeyService = hotkeyService ?? throw new ArgumentNullException(nameof(hotkeyService));
        _drawingController = drawingController ?? throw new ArgumentNullException(nameof(drawingController));
        _hotkeyService.HotkeyPressed += OnHotkeyPressed;

        InitializeComponent();
        DataContext = viewModel;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _hwndSource = (HwndSource?)PresentationSource.FromVisual(this);
        _hwndSource?.AddHook(WndProc);

        if (Application.Current.Properties["SkipGlobalHotkeys"] is true)
        {
            return;
        }

        var handle = new WindowInteropHelper(this).Handle;
        var result = _hotkeyService.ApplyShortcuts(handle, AppSettings.CreateDefaultShortcuts());
        if (!result.Succeeded)
        {
            MessageBox.Show(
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
        _hotkeyService.UnregisterAll();
        base.OnClosed(e);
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
    }
}
