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
    private readonly IOverlayDrawingController _drawingController;
    private readonly SettingsWindowService _settingsWindowService;
    private bool _isPanelExpanded = true;
    private string _selectedColorHex = DrawingStyle.Default.Color.ToHex();

    public MainViewModel(
        ScreenMarkerIdentity screenMarkerIdentity,
        IUserDataPathProvider userDataPathProvider,
        IRenderingDiagnosticsProvider renderingDiagnosticsProvider,
        IOverlayDrawingController drawingController,
        SettingsWindowService settingsWindowService)
    {
        ArgumentNullException.ThrowIfNull(screenMarkerIdentity);
        ArgumentNullException.ThrowIfNull(userDataPathProvider);
        ArgumentNullException.ThrowIfNull(renderingDiagnosticsProvider);
        _drawingController = drawingController ?? throw new ArgumentNullException(nameof(drawingController));
        _settingsWindowService = settingsWindowService ?? throw new ArgumentNullException(nameof(settingsWindowService));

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
        SettingsCommand = new RelayCommand(() => _settingsWindowService.Show());
        TogglePanelCommand = new RelayCommand(TogglePanel);
        ColorCommand = new RelayCommand(SelectColor);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string ProductName { get; }

    public string VersionText { get; }

    public string StatusText { get; }

    public string RenderingTierText { get; }

    public string UserDataDirectory { get; }

    public ObservableCollection<ColorPaletteItem> ColorPalette { get; }

    public bool IsPanelExpanded
    {
        get => _isPanelExpanded;
        private set
        {
            if (_isPanelExpanded == value)
            {
                return;
            }

            _isPanelExpanded = value;
            OnPropertyChanged(nameof(IsPanelExpanded));
            OnPropertyChanged(nameof(PanelWidth));
            OnPropertyChanged(nameof(TogglePanelToolTip));
            OnPropertyChanged(nameof(TogglePanelIcon));
        }
    }

    public double PanelWidth => IsPanelExpanded ? 96 : 34;

    public string TogglePanelToolTip => IsPanelExpanded ? "Collapse panel" : "Expand panel";

    public string TogglePanelIcon => IsPanelExpanded ? "<" : ">";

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

    public RelayCommand TogglePanelCommand { get; }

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

    private void TogglePanel()
    {
        IsPanelExpanded = !IsPanelExpanded;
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
