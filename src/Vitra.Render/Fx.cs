using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Live liquid effects drawn over the hero: sloshing when a value jumps, steam when hot, frost when
/// cool and sparks at full load. Keeps a little state between
/// frames (the moving liquid level); with a still picture (no animation, or the same time again) it shows
/// the value as it is.</summary>
public static class Fx
{
    private sealed class Spring { public double Pos, Vel; public float T; }
    private static readonly Dictionary<string, Spring> springs = new();
    private static readonly object gate = new();

    /// <summary>The liquid level as shown: follows the value like real water, overshooting and swinging back
    /// when it jumps. Returns the level and how fast it moves (for tilting the surface).</summary>
    public static (double Fill, double Vel) Level(string key, double fill, float t, bool on) => Level(key, fill, t, on, 90, 4.2);

    /// <summary>The same with its own spring: stiffness and damping per second (a damped spring on delta time).</summary>
    public static (double Fill, double Vel) Level(string key, double fill, float t, bool on, double stiffness, double damping)
    {
        lock (gate)
        {
            if (!springs.TryGetValue(key, out var sp)) springs[key] = sp = new Spring { Pos = fill, T = t };
            float dt = t - sp.T; sp.T = t;
            if (!on || dt <= 0 || dt > 1) { sp.Pos = fill; sp.Vel = 0; return (fill, 0); }
            int n = (int)Math.Ceiling(dt / .008f); double h = dt / n;
            for (int i = 0; i < n; i++) { double a = stiffness * (fill - sp.Pos) - damping * sp.Vel; sp.Vel += a * h; sp.Pos += sp.Vel * h; }
            return (Math.Clamp(sp.Pos, 0, 1.04), sp.Vel);
        }
    }

    /// <summary>Colour by temperature: cold blue, green, orange, hot red.</summary>
    /// <summary>Colour by temperature when "Colour by temperature" is on; otherwise the side's own colour
    /// (CPU warm orange, GPU blue), so nothing changes colour with the temperature when it is switched off.</summary>
    public static SKColor HeatColour(double? celsius, VitraSettings? s, int side) =>
        s?.TempGradient != false ? TempColour(celsius) : side == 0 ? new SKColor(0xFF, 0x7A, 0x3D) : new SKColor(0x3D, 0x8B, 0xFF);

    public static SKColor TempColour(double? celsius)
    {
        if (celsius is not double c || !double.IsFinite(c)) return new SKColor(0x6F, 0x7D, 0x8B);
        (double T, SKColor C)[] stops = { (30, new SKColor(0x3D, 0x8B, 0xFF)), (50, new SKColor(0x2F, 0xE3, 0x9B)), (68, new SKColor(0xFF, 0xB1, 0x3D)), (85, new SKColor(0xFF, 0x2E, 0x2E)) };
        if (c <= stops[0].T) return stops[0].C;
        for (int i = 1; i < stops.Length; i++) if (c <= stops[i].T) return Palette.Mix(stops[i - 1].C, stops[i].C, (c - stops[i - 1].T) / (stops[i].T - stops[i - 1].T));
        return stops[^1].C;
    }

    /// <summary>Steam, frost and sparks for one liquid. rect = the glass, surface = y of the liquid top.</summary>
    public static void Liquid(SKCanvas c, SKRect rect, float surface, double? temp, double load, float t, VitraSettings s, int seed, bool frost = true, bool steam = true)
    {
        if (!s.Animation) t = 1.3f;
        if (frost && s.FxFrost && temp is double tc && tc < 35) Frost(c, rect, Math.Clamp((35 - tc) / 13, 0, 1), t, seed, oval: rect.Width / Math.Max(1, rect.Height) is > .75f and < 1.33f);
        if (steam && s.FxSteam && temp is double th && th > 72) Steam(c, rect, surface, Math.Clamp((th - 72) / 18, 0, 1), t, seed);
        if (s.FxSparks && load >= .88) Sparks(c, rect, surface, Math.Clamp((load - .88) / .12, 0, 1) * .8 + .2, t, seed);
    }

    public static void Steam(SKCanvas c, SKRect r, float surface, double k, float t, int seed)
    {
        using var p = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(3, Math.Min(r.Width, 90) * .07f)) };
        int n = 14; float rw = Math.Min(r.Width, 90), rise = Math.Clamp(r.Height * .9f, 60, 150);
        for (int i = 0; i < n; i++)
        {
            float u = (t * (.22f + Glass.Rnd(i + seed) * .12f) + Glass.Rnd(i * 3 + seed)) % 1f;
            float x = r.MidX + (Glass.Rnd(i * 7 + seed) - .5f) * rw * .6f + MathF.Sin(t * 1.3f + i * 2.1f) * rw * .12f * u;
            float y = surface - 4 - u * rise, rad = rw * (.12f + .32f * u);
            // fades out just above the glass, so it never covers the CPU / GPU heading
            float keep = Math.Clamp((y - (r.Top - 8)) / 26f, 0, 1);
            p.Color = new SKColor(235, 242, 250, (byte)(150 * k * MathF.Sin(MathF.PI * u) * keep));
            c.DrawOval(x, y, rad, rad * .8f, p);
        }
        // heat shimmer: a faint warm haze over the surface
        using var haze = new SKPaint { MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(4, rw * .12f)), Shader = SKShader.CreateLinearGradient(new SKPoint(0, surface), new SKPoint(0, surface - rise * .7f), new[] { new SKColor(255, 140, 80, (byte)(60 * k)), SKColors.Transparent }, SKShaderTileMode.Clamp) };
        c.DrawRect(r.MidX - rw * .4f, surface - rise * .7f, rw * .8f, rise * .7f, haze);
    }

    /// <summary>Fine steam for the photographed glasses: thin veils that curl up from the surface and thin out below the
    /// top of the glass. The caller clips it to the inside of the glass.</summary>
    public static void Wisps(SKCanvas c, SKRect r, float surface, double? temp, float t, VitraSettings s, int seed)
    {
        if (!s.FxSteam || temp is not double th || th <= 72) return;
        if (!s.Animation) t = 1.3f;
        float room = surface - r.Top, k = (float)Math.Clamp((th - 72) / 18, 0, 1);
        if (room < 8) return;
        int n = Math.Clamp((int)(r.Width / 16), 4, 14);
        using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Clamp(r.Width * .014f, 1.4f, 3.4f)) };
        for (int i = 0; i < n; i++)
        {
            float a = Glass.Rnd(i * 7 + seed), b = Glass.Rnd(i * 3 + seed), life = (t * (.10f + .07f * b) + b * 3.7f) % 1f;
            float x0 = r.Left + r.Width * (.08f + .84f * (i + a * .8f) / n), foot = surface - 2 - room * life * .45f, len = room * (.38f + .3f * a);
            using var path = new SKPath();
            for (int j = 0; j <= 10; j++)
            {
                float u = j / 10f, x = x0 + MathF.Sin(u * 4.2f + i * 1.9f - t * .9f) * r.Width * .035f * (.3f + u), y = foot - len * u;
                if (j == 0) path.MoveTo(x, y); else path.LineTo(x, y);
            }
            byte alpha = (byte)(74 * k * MathF.Sin(MathF.PI * life));
            p.StrokeWidth = Math.Clamp(r.Width * (.018f + .02f * b), 1.6f, 6);
            p.Shader = SKShader.CreateLinearGradient(new(0, foot), new(0, foot - len), new[] { new SKColor(236, 242, 248, 0), new SKColor(236, 242, 248, alpha), new SKColor(236, 242, 248, 0) }, new[] { 0f, .35f, 1f }, SKShaderTileMode.Clamp);
            c.DrawPath(path, p);
            p.Shader.Dispose(); p.Shader = null;
        }
    }

    public static void Frost(SKCanvas c, SKRect r, double k, float t, int seed, bool oval = false)
    {
        c.Save(); if (oval) { using var op = new SKPath(); op.AddOval(r); c.ClipPath(op, antialias: true); } else c.ClipRoundRect(new SKRoundRect(r, Math.Min(r.Width, r.Height) * .22f), antialias: true);
        float e = Math.Min(r.Width, r.Height) * .35f;
        using var edge = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Screen };
        foreach (var (a, b) in new[] { (new SKPoint(r.Left, 0), new SKPoint(r.Left + e, 0)), (new SKPoint(r.Right, 0), new SKPoint(r.Right - e, 0)), (new SKPoint(0, r.Top), new SKPoint(0, r.Top + e)), (new SKPoint(0, r.Bottom), new SKPoint(0, r.Bottom - e)) })
        {
            edge.Shader = SKShader.CreateLinearGradient(a, b, new[] { new SKColor(210, 235, 255, (byte)(190 * k)), SKColors.Transparent }, SKShaderTileMode.Clamp);
            c.DrawRect(r, edge);
        }
        // ice crystals growing in from the edges
        using var ice = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(235, 248, 255, (byte)(150 * k)), StrokeCap = SKStrokeCap.Round };
        for (int i = 0; i < 26; i++)
        {
            int side = i % 4; float f = Glass.Rnd(i * 5 + seed), len = e * (.35f + .6f * Glass.Rnd(i * 9 + seed)) * (float)k;
            var p0 = side switch { 0 => new SKPoint(r.Left, r.Top + f * r.Height), 1 => new SKPoint(r.Right, r.Top + f * r.Height), 2 => new SKPoint(r.Left + f * r.Width, r.Top), _ => new SKPoint(r.Left + f * r.Width, r.Bottom) };
            var dir = side switch { 0 => new SKPoint(1, 0), 1 => new SKPoint(-1, 0), 2 => new SKPoint(0, 1), _ => new SKPoint(0, -1) };
            float ang = (Glass.Rnd(i * 13 + seed) - .5f) * 1.1f, cs = MathF.Cos(ang), sn = MathF.Sin(ang);
            var d = new SKPoint(dir.X * cs - dir.Y * sn, dir.X * sn + dir.Y * cs);
            var p1 = new SKPoint(p0.X + d.X * len, p0.Y + d.Y * len); c.DrawLine(p0, p1, ice);
            for (int j = 1; j <= 3; j++) { var m = new SKPoint(p0.X + d.X * len * j / 4, p0.Y + d.Y * len * j / 4); float bl = len * .22f; c.DrawLine(m, new SKPoint(m.X + (d.X * .5f - d.Y * .87f) * bl, m.Y + (d.Y * .5f + d.X * .87f) * bl), ice); c.DrawLine(m, new SKPoint(m.X + (d.X * .5f + d.Y * .87f) * bl, m.Y + (d.Y * .5f - d.X * .87f) * bl), ice); }
        }
        // condensation drops, some slowly running down
        using var drop = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, (byte)(120 * k)) };
        using var shine = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, (byte)(170 * k)) };
        for (int i = 0; i < 22; i++)
        {
            float x = r.Left + 3 + Glass.Rnd(i * 17 + seed) * (r.Width - 6), y0 = r.Top + Glass.Rnd(i * 19 + seed) * r.Height;
            float run = i % 4 == 0 ? (t * (6 + 8 * Glass.Rnd(i)) + Glass.Rnd(i * 3) * r.Height) % r.Height : 0;
            float y = r.Top + (y0 - r.Top + run) % r.Height, rad = 1.2f + 2f * Glass.Rnd(i * 23 + seed);
            c.DrawOval(x, y, rad, rad * 1.25f, drop); c.DrawCircle(x - rad * .35f, y - rad * .4f, rad * .35f, shine);
        }
        c.Restore();
    }

    public static void Sparks(SKCanvas c, SKRect r, float surface, double k, float t, int seed)
    {
        using var glow = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(new SKPoint(r.MidX, r.Bottom), r.Width * .9f, new[] { new SKColor(255, 120, 40, (byte)(150 * k * (.75f + .25f * MathF.Sin(t * 9 + seed)))), SKColors.Transparent }, SKShaderTileMode.Clamp) };
        // the same glow as an ellipse that fades out to its own edge (a round gradient in an oval left a hard rim)
        c.Save(); c.Scale(1, .35f / .9f, r.MidX, r.Bottom); c.DrawCircle(r.MidX, r.Bottom, r.Width * .9f, glow); c.Restore();
        SparkParticles(c, r, surface, k, t, seed);
    }

    internal static void SparkParticles(SKCanvas c, SKRect r, float surface, double k, float t, int seed)
    {
        using var sp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, StrokeCap = SKStrokeCap.Round };
        int n = (int)(18 + 30 * k);
        for (int i = 0; i < n; i++)
        {
            float life = .55f + .5f * Glass.Rnd(i * 3 + seed), u = (t / life + Glass.Rnd(i * 7 + seed)) % 1f;
            float ang = -MathF.PI / 2 + (Glass.Rnd(i * 11 + seed) - .5f) * 1.6f, speed = r.Height * (.55f + .5f * Glass.Rnd(i * 13 + seed));
            float x0 = r.Left + r.Width * (.2f + .6f * Glass.Rnd(i * 5 + seed)), y0 = Math.Min(surface, r.Bottom - 4);
            float x = x0 + MathF.Cos(ang) * speed * u, y = y0 + MathF.Sin(ang) * speed * u + 60 * u * u;
            float vx = MathF.Cos(ang) * speed, vy = MathF.Sin(ang) * speed + 120 * u, len = .05f;
            byte a = (byte)(255 * (1 - u) * k);
            sp.Color = new SKColor(255, (byte)(200 - 110 * u), (byte)(80 - 60 * u), a); sp.StrokeWidth = 2.6f * (1 - u * .6f);
            c.DrawLine(x, y, x - vx * len, y - vy * len, sp);
        }
    }

    // ---------------------------------------------------------------- effects for designs without liquid
    public static double HotK(double? t, VitraSettings s) => s.FxSteam && t is double v && double.IsFinite(v) ? Math.Clamp((v - 72) / 18, 0, 1) : 0;
    public static double ColdK(double? t, VitraSettings s) => s.FxFrost && t is double v && double.IsFinite(v) ? Math.Clamp((35 - v) / 13, 0, 1) : 0;
    public static double LoadK(double load, VitraSettings s) => s.FxSparks && load >= .88 ? Math.Clamp((load - .88) / .12, 0, 1) * .8 + .2 : 0;

    /// <summary>Red heat glowing from inside, pulsing slowly.</summary>
    public static void HeatGlow(SKCanvas c, SKRect r, double k, float t, int seed)
    {
        if (k <= 0) return;
        float pulse = .8f + .2f * MathF.Sin(t * 2.4f + seed);
        using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(new SKPoint(r.MidX, r.MidY), Math.Max(r.Width, r.Height) * .62f, new[] { new SKColor(255, 60, 30, (byte)(120 * k * pulse)), new SKColor(255, 30, 20, (byte)(40 * k * pulse)), SKColors.Transparent }, new[] { 0f, .55f, 1f }, SKShaderTileMode.Clamp) };
        c.DrawOval(r.MidX, r.MidY, r.Width * .62f, r.Height * .62f, p);
    }

    /// <summary>Hot air shimmering above something.</summary>
    public static void Haze(SKCanvas c, SKRect r, double k, float t, int seed)
    {
        if (k <= 0) return;
        using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.5f) };
        float h = Math.Clamp(r.Height * .6f, 30, 110);
        for (int i = 0; i < 6; i++)
        {
            float x0 = r.Left + r.Width * (.2f + .6f * Glass.Rnd(i * 5 + seed)), u = (t * .5f + Glass.Rnd(i * 3 + seed)) % 1f;
            using var path = new SKPath(); float y0 = r.Top - u * h * .4f; path.MoveTo(x0, y0);
            for (int j = 1; j <= 8; j++) { float y = y0 - j * h / 8; path.LineTo(x0 + MathF.Sin(t * 5 + j * 1.3f + i) * 4, y); }
            p.Color = new SKColor(255, 200, 170, (byte)(70 * k * MathF.Sin(MathF.PI * u))); c.DrawPath(path, p);
        }
    }

    /// <summary>Star-shaped glints that flash up here and there.</summary>
    public static void Glints(SKCanvas c, SKRect r, double k, float t, int seed, SKColor col, int n = 9)
    {
        if (k <= 0) return;
        using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, StrokeCap = SKStrokeCap.Round };
        for (int i = 0; i < n; i++)
        {
            float period = 1.1f + Glass.Rnd(i * 7 + seed), u = ((t + Glass.Rnd(i * 3 + seed) * period) % period) / period;
            float a = MathF.Max(0, MathF.Sin(MathF.PI * u * 2.2f)); if (u > .45f) a = 0;
            float x = r.Left + r.Width * Glass.Rnd(i * 11 + seed + (int)(t / period) * 13), y = r.Top + r.Height * Glass.Rnd(i * 17 + seed + (int)(t / period) * 7);
            float len = (5 + 7 * Glass.Rnd(i * 19 + seed)) * a;
            p.Color = col.WithAlpha((byte)(255 * a * k)); p.StrokeWidth = 1.6f;
            c.DrawLine(x - len, y, x + len, y, p); c.DrawLine(x, y - len, x, y + len, p);
            p.StrokeWidth = 1; c.DrawLine(x - len * .45f, y - len * .45f, x + len * .45f, y + len * .45f, p); c.DrawLine(x - len * .45f, y + len * .45f, x + len * .45f, y - len * .45f, p);
            using var dot = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Color = SKColors.White.WithAlpha((byte)(230 * a * k)) }; c.DrawCircle(x, y, 1.8f * a, dot);
        }
    }

    /// <summary>Rings that run outwards from a centre on every beat.</summary>
    public static void Shock(SKCanvas c, SKPoint center, float r, double k, float t, float speed, SKColor col)
    {
        if (k <= 0) return;
        using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, BlendMode = SKBlendMode.Plus };
        for (int i = 0; i < 3; i++)
        {
            float u = (t * speed / 6.28f + i / 3f) % 1f;
            p.StrokeWidth = 3 * (1 - u) + 1; p.Color = col.WithAlpha((byte)(200 * k * (1 - u)));
            c.DrawCircle(center, r * (1 + u * 1.1f), p);
        }
    }

    /// <summary>Water dripping off the bottom (a melting iceberg).</summary>
    public static void Drips(SKCanvas c, SKRect r, double k, float t, int seed)
    {
        if (k <= 0) return;
        using var p = new SKPaint { IsAntialias = true };
        int n = (int)(4 + 6 * k);
        for (int i = 0; i < n; i++)
        {
            float x = r.Left + r.Width * (.15f + .7f * Glass.Rnd(i * 5 + seed)), period = .9f + Glass.Rnd(i * 3 + seed) * .8f, u = ((t + Glass.Rnd(i * 9 + seed) * period) % period) / period;
            float grow = Math.Min(1, u * 2.5f), fall = Math.Max(0, u - .4f) / .6f, y = r.Bottom - 6 + fall * fall * 70, rad = 2.2f + 1.5f * grow;
            p.Color = new SKColor(190, 230, 255, (byte)(220 * k * (1 - fall * .7f)));
            c.DrawOval(x, y, rad * .8f, rad * (1 + fall * .6f), p);
        }
    }

    /// <summary>Blinking red warning light.</summary>
    public static void Blink(SKCanvas c, SKPoint at, float rad, double k, float t)
    {
        if (k <= 0) return;
        float on = MathF.Sin(t * 9) > 0 ? 1 : .15f;
        using var g = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(at, rad * 3, new[] { new SKColor(255, 40, 30, (byte)(220 * k * on)), SKColors.Transparent }, SKShaderTileMode.Clamp) };
        c.DrawCircle(at, rad * 3, g);
        using var d = new SKPaint { IsAntialias = true, Color = new SKColor(255, (byte)(60 + 140 * on), (byte)(50 + 100 * on), (byte)(255 * k)) }; c.DrawCircle(at, rad, d);
    }

    /// <summary>Yellow-black warning stripes, blinking.</summary>
    public static void Stripes(SKCanvas c, SKRect r, double k, float t)
    {
        if (k <= 0) return;
        float on = .55f + .45f * MathF.Sin(t * 7);
        c.Save(); c.ClipRect(r);
        using var p = new SKPaint { IsAntialias = true, Color = new SKColor(255, 196, 40, (byte)(120 * k * on)) };
        float step = 14; for (float x = r.Left - r.Height; x < r.Right; x += step * 2) { using var path = new SKPath(); path.MoveTo(x, r.Bottom); path.LineTo(x + step, r.Bottom); path.LineTo(x + step + r.Height, r.Top); path.LineTo(x + r.Height, r.Top); path.Close(); c.DrawPath(path, p); }
        c.Restore();
    }

    /// <summary>Flashing lightning bolt (charging).</summary>
    public static void Bolt(SKCanvas c, SKRect r, double k, float t)
    {
        if (k <= 0) return;
        float a = .55f + .45f * MathF.Abs(MathF.Sin(t * 5));
        float w = Math.Min(r.Width * .5f, 26), h = w * 1.6f, x = r.MidX, y = r.MidY;
        using var path = new SKPath(); path.MoveTo(x + w * .15f, y - h / 2); path.LineTo(x - w * .45f, y + h * .06f); path.LineTo(x - w * .02f, y + h * .06f); path.LineTo(x - w * .2f, y + h / 2); path.LineTo(x + w * .45f, y - h * .1f); path.LineTo(x + w * .02f, y - h * .1f); path.Close();
        using var g = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Color = new SKColor(255, 230, 80, (byte)(160 * k * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }; c.DrawPath(path, g);
        using var f = new SKPaint { IsAntialias = true, Color = new SKColor(255, 245, 170, (byte)(255 * k * a)) }; c.DrawPath(path, f);
    }

    /// <summary>Small sparks crackling around a circle (plasma at full load).</summary>
    public static void Crackle(SKCanvas c, SKPoint center, float rad, double k, float t, int seed, SKColor col)
    {
        if (k <= 0) return;
        using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, StrokeCap = SKStrokeCap.Round, StrokeWidth = 1.6f };
        int frame = (int)(t * 18);
        for (int i = 0; i < 7; i++)
        {
            if (Glass.Rnd(frame * 31 + i * 7 + seed) > .55f + .35f * k) continue;
            float a = Glass.Rnd(frame * 13 + i * 3 + seed) * 6.283f, x = center.X + MathF.Cos(a) * rad, y = center.Y + MathF.Sin(a) * rad;
            using var path = new SKPath(); path.MoveTo(x, y);
            for (int j = 1; j <= 3; j++) { float rr = rad + j * 5, aa = a + (Glass.Rnd(frame * 7 + i * 11 + j) - .5f) * .3f; path.LineTo(center.X + MathF.Cos(aa) * rr, center.Y + MathF.Sin(aa) * rr); }
            p.Color = Palette.Mix(col, SKColors.White, .5).WithAlpha((byte)(230 * k)); c.DrawPath(path, p);
        }
    }

    // ---------------------------------------------------------------- which effects fit which design
    private static readonly HashSet<string> liquidShapes = new() { "cylinder", "capsule", "testtube", "bubblecolumn", "rainbow", "bubbler", "swanneck", "fizz", "hydrometer", "reservoir", "rotameter", "pumphead", "gpublock", "distro" };
    private static readonly HashSet<string> hardware = new() { "rig", "nvme", "fanhero", "chipdome" };
    /// <summary>True when the design shows a liquid that can slosh, steam, frost and spark.</summary>
    public static bool HasLiquid(Design d) => d.Is3D() ? Baked.HasLiquid(d.Hero) : d.IsLumen() || d.IsGlassTech() ? LumenArt.Liquids.Contains(d.Hero) : liquidShapes.Contains(d.Hero);

    /// <summary>Effects for the classic shapes without liquid: heat glow and shimmer, ice glints, sparkle
    /// (sparks for hardware), a melting iceberg.</summary>
    public static void Aura(SKCanvas c, string shape, SKRect r, double? temp, double load, float t, VitraSettings s, int seed)
    {
        if (!s.Animation) t = 1.3f;
        double h = HotK(temp, s), co = ColdK(temp, s), l = LoadK(load, s);
        if (shape == "iceberg") Drips(c, r, h, t, seed); else { HeatGlow(c, r, h, t, seed); Haze(c, r, h, t, seed); }
        Glints(c, r, co, t, seed * 3, new SKColor(170, 220, 255));
        if (hardware.Contains(shape)) Sparks(c, r, r.Bottom - r.Height * .2f, l, t, seed); else Glints(c, r, l, t, seed * 5 + 1, new SKColor(255, 230, 160), 12);
    }
}
