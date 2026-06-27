using ScreenMarker.Core.Application;
using ScreenMarker.Infrastructure.Storage;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class UserDataPathProviderTests
{
    [Fact]
    public void GetApplicationDataDirectory_UsesCompanyAndSettingsDirectory()
    {
        var provider = new UserDataPathProvider(@"C:\Users\Test\AppData\Local");
        var identity = new ScreenMarkerIdentity(
            ProductName: "Example",
            CompanyName: "ExampleCompany",
            SettingsDirectoryName: "ExampleProduct",
            Version: new Version(1, 2, 3));

        var path = provider.GetApplicationDataDirectory(identity);

        Assert.Equal(@"C:\Users\Test\AppData\Local\ExampleCompany\ExampleProduct", path);
    }
}
