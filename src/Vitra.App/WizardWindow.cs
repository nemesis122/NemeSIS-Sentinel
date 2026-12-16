using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Vitra.Core;
using Design = Vitra.Core.Design;

namespace Vitra.App;

/// <summary>First start only: three short questions (where, which style, how lively). "Skip" or closing the window
/// keeps the standard settings; "Start Sentinel" applies the answers. Users who already have settings never see it.</summary>
public sealed class WizardWindow : Window
{
    private static readonly IBrush Bg = Brush("#080B0F"), Card = Brush("#0D1217"), Edge = Brush("#1C232B"), Line = Brush("#232C36"),
        Soft = Brush("#9AA6B2"), Ink = Brush("#E8EDF2"), Gold = Brush("#E8B44A"), Dark = Brush("#1A1205"), Dot = Brush("#26303B");

    /// <summary>The style tiles of step 2: their name, a line under it and the designs that become favourites (the first one is shown).</summary>
    public static readonly (string Name, string Hint, string[] Designs)[] Styles =
    {
        ("Glass & Coolant", "Glassworks · 83 designs", new[] { "glassworks-direct-die", "glassworks-coolant-socket-block", "glassworks-instrument-damped-rotor" }),
        ("Water", "bubbles and levels", new[] { "bubble-column", "gas-bubbler" }),
        ("Mechanics", "gears, rotors, engines", new[] { "3d-cardan-gyroscope", "3d-spur-gearbox" }),
        ("Luxury 3D", "gold, brass, crystal", new[] { "lux-turbines", "lux-liquid-gyroscope" }),
        ("Real 3D", "glass, chrome, shadows", new[] { "3d-jet-turbine", "3d-liquid-fans" }),
        ("Aurora Glass", "northern lights", new[] { "aurora-helix", "aurora-coil" }),
        ("Originals", "one of a kind", new[] { "orig-aurora-ribbons", "orig-spiral-galaxy" }),
        ("RGB", "classic gamer look", new[] { "rgb-fans", "rgb-waterblock" }),
    };

    private readonly Controller controller;
    private readonly ContentControl body = new();
    private readonly StackPanel dots = new() { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock stepText = new() { FontSize = 13, Foreground = Soft, VerticalAlignment = VerticalAlignment.Center };
    private readonly Button back, next;

    // the answers
    public int Step { get; private set; }
    public Vitra.Core.Edge? Place { get; set; } = Vitra.Core.Edge.Right;
    public int Monitor { get; set; }
    public HashSet<int> Picked { get; } = new() { 0 };
    public string Tempo { get; set; } = "slow";
    public bool Autostart { get; set; } = true;
    public bool Warn { get; set; } = true;
    public bool HideInFullscreen { get; set; } = true;
    /// <summary>"Start Sentinel" was pressed (and the answers applied).</summary>
    public bool Finished { get; private set; }

    public WizardWindow(Controller controller)
    {
        this.controller = controller;
        var s = controller.Settings;
        Monitor = s.Screen; HideInFullscreen = s.HideInFullscreen;
        Title = "Welcome to NemeSIS Sentinel";
        Width = 1000; Height = 660; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Bg;
        SentinelIcon.Apply(this);

        var logo = new Image { Width = 28, Height = 28, Source = new Bitmap(AssetLoader.Open(new Uri("avares://Sentinel/Assets/nemesis-256.png"))) };
        var top = new DockPanel { Height = 56, Margin = new Thickness(22, 0) };
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center, Children = { stepText, dots } };
        DockPanel.SetDock(right, Dock.Right); top.Children.Add(right);
        top.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, VerticalAlignment = VerticalAlignment.Center, Children = { logo, Text("Welcome to NemeSIS Sentinel", 15, Ink, FontWeight.Bold) } });

        var skip = new Button { Content = "Skip – use the defaults", Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Soft, FontSize = 14, Padding = new Thickness(4) };
        skip.Click += (_, _) => Close();
        back = new Button { Content = "‹ Back", Padding = new Thickness(20, 10), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent, BorderThickness = new Thickness(1), BorderBrush = Brush("#2C3540"), Foreground = Ink, FontSize = 15 };
        back.Click += (_, _) => GoTo(Step - 1);
        next = new Button { Padding = new Thickness(22, 10), CornerRadius = new CornerRadius(10), Background = Gold, Foreground = Dark, FontWeight = FontWeight.SemiBold, FontSize = 15, BorderThickness = new Thickness(0) };
        next.Click += (_, _) => { if (Step < 2) GoTo(Step + 1); else Finish(); };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { back, next } };
        var foot = new DockPanel { Height = 76, Margin = new Thickness(30, 0) };
        DockPanel.SetDock(buttons, Dock.Right); foot.Children.Add(buttons);
        skip.VerticalAlignment = VerticalAlignment.Center; buttons.VerticalAlignment = VerticalAlignment.Center;
        foot.Children.Add(new Panel { Children = { skip } });

        var root = new DockPanel();
        root.Children.Add(new Border { BorderBrush = Edge, BorderThickness = new Thickness(0, 0, 0, 1), Child = top, [DockPanel.DockProperty] = Dock.Top });
        root.Children.Add(new Border { BorderBrush = Edge, BorderThickness = new Thickness(0, 1, 0, 0), Child = foot, [DockPanel.DockProperty] = Dock.Bottom });
        root.Children.Add(new Border { Padding = new Thickness(40, 28, 40, 10), Child = body });
        Content = root;
        GoTo(0);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && !e.Handled) { e.Handled = true; Close(); }
    }

    public void GoTo(int step)
    {
        Step = Math.Clamp(step, 0, 2);
        stepText.Text = $"Step {Step + 1} of 3";
        dots.Children.Clear();
        for (int i = 0; i < 3; i++) dots.Children.Add(new Border { Width = 28, Height = 6, CornerRadius = new CornerRadius(3), Background = i <= Step ? Gold : Dot });
        back.IsEnabled = Step > 0; back.Opacity = Step > 0 ? 1 : .4;
        next.Content = Step < 2 ? "Next ›" : "Start Sentinel ✓";
        body.Content = Step switch { 0 => WherePage(), 1 => StylePage(), _ => LivelyPage() };
    }

    /// <summary>Applies the answers and closes. The favourites become the designs of the picked styles.</summary>
    public void Finish()
    {
        var picks = Picked.OrderBy(i => i).SelectMany(i => Styles[i].Designs).Where(id => Designs.All.Any(d => d.Id == id)).Distinct().ToList();
        controller.Change(s =>
        {
            s.Fullscreen = Place == null;
            if (Place is Vitra.Core.Edge e) s.Edge = e;
            s.Screen = Monitor;
            if (picks.Count > 0) { s.Favourites = picks; s.Design = picks[0]; }
            s.Animation = Tempo != "still";
            if (Tempo != "still") s.AnimationTempo = Tempo;
            s.WarnColours = Warn; s.Alarm = Warn;
            s.HideInFullscreen = HideInFullscreen;
        });
        if (!controller.Demo && Platform.IsAdministrator && Autostart != Platform.AutostartEnabled) Platform.SetAutostart(Autostart);
        Finished = true;
        Close();
    }

    // ---------------------------------------------------------------- step 1: where
    private Control WherePage()
    {
        var p = new StackPanel { Spacing = 0 };
        p.Children.Add(Heading("Where should Sentinel live?", "You can change this any time in Settings › Position & Layout."));
        var grid = new UniformGrid { Columns = 5, Margin = new Thickness(0, 26, 0, 0) };
        foreach (var (name, hint, edge) in new (string, string, Vitra.Core.Edge?)[]
        {
            ("Left", "a slim column", Vitra.Core.Edge.Left), ("Right", "most popular", Vitra.Core.Edge.Right), ("Top", "a wide bar", Vitra.Core.Edge.Top),
            ("Bottom", "above the taskbar", Vitra.Core.Edge.Bottom), ("Fullscreen", "a second monitor", null),
        })
        {
            var screen = new Border { Height = 118, CornerRadius = new CornerRadius(8), Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.Parse("#1A2430"), 0), new GradientStop(Color.Parse("#0E141B"), 1) },
            }, BorderBrush = Brush("#2A3440"), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 12) };
            var mark = new Border { Background = Gold, CornerRadius = new CornerRadius(3), Opacity = edge == null ? .55 : .9, Margin = new Thickness(6) };
            switch (edge)
            {
                case Vitra.Core.Edge.Left: mark.Width = 28; mark.HorizontalAlignment = HorizontalAlignment.Left; break;
                case Vitra.Core.Edge.Right: mark.Width = 28; mark.HorizontalAlignment = HorizontalAlignment.Right; break;
                case Vitra.Core.Edge.Top: mark.Height = 20; mark.VerticalAlignment = VerticalAlignment.Top; break;
                case Vitra.Core.Edge.Bottom: mark.Height = 20; mark.VerticalAlignment = VerticalAlignment.Bottom; break;
            }
            screen.Child = mark;
            var tile = Tile(new StackPanel { Children = { screen, Text(name, 15, Ink), Text(hint, 12.5, Soft) } }, Place == edge, () => { Place = edge; GoTo(0); });
            tile.Margin = new Thickness(0, 0, 14, 0);
            grid.Children.Add(tile);
        }
        p.Children.Add(grid);
        var screens = Screens?.All;
        if (screens != null && screens.Count > 1)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 22, 0, 0) };
            row.Children.Add(new TextBlock { Text = "Monitor", Foreground = Ink, FontSize = 15, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            for (int i = 0; i < screens.Count; i++)
            {
                int n = i; var sc = screens[i];
                row.Children.Add(Pill($"{n + 1} · {sc.Bounds.Width} × {sc.Bounds.Height}{(sc.IsPrimary ? " · main" : "")}", Monitor == n, () => { Monitor = n; GoTo(0); }));
            }
            p.Children.Add(row);
        }
        return p;
    }

    // ---------------------------------------------------------------- step 2: style
    private Control StylePage()
    {
        var p = new StackPanel();
        p.Children.Add(Heading("Pick your style", "Choose one or more – Sentinel starts with the best design of each and marks them as favourites."));
        var grid = new UniformGrid { Columns = 4, Margin = new Thickness(0, 22, 0, 0) };
        for (int i = 0; i < Styles.Length; i++)
        {
            int n = i; var st = Styles[i];
            var pic = new Border { Height = 86, CornerRadius = new CornerRadius(8), ClipToBounds = true, BorderBrush = Brush("#2A323C"), BorderThickness = new Thickness(1), Margin = new Thickness(0, 0, 0, 10),
                Child = new Image { Source = Top(Preview(st.Designs[0]), .42), Stretch = Stretch.UniformToFill } };
            var tile = Tile(new StackPanel { Children = { pic, Text(st.Name, 15, Ink), Text(st.Hint, 12.5, Soft) } }, Picked.Contains(n),
                () => { if (!Picked.Remove(n)) Picked.Add(n); GoTo(1); });
            tile.Margin = new Thickness(0, 0, 14, 14);
            grid.Children.Add(tile);
        }
        p.Children.Add(grid);
        return p;
    }

    // ---------------------------------------------------------------- step 3: how lively
    private Control LivelyPage()
    {
        var left = new StackPanel();
        left.Children.Add(Heading("How lively?", "Animation rests by itself while a game or video fills the monitor."));
        var pace = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Margin = new Thickness(0, 16, 0, 22) };
        foreach (var (name, tempo) in new[] { ("Still", "still"), ("Calm", "slow"), ("Normal", "normal"), ("Lively", "fast") })
            pace.Children.Add(Pill(name, Tempo == tempo, () => { Tempo = tempo; GoTo(2); }));
        left.Children.Add(pace);
        bool canAutostart = controller.Demo || Platform.IsAdministrator;
        left.Children.Add(Switch("Start with Windows", canAutostart ? "as administrator, without a UAC prompt" : "needs administrator rights – turn it on later in Settings", Autostart && canAutostart, v => Autostart = v, canAutostart));
        left.Children.Add(Switch("Warn me when it gets too hot", $"red values and a notice from {controller.Settings.AlarmTemp} °C", Warn, v => Warn = v));
        left.Children.Add(Switch("Hide in full screen", "games and videos stay clean", HideInFullscreen, v => HideInFullscreen = v));

        // a small live picture of the first picked design
        var first = Picked.OrderBy(i => i).Select(i => Styles[i].Designs[0]).FirstOrDefault() ?? controller.Settings.Design;
        Control preview;
        if (controller.LastReadout != null)
        {
            var s = controller.Settings.Copy(); s.Design = first; s.Fullscreen = false; s.Edge = Vitra.Core.Edge.Right; s.Columns = 1; s.Essentials = false;
            s.Animation = Tempo != "still"; if (Tempo != "still") s.AnimationTempo = Tempo;
            var view = new GlassView(s); view.Apply(s); view.Update(controller.LastReadout);
            // the sidebar is drawn at its real width and scaled down, so it looks exactly as it will
            preview = new Viewbox { Width = 230, Height = 420, Stretch = Stretch.UniformToFill, VerticalAlignment = VerticalAlignment.Top,
                Child = new Border { Width = 380, Height = 1080, Child = view } };
        }
        else preview = new Image { Source = Preview(first), Width = 230, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Top };
        var frame = new Border { Width = 230, Height = 420, CornerRadius = new CornerRadius(12), ClipToBounds = true, BorderBrush = Brush("#3A2F1C"), BorderThickness = new Thickness(1), Background = Brushes.Black, Child = preview };
        var side = new StackPanel { Spacing = 8, Margin = new Thickness(30, 0, 0, 0), Children = { frame, new TextBlock { Text = "live preview · " + Designs.Get(first).Name, Foreground = Soft, FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Center } } };
        var row = new DockPanel();
        DockPanel.SetDock(side, Dock.Right); row.Children.Add(side); row.Children.Add(left);
        return row;
    }

    // ---------------------------------------------------------------- pieces
    private static IBrush Brush(string hex) => new SolidColorBrush(Color.Parse(hex));
    private static TextBlock Text(string t, double size, IBrush fg, FontWeight w = FontWeight.Normal) => new() { Text = t, FontSize = size, Foreground = fg, FontWeight = w, TextWrapping = TextWrapping.Wrap };

    private static Control Heading(string title, string sub) => new StackPanel { Spacing = 6, Children =
    {
        new TextBlock { Text = title, FontSize = 32, Foreground = Gold, FontWeight = FontWeight.SemiBold },
        new TextBlock { Text = sub, FontSize = 15, Foreground = Soft, TextWrapping = TextWrapping.Wrap },
    } };

    private static Button Tile(Control content, bool on, Action click)
    {
        var b = new Button
        {
            Content = content, Padding = new Thickness(14), CornerRadius = new CornerRadius(12), Background = Card, BorderThickness = new Thickness(on ? 2 : 1),
            BorderBrush = on ? Gold : Line, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top,
        };
        if (on) content.Margin = new Thickness(-1);
        b.Click += (_, _) => click();
        return b;
    }

    private static Button Pill(string label, bool on, Action click)
    {
        var b = new Button { Content = label, Padding = new Thickness(18, 10), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent, BorderThickness = new Thickness(1),
            BorderBrush = on ? Gold : Brush("#2C3540"), Foreground = on ? Gold : Ink, FontSize = 14.5 };
        b.Click += (_, _) => click();
        return b;
    }

    private static Control Switch(string title, string hint, bool on, Action<bool> set, bool enabled = true)
    {
        var t = new ToggleSwitch { IsChecked = on, OnContent = "", OffContent = "", MinWidth = 0, IsEnabled = enabled, VerticalAlignment = VerticalAlignment.Center };
        t.IsCheckedChanged += (_, _) => set(t.IsChecked == true);
        var text = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = title, FontSize = 15, Foreground = Ink }, new TextBlock { Text = hint, FontSize = 12.5, Foreground = Soft } } };
        var row = new DockPanel();
        DockPanel.SetDock(t, Dock.Right); row.Children.Add(t); row.Children.Add(text);
        return new Border { Background = Card, BorderBrush = Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(16, 12), Margin = new Thickness(0, 0, 0, 12), Child = row };
    }

    /// <summary>The hero of a preview for a small tile: a full-sidebar preview (Glassworks) is cut just below its
    /// header to the given height-to-width ratio; a short preview is already header and hero and fills the tile.</summary>
    internal static IImage? Top(Bitmap? b, double ratio)
    {
        if (b == null) return null;
        var size = b.PixelSize;
        if (size.Height < size.Width * 1.2) return b;
        int y = (int)(size.Width * .12), h = Math.Min(size.Height - y, (int)Math.Round(size.Width * ratio));
        return new CroppedBitmap(b, new PixelRect(0, y, size.Width, h));
    }

    private static readonly Dictionary<string, Bitmap?> previews = new();
    private static Bitmap? Preview(string id)
    {
        if (previews.TryGetValue(id, out var b)) return b;
        try { using var stream = AssetLoader.Open(new Uri($"avares://Sentinel/Assets/Thumbs/{id}.webp")); b = Bitmap.DecodeToWidth(stream, 440, BitmapInterpolationMode.HighQuality); }
        catch (Exception e) { Platform.Log(e, "wizard preview"); b = null; }
        return previews[id] = b;
    }
}
