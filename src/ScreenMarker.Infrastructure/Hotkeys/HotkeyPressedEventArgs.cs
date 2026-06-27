namespace ScreenMarker.Infrastructure.Hotkeys;

public sealed class HotkeyPressedEventArgs : EventArgs
{
    public HotkeyPressedEventArgs(string actionId)
    {
        ActionId = actionId;
    }

    public string ActionId { get; }
}
