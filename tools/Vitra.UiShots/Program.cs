using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Vitra.App;
using Vitra.Core;

// Screenshots of the real app windows (settings pages and the sidebar control), rendered headless.
string output = Path.GetFullPath(args.FirstOrDefault() ?? "ui");
Directory.CreateDirectory(output);
AppBuilder.Configure<ShotApp>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).WithInterFont().SetupWithoutStarting();

var controller = new Controller(null!, demo: true) { ReadOnlySettings = true };
controller.ReadOnce();

void Shot(Window w, string name)
{
    w.Show();
    for (int i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); w.CaptureRenderedFrame(); }
    using var frame = w.CaptureRenderedFrame() ?? throw new InvalidOperationException(name);
    frame.Save(Path.Combine(output, name + ".png"));
}

var settings = new SettingsWindow(controller);
foreach (string page in new[] { "Designs", "Position & Layout", "Sensors", "Colours", "Warnings", "Animation", "Extras", "About" })
{
    var nav = settings.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == page));
    nav?.Command?.Execute(null);
    nav?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
    Shot(settings, "settings-" + page.Split(' ')[0].ToLowerInvariant());
    if (page == "Extras")
    {
        // switch the phone view on: the page shows the address and the QR code
        var tg = settings.GetVisualDescendants().OfType<ToggleSwitch>().FirstOrDefault();
        if (tg != null) { tg.IsChecked = true; for (int i = 0; i < 6; i++) Dispatcher.UIThread.RunJobs(); Shot(settings, "settings-extras-on"); tg.IsChecked = false; Dispatcher.UIThread.RunJobs(); }
    }
    if (page == "Designs")
        foreach (var (y, n) in new[] { (900.0, 2), (2200.0, 3) })
        {
            var sv = settings.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(v => v.Extent.Height > 2000);
            if (sv == null) break;
            sv.Offset = new Avalonia.Vector(0, y);
            Shot(settings, "settings-designs-" + n);
            sv.Offset = new Avalonia.Vector(0, 0);
        }
    if (page == "Designs")
    {
        // the group buttons: one group alone, a search inside it, a search with no result, and back to all
        Button Chip(string start) => settings.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Content is string c && c.StartsWith(start));
        void Click(Button b) => b?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        var box = settings.GetVisualDescendants().OfType<TextBox>().FirstOrDefault();
        if (settings.GetVisualDescendants().OfType<Button>().Any(b => b.Content is StackPanel p &&
            p.Children.OfType<TextBlock>().Any(t => t.Text == Designs.Mechanics)))
            throw new InvalidOperationException("Duplicate Mechanics navigation item");
        var mechanics = Chip(Designs.Mechanics) ?? throw new InvalidOperationException("Missing Mechanics filter");
        Click(mechanics);
        Shot(settings, "settings-mechanics");
        var cards = settings.GetVisualDescendants().OfType<Button>().Where(b => Equals(ToolTip.GetTip(b), Designs.Mechanics)).ToList();
        int expectedCards = Designs.All.Count(d => d.Family == Designs.Mechanics);
        if (cards.Count != expectedCards) throw new InvalidOperationException($"Mechanics cards: {cards.Count}, expected {expectedCards}");
        Console.WriteLine($"NemeSIS Mechanics: {cards.Count} cards");
        var mechanicsScroll = settings.GetVisualDescendants().OfType<ScrollViewer>()
            .OrderByDescending(x => x.Extent.Height).FirstOrDefault();
        if (mechanicsScroll != null)
        {
            mechanicsScroll.Offset = new Vector(0, Math.Max(0, mechanicsScroll.Extent.Height - mechanicsScroll.Viewport.Height));
            Shot(settings, "settings-mechanics-workshop");
            mechanicsScroll.Offset = new Vector(0, 0);
        }
        Click(Chip("Real 3D")); Shot(settings, "settings-designs-group");
        if (box != null) { box.Text = "ring"; Shot(settings, "settings-designs-group-search"); box.Text = "zzzz"; Shot(settings, "settings-designs-none"); box.Text = ""; }
        Click(Chip("All ")); Shot(settings, "settings-designs-back");
        Click(cards[0]);
        if (controller.Settings.Design == Designs.StackedDies)
            throw new InvalidOperationException("Could not activate a different design before the Glassworks test");
        var coolantGroup = Chip(Designs.GlassworksCoolant) ?? throw new InvalidOperationException("Missing Glassworks Coolant filter");
        if (!Equals(coolantGroup.Content, "Glassworks Coolant   13"))
            throw new InvalidOperationException("Glassworks Coolant should list thirteen designs");
        Click(coolantGroup);
        Shot(settings, "settings-glassworks-coolant");
        var coolantCards = settings.GetVisualDescendants().OfType<Button>()
            .Where(b => Equals(ToolTip.GetTip(b), Designs.GlassworksCoolant)).ToArray();
        var coolantIds = Designs.All.Where(d => d.Family == Designs.GlassworksCoolant).Select(d => d.Id);
        if (!coolantCards.Select(Avalonia.Automation.AutomationProperties.GetAutomationId).SequenceEqual(coolantIds))
            throw new InvalidOperationException("Incorrect Glassworks Coolant catalogue");
        foreach (var id in coolantIds)
        {
            var card = settings.GetVisualDescendants().OfType<Button>()
                .Single(b => Avalonia.Automation.AutomationProperties.GetAutomationId(b) == id);
            Click(card);
            if (controller.Settings.Design != id)
                throw new InvalidOperationException($"Could not activate {id}");
        }
        Console.WriteLine($"Glassworks Coolant: {coolantCards.Length} visible and selectable");
        var instruments = Chip(Designs.GlassworksInstruments) ?? throw new InvalidOperationException("Missing Glassworks Instruments filter");
        if (!Equals(instruments.Content, "Glassworks Instruments   30"))
            throw new InvalidOperationException("Glassworks Instruments should list thirty-one designs");
        Click(instruments);
        Shot(settings, "settings-glassworks-instruments");
        var instrumentCards = settings.GetVisualDescendants().OfType<Button>()
            .Where(b => Equals(ToolTip.GetTip(b), Designs.GlassworksInstruments)).ToArray();
        var instrumentIds = Designs.All.Where(d => d.IsGlassworksInstrument()).Select(d => d.Id);
        if (!instrumentCards.Select(Avalonia.Automation.AutomationProperties.GetAutomationId).SequenceEqual(instrumentIds))
            throw new InvalidOperationException("Incorrect Glassworks Instruments catalogue");
        foreach (var card in instrumentCards)
        {
            string? id = Avalonia.Automation.AutomationProperties.GetAutomationId(card);
            Click(card);
            if (controller.Settings.Design != id)
                throw new InvalidOperationException($"Could not activate {id}");
        }
        Console.WriteLine($"Glassworks Instruments: {instrumentCards.Length} visible and selectable");
        var lab = Chip(Designs.InstrumentLab) ?? throw new InvalidOperationException("Missing NemeSIS Instrument Lab filter");
        if (!Equals(lab.Content, "NemeSIS Instrument Lab   21"))
            throw new InvalidOperationException("Instrument Lab should list 21 designs");
        Click(lab);
        Shot(settings, "settings-instrument-lab");
        var labCards = settings.GetVisualDescendants().OfType<Button>()
            .Where(b => Equals(ToolTip.GetTip(b), Designs.InstrumentLab)).ToArray();
        var labIds = Designs.All.Where(d => d.Family == Designs.InstrumentLab).Select(d => d.Id);
        if (!labCards.Select(Avalonia.Automation.AutomationProperties.GetAutomationId).SequenceEqual(labIds))
            throw new InvalidOperationException("Incorrect Instrument Lab catalogue");
        foreach (var card in labCards)
        {
            Click(card);
            if (controller.Settings.Design != Avalonia.Automation.AutomationProperties.GetAutomationId(card))
                throw new InvalidOperationException("Could not activate an Instrument Lab design");
        }
        Console.WriteLine($"Instrument Lab: {labCards.Length} visible and selectable");
        var glassworks = Chip(Designs.Glassworks + "   ") ?? throw new InvalidOperationException("Missing Glassworks filter");
        if (!Equals(glassworks.Content, "Glassworks   40"))
            throw new InvalidOperationException("The Glassworks filter should show its 40 designs like the other groups");
        Click(glassworks);
        Shot(settings, "settings-glassworks");
        var glassworksIds = settings.GetVisualDescendants().OfType<Button>()
            .Where(b => Equals(ToolTip.GetTip(b), Designs.Glassworks))
            .Select(Avalonia.Automation.AutomationProperties.GetAutomationId).ToArray();
        var expectedIds = Designs.All.Where(d => d.Family == Designs.Glassworks).Select(d => d.Id).ToArray();
        if (expectedIds.Length != 40 || !glassworksIds.SequenceEqual(expectedIds))
            throw new InvalidOperationException($"Incorrect Glassworks catalogue: {glassworksIds.Length} visible cards");
        var searchBox = settings.GetVisualDescendants().OfType<TextBox>().First();
        searchBox.Text = "Stacked Dies";
        Shot(settings, "settings-glassworks-search");
        var stacked = settings.GetVisualDescendants().OfType<Button>().Single(b => Equals(ToolTip.GetTip(b), Designs.Glassworks));
        if (!stacked.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == Designs.Get(Designs.StackedDies).Name))
            throw new InvalidOperationException("Stacked Dies missing from the Glassworks search");
        Click(stacked);
        if (controller.Settings.Design != Designs.StackedDies)
            throw new InvalidOperationException("Stacked Dies did not activate");
        Console.WriteLine($"Glassworks: {glassworksIds.Length} visible cards, Stacked Dies searchable and selectable");
        settings.GetVisualDescendants().OfType<TextBox>().First().Text = "Coolant Bank";
        Shot(settings, "settings-coolant-bank");
        var coolantBank = settings.GetVisualDescendants().OfType<Button>().Single(b => Equals(ToolTip.GetTip(b), Designs.Glassworks));
        if (Avalonia.Automation.AutomationProperties.GetAutomationId(coolantBank) != Designs.CoolantBank)
            throw new InvalidOperationException("Coolant Bank missing from the Glassworks search");
        Click(coolantBank);
        if (controller.Settings.Design != Designs.CoolantBank)
            throw new InvalidOperationException("Coolant Bank did not activate");
    }
    if (page is "Animation" or "About")
    {
        // long pages: one more picture scrolled to the end
        var sv = settings.GetVisualDescendants().OfType<ScrollViewer>().OrderByDescending(v => v.Extent.Height).FirstOrDefault();
        if (sv != null && sv.Extent.Height > sv.Viewport.Height + 20)
        {
            sv.Offset = new Avalonia.Vector(0, sv.Extent.Height - sv.Viewport.Height);
            Shot(settings, "settings-" + page.ToLowerInvariant() + "-2");
            sv.Offset = new Avalonia.Vector(0, 0);
        }
    }
}
// the gold Close button and the Esc key both close the settings window
{
    bool closed = false; settings.Closed += (_, _) => closed = true;
    var closeButton = settings.GetVisualDescendants().OfType<Button>().Single(b => b.Content is string c && c == "Close");
    closeButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
    Dispatcher.UIThread.RunJobs();
    if (!closed) throw new InvalidOperationException("Close button did not close the settings window");
    var again = new SettingsWindow(controller); bool closed2 = false; again.Closed += (_, _) => closed2 = true;
    again.Show(); Dispatcher.UIThread.RunJobs();
    again.KeyPressQwerty(Avalonia.Input.PhysicalKey.Escape, Avalonia.Input.RawInputModifiers.None);
    Dispatcher.UIThread.RunJobs();
    if (!closed2) throw new InvalidOperationException("Esc did not close the settings window");
    Console.WriteLine("settings: Close button and Esc close the window");
}

foreach (Edge edge in new[] { Edge.Right, Edge.Left, Edge.Top, Edge.Bottom })
{
    var s = controller.Settings.Copy(); s.Edge = edge; s.Animation = false;
    var view = new GlassView(s);
    view.Apply(s);
    view.Update(controller.LastReadout!);
    var win = new Window { Content = view, Width = s.Horizontal ? 1920 : 380, Height = s.Horizontal ? 220 : 1080, Background = Avalonia.Media.Brushes.Black };
    Shot(win, "sidebar-" + edge.ToString().ToLowerInvariant());
    int settingsRequests = 0;
    view.SettingsRequested += () => settingsRequests++;
    var gear = new Point(view.Bounds.Width - 22, 28);
    win.MouseDown(gear, Avalonia.Input.MouseButton.Left, Avalonia.Input.RawInputModifiers.None);
    win.MouseUp(gear, Avalonia.Input.MouseButton.Left, Avalonia.Input.RawInputModifiers.None);
    Dispatcher.UIThread.RunJobs();
    if (settingsRequests != 1)
        throw new InvalidOperationException($"The Sentinel gear did not open settings on the {edge} Glassworks sidebar.");
    win.Close();
}
{
    var s = controller.Settings.Copy(); s.Columns = 2; s.Animation = false;
    var view = new GlassView(s); view.Apply(s); view.Update(controller.LastReadout!);
    var win = new Window { Content = view, Width = 760, Height = 1080, Background = Avalonia.Media.Brushes.Black };
    Shot(win, "sidebar-wide"); win.Close();
}
{ var aw = new AlarmWindow("CPU 97 °C", 95, 10); Shot(aw, "alarm"); aw.Close(); }
// first start: the three steps, and what "Start Sentinel" changes
{
    var keep = controller.Settings.Copy();
    var w = new WizardWindow(controller);
    Shot(w, "wizard-1-where");
    w.Place = Edge.Left; w.GoTo(1);
    w.Picked.Add(2); w.GoTo(1);
    Shot(w, "wizard-2-style");
    w.Tempo = "normal"; w.GoTo(2);
    Thread.Sleep(200);
    Shot(w, "wizard-3-lively");
    if (w.Step != 2) throw new InvalidOperationException("wizard steps");
    w.GoTo(1); if (w.Step != 1) throw new InvalidOperationException("wizard back");
    w.Finish();
    var st = controller.Settings;
    string[] expected = WizardWindow.Styles[0].Designs.Concat(WizardWindow.Styles[2].Designs).ToArray();
    if (st.Fullscreen || st.Edge != Edge.Left) throw new InvalidOperationException("wizard: position");
    if (st.Design != expected[0] || !st.Favourites.SequenceEqual(expected)) throw new InvalidOperationException("wizard: style -> favourites " + string.Join(",", st.Favourites));
    if (!st.Animation || st.AnimationTempo != "normal") throw new InvalidOperationException("wizard: animation");
    if (!w.Finished) throw new InvalidOperationException("wizard did not finish");
    foreach (var (_, _, ids) in WizardWindow.Styles) foreach (var id in ids) if (Designs.All.All(d => d.Id != id)) throw new InvalidOperationException("wizard: unknown design " + id);
    // skip keeps everything as it was
    controller.Apply(keep.Copy());
    var w2 = new WizardWindow(controller); w2.Show(); Dispatcher.UIThread.RunJobs();
    w2.KeyPressQwerty(Avalonia.Input.PhysicalKey.Escape, Avalonia.Input.RawInputModifiers.None); Dispatcher.UIThread.RunJobs();
    if (w2.Finished || controller.Settings.Design != keep.Design || controller.Settings.Edge != keep.Edge) throw new InvalidOperationException("wizard: skip changed settings");
    Console.WriteLine("wizard: 3 steps, answers applied, Esc/skip keeps the defaults");
    controller.Apply(keep);
}
// the quick menu: a right click on the sidebar opens it, and its actions change the settings
{
    var keep = controller.Settings.Copy();
    var s = controller.Settings.Copy(); s.Animation = false;
    if (!s.Favourites.Contains(s.Design)) s.Favourites.Insert(0, s.Design);
    controller.Apply(s);
    var view = new GlassView(controller.Settings); view.Apply(controller.Settings); view.Update(controller.LastReadout!);
    // as on a real monitor: the sidebar at its real width on the right edge of a desktop
    view.Width = 380; view.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Right;
    var desk = new Avalonia.Media.LinearGradientBrush { StartPoint = new Avalonia.RelativePoint(0, 0, Avalonia.RelativeUnit.Relative), EndPoint = new Avalonia.RelativePoint(1, 1, Avalonia.RelativeUnit.Relative),
        GradientStops = { new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse("#1B2A3A"), 0), new Avalonia.Media.GradientStop(Avalonia.Media.Color.Parse("#080B10"), 1) } };
    var win = new Window { Content = new Panel { Background = desk, Children = { view } }, Width = 1600, Height = 1080, Background = Avalonia.Media.Brushes.Black };
    win.Show(); Dispatcher.UIThread.RunJobs();
    int menus = 0, settingsOpened = 0; view.MenuRequested += () => menus++; view.SettingsRequested += () => settingsOpened++;
    var spot = new Point(1600 - 380 + 150, 500);
    win.MouseDown(spot, Avalonia.Input.MouseButton.Right, Avalonia.Input.RawInputModifiers.None);
    win.MouseUp(spot, Avalonia.Input.MouseButton.Right, Avalonia.Input.RawInputModifiers.None);
    Dispatcher.UIThread.RunJobs();
    if (menus != 1 || settingsOpened != 0) throw new InvalidOperationException($"right click: {menus} menus, {settingsOpened} settings");
    var menu = SidebarMenu.Build(controller);
    menu.PlacementRect = new Rect(150, 300, 1, 1); menu.Placement = PlacementMode.LeftEdgeAlignedTop;
    menu.Open(view);
    for (int i = 0; i < 6; i++) Dispatcher.UIThread.RunJobs();
    var favs = menu.Items.OfType<MenuItem>().First(m => m.Header is StackPanel p && p.Children.OfType<TextBlock>().Any(t => t.Text == "Favourites"));
    favs.IsSubMenuOpen = true;
    for (int i = 0; i < 6; i++) Dispatcher.UIThread.RunJobs();
    Shot(win, "sidebar-menu");
    int rootN = 0;
    foreach (var root in new Avalonia.Visual[] { menu, favs.Items.OfType<MenuItem>().First() }.Select(v => TopLevel.GetTopLevel(v)).Where(t => t != null && t != win).Distinct())
    {
        for (int i = 0; i < 4; i++) { Dispatcher.UIThread.RunJobs(); root!.CaptureRenderedFrame(); }
        using var f = root!.CaptureRenderedFrame(); f?.Save(Path.Combine(output, $"sidebar-menu-popup{rootN++}.png"));
    }
    menu.Close();
    Console.WriteLine($"quick menu: {menu.Items.Count} entries, {favs.Items.Count} favourites, {rootN} popup pictures");
    // the actions
    string start = controller.Settings.Design;
    controller.StepDesign(1); string next = controller.Settings.Design;
    controller.StepDesign(-1);
    if (next == start || controller.Settings.Design != start) throw new InvalidOperationException("next / previous design");
    var ordered = Controller.Ordered;
    controller.ShowDesign(ordered[^1].Id); controller.StepDesign(1);
    if (controller.Settings.Design != ordered[0].Id) throw new InvalidOperationException("next design does not wrap around");
    bool fav = controller.IsFavourite; controller.ToggleFavourite();
    if (controller.IsFavourite == fav) throw new InvalidOperationException("favourite toggle");
    controller.ToggleFavourite();
    controller.SetPlace(Edge.Top); if (!controller.Settings.Horizontal || controller.Settings.Edge != Edge.Top) throw new InvalidOperationException("position top");
    controller.SetPlace(null); if (!controller.Settings.Fullscreen) throw new InvalidOperationException("fullscreen");
    controller.SetPlace(Edge.Left); if (controller.Settings.Fullscreen || controller.Settings.Edge != Edge.Left) throw new InvalidOperationException("position left");
    controller.SetLiveliness("still"); if (controller.Settings.Animation || controller.Liveliness != "still") throw new InvalidOperationException("still");
    controller.SetLiveliness("fast"); if (!controller.Settings.Animation || controller.Settings.AnimationTempo != "fast") throw new InvalidOperationException("lively");
    var seen = new HashSet<string>(); for (int i = 0; i < 20; i++) { controller.SurpriseDesign(); seen.Add(controller.Settings.Design); }
    if (seen.Count < 5) throw new InvalidOperationException("surprise me picks too few designs");
    Console.WriteLine("quick menu actions: next, previous, wrap, favourite, position, animation, surprise ok");
    controller.Apply(keep);
    win.Close();
}
// Essentials: one column and two columns
foreach (int cols in new[] { 1, 2 })
{
    var s = controller.Settings.Copy(); s.Columns = cols; s.Essentials = true; s.Animation = false;
    var view = new GlassView(s); view.Apply(s); view.Update(controller.LastReadout!);
    var win = new Window { Content = view, Width = cols == 2 ? 760 : 380, Height = 1080, Background = Avalonia.Media.Brushes.Black };
    Shot(win, cols == 2 ? "sidebar-essentials-wide" : "sidebar-essentials"); win.Close();
}
// Soft design change: a picture in the middle of the blend
{
    var s = controller.Settings.Copy(); s.Animation = true; s.Design = "glass-cylinders";
    var view = new GlassView(s); view.Apply(s); view.Update(controller.LastReadout!);
    var win = new Window { Content = view, Width = 380, Height = 1080, Background = Avalonia.Media.Brushes.Black };
    win.Show(); for (int i = 0; i < 4; i++) { Dispatcher.UIThread.RunJobs(); win.CaptureRenderedFrame(); }
    var s2 = s.Copy(); s2.Design = "lux-liquid-orbs"; view.Apply(s2); view.Update(controller.LastReadout!);
    Thread.Sleep(300);
    Shot(win, "soft-change-middle"); Thread.Sleep(500); Shot(win, "soft-change-end"); win.Close();
}
// Sweep after a design change: pictures at .2 s, .4 s and .8 s
{
    var s = controller.Settings.Copy(); s.Animation = true; s.Design = "glass-cylinders"; s.SoftDesignChange = false;
    var view = new GlassView(s); view.Apply(s); view.Update(controller.LastReadout!);
    var win = new Window { Content = view, Width = 380, Height = 1080, Background = Avalonia.Media.Brushes.Black };
    win.Show(); for (int i = 0; i < 4; i++) { Dispatcher.UIThread.RunJobs(); win.CaptureRenderedFrame(); }
    var s2 = s.Copy(); s2.Design = "lux-chronograph"; view.Apply(s2);
    var sw = System.Diagnostics.Stopwatch.StartNew();
    foreach (int ms in new[] { 200, 400, 800, 1200 }) { while (sw.ElapsedMilliseconds < ms) Thread.Sleep(5); view.InvalidateVisual(); Shot(win, "sweep-" + ms); Console.WriteLine($"sweep shot {ms} at {sw.ElapsedMilliseconds} ms"); }
    win.Close();
}
// Phone view: the server answers on this machine with the page, a picture, and "not found"
{
    var phone = new PhoneServer(() => controller.LastReadout, () => controller.Settings);
    phone.Apply(true, 18765);
    Console.WriteLine($"phone: running {phone.Running}, error {phone.Error ?? "none"}, address {PhoneServer.LocalAddress() ?? "none"}");
    using var http = new HttpClient();
    string page = http.GetStringAsync("http://127.0.0.1:18765/").Result;
    byte[] jpg = http.GetByteArrayAsync("http://127.0.0.1:18765/frame.jpg?w=720").Result;
    File.WriteAllBytes(Path.Combine(output, "phone-frame.jpg"), jpg);
    var miss = http.GetAsync("http://127.0.0.1:18765/settings.json").Result;
    var post = http.PostAsync("http://127.0.0.1:18765/", new StringContent("x")).Result;
    Console.WriteLine($"phone: page {page.Length} chars, has img {page.Contains("frame.jpg")}, frame {jpg.Length} bytes, other path {(int)miss.StatusCode}, POST {(int)post.StatusCode}");
    Console.WriteLine($"phone: private 192.168.1.20 {PhoneServer.IsPrivate(System.Net.IPAddress.Parse("192.168.1.20"))}, 10.0.0.5 {PhoneServer.IsPrivate(System.Net.IPAddress.Parse("10.0.0.5"))}, 8.8.8.8 {PhoneServer.IsPrivate(System.Net.IPAddress.Parse("8.8.8.8"))}, 172.32.0.1 {PhoneServer.IsPrivate(System.Net.IPAddress.Parse("172.32.0.1"))}");
    // the live stream: count the pictures in two seconds for each motion setting
    foreach (int sm in new[] { 0, 1, 2 })
    {
        controller.Settings.PhoneSmooth = sm;
        using var c2 = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        using var resp = c2.GetAsync("http://127.0.0.1:18765/stream.mjpg?w=720", HttpCompletionOption.ResponseHeadersRead).Result;
        using var st = resp.Content.ReadAsStreamAsync().Result;
        var buf2 = new byte[1 << 16]; int frames = 0; long bytes = 0; var t0 = System.Diagnostics.Stopwatch.StartNew(); var text = new System.Text.StringBuilder();
        while (t0.ElapsedMilliseconds < 2000) { int n2 = st.Read(buf2, 0, buf2.Length); if (n2 <= 0) break; bytes += n2; text.Append(System.Text.Encoding.Latin1.GetString(buf2, 0, n2)); }
        frames = System.Text.RegularExpressions.Regex.Matches(text.ToString(), "--frame").Count;
        Console.WriteLine($"phone stream smooth {sm}: {resp.Content.Headers.ContentType}, {frames} frames in 2 s, {bytes / 1024} KB");
    }
    controller.Settings.PhoneSmooth = 1;
    string st0 = http.GetStringAsync("http://127.0.0.1:18765/state.json").Result;
    controller.LastReadout!.Alarm = "CPU 97 °C";
    string st1 = http.GetStringAsync("http://127.0.0.1:18765/state.json").Result;
    controller.LastReadout.Alarm = null;
    Console.WriteLine($"phone state: {st0} -> {st1}");
    phone.Apply(false, 18765);
    // Rebind the exact endpoint to verify closure without enumerating system-wide listeners.
    if (phone.Running) throw new InvalidOperationException("Phone listener still open after shutdown");
    var probe = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Any,18765) { ExclusiveAddressUse = true };
    try { probe.Start(1); }
    finally { probe.Stop(); }
    Console.WriteLine("phone: off again -> closed True");
}
Console.WriteLine("ok");

public sealed class ShotApp : Application
{
    public override void Initialize() { Styles.Add(new FluentTheme()); RequestedThemeVariant = ThemeVariant.Dark; VitraApp.UseGold(this); }
}
