using Microsoft.Win32;

namespace NetMonitor;

public static class AutoStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "NetMonitor";

    public static bool IsEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(AppName) is string s && !string.IsNullOrEmpty(s);
        }
        catch
        {
            return false;
        }
    }

    public static void Apply(bool enabled)
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (enabled)
            {
                key?.SetValue(AppName, $"\"{Application.ExecutablePath}\"");
            }
            else
            {
                key?.DeleteValue(AppName, false);
            }
        }
        catch
        {
            // Ignore registry errors.
        }
    }
}