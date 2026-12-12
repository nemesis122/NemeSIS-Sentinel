using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>3D glass shapes filled with liquid. Everything is drawn for a time t (seconds), so the
/// animation is the same picture sequence on every PC and in the screenshot tests.</summary>
public sealed class Glass
{
    private readonly SKCanvas c;
    public float T;
    public bool Animate = true;
    /// <summary>Hero motion: waves on the cylinder surface.</summary>
    public bool Motion;
    /// <summary>Smart effects for the next glass drawn: its state key, temperature, load and the settings. Null: none.</summary>
    public (string Key, double? Temp, double Load, Vitra.Core.VitraSettings S)? Smart;
    /// <summary>The smart effect the last glass showed (so the caller can leave out steam or frost meanwhile).</summary>
    public SmartFx.Kind SmartKind;
    public Glass(SKCanvas canvas, float t) { c = canvas; T = t; }

    public static float Rnd(int i) { double x = Math.Sin(i * 127.1 + 311.7) * 43758.5453; return (float)(x - Math.Floor(x)); }

    public static SKColor Shade(SKColor col, float f)
    {
        float r = col.Red, g = col.Green, b = col.Blue;
        if (f < 0) { r *= 1 + f; g *= 1 + f; b *= 1 + f; }
        else { r += (255 - r) * f; g += (255 - g) * f; b += (255 - b) * f; }
        return new SKColor((byte)r, (byte)g, (byte)b, col.Alpha);
    }

    private static SKPaint Fill(SKColor col) => new() { Color = col, IsAntialias = true };
    private static SKPaint Line(SKColor col, float w) => new() { Color = col, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round };
    private static readonly SKColor Rim = new(255, 255, 255, 80), Shine = new(255, 255, 255, 58);

    private static SKPaint LiquidH(SKColor col, float x, float w) => new()
    {
        IsAntialias = true,
        Shader = SKShader.CreateLinearGradient(new SKPoint(x, 0), new SKPoint(x + w, 0),
            new[] { Shade(col, -0.55f), col, Shade(col, 0.35f), col, Shade(col, -0.6f) }, new[] { 0f, 0.28f, 0.45f, 0.7f, 1f }, SKShaderTileMode.Clamp)
    };
    private static SKPaint LiquidV(SKColor col, float y, float h) => new()
    {
        IsAntialias = true,
        Shader = SKShader.CreateLinearGradient(new SKPoint(0, y), new SKPoint(0, y + h),
            new[] { Shade(col, 0.35f), col, Shade(col, -0.55f) }, new[] { 0f, 0.35f, 1f }, SKShaderTileMode.Clamp)
    };
    private static SKPaint GlassBody(float x, float w) => new()
    {
        IsAntialias = true,
        Shader = SKShader.CreateLinearGradient(new SKPoint(x, 0), new SKPoint(x + w, 0),
            new[] { new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 10), new SKColor(255, 255, 255, 5), new SKColor(255, 255, 255, 30) },
            new[] { 0f, 0.18f, 0.8f, 1f }, SKShaderTileMode.Clamp)
    };
    private static SKPaint Sphere(SKColor col, float cx, float cy, float r) => new()
    {
        IsAntialias = true,
        Shader = SKShader.CreateRadialGradient(new SKPoint(cx - r * 0.3f, cy - r * 0.4f), r * 1.6f,
            new[] { Shade(col, 0.55f), col, Shade(col, -0.65f) }, new[] { 0f, 0.45f, 1f }, SKShaderTileMode.Clamp)
    };

    // ----- effects inside the liquid --------------------------------------------------------------
    public void Effect(LiquidEffect fx, float x, float y, float w, float h, SKColor col, float cx, int seed = 5)
    {
        if (h <= 4 || w <= 2) return;
        float t = Animate ? T : 1.3f;
        switch (fx)
        {
            case LiquidEffect.Vortex:
                using (var p = Line(new SKColor(255, 255, 255, 90), 1))
                    for (int i = 0; i < 7; i++)
                    {
                        float yy = y + (i * h / 7 + t * 16) % h, k = 0.35f + 0.65f * (1 - Math.Abs((yy - y) / h - 0.5f) * 2);
                        c.DrawOval(cx, yy, w * 0.42f * k, w * 0.07f, p);
                    }
                Bubbles(x, y, w, h, 5, seed, false);
                break;
            case LiquidEffect.Jelly:
                using (var p = Fill(Shade(col, 0.45f).WithAlpha(150)))
                    for (int i = 0; i < 3; i++)
                        c.DrawCircle(cx + MathF.Sin(t + i * 2) * w * 0.18f, y + h * (0.25f + 0.25f * i) + MathF.Sin(t * 1.5f + i) * 4, w * 0.12f, p);
                break;
            case LiquidEffect.Glitter: Bubbles(x, y, w, h, Math.Max(4, (int)(w * h / 260)), 11, true); break;
            case LiquidEffect.Fizz:
                using (var p = Fill(new SKColor(255, 255, 255, 215)))
                    for (int i = 0; i < 30; i++)
                    {
                        float yy = y + h - 4 - (t * (60 + Rnd(i) * 60) + Rnd(i + 4) * 300) % Math.Max(1, h - 4);
                        c.DrawCircle(x + 6 + Rnd(i + 9) * (w - 12), yy, 0.8f + Rnd(i) * 1.6f, p);
                    }
                break;
            case LiquidEffect.Snow: Bubbles(x, y, w, h, Math.Max(3, (int)(w * h / 420)), seed, false); break;
            default: Bubbles(x, y, w, h, Math.Max(3, (int)(w * h / 420)), seed, false); break;
        }
    }

    public void Bubbles(float x, float y, float w, float h, int n, int seed, bool glitter)
    {
        float t = Animate ? T : 1.3f;
        using var ring = Line(new SKColor(255, 255, 255, 140), 0.9f);
        using var dot = Fill(new SKColor(255, 255, 255, 128));
        for (int i = 0; i < n; i++)
        {
            float sp = 18 + Rnd(seed + i) * 26, ph = Rnd(seed + i * 3) * h;
            float by = y + h - (t * sp + ph) % h, bx = x + 4 + Rnd(seed + i * 7) * (w - 8) + MathF.Sin(t * 2 + i) * 2;
            if (glitter)
            {
                float tw = 0.4f + 0.6f * Math.Abs(MathF.Sin(t * 3 + i * 1.7f)), r = 1 + Rnd(seed + i * 5) * 1.8f;
                using var star = new SKPath();
                star.MoveTo(bx, by - r * 2); star.LineTo(bx + r * 0.5f, by - r * 0.5f); star.LineTo(bx + r * 2, by); star.LineTo(bx + r * 0.5f, by + r * 0.5f);
                star.LineTo(bx, by + r * 2); star.LineTo(bx - r * 0.5f, by + r * 0.5f); star.LineTo(bx - r * 2, by); star.LineTo(bx - r * 0.5f, by - r * 0.5f); star.Close();
                using var sp2 = Fill(new SKColor(255, 255, 255, (byte)(255 * tw)));
                c.DrawPath(star, sp2);
            }
            else
            {
                float r = 1.2f + Rnd(seed + i * 5) * 2.6f;
                c.DrawCircle(bx, by, r, ring);
                c.DrawCircle(bx - r * 0.3f, by - r * 0.3f, r * 0.3f, dot);
            }
        }
    }

    private void Surface(float x, float lvl, float w, SKColor col, LiquidEffect fx)
    {
        float t = Animate ? T : 1.3f;
        if (fx == LiquidEffect.Jelly)
        {
            using var p = new SKPath(); p.MoveTo(x, lvl + 6);
            for (int i = 0; i <= 12; i++) p.LineTo(x + w * i / 12, lvl + MathF.Sin(t * 3 + i * 0.9f) * 2.6f);
            p.LineTo(x + w, lvl + 8); p.LineTo(x, lvl + 8); p.Close();
            using var f = Fill(Shade(col, 0.5f)); c.DrawPath(p, f);
            return;
        }
        using var s = Fill(Shade(col, 0.6f).WithAlpha(230));
        c.DrawRect(x, lvl - 1, w, 3, s);
    }

    private void Highlight(float x, float y, float w, float h)
    {
        using var p = Fill(Shine); c.DrawRoundRect(x, y, w, h, w / 2, w / 2, p);
    }

    // ----- shapes ------------------------------------------------------------------------------------
    public void Cylinder(float cx, float top, float w, float h, float pct, SKColor col, LiquidEffect fx)
    {
        float t = Animate ? T : 1.3f;
        SmartState? st = null; SmartKind = SmartFx.Kind.None;
        if (Smart is { } sc && Animate && sc.S.SmartEffects)
        {
            st = SmartFx.Track(sc.Key, t, pct, sc.Temp, sc.Load, sc.S); SmartKind = SmartFx.Active(st, t, sc.S);
            pct *= SmartFx.BootFactor(sc.S, sc.Key.Length);
        }
        float rx = w / 2, ry = w * 0.13f, bot = top + h, lvl = bot - (h - ry) * pct, x = cx - rx, wob = MathF.Sin(t * 2.2f) * 1.2f;
        using (var glow = Fill(col.WithAlpha(40))) c.DrawOval(cx, bot + 6, rx * 1.05f, ry * 0.9f, glow);
        using var body = new SKPath();
        body.MoveTo(x, top); body.LineTo(x, bot); body.ArcTo(new SKRect(x, bot - ry, x + w, bot + ry), 180, -180, false); body.LineTo(x + w, top);
        using (var g = GlassBody(x, w)) c.DrawPath(body, g);
        using (var r = Line(Rim, 1.2f)) c.DrawPath(body, r);
        using var liquid = new SKPath();
        liquid.MoveTo(x + 2, lvl); liquid.LineTo(x + 2, bot - 1); liquid.ArcTo(new SKRect(x + 2, bot - ry, x + w - 2, bot + ry - 2), 180, -180, false); liquid.LineTo(x + w - 2, lvl); liquid.Close();
        using (var lq = LiquidH(col, x, w)) c.DrawPath(liquid, lq);
        c.Save(); c.ClipPath(liquid, antialias: true); Effect(fx, x, lvl, w, bot - lvl, col, cx); Realism(x + 2, x + w - 2, lvl, bot, col, t, (int)cx); c.Restore();
        using (var sf = Fill(Shade(col, 0.45f))) c.DrawOval(cx, lvl, rx - 2, Math.Max(1, ry - 1 + wob), sf);
        using (var sl = Line(Shade(col, 0.7f), 1)) c.DrawOval(cx, lvl, rx - 2, Math.Max(1, ry - 1 + wob), sl);
        if (Motion && Animate && pct > 0.03f) SurfaceWave(cx, x + 3, x + w - 3, lvl, Math.Max(1.5f, w * 0.03f), ry, col, t);
        if (st != null && Smart is { } sm && pct > 0.02f)
        {
            var geo = new SmartFx.Glass(new SKRect(x + 2, top + ry, x + w - 2, bot), lvl, new[] { (x + 3, x + w - 3) }, Math.Max(1, w / 50f), col);
            int seed = sm.Key.Length * 13;
            if (SmartKind is SmartFx.Kind.Pulse or SmartFx.Kind.Ink or SmartFx.Kind.Freeze or SmartFx.Kind.Boil) { c.Save(); c.ClipPath(liquid, antialias: true); SmartFx.Inside(c, geo, st, SmartKind, t, sm.Load, sm.Temp, sm.S, seed); c.Restore(); }
            SmartFx.Outside(c, geo, st, SmartKind, t, sm.S, seed);
            if (SmartFx.Booting(sm.S)) SmartFx.Pour(c, geo, t, sm.S, seed);
        }
        using (var tf = Fill(new SKColor(255, 255, 255, 12))) c.DrawOval(cx, top, rx, ry, tf);
        using (var tr = Line(new SKColor(255, 255, 255, 102), 1.2f)) c.DrawOval(cx, top, rx, ry, tr);
        Highlight(x + w * 0.12f, top + ry + 6, w * 0.06f, h - ry * 2 - 10);
    }

    /// <summary>Real liquid: darker with depth, moving caustic light on the floor of the glass, a meniscus pulled up at the
    /// walls and bubbles that pop at the surface. Call inside the liquid clip.</summary>
    private void Realism(float x0, float x1, float lvl, float bot, SKColor col, float t, int seed)
    {
        if (!Motion || !Animate || bot - lvl < 6) return;
        float w = x1 - x0, d = bot - lvl;
        using (var dp = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, lvl), new SKPoint(0, bot), new[] { new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 90) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(x0, lvl, w, d, dp);
        // caustics: a net of light arcs dancing in the lower part
        float cTop = bot - Math.Min(d, Math.Max(14, w * .55f));
        using (var cp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1, w / 60), StrokeCap = SKStrokeCap.Round, Color = Shade(col, .85f).WithAlpha(90), BlendMode = SKBlendMode.Screen })
            for (int q = 0; q < 14; q++)
            {
                float hx = Rnd(seed + q * 7), hy = Rnd(seed + q * 13), x = x0 + w * hx + w * .06f * MathF.Sin(t * 1.4f + q), y = cTop + (bot - cTop) * hy + 3 * MathF.Cos(t * 1.1f + q * 2);
                float rr = w * (.06f + .05f * MathF.Sin(t * 1.7f + q)), st = (t * 50 + q * 47) % 360;
                using var arc = new SKPath(); arc.AddArc(new SKRect(x - rr, y - rr * .6f, x + rr, y + rr * .6f), st, 120); c.DrawPath(arc, cp);
            }
        // meniscus: the surface climbs the glass at both walls
        using (var mp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, Color = new SKColor(255, 255, 255, 150) })
        {
            float mh = Math.Clamp(w * .06f, 2, 5);
            using var ml = new SKPath(); ml.MoveTo(x0 + 1, lvl - mh); ml.QuadTo(x0 + 1, lvl, x0 + mh * 2.2f, lvl); c.DrawPath(ml, mp);
            using var mr = new SKPath(); mr.MoveTo(x1 - 1, lvl - mh); mr.QuadTo(x1 - 1, lvl, x1 - mh * 2.2f, lvl); c.DrawPath(mr, mp);
        }
        // bubbles reaching the top burst into a small ring
        using (var bp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1 })
            for (int q = 0; q < 3; q++)
            {
                float ph = (t * .7f + Rnd(seed + q * 31)) % 1, bx = x0 + w * (.2f + .6f * Rnd(seed + q * 5 + (int)(t * .7f + Rnd(seed + q * 31)) * 3));
                if (ph > .5f) continue; float u = ph / .5f;
                bp.Color = new SKColor(255, 255, 255, (byte)(200 * (1 - u))); c.DrawOval(bx, lvl + 1, 1.5f + 5 * u, (1.5f + 5 * u) * .35f, bp);
            }
    }

    /// <summary>Hero motion: a sloshing wave crest on a liquid surface.</summary>
    private void SurfaceWave(float cx, float x0, float x1, float lvl, float amp, float depth, SKColor col, float t)
    {
        // living waves: calm at idle, higher and faster with the load, one big slosh when the value jumps
        float L = Smart is { } sm0 ? (float)Math.Clamp(sm0.Load, 0, 1) : .3f, sp = 1 + 1.3f * L, kick = 0;
        string wk = Smart?.Key ?? $"{cx:0}";
        if (waveState.TryGetValue(wk, out var ws)) { if (MathF.Abs(lvl - ws.Lvl) > 3 && t - ws.T0 > .8f) ws = (lvl, t, MathF.Sign(lvl - ws.Lvl)); else ws = (lvl, ws.T0, ws.Dir); }
        else ws = (lvl, -9, 0);
        waveState[wk] = ws; float since = t - ws.T0; if (since >= 0 && since < 2.4f) kick = MathF.Exp(-since * 2.1f) * MathF.Sin(since * 9) * ws.Dir;
        float slosh = MathF.Sin(t * 1.9f * sp) * (.6f + .8f * L) + 2.6f * kick, w = x1 - x0; amp *= (0.45f + 1.5f * L) * (0.8f + 0.4f * MathF.Abs(MathF.Sin(t * 1.9f)));
        using var path = new SKPath(); using var top = new SKPath();
        for (float xx = x0; xx <= x1 + 0.01f; xx += 1.5f)
        {
            float u = (xx - x0) / w * 30;
            float yy = lvl - amp * 0.4f + amp * (0.7f * MathF.Sin(u * 0.55f + t * 3.4f * sp) + 0.3f * MathF.Sin(u * 1.3f - t * 4.5f * sp)) + (xx - cx) / w * amp * 2.2f * slosh;
            if (xx == x0) { path.MoveTo(xx, yy); top.MoveTo(xx, yy); } else { path.LineTo(xx, yy); top.LineTo(xx, yy); }
        }
        path.LineTo(x1, lvl + depth * 0.5f); path.LineTo(x0, lvl + depth * 0.5f); path.Close();
        using (var sh = SKShader.CreateLinearGradient(new SKPoint(0, lvl - amp * 1.5f), new SKPoint(0, lvl + depth * 0.5f), new[] { Shade(col, 0.45f), Shade(col, 0.45f).WithAlpha(0) }, new[] { 0.55f, 1f }, SKShaderTileMode.Clamp))
        using (var fp = new SKPaint { IsAntialias = true, Shader = sh }) c.DrawPath(path, fp);
        using var hl = Line(new SKColor(255, 255, 255, 170), 1); c.DrawPath(top, hl);
        // a drop of light riding the crest
        float gu = (t * (.18f + .25f * L)) % 1, gx = x0 + w * gu, guu = gu * 30;
        float gy = lvl - amp * 0.4f + amp * (0.7f * MathF.Sin(guu * 0.55f + t * 3.4f * sp) + 0.3f * MathF.Sin(guu * 1.3f - t * 4.5f * sp)) + (gx - cx) / w * amp * 2.2f * slosh;
        using (var gl = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, (byte)(200 * MathF.Sin(gu * MathF.PI))), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.2f) }) c.DrawOval(gx, gy, 5, 1.8f, gl);
    }
    private static readonly Dictionary<string, (float Lvl, float T0, float Dir)> waveState = new();

    /// <summary>Smart effects (slosh, splash, aurora rim, pulse, ink, freeze, boil over) for the other glass shapes,
    /// the same way the cylinder has them. clip = the liquid area, for the effects inside the liquid.</summary>
    private void SmartShape(float x, float top, float w, float bot, float lvl, float pct, SKColor col, SKPath clip)
    {
        if (Smart is not { } sc || !Animate || !sc.S.SmartEffects || pct <= 0.02f) return;
        float t = T; var st = SmartFx.Track(sc.Key, t, pct, sc.Temp, sc.Load, sc.S); var kind = SmartFx.Active(st, t, sc.S);
        var geo = new SmartFx.Glass(new SKRect(x + 2, top, x + w - 2, bot), lvl, new[] { (x + 3, x + w - 3) }, Math.Max(1, w / 50f), col);
        int seed = sc.Key.Length * 13;
        if (kind is SmartFx.Kind.Pulse or SmartFx.Kind.Ink or SmartFx.Kind.Freeze or SmartFx.Kind.Boil) { c.Save(); c.ClipPath(clip, antialias: true); SmartFx.Inside(c, geo, st, kind, t, sc.Load, sc.Temp, sc.S, seed); c.Restore(); }
        SmartFx.Outside(c, geo, st, kind, t, sc.S, seed);
    }

    public void Capsule(float x, float y, float w, float h, float pct, SKColor col, LiquidEffect fx, int seed = 5)
    {
        float r = w / 2, lvl = y + h - (h - 6) * pct;
        var rr = new SKRoundRect(new SKRect(x, y, x + w, y + h), r, r);
        using (var g = GlassBody(x, w)) c.DrawRoundRect(rr, g);
        using (var l = Line(new SKColor(255, 255, 255, 77), 1.2f)) c.DrawRoundRect(rr, l);
        c.Save();
        c.ClipRoundRect(new SKRoundRect(new SKRect(x + 3, y + 3, x + w - 3, y + h - 3), r - 3, r - 3), antialias: true);
        using (var lq = LiquidH(col, x, w)) c.DrawRect(x, lvl, w, h, lq);
        Surface(x, lvl, w, col, fx);
        if (Motion && Animate && pct > 0.03f) SurfaceWave(x + r, x + 3, x + w - 3, lvl, Math.Max(1.5f, w * 0.035f), 8, col, T);
        Effect(fx, x + 3, lvl, w - 6, y + h - lvl, col, x + r, seed);
        Realism(x + 3, x + w - 3, lvl, y + h - 3, col, T, seed * 11 + (int)x);
        c.Restore();
        using (var cp = new SKPath()) { cp.AddRoundRect(new SKRoundRect(new SKRect(x + 3, y + 3, x + w - 3, y + h - 3), r - 3, r - 3)); SmartShape(x, y + r * .5f, w, y + h - 3, lvl, pct, col, cp); }
        Highlight(x + w * 0.18f, y + r * 0.6f, Math.Max(2, w * 0.09f), h - r * 1.2f);
    }

    public void TestTube(float x, float y, float w, float h, float pct, SKColor col, LiquidEffect fx, int seed = 5)
    {
        float r = w / 2, lvl = y + h - (h - 8) * pct;
        using var body = new SKPath();
        body.MoveTo(x, y); body.LineTo(x, y + h - r); body.ArcTo(new SKRect(x, y + h - 2 * r, x + w, y + h), 180, -180, false); body.LineTo(x + w, y);
        using (var g = GlassBody(x, w)) c.DrawPath(body, g);
        using (var l = Line(new SKColor(255, 255, 255, 82), 1.2f)) c.DrawPath(body, l);
        using (var lip = Fill(new SKColor(255, 255, 255, 46))) c.DrawRoundRect(x - 3, y - 3, w + 6, 5, 2.5f, 2.5f, lip);
        using var clip = new SKPath();
        clip.MoveTo(x + 2.5f, y); clip.LineTo(x + 2.5f, y + h - r); clip.ArcTo(new SKRect(x + 2.5f, y + h - 2 * r + 2.5f, x + w - 2.5f, y + h - 2.5f), 180, -180, false); clip.LineTo(x + w - 2.5f, y); clip.Close();
        c.Save(); c.ClipPath(clip, antialias: true);
        using (var lq = LiquidH(col, x, w)) c.DrawRect(x, lvl, w, h, lq);
        Surface(x, lvl, w, col, fx);
        if (Motion && Animate && pct > 0.03f) SurfaceWave(x + r, x + 2.5f, x + w - 2.5f, lvl, Math.Max(1.5f, w * 0.035f), 8, col, T);
        Effect(fx, x + 2, lvl, w - 4, y + h - lvl, col, x + r, seed);
        Realism(x + 2.5f, x + w - 2.5f, lvl, y + h - 2.5f, col, T, seed * 11 + (int)x);
        c.Restore();
        SmartShape(x, y + 4, w, y + h - 3, lvl, pct, col, clip);
        Highlight(x + w * 0.2f, y + 6, Math.Max(2, w * 0.09f), h - r - 10);
    }

    public void Lying(float x, float y, float w, float h, float pct, SKColor col, LiquidEffect fx)
    {
        float t = Animate ? T : 1.3f;
        float r = h / 2, fw = Math.Max(h, (w - 4) * Math.Clamp(pct, 0, 1));
        var rr = new SKRoundRect(new SKRect(x, y, x + w, y + h), r, r);
        using (var g = GlassBody(x, w)) c.DrawRoundRect(rr, g);
        using (var l = Line(new SKColor(255, 255, 255, 66), 1)) c.DrawRoundRect(rr, l);
        c.Save(); c.ClipRoundRect(new SKRoundRect(new SKRect(x + 2, y + 2, x + w - 2, y + h - 2), r - 2, r - 2), antialias: true);
        using (var lq = LiquidV(col, y, h)) c.DrawRect(x, y, fw + 2, h, lq);
        using (var e = Fill(Shade(col, 0.6f))) c.DrawRect(x + fw, y, 2.5f, h, e);
        if (fx == LiquidEffect.Glitter) Bubbles(x, y, fw, h, (int)(fw / 18), 21, true);
        else
        {
            using var ring = Line(new SKColor(255, 255, 255, 128), 0.8f);
            for (int i = 0; i < (int)(fw / 28); i++)
            {
                float bx = x + (Rnd(i + 40) * fw + t * 14 * (0.6f + Rnd(i))) % fw, by = y + h * 0.3f + Rnd(i + 9) * h * 0.45f;
                c.DrawCircle(bx, by, 1 + Rnd(i) * 1.6f, ring);
            }
        }
        c.Restore();
        using (var hl = Fill(new SKColor(255, 255, 255, 70))) c.DrawRoundRect(x + r, y + h * 0.18f, Math.Max(0, w - h), Math.Max(1.5f, h * 0.13f), 1, 1, hl);
    }

    /// <summary>The flat bar of the "Standard" lower part.</summary>
    public void Flat(float x, float y, float w, float h, float pct, SKColor col)
    {
        using (var bg = Fill(new SKColor(255, 255, 255, 16))) c.DrawRoundRect(x, y, w, h, h / 2, h / 2, bg);
        using (var fg = Fill(col)) c.DrawRoundRect(x, y, Math.Max(h, w * Math.Clamp(pct, 0, 1)), h, h / 2, h / 2, fg);
    }

    public void Bottle(float x, float y, float w, float h, float pct, SKColor col, int seed = 31)
    {
        float neck = w * 0.34f, nh = h * 0.16f, sh = h * 0.12f, by = y + nh + sh, bh = h - nh - sh;
        using var p = new SKPath();
        p.MoveTo(x + w / 2 - neck / 2, y); p.LineTo(x + w / 2 - neck / 2, y + nh); p.QuadTo(x, y + nh, x, by); p.LineTo(x, y + h - 8); p.QuadTo(x, y + h, x + 8, y + h);
        p.LineTo(x + w - 8, y + h); p.QuadTo(x + w, y + h, x + w, y + h - 8); p.LineTo(x + w, by); p.QuadTo(x + w, y + nh, x + w / 2 + neck / 2, y + nh); p.LineTo(x + w / 2 + neck / 2, y); p.Close();
        float lvl = y + h - bh * Math.Clamp(pct, 0, 1);
        using (var g = GlassBody(x, w)) c.DrawPath(p, g);
        c.Save(); c.ClipPath(p, antialias: true);
        using (var lq = LiquidH(col, x, w)) c.DrawRect(x, lvl, w, h, lq);
        using (var s = Fill(Shade(col, 0.6f))) c.DrawRect(x, lvl - 1, w, 2.5f, s);
        Bubbles(x, lvl, w, y + h - lvl, 6, seed, false);
        c.Restore();
        using (var l = Line(new SKColor(255, 255, 255, 77), 1.1f)) c.DrawPath(p, l);
        using (var cap = Fill(new SKColor(255, 255, 255, 56))) c.DrawRoundRect(x + w / 2 - neck / 2 - 2, y - 5, neck + 4, 7, 2, 2, cap);
        Highlight(x + w * 0.16f, by + 4, 3, bh - 16);
    }

    public void Pipe(float x, float y, float w, float h, float pct, SKColor col, float speed)
    {
        float t = Animate ? T : 1.3f;
        float r = h / 2;
        var rr = new SKRoundRect(new SKRect(x, y, x + w, y + h), r, r);
        using (var g = GlassBody(x, w)) c.DrawRoundRect(rr, g);
        using (var l = Line(new SKColor(255, 255, 255, 66), 1)) c.DrawRoundRect(rr, l);
        c.Save(); c.ClipRoundRect(new SKRoundRect(new SKRect(x + 2, y + 2, x + w - 2, y + h - 2), r - 2, r - 2), antialias: true);
        float fill = Math.Max(0.25f, Math.Clamp(pct, 0, 1));
        using (var lq = LiquidV(col, y, h)) c.DrawRect(x, y + h * (1 - fill), w, h, lq);
        // The flow is calm and steady; the traffic shows in how full the pipe is, not in its pace.
        float off = (t * speed * .6f) % 26;
        using (var a = Line(new SKColor(255, 255, 255, 115), 1.5f))
            for (int i = -1; i < w / 26 + 1; i++)
            {
                float px = x + i * 26 + off;
                using var ch = new SKPath(); ch.MoveTo(px, y + h * 0.35f); ch.LineTo(px + 6, y + h * 0.5f); ch.LineTo(px, y + h * 0.65f);
                c.DrawPath(ch, a);
            }
        c.Restore();
        using (var hl = Fill(new SKColor(255, 255, 255, 77))) c.DrawRoundRect(x + r, y + h * 0.16f, Math.Max(0, w - h), Math.Max(1.5f, h * 0.12f), 1, 1, hl);
    }

    /// <summary>A glass outline (any path) filled to pct between top and bottom.</summary>
    public void Vessel(SKPath path, float x, float top, float w, float bot, float pct, SKColor col, LiquidEffect fx, bool effect = true)
    {
        float t = Animate ? T : 1.3f;
        float lvl = bot - (bot - top) * Math.Clamp(pct, 0, 1);
        using (var g = GlassBody(x, w)) c.DrawPath(path, g);
        c.Save(); c.ClipPath(path, antialias: true);
        float vL = Smart is { } vs ? (float)Math.Clamp(vs.Load, 0, 1) : .3f, va = Motion ? 1.8f * (.45f + 1.6f * vL) : 1.8f, vsp = Motion ? 1 + 1.2f * vL : 1;
        using var wave = new SKPath(); wave.MoveTo(x - 2, bot + 4);
        for (int i = 0; i <= 14; i++) wave.LineTo(x + w * i / 14, lvl + MathF.Sin(t * 2.4f * vsp + i * 0.9f) * va);
        wave.LineTo(x + w + 2, bot + 4); wave.Close();
        using (var lq = LiquidH(col, x, w)) c.DrawPath(wave, lq);
        using var edge = new SKPath();
        for (int i = 0; i <= 14; i++) { float px = x + w * i / 14, py = lvl + MathF.Sin(t * 2.4f * vsp + i * 0.9f) * va; if (i == 0) edge.MoveTo(px, py); else edge.LineTo(px, py); }
        using (var el = Line(Shade(col, 0.65f), 2.5f)) c.DrawPath(edge, el);
        if (effect) Effect(fx, x, lvl, w, bot - lvl, col, x + w / 2);
        Realism(x, x + w, lvl, bot, col, t, (int)x);
        c.Restore();
        SmartShape(x, top, w, bot, lvl, pct, col, path);
        using (var l = Line(new SKColor(255, 255, 255, 87), 1.3f)) c.DrawPath(path, l);
    }

    public void Panel(float x, float y, float w, float h, SKColor edge, float opacity)
    {
        var rr = new SKRoundRect(new SKRect(x, y, x + w, y + h), 16, 16);
        using (var f = Fill(new SKColor(255, 255, 255, (byte)(9 * opacity + 2)))) c.DrawRoundRect(rr, f);
        using (var s = Line(new SKColor(255, 255, 255, 20), 1)) c.DrawRoundRect(rr, s);
        using (var e = Line(edge.WithAlpha(140), 1.2f) ) { e.StrokeCap = SKStrokeCap.Butt; c.DrawLine(x + 16, y + 0.5f, x + w - 16, y + 0.5f, e); }
    }

    public void Dot(float x, float y, double? celsius) { using var p = Fill(Palette.Status(celsius)); c.DrawCircle(x, y, 4, p); }

    public SKCanvas Canvas => c;
    public static SKPaint FillPaint(SKColor col) => Fill(col);
    public static SKPaint LinePaint(SKColor col, float w) => Line(col, w);
    public static SKPaint SpherePaint(SKColor col, float cx, float cy, float r) => Sphere(col, cx, cy, r);
    public static SKPaint LiquidHPaint(SKColor col, float x, float w) => LiquidH(col, x, w);
    public static SKPaint LiquidVPaint(SKColor col, float y, float h) => LiquidV(col, y, h);
    public static SKPaint GlassPaint(float x, float w) => GlassBody(x, w);
}
