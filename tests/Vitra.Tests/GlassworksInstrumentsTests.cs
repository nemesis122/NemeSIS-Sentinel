using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
using Xunit;

[Xunit.Collection("Scene renderer")]
public class GlassworksInstrumentsTests
{
    [Fact]
    public void Selected_instruments_keep_native_readings_and_move_with_steady_sensor_values()
    {
        var instruments = Designs.All.Where(d => d.IsGlassworksInstrument()).ToArray();
        Assert.Equal(new[] { "01", "02", "04", "05", "06", "11", "12", "13", "33", "35", "38", "41", "43",
            "46", "49", "52", "55", "59", "63", "65", "69", "70", "75", "77", "78", "80", "86", "88",
            "93", "94", "96" }, instruments.Select(design => design.Name[..2]));
        foreach (var design in instruments)
        {
            var settings = new VitraSettings { Design = design.Id, Animation = true, FxHeroMotion = true };
            var snapshot = Profiles.Get("amd-nvidia", 1) with { SystemVolumeRates = (0, 0) };
            var readout = new ReadoutBuilder().Build(snapshot, settings);
            var first = Render(1);
            var second = Render(1.37f);
            Assert.Contains(first.Labels, t => t == ("header", "NemeSIS Glassworks"));
            Assert.Contains(first.Labels, t => t == ("NVMe", "R"));
            Assert.Contains(first.Labels, t => t == ("NVMe", "W"));
            Assert.Contains(first.Labels, t => t == ("NETWORK", "↓"));
            Assert.Contains(first.Labels, t => t == ("NETWORK", "↑"));
            Assert.Equal(first.Labels, second.Labels);
            Assert.True(first.Hash != second.Hash, $"{design.Id}: artwork stood still");

            (string Hash, (string Owner, string Text)[] Labels) Render(float time)
            {
                using var surface = SKSurface.Create(new SKImageInfo(440, 1080));
                var scene = new Scene(surface.Canvas, readout, settings, time, null);
                scene.Draw(440, 1080, "21:47");
                using var image = surface.Snapshot();
                using var bitmap = SKBitmap.FromImage(image);
                return (Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bitmap.GetPixelSpan())),
                    scene.Texts.Select(t => (t.Owner, t.Text)).ToArray());
            }
        }
    }
}