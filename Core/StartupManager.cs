using System.IO;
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
            if (key?.GetValue(AppKeyName) is not string val || string.IsNullOrWhiteSpace(val))
                return false;

            string trimmed = val.Trim();
            string exePath;
            if (trimmed.StartsWith('"'))
            {
                int endQuote = trimmed.IndexOf('"', 1);
                exePath = endQuote > 1 ? trimmed[1..endQuote] : trimmed.Trim('"');
            }
            else
            {
                int space = trimmed.IndexOf(' ');
                exePath = space > 0 ? trimmed[..space] : trimmed;
            }
            return File.Exists(exePath);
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
