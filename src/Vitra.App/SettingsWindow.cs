using Avalonia.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
using Design = Vitra.Core.Design;
using TextBox = Avalonia.Controls.TextBox;

namespace Vitra.App;

/// <summary>The settings window: its own window (not in the taskbar list of open programs of the
/// sidebar), a menu on the left, one page at a time, and a reset button on every page.</summary>
public sealed class SettingsWindow : Window
{
    private static readonly IBrush Bg = Brush("#080B0F"), Card = Brush("#0D1217"), Edge = Brush("#1C232B"), Soft = Brush("#9AA6B2"),
        Ink = Brush("#E8EDF2"), GoldB = Brush("#E8B44A"), NavOn = Brush("#151C24");

    private readonly Controller controller;
    private VitraSettings s;
    private readonly ContentControl page = new();
    private readonly StackPanel nav = new() { Spacing = 4 };
    private string current = "Designs";
    private readonly Dictionary<string, TextBlock> live = new();
    private string search = "";
    private bool favouritesOnly;
    private string group = "";
    private static readonly Dictionary<string, Bitmap> thumbs = new();
    private static readonly HashSet<string> shippedKeys = new();

    public SettingsWindow(Controller controller)
    {
        this.controller = controller;
        s = controller.Settings.Copy();
        Title = "NemeSIS Sentinel Settings";
        Width = 1180; Height = 800; MinWidth = 900; MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Bg;
        SentinelIcon.Apply(this);
        // shipped previews load again in a moment: give their memory back while the window is closed
        Closed += (_, _) =>
        {
            foreach (string key in shippedKeys)
                if (thumbs.Remove(key, out var bitmap)) bitmap.Dispose();
            shippedKeys.Clear();
        };

        var logo = new Image { Width = 26, Height = 26, Source = new Bitmap(AssetLoader.Open(new Uri("avares://Sentinel/Assets/nemesis-256.png"))) };
        var top = new DockPanel { Height = 50, Margin = new Thickness(18, 0) };
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center, Children = { logo, Text("NemeSIS Sentinel Settings", 15, Ink, FontWeight.Bold) } };
        var version = Text($"{(controller.Demo ? "Demo · " : "")}{typeof(SettingsWindow).Assembly.GetName().Version?.ToString(3)} · {controller.SourceText}", 12, Soft);
        version.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(version, Dock.Right);
        var close = new Button { Content = "Close", Padding = new Thickness(16, 7), CornerRadius = new CornerRadius(10), Background = Brushes.Transparent,
            BorderThickness = new Thickness(1), BorderBrush = GoldB, Foreground = GoldB, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
        ToolTip.SetTip(close, "Close settings (Esc)");
        close.Click += (_, _) => Close();
        DockPanel.SetDock(close, Dock.Right);
        top.Children.Add(close); top.Children.Add(version); top.Children.Add(title);

        var side = new DockPanel { Width = 220 };
        var footer = Text($"Settings file\n{controller.SettingsPath}", 11, Soft); footer.TextWrapping = TextWrapping.Wrap; footer.Margin = new Thickness(14, 10);
        DockPanel.SetDock(footer, Dock.Bottom);
        side.Children.Add(footer);
        side.Children.Add(new Border { Padding = new Thickness(12, 16), Child = nav });

        var body = new DockPanel();
        DockPanel.SetDock(side, Dock.Left);
        body.Children.Add(new Border { BorderBrush = Edge, BorderThickness = new Thickness(0, 0, 1, 0), Child = side, [DockPanel.DockProperty] = Dock.Left });
        body.Children.Add(new ScrollViewer { Content = new Border { Padding = new Thickness(26, 22), Child = page }, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });

        var root = new DockPanel();
        DockPanel.SetDock(top, Dock.Top);
        root.Children.Add(new Border { BorderBrush = Edge, BorderThickness = new Thickness(0, 0, 0, 1), Child = top, [DockPanel.DockProperty] = Dock.Top });
        root.Children.Add(body);
        Content = root;
        Show("Designs");
    }

    // ---------------------------------------------------------------- helpers
    private static IBrush Brush(string hex) => new SolidColorBrush(Color.Parse(hex));
    private static TextBlock Text(string t, double size, IBrush fg, FontWeight w = FontWeight.Normal) => new() { Text = t, FontSize = size, Foreground = fg, FontWeight = w };

    private void Change(Action<VitraSettings> edit, bool rebuild = false)
    {
        edit(s);
        controller.Apply(s.Copy());
        if (rebuild) Show(current);
    }

    private Border Box(Control child, double pad = 14) => new() { Background = Card, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(pad), Child = child };

    private Control Option(string title, string? hint, Control right)
    {
        var text = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, Children = { Text(title, 14, Ink) } };
        if (hint != null) { var h = Text(hint, 12, Soft); h.TextWrapping = TextWrapping.Wrap; text.Children.Add(h); }
        right.VerticalAlignment = VerticalAlignment.Center;
        var d = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(right, Dock.Right); d.Children.Add(right); d.Children.Add(text);
        return Box(d);
    }

    private ToggleSwitch Toggle(bool on, Action<bool> set)
    {
        var t = new ToggleSwitch { IsChecked = on, OnContent = "", OffContent = "", MinWidth = 0 };
        t.IsCheckedChanged += (_, _) => set(t.IsChecked == true);
        return t;
    }

    private StackPanel Choice<T>(IEnumerable<(string Label, T Value)> items, T selected, Action<T> pick)
    {
        var p = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var (label, value) in items)
        {
            bool on = EqualityComparer<T>.Default.Equals(value, selected);
            var b = new Button { Content = label, Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, BorderThickness = new Thickness(1), BorderBrush = on ? GoldB : Brush("#2A323C"), Foreground = on ? GoldB : Ink };
            b.Click += (_, _) => pick(value);
            p.Children.Add(b);
        }
        return p;
    }

    private Control Heading(string title, string? sub, Action? reset)
    {
        var left = new StackPanel { Spacing = 4, Children = { Text(title, 22, Ink, FontWeight.SemiBold) } };
        if (sub != null) { var t = Text(sub, 13, Soft); t.TextWrapping = TextWrapping.Wrap; left.Children.Add(t); }
        var d = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
        if (reset != null)
        {
            var b = new Button { Content = "Reset this page", Padding = new Thickness(14, 8), CornerRadius = new CornerRadius(10), VerticalAlignment = VerticalAlignment.Top };
            b.Click += (_, _) => reset();
            DockPanel.SetDock(b, Dock.Right); d.Children.Add(b);
        }
        d.Children.Add(left);
        return d;
    }

    private void Show(string name)
    {
        current = name;
        nav.Children.Clear();
        foreach (string n in new[] { "Designs", "Position & Layout", "Sensors", "Colours", "Warnings", "Animation", "Extras", "About" })
        {
            bool on = n == name;
            var dotc = new Border { Width = 8, Height = 8, VerticalAlignment = VerticalAlignment.Center, CornerRadius = new CornerRadius(4), Background = on ? GoldB : Brush("#2A323C") };
            var b = new Button
            {
                Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center, Children = { dotc, Text(n, 14, on ? Ink : Soft) } },
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Height = 42, Padding = new Thickness(14, 0),
                Background = on ? NavOn : Brushes.Transparent, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(0)
            };
            b.Click += (_, _) => Show(n);
            nav.Children.Add(b);
        }
        live.Clear();
        page.Content = name switch
        {
            "Designs" => DesignsPage(),
            "Position & Layout" => PositionPage(),
            "Sensors" => SensorsPage(),
            "Colours" => ColoursPage(),
            "Warnings" => WarningsPage(),
            "Animation" => AnimationPage(),
            "Extras" => ExtrasPage(),
            _ => AboutPage(),
        };
    }

    // ---------------------------------------------------------------- Designs
    private Control DesignsPage()
    {
        var panel = new StackPanel { Spacing = 16 };
        var box = new TextBox { Text = search, Watermark = "Search designs…", Height = 40, VerticalContentAlignment = VerticalAlignment.Center };
        Avalonia.Automation.AutomationProperties.SetAutomationId(box, "DesignSearch");
        var fav = new ToggleButton { Content = "★ Favourites", IsChecked = favouritesOnly, Padding = new Thickness(14, 8), CornerRadius = new CornerRadius(10) };
        var reset = new Button { Content = "Reset this page", Padding = new Thickness(14, 8), CornerRadius = new CornerRadius(10) };
        var bar = new DockPanel { LastChildFill = true };
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(10, 0, 0, 0), Children = { fav, reset } };
        DockPanel.SetDock(right, Dock.Right); bar.Children.Add(right); bar.Children.Add(box);
        var grid = new StackPanel { Spacing = 4 };
        var chips = new WrapPanel { Orientation = Orientation.Horizontal };
        static string GroupOf(Design d) => d.Group();
        string[] order = Designs.GroupOrder;
        void Fill()
        {
            grid.Children.Clear(); chips.Children.Clear();
            var all = Designs.All.Where(d => (search.Length == 0 || d.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || d.Family.Contains(search, StringComparison.OrdinalIgnoreCase) || GroupOf(d).Contains(search, StringComparison.OrdinalIgnoreCase)) && (!favouritesOnly || s.Favourites.Contains(d.Id))).ToList();
            // one button per group with the number of designs in it; a click shows only that group
            void Chip(string label, string key, int count)
            {
                bool on = group == key;
                var b = new Button { Content = label + "   " + count, Padding = new Thickness(12, 7), Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, BorderThickness = new Thickness(1), BorderBrush = on ? GoldB : Brush("#2A323C"), Foreground = on ? GoldB : Ink };
                if (key == Designs.Glassworks)
                    Avalonia.Automation.AutomationProperties.SetAutomationId(b, "GlassworksGroup");
                if (key == Designs.GlassworksCoolant)
                    Avalonia.Automation.AutomationProperties.SetAutomationId(b, "GlassworksCoolantGroup");
                if (key == Designs.GlassworksInstruments)
                    Avalonia.Automation.AutomationProperties.SetAutomationId(b, "GlassworksInstrumentsGroup");
                b.Click += (_, _) => { group = key; Fill(); };
                chips.Children.Add(b);
            }
            Chip("All", "", all.Count);
            foreach (string gname in order) { int n = all.Count(d => GroupOf(d) == gname); if (n > 0 || group == gname) Chip(gname, gname, n); }
            foreach (string gname in order)
            {
                if (group.Length > 0 && group != gname) continue;
                var ds = all.Where(d => GroupOf(d) == gname).ToList(); if (ds.Count == 0) continue;
                if (group.Length == 0) grid.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(0, 12, 0, 8), Children = { Text(gname, 17, Ink, FontWeight.SemiBold), new TextBlock { Text = ds.Count + " designs", FontSize = 13, Foreground = Soft, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 2) } } });
                var wrap = new WrapPanel { Orientation = Orientation.Horizontal }; foreach (Design d in ds) wrap.Children.Add(DesignCard(d)); grid.Children.Add(wrap);
            }
            if (grid.Children.Count == 0) grid.Children.Add(new TextBlock { Text = "No designs found.", FontSize = 14, Foreground = Soft, Margin = new Thickness(0, 16, 0, 0) });
        }
        box.TextChanged += (_, _) => { search = box.Text ?? ""; Fill(); };
        fav.IsCheckedChanged += (_, _) => { favouritesOnly = fav.IsChecked == true; Fill(); };
        reset.Click += (_, _) => Change(v => { v.Design = Designs.StackedDies; v.LowerPart = "auto"; v.Colourful = true; }, true);
        Fill();
        panel.Children.Add(bar);
        panel.Children.Add(chips);
        panel.Children.Add(grid);
        var opts = new UniformGrid { Columns = 2 };
        opts.Children.Add(Pad(Option("Lower part", "Details, cores, fans, RAM, drives and network", Choice(new[] { ("Auto", "auto"), ("Glass", "glass"), ("RGB", "rgb"), ("3D", "3d"), ("Standard", "standard") }, s.LowerPart, v => { thumbs.Clear(); Change(x => x.LowerPart = v, true); })), 0, 6));
        opts.Children.Add(Pad(Option("Liquid colours", "Every glass its own colour, or NemeSIS gold and blue", Choice(new[] { ("Colourful", true), ("NemeSIS", false) }, s.Colourful, v => { thumbs.Clear(); Change(x => x.Colourful = v, true); })), 6, 0));
        panel.Children.Add(opts);
        return panel;
    }

    private static Control Pad(Control c, double right, double left) { c.Margin = new Thickness(left, 0, right, 0); return c; }

    private const double CardWidth = 216;

    private Control DesignCard(Design d)
    {
        bool selected = s.Design == d.Id, star = s.Favourites.Contains(d.Id);
        bool fullPreview = d.IsRealSidebar();
        var img = new Image { Width = 172, Height = 156, Stretch = fullPreview ? Stretch.Uniform : Stretch.UniformToFill, Source = Thumb(d) };
        var picture = new Panel { Children = { img } };
        var starBtn = new Button { Content = "★", Foreground = star ? Brush("#FFC940") : Brush("#3A434E"), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(4, 0), FontSize = 16 };
        starBtn.Click += (_, e) => { e.Handled = true; Change(v => { if (!v.Favourites.Remove(d.Id)) v.Favourites.Add(d.Id); }, true); };
        var name = new DockPanel { Margin = new Thickness(10, 8, 6, 8) };
        var label = Text(d.Name, 13, Ink); label.TextTrimming = TextTrimming.CharacterEllipsis; ToolTip.SetTip(label, d.Name);
        DockPanel.SetDock(starBtn, Dock.Right); name.Children.Add(starBtn); name.Children.Add(label);
        var content = new StackPanel { Children = { new Border { ClipToBounds = true, CornerRadius = new CornerRadius(12, 12, 0, 0), Child = picture }, name } };
        var card = new Button
        {
            // every card the same width, so the cards line up in columns whatever the length of the name
            Content = content, Width = CardWidth, Padding = new Thickness(0), Margin = new Thickness(0, 0, 12, 12), Background = Card, CornerRadius = new CornerRadius(12),
            BorderBrush = selected ? GoldB : Edge, BorderThickness = new Thickness(selected ? 2 : 1)
        };
        Avalonia.Automation.AutomationProperties.SetAutomationId(card, d.Id);
        ToolTip.SetTip(card, d.Family);
        card.Click += (_, _) => Change(v => v.Design = d.Id, true);
        return card;
    }

    private Bitmap Thumb(Design d)
    {
        // everything that changes how the top of a design looks belongs in the key, so no old preview is shown
        string key = $"{d.Id}|{(s.Colourful ? "c" : "n")}|{s.LabMetal}|{s.CrystalGlass}|{s.FxSteam}|{s.FxFrost}|{s.TempGradient}|{s.LowerPart}|{s.TextStrips}|{s.ShowHardwareNames}|{s.IsOn("cpu.temp")}|{s.IsOn("gpu.temp")}";
        if (thumbs.TryGetValue(key, out var b)) return b;
        // with the standard look the preview made at build time is shown; it is the same picture, without loading the design
        var bmp = Shipped(d);
        if (bmp != null) shippedKeys.Add(key); else bmp = Live(d);
        thumbs[key] = bmp;
        return bmp;
    }

    private Bitmap Live(Design d)
    {
        using var img = DesignThumbs.Render(d, s, GlassView.Logo);
        using var data = img.Encode(SKEncodedImageFormat.Png, 90);
        return new Bitmap(new MemoryStream(data.ToArray()));
    }

    private static ShippedThumbs? shippedThumbs;
    private static bool shippedRead;

    private Bitmap? Shipped(Design d)
    {
        try
        {
            if (!shippedRead)
            {
                shippedRead = true;
                using var m = AssetLoader.Open(new Uri("avares://Sentinel/Assets/Thumbs/manifest.json"));
                shippedThumbs = System.Text.Json.JsonSerializer.Deserialize<ShippedThumbs>(m);
            }
            if (shippedThumbs == null || !shippedThumbs.Pixels.ContainsKey(d.Id) || DesignThumbs.Fingerprint(s) != shippedThumbs.Fingerprint) return null;
            using var stream = AssetLoader.Open(new Uri($"avares://Sentinel/Assets/Thumbs/{d.Id}.webp"));
            // a full-sidebar preview shows at 156 px height on its card: twice that is sharp also on high-DPI screens
            return DesignThumbs.Tall(d) ? Bitmap.DecodeToHeight(stream, 312, BitmapInterpolationMode.HighQuality) : new Bitmap(stream);
        }
        catch (Exception e) { Platform.Log(e, "thumb"); return null; }
    }

    // ---------------------------------------------------------------- Position
    private Control PositionPage()
    {
        var p = new StackPanel { Spacing = 12 };
        p.Children.Add(Heading("Position & Layout", "Every design works in all four positions. Top and bottom show a bar with 1–3 rows.", () => Change(v => v.ResetPosition(), true)));
        var edges = new UniformGrid { Columns = 4 };
        foreach (var (label, e) in new[] { ("Right", Vitra.Core.Edge.Right), ("Left", Vitra.Core.Edge.Left), ("Top", Vitra.Core.Edge.Top), ("Bottom", Vitra.Core.Edge.Bottom) })
        {
            bool on = s.Edge == e && !s.Fullscreen;
            var screen = new Border { Height = 96, CornerRadius = new CornerRadius(8), Background = Brush("#121822"), BorderBrush = Brush("#222A33"), BorderThickness = new Thickness(1) };
            var mark = new Border { Background = GoldB, CornerRadius = new CornerRadius(3), Opacity = 0.85 };
            switch (e)
            {
                case Vitra.Core.Edge.Right: mark.Width = 34; mark.HorizontalAlignment = HorizontalAlignment.Right; break;
                case Vitra.Core.Edge.Left: mark.Width = 34; mark.HorizontalAlignment = HorizontalAlignment.Left; break;
                case Vitra.Core.Edge.Top: mark.Height = 20; mark.VerticalAlignment = VerticalAlignment.Top; break;
                default: mark.Height = 20; mark.VerticalAlignment = VerticalAlignment.Bottom; break;
            }
            screen.Child = mark;
            var b = new Button { Content = new StackPanel { Spacing = 8, Children = { screen, Text(label, 14, Ink) } }, Padding = new Thickness(12), Margin = new Thickness(0, 0, 12, 0),
                HorizontalAlignment = HorizontalAlignment.Stretch, Background = Card, CornerRadius = new CornerRadius(12), BorderBrush = on ? GoldB : Edge, BorderThickness = new Thickness(on ? 2 : 1) };
            b.Click += (_, _) => Change(v => { v.Edge = e; v.Fullscreen = false; }, true);
            edges.Children.Add(b);
        }
        p.Children.Add(edges);
        // full screen dashboard: the whole monitor, two layouts. Back to the sidebar or bar with one of the four positions above.
        var full = new UniformGrid { Columns = 2 };
        foreach (var (label, on, act) in new (string, bool, Action<VitraSettings>)[] {
            ("Full screen · hero in the middle", s.Fullscreen && s.FullscreenLayout != "left", v => { v.Fullscreen = true; v.FullscreenLayout = "middle"; }),
            ("Full screen · hero on the left", s.Fullscreen && s.FullscreenLayout == "left", v => { v.Fullscreen = true; v.FullscreenLayout = "left"; }) })
        {
            var mon = new Grid { Height = 70, ColumnDefinitions = new ColumnDefinitions(label.Contains("middle") ? "*,1.3*,*" : label.Contains("left") ? "1.3*,*,*" : "*,*,*,0.6*") };
            var screenBox = new Border { Height = 70, CornerRadius = new CornerRadius(8), Background = Brush("#121822"), BorderBrush = Brush("#222A33"), BorderThickness = new Thickness(1), Child = mon, Padding = new Thickness(4) };
            int heroCol = label.Contains("middle") ? 1 : label.Contains("left") ? 0 : -1;
            for (int c = 0; c < mon.ColumnDefinitions.Count; c++)
            {
                if (heroCol < 0 && c < 3) continue;
                var m = new Border { CornerRadius = new CornerRadius(3), Margin = new Thickness(2), Background = c == heroCol || heroCol < 0 ? GoldB : Brush("#3A4552"), Opacity = c == heroCol || heroCol < 0 ? 0.85 : 0.9 };
                Grid.SetColumn(m, c); mon.Children.Add(m);
            }
            var b = new Button { Content = new StackPanel { Spacing = 8, Children = { screenBox, Text(label, 13, Ink) } }, Padding = new Thickness(12), Margin = new Thickness(0, 12, 12, 0),
                HorizontalAlignment = HorizontalAlignment.Stretch, Background = Card, CornerRadius = new CornerRadius(12), BorderBrush = on ? GoldB : Edge, BorderThickness = new Thickness(on ? 2 : 1) };
            b.Click += (_, _) => Change(act, true);
            full.Children.Add(b);
        }
        p.Children.Add(full);
        var screens = Screens.All.Select((sc, i) => ($"{i + 1} · {sc.Bounds.Width}×{sc.Bounds.Height}", i)).ToArray();
        if (screens.Length == 0) screens = new[] { ("1", 0) };
        var g = new UniformGrid { Columns = 2 };
        void Add(Control c) { c.Margin = new Thickness(0, 0, g.Children.Count % 2 == 0 ? 6 : 0, 12); if (g.Children.Count % 2 == 1) c.Margin = new Thickness(6, 0, 0, 12); g.Children.Add(c); }
        Add(Option("Monitor", "Where Sentinel is shown", Choice(screens, Math.Min(s.Screen, screens.Length - 1), v => Change(x => x.Screen = v, true))));
        if (s.Fullscreen) { }
        else if (s.Horizontal)
        {
            Add(Option("Bar height", $"{s.BarHeight} px per row", Choice(new[] { ("180", 180), ("220", 220), ("260", 260) }, s.BarHeight, v => Change(x => x.BarHeight = v, true))));
            Add(Option("Bar rows", "1–3 rows on top of each other", Choice(new[] { ("1", 1), ("2", 2), ("3", 3) }, s.BarRows, v => Change(x => x.BarRows = v, true))));
        }
        else
        {
            Add(Option("Columns", "2: wide sidebar, CPU on the left and GPU on the right", Choice(new[] { ("1", 1), ("2", 2) }, s.Columns, v => Change(x => x.Columns = v, true))));
            if (s.Columns == 2) Add(Option("Width", $"{s.WideWidth} px", Choice(new[] { ("680", 680), ("760", 760), ("840", 840), ("920", 920) }, s.WideWidth, v => Change(x => x.WideWidth = v, true))));
            else Add(Option("Width", $"{s.SidebarWidth} px", Choice(new[] { ("320", 320), ("380", 380), ("440", 440), ("500", 500) }, s.SidebarWidth, v => Change(x => x.SidebarWidth = v, true))));
            Add(Option("Essentials", "Only the key values, large: temperature and load, memory, drives, network", Toggle(s.Essentials, v => Change(x => x.Essentials = v, true))));
        }
        if (!s.Fullscreen) Add(Option("Reserve space", "Windows keep clear of Sentinel. Off: desktop icons stay where they are.", Toggle(s.ReserveSpace, v => Change(x => x.ReserveSpace = v))));
        Add(Option("Hide in full screen", "Games and videos on this monitor", Toggle(s.HideInFullscreen, v => Change(x => x.HideInFullscreen = v))));
        if (!s.Fullscreen) Add(Option("Always on top", null, Toggle(s.Topmost, v => Change(x => x.Topmost = v))));
        Add(Option("Start with Windows", "As administrator, without a UAC prompt at login", Toggle(Platform.AutostartEnabled, v => { if (!Platform.SetAutostart(v)) Show(current); })));
        Add(Option("Always as administrator", "Windows asks once, then Sentinel starts as administrator without a prompt – needed for all CPU and board values", Toggle(s.AlwaysAdmin, v => { Change(x => x.AlwaysAdmin = v); if (v && !Platform.IsAdministrator && !controller.Demo) { Platform.RestartElevated(); } })));
        {
            var hint = Text($"Background of the sidebar · {s.Opacity} %", 12, Soft);
            var slider = new Slider { Minimum = 0, Maximum = 100, Value = s.Opacity, TickFrequency = 5, IsSnapToTickEnabled = true, Width = 220 };
            slider.ValueChanged += (_, e) => { int v = (int)Math.Round(e.NewValue); hint.Text = $"Background of the sidebar · {v} %"; Change(x => x.Opacity = v); };
            var text = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center, Children = { Text("Opacity", 14, Ink), hint } };
            var d = new DockPanel { LastChildFill = true }; DockPanel.SetDock(slider, Dock.Right); slider.VerticalAlignment = VerticalAlignment.Center; d.Children.Add(slider); d.Children.Add(text);
            Add(Box(d));
        }
        p.Children.Add(g);
        return p;
    }

    // ---------------------------------------------------------------- Sensors
    private Control SensorsPage()
    {
        var p = new StackPanel { Spacing = 12 };
        p.Children.Add(Heading("Sensors · " + Designs.Get(s.Design).Name,
            "All sensors found on this PC, sorted by area. Each switch only affects its own area. Your choice stays when you change the design.",
            () => Change(v => { v.ResetSensors(); if (controller.LastReadout != null) v.SeedDefaults(controller.LastReadout.Found.Select(f => f.Key)); }, true)));
        p.Children.Add(Option("Sensor source", "Auto uses AIDA64 or HWiNFO when they run (LHM and OHM then pause), otherwise the built-in LibreHardwareMonitor + OpenHardwareMonitor.",
            Choice(new[] { ("Auto", SensorSource.Auto), ("Built-in", SensorSource.Builtin), ("AIDA64", SensorSource.Aida64), ("HWiNFO", SensorSource.HwInfo) }, s.SensorSource, v => Change(x => x.SensorSource = v, true))));
        Readout? r = controller.LastReadout;
        if (r == null) { p.Children.Add(Text("Reading sensors…", 14, Soft)); return p; }
        if (!controller.Demo && !PawnIo.Installed) p.Children.Add(PawnIoOption());
        p.Children.Add(Option("Hardware names", "The CPU and graphics card names under the big graphic", Toggle(s.ShowHardwareNames, v => { thumbs.Clear(); Change(x => x.ShowHardwareNames = v, true); })));
        p.Children.Add(Option("Text in own strips", "Real 3D, Luxury 3D and Mechanics: labels and values in a strip above and below the model, never over it", Toggle(s.TextStrips, v => { thumbs.Clear(); Change(x => x.TextStrips = v, true); })));
        p.Children.Add(Option("Show stopped fans", "Lists every fan header of the board and the graphics card fan, also those standing still (0 rpm) – shown as stopped", Toggle(s.ShowStoppedFans, v => Change(x => x.ShowStoppedFans = v, true))));
        if (!controller.Demo) p.Children.Add(Option("Sensor report", "Saves every sensor Sentinel can see, with its value, to a text file and opens it – useful when a fan or sensor is missing.", Button("Save report", controller.SaveSensorReport)));
        if (r.Limited)
        {
            var warn = Text(Platform.IsAdministrator ? "Some temperatures are missing. Install the PawnIO driver above – Sentinel restarts by itself." : "Temperatures need administrator rights and the PawnIO driver.", 13, GoldB);
            warn.TextWrapping = TextWrapping.Wrap;
            var row = new StackPanel { Spacing = 10, Children = { warn } };
            if (!Platform.IsAdministrator && !controller.Demo) { var b = new Button { Content = "Restart as administrator" }; b.Click += (_, _) => Platform.RestartElevated(); row.Children.Add(b); }
            p.Children.Add(Box(row));
        }
        var cols = new UniformGrid { Columns = 3 };
        foreach (string section in SensorCatalog.Sections)
        {
            var items = r.Found.Where(f => f.Section == section).ToList();
            if (items.Count == 0) continue;
            var list = new StackPanel { Spacing = 2, Children = { Text(section == "iGPU" ? "iGPU" : section.ToUpperInvariant(), 12, GoldB, FontWeight.Bold) } };
            foreach (SensorSwitch f in items)
            {
                var value = Text(f.Live, 13, Ink); value.MinWidth = 70; value.TextAlignment = TextAlignment.Right; live[f.Key] = value;
                var name = Text(f.Label, 13, s.IsOn(f.Key) ? Ink : Soft); name.TextTrimming = TextTrimming.CharacterEllipsis; name.VerticalAlignment = VerticalAlignment.Center;
                var t = Toggle(s.IsOn(f.Key), v => Change(x => x.Sensors[f.Key] = v));
                var row = new DockPanel { Height = 30 };
                DockPanel.SetDock(t, Dock.Left); DockPanel.SetDock(value, Dock.Right); value.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(t); row.Children.Add(value); row.Children.Add(name);
                list.Children.Add(row);
            }
            cols.Children.Add(new Border { Margin = new Thickness(0, 0, 12, 12), Child = Box(list) });
        }
        p.Children.Add(cols);
        // own names for the fans, e.g. "CPU cooler" instead of "Fan #2"
        if (r.AllFans.Count > 0)
        {
            var names = new StackPanel { Spacing = 6, Children = { Text("FAN NAMES", 12, GoldB, FontWeight.Bold), Text("Shown in the sidebar instead of the sensor name. Empty: the sensor name.", 12.5, Soft) } };
            var found = r.Found.Where(f => f.Section == "Fans").ToDictionary(f => f.Key, f => f.Label);
            foreach (FanRow f in r.AllFans)
            {
                string key = f.Key, original = found.TryGetValue(key, out var l) ? l : f.Label;
                var box = new TextBox { Text = s.FanNames.TryGetValue(key, out var n) ? n : "", Watermark = original, Width = 220, MaxLength = 24 };
                void Save() { string v = box.Text?.Trim() ?? ""; if ((s.FanNames.TryGetValue(key, out var o) ? o : "") == v) return; Change(x => { if (v.Length == 0) x.FanNames.Remove(key); else x.FanNames[key] = v; }); }
                box.LostFocus += (_, _) => Save();
                box.KeyDown += (_, e) => { if (e.Key == Key.Enter) Save(); };
                var label = Text(original, 13, Ink); label.VerticalAlignment = VerticalAlignment.Center;
                var row = new DockPanel { Height = 34 }; DockPanel.SetDock(box, Dock.Right); row.Children.Add(box); row.Children.Add(label);
                names.Children.Add(row);
            }
            p.Children.Add(Box(names));
        }
        return p;
    }

    /// <summary>Settings were changed elsewhere (the sidebar's quick menu): show them.</summary>
    public void Reload() { s = controller.Settings.Copy(); Show(current); }

    public void Refresh(Readout r)
    {
        if (current != "Sensors") return;
        foreach (SensorSwitch f in r.Found) if (live.TryGetValue(f.Key, out var t)) t.Text = f.Live;
    }

    // ---------------------------------------------------------------- Colours
    private Control ColoursPage()
    {
        var p = new StackPanel { Spacing = 12 };
        p.Children.Add(Heading("Colours", "Colours for values and labels apply in every design, also to drives, network and fans. No ranking: everything is equally important.", () => { thumbs.Clear(); Change(v => v.ResetColours(), true); }));
        string[] presets = { "#EEF3F8", "#FFFFFF", "#E8B44A", "#5FD4FF", "#2FE39B", "#FF7A3D", "#C26BFF", "#9FB0C2" };
        Control Swatches(string selected, Action<string> pick)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            foreach (string c in presets)
            {
                var b = new Button { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = Brush(c), BorderBrush = string.Equals(c, selected, StringComparison.OrdinalIgnoreCase) ? Ink : Brushes.Transparent, BorderThickness = new Thickness(2) };
                b.Click += (_, _) => pick(c);
                row.Children.Add(b);
            }
            var hex = new TextBox { Text = selected, Width = 100 };
            hex.LostFocus += (_, _) => { if (Color.TryParse(hex.Text, out _)) pick(hex.Text!); };
            row.Children.Add(hex);
            return row;
        }
        p.Children.Add(Option("Values", null, Swatches(s.ValueColour, c => { thumbs.Clear(); Change(v => v.ValueColour = c, true); })));
        p.Children.Add(Option("Labels", null, Swatches(s.LabelColour, c => { thumbs.Clear(); Change(v => v.LabelColour = c, true); })));
        p.Children.Add(Option("Colour by temperature", "Temperature liquids go from cold blue over green and orange to hot red", Toggle(s.TempGradient, v => { thumbs.Clear(); Change(x => x.TempGradient = v, true); })));
        p.Children.Add(Option("Liquid colours", "Every glass its own colour, or NemeSIS gold and blue", Choice(new[] { ("Colourful", true), ("NemeSIS", false) }, s.Colourful, v => { thumbs.Clear(); Change(x => x.Colourful = v, true); })));
        p.Children.Add(Option("Metal (Instrument Lab, Coolant)", "Auto: every Instrument Lab design its own metal, Coolant as it was made",
            Choice(new[] { ("Auto", "auto"), ("Chrome", "chrome"), ("Brass", "brass"), ("Copper", "copper"), ("Black chrome", "black") }, s.LabMetal, v => { thumbs.Clear(); Change(x => x.LabMetal = v, true); })));
        p.Children.Add(Option("Glass (NemeSIS Crystal)", "Black chrome frames, clear glass, smoked glass, or both together",
            Choice(new[] { ("Black chrome", "black"), ("Clear", "clear"), ("Smoked", "smoke"), ("Black + smoked", "blacksmoke") }, s.CrystalGlass, v => { thumbs.Clear(); Change(x => x.CrystalGlass = v, true); })));
        // Background colour and live background (from Lumen); the opacity slider on Position & Layout sets how strong they show.
        Control Wrap(string title, string hint, IEnumerable<Control> buttons)
        {
            var wrap = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
            foreach (var b in buttons) { b.Margin = new Thickness(0, 0, 6, 6); wrap.Children.Add(b); }
            var h = Text(hint, 12, Soft); h.TextWrapping = TextWrapping.Wrap;
            return Box(new StackPanel { Spacing = 3, Children = { Text(title, 14, Ink), h, wrap } });
        }
        Button Pick(string label, bool on, IBrush? swatch, Action click)
        {
            var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            if (swatch != null) content.Children.Add(new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(5), Background = swatch, BorderBrush = Brush("#3A434F"), BorderThickness = new Thickness(1) });
            content.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
            var b = new Button { Content = content, Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Background = Brushes.Transparent, BorderThickness = new Thickness(1), BorderBrush = on ? GoldB : Brush("#2A323C"), Foreground = on ? GoldB : Ink };
            b.Click += (_, _) => click();
            return b;
        }
        IBrush Gradient(string top, string card) => new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.Parse(top), 0), new GradientStop(Color.Parse(card), 1) }
        };
        bool live = s.LiveBackground != "off";
        p.Children.Add(Wrap("Background colour", live ? "Shown again when the live background is off" : "Behind the panels; the opacity on Position & Layout sets how strong",
            VitraSettings.Backgrounds.Select(bg => (Control)Pick(bg.Name, bg.Key == s.Background, Gradient(bg.Surface, bg.Card), () => { thumbs.Clear(); Change(x => x.Background = bg.Key, true); }))));
        p.Children.Add(Wrap("Live background", "Moves with your PC: waves, stars and rain run faster under load, water and lava follow the temperature. Darkened a little so values stay easy to read.",
            VitraSettings.LiveBackgrounds.Select(lb => (Control)Pick(lb.Name, lb.Key == s.LiveBackground, null, () => { thumbs.Clear(); Change(x => x.LiveBackground = lb.Key, true); }))));
        return p;
    }

    // ---------------------------------------------------------------- Warnings
    private Control WarningsPage()
    {
        var p = new StackPanel { Spacing = 12 };
        p.Children.Add(Heading("Warnings", "Values turn red when they get too hot or the load is at its limit. The alarm shows a notice when CPU or GPU stays too hot.",
            () => Change(v => { var d = new VitraSettings(); v.WarnColours = d.WarnColours; v.WarnTemp = d.WarnTemp; v.WarnLoad = d.WarnLoad; v.Alarm = d.Alarm; v.AlarmTemp = d.AlarmTemp; v.AlarmSeconds = d.AlarmSeconds; v.AlarmSound = d.AlarmSound; }, true)));
        p.Children.Add(Option("Red when hot", "Bars, values, glasses and 3D liquids glide to red", Toggle(s.WarnColours, v => { thumbs.Clear(); Change(x => x.WarnColours = v, true); })));
        if (s.WarnColours)
        {
            p.Children.Add(Option("Temperature", $"Red from {s.WarnTemp} °C", Choice(new[] { ("75 °C", 75), ("80 °C", 80), ("85 °C", 85), ("90 °C", 90) }, s.WarnTemp, v => Change(x => x.WarnTemp = v, true))));
            p.Children.Add(Option("Load", $"Red from {s.WarnLoad} %", Choice(new[] { ("85 %", 85), ("90 %", 90), ("95 %", 95), ("100 %", 100) }, s.WarnLoad, v => Change(x => x.WarnLoad = v, true))));
        }
        p.Children.Add(Option("Overheat alarm", "Red frame in the sidebar and a notice in the corner of the monitor", Toggle(s.Alarm, v => Change(x => x.Alarm = v, true))));
        if (s.Alarm)
        {
            p.Children.Add(Option("Alarm from", $"CPU or GPU at or above {s.AlarmTemp} °C", Choice(new[] { ("85 °C", 85), ("90 °C", 90), ("95 °C", 95), ("100 °C", 100) }, s.AlarmTemp, v => Change(x => x.AlarmTemp = v, true))));
            p.Children.Add(Option("For", $"{s.AlarmSeconds} seconds in a row", Choice(new[] { ("5 s", 5), ("10 s", 10), ("30 s", 30), ("60 s", 60) }, s.AlarmSeconds, v => Change(x => x.AlarmSeconds = v, true))));
            p.Children.Add(Option("Sound", "Windows warning sound with the notice", Toggle(s.AlarmSound, v => Change(x => x.AlarmSound = v))));
        }
        return p;
    }

    // ---------------------------------------------------------------- Animation
    // The switches, grouped: one bar for the motion as a whole (on/off, quick choice, speed, hero motion), then two
    // cards side by side, effects that follow the values and short effects on events, each with a switch for the
    // whole card. The quick choice is marked only while the switches match it exactly.
    private static readonly (string Icon, string Colour, string Title, string Hint, Func<VitraSettings, bool> Get, Action<VitraSettings, bool> Set)[] TempEffects =
    {
        ("♨", "#DDE6F0", "Steam", "over hot liquids, from about 72 °C", x => x.FxSteam, (x, v) => x.FxSteam = v),
        ("❄", "#C8EBFF", "Frost", "glasses mist up and get ice glints below 35 °C", x => x.FxFrost, (x, v) => x.FxFrost = v),
        ("✦", "#FFC85A", "Sparks", "sparks and flicker at full load, from 88 %; rising sparks, embers and dust", x => x.FxSparks, (x, v) => x.FxSparks = v),
        ("◈", "#E8C878", "3D motion", "floating and a slow sway in 3D: Luxury 3D, Ringed Planets, Geode, Jellyfish", x => x.Fx3DMotion, (x, v) => x.Fx3DMotion = v),
        ("◇", "#F0D8A0", "Idle life", "the 30 stillest designs hover gently, with a sheen, a breathing glow and glints", x => x.FxIdleLife, (x, v) => x.FxIdleLife = v),
        ("☄", "#9AD0FF", "Comets", "comets on orbit rings: Luxury 3D, Ringed Planets, Vortex Tubes", x => x.FxOrbits, (x, v) => x.FxOrbits = v),
        ("✺", "#FFE9A8", "Soft glow", "the liquid glows softly and lights the floor under the glass", x => x.FxGlow, (x, v) => x.FxGlow = v),
        ("≋", "#FFAA6E", "Heat shimmer", "the air shimmers above hot glasses, from about 80 °C", x => x.SmartShimmer, (x, v) => x.SmartShimmer = v),
        ("∘", "#DCF0FF", "Bubbles by load", "more bubbles under load, never faster", x => x.SmartBubbles, (x, v) => x.SmartBubbles = v),
    };
    private static readonly (string Icon, string Colour, string Title, string Hint, Func<VitraSettings, bool> Get, Action<VitraSettings, bool> Set)[] EventEffects =
    {
        ("∿", "#78C8FF", "Slosh", "the liquid swings and splashes when a value jumps", x => x.FxSlosh && x.SmartPhysics, (x, v) => { x.FxSlosh = v; x.SmartPhysics = v; }),
        ("⁂", "#9AE0FF", "Splash", "a value jump throws a crown of liquid and droplets up out of the glass", x => x.SmartSplash, (x, v) => x.SmartSplash = v),
        ("◉", "#C8AAFF", "Light pulse", "a load spike: a ring of light runs up the liquid", x => x.SmartPulse, (x, v) => x.SmartPulse = v),
        ("❆", "#DCF0FF", "Freeze", "below 32 °C the liquid slowly freezes over", x => x.SmartFreeze, (x, v) => x.SmartFreeze = v),
        ("⇈", "#FFB070", "Boil over", "at the alarm limit the liquid foams up and spills over", x => x.SmartBoilOver, (x, v) => x.SmartBoilOver = v),
        ("⤓", "#78C8FF", "Fill at start", "when Sentinel starts the glasses fill up, needles sweep and counters roll up", x => x.SmartBootFill, (x, v) => x.SmartBootFill = v),
    };
    /// <summary>The quick choices: which effects each one turns on (hero motion and speed stay as they are).</summary>
    private static readonly (string Label, string[] On)[] AnimPresets =
    {
        ("Quiet", Array.Empty<string>()),
        ("Normal", new[] { "Steam", "Frost", "Bubbles by load", "3D motion", "Idle life", "Comets", "Soft glow", "Slosh", "Splash", "Boil over", "Fill at start" }),
        ("Everything", TempEffects.Concat(EventEffects).Select(e => e.Title).ToArray()),
    };

    private Control AnimationPage()
    {
        var all = TempEffects.Concat(EventEffects).ToArray();
        var p = new StackPanel { Spacing = 12 };
        p.Children.Add(Heading("Animation", "Bubbles, waves and flowing coolant. The animation rests while a game or video fills the monitor.", () => Change(v =>
        {
            var d = new VitraSettings(); v.Animation = true; v.AnimationTempo = d.AnimationTempo; v.IntervalMs = d.IntervalMs; v.FxHeroMotion = d.FxHeroMotion; v.SoftDesignChange = d.SoftDesignChange; v.DesignSweep = d.DesignSweep; v.SmartEffects = true;
            foreach (var e in all) e.Set(v, e.Get(d));
        }, true)));

        // the bar: animation on/off, quick choice, speed, hero motion
        string? preset = AnimPresets.FirstOrDefault(q => all.All(e => e.Get(s) == q.On.Contains(e.Title))).Label;
        Control Cell(string label, Control c) => new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 34, 6), Children = { Text(label, 13, Soft, FontWeight.SemiBold), c } };
        var bar = new WrapPanel { Orientation = Orientation.Horizontal };
        bar.Children.Add(Cell("Animation", Toggle(s.Animation, v => Change(x => x.Animation = v))));
        bar.Children.Add(Cell("Quick choice", Choice(AnimPresets.Select(q => (q.Label, q.Label)), preset ?? "", v => Change(x =>
        {
            var on = AnimPresets.First(q => q.Label == v).On; x.SmartEffects = true;
            foreach (var e in all) e.Set(x, on.Contains(e.Title));
        }, true))));
        bar.Children.Add(Cell("Speed", Choice(new[] { ("Slow", "slowest"), ("Calm", "slow"), ("Normal", "normal"), ("Fast", "fast") }, s.AnimationTempo, v => Change(x => x.AnimationTempo = v, true))));
        bar.Children.Add(Cell("Hero motion", Toggle(s.FxHeroMotion, v => Change(x => x.FxHeroMotion = v, true))));
        bar.Children.Add(Cell("Soft design change", Toggle(s.SoftDesignChange, v => Change(x => x.SoftDesignChange = v))));
        bar.Children.Add(Cell("Sweep on design change", Toggle(s.DesignSweep, v => Change(x => x.DesignSweep = v))));
        p.Children.Add(Box(bar, 18));

        // two cards side by side
        Control GroupCard(string title, string hint, (string Icon, string Colour, string Title, string Hint, Func<VitraSettings, bool> Get, Action<VitraSettings, bool> Set)[] items)
        {
            var list = new StackPanel { Spacing = 10 };
            bool any = items.Any(e => e.Get(s));
            var groupSwitch = Toggle(any, v => Change(x => { x.SmartEffects = true; foreach (var e in items) e.Set(x, v); }, true));
            var head = new DockPanel();
            DockPanel.SetDock(groupSwitch, Dock.Right); groupSwitch.VerticalAlignment = VerticalAlignment.Center; head.Children.Add(groupSwitch);
            var ht = Text(hint, 12, Soft); ht.TextWrapping = TextWrapping.Wrap;
            head.Children.Add(new StackPanel { Spacing = 3, Children = { Text(title, 16, Ink, FontWeight.Bold), ht } });
            list.Children.Add(head);
            list.Children.Add(new Border { Height = 1, Background = Edge, Margin = new Thickness(0, 2, 0, 2) });
            foreach (var e in items)
            {
                var row = new DockPanel();
                var icon = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(8), Background = Brush("#1C2028"), Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center,
                    Child = new TextBlock { Text = e.Icon, FontSize = 15, Foreground = Brush(e.Colour), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
                DockPanel.SetDock(icon, Dock.Left); row.Children.Add(icon);
                var t = Toggle(e.Get(s), v => Change(x => { x.SmartEffects = true; e.Set(x, v); }, true));
                t.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(t, Dock.Right); row.Children.Add(t);
                var h = Text(e.Hint, 12, Soft); h.TextWrapping = TextWrapping.Wrap;
                row.Children.Add(new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center, Children = { Text(e.Title, 14, Ink, FontWeight.SemiBold), h } });
                list.Children.Add(row);
            }
            var box = Box(list, 18); box.BorderBrush = Edge; box.VerticalAlignment = VerticalAlignment.Top;
            return new Border { BorderBrush = GoldB, BorderThickness = new Thickness(0, 3, 0, 0), CornerRadius = new CornerRadius(12), Child = box, VerticalAlignment = VerticalAlignment.Top };
        }
        var cards = new Grid { ColumnDefinitions = new ColumnDefinitions("*,14,*") };
        var c1 = GroupCard("Temperature & load", "Effects that follow your values", TempEffects);
        var c2 = GroupCard("Events", "Short effects when something happens", EventEffects);
        Grid.SetColumn(c1, 0); Grid.SetColumn(c2, 2); cards.Children.Add(c1); cards.Children.Add(c2);
        p.Children.Add(cards);

        p.Children.Add(Option("Sensor update", "How often the values are read", Choice(new[] { ("0.5 s", 500), ("1 s", 1000), ("2 s", 2000), ("3 s", 3000), ("5 s", 5000) }, s.IntervalMs, v => Change(x => x.IntervalMs = v, true))));
        return p;
    }

    // ---------------------------------------------------------------- About
    /// <summary>Extras: the phone view with a QR code to scan.</summary>
    private Control ExtrasPage()
    {
        var p = new StackPanel { Spacing = 12 };
        p.Children.Add(Heading("Extras", "The sidebar on your phone – over your own Wi-Fi, no app.", () => Change(x => { var d = new VitraSettings(); x.PhoneView = d.PhoneView; x.PhonePort = d.PhonePort; x.PhoneSmooth = d.PhoneSmooth; }, true)));
        p.Children.Add(Option("Phone view", "Off: nothing is reachable. On: phones in your Wi-Fi can open the sidebar. Only the picture is sent – nothing can be changed through it.",
            Toggle(s.PhoneView, v => Change(x => x.PhoneView = v, true))));
        p.Children.Add(Option("Port", "Change it only if another program uses this port", Choice(new[] { ("8765", 8765), ("8766", 8766), ("8080", 8080) }, s.PhonePort, v => Change(x => x.PhonePort = v, true))));
        p.Children.Add(Option("Motion", "Saving: 1 picture a second. Normal: 12. Smooth: 30 – the animations run fluid like on the PC, uses more Wi-Fi", Choice(new[] { ("Saving", 0), ("Normal", 1), ("Smooth", 2) }, s.PhoneSmooth, v => Change(x => x.PhoneSmooth = v, true))));
        if (!s.PhoneView) return p;
        string? address = controller.PhoneAddress;
        if (!controller.PhoneFailed && address != null && address.Contains('<'))
        {
            var w = Text("This PC is not in a home network (no Wi-Fi or LAN address found). Connect it to your router, then the address and the QR code appear here.", 14, GoldB); w.TextWrapping = TextWrapping.Wrap;
            p.Children.Add(Box(w, 18)); return p;
        }
        if (controller.PhoneFailed || address == null)
        {
            var w = Text(controller.PhoneFailed ? $"Could not start: {address}. Choose another port." : "Starting …", 14, GoldB); w.TextWrapping = TextWrapping.Wrap;
            p.Children.Add(Box(w, 18)); return p;
        }
        // the QR code: dark modules on white, as every phone camera reads them
        Control qr;
        try
        {
            using var gen = new QRCoder.QRCodeGenerator();
            using var data = gen.CreateQrCode(address, QRCoder.QRCodeGenerator.ECCLevel.M);
            byte[] png = new QRCoder.PngByteQRCode(data).GetGraphic(10);
            qr = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(14), Padding = new Thickness(10), Width = 240, Height = 240,
                Child = new Image { Source = new Bitmap(new MemoryStream(png)), Stretch = Stretch.Uniform } };
        }
        catch (Exception e) { Platform.Log(e, "qr"); qr = Text("QR code not available", 13, Soft); }
        var steps = new StackPanel { Spacing = 10, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(24, 0, 0, 0) };
        steps.Children.Add(Text("Scan with your phone", 20, Ink, FontWeight.SemiBold));
        var addr = new SelectableTextBlock { Text = address, FontSize = 22, Foreground = GoldB, FontWeight = FontWeight.SemiBold };
        steps.Children.Add(addr);
        foreach (string line in new[] { "1.  Phone in the same Wi-Fi as this PC", "2.  Open the camera and point it at the code – or type the address", "3.  Add the page to the home screen for a full-screen sidebar", "Windows may ask once to allow Sentinel in your network: choose Private networks." })
        { var t = Text(line, 13, Soft); t.TextWrapping = TextWrapping.Wrap; steps.Children.Add(t); }
        var row = new DockPanel(); DockPanel.SetDock(qr, Dock.Left); row.Children.Add(qr); row.Children.Add(steps);
        p.Children.Add(Box(row, 20));
        return p;
    }

    private Control AboutPage()
    {
        var p = new StackPanel { Spacing = 14 };
        var logo = new Image { Width = 120, Height = 120, Source = new Bitmap(AssetLoader.Open(new Uri("avares://Sentinel/Assets/nemesis-256.png"))) };
        p.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18, Children = { logo, new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 4, Children = { Text("NemeSIS Sentinel", 34, GoldB, FontWeight.Bold), Text("Your hardware, in glass and light.", 16, Ink), Text("a NemeSIS production · version " + typeof(SettingsWindow).Assembly.GetName().Version?.ToString(3) + " · Golden Touch", 13, Soft) } } } });
        p.Children.Add(Option("Administrator", Platform.IsAdministrator ? "Sentinel runs as administrator: all sensors can be read." : "Without administrator rights some temperatures are missing.",
            Platform.IsAdministrator || controller.Demo ? Text(Platform.IsAdministrator ? "Yes" : "Demo", 14, GoldB) : Button("Restart as administrator", Platform.RestartElevated)));
        p.Children.Add(Option("Sensors", controller.SourceText + ".", Text("", 1, Soft)));
        p.Children.Add(PawnIoOption());
        p.Children.Add(Option("PawnIO button in the sidebar", "Shown while the driver is missing", Toggle(s.PawnIoHint, v => Change(x => x.PawnIoHint = v, true))));
        p.Children.Add(Option("Program file", Platform.ExePath, Text("", 1, Soft)));
        p.Children.Add(Option("Exit Sentinel", null, Button("Exit", controller.Exit)));
        var credits = Text("Sensor libraries: LibreHardwareMonitor (MPL-2.0), Open Hardware Monitor driverless subset (MPL-2.0). QR codes: QRCoder (MIT). Fonts: Inter and Space Grotesk (SIL OFL 1.1).", 11, Soft);
        credits.TextWrapping = TextWrapping.Wrap;
        p.Children.Add(credits);
        return p;
    }

    /// <summary>PawnIO: installed version, or a button that downloads the official installer and opens it.</summary>
    private Control PawnIoOption()
    {
        string? v = PawnIo.Version;
        string text = v != null ? $"Driver for CPU, board, fan and voltage sensors · installed ({v})"
            : "Driver for CPU, board, fan and voltage sensors · not installed. The button downloads the official signed installer from GitHub (pawnio.eu) and opens it; Windows asks for administrator rights. Note: some anti-cheat systems have flagged PawnIO before.";
        Control right = controller.Demo ? Text("Demo", 14, GoldB)
            : v != null ? Text("Installed", 14, GoldB)
            : PawnIo.Busy ? Text("Installer open…", 14, Soft)
            : Button("Install PawnIO", () => { controller.InstallPawnIo(); DispatcherTimer.RunOnce(() => Show(current), TimeSpan.FromMilliseconds(300)); });
        return Option("PawnIO driver", text, right);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape && !e.Handled) { e.Handled = true; Close(); }
    }

    private static Button Button(string label, Action click) { var b = new Button { Content = label, Padding = new Thickness(14, 8), CornerRadius = new CornerRadius(10) }; b.Click += (_, _) => click(); return b; }
}
