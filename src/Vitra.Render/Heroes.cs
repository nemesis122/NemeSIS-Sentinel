using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>The hero shape of each design: the big glass for the CPU and GPU temperature.
/// Draw returns where the temperature number goes (centre, baseline) and its size.</summary>
public static class Heroes
{
    public readonly record struct Spot(float X, float Y, float Size);

    public static Spot Draw(Glass g, Design d, float x, float y, float w, float h, float pct, SKColor col, bool gpu = false)
    {
        float cx = x + w / 2, t = g.Animate ? g.T : 1.3f;
        SKCanvas c = g.Canvas;
        float big = Math.Clamp(Math.Min(w * 0.3f, h * 0.24f), 22, 52);
        // Shapes with the number underneath leave room for it.
        float small = big * 0.62f, below = small + small * 0.42f + 8;
        if (d.Hero is "fiber" or "chandelier" or "hydrometer") { h -= below; }
        switch (d.Hero)
        {
            case "cylinder":
            {
                float cw = Math.Min(w * 0.78f, h * 0.62f);
                g.Cylinder(cx, y + 10, cw, h - 22, pct, col, d.Effect);
                return new Spot(cx, y + h * 0.6f, big);
            }
            case "capsule":
            {
                float tw = Math.Min(w * 0.5f, h * 0.42f);
                g.Capsule(cx - tw / 2, y + 6, tw, h - 12, pct, col, d.Effect);
                return new Spot(cx, y + h * 0.58f, big * 0.88f);
            }
            case "testtube":
            {
                float tw = Math.Min(w * 0.5f, h * 0.42f);
                g.TestTube(cx - tw / 2, y + 10, tw, h - 16, pct, col, d.Effect);
                return new Spot(cx, y + h * 0.58f, big * 0.88f);
            }
            case "planet":
            {
                float r = Math.Min(w * 0.33f, h * 0.4f), cy = y + h / 2;
                Planet(g, cx, cy, r, pct, col);
                return new Spot(cx, cy + big * 0.3f, big * 0.85f);
            }
            case "snowglobe":
            {
                float r = Math.Min(w * 0.42f, (h - 26) / 2.1f), cy = y + r + 4;
                using var p = new SKPath(); p.AddCircle(cx, cy, r);
                g.Vessel(p, cx - r, cy - r, 2 * r, cy + r, pct, col, LiquidEffect.Bubbles);
                using (var sn = Glass.FillPaint(new SKColor(255, 255, 255, 215)))
                    for (int i = 0; i < 26; i++)
                    {
                        float a = Glass.Rnd(i) * 6.28f + t * (0.3f + Glass.Rnd(i + 3) * 0.5f), rr = r * 0.8f * Glass.Rnd(i + 7);
                        c.DrawCircle(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr * 0.8f - MathF.Sin(t + i) * 3, 1 + Glass.Rnd(i + 2) * 1.6f, sn);
                    }
                // a turned walnut base with a brass collar and a brass foot ring, lit from the left
                {
                    float topY = cy + r * 0.55f, botY = y + h - 4, tw = r * 0.86f, bw = r * 0.98f;
                    var wood = new[] { new SKColor(0x1E, 0x10, 0x08), new SKColor(0x6A, 0x3C, 0x1C), new SKColor(0x9A, 0x5C, 0x2C), new SKColor(0x4A, 0x28, 0x12), new SKColor(0x16, 0x0C, 0x06) };
                    var pos = new[] { 0f, .28f, .4f, .72f, 1f };
                    using var bp = new SKPath(); bp.MoveTo(cx - tw, topY); bp.CubicTo(cx - tw * 1.02f, topY + (botY - topY) * .45f, cx - bw * 1.04f, botY - 14, cx - bw, botY - 10); bp.LineTo(cx + bw, botY - 10); bp.CubicTo(cx + bw * 1.04f, botY - 14, cx + tw * 1.02f, topY + (botY - topY) * .45f, cx + tw, topY); bp.Close();
                    using (var wp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - bw, 0), new SKPoint(cx + bw, 0), wood, pos, SKShaderTileMode.Clamp) }) c.DrawPath(bp, wp);
                    using (var grain = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .6f, Color = new SKColor(0x10, 0x06, 0x02, 70) })
                        for (int gI = 1; gI < 6; gI++) { float gy2 = topY + (botY - 10 - topY) * gI / 6f; c.DrawLine(cx - bw * .95f, gy2, cx + bw * .95f, gy2 + 1.5f * MathF.Sin(gI), grain); }
                    using (var sheen = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, topY), new SKPoint(0, botY), new[] { new SKColor(255, 220, 180, 50), new SKColor(255, 220, 180, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(bp, sheen);
                    var brass = new[] { new SKColor(0x5A, 0x3C, 0x10), new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0xB8, 0x86, 0x2E), new SKColor(0x6A, 0x46, 0x10), new SKColor(0x3A, 0x24, 0x08) };
                    var bpos = new[] { 0f, .3f, .45f, .75f, 1f };
                    using (var col2 = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - tw, 0), new SKPoint(cx + tw, 0), brass, bpos, SKShaderTileMode.Clamp) }) c.DrawRoundRect(cx - tw - 2, topY - 3, tw * 2 + 4, 7, 3, 3, col2);
                    using (var foot = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - bw, 0), new SKPoint(cx + bw, 0), brass, bpos, SKShaderTileMode.Clamp) }) c.DrawRoundRect(cx - bw - 3, botY - 11, bw * 2 + 6, 9, 3, 3, foot);
                    using (var sh = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }) c.DrawOval(new SKRect(cx - bw, botY - 4, cx + bw, botY + 4), sh);
                }
                Shine(c, cx - r * 0.4f, cy - r * 0.45f, r * 0.22f, r * 0.11f);
                return new Spot(cx, cy + big * 0.3f, big * 0.85f);
            }
            case "perfume":
            {
                float pw = Math.Min(w * 0.72f, h * 0.62f), px = cx - pw / 2, bt = y + h * 0.3f, k = 14, bot = y + h - 4;
                // polished gold collar with rings, and a faceted crystal stopper on top
                {
                    float nx = cx - pw * 0.13f, nw = pw * 0.26f, ny = y + h * 0.17f, nh = h * 0.13f;
                    var gc = new[] { new SKColor(0x5A, 0x3C, 0x10), new SKColor(0xFF, 0xE6, 0x9A), new SKColor(0xB0, 0x80, 0x2A), new SKColor(0x4A, 0x30, 0x0C), new SKColor(0xE8, 0xC0, 0x60) };
                    using (var gp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(nx, 0), new SKPoint(nx + nw, 0), gc, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(nx, ny, nw, nh, 2, 2, gp);
                    using (var rl = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = new SKColor(0x3A, 0x26, 0x08, 170) }) { c.DrawLine(nx, ny + nh * .3f, nx + nw, ny + nh * .3f, rl); c.DrawLine(nx, ny + nh * .7f, nx + nw, ny + nh * .7f, rl); }
                    float sw2 = pw * 0.24f, sTop = y + 1, sBot = ny + 1, sMid = sTop + (sBot - sTop) * .45f;
                    using var gem = new SKPath(); gem.MoveTo(cx - sw2 * .42f, sTop); gem.LineTo(cx + sw2 * .42f, sTop); gem.LineTo(cx + sw2, sMid); gem.LineTo(cx + sw2 * .5f, sBot); gem.LineTo(cx - sw2 * .5f, sBot); gem.LineTo(cx - sw2, sMid); gem.Close();
                    using (var gf = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - sw2, sTop), new SKPoint(cx + sw2, sBot), new[] { new SKColor(255, 255, 255, 230), new SKColor(col.Red, col.Green, col.Blue, 120), new SKColor(200, 220, 255, 150), new SKColor(255, 255, 255, 200) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(gem, gf);
                    using (var fl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .9f, Color = new SKColor(255, 255, 255, 170) })
                    { c.DrawPath(gem, fl); c.DrawLine(cx - sw2, sMid, cx + sw2, sMid, fl); c.DrawLine(cx - sw2 * .42f, sTop, cx - sw2 * .15f, sMid, fl); c.DrawLine(cx + sw2 * .42f, sTop, cx + sw2 * .15f, sMid, fl); c.DrawLine(cx - sw2 * .15f, sMid, cx, sBot, fl); c.DrawLine(cx + sw2 * .15f, sMid, cx, sBot, fl); }
                    float tw = .5f + .5f * MathF.Sin(t * 2.2f + cx); using (var sp = new SKPaint { IsAntialias = true, StrokeWidth = 1.2f, Color = new SKColor(255, 255, 255, (byte)(220 * tw)) }) { float sx = cx + sw2 * .35f, sy = sTop + (sMid - sTop) * .6f; c.DrawLine(sx - 5 * tw, sy, sx + 5 * tw, sy, sp); c.DrawLine(sx, sy - 5 * tw, sx, sy + 5 * tw, sp); }
                }
                using var p = new SKPath();
                p.MoveTo(px + k, bt); p.LineTo(px + pw - k, bt); p.LineTo(px + pw, bt + k); p.LineTo(px + pw, bot - k); p.LineTo(px + pw - k, bot); p.LineTo(px + k, bot); p.LineTo(px, bot - k); p.LineTo(px, bt + k); p.Close();
                g.Vessel(p, px, bt, pw, bot, pct, col, LiquidEffect.Glitter);
                using (var f = Glass.LinePaint(new SKColor(255, 255, 255, 40), 1)) c.DrawRect(px + k, bt + k, pw - 2 * k, bot - bt - 2 * k, f);
                return new Spot(cx, bt + (bot - bt) * 0.62f, big * 0.88f);
            }
            case "nautilus":
            {
                float r = Math.Min(w * 0.46f, h * 0.46f), cy = y + h / 2;
                Nautilus(c, cx + 4, cy + 4, r, pct, col, t);
                return new Spot(cx, cy + big * 0.35f, big * 0.8f);
            }
            case "fiber":
            {
                Fiber(c, cx, y, w, h, pct, col, t);
                return new Spot(cx, y + h + small + 2, small);
            }
            case "jellyfish":
            {
                Jellyfish(c, cx, y + 4, w, h - 4, pct, col, t);
                return new Spot(cx, y + h * 0.36f, big * 0.72f);
            }
            case "geode":
            {
                float r = Math.Min(w * 0.46f, h * 0.46f), cy = y + h / 2;
                Geode(c, cx, cy, r, pct, col, t);
                return new Spot(cx, cy + big * 0.3f, big * 0.8f);
            }
            case "chandelier":
            {
                Chandelier(c, cx, y, w, h, pct, col, t);
                return new Spot(cx, y + h + small + 2, small);
            }
            case "iceberg":
            {
                Iceberg(g, x + w * 0.05f, y + 8, w * 0.9f, h - 12, pct, col, t);
                return new Spot(cx, y + h * 0.78f, big * 0.8f);
            }
            case "bubblecolumn":
            {
                float tw = Math.Min(w * 0.44f, h * 0.36f);
                using (var cap = Glass.FillPaint(new SKColor(0x2A, 0x30, 0x38)))
                {
                    c.DrawRoundRect(cx - tw / 2 - 4, y + h - 16, tw + 8, 14, 4, 4, cap);
                    c.DrawRoundRect(cx - tw / 2 - 4, y, tw + 8, 9, 4, 4, cap);
                }
                float lvlPct = 0.25f + 0.75f * pct, top = y + 6, hh = h - 22;
                g.Capsule(cx - tw / 2, top, tw, hh, lvlPct, col, LiquidEffect.Bubbles);
                float lvl = top + hh - (hh - 6) * lvlPct, speed = 70;
                c.Save(); c.ClipRoundRect(new SKRoundRect(new SKRect(cx - tw / 2 + 3, lvl, cx + tw / 2 - 3, top + hh - 3), tw / 2 - 3), antialias: true);
                using (var ring = Glass.LinePaint(new SKColor(255, 255, 255, 180), 1))
                using (var fillb = Glass.FillPaint(new SKColor(255, 255, 255, 30)))
                using (var dot = Glass.FillPaint(new SKColor(255, 255, 255, 200)))
                    for (int i = 0; i < 26; i++)
                    {
                        float span = Math.Max(1, top + hh - 6 - lvl), yy = top + hh - 6 - (t * speed * (0.7f + Glass.Rnd(i) * 0.6f) + Glass.Rnd(i * 3) * h) % span;
                        float rr = 2 + Glass.Rnd(i + 5) * 4.5f, xx = cx + MathF.Sin(t * 3 + i) * (tw * 0.22f) * Glass.Rnd(i + 2);
                        c.DrawCircle(xx, yy, rr, fillb); c.DrawCircle(xx, yy, rr, ring); c.DrawCircle(xx - rr * 0.35f, yy - rr * 0.35f, rr * 0.3f, dot);
                    }
                c.Restore();
                return new Spot(cx, y + h * 0.6f, big * 0.85f);
            }
            case "rotameter":
            {
                float tw = Math.Min(w * 0.3f, h * 0.24f), tx = cx - tw / 2 - 8;
                g.Capsule(tx, y, tw, h, 1, Glass.Shade(col, -0.55f), LiquidEffect.Bubbles);
                using (var tk = Glass.LinePaint(new SKColor(255, 255, 255, 100), 1))
                    for (int i = 0; i <= 10; i++) { float yy = y + h - 14 - (h - 28) * i / 10f; c.DrawLine(tx + tw + 4, yy, tx + tw + (i % 5 == 0 ? 18 : 10), yy, tk); }
                g.Bubbles(tx + 4, y + 6, tw - 8, h - 12, 14, 91, false);
                float by = y + h - 14 - (h - 28) * pct + MathF.Sin(t * 4) * 2, br = tw * 0.36f;
                using (var ball = Glass.SpherePaint(col, tx + tw / 2, by, br)) c.DrawCircle(tx + tw / 2, by, br, ball);
                Shine(c, tx + tw / 2 - br * 0.3f, by - br * 0.4f, br * 0.28f, br * 0.16f);
                return new Spot(cx + tw * 0.9f, y + h * 0.5f, big * 0.62f);
            }
            case "spiritlevel":
            {
                float tw = Math.Min(w * 0.26f, h * 0.22f), tx = cx - tw / 2 - 16;
                using (var frame = Glass.FillPaint(new SKColor(0x2A, 0x2F, 0x36))) c.DrawRoundRect(tx - 8, y + 2, tw + 16, h - 4, 10, 10, frame);
                g.Capsule(tx, y + 8, tw, h - 16, 1, col, LiquidEffect.Bubbles);
                using (var mk = Glass.LinePaint(new SKColor(10, 10, 10), 2)) { c.DrawLine(tx, y + h * 0.3f, tx + tw, y + h * 0.3f, mk); c.DrawLine(tx, y + h * 0.7f, tx + tw, y + h * 0.7f, mk); }
                float by = y + h - 30 - (h - 60) * pct + MathF.Sin(t * 2) * 1.5f;
                using (var bub = Glass.FillPaint(new SKColor(255, 255, 255, 190))) c.DrawOval(tx + tw / 2, by, tw * 0.36f, tw * 0.62f, bub);
                Shine(c, tx + tw / 2 - tw * 0.1f, by - tw * 0.3f, tw * 0.1f, tw * 0.16f);
                return new Spot(cx + tw * 1.1f, y + h * 0.5f, big * 0.62f);
            }
            case "rainbow":
            {
                float tw = Math.Min(w * 0.38f, h * 0.32f);
                Rainbow(g, cx - tw / 2, y, tw, h, pct, t);
                return new Spot(cx, y + h * 0.58f, big * 0.8f);
            }
            case "bubbler":
            {
                float bw = Math.Min(w * 0.66f, h * 0.6f);
                Bubbler(g, cx, y + 16, bw, h - 18, pct, col, t);
                return new Spot(cx + bw * 0.12f, y + h * 0.82f, big * 0.8f);
            }
            case "swanneck":
            {
                SwanNeck(c, cx, y + 8, w * 0.88f, h - 26, pct, col, t);
                return new Spot(cx + w * 0.24f, y + h * 0.82f, big * 0.7f);
            }
            case "fizz":
            {
                float fw = Math.Min(w * 0.7f, h * 0.6f), fx0 = cx - fw / 2, bt = y + 8, bot = y + h - 2;
                using var p = new SKPath(); p.MoveTo(fx0, bt); p.LineTo(fx0 + fw, bt); p.LineTo(fx0 + fw - 8, bot); p.LineTo(fx0 + 8, bot); p.Close();
                g.Vessel(p, fx0, bt, fw, bot, pct, col, LiquidEffect.Fizz);
                float lvl = bot - (bot - bt) * pct;
                using (var foam = Glass.FillPaint(new SKColor(0xF4, 0xF1, 0xE8, 240)))
                    for (int i = 0; i < 9; i++) c.DrawCircle(fx0 + 6 + i * (fw - 12) / 8, lvl - 2, 6 + Glass.Rnd(i + 2) * 5 + MathF.Sin(t * 2 + i) * 1.2f, foam);
                return new Spot(cx, y + h * 0.78f, big * 0.85f);
            }
            case "rig":
            case "pumphead":
            case "gpublock":
                if (d.Hero == "gpublock" || (d.Hero == "rig" && gpu))
                {
                    float bw = Math.Min(w - 4, h * 1.25f);
                    Rgb.Waterblock(g, cx - bw / 2, y + h * 0.5f - bw * 0.42f, bw, bw * 0.84f, pct);
                    return new Spot(cx - 6, y + h * 0.5f + big * 0.3f, big * 0.8f);
                }
                else
                {
                    float r = Math.Min(w * 0.36f, h * 0.36f);
                    Rgb.PumpHead(g, cx, y + h / 2, r, pct, col);
                    return new Spot(cx, y + h / 2 + big * 0.3f, big * 0.8f);
                }
            case "nvme":
            {
                float nw = Math.Min(w - 4, h * 1.2f), nh = nw * 0.8f;
                Rgb.Nvme(g, cx - nw / 2, y + h / 2 - nh / 2, nw, nh, pct, col);
                return new Spot(cx - 4, y + h / 2 + big * 0.3f, big * 0.82f);
            }
            case "fanhero":
            {
                float r = Math.Min(w * 0.34f, h * 0.34f);
                Rgb.Fan(g, cx, y + h / 2, r, 600 + 2200 * pct);
                return new Spot(cx, y + h / 2 + big * 0.3f, big * 0.8f);
            }
            case "distro":
            {
                float dh = h - below;
                Rgb.Distro(g, x + 4, y + 4, w - 8, dh - 8, pct);
                return new Spot(cx, y + dh + small + 2, small);
            }
            case "reservoir":
            {
                float rw = Math.Min(w * 0.4f, h * 0.34f);
                Rgb.Reservoir(g, cx, y + 10, rw, h - 40, pct);
                return new Spot(cx, y + h * 0.5f, big * 0.72f);
            }
            case "chipdome":
            {
                float r = Math.Min(w * 0.42f, h * 0.42f);
                Rgb.ChipDome(g, cx, y + h * 0.42f, r, pct, col);
                return new Spot(cx, y + h * 0.36f, big * 0.72f);
            }
            case "hydrometer":
            {
                float hw = Math.Min(w * 0.5f, h * 0.42f);
                Hydrometer(g, cx, y, hw, h, pct, col, t);
                return new Spot(cx, y + h + small - 14, small);
            }
        }
        return new Spot(cx, y + h / 2, big);
    }

    private static void Shine(SKCanvas c, float x, float y, float rx, float ry)
    {
        using var p = Glass.FillPaint(new SKColor(255, 255, 255, 80));
        c.Save(); c.RotateDegrees(-35, x, y); c.DrawOval(x, y, rx, ry, p); c.Restore();
    }

    public static void Planet(Glass g, float cx, float cy, float r, float pct, SKColor col)
    {
        SKCanvas c = g.Canvas; float t = g.Animate ? g.T : 1.3f;
        c.Save(); c.RotateDegrees(-14, cx, cy);
        using (var ring = Glass.LinePaint(Glass.Shade(col, 0.3f).WithAlpha(90), 7)) c.DrawOval(cx, cy, r * 1.55f, r * 0.38f, ring);
        c.Restore();
        using (var gl = Glass.FillPaint(new SKColor(255, 255, 255, 13))) c.DrawCircle(cx, cy, r, gl);
        using (var rim = Glass.LinePaint(new SKColor(255, 255, 255, 82), 1.3f)) c.DrawCircle(cx, cy, r, rim);
        float lvl = cy + r - 2 * r * pct;
        using var clip = new SKPath(); clip.AddCircle(cx, cy, r - 3);
        c.Save(); c.ClipPath(clip, antialias: true);
        using var wave = new SKPath(); wave.MoveTo(cx - r, cy + r + 4);
        for (int i = 0; i <= 16; i++) wave.LineTo(cx - r + 2 * r * i / 16, lvl + MathF.Sin(t * 2 + i * 0.8f) * 2.5f);
        wave.LineTo(cx + r, cy + r + 4); wave.Close();
        using (var lq = Glass.SpherePaint(col, cx, cy, r)) c.DrawPath(wave, lq);
        g.Bubbles(cx - r, lvl, 2 * r, cy + r - lvl, 8, 51, false);
        c.Restore();
        // Front half of the ring passes in front of the planet.
        c.Save(); c.RotateDegrees(-14, cx, cy);
        using (var front = Glass.LinePaint(Glass.Shade(col, 0.45f).WithAlpha(215), 7))
        { var rect = new SKRect(cx - r * 1.55f, cy - r * 0.38f, cx + r * 1.55f, cy + r * 0.38f); using var arc = new SKPath(); arc.AddArc(rect, 0, 180); c.DrawPath(arc, front); }
        c.Restore();
        Shine(c, cx - r * 0.38f, cy - r * 0.45f, r * 0.28f, r * 0.14f);
    }

    private static void Nautilus(SKCanvas c, float cx, float cy, float r, float pct, SKColor col, float t)
    {
        const int n = 14; int filled = (int)Math.Round(n * pct);
        using var stroke = Glass.LinePaint(new SKColor(255, 255, 255, 90), 1);
        for (int i = n - 1; i >= 0; i--)
        {
            float a0 = i * 0.62f, a1 = (i + 1) * 0.62f, r0 = r * MathF.Pow(0.9f, n - 1 - i), r1 = r0 * 0.62f;
            SKPoint P(float a, float rr) => new(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr);
            using var p = new SKPath();
            p.MoveTo(P(a0, r1)); p.LineTo(P(a0, r0)); p.LineTo(P(a1, r0 * 0.94f)); p.LineTo(P(a1, r1 * 0.94f)); p.Close();
            bool on = n - 1 - i < filled;
            float pulse = on ? 0.55f + 0.4f * (1 - i / (float)n) + 0.06f * MathF.Sin(t * 2 + i) : 0;
            using var f = Glass.FillPaint(on ? col.WithAlpha((byte)(255 * Math.Clamp(pulse, 0, 1))) : new SKColor(255, 255, 255, 10));
            c.DrawPath(p, f); c.DrawPath(p, stroke);
        }
    }

    private static void Fiber(SKCanvas c, float cx, float top, float w, float h, float pct, SKColor col, float t)
    {
        float baseY = top + h * 0.62f;
        {
            float vb = top + h * 0.86f, vt = baseY, hw = w * 0.17f, nw = w * 0.07f;
            using var p = new SKPath(); p.MoveTo(cx - nw, vt); p.CubicTo(cx - nw, vt + (vb - vt) * .35f, cx - hw * 1.15f, vt + (vb - vt) * .55f, cx - hw, vb); p.LineTo(cx + hw, vb); p.CubicTo(cx + hw * 1.15f, vt + (vb - vt) * .55f, cx + nw, vt + (vb - vt) * .35f, cx + nw, vt); p.Close();
            using (var vp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - hw, 0), new SKPoint(cx + hw, 0), new[] { new SKColor(0x06, 0x06, 0x08), new SKColor(0x4A, 0x4E, 0x58), new SKColor(0x12, 0x13, 0x16), new SKColor(0x2A, 0x2C, 0x32), new SKColor(0x04, 0x04, 0x05) }, new[] { 0, .3f, .5f, .8f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(p, vp);
            using (var glowB = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(40 + 80 * pct)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(cx - nw * 1.6f, vt - 4, cx + nw * 1.6f, vt + 4), glowB);
            using (var rim = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - nw, 0), new SKPoint(cx + nw, 0), new[] { new SKColor(0x50, 0x56, 0x60), SKColors.White, new SKColor(0x40, 0x44, 0x4C) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(cx - nw - 1.5f, vt - 2, nw * 2 + 3, 4, 2, 2, rim);
            using (var sh = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 160), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }) c.DrawOval(new SKRect(cx - hw, vb - 3, cx + hw, vb + 4), sh);
        }
        const int n = 26;
        for (int i = 0; i < n; i++)
        {
            float a = -MathF.PI / 2 + (i / (float)(n - 1) - 0.5f) * 2.2f, len = h * (0.45f + 0.12f * Glass.Rnd(i)), sway = MathF.Sin(t * 1.2f + i) * 4;
            float ex = cx + MathF.Cos(a) * len * 0.7f + sway, ey = baseY + MathF.Sin(a) * len;
            bool lit = Glass.Rnd(i + 9) < pct; float tw = 0.5f + 0.5f * MathF.Sin(t * 3 + i * 1.3f);
            using var p = new SKPath(); p.MoveTo(cx, baseY); p.QuadTo(cx + (ex - cx) * 0.3f, ey + len * 0.25f, ex, ey);
            // the strand carries the light: dark at the vase, bright towards the lit tip
            using (var sp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Shader = SKShader.CreateLinearGradient(new SKPoint(cx, baseY), new SKPoint(ex, ey), new[] { new SKColor(255, 255, 255, 30), lit ? col.WithAlpha(170) : new SKColor(255, 255, 255, 60) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(p, sp);
            if (lit) { using var glow = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(140 * tw)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }; c.DrawCircle(ex, ey, 6, glow); }
            using var tip = Glass.FillPaint(lit ? Glass.Shade(col, 0.55f).WithAlpha((byte)(255 * (0.7f + 0.3f * tw))) : new SKColor(0x55, 0x55, 0x66, 128));
            c.DrawCircle(ex, ey, lit ? 2.8f : 1.6f, tip);
        }
    }

    private static void Jellyfish(SKCanvas c, float cx, float top, float w, float h, float pct, SKColor col, float t)
    {
        float pulse = 1 + MathF.Sin(t * 2.2f) * 0.05f, r = Math.Min(w * 0.42f, h * 0.34f) * pulse, cy = top + r + MathF.Sin(t * 1.1f) * 4;
        using var ten = Glass.LinePaint(Glass.Shade(col, 0.3f).WithAlpha(140), 2);
        for (int i = 0; i < 7; i++)
        {
            float x0 = cx - r * 0.75f + i * r * 0.25f; using var p = new SKPath(); p.MoveTo(x0, cy);
            for (int k = 1; k <= 8; k++) p.LineTo(x0 + MathF.Sin(t * 2 + k * 0.8f + i) * 5, cy + k * (h - r - 34) / 8f);
            c.DrawPath(p, ten);
        }
        using var bell = new SKPath();
        bell.MoveTo(cx - r, cy); bell.ArcTo(new SKRect(cx - r, cy - r * 0.9f, cx + r, cy + r * 0.9f), 180, 180, false);
        bell.QuadTo(cx + r * 0.5f, cy + 10, cx, cy + 4); bell.QuadTo(cx - r * 0.5f, cy + 10, cx - r, cy); bell.Close();
        using (var f = Glass.SpherePaint(col, cx, cy - r * 0.3f, r)) { f.Color = f.Color.WithAlpha((byte)(255 * (0.35f + 0.6f * pct))); c.DrawPath(bell, f); }
        using (var rim = Glass.LinePaint(new SKColor(255, 255, 255, 102), 1)) c.DrawPath(bell, rim);
        Shine(c, cx - r * 0.35f, cy - r * 0.5f, r * 0.22f, r * 0.1f);
    }

    private static void Geode(SKCanvas c, float cx, float cy, float r, float pct, SKColor col, float t)
    {
        using (var rock = Glass.FillPaint(new SKColor(0x3B, 0x35, 0x30))) c.DrawOval(cx, cy, r, r * 0.92f, rock);
        using (var rim = Glass.LinePaint(new SKColor(0x6B, 0x62, 0x5A), 6)) c.DrawOval(cx, cy, r, r * 0.92f, rim);
        using (var inner = Glass.FillPaint(Glass.Shade(col, -0.8f))) c.DrawOval(cx, cy, r * 0.86f, r * 0.78f, inner);
        using var edge = Glass.LinePaint(new SKColor(255, 255, 255, 76), 0.6f);
        const int n = 30;
        for (int i = 0; i < n; i++)
        {
            float a = i / (float)n * 6.283f, rr = r * 0.84f, len = r * (0.25f + 0.3f * Glass.Rnd(i)), wv = 0.14f;
            bool lit = Glass.Rnd(i + 4) < pct;
            using var p = new SKPath();
            p.MoveTo(cx + MathF.Cos(a - wv) * rr, cy + MathF.Sin(a - wv) * rr * 0.9f);
            p.LineTo(cx + MathF.Cos(a) * (rr - len), cy + MathF.Sin(a) * (rr - len) * 0.9f);
            p.LineTo(cx + MathF.Cos(a + wv) * rr, cy + MathF.Sin(a + wv) * rr * 0.9f); p.Close();
            var fc = lit ? Glass.Shade(col, 0.2f * Glass.Rnd(i + 1)) : Glass.Shade(col, -0.5f);
            using var f = Glass.FillPaint(fc.WithAlpha((byte)(255 * (lit ? 0.75f + 0.25f * MathF.Sin(t * 2 + i) : 0.6f))));
            c.DrawPath(p, f); c.DrawPath(p, edge);
        }
        using (var glow = Glass.FillPaint(col.WithAlpha((byte)(255 * (0.12f + 0.1f * MathF.Sin(t * 2)))))) c.DrawCircle(cx, cy, r * 0.35f, glow);
    }

    private static void Chandelier(SKCanvas c, float cx, float top, float w, float h, float pct, SKColor col, float t)
    {
        using var gold = Glass.LinePaint(new SKColor(0xE0, 0xB8, 0x5A), 3.4f);
        c.DrawLine(cx, top, cx, top + 18, gold);
        using (var a1 = new SKPath()) { a1.MoveTo(cx - w * 0.42f, top + 28); a1.QuadTo(cx, top + 58, cx + w * 0.42f, top + 28); c.DrawPath(a1, gold); }
        using (var a2 = new SKPath()) { a2.MoveTo(cx - w * 0.28f, top + 20); a2.QuadTo(cx, top + 42, cx + w * 0.28f, top + 20); c.DrawPath(a2, gold); }
        using var thread = Glass.LinePaint(new SKColor(255, 255, 255, 90), 1);
        using var edge = Glass.LinePaint(new SKColor(255, 255, 255, 128), 0.6f);
        const int n = 11;
        for (int i = 0; i < n; i++)
        {
            float f = i / (float)(n - 1), x = cx - w * 0.42f + f * w * 0.84f, y0 = top + 28 + MathF.Sin(f * MathF.PI) * 28;
            float len = 24 + MathF.Sin(f * MathF.PI) * (h - 90) + (i % 2) * 12;
            bool lit = f <= pct + 0.02f || Glass.Rnd(i) < pct; float sw = MathF.Sin(t * 1.5f + i) * 1.5f;
            c.DrawLine(x, y0, x + sw, y0 + len, thread);
            for (int k = 1; k <= 3; k++)
            {
                float yy = y0 + len * k / 3, xx = x + sw * k / 3;
                // a cut crystal drop: bright facets, lit by the load colour, with a sparkle now and then
                using var p = new SKPath(); p.MoveTo(xx, yy - 8); p.LineTo(xx + 4.5f, yy - 1); p.LineTo(xx, yy + 10); p.LineTo(xx - 4.5f, yy - 1); p.Close();
                float tw = 0.7f + 0.3f * MathF.Sin(t * 3 + i + k);
                if (lit) using (var gl = Glass.FillPaint(col.WithAlpha((byte)(90 * tw)))) { gl.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4); c.DrawCircle(xx, yy, 7, gl); }
                using (var fl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(xx - 4.5f, yy - 8), new SKPoint(xx + 4.5f, yy + 10), lit ? new[] { new SKColor(255, 255, 255, 240), col.WithAlpha((byte)(255 * tw)), Glass.Shade(col, -0.4f) } : new[] { new SKColor(255, 255, 255, 150), new SKColor(200, 210, 225, 70), new SKColor(120, 130, 150, 60) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(p, fl);
                c.DrawPath(p, edge); c.DrawLine(xx, yy - 8, xx, yy + 10, edge);
                float sp = MathF.Pow(Math.Max(0, MathF.Sin(t * 2.3f + i * 1.7f + k * 2.9f)), 12);
                if (sp > 0.05f) using (var sk = Glass.LinePaint(new SKColor(255, 255, 255, (byte)(255 * sp)), 1)) { c.DrawLine(xx - 6 * sp, yy - 2, xx + 6 * sp, yy - 2, sk); c.DrawLine(xx, yy - 8 * sp - 2, xx, yy + 8 * sp - 2, sk); }
            }
        }
    }

    private static void Iceberg(Glass g, float x, float y, float w, float h, float pct, SKColor col, float t)
    {
        SKCanvas c = g.Canvas;
        float wl = y + h * 0.42f + MathF.Sin(t) * 2;
        c.Save(); c.ClipRoundRect(new SKRoundRect(new SKRect(x, y, x + w, y + h), 8), antialias: true);
        using (var water = Glass.LiquidVPaint(col, wl, y + h - wl)) { water.Color = water.Color.WithAlpha(150); c.DrawRect(x, wl, w, y + h - wl, water); }
        float top = wl - h * 0.36f * (0.3f + pct * 0.7f), cx = x + w / 2;
        using (var ice = Glass.FillPaint(new SKColor(0xE8, 0xF4, 0xFF, 242)))
        { using var p = new SKPath(); p.MoveTo(cx - w * 0.2f, wl); p.LineTo(cx - w * 0.08f, top + 10); p.LineTo(cx + w * 0.02f, top); p.LineTo(cx + w * 0.14f, top + 18); p.LineTo(cx + w * 0.24f, wl); p.Close(); c.DrawPath(p, ice); }
        using (var under = Glass.FillPaint(new SKColor(0xBF, 0xE3, 0xFF, 100)))
        { using var p = new SKPath(); p.MoveTo(cx - w * 0.2f, wl); p.LineTo(cx - w * 0.34f, wl + h * 0.25f); p.LineTo(cx - w * 0.05f, y + h - 10); p.LineTo(cx + w * 0.3f, wl + h * 0.3f); p.LineTo(cx + w * 0.24f, wl); p.Close(); c.DrawPath(p, under); }
        g.Bubbles(x + 4, wl, w - 8, y + h - wl, 6, 33, false);
        using (var line = Glass.LinePaint(new SKColor(255, 255, 255, 150), 1.5f))
        { using var p = new SKPath(); for (int i = 0; i <= 20; i++) { float px = x + w * i / 20, py = wl + MathF.Sin(t * 2 + i * 0.8f) * 1.6f; if (i == 0) p.MoveTo(px, py); else p.LineTo(px, py); } c.DrawPath(p, line); }
        c.Restore();
        using (var frame = Glass.LinePaint(new SKColor(255, 255, 255, 64), 1)) c.DrawRoundRect(x, y, w, h, 8, 8, frame);
    }

    private static readonly SKColor[] RainbowColours =
    {
        new(0xFF, 0x4D, 0x6D), new(0xFF, 0x9F, 0x3D), new(0xFF, 0xC5, 0x3D), new(0x2F, 0xE3, 0x9B), new(0x3D, 0x8B, 0xFF), new(0xA4, 0x6B, 0xFF)
    };

    private static void Rainbow(Glass g, float x, float y, float w, float h, float pct, float t)
    {
        SKCanvas c = g.Canvas; float r = w / 2;
        var rr = new SKRoundRect(new SKRect(x, y, x + w, y + h), r, r);
        using (var gl = Glass.GlassPaint(x, w)) c.DrawRoundRect(rr, gl);
        c.Save(); c.ClipRoundRect(new SKRoundRect(new SKRect(x + 3, y + 3, x + w - 3, y + h - 3), r - 3), antialias: true);
        float fillH = (h - 8) * pct, lh = fillH / RainbowColours.Length;
        for (int i = 0; i < RainbowColours.Length; i++)
        {
            float y0 = y + h - 4 - lh * (i + 1);
            using var p = new SKPath(); p.MoveTo(x, y0 + lh + 2);
            for (int k = 0; k <= 10; k++) p.LineTo(x + w * k / 10, y0 + MathF.Sin(t * 1.6f + k + i) * 1.5f);
            p.LineTo(x + w, y0 + lh + 2); p.Close();
            using var f = Glass.LiquidHPaint(RainbowColours[i], x, w); c.DrawPath(p, f);
        }
        g.Bubbles(x + 4, y + h - 4 - fillH, w - 8, fillH, 10, 61, false);
        c.Restore();
        using (var rim = Glass.LinePaint(new SKColor(255, 255, 255, 82), 1.2f)) c.DrawRoundRect(rr, rim);
        using (var hl = Glass.FillPaint(new SKColor(255, 255, 255, 64))) c.DrawRoundRect(x + w * 0.18f, y + r * 0.6f, w * 0.08f, h - r * 1.2f, 2, 2, hl);
    }

    private static void Bubbler(Glass g, float cx, float top, float w, float h, float pct, SKColor col, float t)
    {
        SKCanvas c = g.Canvas; float x = cx - w / 2, bt = top + h * 0.2f, bot = top + h;
        using var p = new SKPath();
        p.MoveTo(x, bt + 14); p.QuadTo(x, bt, x + 14, bt); p.LineTo(x + w - 14, bt); p.QuadTo(x + w, bt, x + w, bt + 14); p.LineTo(x + w, bot - 10);
        p.QuadTo(x + w, bot, x + w - 10, bot); p.LineTo(x + 10, bot); p.QuadTo(x, bot, x, bot - 10); p.Close();
        g.Vessel(p, x, bt, w, bot, pct, col, LiquidEffect.Bubbles, effect: false);
        using (var tube = Glass.LinePaint(new SKColor(255, 255, 255, 115), 6))
        {
            using var t1 = new SKPath(); t1.MoveTo(cx - w * 0.36f, top - 12); t1.QuadTo(cx - w * 0.18f, top - 12, cx - w * 0.18f, top); t1.LineTo(cx - w * 0.18f, bot - 22); c.DrawPath(t1, tube);
            c.DrawLine(cx + w * 0.22f, top + 4, cx + w * 0.22f, bt, tube);
        }
        float lvl = bot - (bot - bt) * pct;
        c.Save(); c.ClipPath(p, antialias: true);
        using (var ring = Glass.LinePaint(new SKColor(255, 255, 255, 190), 1))
        using (var fb = Glass.FillPaint(new SKColor(255, 255, 255, 38)))
            for (int i = 0; i < 18; i++)
            {
                float span = Math.Max(10, bot - 22 - lvl), sp = 50 + Glass.Rnd(i) * 40;
                float yy = bot - 22 - (t * sp + Glass.Rnd(i + 3) * 200) % span, rr = 2 + Glass.Rnd(i + 8) * 5;
                float xx = cx - w * 0.18f + MathF.Sin(t * 4 + i) * 6 + (Glass.Rnd(i + 1) - 0.5f) * 18;
                c.DrawCircle(xx, yy, rr, fb); c.DrawCircle(xx, yy, rr, ring);
            }
        c.Restore();
    }

    private static void SwanNeck(SKCanvas c, float cx, float top, float w, float h, float pct, SKColor col, float t)
    {
        using var p = new SKPath();
        p.MoveTo(cx - w * 0.3f, top + h); p.LineTo(cx - w * 0.3f, top + h * 0.45f);
        p.CubicTo(cx - w * 0.3f, top, cx + w * 0.35f, top, cx + w * 0.35f, top + h * 0.3f);
        p.CubicTo(cx + w * 0.35f, top + h * 0.55f, cx, top + h * 0.55f, cx, top + h * 0.75f); p.LineTo(cx, top + h * 0.8f);
        using var measure = new SKPathMeasure(p, false); float len = measure.Length;
        // a real glass tube: soft glow, clear wall, shaded liquid with a bright edge and a highlight along the glass
        using (var glow = Glass.LinePaint(col.WithAlpha(50), 30)) { glow.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8); c.DrawPath(p, glow); }
        using (var outer = Glass.LinePaint(new SKColor(255, 255, 255, 95), 22)) c.DrawPath(p, outer);
        using (var inner = Glass.LinePaint(new SKColor(10, 13, 18, 210), 19)) c.DrawPath(p, inner);
        using (var liquid = Glass.LinePaint(Glass.Shade(col, -0.25f), 15)) { liquid.PathEffect = SKPathEffect.CreateDash(new[] { Math.Max(0.1f, len * pct), len }, 0); c.DrawPath(p, liquid); }
        using (var core = Glass.LinePaint(col, 9)) { core.PathEffect = SKPathEffect.CreateDash(new[] { Math.Max(0.1f, len * pct), len }, 0); c.DrawPath(p, core); }
        using (var lite = Glass.LinePaint(Glass.Shade(col, 0.55f), 3)) { lite.PathEffect = SKPathEffect.CreateDash(new[] { Math.Max(0.1f, len * pct), len }, 0); c.Save(); c.Translate(-2.5f, -1.5f); c.DrawPath(p, lite); c.Restore(); }
        using (var hl = Glass.LinePaint(new SKColor(255, 255, 255, 120), 1.6f)) { c.Save(); c.Translate(-7, -4); c.DrawPath(p, hl); c.Restore(); }
        using (var flow = Glass.LinePaint(new SKColor(255, 255, 255, 190), 5))
        {
            float off = -(t * 40) % 24;
            using var seg = new SKPath(); measure.GetSegment(0, len * pct, seg, true);
            flow.PathEffect = SKPathEffect.CreateDash(new[] { 0.1f, 24f }, off); c.DrawPath(seg, flow);
        }
    }

    private static void Hydrometer(Glass g, float cx, float top, float w, float h, float pct, SKColor col, float t)
    {
        SKCanvas c = g.Canvas; float x = cx - w / 2, lvl = top + h * 0.18f;
        using (var gl = Glass.GlassPaint(x, w)) c.DrawRoundRect(x, top, w, h - 20, 8, 8, gl);
        using (var lq = Glass.LiquidHPaint(col, x, w)) { lq.Color = lq.Color.WithAlpha(220); c.DrawRoundRect(x + 3, lvl, w - 6, top + h - 20 - lvl - 3, 5, 5, lq); }
        g.Bubbles(x + 4, lvl, w - 8, top + h - 24 - lvl, 10, 17, false);
        float sw = w * 0.3f, bob = top + h * 0.05f + (1 - pct) * h * 0.22f + MathF.Sin(t * 1.5f) * 2;
        using (var stem = Glass.FillPaint(new SKColor(255, 255, 255, 190))) c.DrawRoundRect(cx - 3, bob, 6, h * 0.36f, 3, 3, stem);
        using (var tick = Glass.LinePaint(Glass.Shade(col, -0.6f), 1.2f)) for (int i = 0; i < 6; i++) c.DrawLine(cx - 3, bob + 8 + i * 10, cx + 3, bob + 8 + i * 10, tick);
        using (var bulb = Glass.FillPaint(new SKColor(255, 255, 255, 140))) c.DrawOval(cx, bob + h * 0.36f + sw * 0.9f, sw / 2, sw, bulb);
        using (var weight = Glass.FillPaint(new SKColor(0xC9, 0xA2, 0x4A))) c.DrawCircle(cx, bob + h * 0.36f + sw * 1.7f, sw * 0.3f, weight);
        using (var rim = Glass.LinePaint(new SKColor(255, 255, 255, 82), 1.2f)) c.DrawRoundRect(x, top, w, h - 20, 8, 8, rim);
    }
}
