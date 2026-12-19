using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
using Xunit;

[Xunit.Collection("Scene renderer")]
public class LabMetalTests
{
    private static string Picture(string design, string metal)
    {
        var settings = new VitraSettings { Design = design, Animation = false, LabMetal = metal };
        var readout = new ReadoutBuilder().Build(Profiles.Get("amd-nvidia", 1), settings);
        using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
        lock (Scene.Gate) new Scene(surface.Canvas, readout, settings, 1.37f, null).Draw(380, 1080, "21:47");
        using var image = surface.Snapshot();
        return DesignThumbs.PixelHash(image);
    }

    /// <summary>Auto gives the Instrument Lab designs chrome, brass, copper and black chrome in turn; a metal picked
    /// under Colours applies to all of them. Every other design stays the same.</summary>
    [Fact]
    public void Metal_choice_changes_only_the_instrument_lab()
    {
        Assert.Equal(Picture("instrument-lab-00", "auto"), Picture("instrument-lab-00", "chrome"));
        Assert.Equal(Picture("instrument-lab-01", "auto"), Picture("instrument-lab-01", "brass"));
        Assert.Equal(Picture("instrument-lab-02", "auto"), Picture("instrument-lab-02", "copper"));
        Assert.Equal(Picture("instrument-lab-03", "auto"), Picture("instrument-lab-03", "black"));
        Assert.NotEqual(Picture("instrument-lab-00", "auto"), Picture("instrument-lab-00", "copper"));
        Assert.NotEqual(Picture("instrument-lab-01", "chrome"), Picture("instrument-lab-01", "brass"));
        foreach (string id in new[] { "glassworks-direct-die", "glass-cylinders" })
            Assert.Equal(Picture(id, "auto"), Picture(id, "copper"));
    }
}

[Xunit.Collection("Scene renderer")]
public class LabColourSwitchTests
{
    private static string Picture(bool gradient, bool colourful)
    {
        var settings = new VitraSettings { Design = "instrument-lab-14", Animation = false, TempGradient = gradient, Colourful = colourful };
        var readout = new ReadoutBuilder().Build(Profiles.Get("amd-nvidia", 1), settings);
        using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
        lock (Scene.Gate) new Scene(surface.Canvas, readout, settings, 1.37f, null).Draw(380, 1080, "21:47");
        using var image = surface.Snapshot();
        return DesignThumbs.PixelHash(image);
    }

    /// <summary>"Colour by temperature" and "Liquid colours" act on the Instrument Lab like on every other glass design.</summary>
    [Fact]
    public void Colour_switches_change_the_instrument_lab()
    {
        Assert.NotEqual(Picture(true, true), Picture(false, true));
        Assert.NotEqual(Picture(true, true), Picture(true, false));
    }
}

[Xunit.Collection("Scene renderer")]
public class CoolantMetalTests
{
    private static string Picture(string design, string metal)
    {
        var settings = new VitraSettings { Design = design, Animation = false, LabMetal = metal };
        var readout = new ReadoutBuilder().Build(Profiles.Get("amd-nvidia", 1), settings);
        using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
        lock (Scene.Gate) new Scene(surface.Canvas, readout, settings, 1.37f, null).Draw(380, 1080, "21:47");
        using var image = surface.Snapshot();
        return DesignThumbs.PixelHash(image);
    }

    /// <summary>A metal picked under Colours also tints the Coolant plates; Auto and Chrome keep them as they were made.</summary>
    [Fact]
    public void Coolant_plates_take_a_picked_metal()
    {
        const string id = "glassworks-coolant-socket-block";
        Assert.Equal(Picture(id, "auto"), Picture(id, "chrome"));
        Assert.NotEqual(Picture(id, "auto"), Picture(id, "brass"));
        Assert.NotEqual(Picture(id, "copper"), Picture(id, "black"));
        Assert.Equal(Picture("glassworks-micro-fin", "auto"), Picture("glassworks-micro-fin", "copper"));
    }
}

[Xunit.Collection("Scene renderer")]
public class CrystalGlassChoiceTests
{
    private static string Picture(string design, string glass)
    {
        var settings = new VitraSettings { Design = design, Animation = false, CrystalGlass = glass };
        var readout = new ReadoutBuilder().Build(Profiles.Get("amd-nvidia", 1), settings);
        using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
        lock (Scene.Gate) new Scene(surface.Canvas, readout, settings, 1.37f, null).Draw(380, 1080, "21:47");
        using var image = surface.Snapshot();
        return DesignThumbs.PixelHash(image);
    }

    /// <summary>Black chrome is the standard for Crystal 01-21; each glass choice looks different there,
    /// while Classic Tank Dark and Chrome and every other design stay the same.</summary>
    [Fact]
    public void Glass_choice_changes_only_crystal()
    {
        Assert.Equal(Picture("crystal-01", "black"), Picture("crystal-01", new VitraSettings().CrystalGlass));
        var all = new[] { "clear", "smoke", "black", "blacksmoke" }.Select(g => Picture("crystal-15", g)).ToList();
        Assert.Equal(4, all.Distinct().Count());
        foreach (string id in new[] { "crystal-22", "crystal-23", "glassworks-direct-die", "instrument-lab-00" })
            Assert.Equal(Picture(id, "clear"), Picture(id, "black"));
    }
}

[Xunit.Collection("Scene renderer")]
public class ColourSettingsReachPhotoDesignsTests
{
    private static string Picture(string design, Action<VitraSettings>? change = null, bool hot = false)
    {
        var settings = new VitraSettings { Design = design, Animation = false };
        change?.Invoke(settings);
        var snap = Profiles.Get("amd-nvidia", 1);
        if (hot) snap = snap with { Cpu = snap.Cpu! with { Temperature = 96, Load = 98 } };
        var readout = new ReadoutBuilder().Build(snap, settings);
        using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
        lock (Scene.Gate) new Scene(surface.Canvas, readout, settings, 1.37f, null).Draw(380, 1080, "21:47");
        using var image = surface.Snapshot();
        return DesignThumbs.PixelHash(image);
    }

    /// <summary>Value and label colours, the background colour, the live background and "red when hot" reach the
    /// photographed families too (Crystal, Classic Tank, Instrument Lab, Sovereign, Glassworks Instruments and Coolant).</summary>
    [Theory]
    [InlineData("crystal-15")]
    [InlineData("crystal-22")]
    [InlineData("instrument-lab-01")]
    [InlineData("sovereign-02")]
    [InlineData("glassworks-instrument-arc-relay")]
    [InlineData("glassworks-coolant-socket-block")]
    public void Colour_settings_reach_photographed_designs(string design)
    {
        string standard = Picture(design);
        Assert.NotEqual(standard, Picture(design, s => s.ValueColour = "#FF7A3D"));
        Assert.NotEqual(standard, Picture(design, s => s.LabelColour = "#5AD1FF"));
        Assert.NotEqual(standard, Picture(design, s => s.Background = "midnight"));
        Assert.NotEqual(standard, Picture(design, s => s.LiveBackground = "aurora"));
        Assert.NotEqual(Picture(design, hot: true), Picture(design, s => s.WarnColours = false, hot: true));
    }
}

[Xunit.Collection("Scene renderer")]
public class GlassworksEffectsTests
{
    private static string Picture(string design, double temp, Action<VitraSettings>? change = null)
    {
        var settings = new VitraSettings { Design = design, Animation = false };
        change?.Invoke(settings);
        var snap = Profiles.Get("amd-nvidia", 1);
        snap = snap with { Cpu = snap.Cpu! with { Temperature = temp, Load = 98 }, Gpus = snap.Gpus.Select(g => g with { Temperature = temp, Load = 98 }).ToList() };
        var readout = new ReadoutBuilder().Build(snap, settings);
        using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
        lock (Scene.Gate) new Scene(surface.Canvas, readout, settings, 1.37f, null).Draw(380, 1080, "21:47");
        using var image = surface.Snapshot();
        return DesignThumbs.PixelHash(image);
    }

    /// <summary>Glassworks and Coolant get steam and sparks when hot (both can be switched off), but no frost when cold.</summary>
    [Theory]
    [InlineData("glassworks-capillary-crown")]
    [InlineData("glassworks-bellows-foundry")]
    [InlineData("glassworks-coolant-copper-foundry")]
    [InlineData("glassworks-coolant-socket-block")]
    public void Steam_and_sparks_but_no_frost(string design)
    {
        Assert.NotEqual(Picture(design, 95), Picture(design, 95, s => s.FxSteam = false));
        Assert.NotEqual(Picture(design, 95), Picture(design, 95, s => s.FxSparks = false));
        Assert.Equal(Picture(design, 20), Picture(design, 20, s => s.FxFrost = false));
    }
}
