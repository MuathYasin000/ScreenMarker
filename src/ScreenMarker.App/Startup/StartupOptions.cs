namespace ScreenMarker.App.Startup;

internal sealed record StartupOptions(bool IsSmokeTest)
{
    public static StartupOptions Parse(IEnumerable<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        var isSmokeTest = arguments.Any(argument =>
            string.Equals(argument, "--smoke-test", StringComparison.OrdinalIgnoreCase));

        return new StartupOptions(isSmokeTest);
    }
}
