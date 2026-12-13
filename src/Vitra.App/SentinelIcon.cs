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
            if (ExtractIconEx(Platform.ExePath, 0, out var big, out var small, 1) != 1) return;
            if (big != 0) SendMessage(handle.Handle, 0x0080, 1, big);
            if (small != 0) SendMessage(handle.Handle, 0x0080, 0, small);
            window.Closed += (_, _) =>
            {
                if (big != 0) DestroyIcon(big);
                if (small != 0 && small != big) DestroyIcon(small);
            };
        };
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern uint ExtractIconEx(string file, int index, out nint big, out nint small, uint count);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint SendMessage(nint hwnd, uint msg, nint wParam, nint lParam);
    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(nint icon);
}
