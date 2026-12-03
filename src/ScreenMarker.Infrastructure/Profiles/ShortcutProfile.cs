using ScreenMarker.Core.Application;
using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.Infrastructure.Profiles;

public sealed record ShortcutProfile
{
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;

    public string ProfileName { get; init; } = $"{ScreenMarkerIdentity.DisplayName} Shortcuts";

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public Dictionary<string, HotkeyGesture> Shortcuts { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
