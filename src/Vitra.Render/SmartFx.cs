using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>What one glass of liquid has been doing lately: smoothed values and when something happened.</summary>
public sealed class SmartState
{
    internal float LastT = float.NaN;
    internal double FillSlow = double.NaN, LoadSlow = double.NaN, TempSlow = double.NaN;
    internal float JumpT = -99, PulseT = -99, InkT = -99; internal bool InkHot;
    internal float Freeze, Boil; // 0..1, grow while cold / over the alarm limit, melt away after
    /// <summary>Bubble clock: runs faster under load, without jumps when the load changes.</summary>
    public float Phase;
}

/// <summary>Smart effects: short effects on events in each glass of liquid – slosh on a jump, a light pulse on a
/// load spike, ink when the temperature changes a lot, freezing when cold, boiling over at the alarm limit –
/// plus quiet ones that follow the values (caustic light, bubbles by load, boot fill, download drops).
/// One event per glass at a time: boil-over, then freeze, then pulse, then slosh, then ink (a big jump first sloshes, then the ink spreads).</summary>
public static class SmartFx
{
    private static readonly Dictionary<string, SmartState> states = new();
    /// <summary>Seconds since Sentinel started (set by the app); the glasses fill up in the first seconds. Null: no boot fill.</summary>
    public static Func<float>? BootClock;
    public const float BootLen = 2.8f;

    public enum Kind { None, Slosh, Pulse, Ink, Freeze, Boil }

    private static float Clamp01(float v) => Math.Clamp(v, 0, 1);
    private static float Out(float x) => x <= 0 ? 0 : x >= 1 ? 1 : 1 - MathF.Pow(1 - x, 3);
    private static float H(int i) { uint x = (uint)i * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u; x = (x >> 22) ^ x; return (x & 0xFFFFFF) / (float)0x1000000; }

    /// <summary>Boot fill factor (0 → 1) for the level of every glass right after start, 1 when off or done.</summary>
    public static float BootFactor(VitraSettings s, int seed = 0)
    {
        if (BootClock is not { } clock || !s.Animation || !s.SmartEffects || !s.SmartBootFill) return 1;
        float k = (clock() - .25f - (seed % 3) * .12f) / BootLen; return k >= 1 ? 1 : Out(Clamp01(k));
    }
    public static bool Booting(VitraSettings s) => BootClock is { } clock && s.Animation && s.SmartEffects && s.SmartBootFill && clock() < BootLen + .7f;

    /// <summary>Updates the glass's state with this frame's values and returns it.</summary>
    public static SmartState Track(string key, float t, double fill, double? temp, double load, VitraSettings s)
    {
        if (!states.TryGetValue(key, out var st)) states[key] = st = new SmartState();
        if (float.IsNaN(st.LastT) || t < st.LastT || t - st.LastT > 5) { st.LastT = t; st.FillSlow = fill; st.LoadSlow = load; st.TempSlow = temp ?? double.NaN; st.Phase = t; }
        float dt = Math.Clamp(t - st.LastT, 0, .5f); st.LastT = t;
        double a1 = 1 - Math.Exp(-dt / 1.2), a2 = 1 - Math.Exp(-dt / 2.5);
        if (Math.Abs(fill - st.FillSlow) > .07 && t - st.JumpT > 2) st.JumpT = t;
        if (load - st.LoadSlow > .3 && t - st.PulseT > 1.5) st.PulseT = t;
        if (temp is double tc)
        {
            if (double.IsNaN(st.TempSlow)) st.TempSlow = tc;
            if (Math.Abs(tc - st.TempSlow) >= 5 && t - st.InkT > 4) { st.InkT = t; st.InkHot = tc > st.TempSlow; }
            st.TempSlow += (tc - st.TempSlow) * a2;
            st.Freeze = Clamp01(st.Freeze + (tc < 32 ? dt / 4f : -dt / 2f));
            st.Boil = Clamp01(st.Boil + (tc >= s.AlarmTemp ? dt / 1.5f : -dt / 1.2f));
        }
        else { st.Freeze = Clamp01(st.Freeze - dt / 2f); st.Boil = Clamp01(st.Boil - dt / 1.2f); }
        st.FillSlow += (fill - st.FillSlow) * a1; st.LoadSlow += (load - st.LoadSlow) * a1;
        st.Phase += dt * (float)(.5 + 1.4 * Math.Clamp(load, 0, 1));
        return st;
    }

    public static Kind Active(SmartState st, float t, VitraSettings s)
    {
        if (!s.SmartEffects || !s.Animation) return Kind.None;
        if (s.SmartBoilOver && st.Boil > .01f) return Kind.Boil;
        if (s.SmartFreeze && st.Freeze > .01f) return Kind.Freeze;
        if (s.SmartPulse && t - st.PulseT < .8f) return Kind.Pulse;
        if (s.SmartPhysics && t - st.JumpT < 1.5f) return Kind.Slosh;
        if (s.SmartInk && t - st.InkT < 3.4f) return Kind.Ink;
        return Kind.None;
    }

    /// <summary>One glass: rect = the glass (liquid area), surface = y of the liquid top, runs = x ranges of the
    /// liquid just below the surface (one per glass when a slot spans several), u = size unit in pixels.
    /// inside draws into the liquid only (the caller masks it), outside draws over everything.</summary>
    public readonly record struct Glass(SKRect Rect, float Surface, (float L, float R)[] Runs, float U, SKColor Colour);

    /// <summary>Effects inside the liquid. The caller has opened a layer and masks it to the liquid afterwards.</summary>
    public static void Inside(SKCanvas c, Glass g, SmartState st, Kind k, float t, double load, double? temp, VitraSettings s, int seed)
    {
        float u = g.U;
        if (k == Kind.Pulse)
        {
            float q = (t - st.PulseT) / .6f; if (q > 1) return;
            using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            foreach (var (L, R) in g.Runs)
            {
                float cx = (L + R) / 2, rx = (R - L) / 2, y = g.Rect.Bottom - (g.Rect.Bottom - g.Surface) * Out(Clamp01(q - (L - g.Rect.Left) / Math.Max(1, g.Rect.Width) * .15f));
                float ry = Math.Max(2.5f * u, rx * .32f), a = 1 - q * .35f;
                using (var trail = SKShader.CreateLinearGradient(new SKPoint(0, y), new SKPoint(0, Math.Min(g.Rect.Bottom, y + 40 * u)), new[] { new SKColor(220, 200, 255, (byte)(150 * a)), new SKColor(220, 200, 255, 0) }, SKShaderTileMode.Clamp))
                { gp.Shader = trail; c.DrawRect(L, y, R - L, Math.Min(g.Rect.Bottom, y + 40 * u) - y, gp); }
                using var sh = SKShader.CreateRadialGradient(new SKPoint(cx, y), rx * 1.2f, new[] { new SKColor(255, 255, 255, (byte)(255 * a)), new SKColor(255, 255, 255, (byte)(160 * a)), new SKColor(190, 150, 255, 0) }, new[] { 0f, .45f, 1f }, SKShaderTileMode.Clamp);
                gp.Shader = sh; c.DrawOval(cx, y, rx * 1.2f, ry * 1.4f, gp);
                using var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1.2f, 1.1f * u), Color = new SKColor(255, 255, 255, (byte)(255 * a)) };
                c.DrawOval(cx, y, rx * .95f, ry, ring);
            }
        }
        else if (k == Kind.Ink)
        {
            float since = t - st.InkT; var col = st.InkHot ? new SKColor(190, 0, 25) : new SKColor(10, 50, 255);
            float tk = Clamp01((since - .3f) / 2.2f) * Clamp01((3.4f - since) / .8f);
            using (var tint = new SKPaint { Color = col.WithAlpha((byte)(120 * tk)) }) c.DrawRect(g.Rect, tint);
            using var ink = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3f * u) };
            foreach (var (L, R) in g.Runs)
            {
                float cx = (L + R) / 2 + (R - L) * .1f, w = R - L, depth = g.Rect.Bottom - g.Surface;
                for (int i = 0; i < 18; i++)
                {
                    float a = H(i + seed * 30) * 6.28f, q = Clamp01((since - .25f - H(i + 9) * .4f) / 2.4f); if (q <= 0) continue;
                    float x = cx + MathF.Cos(a) * w * .4f * q + 2 * u * MathF.Sin(t * 2 + i), y = g.Surface + 3 * u + depth * (.15f + .7f * H(i + 3)) * Out(q);
                    ink.Color = col.WithAlpha((byte)(220 * (1 - q * .5f) * Clamp01((3.4f - since) / .8f))); c.DrawCircle(x, y, u * (3f + 13 * q * (.5f + H(i + 11))), ink);
                }
            }
        }
        else if (k == Kind.Freeze)
        {
            float f = st.Freeze;
            using (var fg = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, g.Rect.Bottom), new SKPoint(0, g.Surface), new[] { new SKColor(235, 248, 255, (byte)(150 * f)), new SKColor(235, 248, 255, (byte)(60 * f)) }, SKShaderTileMode.Clamp) }) c.DrawRect(g.Rect, fg);
            using var dl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(.8f, .45f * u), Color = new SKColor(245, 252, 255, 220) };
            foreach (var (L, R) in g.Runs)
                for (int i = 0; i < 12; i++)
                {
                    bool left = i % 2 == 0; float dir = left ? 1 : -1, sx = left ? L + 1 : R - 1, sy = g.Surface + (g.Rect.Bottom - g.Surface) * H(i + seed * 20), len = (R - L) * (.15f + .3f * H(i + 5)) * f, ang = (H(i + 9) - .5f) * .8f;
                    float ex = sx + dir * len * MathF.Cos(ang), ey = sy + len * MathF.Sin(ang); c.DrawLine(sx, sy, ex, ey, dl);
                    for (int b = 1; b <= 2; b++) { float fr = b / 3f, bx = sx + (ex - sx) * fr, by = sy + (ey - sy) * fr, bl = len * .3f * (1 - fr); c.DrawLine(bx, by, bx + dir * bl * .5f, by - bl * .85f, dl); c.DrawLine(bx, by, bx + dir * bl * .5f, by + bl * .85f, dl); }
                }
        }
        else if (k == Kind.Boil)
        {
            using var bs = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, .5f * u), Color = new SKColor(255, 255, 255, (byte)(220 * st.Boil)) };
            foreach (var (L, R) in g.Runs)
                for (int i = 0; i < 16; i++)
                {
                    float q = (t * (.8f + .6f * H(i + seed)) + H(i * 3 + seed)) % 1f, x = L + (R - L) * (.1f + .8f * H(i * 7 + seed)) + 1.5f * u * MathF.Sin(t * 6 + i), y = g.Rect.Bottom - (g.Rect.Bottom - g.Surface) * q;
                    c.DrawCircle(x, y, u * (1.2f + 3.5f * q * H(i + 4)), bs);
                }
        }
    }

    /// <summary>Effects over everything: splashes, ice on the surface, foam spilling over, the pour stream.</summary>
    public static void Outside(SKCanvas c, Glass g, SmartState st, Kind k, float t, VitraSettings s, int seed)
    {
        float u = g.U;
        if (k == Kind.Slosh)
        {
            float since = t - st.JumpT, A = 7 * u * MathF.Exp(-since * 2.2f);
            using var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1, .8f * u), Color = new SKColor(255, 255, 255, (byte)(180 * Clamp01(1.5f - since))) };
            using var dp = new SKPaint { IsAntialias = true };
            foreach (var (L, R) in g.Runs)
            {
                float w = R - L, cx = (L + R) / 2, tilt = A / Math.Max(1, w) * 2 * MathF.Cos(7 * since + seed);
                using var path = new SKPath(); using var top = new SKPath();
                for (float x = L + w * .03f; x <= R - w * .03f; x += Math.Max(1, u))
                {
                    float y = g.Surface - A * .25f + A * .3f * MathF.Sin((x - L) / Math.Max(1, u) * .2f + t * 6) + (x - cx) * tilt;
                    if (top.IsEmpty) { top.MoveTo(x, y); path.MoveTo(x, y); } else { top.LineTo(x, y); path.LineTo(x, y); }
                }
                path.LineTo(R - w * .03f, g.Surface + A + 3 * u); path.LineTo(L + w * .03f, g.Surface + A + 3 * u); path.Close();
                using (var sh = SKShader.CreateLinearGradient(new SKPoint(0, g.Surface - A), new SKPoint(0, g.Surface + A + 3 * u), new[] { Palette.Mix(g.Colour, SKColors.White, .25).WithAlpha(240), g.Colour.WithAlpha(0) }, new[] { .55f, 1f }, SKShaderTileMode.Clamp))
                using (var fp = new SKPaint { IsAntialias = true, Shader = sh }) c.DrawPath(path, fp);
                c.DrawPath(top, hl);
                if (since < .7f)
                    for (int i = 0; i < 10; i++)
                    {
                        float side = i % 2 == 0 ? -1 : 1, q = since / .7f, vx = -side * (8 + 10 * H(i + seed)) * u, vy = -(22 + 18 * H(i + 7)) * u;
                        float x = (side < 0 ? L + w * .08f : R - w * .08f) + vx * q, y = g.Surface + vy * q + 60 * u * q * q;
                        dp.Color = Palette.Mix(g.Colour, SKColors.White, .3).WithAlpha((byte)(230 * (1 - q))); c.DrawCircle(x, y, u * (.9f + .8f * H(i + 3)), dp);
                    }
            }
        }
        else if (k == Kind.Freeze)
        {
            float f = st.Freeze;
            using var ice = new SKPaint { IsAntialias = true, Color = new SKColor(235, 248, 255, (byte)(210 * f)) };
            using var gp = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(.8f, .45f * u) };
            foreach (var (L, R) in g.Runs)
            {
                c.DrawOval((L + R) / 2, g.Surface, (R - L) / 2 - u, Math.Max(1.5f * u, (R - L) * .08f), ice);
                for (int i = 0; i < 6; i++)
                {
                    float k2 = .5f + .5f * MathF.Sin(t * (2 + 3 * H(seed + i)) + i * 2.3f); if (k2 < .6f) continue; float a = (k2 - .6f) / .4f * f, rr = u * (1 + 3 * a);
                    float x = L + (R - L) * H(seed + i * 7), y = g.Surface + (g.Rect.Bottom - g.Surface) * H(seed + i * 9); gp.Color = new SKColor(255, 255, 255, (byte)(255 * a));
                    c.DrawLine(x - rr, y, x + rr, y, gp); c.DrawLine(x, y - rr, x, y + rr, gp);
                }
            }
        }
        else if (k == Kind.Boil)
        {
            float b = st.Boil; using var fp = new SKPaint { IsAntialias = true };
            foreach (var (L, R) in g.Runs)
            {
                float w = R - L, cx = (L + R) / 2, top = g.Rect.Top + u * 2, foamTop = g.Surface - (g.Surface - top) * Out(b);
                for (int i = 0; i < 26; i++)
                {
                    float q = H(i + seed * 50), y = g.Surface - (g.Surface - foamTop) * q, x = L + w * (.08f + .84f * H(i + 7)) + 1.2f * u * MathF.Sin(t * 6 + i);
                    fp.Color = new SKColor(255, 248, 232, (byte)((190 + 60 * H(i + 3)) * Clamp01(b * 2))); c.DrawCircle(x, y + 1.5f * u * MathF.Sin(t * 4 + i), u * (1.4f + 2.2f * H(i + 9)), fp);
                }
                if (b > .95f)
                    foreach (float side in new[] { -1f, 1f })
                        for (int i = 0; i < 7; i++)
                        {
                            float q = (t * .5f + i / 7f + seed * .1f) % 1f, x = (side < 0 ? L - u : R + u) + side * 2 * u * q, y = top + (g.Rect.Bottom - top) * q;
                            fp.Color = new SKColor(255, 248, 232, (byte)(220 * (1 - q * .6f))); c.DrawCircle(x, y, u * (1.6f + 1.2f * H(i + seed)), fp);
                        }
            }
        }
    }

    /// <summary>The pour stream while the glasses fill up after start.</summary>
    public static void Pour(SKCanvas c, Glass g, float t, VitraSettings s, int seed)
    {
        if (BootClock is not { } clock) return; float k = (clock() - .25f - (seed % 3) * .12f) / BootLen; if (k < -.05f || k > 1) return;
        float u = g.U;
        foreach (var (L, R) in g.Runs.Length > 0 ? g.Runs : new[] { (g.Rect.Left, g.Rect.Right) })
        {
            float cx = (L + R) / 2 + (R - L) * .12f, top = g.Rect.Top - 6 * u;
            using var st = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(1.5f, 1.6f * u), Shader = SKShader.CreateLinearGradient(new SKPoint(0, top), new SKPoint(0, g.Surface), new[] { Palette.Mix(g.Colour, SKColors.White, .3), g.Colour }, SKShaderTileMode.Clamp) };
            c.DrawLine(cx, top, cx + .4f * u * MathF.Sin(t * 20), g.Surface, st);
            using var dp = new SKPaint { IsAntialias = true };
            for (int i = 0; i < 8; i++) { float q = (t * 2.2f + H(i + seed)) % 1f, a = MathF.PI * (1.1f + .8f * H(i + 3)); dp.Color = Palette.Mix(g.Colour, SKColors.White, .4).WithAlpha((byte)(220 * (1 - q))); c.DrawCircle(cx + MathF.Cos(a) * 7 * u * q, g.Surface + MathF.Sin(a) * 8 * u * q + 10 * u * q * q, Math.Max(.8f, .9f * u), dp); }
        }
    }

    /// <summary>Caustic light: the liquid's colour dancing on the floor under the glass.</summary>
    public static void Caustics(SKCanvas c, Glass g, float t, int seed)
    {
        float u = g.U;
        foreach (var (L, R) in g.Runs)
        {
            float cx = (L + R) / 2, rx = (R - L) * .7f, ry = Math.Max(3 * u, rx * .18f), cy = g.Rect.Bottom + ry * .6f;
            c.Save(); using (var cp = new SKPath()) { cp.AddOval(new SKRect(cx - rx, cy - ry, cx + rx, cy + ry)); c.ClipPath(cp, antialias: true); }
            using var cl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, .7f * u), BlendMode = SKBlendMode.Plus, Color = Palette.Mix(g.Colour, SKColors.White, .4).WithAlpha(85) };
            for (int i = 0; i < 6; i++)
            {
                using var p = new SKPath();
                for (float x = cx - rx; x <= cx + rx; x += Math.Max(1, u)) { float y = cy - ry + i * ry * .4f + ry * .25f * MathF.Sin((x - cx) / u * .18f + t * 2.2f + i * 1.3f + seed); if (p.IsEmpty) p.MoveTo(x, y); else p.LineTo(x, y); }
                c.DrawPath(p, cl);
            }
            using var gl = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, cy), rx, new[] { g.Colour.WithAlpha(60), g.Colour.WithAlpha(0) }, SKShaderTileMode.Clamp) };
            c.DrawOval(cx, cy, rx, ry, gl);
            c.Restore();
        }
    }

    /// <summary>Bubbles follow the load: more and faster bubbles under load (1 = unchanged).</summary>
    public static (float Count, float Speed) BubbleScale(double load, VitraSettings s)
        => s.SmartEffects && s.SmartBubbles && s.Animation ? ((float)(.35 + 1.3 * Math.Clamp(load, 0, 1)), (float)(.5 + 1.4 * Math.Clamp(load, 0, 1))) : (1, 1);

    /// <summary>Download drops: while data comes in, drops fall into the system drive's glass.</summary>
    public static void DownloadDrop(SKCanvas c, float cx, float top, float level, float width, SKColor col, double downFill, string? label, float t, Ink ink)
    {
        if (downFill < .01) return;
        float per = (float)(1.6 - 1.0 * Math.Clamp(downFill, 0, 1)), k = (t % per) / per, u = Math.Max(1, width / 30f);
        using var dp = new SKPaint { IsAntialias = true, Color = Palette.Mix(col, SKColors.White, .3) };
        float start = top - 16 * u;
        if (k < .35f) { float f = k / .35f; c.DrawCircle(cx, start + (level - start) * f * f, 1.8f * u, dp); return; }
        float q = (k - .35f) / .65f;
        using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, .5f * u), Color = new SKColor(255, 255, 255, (byte)(200 * (1 - q))) };
        c.DrawOval(cx, level + u, width * .2f + width * .2f * q, 1.2f * u + 1.5f * u * q, rp);
        if (q < .35f) for (int j = 0; j < 5; j++) { float a = MathF.PI * (1.15f + .7f * j / 4f), f = q / .35f; dp.Color = Palette.Mix(col, SKColors.White, .3).WithAlpha((byte)(230 * (1 - f))); c.DrawCircle(cx + MathF.Cos(a) * 6 * u * f, level + MathF.Sin(a) * 7 * u * f + 7 * u * f * f, .9f * u, dp); }
        if (label != null && q < .8f) ink.Text("+" + label, cx + width * .5f + 4, level - 8 - 14 * q, Fonts.LabelBold, 11, Palette.Mix(col, SKColors.White, .5).WithAlpha((byte)(255 * (1 - q / .8f))));
    }

    /// <summary>Heat shimmer: the hero, drawn a second time through a moving displacement map over the area above
    /// the hot glasses. k = 0..1 how hot.</summary>
    private static SKImage? noiseTile;
    /// <summary>A tileable noise picture, made once: moving it is far cheaper than computing noise every frame.</summary>
    private static SKImage NoiseTile()
    {
        if (noiseTile != null) return noiseTile;
        using var surf = SKSurface.Create(new SKImageInfo(128, 128, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var sh = SKShader.CreatePerlinNoiseFractalNoise(.04f, .1f, 2, 7, new SKPointI(128, 128));
        using var p = new SKPaint { Shader = sh }; surf.Canvas.DrawRect(0, 0, 128, 128, p);
        return noiseTile = surf.Snapshot();
    }
    public static SKPaint? ShimmerPaint(float t, float k, float scale, float y0)
    {
        if (k <= 0) return null;
        var m = SKMatrix.CreateScale(Math.Max(.3f, scale), Math.Max(.3f, scale)).PostConcat(SKMatrix.CreateTranslation(0, -t * 40 * scale));
        using var moving = SKShader.CreateImage(NoiseTile(), SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, m);
        using var mapPaint = new SKPaint { Shader = moving };
        using var map = SKImageFilter.CreatePaint(mapPaint);
        const float big = 100000;
        using var above = SKImageFilter.CreateDisplacementMapEffect(SKColorChannel.R, SKColorChannel.G, 7 * scale * k, map, null, new SKRect(-big, -big, big, y0));
        using var below = SKImageFilter.CreateOffset(0, 0, null, new SKRect(-big, y0, big, big));
        return new SKPaint { ImageFilter = SKImageFilter.CreateMerge(new[] { above, below }) };
    }
}
