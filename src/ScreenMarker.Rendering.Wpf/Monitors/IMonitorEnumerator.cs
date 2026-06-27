namespace ScreenMarker.Rendering.Wpf.Monitors;

public interface IMonitorEnumerator
{
    IReadOnlyList<DisplayMonitor> GetMonitors();
}
