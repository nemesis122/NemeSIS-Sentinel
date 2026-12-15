using System.Collections.Concurrent;
using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    // Art behind the covers, so a cover can give back the bronze separator lines it hides.
    private SKImage? coverArt;
    private SKRect coverSource;

    private static readonly ConcurrentDictionary<(int Variant, SKRect Box), (float Top, float Bottom)[]> CoverLines = new();
    private static readonly ConcurrentDictionary<int, SKBitmap> CoverPixels = new();

    /// <summary>Draws the separator lines of the artwork that cross a cover box back on top of the cover.</summary>
    private void RestoreCoveredLines(SKRect box)
    {
        if (coverArt is not { } image || box.Width < 20) return;
        var source = coverSource;
        var bands = CoverLines.GetOrAdd((Variant, box), key => FindLines(image, source, key.Box));
        if (bands.Length == 0) return;
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium, Color = SKColors.White.WithAlpha((byte)(255 * palette.Opacity)) };
        float sy = source.Height / 760f, sx = source.Width / 380f;
        foreach (var (top, bottom) in bands)
        {
            var dst = B(box.Left, top, box.Right, bottom);
            var src = B(source.Left + dst.Left * sx, source.Top + dst.Top * sy, source.Left + dst.Right * sx, source.Top + dst.Bottom * sy);
            canvas.DrawImage(image, src, dst, paint);
        }
    }

    private (float Top, float Bottom)[] FindLines(SKImage image, SKRect source, SKRect box)
    {
        var pixels = CoverPixels.GetOrAdd(Variant, _ => SKBitmap.FromImage(image));
        float sy = source.Height / 760f, sx = source.Width / 380f;
        int x0 = (int)Math.Clamp(source.Left + box.Left * sx, 0, pixels.Width - 1);
        int x1 = (int)Math.Clamp(source.Left + box.Right * sx, x0 + 1, pixels.Width);
        int y0 = (int)Math.Clamp(source.Top + box.Top * sy, 0, pixels.Height - 1);
        int y1 = (int)Math.Clamp(source.Top + box.Bottom * sy, y0 + 1, pixels.Height);
        var lines = new List<(float, float)>();
        int start = -1;
        for (int y = y0; y <= y1; y++)
        {
            bool line = false;
            if (y < y1)
            {
                // A separator is a warm, bright row that runs across most of the box; text never does.
                int bright = 0;
                for (int x = x0; x < x1; x++)
                {
                    var c = pixels.GetPixel(x, y);
                    if (Math.Max(c.Red, Math.Max(c.Green, c.Blue)) > 95 && c.Red >= c.Blue + 15) bright++;
                }
                line = bright > (x1 - x0) * .62f;
            }
            if (line && start < 0) start = y;
            if (!line && start >= 0)
            {
                // Only thin rows: a thick bright band is artwork, not a line.
                if (y - start <= 6 * sy)
                    lines.Add(((start - 1 - source.Top) / sy, (y + 1 - source.Top) / sy));
                start = -1;
            }
        }
        return lines.ToArray();
    }
}
