namespace ScreenMarker.Core.Hotkeys;

public sealed record ShortcutConflict(string FirstActionId, string SecondActionId, HotkeyGesture Gesture);
