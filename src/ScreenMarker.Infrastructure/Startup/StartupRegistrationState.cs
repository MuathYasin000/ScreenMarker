namespace ScreenMarker.Infrastructure.Startup;

public sealed record StartupRegistrationState(
    bool IsRegistered,
    bool PointsToExecutable,
    string? RegisteredCommand);
