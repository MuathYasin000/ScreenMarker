namespace ScreenMarker.Core.Application;

public sealed record ScreenMarkerIdentity(
    string ProductName,
    string CompanyName,
    string SettingsDirectoryName,
    Version Version)
{
    public static ScreenMarkerIdentity Current { get; } = new(
        ProductName: "ScreenMarker",
        CompanyName: "ScreenMarker",
        SettingsDirectoryName: "ScreenMarker",
        Version: new Version(0, 1, 0, 0));

    public string DisplayVersion => Version.ToString(fieldCount: 3);
}
