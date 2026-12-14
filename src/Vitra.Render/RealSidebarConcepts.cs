using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    /// <summary>Subtle live pulses sit over the approved concept art; the actual art provides each
    /// design's distinct hardware silhouette and material detail.</summary>
    private void Motif(Artwork art, string part, float activity, float heat)
    {
        if (!Moving || Variant is < 1 or > 10 || art.Region.Width < 16 || art.Region.Height < 10 || part == "network") return;
        var b = art.Region;
        SKColor colour = Palette.Mix(Teal, Heat, heat);
        using var path = new SKPath();
        if (part == "drive")
        {
            if (Variant == 6)
            {
                path.MoveTo(b.Left + b.Width * .12f,b.Top + b.Height * .38f); path.LineTo(b.Right - b.Width * .10f,b.Top + b.Height * .38f);
                path.MoveTo(b.Left + b.Width * .12f,b.Top + b.Height * .68f); path.LineTo(b.Right - b.Width * .10f,b.Top + b.Height * .68f);
            }
            else { path.MoveTo(b.Left + b.Width * .10f,b.MidY); path.LineTo(b.Right - b.Width * .08f,b.MidY); }
        }
        else if (Variant is 4 or 9 && (Variant == 9 ? part == "cpu" : part == "gpu"))
        {
            float radius = Math.Min(b.Height * .36f,b.Width * .19f);
            path.AddCircle(b.MidX,b.MidY,radius);
        }
        else if (Variant == 1)
        {
            path.MoveTo(b.Left + b.Width * .20f,b.MidY); path.CubicTo(b.Left + b.Width * .20f,b.Top + b.Height * .12f,b.Right - b.Width * .20f,b.Top + b.Height * .12f,b.Right - b.Width * .20f,b.MidY);
        }
        else
        {
            path.MoveTo(b.Left + b.Width * .10f,b.MidY);
            path.CubicTo(b.Left + b.Width * .22f,b.Top + b.Height * .12f,b.Left + b.Width * .31f,b.Top + b.Height * .88f,b.Left + b.Width * .43f,b.MidY);
            path.CubicTo(b.Left + b.Width * .56f,b.Top + b.Height * .12f,b.Left + b.Width * .68f,b.Top + b.Height * .88f,b.Right - b.Width * .10f,b.MidY);
        }
        PulsePath(path,Phase.Of($"glassworks:{Variant}:{part}:{b.Left:0}",time,.42f+1.1f*Unit(activity)),activity,colour,1.2f);
    }
}
