using ScreenMarker.Core.Application;

namespace ScreenMarker.Infrastructure.Startup;

public sealed class StartupRegistrationService : IStartupRegistrationService
{
    private const string MinimizedArgument = "--minimized";
    private readonly IStartupRegistry _registry;

    public StartupRegistrationService(IStartupRegistry registry, ScreenMarkerIdentity identity)
    {
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        ArgumentNullException.ThrowIfNull(identity);
        RunValueName = identity.ProductName;
    }

    public string RunValueName { get; }

    public StartupRegistrationState GetState(string executablePath)
    {
        var normalizedExecutablePath = NormalizeExecutablePath(executablePath);
        var command = _registry.GetValue(RunValueName);
        if (string.IsNullOrWhiteSpace(command))
        {
            return new StartupRegistrationState(IsRegistered: false, PointsToExecutable: false, RegisteredCommand: null);
        }

        var registeredExecutable = TryExtractExecutablePath(command);
        var pointsToExecutable = registeredExecutable is not null
            && string.Equals(
                NormalizeExecutablePath(registeredExecutable),
                normalizedExecutablePath,
                StringComparison.OrdinalIgnoreCase);

        return new StartupRegistrationState(IsRegistered: true, pointsToExecutable, command);
    }

    public void Apply(bool startWithWindows, string executablePath)
    {
        if (startWithWindows)
        {
            _registry.SetValue(RunValueName, BuildRunCommand(executablePath));
            return;
        }

        _registry.DeleteValue(RunValueName);
    }

    public static string BuildRunCommand(string executablePath)
    {
        return $"\"{NormalizeExecutablePath(executablePath)}\" {MinimizedArgument}";
    }

    public static string? TryExtractExecutablePath(string? command)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            return null;
        }

        var trimmed = command.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        if (trimmed[0] == '"')
        {
            var closingQuote = trimmed.IndexOf('"', startIndex: 1);
            return closingQuote <= 1 ? null : trimmed[1..closingQuote];
        }

        var firstSpace = trimmed.IndexOf(' ');
        return firstSpace < 0 ? trimmed : trimmed[..firstSpace];
    }

    private static string NormalizeExecutablePath(string executablePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executablePath);
        return Path.GetFullPath(executablePath);
    }
}
