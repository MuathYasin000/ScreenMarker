namespace ScreenMarker.Infrastructure.Startup;

public interface IStartupRegistrationService
{
    string RunValueName { get; }

    StartupRegistrationState GetState(string executablePath);

    void Apply(bool startWithWindows, string executablePath);
}
