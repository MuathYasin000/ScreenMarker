using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Tools;

namespace ScreenMarker.Core.Settings;

public sealed class AppSettingsValidator
{
    private readonly ToolRegistry _toolRegistry;

    public AppSettingsValidator(ToolRegistry? toolRegistry = null)
    {
        _toolRegistry = toolRegistry ?? ToolRegistry.CreateDefault();
    }

    public SettingsValidationResult Validate(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var errors = new List<string>();

        if (settings.SchemaVersion <= 0)
        {
            errors.Add("Schema version must be positive.");
        }

        if (settings.Appearance.PenThickness <= 0 || settings.Appearance.PenThickness > 96)
        {
            errors.Add("Pen thickness must be between 0 and 96.");
        }

        if (settings.Appearance.PenOpacity is < 0 or > 1 || double.IsNaN(settings.Appearance.PenOpacity))
        {
            errors.Add("Pen opacity must be between 0 and 1.");
        }

        if (settings.Drawing.SmoothingStrength is < 0 or > 1 || double.IsNaN(settings.Drawing.SmoothingStrength))
        {
            errors.Add("Smoothing strength must be between 0 and 1.");
        }

        if (settings.Drawing.MinimumPointDistance < 0 || double.IsNaN(settings.Drawing.MinimumPointDistance))
        {
            errors.Add("Minimum point distance must be non-negative.");
        }

        if (settings.Rendering.ActiveFrameRateLimit is < 15 or > 240)
        {
            errors.Add("Active frame-rate limit must be between 15 and 240.");
        }

        if (settings.History.MaximumUndoActions is < 1 or > 5000)
        {
            errors.Add("Maximum undo actions must be between 1 and 5000.");
        }

        foreach (var actionId in settings.KeyboardShortcuts.Keys)
        {
            if (!_toolRegistry.Contains(actionId))
            {
                errors.Add($"Unknown shortcut action '{actionId}'.");
            }
        }

        foreach (var conflict in ShortcutConflictDetector.DetectInternalConflicts(settings.KeyboardShortcuts))
        {
            errors.Add($"Shortcut {conflict.Gesture} is assigned to both '{conflict.FirstActionId}' and '{conflict.SecondActionId}'.");
        }

        return errors.Count == 0 ? SettingsValidationResult.Success : new SettingsValidationResult(errors);
    }
}
