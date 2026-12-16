using Vitra.Core;
using Vitra.Render;
using Xunit;

[Xunit.Collection("Scene renderer")]
public class DesignMemoryTests
{
    /// <summary>Only the pictures of the last few designs are kept; after switching through more designs the
    /// pictures are loaded again. A design must look exactly the same before and after, in every group that
    /// holds big pictures: Glassworks (all three), NemeSIS Mechanics, Luxury 3D and Real 3D.</summary>
    [Fact]
    public void Designs_look_the_same_after_their_pictures_were_let_go()
    {
        var set = new VitraSettings();
        string[] groups = { Designs.Glassworks, Designs.GlassworksCoolant, Designs.GlassworksInstruments, Designs.Mechanics, "Luxury 3D", "Real 3D" };
        var first = groups.Select(g => Designs.All.First(d => d.Group() == g)).ToArray();
        var before = first.ToDictionary(d => d.Id, d => { using var i = DesignThumbs.Render(d, set, null); return DesignThumbs.PixelHash(i); });
        // enough other designs of the same groups to let the pictures go several times
        foreach (var d in groups.SelectMany(g => Designs.All.Where(d => d.Group() == g && !first.Contains(d)).Take(3)))
        { using var i = DesignThumbs.Render(d, set, null); }
        foreach (var d in first)
        {
            using var again = DesignThumbs.Render(d, set, null);
            Assert.Equal(before[d.Id], DesignThumbs.PixelHash(again));
        }
    }
}
