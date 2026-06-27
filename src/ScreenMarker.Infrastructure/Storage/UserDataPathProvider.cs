using ScreenMarker.Core.Application;

namespace ScreenMarker.Infrastructure.Storage;

public sealed class UserDataPathProvider : IUserDataPathProvider
{
    private readonly string _localApplicationDataRoot;

    public UserDataPathProvider()
        : this(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData))
    {
    }

    public UserDataPathProvider(string localApplicationDataRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(localApplicationDataRoot);
        _localApplicationDataRoot = localApplicationDataRoot;
    }

    public string GetApplicationDataDirectory(ScreenMarkerIdentity screenMarkerIdentity)
    {
        ArgumentNullException.ThrowIfNull(screenMarkerIdentity);

        return Path.Combine(_localApplicationDataRoot, screenMarkerIdentity.CompanyName, screenMarkerIdentity.SettingsDirectoryName);
    }
}
