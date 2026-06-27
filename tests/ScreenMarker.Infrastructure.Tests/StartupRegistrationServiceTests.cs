using ScreenMarker.Core.Application;
using ScreenMarker.Infrastructure.Startup;

namespace ScreenMarker.Infrastructure.Tests;

public sealed class StartupRegistrationServiceTests
{
    [Fact]
    public void BuildRunCommand_QuotesExecutablePathAndRequestsMinimizedLaunch()
    {
        var command = StartupRegistrationService.BuildRunCommand(@"C:\Program Files\ScreenMarker\ScreenMarker.exe");

        Assert.Equal("\"C:\\Program Files\\ScreenMarker\\ScreenMarker.exe\" --minimized", command);
    }

    [Fact]
    public void TryExtractExecutablePath_ReadsQuotedExecutableFromCommandLine()
    {
        var executable = StartupRegistrationService.TryExtractExecutablePath("\"C:\\Program Files\\ScreenMarker\\ScreenMarker.exe\" --minimized");

        Assert.Equal(@"C:\Program Files\ScreenMarker\ScreenMarker.exe", executable);
    }

    [Fact]
    public void Apply_WhenEnabled_WritesRunValue()
    {
        var registry = new InMemoryStartupRegistry();
        var service = new StartupRegistrationService(registry, ScreenMarkerIdentity.Current);

        service.Apply(startWithWindows: true, @"C:\Apps\ScreenMarker.exe");

        Assert.Equal("\"C:\\Apps\\ScreenMarker.exe\" --minimized", registry.GetValue("ScreenMarker"));
    }

    [Fact]
    public void Apply_WhenDisabled_RemovesRunValue()
    {
        var registry = new InMemoryStartupRegistry();
        var service = new StartupRegistrationService(registry, ScreenMarkerIdentity.Current);
        registry.SetValue("ScreenMarker", "\"C:\\Apps\\ScreenMarker.exe\" --minimized");

        service.Apply(startWithWindows: false, @"C:\Apps\ScreenMarker.exe");

        Assert.Null(registry.GetValue("ScreenMarker"));
    }

    [Fact]
    public void GetState_DetectsCurrentExecutableRegistration()
    {
        var registry = new InMemoryStartupRegistry();
        var service = new StartupRegistrationService(registry, ScreenMarkerIdentity.Current);
        registry.SetValue("ScreenMarker", "\"C:\\Apps\\ScreenMarker.exe\" --minimized");

        var state = service.GetState(@"C:\Apps\ScreenMarker.exe");

        Assert.True(state.IsRegistered);
        Assert.True(state.PointsToExecutable);
    }

    [Fact]
    public void GetState_DetectsStaleExecutableRegistration()
    {
        var registry = new InMemoryStartupRegistry();
        var service = new StartupRegistrationService(registry, ScreenMarkerIdentity.Current);
        registry.SetValue("ScreenMarker", "\"C:\\Old\\ScreenMarker.exe\" --minimized");

        var state = service.GetState(@"C:\Apps\ScreenMarker.exe");

        Assert.True(state.IsRegistered);
        Assert.False(state.PointsToExecutable);
    }

    private sealed class InMemoryStartupRegistry : IStartupRegistry
    {
        private readonly Dictionary<string, string> _values = new(StringComparer.OrdinalIgnoreCase);

        public string? GetValue(string valueName)
        {
            return _values.TryGetValue(valueName, out var value) ? value : null;
        }

        public void SetValue(string valueName, string command)
        {
            _values[valueName] = command;
        }

        public void DeleteValue(string valueName)
        {
            _values.Remove(valueName);
        }
    }
}
