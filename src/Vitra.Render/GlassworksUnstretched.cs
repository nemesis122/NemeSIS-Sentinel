using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Glassworks art is square-pixel art. Stretching it to the sidebar height made round parts oval.
/// Here the art is drawn once at its own proportions and only its calm rows (empty glass, straight pipes,
/// plain panel) grow to fill the height, so turbines, fans and vessels stay round and texts keep their shape.</summary>
internal static class GlassworksUnstretched
{
    private sealed record Zoomed(int Top, int Bottom, int ArtTop, int ArtBottom, float Zoom, float Tall = 1);
    private sealed record Map(int[] Rows, float[] Out, int Height, List<Zoomed>? Bands = null);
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
            {
                var bands = new List<(int, int)>();
                if (RealSidebar.PanelBands(variant) is { } g)
                {
                    float k = displayWidth / 380;
                    foreach (var b in g.Bands)
                        bands.Add(((int)MathF.Round((bodyTop + (b.Top - g.SourceTop) * k) * sx), (int)MathF.Round((bodyTop + (b.Bottom - g.SourceTop) * k) * sx)));
                }
                Maps[key] = map = Build(image, (int)MathF.Round(bodyTop * sx), (int)MathF.Round(height * sx), artInk.Boxes, sx, bands, variant is 2 or 6 ? 1.2f : 1.35f);
            }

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
        // Each panel picture is zoomed evenly into its taller band (cropped a little at the sides), so the panels are filled
        // with picture instead of empty rows
        foreach (var zb in map.Bands ?? [])
        {
            float left = (width - displayWidth) / 2, frame = 11 * displayWidth / 380;
            float top = map.Out[zb.Top] * scaleBack, bottom = map.Out[zb.Bottom] * scaleBack;
            var inner = new SKRect(left + frame, top, left + displayWidth - frame, bottom);
            using (var black = new SKPaint { Color = SKColors.Black }) canvas.DrawRect(inner, black);
            var src = new SKRect(left * sx, zb.ArtTop, (left + displayWidth) * sx, zb.ArtBottom);
            float dw = src.Width * scaleBack * zb.Zoom, dh = src.Height * scaleBack * zb.Zoom * zb.Tall, cx = left + displayWidth / 2, cy = (top + bottom) / 2;
            canvas.Save();
            canvas.ClipRect(inner);
            canvas.DrawImage(image, src, new SKRect(cx - dw / 2, cy - dh / 2, cx + dw / 2, cy + dh / 2), Blit);
            canvas.Restore();
        }
        foreach (var box in artInk.Boxes)
        {
            var zb = map.Bands?.FirstOrDefault(b => box.Box.MidY * sx >= b.Top && box.Box.MidY * sx < b.Bottom);
            if (zb == null) { ink.Boxes.Add(box with { Box = new SKRect(box.Box.Left, Y(map, box.Box.Top, sx), box.Box.Right, Y(map, box.Box.Bottom, sx)) }); continue; }
            // a text inside a zoomed panel picture moves and grows with it
            float left = (width - displayWidth) / 2, cx = left + displayWidth / 2;
            float top = map.Out[zb.Top] / sx, bottom = map.Out[zb.Bottom] / sx, cy = (top + bottom) / 2, artMid = (zb.ArtTop + zb.ArtBottom) / 2f / sx;
            float kx = zb.Zoom, ky = zb.Zoom * zb.Tall;
            ink.Boxes.Add(box with { Box = new SKRect(cx + (box.Box.Left - cx) * kx, cy + (box.Box.Top - artMid) * ky, cx + (box.Box.Right - cx) * kx, cy + (box.Box.Bottom - artMid) * ky) });
        }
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
    private static Map Build(SKImage image, int bodyTop, int outHeight, List<TextBox> texts, float sx, List<(int Top, int Bottom)>? bands = null, float zoomCap = 1.35f)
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
        // Every panel band first takes the height for an even zoom of its picture (up to 1.35), the calm rows get the rest
        var zoomed = new List<Zoomed>();
        var bandGrow = new float[h];
        int x0 = (int)(w * .06f), x1 = (int)(w * .94f);
        foreach (var (bt, bb) in bands ?? [])
        {
            int t0 = Math.Clamp(bt, 0, h - 1), b0 = Math.Clamp(bb, t0 + 1, h), rowsN = b0 - t0, artTop = -1, artBottom = -1;
            for (int y = t0; y < b0; y++)
            {
                int lit = 0;
                for (int x = x0; x < x1; x++) { int i = (y * w + x) * 4; if (pixels[i] + pixels[i + 1] + pixels[i + 2] > 120) lit++; }
                if (lit > (x1 - x0) * .04f) { if (artTop < 0) artTop = y; artBottom = y + 1; }
            }
            if (artTop < 0) continue;
            for (int y = t0; y < b0; y++) { calm[y] = false; blocked[y] = true; }
            float zoom = zoomCap, want = (artBottom - artTop) * zoom + 6 * sx - rowsN;
            float g = Math.Clamp(Math.Min(want, extra * .45f) / rowsN, 0, 3);
            zoom = Math.Min(zoom, (rowsN * (1 + g) - 6 * sx) / (artBottom - artTop));
            for (int y = t0; y < b0; y++) bandGrow[y] = g;
            extra -= g * rowsN;
            zoomed.Add(new Zoomed(t0, b0, artTop, artBottom, Math.Max(1, zoom)));
        }
        calmCount = calm.Count(c => c);
        int bandRows = zoomed.Count;
        if (zoomed.Count >= 2)
        {
            // calm rows (cores, plain gaps) grow at most by half; what is left goes to the CPU and GPU pictures,
            // drawn up to 12 % taller than wide and centred in their band
            float calmShare = Math.Min(extra, calmCount * .5f), spare = extra - calmShare;
            for (int n = 0; n < 2 && spare > 0; n++)
            {
                var z = zoomed[n]; int rowsN = z.Bottom - z.Top;
                float now = rowsN * (1 + bandGrow[z.Top]), art = (z.ArtBottom - z.ArtTop) * z.Zoom;
                float add = Math.Min(spare / (2 - n), Math.Max(0, art * 1.12f + 6 * sx - now));
                if (add <= 0) continue;
                float g2 = add / rowsN;
                for (int y = z.Top; y < z.Bottom; y++) bandGrow[y] += g2;
                spare -= add; extra -= add;
                zoomed[n] = z with { Tall = Math.Min(1.12f, (now + add - 6 * sx) / art) };
            }
        }
        float grow = calmCount == 0 ? 0 : Math.Min(bandRows > 0 ? .5f : 2f, extra / calmCount);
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
            outY[y + 1] = outY[y] + (bandGrow[y] > 0 ? 1 + bandGrow[y] : text ? 1 : 1 + even + (calm[y] ? grow * (1 + even) : 0));
        }
        // keep the bottom exactly at the sidebar bottom
        // keep the bottom exactly at the sidebar bottom (only the stretched rows absorb rounding)
        float missing = outHeight - outY[h];
        if (Math.Abs(missing) > .01f && soft > 0)
        {
            float step = missing / soft, acc = 0;
            for (int y = 0; y < h; y++) { if (y >= bodyTop && !blocked[y]) acc += step; outY[y + 1] += acc; }
        }
        return new Map(rows, outY, h, zoomed);
    }
}
