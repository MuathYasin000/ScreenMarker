using ScreenMarker.Core.Application;

namespace ScreenMarker.Infrastructure.Storage;

public interface IUserDataPathProvider
{
    string GetApplicationDataDirectory(ScreenMarkerIdentity screenMarkerIdentity);
}
