using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using ScreenMarker.App.Lifecycle;
using ScreenMarker.App.Startup;
using ScreenMarker.App.Themes;
using ScreenMarker.App.ViewModels;
using ScreenMarker.Core.Application;
using ScreenMarker.Core.Drawing;
using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Settings;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Hotkeys;
using ScreenMarker.Infrastructure.Profiles;
using ScreenMarker.Infrastructure.Settings;
using ScreenMarker.Infrastructure.Startup;
using ScreenMarker.Rendering.Wpf.Input;
using WpfApplication = System.Windows.Application;
using WpfOpenFileDialog = Microsoft.Win32.OpenFileDialog;
using WpfSaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace ScreenMarker.App.Settings;

public sealed class SettingsViewModel : INotifyPropertyChanged
{
    private readonly ISettingsStore _settingsStore;
    private readonly AppSettingsProvider _settingsProvider;
    private readonly AppSettingsValidator _validator;
    private readonly IOverlayDrawingController _drawingController;
    private readonly IGlobalHotkeyService _hotkeyService;
    private readonly IStartupRegistrationService _startupRegistrationService;
    private readonly SettingsPathProvider _settingsPathProvider;
    private readonly ShortcutProfileService _shortcutProfileService;
    private readonly DispatcherTimer _saveTimer;
    private bool _isUpdating;
    private bool _hasHotkeyMessageTarget;
    private IntPtr _hotkeyWindowHandle;
    private string _statusText = string.Empty;
    private bool _startWithWindows;
    private bool _launchMinimized;
    private bool _minimizeToTray;
    private bool _autoSaveSettings;
    private AppearanceMode _appearanceMode;
    private bool _useWindowsAccent = ThemePreferenceStore.ReadUseWindowsAccent();
    private string _penColorHex = ColorRgba.Red.ToHex();
    private double _penThickness;
    private double _penOpacity;
    private string _notebookThemeId = "ruled";
    private bool _notebookPreservesDrawings;
    private bool _smoothingEnabled;
    private double _smoothingStrength;
    private double _minimumPointDistance;
    private RenderingQuality _renderingQuality;
    private bool _preferHardwareAcceleration;
    private int _activeFrameRateLimit;
    private bool _diagnosticsEnabled;
    private int _maximumUndoActions;

    public SettingsViewModel(
        ISettingsStore settingsStore,
        AppSettingsProvider settingsProvider,
        AppSettingsValidator validator,
        IOverlayDrawingController drawingController,
        IGlobalHotkeyService hotkeyService,
        IStartupRegistrationService startupRegistrationService,
        SettingsPathProvider settingsPathProvider,
        ShortcutProfileService shortcutProfileService,
        ToolRegistry toolRegistry,
        GettingStartedService gettingStarted)
    {
        _settingsStore = settingsStore ?? throw new ArgumentNullException(nameof(settingsStore));
        _settingsProvider = settingsProvider ?? throw new ArgumentNullException(nameof(settingsProvider));
        _validator = validator ?? throw new ArgumentNullException(nameof(validator));
        _drawingController = drawingController ?? throw new ArgumentNullException(nameof(drawingController));
        _hotkeyService = hotkeyService ?? throw new ArgumentNullException(nameof(hotkeyService));
        _startupRegistrationService = startupRegistrationService ?? throw new ArgumentNullException(nameof(startupRegistrationService));
        _settingsPathProvider = settingsPathProvider ?? throw new ArgumentNullException(nameof(settingsPathProvider));
        _shortcutProfileService = shortcutProfileService ?? throw new ArgumentNullException(nameof(shortcutProfileService));
        ArgumentNullException.ThrowIfNull(toolRegistry);

        AppearanceModes = new ObservableCollection<OptionItem<AppearanceMode>>(
        [
            new(AppearanceMode.System, "System"),
            new(AppearanceMode.Light, "Light"),
            new(AppearanceMode.Dark, "Dark"),
        ]);

        RenderingQualities = new ObservableCollection<OptionItem<RenderingQuality>>(
        [
            new(RenderingQuality.Balanced, "Balanced"),
            new(RenderingQuality.HighQuality, "High quality"),
            new(RenderingQuality.Performance, "Performance"),
        ]);

        NotebookThemes = new ObservableCollection<OptionItem<string>>([new("ruled", "Ruled notebook")]);

        ShortcutRows = new ObservableCollection<ShortcutSettingViewModel>(
            toolRegistry.Tools
                .OrderBy(tool => tool.DisplayName, StringComparer.OrdinalIgnoreCase)
                .Select(tool =>
                {
                    var defaults = AppSettings.CreateDefaultShortcuts();
                    var settings = _settingsProvider.Current.KeyboardShortcuts;
                    return new ShortcutSettingViewModel(
                        tool.Id,
                        tool.DisplayName,
                        settings.TryGetValue(tool.Id, out var gesture) ? gesture : HotkeyGesture.None,
                        defaults.TryGetValue(tool.Id, out var defaultGesture) ? defaultGesture : HotkeyGesture.None,
                        QueueAutoSave);
                }));

        SaveCommand = new RelayCommand(() => _ = SaveAsync());
        ResetSettingsCommand = new RelayCommand(ResetSettings);
        RestoreAllShortcutsCommand = new RelayCommand(RestoreAllShortcuts);
        ImportShortcutsCommand = new RelayCommand(ImportShortcuts);
        ExportShortcutsCommand = new RelayCommand(ExportShortcuts);
        OpenDataFolderCommand = new RelayCommand(OpenDataFolder);
        ShowGettingStartedCommand = new RelayCommand(gettingStarted.Show);

        _saveTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(700),
        };
        _saveTimer.Tick += async (_, _) =>
        {
            _saveTimer.Stop();
            await SaveAsync().ConfigureAwait(true);
        };

        ApplyFromSettings(_settingsProvider.Current);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<OptionItem<AppearanceMode>> AppearanceModes { get; }

    public IReadOnlyList<ColorPaletteItem> PenSwatches { get; } = OverlayColorPalette.Items
        .Where(item => item.ShortcutNumber is 1 or 2 or 6 or 3)
        .Select(item => new ColorPaletteItem(item.ShortcutNumber, item.Name, item.Color))
        .ToArray();

    public bool UseWindowsAccent
    {
        get => _useWindowsAccent;
        set
        {
            if (SetField(ref _useWindowsAccent, value, queueSave: false)
                && !ThemePreferenceStore.TryWriteUseWindowsAccent(value))
            {
                StatusText = "The Windows accent preference could not be saved.";
            }
        }
    }

    public ObservableCollection<OptionItem<RenderingQuality>> RenderingQualities { get; }

    public ObservableCollection<OptionItem<string>> NotebookThemes { get; }

    public ObservableCollection<ShortcutSettingViewModel> ShortcutRows { get; }

    public RelayCommand SaveCommand { get; }

    public RelayCommand ResetSettingsCommand { get; }

    public RelayCommand RestoreAllShortcutsCommand { get; }

    public RelayCommand ImportShortcutsCommand { get; }

    public RelayCommand ExportShortcutsCommand { get; }

    public RelayCommand ShowGettingStartedCommand { get; }

    public RelayCommand OpenDataFolderCommand { get; }

    public string StatusText
    {
        get => _statusText;
        private set => SetField(ref _statusText, value, queueSave: false);
    }

    public bool StartWithWindows
    {
        get => _startWithWindows;
        set => SetField(ref _startWithWindows, value);
    }

    public bool LaunchMinimized
    {
        get => _launchMinimized;
        set => SetField(ref _launchMinimized, value);
    }

    public bool MinimizeToTray
    {
        get => _minimizeToTray;
        set => SetField(ref _minimizeToTray, value);
    }

    public bool AutoSaveSettings
    {
        get => _autoSaveSettings;
        set
        {
            if (SetField(ref _autoSaveSettings, value, queueSave: false) && !_isUpdating)
            {
                _ = SaveAsync();
            }
        }
    }

    public AppearanceMode AppearanceMode
    {
        get => _appearanceMode;
        set => SetField(ref _appearanceMode, value);
    }

    public string PenColorHex
    {
        get => _penColorHex;
        set => SetField(ref _penColorHex, value);
    }

    public double PenThickness
    {
        get => _penThickness;
        set => SetField(ref _penThickness, value);
    }

    public double PenOpacity
    {
        get => _penOpacity;
        set => SetField(ref _penOpacity, value);
    }

    public string NotebookThemeId
    {
        get => _notebookThemeId;
        set => SetField(ref _notebookThemeId, value);
    }

    public bool NotebookPreservesDrawings
    {
        get => _notebookPreservesDrawings;
        set => SetField(ref _notebookPreservesDrawings, value);
    }

    public bool SmoothingEnabled
    {
        get => _smoothingEnabled;
        set => SetField(ref _smoothingEnabled, value);
    }

    public double SmoothingStrength
    {
        get => _smoothingStrength;
        set => SetField(ref _smoothingStrength, value);
    }

    public double MinimumPointDistance
    {
        get => _minimumPointDistance;
        set => SetField(ref _minimumPointDistance, value);
    }

    public RenderingQuality RenderingQuality
    {
        get => _renderingQuality;
        set => SetField(ref _renderingQuality, value);
    }

    public bool PreferHardwareAcceleration
    {
        get => _preferHardwareAcceleration;
        set => SetField(ref _preferHardwareAcceleration, value);
    }

    public int ActiveFrameRateLimit
    {
        get => _activeFrameRateLimit;
        set => SetField(ref _activeFrameRateLimit, value);
    }

    public bool DiagnosticsEnabled
    {
        get => _diagnosticsEnabled;
        set => SetField(ref _diagnosticsEnabled, value);
    }

    public int MaximumUndoActions
    {
        get => _maximumUndoActions;
        set => SetField(ref _maximumUndoActions, value);
    }

    public void SetHotkeyWindowHandle(IntPtr handle)
    {
        _hotkeyWindowHandle = handle;
        _hasHotkeyMessageTarget = true;
    }

    public HotkeyRegistrationResult ApplyCurrentShortcuts()
    {
        if (!_hasHotkeyMessageTarget || WpfApplication.Current.Properties["SkipGlobalHotkeys"] is true)
        {
            StatusText = "Shortcuts unavailable in this launch mode.";
            return HotkeyRegistrationResult.Success([], []);
        }

        var result = _hotkeyService.ApplyShortcuts(_hotkeyWindowHandle, _settingsProvider.Current.KeyboardShortcuts);
        StatusText = FormatHotkeyStatus(result);
        return result;
    }

    internal void ReportRetiredShortcut() => StatusText = "Alt+G is no longer used. Choose a different shortcut.";

    public void SetPenColor(ColorRgba color)
    {
        PenColorHex = color.ToHex();
    }

    public async Task SaveAsync()
    {
        if (!TryBuildSettings(out var settings, out var error))
        {
            StatusText = error;
            return;
        }

        var validation = _validator.Validate(settings);
        if (!validation.IsValid)
        {
            StatusText = string.Join(" ", validation.Errors);
            return;
        }

        if (!TryApplyHotkeys(settings, out var shortcutWarning))
        {
            return;
        }

        try
        {
            await _settingsStore.SaveAsync(settings).ConfigureAwait(true);
            _settingsProvider.Update(settings);
            ApplyRuntimeSettings(settings);
            StatusText = string.IsNullOrWhiteSpace(shortcutWarning)
                ? $"Saved {DateTime.Now:t}."
                : $"Saved {DateTime.Now:t}. {shortcutWarning}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            StatusText = "Save failed: " + ex.Message;
        }
    }

    private bool TryBuildSettings(out AppSettings settings, out string error)
    {
        settings = _settingsProvider.Current;
        error = string.Empty;

        if (!ColorRgba.TryParseHex(PenColorHex, out var color))
        {
            error = "Pen color must be a valid hex color.";
            return false;
        }

        var shortcuts = ShortcutRows.ToDictionary(row => row.ActionId, row => row.Gesture, StringComparer.OrdinalIgnoreCase);
        var conflicts = ShortcutConflictDetector.DetectInternalConflicts(shortcuts);
        if (conflicts.Count > 0)
        {
            error = string.Join(" ", conflicts.Select(conflict => $"{conflict.Gesture} is assigned to both {conflict.FirstActionId} and {conflict.SecondActionId}."));
            return false;
        }

        settings = _settingsProvider.Current with
        {
            Appearance = _settingsProvider.Current.Appearance with
            {
                Mode = AppearanceMode,
                PenColor = color,
                PenThickness = PenThickness,
                PenOpacity = PenOpacity,
                NotebookThemeId = NotebookThemeId,
            },
            Drawing = _settingsProvider.Current.Drawing with
            {
                SmoothingEnabled = SmoothingEnabled,
                SmoothingStrength = SmoothingStrength,
                MinimumPointDistance = MinimumPointDistance,
            },
            Rendering = _settingsProvider.Current.Rendering with
            {
                Quality = RenderingQuality,
                PreferHardwareAcceleration = PreferHardwareAcceleration,
                ActiveFrameRateLimit = ActiveFrameRateLimit,
                DiagnosticsEnabled = DiagnosticsEnabled,
            },
            History = _settingsProvider.Current.History with
            {
                MaximumUndoActions = MaximumUndoActions,
            },
            Notebook = _settingsProvider.Current.Notebook with
            {
                ThemeId = NotebookThemeId,
                PreserveDrawingsWhenExiting = NotebookPreservesDrawings,
            },
            Behavior = _settingsProvider.Current.Behavior with
            {
                StartWithWindows = StartWithWindows,
                LaunchMinimized = LaunchMinimized,
                MinimizeToTray = MinimizeToTray,
                AutoSaveSettings = AutoSaveSettings,
            },
            KeyboardShortcuts = shortcuts,
        };

        return true;
    }

    private bool TryApplyHotkeys(AppSettings settings, out string warning)
    {
        warning = string.Empty;
        if (!_hasHotkeyMessageTarget || WpfApplication.Current.Properties["SkipGlobalHotkeys"] is true)
        {
            return true;
        }

        var result = _hotkeyService.ApplyShortcuts(_hotkeyWindowHandle, settings.KeyboardShortcuts);
        if (result.Failures.Count == 0)
        {
            return true;
        }

        if (result.Failures.Any(failure => failure.Message.StartsWith("Duplicate shortcut", StringComparison.OrdinalIgnoreCase)))
        {
            _hotkeyService.ApplyShortcuts(_hotkeyWindowHandle, _settingsProvider.Current.KeyboardShortcuts);
            StatusText = "Shortcut registration failed: " + string.Join(" ", result.Failures.Select(FormatFailure));
            return false;
        }

        warning = "Some shortcuts are unavailable: " + string.Join(" ", result.Failures.Select(FormatFailure));
        return true;
    }

    private void ApplyRuntimeSettings(AppSettings settings)
    {
        _drawingController.CurrentStyle = new DrawingStyle(
            settings.Appearance.PenColor,
            settings.Appearance.PenThickness,
            settings.Appearance.PenOpacity);
        _drawingController.SetHistoryLimit(settings.History.MaximumUndoActions);
        _drawingController.ConfigureFreehandInput(
            settings.Drawing.MinimumPointDistance,
            settings.Drawing.SmoothingEnabled,
            settings.Drawing.SmoothingStrength);
        _drawingController.ConfigurePreviewFrameRate(settings.Rendering.ActiveFrameRateLimit);
        _startupRegistrationService.Apply(settings.Behavior.StartWithWindows, GetCurrentExecutablePath());
    }

    private void ResetSettings()
    {
        ApplyFromSettings(AppSettings.CreateDefault());
        UseWindowsAccent = false;
        _ = SaveAsync();
    }

    private void RestoreAllShortcuts()
    {
        var defaults = AppSettings.CreateDefaultShortcuts();
        foreach (var row in ShortcutRows)
        {
            row.SetGesture(defaults.TryGetValue(row.ActionId, out var gesture) ? gesture : HotkeyGesture.None);
        }

        QueueAutoSave();
    }

    private void ImportShortcuts()
    {
        var dialog = new WpfOpenFileDialog
        {
            Filter = "Shortcut profiles (*.json)|*.json|All files (*.*)|*.*",
            Title = "Import Shortcut Profile",
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var result = _shortcutProfileService.Import(File.ReadAllText(dialog.FileName));
            if (!result.IsValid)
            {
                StatusText = string.Join(" ", result.Errors);
                return;
            }

            foreach (var row in ShortcutRows)
            {
                if (result.Shortcuts.TryGetValue(row.ActionId, out var gesture))
                {
                    row.SetGesture(gesture);
                }
            }

            StatusText = result.IgnoredActionIds.Count == 0
                ? "Imported shortcut profile."
                : $"Imported shortcut profile. Ignored {result.IgnoredActionIds.Count} unknown action(s).";
            QueueAutoSave();
        }
        catch (IOException ex)
        {
            StatusText = "Import failed: " + ex.Message;
        }
    }

    private void ExportShortcuts()
    {
        var dialog = new WpfSaveFileDialog
        {
            Filter = "Shortcut profiles (*.json)|*.json",
            FileName = "screenmarker-shortcuts.json",
            Title = "Export Shortcut Profile",
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        try
        {
            var shortcuts = ShortcutRows.ToDictionary(row => row.ActionId, row => row.Gesture, StringComparer.OrdinalIgnoreCase);
            File.WriteAllText(dialog.FileName, _shortcutProfileService.Export($"{ScreenMarkerIdentity.DisplayName} Shortcuts", shortcuts));
            StatusText = "Exported shortcut profile.";
        }
        catch (IOException ex)
        {
            StatusText = "Export failed: " + ex.Message;
        }
    }

    private void OpenDataFolder()
    {
        Directory.CreateDirectory(_settingsPathProvider.SettingsDirectory);
        Process.Start(new ProcessStartInfo(_settingsPathProvider.SettingsDirectory)
        {
            UseShellExecute = true,
        });
    }

    private void ApplyFromSettings(AppSettings settings)
    {
        _isUpdating = true;
        try
        {
            StartWithWindows = settings.Behavior.StartWithWindows;
            LaunchMinimized = settings.Behavior.LaunchMinimized;
            MinimizeToTray = settings.Behavior.MinimizeToTray;
            AutoSaveSettings = settings.Behavior.AutoSaveSettings;
            AppearanceMode = settings.Appearance.Mode;
            PenColorHex = settings.Appearance.PenColor.ToHex();
            PenThickness = settings.Appearance.PenThickness;
            PenOpacity = settings.Appearance.PenOpacity;
            NotebookThemeId = settings.Appearance.NotebookThemeId;
            NotebookPreservesDrawings = settings.Notebook.PreserveDrawingsWhenExiting;
            SmoothingEnabled = settings.Drawing.SmoothingEnabled;
            SmoothingStrength = Math.Clamp(settings.Drawing.SmoothingStrength, 0, 0.85);
            MinimumPointDistance = Math.Clamp(settings.Drawing.MinimumPointDistance, 0.75, 12);
            RenderingQuality = settings.Rendering.Quality;
            PreferHardwareAcceleration = settings.Rendering.PreferHardwareAcceleration;
            ActiveFrameRateLimit = settings.Rendering.ActiveFrameRateLimit;
            DiagnosticsEnabled = settings.Rendering.DiagnosticsEnabled;
            MaximumUndoActions = settings.History.MaximumUndoActions;

            foreach (var row in ShortcutRows)
            {
                row.SetGesture(settings.KeyboardShortcuts.TryGetValue(row.ActionId, out var gesture) ? gesture : HotkeyGesture.None);
            }
        }
        finally
        {
            _isUpdating = false;
        }
    }

    private void QueueAutoSave()
    {
        if (_isUpdating || !AutoSaveSettings)
        {
            return;
        }

        _saveTimer.Stop();
        _saveTimer.Start();
    }

    private bool SetField<T>(ref T field, T value, bool queueSave = true)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(string.Empty);

        if (queueSave)
        {
            QueueAutoSave();
        }

        return true;
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    private static string FormatFailure(HotkeyRegistrationFailure failure)
    {
        return $"{failure.ActionId} ({failure.Gesture}): {failure.Message}";
    }

    private static string FormatHotkeyStatus(HotkeyRegistrationResult result)
    {
        var summary = $"Shortcuts ready: {result.RegisteredActionIds.Count} global, {result.LocalOnlyActionIds.Count} local.";
        return result.Failures.Count == 0
            ? summary
            : summary + " Some shortcuts are unavailable: " + string.Join(" ", result.Failures.Select(FormatFailure));
    }

    private static string GetCurrentExecutablePath()
    {
        return Environment.ProcessPath
            ?? Process.GetCurrentProcess().MainModule?.FileName
            ?? throw new InvalidOperationException("Unable to resolve the current executable path.");
    }
}
