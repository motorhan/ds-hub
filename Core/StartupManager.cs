using Microsoft.Win32;

namespace DS4Hub.Core;

public static class StartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppKeyName = "DSHub";
    private const string LegacyAppKeyName = "DS4Hub";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            return key?.GetValue(AppKeyName) is string val && !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    public static void SetEnabled(bool enable, string? exePathOverride = null)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key == null) return;
            key.DeleteValue(LegacyAppKeyName, throwOnMissingValue: false);
            if (enable)
            {
                string? exePath = string.IsNullOrWhiteSpace(exePathOverride) ? Environment.ProcessPath : exePathOverride;
                if (!string.IsNullOrEmpty(exePath))
                    key.SetValue(AppKeyName, $"\"{exePath}\" --minimized");
            }
            else
            {
                key.DeleteValue(AppKeyName, throwOnMissingValue: false);
            }
        }
        catch { }
    }
}
