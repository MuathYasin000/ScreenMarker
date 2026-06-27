using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.Infrastructure.Profiles;

public sealed record ShortcutProfileImportResult(
    bool IsValid,
    IReadOnlyDictionary<string, HotkeyGesture> Shortcuts,
    IReadOnlyList<string> Errors,
    IReadOnlyList<string> IgnoredActionIds);
