using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Platform;

namespace Vitra.App;

internal static class SentinelIcon
{
    public static WindowIcon Load()
    {
        using var stream = AssetLoader.Open(new Uri("avares://Sentinel/Assets/nemesis-256.png"));
        return new WindowIcon(stream);
    }

    public static void Apply(Window window)
    {
        window.Icon = Load();
        if (!OperatingSystem.IsWindows()) return;
        // Give the native taskbar and caption their own appropriately sized icon handles.
        window.Opened += (_, _) =>
        {
            var handle = window.TryGetPlatformHandle();
            if (handle?.HandleDescriptor != "HWND" || handle.Handle == 0) return;
            var (big, small) = Handles();
            if (big != 0)
            {
                SendMessage(handle.Handle, 0x0080, 1, big);               // WM_SETICON, ICON_BIG
                SetClassLongPtr(handle.Handle, -14, big);                 // GCLP_HICON
            }
            if (small != 0)
            {
                SendMessage(handle.Handle, 0x0080, 0, small);             // WM_SETICON, ICON_SMALL
                SetClassLongPtr(handle.Handle, -34, small);               // GCLP_HICONSM
            }
        };
    }

    private static nint bigIcon, smallIcon;

    /// <summary>
    /// Icon handles for the whole run of the app (never destroyed, the window class keeps them).
    /// Sentinel normally runs as administrator; the taskbar (Explorer, not elevated) may not ask an elevated
    /// window for its icon, so it reads the window class icon instead, which therefore has to be ours as well.
    /// </summary>
    private static (nint Big, nint Small) Handles()
    {
        if (bigIcon != 0 || smallIcon != 0) return (bigIcon, smallIcon);
        // the icons of the exe; if Windows cannot read them (a copied or freshly unpacked exe, a stale icon cache),
        // the NemeSIS logo is made into icons directly, so the taskbar never falls back to the blank window
        if (ExtractIconEx(Platform.ExePath, 0, out var eb, out var es, 1) == 1) { bigIcon = eb; smallIcon = es; }
        if (bigIcon == 0) bigIcon = FromLogo(GetSystemMetrics(11), GetSystemMetrics(12));      // SM_CXICON, SM_CYICON
        if (smallIcon == 0) smallIcon = FromLogo(GetSystemMetrics(49), GetSystemMetrics(50));  // SM_CXSMICON, SM_CYSMICON
        return (bigIcon, smallIcon);
    }

    /// <summary>An icon handle of the given size made from the logo PNG (Windows reads PNG icon data since Vista).</summary>
    private static nint FromLogo(int w, int h)
    {
        try
        {
            using var stream = AssetLoader.Open(new Uri("avares://Sentinel/Assets/nemesis-256.png"));
            using var ms = new MemoryStream(); stream.CopyTo(ms); var png = ms.ToArray();
            return CreateIconFromResourceEx(png, (uint)png.Length, true, 0x00030000, w, h, 0);
        }
        catch { return 0; }
    }

    [DllImport("user32.dll")]
    private static extern nint CreateIconFromResourceEx(byte[] data, uint size, bool icon, uint version, int cx, int cy, uint flags);
    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int index);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string file, int index, out nint big, out nint small, uint count);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint SendMessage(nint hwnd, uint msg, nint wParam, nint lParam);
    [DllImport("user32.dll", EntryPoint = "SetClassLongPtrW")]
    private static extern nint SetClassLongPtr(nint hwnd, int index, nint value);
}
