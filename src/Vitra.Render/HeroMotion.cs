using SkiaSharp;

namespace Vitra.Render;

/// <summary>Per-design motion in the big 3D hero: boiling, vortex, flowing coolant, spilling fog, frost.
/// Coordinates are "hero units" (the hero area starts at 47.272/61 and one baked pixel is 0.80184 units),
/// mapped onto wherever the hero is drawn.</summary>
internal sealed class HeroMotion
{
    public const float Ax = 47.272f, Ay = 61f, Su = 0.80184f;
    private readonly SKCanvas c; private readonly float ox, oy, s, t;
    private readonly Func<string, double> fill; private readonly double cpuT, gpuT;
    private readonly IReadOnlyDictionary<string, float> surfaces; private readonly IReadOnlyDictionary<string, SKColor> colours;

    /// <param name="surfaces">Liquid top per sensor key, in baked pixels (from the live frame).</param>
    /// <param name="colours">Liquid colour per sensor key, as drawn.</param>
    public HeroMotion(SKCanvas canvas, float ox, float oy, float s, float time, Func<string, double> fill, double? cpuTemp, double? gpuTemp,
        IReadOnlyDictionary<string, float>? surfaces = null, IReadOnlyDictionary<string, SKColor>? colours = null)
    {
        c = canvas; this.ox = ox; this.oy = oy; this.s = s; t = time; this.fill = fill; cpuT = cpuTemp ?? 50; gpuT = gpuTemp ?? cpuT;
        this.surfaces = surfaces ?? new Dictionary<string, float>(); this.colours = colours ?? new Dictionary<string, SKColor>();
    }
    private static string K(int side) => side == 1 ? "cpu.temp" : "gpu.temp";
    private float Hh(int side) => side == 1 ? Hot(cpuT) : Hot(gpuT);
    /// <summary>Live liquid top of a sensor's glass in hero units; the fallback when that glass is empty or missing.</summary>
    private float S(string key, float fallback) => surfaces.TryGetValue(key, out var y) ? Ay + y * Su : fallback;
    private SKColor LiqCol(string key) => colours.TryGetValue(key, out var col) ? col : new SKColor(255, 170, 60);

    public static readonly HashSet<string> Heroes = new() { "flask", "res", "ln2", "icebath", "impeller", "hptower", "glassrad", "cryochamber", "ramliquid", "chiller", "cryodewar", "gpuglass", "twinpots", "dryice",
        "tank", "hardline", "pots", "lake", "drop", "drip", "coolingtower", "still", "utube", "cyhorizontal", "liqfans", "vapor", "ln2pour", "cascade", "peltier", "roundflask",
        "blocks", "tower", "distro", "tubes", "helix", "jars", "measure", "flowmeter", "vase", "bottle", "helixpair", "galileo", "condenser", "ice", "cryotanks", "doublewall" };
    /// <summary>Heroes that need the live colour of their liquid.</summary>
    public static readonly HashSet<string> Colours = new() { "utube" };
    /// <summary>Heroes whose liquid surfaces get a live wave cap.</summary>
    public static readonly HashSet<string> Waves = new() { "res", "ramliquid", "chiller", "cyhorizontal", "measure", "blocks", "distro", "doublewall" };

    private SKPoint P(float ux, float uy) => new(ox + (ux - Ax) / Su * s, oy + (uy - Ay) / Su * s);
    private float U(float v) => v / Su * s;
    private static float H01(int i) { uint x = (uint)i * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u; x = (x >> 22) ^ x; return (x & 0xFFFFFF) / (float)0x1000000; }
    private static float Clamp01(float v) => Math.Clamp(v, 0, 1);
    private static float Hot(double temp) => Clamp01((float)(temp - 45) / 40f);
    private static readonly SKColor Mist = new(215, 235, 255), White = new(235, 238, 245);

    private void Parts(float ux, float uy, float vx, float vy, float grav, float spread, int n, int seed, float life, float r0, float r1, byte a, SKColor col, float blur = 5)
    {
        if (n <= 0 || a == 0) return;
        using var pp = new SKPaint { IsAntialias = true, MaskFilter = blur > 0 ? SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(blur * .8f)) : null };
        for (int i = 0; i < n; i++)
        {
            float lf = life * (.7f + .6f * H01(seed + i * 13)), k = ((t + H01(seed + i * 7) * lf) % lf) / lf, rnd = H01(seed + i * 5) - .5f;
            float qx = ux + spread * rnd + vx * k * (1 + .6f * rnd) + 4 * MathF.Sin(t * 2 + i) * k, qy = uy + vy * k + grav * k * k;
            pp.Color = col.WithAlpha((byte)(a * Clamp01(k * 6) * (1 - k))); c.DrawCircle(P(qx, qy), U(r0 + (r1 - r0) * k), pp);
        }
    }
    private void Steam(float ux, float uy, float vy, int n, int seed, float r1, byte a, float spread) => Parts(ux, uy, 0, vy, 0, spread, n, seed, 2.2f, 5, r1, a, White);

    private void Bubbles(float x0, float x1, float yb, float yt, int n, int seed, float speed, float rmax, byte a = 190, Func<float, float>? halfW = null)
    {
        if (n <= 0 || yb - yt < 2) return;
        using var bf = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, (byte)(a / 5)) };
        using var bs = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, U(.45f)), Color = new SKColor(255, 255, 255, a) };
        for (int i = 0; i < n; i++)
        {
            float lf = (yb - yt) / speed * (.7f + .6f * H01(seed + i)), k = ((t + H01(seed + i * 3) * lf) % lf) / lf, by = yb - (yb - yt) * k;
            float cx = (x0 + x1) / 2, hw = halfW?.Invoke(by) ?? (x1 - x0) / 2, bx = cx + (H01(seed + i * 11) - .5f) * 1.7f * hw + 1.5f * MathF.Sin(t * 5 + i), rr = .8f + rmax * H01(seed + i * 17) * (.5f + .5f * k);
            if (k < .93f) { c.DrawCircle(P(bx, by), U(rr), bf); c.DrawCircle(P(bx, by), U(rr), bs); }
            else { float q = (k - .93f) / .07f; bs.Color = new SKColor(255, 255, 255, (byte)(a * (1 - q))); c.DrawCircle(P(bx, by), U(rr + 3 * q), bs); bs.Color = new SKColor(255, 255, 255, a); }
        }
    }
    private void Glints(float x0, float x1, float y0, float y1, int n, int seed, SKColor col)
    {
        using var gp = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(.8f, U(.45f)) };
        for (int i = 0; i < n; i++)
        {
            float k = .5f + .5f * MathF.Sin(t * (2 + 3 * H01(seed + i)) + i * 2.3f); if (k < .55f) continue; float a = (k - .55f) / .45f, rr = U(1 + 3 * a);
            var q = P(x0 + (x1 - x0) * H01(seed + i * 7), y0 + (y1 - y0) * H01(seed + i * 9)); gp.Color = col.WithAlpha((byte)(255 * a));
            c.DrawLine(q.X - rr, q.Y, q.X + rr, q.Y, gp); c.DrawLine(q.X, q.Y - rr, q.X, q.Y + rr, gp);
        }
    }
    private void Boil(float cx, float cy, float rx, float ry, int n, int seed)
    {
        using var bp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, U(.5f)) };
        for (int i = 0; i < n; i++)
        {
            float lf = .5f + .4f * H01(seed + i), ph = (t + H01(seed + i * 3) * lf) / lf, k = ph % 1f; int cyc = (int)ph;
            float a = H01(seed + i * 7 + cyc * 31) * MathF.PI * 2, d = MathF.Sqrt(H01(seed + i * 5 + cyc * 17)) * .85f;
            var q = P(cx + MathF.Cos(a) * rx * d, cy + MathF.Sin(a) * ry * d); bp.Color = new SKColor(255, 255, 255, (byte)(220 * (1 - k)));
            c.DrawOval(q.X, q.Y, U(1 + 4 * k), U(.5f + 2 * k), bp);
        }
    }
    private void Flow((float, float)[] pts, int n, float speed, SKColor col, float size, float phase = 0)
    {
        float[] seg = new float[pts.Length]; float tot = 0; for (int i = 1; i < pts.Length; i++) { tot += MathF.Sqrt(MathF.Pow(pts[i].Item1 - pts[i - 1].Item1, 2) + MathF.Pow(pts[i].Item2 - pts[i - 1].Item2, 2)); seg[i] = tot; }
        if (tot <= 0) return;
        SKPoint At(float d) { for (int i = 1; i < pts.Length; i++) if (d <= seg[i]) { float f = (d - seg[i - 1]) / Math.Max(.001f, seg[i] - seg[i - 1]); return P(pts[i - 1].Item1 + (pts[i].Item1 - pts[i - 1].Item1) * f, pts[i - 1].Item2 + (pts[i].Item2 - pts[i - 1].Item2) * f); } return P(pts[^1].Item1, pts[^1].Item2); }
        using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
        for (int j = 0; j < n; j++)
        {
            float d = ((t * speed + j * tot / n + phase) % tot + tot) % tot; bool big = j % 4 == 0;
            for (int tr = 0; tr < (big ? 5 : 1); tr++) { var q = At(Math.Max(0, d - tr * 3)); float rr = U(size * (big ? 1.6f : 1) * (1 - tr * .15f)); using var sh = SKShader.CreateRadialGradient(q, rr, new[] { Palette.Mix(col, SKColors.White, .6).WithAlpha((byte)(230 * (1 - tr * .17f))), col.WithAlpha(0) }, SKShaderTileMode.Clamp); gp.Shader = sh; c.DrawCircle(q, rr, gp); }
        }
    }
    private SKRect Rect(float x0, float y0, float x1, float y1) { var a = P(x0, y0); var b = P(x1, y1); return new SKRect(a.X, a.Y, b.X, b.Y); }

    public void Draw(string hero)
    {
        float hc = Hot(cpuT), hg = Hot(gpuT), cl = (float)Math.Clamp(fill("cpu.load"), 0, 1), gl = (float)Math.Clamp(fill("gpu.load"), 0, 1);
        float ft(string k) => (float)Math.Clamp(fill(k), 0, 1);
        float slosh = MathF.Sin(t * 1.9f);
        switch (hero)
        {
        case "tank":
        {
            float[] xs = { 100, 159, 219, 280 };
            for (int i = 0; i < 4; i++) Bubbles(xs[i] - 22, xs[i] + 22, 250, 128, 22, i * 31, 45, 1.6f, 180);
            Bubbles(92, 108, 195, 128, 14, 91, 70, 1.2f, 210); Bubbles(150, 168, 205, 128, 14, 93, 70, 1.2f, 210);
            using var wl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.6f), Color = new SKColor(200, 255, 230, 170) };
            for (int k = 0; k < 2; k++) { using var pth = new SKPath(); for (float ux = 62; ux <= 320; ux += 2) { var q = P(ux, 126 + k * 4 + 1.6f * MathF.Sin(ux * .09f + t * (3 + k) + k)); if (ux == 62) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, wl); }
            Parts(190, 118, 0, -35, 0, 230, 14, 5, 2.6f, 8, 22, 70, new SKColor(220, 255, 240));
            break;
        }
        case "hardline":
        {
            var pts = new[] { (118f, 114f), (270f, 114f), (282f, 120f), (285f, 135f), (282f, 150f), (270f, 156f), (118f, 156f), (104f, 162f), (98f, 176f), (104f, 191f), (118f, 197f), (270f, 197f), (282f, 203f), (285f, 218f), (282f, 233f), (270f, 239f), (118f, 239f) };
            float[] seg = new float[pts.Length]; float tot = 0; for (int i = 1; i < pts.Length; i++) { tot += MathF.Sqrt(MathF.Pow(pts[i].Item1 - pts[i - 1].Item1, 2) + MathF.Pow(pts[i].Item2 - pts[i - 1].Item2, 2)); seg[i] = tot; }
            SKPoint At(float d) { for (int i = 1; i < pts.Length; i++) if (d <= seg[i]) { float f = (d - seg[i - 1]) / (seg[i] - seg[i - 1]); return P(pts[i - 1].Item1 + (pts[i].Item1 - pts[i - 1].Item1) * f, pts[i - 1].Item2 + (pts[i].Item2 - pts[i - 1].Item2) * f); } return P(pts[^1].Item1, pts[^1].Item2); }
            using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            for (int j = 0; j < 18; j++)
            {
                float d = (t * 150 + j * tot / 18f) % tot; var q = At(d); bool big = j % 6 == 0;
                for (int tr = 0; tr < (big ? 6 : 1); tr++) { var q2 = At(Math.Max(0, d - tr * 4)); float rr = U((big ? 7 : 3.5f) * (1 - tr * .14f)); gp.Shader = SKShader.CreateRadialGradient(q2, rr, new[] { new SKColor(255, 250, 230, (byte)((big ? 230 : 160) * (1 - tr * .15f))), new SKColor(255, 200, 120, 0) }, SKShaderTileMode.Clamp); c.DrawCircle(q2, rr, gp); }
            }
            break;
        }
        case "pots":
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                float sf = S(K(sd), 199), h = Hh(sd);
                Boil(cx, sf, 44, 7, 8 + (int)(18 * h), sd * 7);
                Bubbles(cx - 40, cx + 40, 250, sf + 3, 6 + (int)(12 * h), sd * 19, 30 + 15 * h, 4.5f, 200);
                Steam(cx, 166, -90, 4 + (int)(12 * h), sd * 11, 30, (byte)(50 + 100 * h), 60);
                Parts(cx + 50, 172, 18, -50, 0, 4, 6, sd * 23, 1.2f, 3, 12, 170, SKColors.White, 2);
            }
            break;
        case "lake":
        {
            using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
            using var rs = new SKPaint { IsAntialias = true, StrokeWidth = U(.4f), StrokeCap = SKStrokeCap.Round };
            foreach (var (x0, x1, top0, sd) in new[] { (70f, 166f, 165f, 1), (214f, 310f, 158f, 2) })
            {
                float top = S(K(sd), top0);
                for (int i = 0; i < 7; i++)
                {
                    float ph = t / 1.4f + H01(sd * 40 + i), k = ph % 1f; int cyc = (int)ph; float dx = x0 + 8 + (x1 - x0 - 16) * H01(sd * 70 + i * 13 + cyc * 7), dy = top + 2 + 5 * H01(i * 3 + cyc);
                    if (k < .15f) { float f = k / .15f; rs.Color = new SKColor(220, 240, 255, 170); c.DrawLine(P(dx, dy - 45 * (1 - f) - 10), P(dx, dy - 45 * (1 - f)), rs); continue; }
                    float q = (k - .15f) / .85f; for (int rr = 0; rr < 2; rr++) { float rad = (q - rr * .2f) * 18; if (rad <= 0) continue; rp.Color = new SKColor(230, 245, 255, (byte)(200 * (1 - q))); var o = P(dx, dy); c.DrawOval(o.X, o.Y, U(rad), U(rad * .3f), rp); }
                }
                Parts((x0 + x1) / 2, top - 4, 12, -6, 0, 80, 10, sd * 9, 4f, 10, 22, 80, new SKColor(225, 235, 245));
            }
            break;
        }
        case "drop":
            foreach (var (cx, surf0, sd) in new[] { (118f, 192f, 1), (262f, 174f, 2) })
            {
                float surf = S(K(sd), surf0);
                float per = 1.8f, ph = (t + sd * .6f) / per, k = ph % 1f;
                using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(220, 240, 255, 230) };
                if (k < .35f) { float f = k / .35f; float yy = 62 + (surf - 62) * f * f; var q = P(cx, yy); using var dr = new SKPath(); dr.MoveTo(q.X, q.Y - U(5)); dr.CubicTo(q.X + U(3), q.Y - U(1), q.X + U(3), q.Y + U(3), q.X, q.Y + U(3)); dr.CubicTo(q.X - U(3), q.Y + U(3), q.X - U(3), q.Y - U(1), q.X, q.Y - U(5)); c.DrawPath(dr, dp); }
                else
                {
                    float q = (k - .35f) / .65f;
                    using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.6f) };
                    for (int rr = 0; rr < 3; rr++) { float rad = (q - rr * .15f) * 40; if (rad <= 0) continue; rp.Color = new SKColor(255, 255, 255, (byte)(210 * (1 - q))); var o = P(cx, surf); c.DrawOval(o.X, o.Y, U(rad), U(rad * .22f), rp); }
                    if (q < .4f) for (int j = 0; j < 6; j++) { float a = MathF.PI * (1.15f + .7f * j / 5f), f = q / .4f; dp.Color = new SKColor(235, 248, 255, (byte)(230 * (1 - f))); c.DrawCircle(P(cx + MathF.Cos(a) * 14 * f, surf + MathF.Sin(a) * 16 * f + 22 * f * f), U(1.3f), dp); }
                }
            }
            break;
        case "drip":
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                var zz = new[] { (cx - 16, 128f), (cx + 16, 140f), (cx - 16, 160f), (cx + 16, 172f), (cx - 16, 192f), (cx + 16, 204f), (cx - 16, 222f), (cx, S(K(sd), 238f)) };
                using var dp = new SKPaint { IsAntialias = true };
                for (int j = 0; j < 5; j++)
                {
                    float pos = ((t * .55f + j / 5f + sd * .1f) % 1f) * (zz.Length - 1); int i0 = (int)pos; float f = pos - i0; var a = zz[i0]; var b = zz[Math.Min(i0 + 1, zz.Length - 1)];
                    var q = P(a.Item1 + (b.Item1 - a.Item1) * f, a.Item2 + (b.Item2 - a.Item2) * f); dp.Color = new SKColor(200, 235, 255, 230); c.DrawCircle(q, U(2.2f), dp);
                    dp.Color = new SKColor(255, 255, 255, 200); c.DrawCircle(q.X - U(.6f), q.Y - U(.6f), U(.7f), dp);
                }
                using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
                float rq = (t * 2.75f + sd * .3f) % 1f; rp.Color = new SKColor(255, 255, 255, (byte)(200 * (1 - rq))); var o = P(cx, S(K(sd), 240)); c.DrawOval(o.X, o.Y, U(4 + 12 * rq), U(1 + 2.5f * rq), rp);
            }
            break;
        case "coolingtower":
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                Parts(cx, 140, 10, -95, 0, 18, 26, sd * 17, 3f, 9, 38, 170, new SKColor(235, 238, 245), 6);
                Parts(cx, 140, 25, -60, 0, 10, 10, sd * 29, 2.2f, 6, 24, 120, new SKColor(245, 245, 250), 4);
            }
            break;
        case "still":
            foreach (var (px, fx, sd) in new[] { (82f, 151f, 1), (226f, 293f, 2) })
            {
                Steam(px, 190, -45, 8, sd * 7, 18, 130, 8);
                var pp = new[] { (px, 192f), (px + 13, 178f), (px + 36, 172f), (px + 58, 178f), (fx - 1, 195f), (fx, 210f) };
                using var dp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                for (int j = 0; j < 4; j++)
                {
                    float pos = ((t * .45f + j / 4f) % 1f) * (pp.Length - 1); int i0 = (int)pos; float f = pos - i0; var a = pp[i0]; var b = pp[Math.Min(i0 + 1, pp.Length - 1)];
                    var q = P(a.Item1 + (b.Item1 - a.Item1) * f, a.Item2 + (b.Item2 - a.Item2) * f); dp.Shader = SKShader.CreateRadialGradient(q, U(5), new[] { new SKColor(255, 230, 180, 220), new SKColor(255, 160, 60, 0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, U(5), dp);
                }
                float dk = (t * 1.2f + sd * .4f) % 1f; using var drp = new SKPaint { IsAntialias = true, Color = new SKColor(255, 220, 150, 230) };
                if (dk < .5f) c.DrawCircle(P(fx, 212 + 26 * (dk / .5f) * (dk / .5f)), U(1.6f), drp);
                else { using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f), Color = new SKColor(255, 240, 210, (byte)(220 * (1 - (dk - .5f) / .5f))) }; var o = P(fx, 240); float q = (dk - .5f) / .5f; c.DrawOval(o.X, o.Y, U(3 + 14 * q), U(1 + 3 * q), rp); }
                Bubbles(fx - 14, fx + 14, 268, 244, 8, sd * 13, 20, 1.8f);
            }
            break;
        case "utube":
            foreach (var (lx, rx, ll0, rl0, sd) in new[] { (91.7f, 142.8f, 180.6f, 211f, 1), (236f, 288f, 175f, 215.6f, 2) })
            {
                float ll = S(K(sd), ll0), rl = ll + (rl0 - ll0);
                float d = 9 * MathF.Sin(t * 2.4f + sd);
                var lc = LiqCol(K(sd)); var rc = lc;
                foreach (var (ax, lvl, dd, col) in new[] { (lx, ll, d, lc), (rx, rl, -d, rc) })
                {
                    using var lp = new SKPaint { IsAntialias = true, Color = col }; using var bg = new SKPaint { IsAntialias = true, Color = new SKColor(52, 58, 64) };
                    var a = P(ax - 3.6f, lvl - Math.Max(0, dd)); var b = P(ax + 3.6f, lvl + Math.Max(0, -dd));
                    if (dd > 0) c.DrawRect(new SKRect(a.X, a.Y, b.X, P(0, lvl + 1).Y), lp); else c.DrawRect(new SKRect(a.X, P(0, lvl - 1).Y, b.X, b.Y), bg);
                    using var hl = new SKPaint { IsAntialias = true, StrokeWidth = U(.8f), Color = new SKColor(255, 255, 255, 220) }; float my = lvl - dd; c.DrawLine(P(ax - 3.6f, my), P(ax + 3.6f, my), hl);
                }
            }
            break;
        case "cyhorizontal":
            foreach (var (x0, x1, top0, sd) in new[] { (70f, 169f, 195f, 1), (214f, 311f, 193f, 2) })
            {
                float top = S(K(sd), top0);
                Bubbles(x0 + 4, x1 - 4, 236, top + 4, 10, sd * 11, 25, 2f);
            }
            break;
        case "liqfans":
            foreach (var (cx, sd) in new[] { (120.6f, 1), (259.5f, 2) })
            {
                var o = P(cx, 185); using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = U(3) };
                for (int j = 0; j < 3; j++)
                {
                    float a0 = (t * (140 + 60 * sd) + j * 120) % 360; var rr = new SKRect(o.X - U(62), o.Y - U(62), o.X + U(62), o.Y + U(62));
                    gp.Shader = SKShader.CreateSweepGradient(o, new[] { new SKColor(255, 240, 150, 0), new SKColor(255, 240, 150, 220), new SKColor(255, 240, 150, 0) }, new[] { 0f, .08f, .1f }); c.Save(); c.RotateDegrees(a0, o.X, o.Y); c.DrawArc(rr, 0, 36, false, gp); c.Restore();
                }
                using var bs = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.45f), Color = new SKColor(255, 255, 255, 210) };
                for (int i = 0; i < 10; i++) { float a = H01(i + sd * 20) * 6.28f + t * (2.2f + H01(i) * 1.5f); c.DrawCircle(o.X + MathF.Cos(a) * U(62), o.Y + MathF.Sin(a) * U(62), U(1 + 1.2f * H01(i + 4)), bs); }
            }
            break;
        case "vapor":
        {
            var o = P(190, 166);
            using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.8f) };
            for (int k = 0; k < 4; k++) { float q = (t * .45f + k * .25f) % 1f; rp.Color = new SKColor(255, 200, 150, (byte)(170 * (1 - q))); c.DrawOval(o.X, o.Y, U(10 + 105 * q), U(6 + 62 * q), rp); }
            using var dp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            for (int i = 0; i < 26; i++) { float a = H01(i) * 6.28f, q = 1 - ((t * .35f + H01(i + 7)) % 1f); var pq = new SKPoint(o.X + MathF.Cos(a) * U(110 * q), o.Y + MathF.Sin(a) * U(66 * q)); dp.Shader = SKShader.CreateRadialGradient(pq, U(3), new[] { new SKColor(140, 210, 255, (byte)(220 * Math.Min(1, q * 3))), new SKColor(140, 210, 255, 0) }, SKShaderTileMode.Clamp); c.DrawCircle(pq, U(3), dp); }
            break;
        }
        case "ln2pour":
        {
            c.Save(); c.ClipRect(new SKRect(P(217, 117).X, P(217, 117).Y, P(225, 160).X, P(225, 160).Y));
            using var st = new SKPaint { IsAntialias = true, StrokeWidth = U(1.2f), StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 200), PathEffect = SKPathEffect.CreateDash(new[] { U(5), U(7) }, -t * U(120)) };
            c.DrawLine(P(221, 116), P(221, 160), st); c.Restore();
            using var dp = new SKPaint { IsAntialias = true };
            for (int i = 0; i < 16; i++) { float lf = .6f, k = ((t + H01(i) * lf) % lf) / lf, a = MathF.PI * (1.05f + .9f * H01(i + 3)), sp = 10 + 16 * H01(i + 5); dp.Color = new SKColor(225, 245, 255, (byte)(230 * (1 - k))); c.DrawCircle(P(221 + MathF.Cos(a) * sp * k, 160 + MathF.Sin(a) * sp * k + 25 * k * k), U(1.1f), dp); }
            Parts(215, 156, -10, -30, 0, 16, 16, 7, 1.8f, 6, 22, 170, new SKColor(220, 238, 255));
            Parts(140, 168, -14, 95, 25, 6, 12, 19, 2.6f, 6, 22, 140, new SKColor(220, 238, 255));
            break;
        }
        case "cascade":
        {
            float grow = .45f + .35f * MathF.Sin(t * .5f);
            using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.35f), StrokeCap = SKStrokeCap.Round, Color = new SKColor(240, 250, 255, 200) };
            for (int i = 0; i < 40; i++)
            {
                float side = i % 4, f = H01(i + 3), d = H01(i + 9) * 30 * grow, cx = side switch { 0 => 70 + d, 1 => 185 - d, 2 => 70 + 115 * f, _ => 70 + 115 * f }, cy = side switch { 0 or 1 => 116 + 115 * f, 2 => 116 + d, _ => 231 - d }, rr = 1.5f + 2.5f * H01(i + 5);
                for (int k = 0; k < 6; k++) { float a = k * MathF.PI / 3 + i; c.DrawLine(P(cx, cy), P(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr), fr); }
            }
            Glints(70, 185, 116, 231, 16, 5, SKColors.White);
            Parts(128, 236, 0, 25, 0, 90, 12, 13, 2.6f, 6, 20, 110, new SKColor(220, 238, 255));
            using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            for (int j = 0; j < 4; j++) { float k = (t * .8f + j / 4f) % 1f; var q = P(226 + 80 * k, 123.5f); gp.Shader = SKShader.CreateRadialGradient(q, U(5), new[] { new SKColor(200, 240, 255, 230), new SKColor(120, 200, 255, 0) }, SKShaderTileMode.Clamp); c.DrawOval(q.X, q.Y, U(5), U(1.8f), gp); }
            using var ap = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
            for (int k = 0; k < 3; k++) { float q = (t * .7f + k / 3f) % 1f; ap.Color = new SKColor(180, 230, 255, (byte)(120 * (1 - q))); c.DrawCircle(P(266.7f, 224), U(22 + 20 * q), ap); }
            break;
        }
        case "peltier":
        {
            using var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.6f), Color = new SKColor(255, 200, 150, 80), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(.6f)) };
            for (int i = 0; i < 10; i++) { using var pth = new SKPath(); float bx = 135 + i * 16; for (float uy = 130; uy >= 80; uy -= 1.5f) { var q = P(bx + 3 * MathF.Sin(uy * .25f + t * 6 + i), uy); if (uy == 130) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, sh); }
            float pg = .5f + .5f * MathF.Sin(t * 2.5f); using var glp = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(P(0, 128), P(0, 158), new[] { new SKColor(255, 110, 40, (byte)(90 * pg)), new SKColor(255, 110, 40, 0) }, SKShaderTileMode.Clamp) }; c.DrawRect(new SKRect(P(129, 128).X, P(129, 128).Y, P(287, 158).X, P(287, 158).Y), glp);
            using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.35f), StrokeCap = SKStrokeCap.Round, Color = new SKColor(240, 250, 255, 210) };
            for (int i = 0; i < 24; i++) { float cx = 132 + 152 * H01(i + 3), cy = 236 + 8 * H01(i + 7), rr = 1.5f + 2.5f * H01(i + 5); for (int k = 0; k < 6; k++) { float a = k * MathF.PI / 3 + i; c.DrawLine(P(cx, cy), P(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr), fr); } }
            Glints(130, 286, 214, 244, 14, 8, new SKColor(220, 245, 255));
            Parts(208, 244, 0, 40, 0, 150, 16, 21, 2.8f, 6, 22, 130, new SKColor(215, 235, 255));
            break;
        }
        case "roundflask":
            foreach (var (cx, surf0, sd) in new[] { (118f, 198f, 1), (262f, 193f, 2) })
            {
                float surf = S(K(sd), surf0);
                Bubbles(cx - 38, cx + 38, 262, surf + 2, 22, sd * 9, 50, 5.5f, 210, yy => MathF.Sqrt(Math.Max(20, 44 * 44 - (yy - 224) * (yy - 224))) * .85f);
                Boil(cx, surf + 1, 38, 5, 18, sd * 3);
                Steam(cx, 120, -70, 3 + (int)(10 * Hh(sd)), sd * 5, 24, (byte)(40 + 100 * Hh(sd)), 6);
            }
            break;
        case "blocks":
            foreach (var (x0, x1, top0, bot, px, sd) in new[] { (68f, 151f, 170.6f, 222f, 85.6f, 1), (196f, 320f, 166.7f, 224f, 215f, 2) })
            {
                float top = S(K(sd), top0);
                c.Save(); c.ClipRect(new SKRect(P(x0, top).X, P(x0, top).Y, P(x1, bot).X, P(x1, bot).Y));
                using var sp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.8f), BlendMode = SKBlendMode.Plus };
                for (int i = 0; i < 6; i++) { using var pth = new SKPath(); float y0 = top + 6 + i * (bot - top - 8) / 6; for (float ux = x0; ux <= x1; ux += 2) { var q = P(ux, y0 + 3 * MathF.Sin(ux * .12f - t * 4 + i)); if (ux == x0) pth.MoveTo(q); else pth.LineTo(q); } sp.Shader = SKShader.CreateLinearGradient(P(x0 + ((t * 60 + i * 30) % (x1 - x0 + 60)) - 60, 0), P(x0 + ((t * 60 + i * 30) % (x1 - x0 + 60)), 0), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 120), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp); c.DrawPath(pth, sp); }
                c.Restore();
                Bubbles(x0 + 4, x1 - 4, bot - 2, top + 3, 12, sd * 9, 30, 2f);
                Parts(px, top - 4, 0, 12, 0, 3, 8, sd * 5, .6f, 1.5f, 3.5f, 220, SKColors.White, 0);
            }
            break;
        case "tower":
            Bubbles(236, 249, 232, 196, 12, 7, 45, 1.6f);
            Flow(new[] { (168f, 140.6f), (236f, 140.6f) }, 5, 60, new SKColor(255, 150, 200), 2.5f);
            Flow(new[] { (86f, 219f), (210f, 219f) }, 6, 70, new SKColor(255, 170, 80), 2.5f);
            Bubbles(131, 160, 163, 146, 6, 3, 15, 1.4f);
            foreach (float fy in new[] { 141.7f, 196.2f }) { using var ap = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) }; for (int k = 0; k < 2; k++) { float q = (t * .8f + k * .5f) % 1f; ap.Color = new SKColor(180, 255, 230, (byte)(120 * (1 - q))); c.DrawCircle(P(289, fy), U(20 + 14 * q), ap); } }
            break;
        case "distro":
            foreach (var (x0, x1, top0, sd) in new[] { (77f, 170.5f, 151.7f, 1), (209f, 303f, 146f, 2) })
            {
                float top = S(K(sd), top0);
                Bubbles(x0 + 4, x1 - 4, 214, top + 3, 12, sd * 13, 28, 2f);
            }
            Flow(new[] { (123f, 216f), (123f, 253.4f), (284f, 253.4f) }, 8, 70, new SKColor(255, 200, 90), 2.6f);
            Flow(new[] { (255.6f, 216f), (255.6f, 253.4f), (95.6f, 253.4f) }, 8, 70, new SKColor(255, 150, 210), 2.6f, 20);
            Flow(new[] { (62f, 274f), (318f, 274f) }, 7, 90, new SKColor(150, 220, 255), 2.4f);
            break;
        case "tubes":
        {
            float[] xs = { 90, 140, 190, 240, 289 }, tops = { 156, 148, 173, 188, 99 }; string[] tk = { "cpu.temp", "gpu.temp", "cpu.load", "ram", "cpu.power" }; for (int q = 0; q < 5; q++) tops[q] = S(tk[q], tops[q]);
            for (int i = 0; i < 5; i++)
            {
                Bubbles(xs[i] - 10, xs[i] + 10, 254, tops[i] + 2, 12, i * 17, 55, 1.4f, 200);
                using var fp = new SKPaint { IsAntialias = true }; for (int j = 0; j < 9; j++) { float a = (j / 9f) * 6.28f + t * 1.5f + i; fp.Color = new SKColor(255, 255, 255, (byte)(150 + 60 * MathF.Sin(t * 4 + j))); c.DrawCircle(P(xs[i] + MathF.Cos(a) * 8 * H01(j + i * 9), tops[i] - 1.5f + MathF.Sin(a) * 2), U(1.4f + 1.2f * H01(j + 3)), fp); }
                if (i < 2) Steam(xs[i], tops[i] - 4, -60, 2 + (int)(6 * Hh(i + 1)), i * 9 + 1, 16, (byte)(40 + 80 * Hh(i + 1)), 6);
            }
            break;
        }
        case "helix":
            foreach (var (cx, ltop0, col, sd) in new[] { (118f, 161f, new SKColor(255, 230, 90), 1), (262f, 161f, new SKColor(255, 150, 60), 2) })
            {
                float ltop = S(K(sd), ltop0);
                using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                for (int j = 0; j < 7; j++)
                {
                    float k = (t * .25f + j / 7f) % 1f, yy = 262 - (262 - ltop) * k, a = (262 - yy) / 32f * MathF.PI * 2 + sd, front = MathF.Sin(a);
                    for (int tr = 0; tr < 5; tr++) { float a2 = a - tr * .12f, y2 = yy + tr * .6f; var q = P(cx + 37 * MathF.Cos(a2), y2 + 4 * MathF.Sin(a2)); float rr = U(3.6f * (1 - tr * .15f)); gp.Shader = SKShader.CreateRadialGradient(q, rr, new[] { Palette.Mix(col, SKColors.White, .6).WithAlpha((byte)((front > 0 ? 240 : 110) * (1 - tr * .18f))), col.WithAlpha(0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, rr, gp); }
                }
            }
            break;
        case "jars":
            foreach (var (cx, top0, sd) in new[] { (118f, 205.6f, 1), (262f, 197f, 2) })
            {
                float top = S(K(sd), top0);
                c.Save(); c.ClipRect(new SKRect(P(cx - 48, top + 2).X, P(cx - 48, top + 2).Y, P(cx + 48, 278).X, P(cx + 48, 278).Y));
                using var sp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(1.2f), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(.8f)) };
                for (int i = 0; i < 5; i++) { using var pth = new SKPath(); for (float a = 0; a <= 6.3f; a += .1f) { float rr = 12 + i * 7 + 3 * MathF.Sin(a * 3 + t * 2); var q = P(cx + MathF.Cos(a + t * (.6f + i * .15f) * (i % 2 == 0 ? 1 : -1)) * rr * 1.3f, top + 38 + MathF.Sin(a + t * .6f) * rr * .45f); if (a == 0) pth.MoveTo(q); else pth.LineTo(q); } sp.Color = new SKColor(255, 240, 200, (byte)(60 + 30 * MathF.Sin(t * 2 + i))); c.DrawPath(pth, sp); }
                c.Restore();
                Glints(cx - 40, cx + 40, 150, top + 70, 12, sd * 7, new SKColor(255, 240, 200));
                Parts(cx, top - 2, 0, -60, 0, 50, 10, sd * 11, 2.6f, .8f, 1.6f, 230, new SKColor(255, 240, 190), .5f);
            }
            break;
        case "measure":
            foreach (var (cx, surf0, sd) in new[] { (118.6f, 178f, 1), (262f, 171f, 2) })
            {
                float surf = S(K(sd), surf0);
                float k = (t * .6f + sd * .5f) % 1f; using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(230, 245, 255, 230) };
                if (k < .3f) c.DrawCircle(P(cx, 100 + (surf - 100) * (k / .3f) * (k / .3f)), U(1.8f), dp);
                else { float q = (k - .3f) / .7f; using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) }; for (int rr = 0; rr < 2; rr++) { float rad = (q - rr * .2f) * 18; if (rad <= 0) continue; rp.Color = new SKColor(255, 255, 255, (byte)(220 * (1 - q))); var o = P(cx, surf); c.DrawOval(o.X, o.Y, U(rad), U(rad * .3f), rp); } }
                Bubbles(cx - 15, cx + 15, 258, surf + 3, 10, sd * 13, 30, 1.8f);
            }
            break;
        case "flowmeter":
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                var o = P(cx, 177); c.Save(); using (var cp = new SKPath()) { cp.AddCircle(o.X, o.Y, U(44)); c.ClipPath(cp, antialias: true); }
                using var sp = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeWidth = U(.8f), BlendMode = SKBlendMode.Plus };
                for (int i = 0; i < 14; i++) { float yy = 177 - 40 + 80 * H01(i + sd * 20), len = 10 + 14 * H01(i + 3), xx = cx - 60 + ((t * (70 + 40 * H01(i)) + H01(i + 7) * 120) % 120); sp.Color = new SKColor(255, 255, 255, (byte)(90 + 80 * H01(i + 5))); c.DrawLine(P(xx, yy), P(xx + len, yy + 1.5f * MathF.Sin(t * 5 + i)), sp); }
                c.Restore();
                Flow(new[] { (cx - 70, 177f), (cx - 46, 177f) }, 2, 50, new SKColor(200, 240, 255), 2f);
                Flow(new[] { (cx + 46, 177f), (cx + 70, 177f) }, 2, 50, new SKColor(200, 240, 255), 2f);
            }
            break;
        case "vase":
            foreach (var (cx, surf0, fx, sd) in new[] { (118f, 222f, 119f, 1), (262f, 216.7f, 263f, 2) })
            {
                float surf = S(K(sd), surf0);
                using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
                for (int k = 0; k < 2; k++) { float q = (t * .5f + k * .5f + sd * .2f) % 1f; rp.Color = new SKColor(255, 255, 255, (byte)(180 * (1 - q))); var o = P(cx, surf); c.DrawOval(o.X, o.Y, U(4 + 24 * q), U(1 + 4 * q), rp); }
                var pc = sd == 1 ? new SKColor(255, 150, 90) : new SKColor(120, 180, 255);
                using var pp = new SKPaint { IsAntialias = true, Color = pc.WithAlpha(230) };
                for (int i = 0; i < 3; i++)
                {
                    float lf = 4f, k = ((t + i * lf / 3 + sd) % lf) / lf, yy = 130 + (surf - 130) * Math.Min(1, k * 1.15f), xx = fx + 18 * MathF.Sin(k * 9 + i) * (1 - k * .5f) + (i - 1) * 6;
                    c.Save(); var q = P(xx, yy); c.Translate(q.X, q.Y); c.RotateDegrees(k * 400 + i * 60); c.DrawOval(0, 0, U(3.2f), U(1.6f), pp); c.Restore();
                }
                Bubbles(cx - 24, cx + 24, 276, surf + 3, 8, sd * 7, 20, 1.6f);
            }
            break;
        case "bottle":
            foreach (var (cx, surf0, sd) in new[] { (118f, 212f, 1), (262f, 207f, 2) })
            {
                float surf = S(K(sd), surf0);
                for (int st = 0; st < 5; st++) Bubbles(cx - 20 + st * 10 - 1, cx - 20 + st * 10 + 1, 278, surf + 1, 7, sd * 30 + st * 7, 70 + 20 * H01(st), 1.1f, 220);
                using var fp = new SKPaint { IsAntialias = true }; for (int j = 0; j < 16; j++) { float xx = cx - 22 + 44 * H01(j + sd * 13); fp.Color = new SKColor(255, 255, 255, (byte)(140 + 80 * MathF.Sin(t * 5 + j))); c.DrawCircle(P(xx, surf - 1 + 1.2f * MathF.Sin(t * 6 + j)), U(1 + 1.4f * H01(j + 2)), fp); }
                Bubbles(cx - 4, cx + 4, surf - 2, 125, 6, sd * 50, 40, 1f, 180);
            }
            break;
        case "helixpair":
            float hpTop = Math.Min(S("cpu.temp", 168), S("gpu.temp", 168));
            foreach (var (col, ph) in new[] { (new SKColor(255, 210, 80), 0f), (new SKColor(255, 140, 50), MathF.PI) })
            {
                using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                for (int j = 0; j < 9; j++)
                {
                    float k = (t * .22f + j / 9f) % 1f, yy = 266 - (266 - hpTop) * k, a = (266 - yy) / 26f * MathF.PI * 2 + ph;
                    for (int tr = 0; tr < 5; tr++) { float a2 = a - tr * .13f; var q = P(190 + 45 * MathF.Cos(a2), yy + tr * .5f + 4 * MathF.Sin(a2)); float rr = U(3.6f * (1 - tr * .15f)); gp.Shader = SKShader.CreateRadialGradient(q, rr, new[] { Palette.Mix(col, SKColors.White, .6).WithAlpha((byte)((MathF.Sin(a) > 0 ? 240 : 100) * (1 - tr * .18f))), col.WithAlpha(0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, rr, gp); }
                }
            }
            break;
        case "galileo":
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                c.Save(); c.ClipRect(new SKRect(P(cx - 22, 118).X, P(cx - 22, 118).Y, P(cx + 22, 268).X, P(cx + 22, 268).Y));
                using var cp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.6f), Color = new SKColor(200, 235, 255, 70), BlendMode = SKBlendMode.Plus };
                for (int i = 0; i < 10; i++) { using var pth = new SKPath(); float y0 = 120 + i * 15; for (float ux = cx - 22; ux <= cx + 22; ux += 1.5f) { var q = P(ux, y0 + 4 * MathF.Sin(ux * .3f + t * 2.2f + i)); if (ux == cx - 22) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, cp); }
                c.Restore();
                Bubbles(cx - 16, cx + 16, 266, 122, 10, sd * 23, 25, 1.4f, 170);
                using var glp = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(P(0, 118 + ((t * 50) % 150)), P(0, 138 + ((t * 50) % 150)), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp) };
                c.DrawRect(new SKRect(P(cx - 22, 118).X, P(cx - 22, 118).Y, P(cx + 22, 268).X, P(cx + 22, 268).Y), glp);
            }
            break;
        case "condenser":
            foreach (var (cx, col, sd) in new[] { (118f, new SKColor(255, 220, 120), 1), (262f, new SKColor(255, 200, 120), 2) })
            {
                Parts(cx + 40, 146, -30, -10, 0, 4, 8, sd * 5, 1.4f, 3, 9, 160, new SKColor(240, 240, 248), 2);
                using var dp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                for (int j = 0; j < 5; j++) { float k = (t * .3f + j / 5f) % 1f, yy = 125 + 120 * k, a = k * 7 * 6.28f; var q = P(cx + 16 * MathF.Cos(a), yy + 3 * MathF.Sin(a)); dp.Shader = SKShader.CreateRadialGradient(q, U(3.5f), new[] { col.WithAlpha(230), col.WithAlpha(0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, U(3.5f), dp); }
                float dk = (t * .9f + sd * .3f) % 1f; using var drp = new SKPaint { IsAntialias = true, Color = new SKColor(230, 240, 255, (byte)(230 * (1 - dk))) };
                c.DrawCircle(P(cx - 40 + 6 * dk, 252 + 30 * dk * dk), U(1.6f), drp);
            }
            break;
        case "ice":
            foreach (var (cx, surf0, sd) in new[] { (118f, 180.6f, 1), (262f, 176f, 2) })
            {
                float surf = S(K(sd), surf0);
                using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(230, 245, 255, 230) };
                using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
                for (int i = 0; i < 3; i++) { float k = (t * .7f + i / 3f + sd * .2f) % 1f, dx = cx - 12 + 12 * i; if (k < .4f) c.DrawCircle(P(dx, 187 + 6 * (k / .4f)), U(1.2f), dp); else { float q = (k - .4f) / .6f; rp.Color = new SKColor(255, 255, 255, (byte)(180 * (1 - q))); var o = P(dx, 194); c.DrawOval(o.X, o.Y, U(2 + 9 * q), U(.6f + 2 * q), rp); } }
                Parts(cx, 125, 0, -15, 0, 40, 10, sd * 9, 3f, 8, 18, 90, new SKColor(220, 240, 255));
                Parts(cx, 128, 0, 20, 0, 50, 6, sd * 19, 3f, 6, 14, 70, new SKColor(220, 240, 255));
                for (int i = 0; i < 6; i++) { float lf = 3f + H01(i), k = ((t + H01(i + 4 + sd) * lf) % lf) / lf, side = i % 2 == 0 ? -1 : 1, dx = cx + side * (31 + 1.5f * H01(i)), dy = 140 + 140 * k * k; using var tr = new SKPaint { IsAntialias = true, StrokeWidth = U(.4f), Color = new SKColor(230, 245, 255, 70) }; c.DrawLine(P(dx, 140), P(dx, dy), tr); c.DrawCircle(P(dx, dy), U(1f), dp); }
                Bubbles(cx - 26, cx + 26, 278, 192, 8, sd * 3, 22, 1.5f);
            }
            break;
        case "cryotanks":
        {
            float[] xs = { 101, 190, 278 };
            for (int i = 0; i < 3; i++)
            {
                bool on = ((t * .5f + i * .33f) % 1f) < .35f;
                if (on) foreach (float side in new[] { -1f, 1f }) Parts(xs[i] + side * 6, 103, side * 45, -12, 0, 2, 12, i * 13 + (int)side * 3 + 5, .9f, 2, 12, 210, new SKColor(230, 242, 255), 2.5f);
                using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.35f), StrokeCap = SKStrokeCap.Round, Color = new SKColor(240, 250, 255, 200) };
                float grow = .3f + .2f * MathF.Sin(t * .4f + i);
                for (int j = 0; j < 14; j++) { float cx = xs[i] - 26 + 52 * H01(j + i * 17), cy = 298 - 180 * grow * H01(j + 5 + i), rr = 1.5f + 2.2f * H01(j + 9); for (int k = 0; k < 6; k++) { float a = k * MathF.PI / 3 + j; c.DrawLine(P(cx, cy), P(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr), fr); } }
                Glints(xs[i] - 28, xs[i] + 28, 130, 298, 6, i * 7, SKColors.White);
            }
            Parts(190, 300, 0, -6, 0, 240, 14, 41, 3f, 10, 26, 100, new SKColor(215, 235, 255));
            break;
        }
        case "doublewall":
        {
            using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            foreach (var (gx, up, col) in new[] { (145.6f, true, new SKColor(255, 150, 60)), (236f, true, new SKColor(255, 150, 60)), (178f, false, new SKColor(255, 230, 100)), (202f, false, new SKColor(255, 230, 100)) })
                for (int j = 0; j < 6; j++) { float k = (t * .35f + j / 6f + gx * .01f) % 1f, yy = up ? 268 - 100 * k : 168 + 100 * k; var q = P(gx + 2 * MathF.Sin(t * 3 + j), yy); gp.Shader = SKShader.CreateRadialGradient(q, U(3), new[] { Palette.Mix(col, SKColors.White, .5).WithAlpha(220), col.WithAlpha(0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, U(3), gp); }
            break;
        }
            case "flask":
                foreach (var (cx, f, h, sd) in new[] { (118f, ft("cpu.temp"), hc, 1), (262f, ft("gpu.temp"), hg, 2) })
                {
                    float surf = 244 - 99 * f;
                    Bubbles(cx - 45, cx + 45, 244, surf, 6 + (int)(20 * h), sd * 30, 30 + 30 * h, 3.6f, 200, yy => Math.Max(6, 7 + (yy - 118) * .33f));
                    Steam(cx, 104, -75, 4 + (int)(10 * h), sd * 13, 26, (byte)(40 + 110 * h), 6);
                    if (h > .4f) Parts(cx, 106, 0, -40, 0, 3, 6, sd * 77, .7f, 2, 7, (byte)(200 * (h - .4f) / .6f), SKColors.White, 1.2f);
                }
                break;
            case "res":
                foreach (var (cx, f, ld, sd) in new[] { (122f, ft("cpu.temp"), cl, 1), (258f, ft("gpu.temp"), gl, 2) })
                {
                    float surf = 249 - 155 * f; if (surf > 240) continue;
                    using var sw = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, U(.7f)), StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 110) };
                    for (int k = 0; k < 7; k++)
                    {
                        float yy = surf + 8 + (244 - surf - 8) * k / 6f, ang = (t * (120 + 260 * ld) + k * 47 + sd * 90) % 360;
                        var a = P(cx - 21, yy - 3.5f); var b = P(cx + 21, yy + 3.5f); c.DrawArc(new SKRect(a.X, a.Y, b.X, b.Y), ang, 110, false, sw);
                    }
                    Bubbles(cx - 4, cx + 4, 248, surf + 2, 8 + (int)(10 * ld), sd * 50, 40 + 40 * ld, 2.2f);
                }
                break;
            case "ln2":
                Boil(172, 108, 48, 7, 26, 3);
                Steam(172, 104, -60, 10, 9, 24, 110, 70);
                foreach (float side in new[] { -1f, 1f }) Parts(172 + side * 46, 110, side * 25, 150, 40, 10, 14, (int)(side * 9 + 20), 2.6f, 5, 24, 150, Mist);
                Parts(172, 278, 0, -6, 0, 200, 14, 61, 3f, 12, 30, 110, Mist);
                break;
            case "icebath":
            {
                float[] cubes = { 101, 140, 173, 207, 240, 276 };
                using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, U(.5f)) };
                for (int i = 0; i < cubes.Length; i++)
                    for (int k = 0; k < 2; k++)
                    {
                        float q = (t * .55f + H01(i) + k * .5f) % 1f; var o = P(cubes[i], 161); rp.Color = new SKColor(220, 245, 255, (byte)(200 * (1 - q)));
                        c.DrawOval(o.X, o.Y, U(6 + 20 * q), U(1.5f + 4 * q), rp);
                    }
                using var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.7f, U(.4f)), Color = new SKColor(255, 255, 255, 110) };
                for (int k = 0; k < 4; k++) { using var pth = new SKPath(); for (float ux = 84; ux <= 294; ux += 2) { var q = P(ux, 165 + k * 22 + 2 * MathF.Sin(ux * .08f + t * 2.4f + k)); if (ux == 84) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, sh); }
                Bubbles(90, 290, 262, 166, 18, 5, 22, 1.5f, 150);
                Parts(189, 150, 0, -30, 0, 200, 16, 7, 3f, 8, 24, 70, new SKColor(220, 240, 255));
                Glints(84, 294, 160, 255, 14, 9, SKColors.White);
                break;
            }
            case "impeller":
            {
                var o = P(187, 191); float spd = 1.2f + 5.5f * cl;
                using var sp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = Math.Max(.8f, U(.8f)) };
                using var sg = SKShader.CreateRadialGradient(o, U(90), new[] { new SKColor(150, 230, 255, 0), new SKColor(150, 230, 255, 150) }, SKShaderTileMode.Clamp); sp.Shader = sg;
                for (int i = 0; i < 18; i++)
                {
                    using var pth = new SKPath(); float a0 = i / 18f * MathF.PI * 2 + t * spd;
                    for (int k = 0; k <= 20; k++) { float rr = 88 - k * 3.4f, a = a0 + k * .09f; var q = new SKPoint(o.X + MathF.Cos(a) * U(rr), o.Y + MathF.Sin(a) * U(rr)); if (k == 0) pth.MoveTo(q); else pth.LineTo(q); }
                    c.DrawPath(pth, sp);
                }
                using var bs = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, U(.45f)), Color = new SKColor(255, 255, 255, 200) };
                for (int i = 0; i < 26; i++) { float k = (t * .5f + H01(i)) % 1f, rr = 85 * (1 - k), a = H01(i + 9) * 6.28f + t * spd + k * 3; c.DrawCircle(o.X + MathF.Cos(a) * U(rr), o.Y + MathF.Sin(a) * U(rr), U(1 + 1.6f * H01(i + 3)), bs); }
                break;
            }
            case "hptower":
            {
                c.Save(); c.ClipRect(Rect(109, 102, 264, 250));
                for (int k = 0; k < 4; k++)
                {
                    float q = (t * .45f + k * .25f) % 1f, yy = 250 - 150 * q; var a = P(0, yy - 10); var b = P(0, yy + 10);
                    using var hs = SKShader.CreateLinearGradient(a, b, new[] { new SKColor(255, 110, 30, 0), new SKColor(255, 110, 30, (byte)(130 * hc * MathF.Sin(MathF.PI * q))), new SKColor(255, 110, 30, 0) }, SKShaderTileMode.Clamp);
                    using var hp = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = hs };
                    c.DrawRect(new SKRect(P(109, 0).X, a.Y, P(264, 0).X, b.Y), hp);
                }
                c.Restore();
                using var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, U(.6f)), Color = new SKColor(255, 220, 190, (byte)(70 * hc)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(.6f)) };
                for (int i = 0; i < 9; i++) { using var pth = new SKPath(); float bx = 115 + i * 18; for (float uy = 100; uy >= 64; uy -= 1.5f) { var q = P(bx + 3 * MathF.Sin(uy * .25f + t * 6 + i), uy); if (uy == 100) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, sh); }
                foreach (float px in new[] { 155f, 169f, 183f, 196f }) Steam(px, 90, -40, (int)(5 * hc), (int)px, 12, 110, 3);
                break;
            }
            case "glassrad":
            {
                using var fp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                foreach (var (x0, f, sp, sd) in new[] { (62f, ft("cpu.temp"), cl, 1), (199f, ft("gpu.temp"), gl, 2) })
                {
                    float x1 = x0 + 6 + (sd == 1 ? 116 : 115) * f;
                    for (int i = 0; i < 9; i++)
                    {
                        float k = (t * (.25f + .7f * sp) + i / 9f) % 1f, ux = x0 + (x1 - x0) * k; var q = P(ux, 139);
                        using var gsh = SKShader.CreateRadialGradient(q, U(4), new[] { new SKColor(255, 255, 255, 220), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp); fp.Shader = gsh;
                        c.DrawOval(q.X, q.Y, U(4), U(1.6f), fp);
                    }
                }
                using var ap = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, U(.5f)) };
                foreach (var (cx, sd) in new[] { (101f, 0), (189f, 1), (278f, 2) })
                    for (int k = 0; k < 3; k++) { float q = (t * (.4f + .6f * cl) + k / 3f + sd * .2f) % 1f; var o = P(cx, 208); ap.Color = new SKColor(180, 230, 255, (byte)(120 * (1 - q))); c.DrawCircle(o, U(28 + 26 * q), ap); }
                break;
            }
            case "cryochamber":
            {
                c.Save(); c.ClipRect(Rect(126, 86, 257, 286));
                using var fp = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(6)) };
                for (int i = 0; i < 16; i++) { float a = t * (.8f + .4f * H01(i)) + i * .9f, yy = 100 + 180 * H01(i + 5) + 6 * MathF.Sin(t + i); fp.Color = new SKColor(220, 240, 255, (byte)(55 + 45 * MathF.Sin(a))); c.DrawCircle(P(191 + MathF.Cos(a) * 52, yy + MathF.Sin(a) * 6), U(14 + 8 * H01(i + 2)), fp); }
                c.Restore();
                Glints(130, 252, 95, 280, 20, 4, new SKColor(220, 245, 255));
                Parts(191, 282, 0, 8, 0, 120, 16, 33, 3f, 10, 28, 120, Mist);
                break;
            }
            case "ramliquid":
            {
                float[] cxs = { 115, 165, 214, 264 };
                for (int i = 0; i < 4; i++) Bubbles(cxs[i] - 12, cxs[i] + 12, 172, 149, 6, i * 9, 18, 1.4f);
                break;
            }
            case "chiller":
            {
                float surf = 251 - 141 * ft("cpu.temp");
                Bubbles(240, 295, 250, surf + 2, 14, 3, 38, 2.6f);
                var pts = new List<SKPoint>(); for (int k = 0; k < 8; k++) { float yy = 122 + k * 17; pts.Add(P(k % 2 == 0 ? 80 : 198, yy)); pts.Add(P(k % 2 == 0 ? 198 : 80, yy + 8)); }
                using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                for (int j = 0; j < 3; j++)
                {
                    float pos = ((t * (.15f + .4f * cl) + j / 3f) % 1f) * (pts.Count - 1); int i0 = (int)pos; float f = pos - i0; var a = pts[i0]; var b = pts[Math.Min(i0 + 1, pts.Count - 1)]; var q = new SKPoint(a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f);
                    using var gsh = SKShader.CreateRadialGradient(q, U(9), new[] { new SKColor(170, 240, 255, 230), new SKColor(80, 200, 255, 0) }, SKShaderTileMode.Clamp); gp.Shader = gsh; c.DrawCircle(q, U(9), gp);
                }
                using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(235, 248, 255, 220) };
                using var tr = new SKPaint { IsAntialias = true, StrokeWidth = Math.Max(.8f, U(.5f)), Color = new SKColor(230, 245, 255, 80) };
                for (int i = 0; i < 12; i++)
                {
                    float lf = 3f + 2 * H01(i), k = ((t + H01(i + 4) * lf) % lf) / lf, dx = 62 + 255 * H01(i * 7 + 1), dy = 103 + 150 * k * k;
                    if (dx > 76 && dx < 205 && dy > 112) continue;
                    c.DrawLine(P(dx, 103), P(dx, dy), tr); c.DrawCircle(P(dx, dy), U(1.2f), dp);
                }
                break;
            }
            case "cryodewar":
            {
                foreach (float side in new[] { -1f, 1f }) Parts(157 + side * 3, 117, side * 55, -45, 0, 3, 16, (int)(side * 5 + 40), 1.1f, 3, 15, 200, new SKColor(225, 240, 255), 3);
                Steam(157, 110, -60, 10, 4, 24, 120, 8);
                float grow = .55f + .25f * MathF.Sin(t * .35f), fy = 292 - 150 * grow;
                c.Save(); c.ClipRect(Rect(121, 128, 207, 292));
                using var fsh = SKShader.CreateLinearGradient(P(0, fy), P(0, 292), new[] { new SKColor(235, 248, 255, 0), new SKColor(235, 248, 255, 120), new SKColor(245, 252, 255, 190) }, new[] { 0f, .35f, 1f }, SKShaderTileMode.Clamp);
                using var fg = new SKPaint { Shader = fsh }; c.DrawRect(Rect(121, fy, 207, 292), fg);
                using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.7f, U(.3f)), Color = new SKColor(255, 255, 255, 170), StrokeCap = SKStrokeCap.Round };
                for (int i = 0; i < 22; i++)
                {
                    float cx = 124 + 80 * H01(i + 3), cy = fy + 8 + (292 - fy) * H01(i + 8), rr = 1.5f + 2.5f * H01(i + 5); if (cy > 290) continue;
                    for (int k = 0; k < 6; k++) { float a = k * MathF.PI / 3 + i; c.DrawLine(P(cx, cy), P(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr), fr); }
                }
                c.Restore();
                Glints(120, 208, 140, 292, 12, 11, SKColors.White);
                Parts(165, 292, 0, 6, 0, 120, 12, 71, 3f, 8, 22, 110, Mist);
                break;
            }
            case "gpuglass":
            {
                var path = new[] { (81f, 147f), (300f, 147f), (300f, 183f), (82f, 183f), (82f, 211f), (304f, 211f) };
                float[] segs = new float[path.Length]; float tot = 0; for (int i = 1; i < path.Length; i++) { tot += MathF.Abs(path[i].Item1 - path[i - 1].Item1) + MathF.Abs(path[i].Item2 - path[i - 1].Item2); segs[i] = tot; }
                SKPoint At(float d) { for (int i = 1; i < path.Length; i++) if (d <= segs[i]) { float f = (d - segs[i - 1]) / (segs[i] - segs[i - 1]); return P(path[i - 1].Item1 + (path[i].Item1 - path[i - 1].Item1) * f, path[i - 1].Item2 + (path[i].Item2 - path[i - 1].Item2) * f); } return P(path[^1].Item1, path[^1].Item2); }
                using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                for (int j = 0; j < 22; j++)
                {
                    float d = (t * (50 + 130 * gl) + j * tot / 22f) % tot; var q = At(d); bool pulse = j % 5 == 0;
                    using var gsh = SKShader.CreateRadialGradient(q, U(pulse ? 9 : 4), new[] { new SKColor(220, 255, 220, pulse ? (byte)240 : (byte)170), new SKColor(80, 255, 120, 0) }, SKShaderTileMode.Clamp); gp.Shader = gsh; c.DrawCircle(q, U(pulse ? 9 : 4), gp);
                }
                break;
            }
            case "twinpots":
                foreach (var (cx, rx, sd) in new[] { (123f, 34f, 1), (258f, 33f, 2) })
                {
                    Boil(cx, 132, rx, 6.5f, 18, sd * 9);
                    Steam(cx, 126, -55, 8, sd * 3, 20, 110, 40);
                    foreach (float side in new[] { -1f, 1f }) Parts(cx + side * rx, 134, side * 18, 115, 30, 8, 9, sd * 20 + (int)side * 3 + 5, 2.6f, 4, 20, 150, Mist);
                }
                Parts(190, 255, 0, -5, 0, 180, 16, 88, 3f, 12, 30, 110, Mist);
                break;
            case "dryice":
                Boil(174, 158, 85, 5, 22, 13);
                Parts(174, 166, 0, 105, 25, 170, 14, 17, 3f, 6, 22, 90, Mist);
                Parts(174, 274, 0, -4, 0, 230, 8, 29, 3.5f, 10, 26, 70, Mist);
                break;
        }
    }

    // ------------------------------------------------------------ live wave cap on a baked liquid
    private static readonly Dictionary<(SKImage, int), (float Top, (float, float)[] Runs)> surfCache = new();
    /// <summary>Top of the liquid in frame k of a baked strip (fraction of the frame height, 1 = empty) and the
    /// liquid columns just below it (fractions of the width) – one per glass when a slot spans several.</summary>
    public static (float Top, (float, float)[] Runs) SurfaceOf(SKImage strip, int k, int steps)
    {
        if (surfCache.TryGetValue((strip, k), out var v)) return v;
        var res = (1f, Array.Empty<(float, float)>());
        using (var pm = strip.PeekPixels())
            if (pm != null)
            {
                int fh = strip.Height / steps, y0 = k * fh, w = strip.Width;
                bool Op(int x, int y) => pm.GetPixelColor(x, y).Alpha > 140;
                for (int yy = 0; yy < fh; yy++)
                {
                    int hits = 0; for (int x = 0; x < w; x += 2) if (Op(x, y0 + yy)) hits++;
                    if (hits * 2 < w * .08f) continue;
                    int ry = y0 + Math.Min(fh - 1, yy + Math.Max(2, fh / 40));
                    var runs = new List<(float, float)>(); int start = -1;
                    for (int x = 0; x <= w; x++)
                    {
                        bool o = x < w && Op(x, ry);
                        if (o && start < 0) start = x;
                        if (!o && start >= 0) { if (x - start > w * .04f) runs.Add((start / (float)w, x / (float)w)); start = -1; }
                    }
                    res = (yy / (float)fh, runs.ToArray()); break;
                }
            }
        return surfCache[(strip, k)] = res;
    }
    private static readonly SKBitmap px1 = new(1, 1, SKColorType.Rgba8888, SKAlphaType.Premul);
    /// <summary>The liquid's colour as drawn: the middle of the frame, low down, through the same colour filter.</summary>
    public static SKColor Sample(SKImage strip, SKRect frame, SKColorFilter? cf)
    {
        lock (px1)
        {
            using var cv = new SKCanvas(px1); cv.Clear(SKColors.Transparent);
            var src = new SKRect(frame.MidX - 2, frame.Top + frame.Height * .82f, frame.MidX + 2, frame.Top + frame.Height * .82f + 4);
            using var p = new SKPaint { ColorFilter = cf }; cv.DrawImage(strip, src, new SKRect(0, 0, 1, 1), p);
            var col = px1.GetPixel(0, 0); return col.Alpha < 40 ? new SKColor(255, 170, 60) : col.WithAlpha(255);
        }
    }
    /// <summary>Waves on the surface: the liquid frame, shifted up, shows through a wavy band above the surface.</summary>
    public static void WaveCap(SKCanvas c, SKImage strip, SKRect src, SKRect dst, float surfY, (float, float)[] runs, float s, float time, float amount, SKPaint lp, int seed)
    {
        for (int i = 0; i < runs.Length; i++)
            WaveRun(c, strip, src, dst, surfY, dst.Left + dst.Width * runs[i].Item1, dst.Left + dst.Width * runs[i].Item2, s, time, amount, lp, seed + i * 7);
    }
    private static void WaveRun(SKCanvas c, SKImage strip, SKRect src, SKRect dst, float surfY, float rl, float rr, float s, float time, float amount, SKPaint lp, int seed)
    {
        float amp = Math.Min((2.2f + 1.6f * amount) * s, (rr - rl) * .08f), depth = 6 * s, inset = (rr - rl) * .03f;
        float slosh = MathF.Sin(time * 1.9f + seed * .8f);
        using var path = new SKPath(); using var top = new SKPath();
        float x0 = rl + inset, x1 = rr - inset, cx = (rl + rr) / 2;
        for (float x = x0; x <= x1 + .01f; x += Math.Max(1, s))
        {
            float u = (x - rl) / s;
            float y = surfY + amp * (MathF.Sin(u * .14f + time * 3.6f + seed) * .7f + .3f * MathF.Sin(u * .33f - time * 4.6f)) + (x - cx) / (x1 - x0) * amp * 2.2f * slosh;
            if (x == x0) { path.MoveTo(x, y); top.MoveTo(x, y); } else { path.LineTo(x, y); top.LineTo(x, y); }
        }
        path.LineTo(x1, surfY + amp + depth); path.LineTo(x0, surfY + amp + depth); path.Close();
        c.Save(); c.ClipPath(path, antialias: true);
        var d2 = dst; d2.Offset(0, -(amp * 2 + depth)); using (var wp = new SKPaint { FilterQuality = SKFilterQuality.High, ColorFilter = lp.ColorFilter }) c.DrawImage(strip, src, d2, wp);
        c.Restore();
        using var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1, .9f * s), Color = new SKColor(255, 255, 255, 170) };
        c.DrawPath(top, hl);
    }
}
