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

    /// <summary>Starts a fresh copy with the same rights and closes this one.</summary>
    public static void Restart()
    {
        try { Process.Start(new ProcessStartInfo(ExePath) { UseShellExecute = false, Arguments = "--elevated" }); } catch { }
        Environment.Exit(0);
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

    // ---------------------------------------------------------------- administrator without a prompt
    private const string AdminTask = "NemeSIS Sentinel (administrator)";

    /// <summary>True when the task that starts Sentinel as administrator exists.</summary>
    public static bool AdminTaskExists => OperatingSystem.IsWindows() && Schtasks($"/Query /TN \"{AdminTask}\"", false) == 0;

    /// <summary>Creates or refreshes (path may have changed) the task that starts Sentinel as administrator
    /// on demand. Only works while running as administrator.</summary>
    public static void EnsureAdminTask()
    {
        if (!OperatingSystem.IsWindows() || !IsAdministrator) return;
        Schtasks($"/Create /F /TN \"{AdminTask}\" /SC ONCE /SD 01/01/2000 /ST 00:00 /RL HIGHEST /TR \"\\\"{ExePath}\\\" --elevated\"", false);
    }

    public static void RemoveAdminTask()
    {
        if (!OperatingSystem.IsWindows()) return;
        if (AdminTaskExists) Schtasks($"/Delete /F /TN \"{AdminTask}\"", !IsAdministrator);
    }

    /// <summary>Starts the administrator copy through the task (no UAC prompt). False when that did not work.</summary>
    /// <summary>Runs the administrator task, but only if it starts this very exe: a task left behind by another copy
    /// (an older version in another folder) would start that copy instead.</summary>
    public static bool RunAdminTask() => OperatingSystem.IsWindows() && AdminTaskExists && TaskStartsThisExe(AdminTask) && Schtasks($"/Run /TN \"{AdminTask}\"", false) == 0;

    /// <summary>True when the scheduled task's command is this exe (compared on the task's XML).</summary>
    public static bool TaskStartsThisExe(string task)
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks.exe", $"/Query /TN \"{task}\" /XML") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, WindowStyle = ProcessWindowStyle.Hidden };
            using var p = Process.Start(psi); if (p == null) return false;
            string xml = p.StandardOutput.ReadToEnd(); p.WaitForExit(15000);
            string path = ExePath, esc = System.Security.SecurityElement.Escape(path) ?? path;
            return xml.Contains(path, StringComparison.OrdinalIgnoreCase) || xml.Contains(esc, StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    /// <summary>Moves the autostart to this exe if it still points at another copy (needs administrator rights).</summary>
    public static void FixAutostartPath()
    {
        if (OperatingSystem.IsWindows() && IsAdministrator && AutostartEnabled && !TaskStartsThisExe(TaskName)) SetAutostart(true);
    }

    /// <summary>Starts an administrator copy with the UAC prompt. False when the user said no.</summary>
    public static bool TryStartElevated()
    {
        if (!OperatingSystem.IsWindows()) return false;
        try { Process.Start(new ProcessStartInfo(ExePath) { UseShellExecute = true, Verb = "runas", Arguments = "--elevated" }); return true; }
        catch (Win32Exception) { return false; }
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
