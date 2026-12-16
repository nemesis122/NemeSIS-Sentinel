using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
using Xunit;

[Xunit.Collection("Scene renderer")]
public class IdleLifeSwitchTests
{
    private static string Picture(string design, bool idleLife, float time)
    {
        var settings = new VitraSettings { Design = design, Animation = true, FxIdleLife = idleLife };
        var readout = new ReadoutBuilder().Build(Profiles.Get("amd-nvidia", 1), settings);
        using var surface = SKSurface.Create(new SKImageInfo(380, 1080));
        lock (Scene.Gate) new Scene(surface.Canvas, readout, settings, time, null).Draw(380, 1080, "21:47");
        using var image = surface.Snapshot();
        return DesignThumbs.PixelHash(image);
    }

    /// <summary>The Idle life switch moves the stillest designs only: off, they stand still; other designs never change.</summary>
    [Fact]
    public void Idle_life_switch_affects_only_the_stillest_designs()
    {
        foreach (string id in new[] { "3d-hardware-splice", "3d-spirit-level", "lux-katana" })
            Assert.NotEqual(Picture(id, true, 1.37f), Picture(id, false, 1.37f));
        foreach (string id in new[] { "glass-cylinders", "glassworks-direct-die", "3d-cardan-gyroscope" })
            Assert.Equal(Picture(id, true, 1.37f), Picture(id, false, 1.37f));
    }
}
