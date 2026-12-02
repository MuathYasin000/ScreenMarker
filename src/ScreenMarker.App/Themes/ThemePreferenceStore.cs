using Microsoft.Win32;
using System.IO;
using System.Security;

namespace ScreenMarker.App.Themes;

internal static class ThemePreferenceStore
{
    private const string RegistryPath = @"Software\ScreenMarker";
    private const string AccentValue = "UseWindowsAccent";

    public static bool ReadUseWindowsAccent()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegistryPath);
            return key?.GetValue(AccentValue) is 1;
        }
        catch (Exception exception) when (IsRegistryFailure(exception))
        {
            return false;
        }
    }

    public static bool TryWriteUseWindowsAccent(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RegistryPath);
            if (key is null)
            {
                return false;
            }

            key.SetValue(AccentValue, enabled ? 1 : 0, RegistryValueKind.DWord);
            return true;
        }
        catch (Exception exception) when (IsRegistryFailure(exception))
        {
            return false;
        }
    }

    private static bool IsRegistryFailure(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or SecurityException;
}
