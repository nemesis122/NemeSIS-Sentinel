using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
using Xunit;

[Xunit.Collection("Scene renderer")]
public class GlassworksHardwareNameTests
{
    [Fact]
    public void Hardware_glassworks_names_stay_readable_in_a_300_pixel_sidebar()
    {
        foreach (var design in Designs.All.Where(d => d.Family == Designs.Glassworks &&
            d.GlassworksVariant >= Designs.FirstHardwareVariant))
        foreach (string profile in new[] { "amd-nvidia", "intel-laptop" })
        foreach (var edge in new[] { Edge.Left, Edge.Right })
        {
            const int width = VitraSettings.MinSidebarWidth;
            const int height = 1080;
            var settings = new VitraSettings { Design = design.Id, Edge = edge,
                SidebarWidth = width, Animation = false, ShowHardwareNames = true };
            var builder = new ReadoutBuilder();
            builder.Build(Profiles.Get(profile, 0), settings);
            var readout = builder.Build(Profiles.Get(profile, 1), settings);
            using var surface = SKSurface.Create(new SKImageInfo(width, height));
            var visible = new Scene(surface.Canvas, readout, settings, 0, null);
            visible.Draw(width, height, "21:47");

            settings.ShowHardwareNames = false;
            var hidden = new Scene(surface.Canvas, readout, settings, 0, null);
            hidden.Draw(width, height, "21:47");
            foreach (var (owner, hardware) in new[] { ("CPU", readout.CpuName), ("GPU", readout.GpuName) })
            {
                if (string.IsNullOrWhiteSpace(hardware)) continue;
                var name = Assert.Single(visible.Texts, t => t.Owner == owner && !hidden.Texts.Contains(t));
                Assert.InRange(name.Size, 10.99f, 11.01f);
                Assert.EndsWith(hardware.Split(' ', StringSplitOptions.RemoveEmptyEntries)[^1], name.Text);
                Assert.All(hidden.Texts.Where(t => t.Owner == owner), label =>
                    Assert.True(SKRect.Intersect(label.Box, name.Box).IsEmpty,
                        $"{design.Name}/{profile}: {name.Text} overlaps {label.Text}"));
            }
        }
    }
}
