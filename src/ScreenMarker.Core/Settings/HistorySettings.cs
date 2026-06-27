namespace ScreenMarker.Core.Settings;

public sealed record HistorySettings
{
    public int MaximumUndoActions { get; init; } = 200;
}
