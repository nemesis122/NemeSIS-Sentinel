using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
using Xunit;

// Scene shares text and animation caches, as in the app under Scene.Gate.
[Xunit.Collection("Scene renderer")]
public class FeatureTests
{
    [Fact]
    public void Glassworks_keeps_transfer_rates_anchored_in_the_headers()
    {
        foreach (var design in Designs.All.Where(d => d.IsRealSidebar() && !d.IsInstrumentLab() && !d.IsCrystal()))
        foreach (var edge in Enum.GetValues<Edge>())
        {
            var settings = new VitraSettings { Design = design.Id, Edge = edge, Animation = false };
            var snapshot = Profiles.Get("amd-nvidia", 1) with { SystemVolumeRates = (8_192, 960_000_000) };
            var readout = new ReadoutBuilder().Build(snapshot, settings);
            Assert.NotNull(readout.Net);
            Assert.Single(readout.Drives);
            using var surface = SKSurface.Create(new SKImageInfo(settings.Horizontal ? 1920 : 380, settings.Horizontal ? 220 : 1080));
            var scene = new Scene(surface.Canvas, readout, settings, 1, null);
            scene.Draw(surface.Canvas.LocalClipBounds.Width, surface.Canvas.LocalClipBounds.Height, "21:47");
            var nvme = scene.Texts.Where(t => t.Owner == "NVMe" || t.Text.StartsWith("NVMe", StringComparison.Ordinal)).ToArray();
            var storageCaption = Assert.Single(nvme, t => t.Text == "NVMe · C:");
            Assert.Single(nvme, t => t.Text == "R");
            Assert.Single(nvme, t => t.Text == "W");
            Assert.Single(nvme, t => t.Text.EndsWith("°C", StringComparison.Ordinal));
            var storageRates = nvme.Where(t => t.Text.EndsWith("/s", StringComparison.Ordinal)).OrderBy(t => t.Box.Left).ToArray();
            Assert.True(storageRates.Length == 2, $"{design.Id}/{edge}: {string.Join(" | ", nvme.Select(t => t.Text))}");
            Assert.All(storageRates, rate => Assert.InRange(Math.Abs(rate.Box.MidY - storageCaption.Box.MidY), 0, 5));

            var changed = new ReadoutBuilder().Build(snapshot with { SystemVolumeRates = (0, 1_048_576) }, settings);
            var changedScene = new Scene(surface.Canvas, changed, settings, 1, null);
            changedScene.Draw(surface.Canvas.LocalClipBounds.Width, surface.Canvas.LocalClipBounds.Height, "21:47");
            var changedRates = changedScene.Texts.Where(t => t.Owner == "NVMe" && t.Text.EndsWith("/s", StringComparison.Ordinal))
                .OrderBy(t => t.Box.Left).ToArray();
            Assert.Equal(2, changedRates.Length);
            for (int direction = 0; direction < 2; direction++)
            {
                Assert.NotEqual(storageRates[direction].Text, changedRates[direction].Text);
                Assert.Equal(storageRates[direction].Box.Left, changedRates[direction].Box.Left);
                Assert.Equal(storageRates[direction].Box.MidY, changedRates[direction].Box.MidY);
            }
            var network = scene.Texts.Where(t => t.Owner == "NETWORK").ToArray();
            var caption = Assert.Single(network, t => t.Text == "NETWORK");
            Assert.Single(network, t => t.Text == "↓");
            Assert.Single(network, t => t.Text == "↑");
            var rates = network.Where(t => t.Text.EndsWith("/s", StringComparison.Ordinal)).ToArray();
            Assert.Equal(2, rates.Length);
            Assert.All(rates, rate => Assert.InRange(Math.Abs(rate.Box.MidY - caption.Box.MidY), 0, 5));
            Assert.DoesNotContain(network, t => t.Text is "RX" or "TX" or "DOWN" or "UP");
        }
    }
    [Fact]
    public void Coolant_title_and_rates_fit_at_the_narrow_sidebar_width()
    {
        foreach (var design in Designs.All.Where(d => d.Family == Designs.GlassworksCoolant))
        foreach (var edge in Enum.GetValues<Edge>())
        {
            var settings = new VitraSettings { Design = design.Id, Edge = edge, Animation = false,
                SidebarWidth = VitraSettings.MinSidebarWidth };
            var snapshot = Profiles.Get("amd-nvidia", 1) with { SystemVolumeRates = (8_192, 960_000_000) };
            int width = settings.Horizontal ? 1920 : settings.Width;
            int height = settings.Horizontal ? 220 : 1080;
            using var surface = SKSurface.Create(new SKImageInfo(width, height));
            var scene = new Scene(surface.Canvas, new ReadoutBuilder().Build(snapshot, settings), settings, 1, null);
            scene.Draw(width, height, "21:47");
            Assert.Contains(scene.Texts, t => t.Owner == "header" && t.Text == "NemeSIS Glassworks");
            foreach (string owner in new[] { "NVMe", "NETWORK" })
            {
                var readings = scene.Texts.Where(t => t.Owner == owner && t.Text.EndsWith("/s", StringComparison.Ordinal)).ToArray();
                Assert.True(readings.Length == 2, $"{design.Id}/{edge}: both {owner} rates must fit");
                Assert.All(readings, reading => Assert.True(reading.Size >= 11, $"{design.Id}/{edge}: {reading.Text} is too small"));
            }
        }
    }

    [Fact]
    public void Glassworks_shows_full_load_during_a_design_change()
    {
        foreach (var design in Designs.All.Where(d => d.IsRealSidebar() && !d.IsInstrumentLab() && !d.IsCrystal()))
        foreach (var edge in new[] { Edge.Right, Edge.Top })
        {
            var settings = new VitraSettings { Design = design.Id, Edge = edge };
            var sample = Profiles.Get("amd-nvidia", 1);
            var live = new ReadoutBuilder().Build(sample, settings);
            int width = settings.Horizontal ? 1920 : 380, height = settings.Horizontal ? 220 : 1080;
            using var surface = SKSurface.Create(new SKImageInfo(width, height));
            var scene = new Scene(surface.Canvas, live, settings, 1, null)
            {
                HeroReadout = ReadoutBlend.Sweep(live, 1)
            };
            scene.Draw(width, height, "21:47");
            Assert.Contains(scene.Texts, t => t.Owner == "CPU" && t.Text.Contains("100%", StringComparison.Ordinal));
            Assert.Contains(scene.Texts, t => t.Owner == "GPU" && t.Text.Contains("100%", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Every_Sovereign_set_has_all_its_parts_and_water_positions()
    {
        var sets = Designs.All.Where(d => d.IsSovereign()).ToArray();
        Assert.NotEmpty(sets);
        var resources = typeof(Scene).Assembly.GetManifestResourceNames().ToHashSet(StringComparer.Ordinal);
        foreach (var design in sets)
        {
            int set = design.GlassworksVariant - 100;
            Assert.Equal($"sovereign-{set:00}", design.Id);
            foreach (var part in new[] { "cpu.webp", "gpu.webp", "ram.webp", "nvme.webp", "network.webp", "core-cold.png", "core-hot.png", "core-dry.png", "geom.json" })
                Assert.Contains($"sovereign/s{set:00}-{part}", resources);
            using var stream = typeof(Scene).Assembly.GetManifestResourceStream($"sovereign/s{set:00}-geom.json")!;
            using var geom = System.Text.Json.JsonDocument.Parse(stream);
            foreach (var part in new[] { "cpu", "gpu", "ram", "nvme", "network", "core" })
                Assert.True(geom.RootElement.TryGetProperty(part, out _), $"{design.Id}: {part}");
            Assert.Equal(2, geom.RootElement.GetProperty("network").GetArrayLength());
        }
    }

    [Fact]
    public void Every_Crystal_design_has_its_glass_parts_and_liquid_positions()
    {
        var sets = Designs.All.Where(d => d.IsCrystal()).ToArray();
        Assert.Equal(Enumerable.Range(1, sets.Length).Select(i => $"crystal-{i:00}"), sets.Select(d => d.Id));
        Assert.True(sets.Length >= 10);
        var resources = typeof(Scene).Assembly.GetManifestResourceNames().ToHashSet(StringComparer.Ordinal);
        Assert.Contains("crystal/01-core.webp", resources);
        // the water all of them share: photographed in ice blue, amber and ruby, for tanks, wide glasses and tubes
        foreach (var shape in new[] { "tank", "wide", "tube" })
            foreach (var tone in new[] { "full", "amber", "ruby" })
                Assert.Contains($"classicflow/water-{shape}-{tone}.webp", resources);
        foreach (var design in sets)
        {
            int set = design.GlassworksVariant - 200;
            Assert.Equal($"crystal-{set:00}", design.Id);
            if (design.Id is ClassicTankFlow.Dark or ClassicTankFlow.Chrome)
            {
                // 22/23 Classic Tank Dark and Chrome: their own renderer and pictures
                foreach (var finish in new[] { "dark", "chrome" })
                    foreach (var part in new[] { "cpu", "ram", "nvme", "network", "core" })
                        foreach (var tone in new[] { "", "-full", "-amber", "-ruby" })
                            Assert.Contains($"classicflow/{finish}-{part}{tone}.webp", resources);
                Assert.Contains("classicflow/geom.json", resources);
                continue;
            }
            using var stream = typeof(Scene).Assembly.GetManifestResourceStream($"crystal/{set:00}-geom.json")!;
            using var geom = System.Text.Json.JsonDocument.Parse(stream);
            foreach (var part in new[] { "cpu", "ram", "nvme", "network" })
            {
                Assert.Contains($"crystal/{set:00}-{part}.webp", resources);
                var inner = geom.RootElement.GetProperty(part).GetProperty("inner");
                float x = inner[0].GetSingle(), y = inner[1].GetSingle(), w = inner[2].GetSingle(), h = inner[3].GetSingle();
                Assert.True(x >= 0 && y >= 0 && w > 0 && h > 0 && x + w <= 1 && y + h <= 1, $"{design.Id}: {part}");
                Assert.Contains(geom.RootElement.GetProperty(part).GetProperty("shape").GetString(), new[] { "rect", "round", "octagon", "capsule" });
            }
        }
    }

    [Fact]
    public void Crystal_designs_show_the_fan_and_what_each_drive_reads_and_writes()
    {
        foreach (var design in Designs.All.Where(d => d.IsCrystal()))
        {
            var settings = new VitraSettings { Design = design.Id, Edge = Edge.Right };
            var builder = new ReadoutBuilder(); builder.Build(Profiles.Get("amd-nvidia", 0), settings);
            var live = builder.Build(Profiles.Get("amd-nvidia", 1), settings);
            using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
            var scene = new Scene(surface.Canvas, live, settings, 1.3f, null);
            scene.Draw(380, 1080, "21:47");
            Assert.True(scene.Texts.Any(t => t.Text.Contains("rpm")), design.Id + ": fan");
            Assert.True(scene.Texts.Count(t => t.Text == "R") >= 1 && scene.Texts.Count(t => t.Text == "W") >= 1, design.Id + ": read and write");
        }
    }

    [Fact]
    public void Crystal_designs_show_a_dash_for_missing_readings_and_name_threads_as_threads()
    {
        foreach (var design in Designs.All.Where(d => d.IsCrystal()))
        {
            var settings = new VitraSettings { Design = design.Id, Edge = Edge.Right };
            // no sensors at all: every value is a dash, nothing is invented
            var empty = new Readout();
            using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
            var scene = new Scene(surface.Canvas, empty, settings, 1.3f, null);
            scene.Draw(380, 1080, "21:47");
            Assert.Contains(scene.Texts, t => t.Text == "—");
            Assert.DoesNotContain(scene.Texts, t => t.Text.Contains("°C") && t.Text.Any(char.IsDigit));
            // sixteen logical processors read from "Thread #n" sensors
            var threads = new Readout { Cores = Enumerable.Repeat(40.0, 16).ToList(), CoresAreThreads = true };
            var withThreads = new Scene(surface.Canvas, threads, settings, 1.3f, null);
            withThreads.Draw(380, 1080, "21:47");
            Assert.Contains(withThreads.Texts, t => t.Text == "16 threads");
        }
    }

    [Fact]
    public void Instrument_Lab_shows_all_twenty_one_designs_and_keeps_core_values_without_indices()
    {
        var catalogue = Designs.All.Where(d => d.Family == Designs.InstrumentLab).ToArray();
        Assert.Equal(Enumerable.Range(0, 21).Select(i => $"instrument-lab-{i:00}"), catalogue.Select(d => d.Id));
        var resources = typeof(Scene).Assembly.GetManifestResourceNames().ToHashSet(StringComparer.Ordinal);
        foreach (int variant in Enumerable.Range(0, 21))
            Assert.Contains($"instrument-lab/cpu-{variant:00}.webp", resources);
        foreach (int variant in Enumerable.Range(11, 10))
            Assert.Contains($"instrument-lab/gpu-{variant:00}.webp", resources);
        var settings = new VitraSettings { Design = catalogue[0].Id, Edge = Edge.Right };
        var readout = new ReadoutBuilder().Build(Profiles.Get("amd-nvidia", 1), settings);
        Assert.Equal(16, readout.Cores.Count);
        Assert.True(readout.Drives.Count >= 2);
        using var surface = SKSurface.Create(new SKImageInfo(470, 1080));
        var scene = new Scene(surface.Canvas, readout, settings, 1, null) { HeroReadout = ReadoutBlend.Sweep(readout, 1) };
        scene.Draw(470, 1080, "21:47");
        Assert.Contains(scene.Texts, t => t.Owner == "header" && t.Text == Designs.InstrumentLab);
        var coreTexts = scene.Texts.Where(t => t.Owner == "lab-cores").ToArray();
        var coreValues = coreTexts.Where(t => t.Text.TrimEnd('%').All(char.IsDigit))
            .Select(t => t.Text.TrimEnd('%'));
        Assert.Equal(readout.Cores.Select(value => $"{Math.Round(value):0}"), coreValues);
        Assert.Contains(scene.Texts, t => t.Owner == "lab-cpu" && t.Text == "99%");
        Assert.Contains(scene.Texts, t => t.Owner == "lab-gpu" && t.Text == "99%");
    }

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

    private static Readout Without(Readout r, bool cpu, bool gpu)
    {
        var clone = (Readout)typeof(Readout).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(r, null)!;
        if (cpu) typeof(Readout).GetProperty("Cpu")!.SetValue(clone, null);
        if (gpu) typeof(Readout).GetProperty("Gpu")!.SetValue(clone, null);
        return clone;
    }

    [Fact]
    public void A_new_alarm_after_an_all_clear_is_announced_again()
    {
        var s = new VitraSettings { AlarmTemp = 95, AlarmSeconds = 10 };
        var w = new AlarmWatch(); var t0 = new DateTime(2026, 12, 13, 22, 0, 0);
        w.Check(Hot(96, 60), s, t0);
        Assert.Equal("CPU 96 °C", w.Check(Hot(96, 60), s, t0.AddSeconds(10)));
        Assert.Null(w.Check(Hot(80, 60), s, t0.AddSeconds(40))); Assert.Null(w.Active);   // all-clear
        w.Check(Hot(96, 60), s, t0.AddSeconds(120));
        Assert.Equal("CPU 96 °C", w.Check(Hot(96, 60), s, t0.AddSeconds(131)));          // a new alarm: announced again
        Assert.Null(w.Check(Hot(96, 60), s, t0.AddSeconds(200)));                        // the same alarm: no repeat yet
    }

    [Fact]
    public void A_sensor_that_drops_out_is_no_all_clear()
    {
        var s = new VitraSettings { AlarmTemp = 95, AlarmSeconds = 10 };
        var w = new AlarmWatch(); var t0 = new DateTime(2026, 12, 13, 22, 0, 0);
        w.Check(Hot(97, 60), s, t0); w.Check(Hot(97, 60), s, t0.AddSeconds(10));
        Assert.Equal("CPU 97 °C", w.Active);
        w.Check(Without(Hot(97, 60), cpu: true, gpu: false), s, t0.AddSeconds(15));
        Assert.Equal("CPU 97 °C", w.Active);                                                // still on while the CPU is silent
        w.Check(Without(Hot(97, 60), cpu: true, gpu: false), s, t0.AddSeconds(80));
        Assert.Null(w.Active);                                                              // silent for a minute: off
    }

    [Fact]
    public void Strips_keep_cpu_left_and_gpu_right_when_a_temperature_is_missing()
    {
        foreach (var id in new[] { "3d-bourdon-gauge", "3d-molten-crucible", "3d-piston-compressor" })
        {
            var set = new VitraSettings { Design = id };
            var b = new ReadoutBuilder(); b.Build(Profiles.Get("amd-nvidia", 0), set); var r = Without(b.Build(Profiles.Get("amd-nvidia", 1), set), cpu: true, gpu: false);
            using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
            var sc = new Scene(surface.Canvas, r, set, 1.3f, null); sc.Draw(380, 1080, "21:47");
            var top = sc.Texts.Where(t => t.Box.Top > 52 && t.Box.Bottom < 100).ToList();
            var cpu = top.FirstOrDefault(t => t.Text == "CPU"); var gpu = top.FirstOrDefault(t => t.Text == "GPU");
            Assert.True(cpu != null && gpu != null, id);
            Assert.True(cpu!.Box.MidX < 190 && gpu!.Box.MidX > 190, id);
            Assert.Contains(top, t => t.Text == "—");
        }
    }

    [Fact]
    public void The_admin_and_pawnio_notice_does_not_move_the_design()
    {
        foreach (var id in new[] { "lux-chrome-spheres", "3d-tesla-coil", "glass-cylinders" })
        {
            var set = new VitraSettings { Design = id };
            var b = new ReadoutBuilder(); b.Build(Profiles.Get("amd-nvidia", 0), set); var r = b.Build(Profiles.Get("amd-nvidia", 1), set);
            List<(string, SKRect)> Boxes(bool notice)
            {
                r.NeedsDriver = notice;
                using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
                var sc = new Scene(surface.Canvas, r, set, 1.3f, null); sc.Draw(380, 1080, "21:47");
                return sc.Texts.Where(t => t.Box.Top > 52).Select(t => (t.Text, t.Box)).ToList();
            }
            Assert.Equal(Boxes(false), Boxes(true));
        }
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

public class RealHardwareTests
{
    // Values from the owner's PC (Ryzen 7 9800X3D on an ASUS ProArt X670E, LibreHardwareMonitor 0.9.6), 13.12.2026.
    [Fact]
    public void Ryzen_core_voltage_is_the_board_vcore_not_the_vid_of_a_sleeping_core()
    {
        var board = new SensorNode("Motherboard", "ASUS ProArt X670E-CREATOR WIFI", "/motherboard", new List<SensorValue>(),
            new[] { new SensorNode("SuperIO", "Nuvoton NCT6799D", "/lpc/nct6799d/0", new List<SensorValue> {
                new("Voltage", "Vcore", 1.104), new("Voltage", "+12V", 12.192), new("Temperature", "CPU", 42), new("Temperature", "Motherboard", 29),
                new("Fan", "Fan #2", 754.6) }, new List<SensorNode>()) });
        var cpuSensors = new List<SensorValue> { new("Load", "CPU Total", 10.06), new("Power", "Package", 55.462), new("Clock", "Cores (Average)", 4423),
            new("Temperature", "Core (Tctl/Tdie)", 51.125), new("Temperature", "CCD1 (Tdie)", 38.625) };
        for (int i = 1; i <= 8; i++) { cpuSensors.Add(new("Clock", $"Core #{i}", 5225)); cpuSensors.Add(new("Voltage", $"Core #{i} VID", 0.331)); }
        var cpuNode = new SensorNode("Cpu", "AMD Ryzen 7 9800X3D", "/amdcpu/0", cpuSensors, new List<SensorNode>());
        var cpu = SensorPicker.Cpu(new[] { board, cpuNode })!;
        Assert.Equal(1.104, cpu.Voltage!.Value, 3);
        Assert.Equal(42, cpu.Temperature!.Value, 1);     // the board's CPU sensor, as the owner wants
        Assert.Equal(4423, cpu.ClockMhz!.Value, 0);
        Assert.Equal(55.462, cpu.PowerW!.Value, 3);
    }
}
