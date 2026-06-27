namespace ScreenMarker.Core.Settings;

public sealed record BehaviorSettings
{
    public bool StartWithWindows { get; init; }

    public bool LaunchMinimized { get; init; }

    public bool MinimizeToTray { get; init; } = true;

    public bool AutoSaveSettings { get; init; } = true;
}
