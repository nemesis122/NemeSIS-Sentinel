using SkiaSharp;

namespace Vitra.Render;

/// <summary>
/// Life for designs that stand still at idle: the model hovers gently, a sheen glides over polished metal, gold and glass,
/// a soft breath in the parts that glow, and a few small glints on the brightest highlights.
/// Everything is drawn only on the model itself (a mask taken from one still picture of it), never on its texts.
/// </summary>
internal static class IdleLife
{
    public static readonly HashSet<string> Designs = new(StringComparer.Ordinal)
    {
        "3d-hardware-coolant", "3d-spirit-level", "3d-tesla-coil", "3d-hardware-newton-cradle", "lux-titanium-exhausts",
        "3d-brass-counter", "3d-hardware-busbar", "3d-hardware-glass-float", "3d-hardware-ssd", "3d-hardware-glass-u-ball",
        "3d-edge-lit-acrylic", "lux-rose-gold-rings", "3d-hardware-glass-drop-ball", "3d-hardware-patch", "3d-hardware-wafer",
        "3d-battery-cells", "3d-hardware-ram", "3d-retro-crt", "3d-hardware-sfp", "3d-hardware-glass-optical-ring",
        "3d-hardware-splice", "lux-throttle-levers", "idea-molten-gold", "lux-hi-fi-vu", "lux-newton-s-cradle",
        "lux-coin-stacks", "lux-katana", "lux-gold-bullion", "lux-brass-counter", "lux-split-flap",
    };

    /// <summary>A gentle hover of the whole model, up and down by a few pixels. (A tilt was tried: turning the
    /// pictures every frame cost more than the whole sidebar.)</summary>
    public static void Hover(SKCanvas canvas, SKRect area, float t)
    {
        float lift = MathF.Sin(t * 2 * MathF.PI / 1.8f) * Math.Clamp(area.Height / 70f, 2f, 5f);
        canvas.Translate(0, lift);
    }

    private sealed class Masks
    {
        public required SKImage Shine;    // bright, polished parts
        public required SKImage Glow;     // saturated, glowing parts
        public required SKPoint[] Glints; // the brightest small highlights
    }

    private static readonly Dictionary<string, Masks?> cache = new();
    internal static void ClearCache() { lock (cache) cache.Clear(); }

    /// <summary>Draws the life on top of a hero that was just drawn into <paramref name="area"/>.
    /// <paramref name="still"/> draws the same hero, standing still, into another canvas.</summary>
    public static void Draw(SKCanvas canvas, string designId, SKRect area, float t, Func<SKCanvas, Ink, bool> still, SKRect? shownText = null)
    {
        if (!Designs.Contains(designId) || area.Width < 20 || area.Height < 20) return;
        string key = $"{designId}/{area.Width:0}x{area.Height:0}/{shownText}";
        Masks? m;
        lock (cache)
            if (!cache.TryGetValue(key, out m)) cache[key] = m = Build(area, still, shownText);
        if (m == null) return;

        // 1. sheen: a wide, soft band of light crossing the model diagonally, once every 2 units of animation time (about 7 s at Slow, 4 s at Normal)
        float period = 2.0f, u = (t % period) / period;
        float span = area.Width + area.Height;
        float x0 = area.Left - area.Height * .6f - span * .25f + u * span * 1.5f;
        // only while the band of light crosses the model
        var along = new SKPoint(area.Height * .6f, area.Height);
        float len2 = along.X * along.X + along.Y * along.Y;
        float T(float x, float y) => ((x - x0) * along.X + (y - area.Top) * along.Y) / len2;
        float tMin = Math.Min(T(area.Left, area.Top), T(area.Left, area.Bottom)), tMax = Math.Max(T(area.Right, area.Top), T(area.Right, area.Bottom));
        if (tMax > .3f && tMin < .7f)
        {
            // one pass, no extra layer: the band of light, kept only where the model is polished
            using var band = SKShader.CreateLinearGradient(new SKPoint(x0, area.Top), new SKPoint(x0 + area.Height * .6f, area.Bottom),
                new[] { SKColors.Transparent, new SKColor(255, 246, 225, 0), new SKColor(255, 248, 232, 235), new SKColor(255, 246, 225, 0), SKColors.Transparent },
                new[] { 0f, .36f, .5f, .64f, 1f }, SKShaderTileMode.Clamp);
            var fit = SKMatrix.CreateScaleTranslation(area.Width / m.Shine.Width, area.Height / m.Shine.Height, area.Left, area.Top);
            using var shine = m.Shine.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, fit);
            using var lit = SKShader.CreateCompose(band, shine, SKBlendMode.DstIn);
            using var paint = new SKPaint { Shader = lit, FilterQuality = SKFilterQuality.Medium };
            canvas.DrawRect(area, paint);
        }

        // 2. breath: the glowing parts brighten and dim very slowly
        float breath = .5f + .5f * MathF.Sin(t * 2 * MathF.PI / 1.6f);
        using (var glow = new SKPaint { BlendMode = SKBlendMode.Plus, FilterQuality = SKFilterQuality.Medium,
                   ColorFilter = SKColorFilter.CreateBlendMode(new SKColor(255, 255, 255, (byte)(30 + 120 * breath)), SKBlendMode.DstIn) })
            canvas.DrawImage(m.Glow, area, glow);

        // 3. glints: small four-pointed stars that light up one after another on the brightest highlights
        using var star = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
        for (int i = 0; i < m.Glints.Length; i++)
        {
            float phase = (t / .8f + i * .618f) % 1f;
            float a = phase < .22f ? MathF.Sin(phase / .22f * MathF.PI) : 0;
            if (a <= .01f) continue;
            var p = new SKPoint(area.Left + m.Glints[i].X * area.Width, area.Top + m.Glints[i].Y * area.Height);
            float r = Math.Clamp(area.Width / 30f, 5f, 15f) * (.6f + .4f * a);
            using var core = SKShader.CreateRadialGradient(p, r * .55f, new[] { new SKColor(255, 250, 235, (byte)(200 * a)), SKColors.Transparent }, null, SKShaderTileMode.Clamp);
            star.Shader = core; canvas.DrawCircle(p, r * .55f, star);
            star.Shader = null; star.Color = new SKColor(255, 248, 230, (byte)(150 * a)); star.StrokeWidth = Math.Max(.8f, r / 9f);
            canvas.DrawLine(p.X - r, p.Y, p.X + r, p.Y, star); canvas.DrawLine(p.X, p.Y - r, p.X, p.Y + r, star);
        }
    }

    private static Masks? Build(SKRect area, Func<SKCanvas, Ink, bool> still, SKRect? shownText)
    {
        int w = (int)Math.Ceiling(area.Width), h = (int)Math.Ceiling(area.Height);
        // the model twice: with its texts and without them; where they differ is text, and text gets no light
        var saved = TextGate.Keep;
        using var bmp = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var bare = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Premul);
        try
        {
            // the texts the sidebar really shows (in strips some rows of the model are left out), in this picture's pixels
            SKRect? shown = shownText is SKRect k ? new SKRect(k.Left - area.Left, k.Top - area.Top, k.Right - area.Left, k.Bottom - area.Top) : null;
            foreach (var (target, keep) in new[] { (bmp, shown), (bare, (SKRect?)new SKRect(-9, -9, -8, -8)) })
            {
                TextGate.Keep = keep;
                using var cv = new SKCanvas(target);
                cv.Clear(SKColors.Black); cv.Translate(-area.Left, -area.Top);
                if (!still(cv, new Ink(cv))) return null;
            }
        }
        finally { TextGate.Keep = saved; }
        var withText = bmp.Pixels; var noText = bare.Pixels;
        var isText = new bool[w * h];
        for (int i = 0; i < w * h; i++)
        {
            var a = withText[i]; var b = noText[i];
            if (Math.Abs(a.Red - b.Red) + Math.Abs(a.Green - b.Green) + Math.Abs(a.Blue - b.Blue) > 40)
                for (int dy = -3; dy <= 3; dy++) for (int dx = -3; dx <= 3; dx++)
                {
                    int x = i % w + dx, y = i / w + dy;
                    if (x >= 0 && y >= 0 && x < w && y < h) isText[y * w + x] = true;
                }
        }
        var shine = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Premul);
        var glow = new SKBitmap(w, h, SKColorType.Rgba8888, SKAlphaType.Premul);
        var src = noText;
        var shinePx = new SKColor[w * h]; var glowPx = new SKColor[w * h];
        var lum = new float[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x; var c = src[i];
                if (isText[i]) continue;
                float max = Math.Max(c.Red, Math.Max(c.Green, c.Blue)) / 255f, min = Math.Min(c.Red, Math.Min(c.Green, c.Blue)) / 255f;
                float l = (.3f * c.Red + .59f * c.Green + .11f * c.Blue) / 255f;
                lum[i] = l;
                float s = Math.Clamp((l - .32f) / .5f, 0, 1);              // polished, bright surfaces catch the sheen
                shinePx[i] = new SKColor(255, 255, 255, (byte)(255 * s * s));
                float sat = max > 0 ? (max - min) / max : 0;               // glowing, coloured parts breathe
                float g = Math.Clamp((sat - .45f) / .4f, 0, 1) * Math.Clamp((max - .45f) / .4f, 0, 1);
                glowPx[i] = new SKColor((byte)(c.Red * g), (byte)(c.Green * g), (byte)(c.Blue * g), 255);
            }
        shine.Pixels = shinePx; glow.Pixels = glowPx;
        // brightest small highlights, spread over the model
        var glints = new List<SKPoint>();
        int cell = Math.Max(16, w / 6);
        var candidates = new List<(float L, int X, int Y)>();
        for (int cy = 0; cy + cell <= h; cy += cell)
            for (int cx = 0; cx + cell <= w; cx += cell)
            {
                float best = 0; int bx = 0, by = 0;
                for (int y = cy; y < cy + cell; y += 2) for (int x = cx; x < cx + cell; x += 2) if (lum[y * w + x] > best) { best = lum[y * w + x]; bx = x; by = y; }
                if (best > .82f) candidates.Add((best, bx, by));
            }
        foreach (var c in candidates.OrderByDescending(c => c.L).Take(9)) glints.Add(new SKPoint(c.X / (float)w, c.Y / (float)h));
        var m = new Masks { Shine = SKImage.FromBitmap(shine), Glow = SKImage.FromBitmap(glow), Glints = glints.ToArray() };
        shine.Dispose(); glow.Dispose();
        return m;
    }
}
