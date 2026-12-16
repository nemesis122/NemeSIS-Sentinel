using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Glassworks art is square-pixel art. Stretching it to the sidebar height made round parts oval.
/// Here the art is drawn once at its own proportions and only its calm rows (empty glass, straight pipes,
/// plain panel) grow to fill the height, so turbines, fans and vessels stay round and texts keep their shape.</summary>
internal static class GlassworksUnstretched
{
    private sealed record Map(int[] Rows, float[] Out, int Height);
    private static readonly Dictionary<string, Map> Maps = new();
    internal static void ClearCache() { lock (Maps) Maps.Clear(); }
    [ThreadStatic] private static SKSurface? surface;
    [ThreadStatic] private static (int W, int H) surfaceSize;
    private static readonly SKPaint Blit = new() { FilterQuality = SKFilterQuality.Medium, IsAntialias = false };

    public static bool Draw(SKCanvas canvas, Ink ink, VitraSettings set, Readout live, Readout visual, float time,
        Design design, float width, float height, float bodyTop)
    {
        int variant = design.GlassworksVariant;
        if (design.Id == Designs.CoolantBank || design.Family == Designs.GlassworksCoolant) return false;
        if (variant < 1 || set.Horizontal || width <= 0 || height <= bodyTop) return false;
        var m = canvas.TotalMatrix;
        if (Math.Abs(m.SkewX) > 1e-4 || Math.Abs(m.SkewY) > 1e-4 || m.ScaleX <= 0 || Math.Abs(m.ScaleX - m.ScaleY) > 1e-3) return false;
        float sx = m.ScaleX;
        // The art at its own proportions: as wide as the reference drawing makes it, and as tall as that width asks for.
        float displayWidth = Math.Min(width, height * .61f);
        float uniform = bodyTop + RealSidebar.ArtHeight(variant) * displayWidth / 380;
        if (uniform * .61f < displayWidth - .5f || uniform >= height - 1) return false;

        int pw = (int)MathF.Ceiling(width * sx), ph = (int)MathF.Ceiling(uniform * sx);
        if (surface == null || surfaceSize != (pw, ph))
        {
            surface?.Dispose();
            surface = SKSurface.Create(new SKImageInfo(pw, ph, SKColorType.Rgba8888, SKAlphaType.Premul));
            surfaceSize = (pw, ph);
        }
        var off = surface.Canvas;
        off.ResetMatrix();
        off.Clear(SKColors.Transparent);
        off.Scale(sx);
        var artInk = new Ink(off) { Owner = ink.Owner, Scale = ink.Scale };
        var keep = TextGate.Keep;
        TextGate.Keep = null;
        bool drawn;
        try { drawn = new RealSidebar(off, artInk, set, live, visual, time, design).DrawReference(width, uniform, bodyTop); }
        finally { TextGate.Keep = keep; }
        // Designs drawn panel by panel (Coolant) have no reference art to unstretch.
        if (!drawn) return false;
        using var image = surface.Snapshot();

        string key = $"{design.Id}|{pw}x{ph}|{height * sx:0}";
        Map map;
        lock (Maps)
            if (!Maps.TryGetValue(key, out map!))
                Maps[key] = map = Build(image, (int)MathF.Round(bodyTop * sx), (int)MathF.Round(height * sx), artInk.Boxes, sx);

        // Draw the rows: runs of calm rows are drawn taller, every other row at its own height.
        float scaleBack = 1 / sx;
        int start = 0;
        for (int row = 1; row <= ph; row++)
        {
            if (row < ph && map.Rows[row] == map.Rows[start]) continue;
            var src = new SKRect(0, start, pw, row);
            var dst = new SKRect(0, map.Out[start] * scaleBack, width, map.Out[row] * scaleBack);
            canvas.DrawImage(image, src, dst, Blit);
            start = row;
        }
        foreach (var box in artInk.Boxes)
            ink.Boxes.Add(box with { Box = new SKRect(box.Box.Left, Y(map, box.Box.Top, sx), box.Box.Right, Y(map, box.Box.Bottom, sx)) });
        return true;
    }

    private static float Y(Map map, float y, float sx)
    {
        float d = Math.Clamp(y * sx, 0, map.Height);
        int i = Math.Min((int)d, map.Height - 1);
        return (map.Out[i] + (map.Out[i + 1] - map.Out[i]) * (d - i)) / sx;
    }

    /// <summary>Finds the calm rows of the art (rows that hardly differ from the next one, away from any text)
    /// and spreads the missing height over them.</summary>
    private static Map Build(SKImage image, int bodyTop, int outHeight, List<TextBox> texts, float sx)
    {
        int w = image.Width, h = image.Height;
        using var bitmap = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul));
        image.ReadPixels(bitmap.Info, bitmap.GetPixels(), bitmap.RowBytes, 0, 0);
        var pixels = bitmap.GetPixelSpan().ToArray();
        // A row is calm when it is plain across (few edges from left to right) and hardly differs from the next row.
        // Vertical parts such as vials or pipes repeat from row to row too, but they have edges across, so they stay.
        var busy = new int[h];
        for (int y = 0; y < h - 1; y++)
        {
            int a = y * w * 4, b = a + w * 4, down = 0, across = 0;
            for (int x = 0; x < w * 4 - 4; x += 4)
            {
                int d = Math.Abs(pixels[a + x] - pixels[b + x]) + Math.Abs(pixels[a + x + 1] - pixels[b + x + 1]) + Math.Abs(pixels[a + x + 2] - pixels[b + x + 2]);
                int e = Math.Abs(pixels[a + x] - pixels[a + x + 4]) + Math.Abs(pixels[a + x + 1] - pixels[a + x + 5]) + Math.Abs(pixels[a + x + 2] - pixels[a + x + 6]);
                if (d > 18) down++;
                if (e > 30) across++;
            }
            busy[y] = down * 4 + across;
        }
        busy[h - 1] = int.MaxValue;
        var blocked = new bool[h];
        for (int y = 0; y < Math.Min(h, bodyTop + 4); y++) blocked[y] = true;
        foreach (var t in texts)
            for (int y = Math.Max(0, (int)(t.Box.Top * sx) - 6); y < Math.Min(h, (int)(t.Box.Bottom * sx) + 6); y++) blocked[y] = true;
        // Calm rows: the quietest fifth of the body (fewest changing pixels), at least 6 rows from anything busy.
        int reach = (int)MathF.Ceiling(6 * sx);
        var cost = new int[h];
        for (int y = 0; y < h; y++)
        {
            int c = 0;
            for (int k = Math.Max(0, y - reach); k <= Math.Min(h - 1, y + reach); k++) c = Math.Max(c, blocked[k] ? int.MaxValue : busy[k]);
            cost[y] = c;
        }
        // Calm: rows with no more edges than the frames and pipes at the sides have (a few per side).
        int limit = (int)(26 * sx);
        var calm = new bool[h];
        for (int y = bodyTop; y < h; y++) calm[y] = cost[y] <= limit;
        int calmCount = calm.Count(c => c);
        // Calm rows grow at most to three times their height; whatever height is still missing is spread
        // evenly over the whole art, which is a far gentler stretch than before.
        float extra = outHeight - h;
        float grow = calmCount == 0 ? 0 : Math.Min(2f, extra / calmCount);
        // Rows with text never stretch, so letters keep their shape.
        int soft = 0;
        for (int y = bodyTop; y < h; y++) if (!blocked[y]) soft++;
        float rest = extra - grow * calmCount, even = soft == 0 ? 0 : rest / soft;
        var outY = new float[h + 1];
        var rows = new int[h];
        for (int y = 0; y < h; y++)
        {
            bool text = y < bodyTop || blocked[y];
            rows[y] = text ? 0 : calm[y] ? 1 : 2;
            outY[y + 1] = outY[y] + (text ? 1 : 1 + even + (calm[y] ? grow * (1 + even) : 0));
        }
        // keep the bottom exactly at the sidebar bottom
        // keep the bottom exactly at the sidebar bottom (only the stretched rows absorb rounding)
        float missing = outHeight - outY[h];
        if (Math.Abs(missing) > .01f && soft > 0)
        {
            float step = missing / soft, acc = 0;
            for (int y = 0; y < h; y++) { if (y >= bodyTop && !blocked[y]) acc += step; outY[y + 1] += acc; }
        }
        return new Map(rows, outY, h);
    }
}
