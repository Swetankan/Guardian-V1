using System.Diagnostics;
using Microsoft.Win32;

namespace MT7921Guardian.UI;

public static class WindowsStartupRegistration
{
    private const string LegacyRunKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
    private const string LegacyValueName = "MT7921Guardian";
    private const string TaskName = "MT7921 Guardian Desktop";

    public static void EnsureRegistered()
    {
        var executable = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executable) || !System.IO.Path.GetFileName(executable).Equals("MT7921Guardian.exe", StringComparison.OrdinalIgnoreCase)) return;

        using (var key = Registry.CurrentUser.CreateSubKey(LegacyRunKey, writable: true)) key?.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        using var process = Process.Start(new ProcessStartInfo("schtasks.exe", $"/Create /TN \"{TaskName}\" /SC ONLOGON /RL HIGHEST /TR \"\\\"{executable}\\\"\" /F") { UseShellExecute = false, CreateNoWindow = true });
        process?.WaitForExit(10_000);
    }
}
