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
foreach (string page in new[] { "Designs", "Position & Layout", "Sensors", "Colours", "Warnings", "Animation", "About" })
{
    var nav = settings.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == page));
    nav?.Command?.Execute(null);
    nav?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
    Shot(settings, "settings-" + page.Split(' ')[0].ToLowerInvariant());
    if (page == "Designs")
        foreach (var (y, n) in new[] { (900.0, 2), (2200.0, 3) })
        {
            var sv = settings.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(v => v.Extent.Height > 2000);
            if (sv == null) break;
            sv.Offset = new Avalonia.Vector(0, y);
            Shot(settings, "settings-designs-" + n);
            sv.Offset = new Avalonia.Vector(0, 0);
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
settings.Close();

foreach (Edge edge in new[] { Edge.Right, Edge.Top })
{
    var s = controller.Settings.Copy(); s.Edge = edge; s.Animation = false;
    var view = new GlassView(s);
    view.Apply(s);
    view.Update(controller.LastReadout!);
    var win = new Window { Content = view, Width = edge == Edge.Top ? 1920 : 380, Height = edge == Edge.Top ? 220 : 1080, Background = Avalonia.Media.Brushes.Black };
    Shot(win, "sidebar-" + edge.ToString().ToLowerInvariant());
    win.Close();
}
{
    var s = controller.Settings.Copy(); s.Columns = 2; s.Animation = false;
    var view = new GlassView(s); view.Apply(s); view.Update(controller.LastReadout!);
    var win = new Window { Content = view, Width = 760, Height = 1080, Background = Avalonia.Media.Brushes.Black };
    Shot(win, "sidebar-wide"); win.Close();
}
{ var aw = new AlarmWindow("CPU 97 °C", 95, 10); Shot(aw, "alarm"); aw.Close(); }
Console.WriteLine("ok");

public sealed class ShotApp : Application
{
    public override void Initialize() { Styles.Add(new FluentTheme()); RequestedThemeVariant = ThemeVariant.Dark; VitraApp.UseGold(this); }
}
