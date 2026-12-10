using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Vitra.App;

/// <summary>The PawnIO driver (pawnio.eu). LibreHardwareMonitor needs it for CPU, mainboard, fan and voltage
/// sensors. Its authors want people to install it themselves, so Sentinel never installs it on its own: it
/// shows a hint, and a click downloads the official, signed installer and opens it.</summary>
public static class PawnIo
{
    public const string SetupUrl = "https://github.com/namazso/PawnIO.Setup/releases/latest/download/PawnIO_setup.exe";
    public const string Website = "https://pawnio.eu";
    private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\PawnIO";

    private static string? cached; private static DateTime cachedAt;
    /// <summary>The installed version ("2.2.0"), "installed" when it gives none, or null when PawnIO is missing.</summary>
    public static string? Version
    {
        get
        {
            if (!OperatingSystem.IsWindows()) return null;
            if (DateTime.UtcNow - cachedAt < TimeSpan.FromSeconds(5)) return cached;
            cachedAt = DateTime.UtcNow;
            try
            {
                using var hk = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = hk.OpenSubKey(UninstallKey);
                cached = key == null ? null : (key.GetValue("DisplayVersion") as string is { Length: > 0 } v ? v : "installed");
            }
            catch { cached = null; }
            return cached;
        }
    }
    public static bool Installed => Version != null;
    public static void Forget() => cachedAt = DateTime.MinValue;

    public static bool Busy { get; private set; }

    /// <summary>Downloads the official installer, checks its Windows signature and opens it (Windows asks for
    /// administrator rights). Returns null when PawnIO is installed afterwards, otherwise a short reason.</summary>
    public static async Task<string?> InstallAsync()
    {
        if (!OperatingSystem.IsWindows()) return "Only on Windows";
        if (Busy) return "The installer is already open";
        Busy = true;
        try
        {
            string dir = Path.Combine(Path.GetTempPath(), "NemeSIS Sentinel");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "PawnIO_setup.exe");
            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(2) })
            {
                http.DefaultRequestHeaders.UserAgent.ParseAdd("NemeSIS-Sentinel");
                byte[] data = await http.GetByteArrayAsync(SetupUrl);
                if (data.Length < 100_000) return "Download incomplete";
                await File.WriteAllBytesAsync(file, data);
            }
            if (!SignatureValid(file)) { TryDelete(file); return "The downloaded installer has no valid signature – not started"; }
            using (var p = Process.Start(new ProcessStartInfo(file) { UseShellExecute = true, Verb = "runas", WorkingDirectory = dir }))
                if (p != null) await p.WaitForExitAsync();
            TryDelete(file);
            Forget();
            return Installed ? null : "PawnIO was not installed";
        }
        catch (System.ComponentModel.Win32Exception) { return "Cancelled"; }
        catch (HttpRequestException) { return "No connection to GitHub"; }
        catch (TaskCanceledException) { return "Download took too long"; }
        catch (Exception e) { Platform.Log(e, "pawnio"); return e.Message; }
        finally { Busy = false; }
    }

    public static void OpenWebsite()
    {
        try { Process.Start(new ProcessStartInfo(Website) { UseShellExecute = true }); } catch { }
    }

    private static void TryDelete(string f) { try { File.Delete(f); } catch { } }

    // ---------------------------------------------------------------- Authenticode check (WinVerifyTrust)
    private static bool SignatureValid(string file)
    {
        var fileInfo = new WINTRUST_FILE_INFO { cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(), pcwszFilePath = file };
        IntPtr pFile = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
        try
        {
            Marshal.StructureToPtr(fileInfo, pFile, false);
            var data = new WINTRUST_DATA
            {
                cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(), dwUIChoice = 2 /* none */, fdwRevocationChecks = 0,
                dwUnionChoice = 1 /* file */, pFile = pFile, dwStateAction = 0, dwProvFlags = 0x00000080 /* revocation check: cache only */,
            };
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"); // WINTRUST_ACTION_GENERIC_VERIFY_V2
            return WinVerifyTrust(IntPtr.Zero, ref action, ref data) == 0;
        }
        catch { return false; }
        finally { Marshal.FreeHGlobal(pFile); }
    }

    [DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
    private static extern int WinVerifyTrust(IntPtr hwnd, ref Guid action, ref WINTRUST_DATA data);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WINTRUST_FILE_INFO { public uint cbStruct; public string pcwszFilePath; public IntPtr hFile; public IntPtr pgKnownSubject; }

    [StructLayout(LayoutKind.Sequential)]
    private struct WINTRUST_DATA
    {
        public uint cbStruct; public IntPtr pPolicyCallbackData; public IntPtr pSIPClientData; public uint dwUIChoice; public uint fdwRevocationChecks;
        public uint dwUnionChoice; public IntPtr pFile; public uint dwStateAction; public IntPtr hWVTStateData; public IntPtr pwszURLReference;
        public uint dwProvFlags; public uint dwUIContext; public IntPtr pSignatureSettings;
    }
}
