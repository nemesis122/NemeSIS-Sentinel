using Vitra.Core;
using Vitra.Render;
using Xunit;

public class SensorTests
{
    private static Readout Build(VitraSettings s, string profile = "amd-nvidia") => new ReadoutBuilder().Build(Profiles.Get(profile), s);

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
    public void Values_have_fixed_width_digits()
    {
        Assert.Equal(Ink.Measure("1111", Fonts.NumberBold, 18), Ink.Measure("8888", Fonts.NumberBold, 18), 3);
    }

    [Fact]
    public void All_211_designs_exist_with_unique_ids()
    {
        Assert.Equal(211, Designs.All.Count);
        Assert.Equal(211, Designs.All.Select(d => d.Id).Distinct().Count());
        Assert.Equal(61, Designs.All.Count(d => d.Is3D()));
        Assert.Equal(15, Designs.All.Count(d => d.IsLumen()));
        Assert.All(Designs.All.Where(d => d.IsLumen()), d => Assert.True(Vitra.Render.LumenArt.Has(d.Hero), d.Id));
        Assert.Equal(11, Designs.All.Count(d => d.IsOriginal()));
        Assert.All(Designs.All.Where(d => d.IsOriginal()), d => Assert.True(Vitra.Render.LumenArt.Has(d.Hero), d.Id));
        Assert.Equal(9, Designs.All.Count(d => d.Family == "Aurora Glass"));
        Assert.Equal(12, Designs.All.Count(d => d.Family == "Glass tech"));
        Assert.All(Designs.All.Where(d => d.IsGlassTech()), d => Assert.True(Vitra.Render.LumenArt.Has(d.Hero), d.Id));
        Assert.Equal(40, Designs.All.Count(d => d.IsAllValues()));
        Assert.Equal(209, Designs.All.Select(d => d.Name).Distinct().Count());
        Assert.Equal(36, Designs.All.Count(d => d.IsLuxury())); // Bubble Column and Spirit Level exist as glass and as real 3D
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
