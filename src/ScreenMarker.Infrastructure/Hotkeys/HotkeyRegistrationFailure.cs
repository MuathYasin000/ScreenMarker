using ScreenMarker.Core.Hotkeys;

namespace ScreenMarker.Infrastructure.Hotkeys;

public sealed record HotkeyRegistrationFailure(string ActionId, HotkeyGesture Gesture, string Message);
