using ScreenMarker.Core.Application;
using ScreenMarker.Infrastructure.Storage;

namespace ScreenMarker.Infrastructure.Settings;

public sealed class SettingsPathProvider
{
    private readonly IUserDataPathProvider _userDataPathProvider;
    private readonly ScreenMarkerIdentity _identity;

    public SettingsPathProvider(IUserDataPathProvider userDataPathProvider, ScreenMarkerIdentity identity)
    {
        _userDataPathProvider = userDataPathProvider;
        _identity = identity;
    }

    public string SettingsDirectory => _userDataPathProvider.GetApplicationDataDirectory(_identity);

    public string SettingsFilePath => Path.Combine(SettingsDirectory, "settings.json");

    public string BackupFilePath => Path.Combine(SettingsDirectory, "settings.backup.json");
}
