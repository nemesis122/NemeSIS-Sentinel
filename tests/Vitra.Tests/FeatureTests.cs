using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
using Xunit;

// Scene shares text and animation caches, as in the app under Scene.Gate.
[Xunit.Collection("Scene renderer")]
public class FeatureTests
{
    private static Readout Hot(double cpu, double gpu)
    {
        var set = new VitraSettings();
        var b = new ReadoutBuilder(); b.Build(Profiles.Get("amd-nvidia", 0), set); var r = b.Build(Profiles.Get("amd-nvidia", 1), set);
        var clone = (Readout)typeof(Readout).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(r, null)!;
        typeof(Readout).GetProperty("Cpu")!.SetValue(clone, r.Cpu! with { Temp = cpu, Fill = cpu / 100 });
        typeof(Readout).GetProperty("Gpu")!.SetValue(clone, r.Gpu! with { Temp = gpu, Fill = gpu / 100 });
        return clone;
    }

    [Fact]
    public void Alarm_needs_the_limit_for_the_set_time_and_repeats_only_after_five_minutes()
    {
        var s = new VitraSettings { AlarmTemp = 95, AlarmSeconds = 10 };
        var w = new AlarmWatch(); var t0 = new DateTime(2026, 12, 9, 12, 0, 0);
        Assert.Null(w.Check(Hot(96, 60), s, t0));
        Assert.Null(w.Check(Hot(96, 60), s, t0.AddSeconds(5)));
        Assert.Equal("CPU 96 °C", w.Check(Hot(96, 60), s, t0.AddSeconds(10)));
        Assert.Null(w.Check(Hot(97, 60), s, t0.AddSeconds(20)));      // no second notice so soon
        Assert.Equal("CPU 97 °C", w.Active);
        Assert.Null(w.Check(Hot(93, 60), s, t0.AddSeconds(25)));      // just below: still on
        Assert.NotNull(w.Active);
        Assert.Null(w.Check(Hot(90, 60), s, t0.AddSeconds(30)));      // 3 °C below: off
        Assert.Null(w.Active);
        s.Alarm = false;
        Assert.Null(w.Check(Hot(99, 99), s, t0.AddMinutes(20))); Assert.Null(w.Active);
    }

    [Fact]
    public void Warning_colours_start_at_the_limits()
    {
        var pal = new Palette(new VitraSettings { WarnTemp = 85, WarnLoad = 95 });
        Assert.Equal(0, pal.TempK(84));
        Assert.True(pal.TempK(85) > 0);
        Assert.Equal(1, pal.TempK(100));
        Assert.Equal(0, pal.LoadK(.94));
        Assert.True(pal.LoadK(.96) > 0);
        Assert.Equal(0, new Palette(new VitraSettings { WarnColours = false }).TempK(110));
    }

    [Fact]
    public void Effects_start_at_their_limits()
    {
        var s = new VitraSettings();
        Assert.Equal(0, Fx.ColdK(35, s)); Assert.True(Fx.ColdK(30, s) > 0);
        Assert.Equal(0, Fx.HotK(72, s)); Assert.True(Fx.HotK(80, s) > 0);
        Assert.Equal(0, Fx.LoadK(.87, s)); Assert.True(Fx.LoadK(.9, s) > 0);
        s.FxFrost = false; Assert.Equal(0, Fx.ColdK(10, s));
    }

    [Fact]
    public void Settings_keep_3d_lower_part_two_columns_and_limits()
    {
        var s = new VitraSettings { LowerPart = "3d", Columns = 2, WideWidth = 5000, WarnTemp = 10, AlarmTemp = 500 };
        s.Clamp();
        Assert.Equal("3d", s.LowerPart);
        Assert.Equal(2, s.Columns);
        Assert.Equal(VitraSettings.MaxWideWidth, s.Width);
        Assert.Equal(50, s.WarnTemp);
        Assert.Equal(115, s.AlarmTemp);
    }

    [Fact]
    public void Wide_sidebar_draws_every_design_without_errors()
    {
        foreach (var d in Designs.All)
        {
            var set = new VitraSettings { Design = d.Id, Columns = 2 };
            using var surf = SKSurface.Create(new SKImageInfo(760, 1080));
            new Scene(surf.Canvas, Hot(97, 40), set, 2.1f, null).Draw(760, 1080, "21:47");
        }
    }

    [Fact]
    public void Without_administrator_rights_the_sidebar_shows_a_button()
    {
        foreach (var (edge, cols) in new[] { (Edge.Right, 1), (Edge.Right, 2), (Edge.Top, 1) })
        {
            var set = new VitraSettings { Edge = edge, Columns = cols };
            var r = Hot(62, 71); r.NeedsAdmin = true;
            int w = set.Horizontal ? 1920 : set.Width, h = set.Horizontal ? set.BarHeight : 1080;
            using var surf = SKSurface.Create(new SKImageInfo(w * 2, h * 2)); surf.Canvas.Scale(2);
            var sc = new Scene(surf.Canvas, r, set, 1.3f, null); sc.Draw(w, h, "21:47");
            Assert.False(sc.AdminButton.IsEmpty, edge + " " + cols);
            Assert.True(sc.AdminButton.Right <= w + .5f && sc.AdminButton.Bottom <= h + .5f, "button inside the sidebar");
        }
        var plain = new Scene(SKSurface.Create(new SKImageInfo(380, 1080)).Canvas, Hot(62, 71), new VitraSettings(), 1.3f, null); plain.Draw(380, 1080, "21:47");
        Assert.True(plain.AdminButton.IsEmpty);
    }

    [Fact]
    public void Backgrounds_default_black_and_every_colour_and_live_background_draws()
    {
        var d = new VitraSettings();
        Assert.Equal("black", d.Background); Assert.Equal("off", d.LiveBackground);
        Assert.Equal(16, VitraSettings.Backgrounds.Length); Assert.Equal(10, VitraSettings.LiveBackgrounds.Length);
        var bad = new VitraSettings { Background = "nope", LiveBackground = "nope" }; bad.Clamp();
        Assert.Equal("black", bad.Background); Assert.Equal("off", bad.LiveBackground);
        var r = Hot(70, 60);
        using var surface = SKSurface.Create(new SKImageInfo(380, 600));
        foreach (var bg in VitraSettings.Backgrounds)
        {
            var set = new VitraSettings { Background = bg.Key, Design = "lumen-glass-tubes" };
            new Scene(surface.Canvas, r, set, 2f, null).Draw(380, 600, "12:00");
        }
        foreach (var lb in VitraSettings.LiveBackgrounds)
            foreach (int op in new[] { 0, 50, 100 })
                for (float t = 0; t < 3; t += .5f)
                {
                    var set = new VitraSettings { LiveBackground = lb.Key, Opacity = op };
                    new Scene(surface.Canvas, r, set, t, null).Draw(380, 600, "12:00");
                }
        // fully see-through: nothing of the background is painted
        using var clear = SKSurface.Create(new SKImageInfo(40, 40));
        clear.Canvas.Clear(SKColors.Transparent);
        Backdrop.Paint(clear.Canvas, new VitraSettings { LiveBackground = "lava", Opacity = 0 }, r, 40, 40, 1);
        using var img = clear.Snapshot(); using var px = img.PeekPixels();
        Assert.Equal(0, px.GetPixelColor(20, 20).Alpha);
    }
}
