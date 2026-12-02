using System.Text.Json;
using ScreenMarker.Core.Hotkeys;
using ScreenMarker.Core.Tools;
using ScreenMarker.Infrastructure.Settings;

namespace ScreenMarker.Infrastructure.Profiles;

public sealed class ShortcutProfileService
{
    private readonly ToolRegistry _toolRegistry;
    private readonly JsonSerializerOptions _jsonOptions;

    public ShortcutProfileService(ToolRegistry? toolRegistry = null, JsonSerializerOptions? jsonOptions = null)
    {
        _toolRegistry = toolRegistry ?? ToolRegistry.CreateDefault();
        _jsonOptions = jsonOptions ?? SettingsJsonOptions.Create();
    }

    public string Export(string profileName, IReadOnlyDictionary<string, HotkeyGesture> shortcuts)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(profileName);
        ArgumentNullException.ThrowIfNull(shortcuts);

        var profile = new ShortcutProfile
        {
            ProfileName = profileName,
            CreatedAt = DateTimeOffset.UtcNow,
            Shortcuts = new Dictionary<string, HotkeyGesture>(shortcuts, StringComparer.OrdinalIgnoreCase),
        };

        return JsonSerializer.Serialize(profile, _jsonOptions);
    }

    public ShortcutProfileImportResult Import(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Invalid("Profile JSON is empty.");
        }

        ShortcutProfile? profile;
        try
        {
            profile = JsonSerializer.Deserialize<ShortcutProfile>(json, _jsonOptions);
        }
        catch (JsonException ex)
        {
            return Invalid("Profile JSON is invalid: " + ex.Message);
        }

        if (profile is null)
        {
            return Invalid("Profile JSON did not contain a shortcut profile.");
        }

        if (profile.SchemaVersion <= 0 || profile.SchemaVersion > ShortcutProfile.CurrentSchemaVersion)
        {
            return Invalid("Profile schema version is not supported.");
        }

        var known = new Dictionary<string, HotkeyGesture>(StringComparer.OrdinalIgnoreCase);
        var ignored = new List<string>();

        foreach (var (actionId, gesture) in profile.Shortcuts)
        {
            if (!_toolRegistry.Contains(actionId))
            {
                ignored.Add(actionId);
                continue;
            }

            known[actionId] = gesture.IsRetired ? HotkeyGesture.None : gesture;
        }

        var conflicts = ShortcutConflictDetector.DetectInternalConflicts(known);
        if (conflicts.Count > 0)
        {
            return new ShortcutProfileImportResult(
                IsValid: false,
                Shortcuts: known,
                Errors: conflicts.Select(conflict => $"Shortcut {conflict.Gesture} is duplicated.").ToArray(),
                IgnoredActionIds: ignored);
        }

        return new ShortcutProfileImportResult(
            IsValid: true,
            Shortcuts: known,
            Errors: Array.Empty<string>(),
            IgnoredActionIds: ignored);
    }

    private static ShortcutProfileImportResult Invalid(string error)
    {
        return new ShortcutProfileImportResult(
            IsValid: false,
            Shortcuts: new Dictionary<string, HotkeyGesture>(),
            Errors: [error],
            IgnoredActionIds: Array.Empty<string>());
    }
}
