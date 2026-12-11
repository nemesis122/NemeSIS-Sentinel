using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Vitra.Core;

namespace Vitra.App;

/// <summary>The borderless window that holds the sidebar or bar on the chosen monitor and edge.</summary>
public sealed class SidebarWindow : Window
{
    private VitraSettings settings;
    private bool reserved, covered;
    private PixelPoint target;
    public GlassView View { get; }

    public SidebarWindow(VitraSettings s)
    {
        settings = s;
        Title = "NemeSIS Sentinel";
        SystemDecorations = SystemDecorations.None;
        CanResize = false;
        ShowInTaskbar = false;
        ShowActivated = false;
        Background = Brushes.Transparent;
        TransparencyLevelHint = new[] { WindowTransparencyLevel.Transparent };
        try { Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Sentinel/Assets/vitra.ico"))); } catch { }
        View = new GlassView(s);
        Content = View;
        ScalingChanged += (_, _) => Place();
        Opened += (_, _) => Place();
        Resized += (_, _) => Dispatcher.UIThread.Post(() => { if (Position != target) Position = target; }, DispatcherPriority.Background);
    }

    public void Apply(VitraSettings s)
    {
        settings = s;
        // a dashboard over the whole monitor stays behind other windows, otherwise it would lock the monitor
        Topmost = s.Topmost && !s.Fullscreen;
        View.Apply(s);
        Place();
    }

    private void Place()
    {
        var all = Screens.All;
        if (all.Count == 0) { Width = settings.Width; Height = 900; return; }
        Screen screen = all[Math.Clamp(settings.Screen, 0, all.Count - 1)];
        double scaling = screen.Scaling;
        PixelRect work = screen.WorkingArea, bounds = screen.Bounds;
        nint hwnd = TryGetPlatformHandle()?.Handle ?? 0;
        int x, y, w, h;
        if (settings.Fullscreen)
        {
            (x, y, w, h) = (work.X, work.Y, work.Width, work.Height);
            if (reserved && hwnd != 0 && OperatingSystem.IsWindows()) { AppBar.Release(hwnd); reserved = false; }
            Width = w / scaling; Height = h / scaling;
            Position = target = new PixelPoint(x, y);
            Dispatcher.UIThread.Post(() => { if (Position != target) Position = target; }, DispatcherPriority.Background);
            return;
        }
        if (settings.Horizontal)
        {
            w = work.Width;
            h = Math.Min(work.Height / 2, (int)Math.Round(settings.BarHeight * settings.BarRows * scaling));
            x = work.X;
            y = settings.Edge == Edge.Top ? work.Y : work.Bottom - h;
        }
        else
        {
            w = Math.Min((int)Math.Round(settings.Width * scaling), (int)(work.Width * 0.6));
            h = work.Height;
            x = settings.Edge == Edge.Right ? work.Right - w : work.X;
            y = work.Y;
        }
        if (OperatingSystem.IsWindows() && hwnd != 0)
        {
            if (settings.ReserveSpace)
            {
                if (settings.Horizontal) (x, y, w, h) = AppBar.Reserve(hwnd, settings.Edge, bounds.X, bounds.Y, bounds.Right, bounds.Bottom, h);
                else (x, y, w, h) = AppBar.Reserve(hwnd, settings.Edge, bounds.X, work.Y, bounds.Right, work.Bottom, w);
                reserved = true;
            }
            else if (reserved) { AppBar.Release(hwnd); reserved = false; }
        }
        Width = w / scaling;
        Height = h / scaling;
        Position = target = new PixelPoint(x, y);
        Dispatcher.UIThread.Post(() => { if (Position != target) Position = target; }, DispatcherPriority.Background);
    }

    // ---------------------------------------------------------------- full screen
    [StructLayout(LayoutKind.Sequential)] private struct Rect32 { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public Rect32 Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hWnd, out Rect32 rect);
    [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint hWnd, uint flags);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint hWnd, System.Text.StringBuilder name, int max);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hWnd, out uint processId);
    [DllImport("user32.dll")] private static extern bool IsZoomed(nint hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(nint hWnd, int command);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint hWnd, int index);

    /// <summary>Hides the sidebar while a game or video fills the monitor it is on (only that monitor),
    /// without taking the focus away. The animation rests while covered.</summary>
    public void CheckFullscreen()
    {
        if (!OperatingSystem.IsWindows()) return;
        nint own = TryGetPlatformHandle()?.Handle ?? 0;
        if (own == 0) return;
        bool full = false;
        try { full = FullscreenOnSameMonitor(own); } catch { }
        View.Resting = full;
        bool cover = settings.HideInFullscreen && full;
        if (cover != covered) { covered = cover; ShowWindow(own, cover ? 0 : 4); }
    }

    private static bool FullscreenOnSameMonitor(nint own)
    {
        nint fg = GetForegroundWindow();
        if (fg == 0 || fg == own) return false;
        GetWindowThreadProcessId(fg, out uint pid);
        if (pid == (uint)Environment.ProcessId) return false;
        var name = new System.Text.StringBuilder(64);
        GetClassName(fg, name, name.Capacity);
        if (name.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd") return false;
        nint mon = MonitorFromWindow(fg, 2);
        if (mon == 0 || mon != MonitorFromWindow(own, 2)) return false;
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(mon, ref info) || !GetWindowRect(fg, out Rect32 r)) return false;
        bool fills = r.Left <= info.Monitor.Left && r.Top <= info.Monitor.Top && r.Right >= info.Monitor.Right && r.Bottom >= info.Monitor.Bottom;
        bool caption = ((long)GetWindowLongPtr(fg, -16) & 0x00C00000) == 0x00C00000;
        return fills && !(caption && IsZoomed(fg));
    }

    public void Release()
    {
        nint hwnd = TryGetPlatformHandle()?.Handle ?? 0;
        if (reserved && hwnd != 0 && OperatingSystem.IsWindows()) AppBar.Release(hwnd);
        reserved = false;
    }

    protected override void OnClosed(EventArgs e) { Release(); base.OnClosed(e); }
}
