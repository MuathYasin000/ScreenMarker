using ScreenMarker.Core.Application;
using ScreenMarker.Infrastructure.Storage;
using ScreenMarker.App.Settings;
using ScreenMarker.Rendering.Wpf.Diagnostics;
using ScreenMarker.Rendering.Wpf.Input;

namespace ScreenMarker.App.ViewModels;

public sealed class MainViewModel
{
    private readonly IOverlayDrawingController _drawingController;
    private readonly SettingsWindowService _settingsWindowService;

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
    }

    public string ProductName { get; }

    public string VersionText { get; }

    public string StatusText { get; }

    public string RenderingTierText { get; }

    public string UserDataDirectory { get; }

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

    private void ActivatePen()
    {
        _drawingController.ActivateFreehand();
    }

    private void ExitDrawingMode()
    {
        _drawingController.ExitDrawingMode();
    }
}
