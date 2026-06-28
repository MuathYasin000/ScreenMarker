using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using ScreenMarker.Core.Application;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Infrastructure.Storage;
using ScreenMarker.App.Settings;
using ScreenMarker.Rendering.Wpf.Diagnostics;
using ScreenMarker.Rendering.Wpf.Input;

namespace ScreenMarker.App.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    public const double ToolbarWidthValue = 112;
    public const double ExpandedSettingsWidthValue = 620;

    private readonly IOverlayDrawingController _drawingController;
    private bool _isSettingsPanelOpen;
    private string _selectedColorHex = DrawingStyle.Default.Color.ToHex();

    public MainViewModel(
        ScreenMarkerIdentity screenMarkerIdentity,
        IUserDataPathProvider userDataPathProvider,
        IRenderingDiagnosticsProvider renderingDiagnosticsProvider,
        IOverlayDrawingController drawingController,
        SettingsViewModel settings)
    {
        ArgumentNullException.ThrowIfNull(screenMarkerIdentity);
        ArgumentNullException.ThrowIfNull(userDataPathProvider);
        ArgumentNullException.ThrowIfNull(renderingDiagnosticsProvider);
        _drawingController = drawingController ?? throw new ArgumentNullException(nameof(drawingController));
        Settings = settings ?? throw new ArgumentNullException(nameof(settings));

        var renderingDiagnostics = renderingDiagnosticsProvider.Capture();

        ProductName = screenMarkerIdentity.ProductName;
        VersionText = $"Version {screenMarkerIdentity.DisplayVersion}";
        StatusText = "Ready.";
        RenderingTierText = $"WPF rendering tier {renderingDiagnostics.Tier}";
        UserDataDirectory = userDataPathProvider.GetApplicationDataDirectory(screenMarkerIdentity);
        SelectedColorHex = _drawingController.CurrentStyle.Color.ToHex();
        ColorPalette = new ObservableCollection<ColorPaletteItem>(
            OverlayColorPalette.Items.Select(item => new ColorPaletteItem(item.ShortcutNumber, item.Name, item.Color)));

        PenCommand = new RelayCommand(ActivatePen);
        LineCommand = new RelayCommand(() => _drawingController.ActivateLine());
        ArrowCommand = new RelayCommand(() => _drawingController.ActivateArrow());
        RectangleCommand = new RelayCommand(() => _drawingController.ActivateRectangle());
        NotebookCommand = new RelayCommand(() => _drawingController.ToggleNotebookMode());
        ExitDrawingCommand = new RelayCommand(ExitDrawingMode);
        UndoCommand = new RelayCommand(() => _drawingController.Undo());
        RedoCommand = new RelayCommand(() => _drawingController.Redo());
        ClearCommand = new RelayCommand(() => _drawingController.Clear());
        SettingsCommand = new RelayCommand(ToggleSettingsPanel);
        CloseSettingsCommand = new RelayCommand(CloseSettingsPanel);
        MinimizePanelCommand = new RelayCommand(RequestPanelMinimize);
        ColorCommand = new RelayCommand(SelectColor);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? MinimizePanelRequested;

    public string ProductName { get; }

    public string VersionText { get; }

    public string StatusText { get; }

    public string RenderingTierText { get; }

    public string UserDataDirectory { get; }

    public ObservableCollection<ColorPaletteItem> ColorPalette { get; }

    public SettingsViewModel Settings { get; }

    public bool IsSettingsPanelOpen
    {
        get => _isSettingsPanelOpen;
        private set
        {
            if (_isSettingsPanelOpen == value)
            {
                return;
            }

            _isSettingsPanelOpen = value;
            OnPropertyChanged(nameof(IsSettingsPanelOpen));
            OnPropertyChanged(nameof(PanelWidth));
            OnPropertyChanged(nameof(SettingsPanelWidth));
            OnPropertyChanged(nameof(SettingsToolTip));
        }
    }

    public double PanelWidth => ToolbarWidthValue + SettingsPanelWidth;

    public double ToolbarWidth => ToolbarWidthValue;

    public double SettingsPanelWidth => IsSettingsPanelOpen ? ExpandedSettingsWidthValue : 0;

    public string SettingsToolTip => IsSettingsPanelOpen ? "Close settings" : "Settings";

    public string SelectedColorHex
    {
        get => _selectedColorHex;
        private set
        {
            if (StringComparer.OrdinalIgnoreCase.Equals(_selectedColorHex, value))
            {
                return;
            }

            _selectedColorHex = value;
            OnPropertyChanged(nameof(SelectedColorHex));
        }
    }

    public RelayCommand PenCommand { get; }

    public RelayCommand LineCommand { get; }

    public RelayCommand ArrowCommand { get; }

    public RelayCommand RectangleCommand { get; }

    public RelayCommand NotebookCommand { get; }

    public RelayCommand ExitDrawingCommand { get; }

    public RelayCommand UndoCommand { get; }

    public RelayCommand RedoCommand { get; }

    public RelayCommand ClearCommand { get; }

    public RelayCommand SettingsCommand { get; }

    public RelayCommand CloseSettingsCommand { get; }

    public RelayCommand MinimizePanelCommand { get; }

    public RelayCommand ColorCommand { get; }

    public bool TrySelectColorShortcut(Key key)
    {
        if (!OverlayColorPalette.TryGetShortcutNumber(key, out var shortcutNumber))
        {
            return false;
        }

        return SelectColor(shortcutNumber);
    }

    private void ActivatePen()
    {
        _drawingController.ActivateFreehand();
    }

    private void ExitDrawingMode()
    {
        _drawingController.ExitDrawingMode();
    }

    private void RequestPanelMinimize()
    {
        MinimizePanelRequested?.Invoke(this, EventArgs.Empty);
    }

    public void OpenSettingsPanel()
    {
        IsSettingsPanelOpen = true;
    }

    public void CloseSettingsPanel()
    {
        IsSettingsPanelOpen = false;
    }

    private void ToggleSettingsPanel()
    {
        IsSettingsPanelOpen = !IsSettingsPanelOpen;
    }

    private void SelectColor(object? parameter)
    {
        if (parameter is ColorPaletteItem item)
        {
            SelectColor(item.ShortcutNumber);
        }
    }

    private bool SelectColor(int shortcutNumber)
    {
        if (!OverlayColorPalette.TryGetColor(shortcutNumber, out var color))
        {
            return false;
        }

        _drawingController.SetDrawingColor(color);
        SelectedColorHex = color.ToHex();
        return true;
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
