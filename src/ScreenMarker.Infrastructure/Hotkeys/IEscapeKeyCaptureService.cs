namespace ScreenMarker.Infrastructure.Hotkeys;

public interface IEscapeKeyCaptureService : IDisposable
{
    event EventHandler? EscapePressed;

    bool IsEnabled { get; }

    bool TrySetEnabled(bool isEnabled);
}
