using Vitra.Core;
using Vitra.Render;
using Xunit;

// Scene shares text and animation caches, as in the app under Scene.Gate.
[Xunit.Collection("Scene renderer")]
public class SensorTests
{
    private static Readout Build(VitraSettings s, string profile = "amd-nvidia") => new ReadoutBuilder().Build(Profiles.Get(profile), s);

    [Fact]
    public void Only_water_changes_colour_and_tracks_each_sensor_when_motion_is_off()
    {
        foreach (var d in Designs.All.Where(d => d.Family == Designs.Mechanics && d.Hero.StartsWith("studio")))
        {
            var s = new VitraSettings { Design = d.Id, Animation = false, FxOrbits = false, WarnColours = false };
            var snapshot = Profiles.Get("amd-nvidia");
            string Half(double cpu, double gpu, bool right = false)
            {
                var r = new ReadoutBuilder().Build(snapshot with
                {
                    Cpu = snapshot.Cpu! with { Temperature = cpu },
                    Gpus = new[] { snapshot.Gpus[0] with { Temperature = gpu } }
                }, s);
                using var bmp = new SkiaSharp.SKBitmap(380, 360);
                using var canvas = new SkiaSharp.SKCanvas(bmp);
                canvas.Clear(SkiaSharp.SKColors.Black);
                new Scene(canvas, r, s, 1, null).Draw(380, 1080, "21:47");
                canvas.Flush();
                using var hash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
                for (int y = 112; y < 260; y++)
                    hash.AppendData(bmp.GetPixelSpan().Slice(4 * (380*y + (right ? 193 : 16)), 170*4));
                return Convert.ToHexString(hash.GetHashAndReset());
            }
            if (d.Hero is "studio27" or "studio28")
            {
                // the wide scenes: the left half glows with the CPU temperature, the right half with the GPU temperature
                Assert.NotEqual(Half(30, 50), Half(85, 50));
                Assert.NotEqual(Half(50, 30, true), Half(50, 85, true));
                continue;
            }
            if (d.Hero is not ("studio10" or "studio11" or "studio15" or "studio17" or "studio21" or "studio24"))
            {
                Assert.Equal(Half(30, 85), Half(85, 30));
                Assert.Equal(Half(30, 85, true), Half(85, 30, true));
                continue;
            }
            Assert.Equal(4, new[] { 30, 50, 68, 85 }.Select(t => Half(t, 50)).Distinct().Count());
            Assert.Equal(Half(30, 30), Half(30, 85));
            Assert.Equal(Half(30, 30, true), Half(85, 30, true));
            Assert.NotEqual(Half(30, 30, true), Half(30, 85, true));
            s.TempGradient = false;
            Assert.Equal(Half(30, 30), Half(85, 85));
            s.WarnColours = true;
            Assert.NotEqual(Half(30, 30), Half(95, 30));
        }
    }
    [Fact]
    public void Studio_instruments_respond_to_motion_and_freeze_when_disabled()
    {
        var designs = Designs.All.Where(d => d.Hero.StartsWith("studio")).ToArray();
        Assert.Equal(29, designs.Length);
        Assert.Equal(66, Designs.All.Count(d => d.Family == Designs.Mechanics));
        Assert.Equal(68, Designs.All.Count(d => d.Family == "Real 3D"));
        Assert.All(designs, d => Assert.True(d.Is3D()));
        foreach (var design in designs)
        {
            Assert.Equal(design.Hero is "studio10" or "studio11" or "studio15" or "studio17" or "studio21" or "studio24", Baked.HasLiquid(design.Hero));
            var settings = new VitraSettings { Design = design.Id, FxOrbits = false, Fx3DMotion = false };
            var readout = Build(settings);
            string Render(float time, bool animate, bool heroMotion)
            {
                settings.Animation = animate;
                settings.FxHeroMotion = heroMotion;
                using var bmp = new SkiaSharp.SKBitmap(380, 360);
                using var canvas = new SkiaSharp.SKCanvas(bmp);
                canvas.Clear(SkiaSharp.SKColors.Black);
                var scene = new Scene(canvas, readout, settings, time, null);
                scene.Draw(380, 1080, "21:47");
                canvas.Flush();
                return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bmp.GetPixelSpan().Slice(380 * 4 * 105, 380 * 4 * 140)));
            }
            Assert.Equal(Render(.3f, false, true), Render(2f, false, true));
            // The Bourdon gauge's needle follows pressure directly.
            if (design.Hero == "studio23") continue;
            Assert.NotEqual(Render(.3f, true, true), Render(2f, true, true));
            Assert.NotEqual(Render(2f, true, true), Render(2f, true, false));
        }
    }

    [Fact]
    public void Hardware_designs_react_to_motion_and_the_native_sweep()
    {
        var designs = Designs.All.Where(d => d.Hero.StartsWith("hardware-", StringComparison.Ordinal)).ToList();
        Assert.Equal(33, designs.Count);
        foreach (var design in designs)
        {
            Assert.Equal(Designs.Mechanics, design.Family);
            var set = new VitraSettings { Design = design.Id };
            var profile = Profiles.Get("amd-nvidia");
            var readout = new ReadoutBuilder().Build(profile with
            {
                Cpu = profile.Cpu! with { Load = 21, Temperature = 43, PowerW = 28 },
                Gpus = [profile.Gpus[0] with { Load = 19, Temperature = 42, PowerW = 44 }],
                Memory = new MemoryInfo(6,32),
                Disks = [profile.Disks[0] with { ReadBytesPerSecond = 27_000_000, WriteBytesPerSecond = 12_000_000 }],
                Network = profile.Network! with { DownloadBytesPerSecond = 370_000, UploadBytesPerSecond = 80_000 }
            },set);
            string Render(float time, bool animate, bool sweep = false)
            {
                set.Animation = animate;
                using var bmp = new SkiaSharp.SKBitmap(380,360);
                using var canvas = new SkiaSharp.SKCanvas(bmp);
                canvas.Clear(SkiaSharp.SKColors.Black);
                new Scene(canvas,readout,set,time,null) { HeroReadout = sweep ? ReadoutBlend.Sweep(readout,1) : null }
                    .Draw(380,1080,"21:47");
                canvas.Flush();
                return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bmp.GetPixelSpan().Slice(380*4*94,380*4*219)));
            }
            Assert.Equal(Render(.23f,false), Render(.73f,false));
            Assert.True(Render(.23f,true) != Render(.73f,true),$"{design.Id}: motion did not change the art");
            Assert.True(Render(.73f,true) != Render(.73f,true,sweep:true),$"{design.Id}: sweep did not change the art");
            if (design.Hero.StartsWith("hardware-glass-", StringComparison.Ordinal) ||
                design.Hero is "hardware-bell-pendulum" or "hardware-double-pendulum" or
                    "hardware-magnetic-pendulum" or "hardware-newton-cradle" or "hardware-pendulum-escape")
            {
                float[] samples = [.38f,.49f,.73f];
                var withEffects = samples.Select(t => Render(t,true,sweep:true)).ToArray();
                set.FxOrbits = set.SmartPulse = set.SmartBubbles = false;
                var withoutEffects = samples.Select(t => Render(t,true,sweep:true));
                Assert.False(withEffects.SequenceEqual(withoutEffects),$"{design.Id}: the effect controls did not change the art");
                Assert.NotEqual(Render(.23f,true),Render(.73f,true));
            }
        }
    }

    [Fact]
    public void Hardware_text_strips_move_values_to_the_top_at_sidebar_width()
    {
        var settings = new VitraSettings { Design = "3d-hardware-rack", Animation = false };
        var readout = Build(settings);
        string value = $"{readout.Cpu!.Temp:0}°C";
        float Y(bool strips)
        {
            settings.TextStrips = strips;
            using var surface = SkiaSharp.SKSurface.Create(new SkiaSharp.SKImageInfo(380,1080));
            var scene = new Scene(surface.Canvas,readout,settings,1.3f,null);
            scene.Draw(380,1080,"21:47");
            return scene.Texts.First(x=>x.Owner=="hero" && x.Text==value).Box.MidY;
        }
        Assert.True(Y(true) < 100);
        Assert.True(Y(false) > 245);
    }
    [Fact]
    public void Workshop_instruments_react_to_the_same_full_scale_readout_as_the_other_designs()
    {
        foreach (string id in new[] { "3d-magnetic-stirrer", "3d-butterfly-valve", "3d-mechanics-bourdon",
                                      "3d-glass-hydrometer", "3d-eddy-current-brake" })
        {
            var settings = new VitraSettings
            {
                Design = id, FxOrbits = false, Fx3DMotion = false, FxSteam = false,
                FxSparks = false, FxFrost = false, SmartShimmer = false, WarnColours = false
            };
            var snapshot = Profiles.Get("amd-nvidia");
            snapshot = snapshot with
            {
                Cpu = snapshot.Cpu! with { Load = 28, Temperature = 35 },
                Gpus = new[] { snapshot.Gpus[0] with { Load = 28, Temperature = 35 } }
            };
            var source = new ReadoutBuilder().Build(snapshot, settings);
            string Model(Readout input)
            {
                using var bmp = new SkiaSharp.SKBitmap(380, 320);
                using var canvas = new SkiaSharp.SKCanvas(bmp);
                canvas.Clear(SkiaSharp.SKColors.Black);
                new Scene(canvas, source, settings, 1, null) { HeroReadout = input }.Draw(380, 1080, "21:47");
                canvas.Flush();
                // Keep the model and leave the numeric temperature outside this hash.
                return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                    bmp.GetPixelSpan().Slice(380 * 4 * 113, 380 * 4 * 152)));
            }
            Assert.NotEqual(Model(source), Model(ReadoutBlend.Sweep(source, 1)));
        }
    }

    [Fact]
    public void Defaults_are_written_only_on_the_first_start()
    {
        var s = new VitraSettings();
        var r = Build(s);
        s.SeedDefaults(r.Found.Select(f => f.Key));
        Assert.True(s.FirstRunDone);
        s.Sensors["cpu.load"] = false;
        s.SeedDefaults(r.Found.Select(f => f.Key)); // a later start must not overwrite the user's choice
        Assert.False(s.IsOn("cpu.load"));
    }

    [Fact]
    public void Choice_stays_when_the_design_changes()
    {
        var s = new VitraSettings { Sensors = { ["gpu.hotspot"] = false } };
        foreach (var d in Designs.All)
        {
            s.Design = d.Id;
            Assert.DoesNotContain(Build(s).GpuRows, x => x.Key == "gpu.hotspot");
        }
    }

    [Fact]
    public void A_switch_only_affects_its_own_area()
    {
        var on = Build(new VitraSettings());
        var s = new VitraSettings { Sensors = { ["gpu.load"] = false, ["cpu.cores"] = false } };
        var off = Build(s);
        Assert.Equal(on.CpuRows.Count, off.CpuRows.Count);
        Assert.Equal(on.GpuRows.Count - 1, off.GpuRows.Count);
        Assert.Empty(off.Cores);
        Assert.NotNull(off.Net);
        Assert.Equal(on.AllFans.Count, off.AllFans.Count);
        Assert.Equal(on.Drives.Count, off.Drives.Count);
    }

    [Fact]
    public void Every_switch_is_in_its_own_section()
    {
        var r = Build(new VitraSettings { Sensors = { ["gpu2"] = true } }, "two-gpus");
        foreach (var f in r.Found)
        {
            string expected = f.Key.Split('.')[0] switch
            {
                "cpu" => "CPU", "gpu" => "GPU", "igpu" => "iGPU", "gpu2" => "Second GPU", "fan" => f.Key == "fan.gpu" ? "GPU" : f.Key == "fan.gpu2" ? "Second GPU" : "CPU", "ram" => "Memory",
                "drive" => "Drives", "net" => "Network", "board" => "Board", _ => "?"
            };
            Assert.True(expected == f.Section, $"{f.Key} is in {f.Section}");
        }
    }

    [Fact]
    public void Fans_at_zero_rpm_are_shown_and_second_gpu_and_igpu_are_off_by_default()
    {
        var r = Build(new VitraSettings(), "two-gpus");
        Assert.Contains(r.AllFans, f => f.Rpm == 0);
        // every fan sits in its section as a plain "Fan" row: the graphics card fan in the GPU panel, at 0 rpm as a number
        Assert.Contains(r.GpuRows, x => x.Key == "fan.gpu" && x.Label == "Fan");
        Assert.Empty(r.Fans);
        Assert.Empty(r.Gpu2Rows);
        Assert.Contains(r.Found, f => f.Key == "gpu2");
        Assert.Empty(r.IgpuRows);
        Assert.Contains(r.Found, f => f.Key == "igpu.load");
        Assert.NotEmpty(Build(new VitraSettings { Sensors = { ["igpu.load"] = true } }, "two-gpus").IgpuRows);
        var withSecond = Build(new VitraSettings { Sensors = { ["gpu2"] = true } }, "two-gpus");
        Assert.NotEmpty(withSecond.Gpu2Rows);
    }

    [Fact]
    public void No_value_is_shown_twice()
    {
        foreach (string p in Profiles.Names)
        {
            var r = Build(new VitraSettings { Sensors = { ["gpu2"] = true, ["cpu.voltage"] = true } }, p);
            var keys = r.CpuRows.Concat(r.GpuRows).Concat(r.Gpu2Rows).Concat(r.IgpuRows).Concat(r.Board).Select(x => x.Key).ToList();
            Assert.Equal(keys.Count, keys.Distinct().Count());
            Assert.Equal(r.Found.Count, r.Found.Select(f => f.Key).Distinct().Count());
        }
    }

    [Fact]
    public void Hardware_names_can_be_hidden()
    {
        var r = Build(new VitraSettings { ShowHardwareNames = false }, "amd-nvidia");
        Assert.Equal("", r.CpuName); Assert.Equal("", r.GpuName); Assert.Equal("", r.Cpu!.Name);
        Assert.NotEqual("", Build(new VitraSettings(), "amd-nvidia").CpuName);
    }

    [Fact]
    public void Board_temperatures_are_off_and_voltage_on_by_default()
    {
        var r = Build(new VitraSettings(), "many-sensors");
        Assert.DoesNotContain(r.Board, x => x.Key.StartsWith("board."));
        Assert.Contains(r.CpuRows, x => x.Key == "cpu.voltage");
        // an older settings file that had the voltage off by default gets it on once
        var old = new VitraSettings { Migrated = 0 }; old.Sensors["cpu.voltage"] = false; old.Clamp();
        Assert.True(old.IsOn("cpu.voltage")); Assert.Equal(2, old.Migrated);
        Assert.Equal("black", new VitraSettings().Background);
        var dark = new VitraSettings { Migrated = 1, Background = "dark" }; dark.Clamp(); Assert.Equal("black", dark.Background);
    }

    [Fact]
    public void Missing_temperatures_show_no_hero_and_a_notice()
    {
        var r = Build(new VitraSettings(), "limited");
        Assert.Null(r.Cpu);
        Assert.True(r.Limited);
    }

    [Fact]
    public void Settings_survive_save_and_load()
    {
        string path = Path.Combine(Path.GetTempPath(), "vitra-test-" + Guid.NewGuid() + ".json");
        var s = new VitraSettings { Design = "geode", Edge = Edge.Bottom, BarRows = 2, Sensors = { ["net.up"] = false } };
        s.Save(path);
        var l = VitraSettings.Load(path);
        Assert.Equal("geode", l.Design); Assert.Equal(Edge.Bottom, l.Edge); Assert.Equal(2, l.BarRows); Assert.False(l.IsOn("net.up"));
        File.Delete(path);
    }

    [Fact]
    public void Portable_upgrade_keeps_the_standard_settings_and_can_import_the_glassworks_preview()
    {
        var folder = Directory.CreateTempSubdirectory("sentinel-upgrade-");
        try
        {
            string path = Path.Combine(folder.FullName, "sentinel-settings.json");
            string preview = Path.Combine(folder.FullName, "sentinel-stacked-dies-settings.json");
            new VitraSettings { Design = Designs.StackedDies, Edge = Edge.Left }.Save(preview);

            var imported = VitraSettings.Load(path);
            Assert.Equal(Designs.StackedDies, imported.Design);
            Assert.Equal(Edge.Left, imported.Edge);
            Assert.False(File.Exists(path));

            new VitraSettings { Design = "geode", Edge = Edge.Bottom }.Save(path);
            var existing = VitraSettings.Load(path);
            Assert.Equal("geode", existing.Design);
            Assert.Equal(Edge.Bottom, existing.Edge);
            Assert.Equal(Designs.StackedDies, VitraSettings.Load(preview).Design);
        }
        finally { folder.Delete(recursive: true); }
    }

    [Fact]
    public void Values_have_fixed_width_digits()
    {
        Assert.Equal(Ink.Measure("1111", Fonts.NumberBold, 18), Ink.Measure("8888", Fonts.NumberBold, 18), 3);
    }

    [Fact]
    public void All_416_designs_exist_with_unique_ids()
    {
        Assert.Equal(416, Designs.All.Count);
        Assert.Equal(Designs.All.Count, Designs.All.Select(d => d.Id).Distinct().Count());
        Assert.Equal(134, Designs.All.Count(d => d.Is3D()));
        Assert.Equal(15, Designs.All.Count(d => d.IsLumen()));
        Assert.All(Designs.All.Where(d => d.IsLumen()), d => Assert.True(Vitra.Render.LumenArt.Has(d.Hero), d.Id));
        Assert.Equal(11, Designs.All.Count(d => d.IsOriginal()));
        Assert.All(Designs.All.Where(d => d.IsOriginal()), d => Assert.True(Vitra.Render.LumenArt.Has(d.Hero), d.Id));
        Assert.Equal(9, Designs.All.Count(d => d.Family == "Aurora Glass"));
        Assert.Equal(12, Designs.All.Count(d => d.Family == "Glass tech"));
        Assert.All(Designs.All.Where(d => d.IsGlassTech()), d => Assert.True(Vitra.Render.LumenArt.Has(d.Hero), d.Id));
        Assert.Equal(40, Designs.All.Count(d => d.IsAllValues()));
        Assert.Equal(414, Designs.All.Select(d => d.Name).Distinct().Count());
        Assert.Equal(43, Designs.All.Count(d => d.Family == Designs.Glassworks));
        Assert.Equal(13, Designs.All.Count(d => d.Family == Designs.GlassworksCoolant));
        Assert.Equal(81, Designs.All.Count(d => d.IsLuxury())); // Bubble Column and Spirit Level exist as glass and as real 3D
    }

    [Fact]
    public void Every_3D_design_has_its_baked_layers()
    {
        foreach (var d in Designs.All.Where(d => d.Is3D()))
        {
            Assert.True(Baked.Has(d.Hero), d.Id);
            using var s = SkiaSharp.SKSurface.Create(new SkiaSharp.SKImageInfo(380, 400));
            var set = new VitraSettings { Design = d.Id };
            var b = new ReadoutBuilder(); b.Build(Profiles.Get("amd-nvidia", 0), set); var r = b.Build(Profiles.Get("amd-nvidia", 1), set);
            new Scene(s.Canvas, r, set, 1.3f, null).Draw(380, 1080, "21:47");
            using var img = s.Snapshot(); using var px = img.PeekPixels();
            // the hero area is not empty
            int lit = 0; for (int y = 70; y < 300; y += 7) for (int x = 20; x < 360; x += 7) { var c = px.GetPixelColor(x, y); if (c.Red + c.Green + c.Blue > 120) lit++; }
            Assert.True(lit > 40, d.Id + " hero looks empty");
        }
    }

    [Fact]
    public void Lower_3d_parts_are_baked() => Assert.True(Baked.HasParts);
}
