using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;

namespace Vitra.App;

/// <summary>Windows things: administrator rights, autostart without a UAC prompt at login, crash log.</summary>
public static class Platform
{
    private const string TaskName = "NemeSIS Sentinel";

    public static string ExePath => Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "NemeSIS Sentinel.exe");
    public static string ExeFolder => Path.GetDirectoryName(ExePath) ?? AppContext.BaseDirectory;

    public static bool IsAdministrator
    {
        get
        {
            if (!OperatingSystem.IsWindows()) return false;
            using var id = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }
    }

    public static void RestartElevated()
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            Process.Start(new ProcessStartInfo(ExePath) { UseShellExecute = true, Verb = "runas", Arguments = "--elevated" });
            Environment.Exit(0);
        }
        catch (Win32Exception) { }
    }

    /// <summary>Autostart as a scheduled task with highest rights: Sentinel starts as administrator at
    /// login (so all sensors work) without a UAC prompt each time.</summary>
    public static bool AutostartEnabled => OperatingSystem.IsWindows() && Schtasks($"/Query /TN \"{TaskName}\"", false) == 0;

    public static bool SetAutostart(bool on)
    {
        if (!OperatingSystem.IsWindows()) return false;
        string args = on
            ? $"/Create /F /TN \"{TaskName}\" /SC ONLOGON /RL HIGHEST /DELAY 0000:10 /TR \"\\\"{ExePath}\\\"\""
            : $"/Delete /F /TN \"{TaskName}\"";
        return Schtasks(args, !IsAdministrator) == 0;
    }

    private static int Schtasks(string args, bool elevate)
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks.exe", args) { CreateNoWindow = true, UseShellExecute = elevate, WindowStyle = ProcessWindowStyle.Hidden };
            if (elevate) psi.Verb = "runas";
            using var p = Process.Start(psi);
            if (p == null) return -1;
            p.WaitForExit(15000);
            return p.ExitCode;
        }
        catch { return -1; }
    }

    public static void Log(Exception? e, string kind)
    {
        if (e == null) return;
        try
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NemeSIS Sentinel");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "vitra-crash.log");
            if (File.Exists(path) && new FileInfo(path).Length > 512 * 1024) File.Move(path, path + ".old", true);
            File.AppendAllText(path, $"=== {DateTimeOffset.Now:O} · NemeSIS Sentinel {typeof(Platform).Assembly.GetName().Version?.ToString(3)} · {kind}\n{e}\n\n");
        }
        catch { }
    }
}
