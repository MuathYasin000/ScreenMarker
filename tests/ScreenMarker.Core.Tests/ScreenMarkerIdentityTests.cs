using ScreenMarker.Core.Application;

namespace ScreenMarker.Core.Tests;

public sealed class ScreenMarkerIdentityTests
{
    [Fact]
    public void Current_IdentifiesMarkioWithLegacySettingsKeys()
    {
        var identity = ScreenMarkerIdentity.Current;

        Assert.Equal("Markio", ScreenMarkerIdentity.DisplayName);
        Assert.Equal("ScreenMarker", identity.ProductName);
        Assert.Equal("ScreenMarker", identity.CompanyName);
        Assert.Equal("ScreenMarker", identity.SettingsDirectoryName);
        Assert.Equal("1.0.0", identity.DisplayVersion);
    }
}
