using System.Diagnostics;
using System.Security.Principal;
using Microsoft.Win32;

namespace ThermalPeek.Core;

public static class SystemIntegration
{
    const string TaskName = "ThermalPeek";

    public static bool IsAdmin { get; } = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);

    public static string ExePath => Environment.ProcessPath ?? "";

    // Windows dark / light (apps and the taskbar have separate switches)
    public static bool AppsLight => ReadPersonalize("AppsUseLightTheme");
    public static bool TaskbarLight => ReadPersonalize("SystemUsesLightTheme");

    static bool ReadPersonalize(string name)
    {
        using var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
        return k?.GetValue(name) is int v && v != 0;
    }

    // ---- Autostart ----
    // A Run-key entry can't start an elevated app without a UAC prompt; a scheduled task with
    // "highest privileges" can, so autostart is a logon task.

    public static bool AutostartEnabled => Schtasks($"/Query /TN \"{TaskName}\"") == 0;

    public static bool SetAutostart(bool on) => on
        ? Schtasks($"/Create /F /TN \"{TaskName}\" /SC ONLOGON /RL HIGHEST /DELAY 0000:15 /TR \"\\\"{ExePath}\\\"\"") == 0
        : Schtasks($"/Delete /F /TN \"{TaskName}\"") == 0;

    static int Schtasks(string args)
    {
        try
        {
            using var p = Process.Start(new ProcessStartInfo("schtasks.exe", args)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            })!;
            p.WaitForExit(10_000);
            return p.ExitCode;
        }
        catch (Exception)
        {
            return -1;
        }
    }

    // Relaunch elevated. Returns false when the user cancelled the UAC prompt.
    public static bool RelaunchAsAdmin()
    {
        try
        {
            Process.Start(new ProcessStartInfo(ExePath, "--elevated") { UseShellExecute = true, Verb = "runas" });
            return true;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
