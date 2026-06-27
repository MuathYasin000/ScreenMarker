namespace ScreenMarker.Core.Settings;

public sealed record NotebookSettings
{
    public bool Enabled { get; init; }

    public string ThemeId { get; init; } = "ruled";

    public bool PreserveDrawingsWhenExiting { get; init; } = true;
}
