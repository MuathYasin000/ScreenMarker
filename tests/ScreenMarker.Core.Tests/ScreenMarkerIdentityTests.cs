using ScreenMarker.Core.Application;

namespace ScreenMarker.Core.Tests;

public sealed class ScreenMarkerIdentityTests
{
    [Fact]
    public void Current_IdentifiesScreenMarker()
    {
        var identity = ScreenMarkerIdentity.Current;

        Assert.Equal("ScreenMarker", identity.ProductName);
        Assert.Equal("ScreenMarker", identity.CompanyName);
        Assert.Equal("ScreenMarker", identity.SettingsDirectoryName);
        Assert.Equal("0.1.0", identity.DisplayVersion);
    }
}
