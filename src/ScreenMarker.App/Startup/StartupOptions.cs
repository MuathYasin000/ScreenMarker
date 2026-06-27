namespace ScreenMarker.App.Startup;

internal sealed record StartupOptions(bool IsSmokeTest, bool IsOverlaySmokeTest, bool IsNotebookSmokeTest)
{
    public bool IsAutomatedSmokeTest => IsSmokeTest || IsOverlaySmokeTest || IsNotebookSmokeTest;

    public static StartupOptions Parse(IEnumerable<string> arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        var argumentSet = arguments.ToHashSet(StringComparer.OrdinalIgnoreCase);

        return new StartupOptions(
            IsSmokeTest: argumentSet.Contains("--smoke-test"),
            IsOverlaySmokeTest: argumentSet.Contains("--overlay-smoke-test"),
            IsNotebookSmokeTest: argumentSet.Contains("--notebook-smoke-test"));
    }
}
