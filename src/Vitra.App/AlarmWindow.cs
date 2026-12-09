using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Vitra.App;

/// <summary>Small notice in the corner of the monitor when the overheat alarm goes off. Closes by itself
/// after 12 seconds or on a click.</summary>
public sealed class AlarmWindow : Window
{
    public AlarmWindow(string text, int limit, int seconds)
    {
        Title = "NemeSIS Sentinel · Overheating";
        SystemDecorations = SystemDecorations.None;
        CanResize = false; ShowInTaskbar = false; ShowActivated = false; Topmost = true;
        Width = 360; SizeToContent = SizeToContent.Height;
        Background = new SolidColorBrush(Color.Parse("#14080A"));
        try { Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://Sentinel/Assets/vitra.ico"))); } catch { }
        Image? logo = null;
        try { logo = new Image { Source = new Bitmap(AssetLoader.Open(new Uri("avares://Sentinel/Assets/nemesis-256.png"))), Width = 40, Height = 40 }; } catch { }
        var texts = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, Children =
        {
            new TextBlock { Text = "Overheating", FontSize = 13, FontWeight = FontWeight.SemiBold, Foreground = new SolidColorBrush(Color.Parse("#FF6B6B")) },
            new TextBlock { Text = text, FontSize = 24, FontWeight = FontWeight.Bold, Foreground = Brushes.White },
            new TextBlock { Text = $"At or above {limit} °C for {seconds} s · NemeSIS Sentinel", FontSize = 11.5, Foreground = new SolidColorBrush(Color.Parse("#C9A9A9")), TextWrapping = TextWrapping.Wrap },
        } };
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14 };
        if (logo != null) row.Children.Add(logo);
        row.Children.Add(texts);
        Content = new Border { BorderBrush = new SolidColorBrush(Color.Parse("#FF2E2E")), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(12), Padding = new Thickness(16, 14), Child = row };
        PointerPressed += (_, _) => Close();
        Opened += (_, _) => Place();
        DispatcherTimer.RunOnce(() => { if (IsVisible) Close(); }, TimeSpan.FromSeconds(12));
    }

    private void Place()
    {
        var screen = Screens.Primary ?? Screens.All.FirstOrDefault();
        if (screen == null) return;
        var work = screen.WorkingArea; double sc = screen.Scaling;
        int w = (int)(Bounds.Width * sc), h = (int)(Bounds.Height * sc), m = (int)(18 * sc);
        Position = new PixelPoint(work.Right - w - m, work.Bottom - h - m);
    }

    [DllImport("user32.dll")] private static extern bool MessageBeep(uint type);
    /// <summary>The Windows warning sound.</summary>
    public static void Sound() { try { if (OperatingSystem.IsWindows()) MessageBeep(0x30); } catch { } }
}
