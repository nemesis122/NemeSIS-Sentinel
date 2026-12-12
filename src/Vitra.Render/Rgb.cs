using SkiaSharp;

namespace Vitra.Render;

/// <summary>RGB hardware: pump head, GPU waterblock, RAM sticks, NVMe, fans, reservoir, distro plate and
/// chip dome. The light runs through the rainbow over time; every part shows its own reading.</summary>
public static class Rgb
{
    public static SKColor Hue(float deg, float s = 0.9f, float l = 0.58f) => SKColor.FromHsl(((deg % 360) + 360) % 360, s * 100, l * 100);

    private static SKColor[] Rainbow(float shift, int n = 7) => Enumerable.Range(0, n).Select(i => Hue(shift + i * 360f / (n - 1))).ToArray();

    public static void Ring(SKCanvas c, float cx, float cy, float r, float width, float t, float alpha = 1)
    {
        using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width };
        p.Shader = SKShader.CreateSweepGradient(new SKPoint(cx, cy), Rainbow(t * 60).Select(col => col.WithAlpha((byte)(255 * alpha))).ToArray(), null);
        c.DrawCircle(cx, cy, r, p);
    }

    private static void Glow(SKCanvas c, SKRect r, float radius, SKColor col, float strength)
    {
        using var p = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(90 * strength)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) };
        c.DrawRoundRect(r, radius, radius, p);
    }

    private static SKPaint Grad(SKPoint a, SKPoint b, SKColor[] cols) => new() { IsAntialias = true, Shader = SKShader.CreateLinearGradient(a, b, cols, null, SKShaderTileMode.Clamp) };

    public static void PumpHead(Glass g, float cx, float cy, float r, float pct, SKColor col)
    {
        SKCanvas c = g.Canvas; float t = g.Animate ? g.T : 1.3f;
        using (var body = Glass.FillPaint(new SKColor(0x11, 0x14, 0x19))) c.DrawCircle(cx, cy, r + 14, body);
        using (var rim = Glass.LinePaint(new SKColor(0x2C, 0x32, 0x3C), 2)) c.DrawCircle(cx, cy, r + 14, rim);
        Ring(c, cx, cy, r + 6, 18, t, 0.18f);
        Ring(c, cx, cy, r + 6, 7, t);
        for (int k = 1; k <= 4; k++) Ring(c, cx, cy, r + 6 - k * r * 0.1f, 2.5f, t + k * 0.3f, 0.5f - k * 0.1f);
        float ir = r * 0.62f;
        using (var core = Glass.SpherePaint(col, cx, cy, ir)) c.DrawCircle(cx, cy, ir, core);
        // Coolant swirls inside; it turns faster the hotter it is.
        using var sw = Glass.LinePaint(new SKColor(255, 255, 255, 128), 2);
        for (int i = 0; i < 3; i++)
        {
            float a = t * 2 + i * 2.09f;
            using var p = new SKPath(); p.MoveTo(cx, cy);
            p.QuadTo(cx + MathF.Cos(a) * ir * 0.8f, cy + MathF.Sin(a) * ir * 0.8f, cx + MathF.Cos(a + 0.9f) * ir * 0.95f, cy + MathF.Sin(a + 0.9f) * ir * 0.95f);
            c.DrawPath(p, sw);
        }
    }

    public static void Waterblock(Glass g, float x, float y, float w, float h, float pct)
    {
        SKCanvas c = g.Canvas; float t = g.Animate ? g.T : 1.3f;
        var card = new SKRect(x, y + h * 0.2f, x + w, y + h * 0.82f);
        using (var pcb = Glass.FillPaint(new SKColor(0x15, 0x18, 0x1E))) c.DrawRoundRect(card, 10, 10, pcb);
        using (var edge = Glass.LinePaint(new SKColor(0x2C, 0x32, 0x3C), 1)) c.DrawRoundRect(card, 10, 10, edge);
        using (var gold = Glass.FillPaint(new SKColor(0xC9, 0xA2, 0x4A))) c.DrawRect(x + 14, y + h * 0.82f, w * 0.5f, 7, gold);
        using (var port = Glass.FillPaint(new SKColor(0x3A, 0x40, 0x4A))) for (int i = 0; i < 3; i++) c.DrawRoundRect(x + w - 16, y + h * 0.26f + i * h * 0.13f, 8, h * 0.08f, 2, 2, port);
        var block = new SKRect(x + 14, y + h * 0.27f, x + w - 26, y + h * 0.73f);
        Glow(c, block, 12, Hue(t * 40 + 60), 1);
        using (var glassFill = Glass.FillPaint(new SKColor(255, 255, 255, 16))) c.DrawRoundRect(block, 12, 12, glassFill);
        c.Save(); c.ClipRoundRect(new SKRoundRect(SKRect.Inflate(block, -3, -3), 9), antialias: true);
        var cols = new[] { Hue(t * 40), Hue(t * 40 + 120), Hue(t * 40 + 240) };
        using (var lq = Grad(new SKPoint(block.Left, 0), new SKPoint(block.Right, 0), cols)) { lq.Color = lq.Color.WithAlpha(150); c.DrawRect(block.Left, block.Bottom - block.Height * pct, block.Width, block.Height, lq); }
        using (var ch = Grad(new SKPoint(block.Left, 0), new SKPoint(block.Right, 0), cols))
        {
            ch.Style = SKPaintStyle.Stroke; ch.StrokeWidth = 4; ch.StrokeCap = SKStrokeCap.Round;
            for (int i = 0; i < 8; i++) { float yy = block.Top + 9 + i * (block.Height - 18) / 7; c.DrawLine(block.Left + 9, yy, block.Right - 9, yy, ch); }
        }
        g.Bubbles(block.Left, block.Top, block.Width, block.Height, 12, 3, false);
        c.Restore();
        using (var rim = Glass.LinePaint(new SKColor(255, 255, 255, 100), 1.2f)) c.DrawRoundRect(block, 12, 12, rim);
        using (var fit = Glass.FillPaint(new SKColor(0x8A, 0x92, 0x9C))) { c.DrawCircle(block.Left + block.Width * 0.2f, block.Top - 5, 7, fit); c.DrawCircle(block.Left + block.Width * 0.8f, block.Top - 5, 7, fit); }
    }

    public static void RamSticks(Glass g, float x, float y, float w, float h, float pct, int count = 4)
    {
        SKCanvas c = g.Canvas; float t = g.Animate ? g.T : 1.3f;
        float gap = 8, sw = (w - gap * (count - 1)) / count;
        for (int i = 0; i < count; i++)
        {
            float sx = x + i * (sw + gap);
            using (var body = Glass.FillPaint(new SKColor(0x1A, 0x1E, 0x25))) c.DrawRoundRect(sx, y + 14, sw, h - 14, 5, 5, body);
            using (var edge = Glass.LinePaint(new SKColor(0x2C, 0x32, 0x3C), 1)) c.DrawRoundRect(sx, y + 14, sw, h - 14, 5, 5, edge);
            var light = new SKRect(sx + 3, y, sx + sw - 3, y + 14);
            var cols = Enumerable.Range(0, 5).Select(k => Hue(k * 70 + t * 80 + i * 30)).ToArray();
            Glow(c, light, 5, cols[2], 1);
            using (var lp = Grad(new SKPoint(light.Left, 0), new SKPoint(light.Right, 0), cols)) c.DrawRoundRect(light, 5, 5, lp);
            float fh = (h - 24) * Math.Clamp(pct, 0, 1);
            using (var fp = Grad(new SKPoint(0, y + h), new SKPoint(0, y + 14), cols)) { fp.Color = fp.Color.WithAlpha(170); c.DrawRoundRect(sx + sw * 0.3f, y + h - 4 - fh, sw * 0.4f, fh, 3, 3, fp); }
            using var chip = Glass.FillPaint(new SKColor(0x2C, 0x32, 0x3C));
            int chips = Math.Max(2, (int)((h - 40) / 12));
            for (int k = 0; k < chips; k++) c.DrawRect(sx + 4, y + 22 + k * (h - 36) / chips, sw * 0.18f, (h - 36) / chips * 0.6f, chip);
        }
    }

    public static void Nvme(Glass g, float x, float y, float w, float h, float pct, SKColor col)
    {
        SKCanvas c = g.Canvas;
        using (var board = Glass.FillPaint(new SKColor(0x11, 0x22, 0x33))) c.DrawRoundRect(x, y + h * 0.3f, w, h * 0.4f, 5, 5, board);
        using (var gold = Glass.FillPaint(new SKColor(0xC9, 0xA2, 0x4A))) c.DrawRect(x + w - 8, y + h * 0.38f, 8, h * 0.24f, gold);
        var sink = new SKRect(x + w * 0.1f, y + h * 0.18f, x + w * 0.88f, y + h * 0.82f);
        Glow(c, sink, 9, col, 0.8f);
        using (var gp = Glass.FillPaint(new SKColor(255, 255, 255, 18))) c.DrawRoundRect(sink, 9, 9, gp);
        c.Save(); c.ClipRoundRect(new SKRoundRect(SKRect.Inflate(sink, -2, -2), 7), antialias: true);
        float lvl = sink.Bottom - sink.Height * Math.Clamp(pct, 0, 1);
        using (var lq = Glass.LiquidVPaint(col, lvl, sink.Bottom - lvl)) c.DrawRect(sink.Left, lvl, sink.Width, sink.Bottom - lvl, lq);
        g.Bubbles(sink.Left, lvl, sink.Width, sink.Bottom - lvl, 8, 8, false);
        c.Restore();
        using (var fin = Glass.LinePaint(new SKColor(255, 255, 255, 46), 1)) for (int i = 0; i < 9; i++) { float fx = sink.Left + 8 + i * (sink.Width - 16) / 8; c.DrawLine(fx, sink.Top, fx, sink.Bottom, fin); }
        using (var rim = Glass.LinePaint(new SKColor(255, 255, 255, 100), 1.1f)) c.DrawRoundRect(sink, 9, 9, rim);
    }

    public static void Fan(Glass g, float cx, float cy, float r, float rpm)
    {
        SKCanvas c = g.Canvas; float t = g.Animate ? g.T : 1.3f;
        using (var frame = Glass.FillPaint(new SKColor(0x11, 0x14, 0x19))) c.DrawRoundRect(cx - r - 10, cy - r - 10, 2 * r + 20, 2 * r + 20, 12, 12, frame);
        using (var edge = Glass.LinePaint(new SKColor(0x2C, 0x32, 0x3C), 1)) c.DrawRoundRect(cx - r - 10, cy - r - 10, 2 * r + 20, 2 * r + 20, 12, 12, edge);
        Ring(c, cx, cy, r + 1, 12, t, 0.15f);
        Ring(c, cx, cy, r + 1, 4.5f, t);
        // The blades turn at one calm, steady pace (a pace from the rpm jumped with every reading).
        float a0 = rpm > 0 ? t * 2.2f : .35f; // a stopped fan stands still
        using var blade = Glass.FillPaint(new SKColor(255, 255, 255, 46));
        using var line = Glass.LinePaint(new SKColor(255, 255, 255, 90), 1);
        for (int i = 0; i < 7; i++)
        {
            float a = a0 + i * 6.283f / 7;
            using var p = new SKPath();
            SKPoint P(float ang, float rr) => new(cx + MathF.Cos(ang) * rr, cy + MathF.Sin(ang) * rr);
            p.MoveTo(P(a, r * 0.24f)); p.QuadTo(P(a + 0.6f, r * 0.7f), P(a + 0.25f, r * 0.93f)); p.QuadTo(P(a - 0.1f, r * 0.6f), P(a - 0.3f, r * 0.24f)); p.Close();
            c.DrawPath(p, blade); c.DrawPath(p, line);
        }
        using (var hub = Glass.FillPaint(new SKColor(0x1A, 0x1E, 0x25))) c.DrawCircle(cx, cy, r * 0.24f, hub);
        using (var hubRim = Glass.LinePaint(Hue(t * 60), 2)) c.DrawCircle(cx, cy, r * 0.24f, hubRim);
    }

    public static void Reservoir(Glass g, float cx, float top, float w, float h, float pct)
    {
        SKCanvas c = g.Canvas; float t = g.Animate ? g.T : 1.3f; float x = cx - w / 2;
        using (var cap = Glass.FillPaint(new SKColor(0x2A, 0x30, 0x38))) c.DrawRoundRect(x - 5, top - 8, w + 10, 11, 4, 4, cap);
        using (var pump = Glass.FillPaint(new SKColor(0x1A, 0x1E, 0x25))) c.DrawRoundRect(x - 8, top + h, w + 16, 22, 6, 6, pump);
        using (var led = Glass.FillPaint(Hue(t * 60))) c.DrawRoundRect(x - 2, top + h + 7, w + 4, 5, 2.5f, 2.5f, led);
        var tube = new SKRect(x, top, x + w, top + h);
        Glow(c, tube, 8, Hue(t * 60 + 70), 0.9f);
        using (var gp = Glass.FillPaint(new SKColor(255, 255, 255, 16))) c.DrawRoundRect(tube, 8, 8, gp);
        c.Save(); c.ClipRoundRect(new SKRoundRect(SKRect.Inflate(tube, -3, -3), 6), antialias: true);
        float lvl = tube.Bottom - (h - 8) * Math.Clamp(pct, 0, 1);
        using (var lq = Grad(new SKPoint(0, tube.Bottom), new SKPoint(0, tube.Top), new[] { Hue(t * 60), Hue(t * 60 + 140) })) c.DrawRect(tube.Left, lvl, tube.Width, tube.Bottom - lvl, lq);
        g.Bubbles(tube.Left + 4, lvl, tube.Width - 8, tube.Bottom - lvl, 16, 21, false);
        c.Restore();
        using (var rim = Glass.LinePaint(new SKColor(255, 255, 255, 107), 1.2f)) c.DrawRoundRect(tube, 8, 8, rim);
        using (var hl = Glass.FillPaint(new SKColor(255, 255, 255, 76))) c.DrawRoundRect(x + 6, top + 8, 3.5f, h - 16, 2, 2, hl);
    }

    public static void Distro(Glass g, float x, float y, float w, float h, float pct)
    {
        SKCanvas c = g.Canvas; float t = g.Animate ? g.T : 1.3f;
        // milled acrylic with real thickness: a dark edge below, a sheen across, light running round the edge, four screws
        using (var edge = Glass.FillPaint(new SKColor(18, 20, 26))) c.DrawRoundRect(x + 3, y + 5, w, h, 14, 14, edge);
        using (var plate = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(x, y), new SKPoint(x + w, y + h), new[] { new SKColor(255, 255, 255, 34), new SKColor(255, 255, 255, 8), new SKColor(255, 255, 255, 20) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(x, y, w, h, 14, 14, plate);
        using (var lit = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3), Shader = SKShader.CreateSweepGradient(new SKPoint(x + w / 2, y + h / 2), new[] { Hue(t * 40), Hue(t * 40 + 120), Hue(t * 40 + 240), Hue(t * 40 + 360) }, null) }) c.DrawRoundRect(x, y, w, h, 14, 14, lit);
        using (var rim = Glass.LinePaint(new SKColor(255, 255, 255, 120), 1)) c.DrawRoundRect(x, y, w, h, 14, 14, rim);
        foreach (var (sx, sy) in new[] { (x + 9, y + 9), (x + w - 9, y + 9), (x + 9, y + h - 9), (x + w - 9, y + h - 9) })
            using (var sc = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(sx - 1, sy - 1), 4, new[] { new SKColor(245, 248, 252), new SKColor(110, 116, 126), new SKColor(30, 32, 38) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(sx, sy, 3.2f, sc);
        int rows = Math.Max(3, (int)(h / 26));
        using var path = new SKPath();
        path.MoveTo(x + 18, y + h - 14);
        for (int i = 0; i < rows; i++)
        {
            float yy = y + h - 14 - i * (h - 28) / (rows - 1);
            path.LineTo(i % 2 == 1 ? x + 18 : x + w - 18, yy);
            if (i < rows - 1) path.LineTo(i % 2 == 1 ? x + 18 : x + w - 18, yy - (h - 28) / (rows - 1));
        }
        using var measure = new SKPathMeasure(path); float len = measure.Length;
        using (var chan = Glass.LinePaint(new SKColor(255, 255, 255, 60), 14)) { chan.StrokeJoin = SKStrokeJoin.Round; c.DrawPath(path, chan); }
        using (var dark = Glass.LinePaint(new SKColor(10, 13, 18), 11)) c.DrawPath(path, dark);
        using (var mill = Glass.LinePaint(new SKColor(255, 255, 255, 40), 1)) { c.Save(); c.Translate(-1.5f, -1.5f); c.DrawPath(path, mill); c.Restore(); }
        using (var cool = Grad(new SKPoint(0, y + h), new SKPoint(0, y), new[] { Hue(300 + t * 30), Hue(200 + t * 30), Hue(120 + t * 30) }))
        {
            cool.Style = SKPaintStyle.Stroke; cool.StrokeWidth = 8; cool.StrokeJoin = SKStrokeJoin.Round; cool.StrokeCap = SKStrokeCap.Round;
            cool.PathEffect = SKPathEffect.CreateDash(new[] { Math.Max(0.1f, len * Math.Clamp(pct, 0, 1)), len }, 0);
            c.DrawPath(path, cool);
        }
        using var seg = new SKPath(); measure.GetSegment(0, len * Math.Clamp(pct, 0, 1), seg, true);
        using (var flow = Glass.LinePaint(new SKColor(255, 255, 255, 160), 2.5f)) { flow.PathEffect = SKPathEffect.CreateDash(new[] { 0.1f, 20f }, -(t * 40) % 20); c.DrawPath(seg, flow); }
    }

    public static void ChipDome(Glass g, float cx, float cy, float r, float pct, SKColor col)
    {
        SKCanvas c = g.Canvas;
        float iw = r * 1.3f, ih = r * 0.65f, baseY = cy + ih * 0.55f;
        using (var sub = new SKPath()) { sub.MoveTo(cx, cy + ih * 0.2f); sub.LineTo(cx + iw / 2, cy + ih * 0.7f); sub.LineTo(cx, cy + ih * 1.2f); sub.LineTo(cx - iw / 2, cy + ih * 0.7f); sub.Close(); using var p = Glass.FillPaint(new SKColor(0x2A, 0x30, 0x38)); c.DrawPath(sub, p); }
        using (var die = new SKPath()) { die.MoveTo(cx, cy + ih * 0.32f); die.LineTo(cx + iw / 2.6f, cy + ih * 0.7f); die.LineTo(cx, cy + ih * 1.08f); die.LineTo(cx - iw / 2.6f, cy + ih * 0.7f); die.Close(); using var p = Glass.FillPaint(col.WithAlpha(230)); c.DrawPath(die, p); }
        using var dome = new SKPath();
        dome.MoveTo(cx - r, baseY); dome.ArcTo(new SKRect(cx - r, baseY - r * 1.05f, cx + r, baseY + r * 1.05f), 180, 180, false); dome.Close();
        g.Vessel(dome, cx - r, baseY - r * 1.05f, 2 * r, baseY, pct * 0.9f, col, Vitra.Core.LiquidEffect.Bubbles);
        using (var ring = Glass.LinePaint(new SKColor(255, 255, 255, 90), 1)) c.DrawOval(cx, baseY, r, r * 0.14f, ring);
    }

    /// <summary>The coloured edge line of a panel in RGB designs.</summary>
    public static void Edge(SKCanvas c, float x, float y, float w, float t)
    {
        using var p = Grad(new SKPoint(x, 0), new SKPoint(x + w, 0), Rainbow(t * 40));
        p.Style = SKPaintStyle.Stroke; p.StrokeWidth = 2;
        c.DrawLine(x + 16, y + 0.5f, x + w - 16, y + 0.5f, p);
    }
}
