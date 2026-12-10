using System.Diagnostics;
using System.Text.Json;
using SkiaSharp;
using Vitra.Render;

// Drafts of new effects and animations for NemeSIS Sentinel (not in the app). 1080x1920, 30 fps, cut to a beat grid.
// args: out.mp4 beats.json songStartBar [--stills v1,v2,...]
const int W = 1080, H = 1920, FPS = 30;
string outFile = args[0];
var bj = JsonDocument.Parse(File.ReadAllText(args[1])).RootElement;
float[] beats = bj.GetProperty("beats").EnumerateArray().Select(e => (float)e.GetDouble()).ToArray();
float[] kick = bj.GetProperty("kick").EnumerateArray().Select(e => (float)e.GetDouble()).ToArray();
float[] energy = bj.GetProperty("energy").EnumerateArray().Select(e => (float)e.GetDouble()).ToArray();
int bar0 = int.Parse(args[2]);
var stills = args.SkipWhile(a => a != "--stills").Skip(1).FirstOrDefault()?.Split(',').Select(float.Parse).ToArray();

SKColor gold = new(0xFF, 0xC4, 0x3D), white = new(0xF4, 0xF6, 0xFA), soft = new(0xA8, 0xB0, 0xC0), cyan = new(0x4D, 0xE8, 0xFF);
float Bar(int n) => beats[Math.Clamp(n * 4, 0, beats.Length - 1)];
float S0 = Bar(bar0);
const int introBars = 2, conceptBars = 3, outroBars = 3;
var concepts = new (string Title, string Sub, Action<SKCanvas, float, float, float> Draw)[]
{
    ("TESLA ARCS", "from 85 % load, lightning jumps between the tubes", Tesla),
    ("HEAT SHIMMER", "hot air wobbles above the glass, embers rise", Shimmer),
    ("RIPPLES", "every value change drops into the liquid", Ripples),
    ("ROLLING BOIL", "above 90 °C it boils, the cap rattles", Boil),
    ("ICE SHATTER", "cold to hot: the frost cracks and bursts off", Shatter),
    ("DYE MIX", "temperature colour drips in and swirls", Dye),
    ("FLIP NUMBERS", "split-flap digits flip on every change", Flip),
    ("HUD SCANNER", "sci-fi rings, sweep and target brackets", Hud),
    ("MUSIC REACTIVE", "the tubes dance to your system audio", Audio),
    ("BOOT SEQUENCE", "power-on: scan, fill one by one, count up", Boot),
    ("HOLO GLITCH", "hologram tubes glitch on load spikes", Holo),
    ("ORBIT NETWORK", "a planet with download and upload in orbit", Orbit),
};
float tC0 = Bar(bar0 + introBars) - S0;
float ConceptStart(int i) => Bar(bar0 + introBars + i * conceptBars) - S0;
float tOut = ConceptStart(concepts.Length), tEnd = Bar(bar0 + introBars + concepts.Length * conceptBars + outroBars) - S0;

// ---------------------------------------------------------------- helpers
float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
float Smooth(float v) { v = Clamp01(v); return v * v * (3 - 2 * v); }
float Hash(int i) { uint x = (uint)i * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u; x = (x >> 22) ^ x; return (x & 0xFFFFFF) / (float)0x1000000; }
int BeatAt(float s) { int i = Array.BinarySearch(beats, s); if (i < 0) i = ~i - 1; return Math.Clamp(i, 0, beats.Length - 1); }
float Pulse(float s, float decay = 7) { int i = BeatAt(s); float d = s - beats[i]; return d < 0 ? 0 : MathF.Exp(-d * decay) * (.55f + .45f * kick[i]); }
float Energy(float s) => energy[Math.Clamp((int)(s * FPS), 0, energy.Length - 1)];
SKColor Mix(SKColor a, SKColor b, float k) { k = Clamp01(k); return new SKColor((byte)(a.Red + (b.Red - a.Red) * k), (byte)(a.Green + (b.Green - a.Green) * k), (byte)(a.Blue + (b.Blue - a.Blue) * k), (byte)(a.Alpha + (b.Alpha - a.Alpha) * k)); }
SKColor TempCol(float temp)
{
    var stops = new (float T, SKColor C)[] { (20, new SKColor(0x3A, 0x9B, 0xFF)), (45, new SKColor(0x2E, 0xE6, 0xA6)), (65, new SKColor(0xFF, 0xC4, 0x3D)), (80, new SKColor(0xFF, 0x7A, 0x2E)), (92, new SKColor(0xFF, 0x30, 0x40)) };
    if (temp <= stops[0].T) return stops[0].C;
    for (int i = 1; i < stops.Length; i++) if (temp <= stops[i].T) return Mix(stops[i - 1].C, stops[i].C, (temp - stops[i - 1].T) / (stops[i].T - stops[i - 1].T));
    return stops[^1].C;
}

void Text(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, float a = 1, float spacing = 0, bool glow = false)
{
    if (a <= 0) return;
    using var p = new SKPaint { Typeface = tf, TextSize = size, Color = col.WithAlpha((byte)(col.Alpha * Clamp01(a))), IsAntialias = true, SubpixelText = true };
    float w = p.MeasureText(s) + spacing * (s.Length - 1), cx = x - w / 2;
    using var g = glow ? new SKPaint { Typeface = tf, TextSize = size, Color = col.WithAlpha((byte)(170 * Clamp01(a))), IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * .18f) } : null;
    foreach (char ch in s) { string t1 = ch.ToString(); if (g != null) c.DrawText(t1, cx, y, g); c.DrawText(t1, cx, y, p); cx += p.MeasureText(t1) + spacing; }
}
void Glow(SKCanvas c, float x, float y, float r, SKColor col, float a)
{
    if (a <= 0) return;
    using var p = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), r, new[] { col.WithAlpha((byte)(255 * Clamp01(a))), col.WithAlpha(0) }, SKShaderTileMode.Clamp), BlendMode = SKBlendMode.Plus };
    c.DrawCircle(x, y, r, p);
}
void Background(SKCanvas c, float v, SKColor tint)
{
    using (var p = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(W / 2, H * .5f), H * .8f, new[] { Mix(new SKColor(8, 9, 14), tint, .10f), new SKColor(1, 1, 3) }, SKShaderTileMode.Clamp) }) c.DrawRect(0, 0, W, H, p);
    using var sp = new SKPaint { IsAntialias = true };
    for (int i = 0; i < 140; i++)
    {
        float x = Hash(i) * W, y = (Hash(i + 999) * H + v * (6 + 20 * Hash(i + 5))) % H, tw = .35f + .65f * MathF.Abs(MathF.Sin(v * (.6f + Hash(i + 3)) + i));
        sp.Color = white.WithAlpha((byte)(60 * tw * Hash(i + 7))); c.DrawCircle(x, y, .8f + 1.6f * Hash(i + 11), sp);
    }
}
// glass capsule with liquid; returns the surface y
float Tube(SKCanvas c, SKRect r, float level, SKColor liq, float t, float wave = 3, bool cap = true, Func<float, float>? surface = null, float liquidAlpha = 1)
{
    float rad = r.Width / 2, top = r.Top + r.Width * .25f, bottom = r.Bottom - r.Width * .12f;
    float sy = bottom - Clamp01(level) * (bottom - top);
    using var clip = new SKPath(); clip.AddRoundRect(r, rad, rad);
    c.Save(); c.ClipPath(clip, antialias: true);
    using (var p = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, 0), new SKPoint(r.Right, 0), new[] { new SKColor(255, 255, 255, 26), new SKColor(255, 255, 255, 6), new SKColor(255, 255, 255, 20) }, SKShaderTileMode.Clamp) }) c.DrawRect(r, p);
    using (var path = new SKPath())
    {
        path.MoveTo(r.Left - 2, r.Bottom + 2);
        for (float x = r.Left - 2; x <= r.Right + 2; x += 4) path.LineTo(x, sy + (surface?.Invoke(x) ?? wave * MathF.Sin(x * .045f + t * 4.2f) + wave * .5f * MathF.Sin(x * .09f - t * 3)));
        path.LineTo(r.Right + 2, r.Bottom + 2); path.Close();
        using var p = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, sy), new SKPoint(0, r.Bottom), new[] { Mix(liq, SKColors.White, .25f).WithAlpha((byte)(235 * liquidAlpha)), liq.WithAlpha((byte)(225 * liquidAlpha)), Mix(liq, SKColors.Black, .45f).WithAlpha((byte)(235 * liquidAlpha)) }, new[] { 0, .25f, 1 }, SKShaderTileMode.Clamp) };
        c.DrawPath(path, p);
        using var inner = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, 0), new SKPoint(r.Right, 0), new[] { liq.WithAlpha(0), Mix(liq, SKColors.White, .5f).WithAlpha((byte)(70 * liquidAlpha)), liq.WithAlpha(0) }, SKShaderTileMode.Clamp) };
        c.DrawPath(path, inner);
        using var line = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = Mix(liq, SKColors.White, .7f).WithAlpha((byte)(200 * liquidAlpha)) };
        using var sl = new SKPath(); bool first = true;
        for (float x = r.Left; x <= r.Right; x += 4) { float yy = sy + (surface?.Invoke(x) ?? wave * MathF.Sin(x * .045f + t * 4.2f) + wave * .5f * MathF.Sin(x * .09f - t * 3)); if (first) { sl.MoveTo(x, yy); first = false; } else sl.LineTo(x, yy); }
        c.DrawPath(sl, line);
    }
    using (var hl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, 0), new SKPoint(r.Left + r.Width * .3f, 0), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 70), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp) })
        c.DrawRect(r.Left + r.Width * .08f, r.Top + rad * .6f, r.Width * .22f, r.Height - rad * 1.2f, hl);
    using (var hl2 = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 45) }) c.DrawRect(r.Right - r.Width * .14f, r.Top + rad, r.Width * .04f, r.Height - rad * 2, hl2);
    c.Restore();
    using (var o = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = new SKColor(255, 255, 255, 80) }) c.DrawRoundRect(r, rad, rad, o);
    if (cap)
    {
        foreach (var (y0, hh) in new[] { (r.Top - 14f, 34f), (r.Bottom - 20f, 34f) })
        {
            var cr = new SKRect(r.Left - 8, y0, r.Right + 8, y0 + hh);
            using var p = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cr.Left, 0), new SKPoint(cr.Right, 0), new[] { new SKColor(70, 74, 84), new SKColor(200, 205, 215), new SKColor(110, 115, 128), new SKColor(50, 53, 60) }, new[] { 0, .3f, .7f, 1 }, SKShaderTileMode.Clamp) };
            c.DrawRoundRect(cr, 8, 8, p);
        }
    }
    return sy;
}
void Readout(SKCanvas c, string s, SKColor col, float a = 1) => Text(c, s, W / 2, 1790, 40, col, Fonts.Exo, a, 2);

// ---------------------------------------------------------------- 1 Tesla arcs
void Bolt(SKCanvas c, SKPoint a, SKPoint b, int seed, float amp, SKColor col, float alpha)
{
    var pts = new List<SKPoint> { a }; int n = 16;
    float dx = b.X - a.X, dy = b.Y - a.Y, len = MathF.Sqrt(dx * dx + dy * dy), nx = -dy / len, ny = dx / len;
    for (int i = 1; i < n; i++) { float k = i / (float)n, off = (Hash(seed * 31 + i) - .5f) * amp * MathF.Sin(k * MathF.PI) * 2; pts.Add(new SKPoint(a.X + dx * k + nx * off, a.Y + dy * k + ny * off)); }
    pts.Add(b);
    using var path = new SKPath(); path.AddPoly(pts.ToArray(), false);
    using var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 16, Color = col.WithAlpha((byte)(150 * alpha)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10), BlendMode = SKBlendMode.Plus, StrokeJoin = SKStrokeJoin.Round };
    using var core = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3.5f, Color = SKColors.White.WithAlpha((byte)(255 * alpha)), StrokeJoin = SKStrokeJoin.Round };
    c.DrawPath(path, g); c.DrawPath(path, core);
    // a branch
    int bi = 4 + (int)(Hash(seed + 77) * 8); var bp = pts[bi];
    var bend = new SKPoint(bp.X + (Hash(seed + 5) - .5f) * 120, bp.Y - 40 - Hash(seed + 9) * 90);
    Bolt2(c, bp, bend, seed + 13, col, alpha * .7f);
}
void Bolt2(SKCanvas c, SKPoint a, SKPoint b, int seed, SKColor col, float alpha)
{
    var pts = new List<SKPoint> { a }; for (int i = 1; i < 6; i++) { float k = i / 6f; pts.Add(new SKPoint(a.X + (b.X - a.X) * k + (Hash(seed + i) - .5f) * 30, a.Y + (b.Y - a.Y) * k + (Hash(seed + i + 40) - .5f) * 30)); } pts.Add(b);
    using var path = new SKPath(); path.AddPoly(pts.ToArray(), false);
    using var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 8, Color = col.WithAlpha((byte)(120 * alpha)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6), BlendMode = SKBlendMode.Plus };
    using var core = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = SKColors.White.WithAlpha((byte)(220 * alpha)) };
    c.DrawPath(path, g); c.DrawPath(path, core);
}
void Tesla(SKCanvas c, float u, float D, float S)
{
    float load = .35f + .64f * Smooth(u / (D * .45f)); bool on = load > .8f;
    var col = Mix(new SKColor(0x8A, 0x5C, 0xFF), cyan, Clamp01((load - .5f) * 3));
    float[] xs = { 290, 540, 790 }; var tops = new SKPoint[3];
    float flick = on ? (.6f + .4f * Hash((int)(S * 20))) : 0;
    if (on) Glow(c, 540, 700, 560, cyan, .10f * flick + .12f * Pulse(S));
    for (int i = 0; i < 3; i++)
    {
        var r = new SKRect(xs[i] - 72, 700, xs[i] + 72, 1560);
        Tube(c, r, load * (.8f + .07f * i) + .03f * MathF.Sin(S * 2 + i), col, S + i, 4);
        tops[i] = new SKPoint(xs[i], 686);
        // electrode ball
        using var ball = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(xs[i] - 8, 640), 34, new[] { new SKColor(240, 242, 250), new SKColor(110, 115, 130), new SKColor(40, 42, 50) }, SKShaderTileMode.Clamp) };
        c.DrawCircle(xs[i], 650, 30, ball); tops[i] = new SKPoint(xs[i], 650);
        if (on) Glow(c, xs[i], 650, 90, cyan, .35f * flick);
    }
    if (on)
    {
        int seed = (int)(S * 15);
        Bolt(c, tops[0], tops[1], seed, 70, cyan, flick);
        Bolt(c, tops[1], tops[2], seed + 500, 70, cyan, flick);
        if (Pulse(S) > .4f) Bolt(c, tops[0], tops[2] with { Y = tops[2].Y }, seed + 900, 160, new SKColor(0xB0, 0x8C, 0xFF), Pulse(S));
    }
    Readout(c, $"load {Math.Round(load * 100)} %", on ? cyan : soft);
}

// ---------------------------------------------------------------- 2 heat shimmer + embers
void Shimmer(SKCanvas c, float u, float D, float S)
{
    float temp = 70 + 22 * Smooth(u / (D * .4f)); var col = TempCol(temp); float hot = Clamp01((temp - 75) / 15);
    var r = new SKRect(410, 760, 670, 1600);
    Glow(c, 540, 1180, 520, col, .18f + .12f * hot);
    float sy = Tube(c, r, .78f, col, S, 5, cap: false);
    // shimmer: wavy translucent bands above the glass
    for (int k = 0; k < 9; k++)
    {
        float y0 = r.Top - 40 - k * 48 - (S * 60 % 48);
        float a = hot * (1 - Clamp01((r.Top - y0) / 480)) * .55f;
        using var path = new SKPath(); bool first = true;
        for (float x = r.Left - 40; x <= r.Right + 40; x += 6)
        {
            float yy = y0 + 9 * MathF.Sin(x * .05f + S * 5 + k) + 5 * MathF.Sin(x * .11f - S * 7);
            if (first) { path.MoveTo(x, yy); first = false; } else path.LineTo(x, yy);
        }
        using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 10, Color = Mix(col, SKColors.White, .5f).WithAlpha((byte)(60 * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6), BlendMode = SKBlendMode.Plus };
        c.DrawPath(path, p);
    }
    // embers
    using var ep = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
    for (int i = 0; i < 90; i++)
    {
        float life = 2.2f + Hash(i) * 1.6f, ph = (S + Hash(i + 50) * life) % life, k = ph / life;
        float x = r.Left + 20 + Hash(i + 100) * (r.Width - 40) + 40 * MathF.Sin(S * 2 + i) * k;
        float y = sy - k * 760;
        float a = hot * (1 - k) * (.6f + .4f * MathF.Sin(S * 20 + i));
        if (a <= 0) continue;
        var ec = Mix(new SKColor(0xFF, 0xE0, 0x80), new SKColor(0xFF, 0x30, 0x10), k);
        Glow(c, x, y, 14, ec, a * .6f);
        ep.Color = ec.WithAlpha((byte)(255 * a)); c.DrawCircle(x, y, 2.2f + 2.5f * Hash(i + 3), ep);
    }
    Readout(c, $"{Math.Round(temp)} °C", col);
}

// ---------------------------------------------------------------- 3 ripples
void Ripples(SKCanvas c, float u, float D, float S)
{
    var r = new SKRect(300, 820, 780, 1600);
    int b0 = BeatAt(S - u + .01f), bn = BeatAt(S);
    float level = .45f + .04f * Math.Max(0, bn - b0);
    var col = TempCol(40 + 4 * Math.Max(0, bn - b0));
    var impacts = new List<(float X, float T)>();
    for (int b = b0; b <= bn + 1 && b < beats.Length; b++) impacts.Add((r.Left + 90 + Hash(b) * (r.Width - 180), beats[b] + .32f));
    float Surf(float x)
    {
        float y = 2 * MathF.Sin(x * .04f + S * 3);
        foreach (var (ix, it) in impacts) { float dt = S - it; if (dt < 0 || dt > 2.5f) continue; float d = MathF.Abs(x - ix); y += 22 * MathF.Exp(-dt * 1.8f) * MathF.Exp(-MathF.Max(0, d - dt * 260) * .02f) * MathF.Sin(d * .07f - dt * 18) * (d < dt * 260 + 30 ? 1 : 0); }
        return y;
    }
    Glow(c, 540, 1250, 480, col, .12f);
    float sy = Tube(c, r, level, col, S, 0, cap: false, surface: Surf);
    using var dp = new SKPaint { IsAntialias = true };
    foreach (var (ix, it) in impacts)
    {
        float dt = S - it;
        if (dt < 0 && dt > -.32f) // falling drop
        {
            float k = 1 + dt / .32f; float y = 560 + (sy - 560) * k * k;
            dp.Color = Mix(col, SKColors.White, .4f); using var path = new SKPath();
            path.AddCircle(ix, y, 11); c.DrawPath(path, dp); Glow(c, ix, y, 40, col, .4f);
        }
        if (dt >= 0 && dt < .6f) // splash
        {
            for (int j = 0; j < 9; j++)
            {
                float ang = MathF.PI * (.15f + .7f * Hash((int)(it * 100) + j)), sp = 260 + 200 * Hash((int)(it * 100) + j + 20);
                float x = ix + MathF.Cos(ang) * sp * dt * (j % 2 == 0 ? 1 : -1), y = sy - MathF.Sin(ang) * sp * dt + 900 * dt * dt;
                dp.Color = Mix(col, SKColors.White, .5f).WithAlpha((byte)(255 * (1 - dt / .6f))); c.DrawCircle(x, y, 5, dp);
            }
        }
        if (dt >= 0 && dt < 1.4f) // rings seen from above
        {
            using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = Mix(col, SKColors.White, .6f).WithAlpha((byte)(170 * (1 - dt / 1.4f))) };
            for (int k2 = 0; k2 < 3; k2++) { float rr = (dt - k2 * .12f) * 200; if (rr > 0) c.DrawOval(ix, sy, Math.Min(rr, 230), Math.Min(rr, 230) * .16f, rp); }
        }
    }
    Readout(c, $"{40 + 4 * Math.Max(0, bn - b0)} °C   +4 °C each change", col);
}

// ---------------------------------------------------------------- 4 rolling boil
void Boil(SKCanvas c, float u, float D, float S)
{
    float temp = 82 + 17 * Smooth(u / (D * .5f)); float boil = Clamp01((temp - 88) / 9); var col = TempCol(temp);
    float shake = boil * Pulse(S, 9);
    var r = new SKRect(390, 780, 690, 1600);
    Glow(c, 540, 1200, 500, col, .14f + .1f * boil);
    float sy = Tube(c, r, .72f, col, S, 4 + 14 * boil, cap: false, surface: x => (4 + 16 * boil) * MathF.Sin(x * .05f + S * (6 + 6 * boil)) + 8 * boil * MathF.Sin(x * .13f - S * 11));
    // bubbles
    using var clip = new SKPath(); clip.AddRoundRect(r, 150, 150);
    c.Save(); c.ClipPath(clip, antialias: true);
    using var bp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f };
    using var bf = new SKPaint { IsAntialias = true };
    int n = (int)(15 + 90 * boil);
    for (int i = 0; i < n; i++)
    {
        float life = .9f + Hash(i) * .8f, k = ((S + Hash(i + 9) * life) % life) / life;
        float x = r.Left + 30 + Hash(i + 30) * (r.Width - 60) + 10 * MathF.Sin(S * 8 + i);
        float y = r.Bottom - 30 - k * (r.Bottom - 30 - sy); float rad = 3 + (6 + 14 * boil * Hash(i + 4)) * k;
        bp.Color = SKColors.White.WithAlpha((byte)(150 * (1 - k * .5f))); c.DrawCircle(x, y, rad, bp);
        bf.Color = SKColors.White.WithAlpha(40); c.DrawCircle(x - rad * .3f, y - rad * .3f, rad * .35f, bf);
    }
    c.Restore();
    // lid rattling
    c.Save(); c.Translate(540, r.Top - 6 - 16 * shake); c.RotateDegrees((BeatAt(S) % 2 == 0 ? 1 : -1) * 6 * shake);
    using (var lp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(-170, 0), new SKPoint(170, 0), new[] { new SKColor(70, 74, 84), new SKColor(210, 214, 222), new SKColor(90, 95, 105) }, SKShaderTileMode.Clamp) })
    { c.DrawRoundRect(new SKRect(-170, -10, 170, 16), 8, 8, lp); c.DrawRoundRect(new SKRect(-26, -40, 26, -6), 10, 10, lp); }
    c.Restore();
    // steam puffs escaping under the lid
    using var sp2 = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 18) };
    for (int i = 0; i < 26; i++)
    {
        float life = 1.6f + Hash(i) * .8f, k = ((S + Hash(i + 3) * life) % life) / life; int side = i % 2 == 0 ? -1 : 1;
        float x = 540 + side * (175 + 160 * k + 30 * MathF.Sin(S * 3 + i)), y = r.Top - 4 - 380 * k;
        sp2.Color = SKColors.White.WithAlpha((byte)(70 * boil * (1 - k))); c.DrawCircle(x, y, 18 + 50 * k, sp2);
    }
    Readout(c, $"{Math.Round(temp)} °C", col);
}

// ---------------------------------------------------------------- 5 ice shatter
void Shatter(SKCanvas c, float u, float D, float S)
{
    float crackK = Clamp01((u - D * .3f) / (D * .22f)), burstT = u - D * .52f;
    float temp = burstT < 0 ? 18 + 10 * crackK : 28 + 50 * Smooth(burstT / 1.6f);
    var col = TempCol(temp);
    var r = new SKRect(400, 760, 680, 1600);
    float slosh = burstT > 0 ? 18 * MathF.Exp(-burstT * 2.2f) * MathF.Sin(burstT * 11) : 0;
    Glow(c, 540, 1200, 480, col, .14f);
    Tube(c, r, .55f + .2f * Smooth(burstT / 1.6f), col, S, 3, surface: x => slosh * (x - 540) / 140 + 3 * MathF.Sin(x * .05f + S * 4));
    // frost layer: one sheet until it bursts, then triangle shards
    using var clip = new SKPath(); clip.AddRoundRect(r, 140, 140);
    if (burstT <= 0)
    {
        c.Save(); c.ClipPath(clip, antialias: true);
        using (var fp = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, 0), new SKPoint(r.Right, 0), new[] { new SKColor(235, 245, 255, 190), new SKColor(205, 228, 250, 140), new SKColor(235, 245, 255, 185) }, SKShaderTileMode.Clamp) }) c.DrawRect(r, fp);
        using var sp = new SKPaint { IsAntialias = true };
        for (int k = 0; k < 260; k++) { sp.Color = SKColors.White.WithAlpha((byte)(220 * Hash(k + 5))); c.DrawCircle(r.Left + Hash(k) * r.Width, r.Top + Hash(k + 300) * r.Height, 1.2f + 2.4f * Hash(k + 600), sp); }
        using var fern = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(255, 255, 255, 120) };
        for (int k = 0; k < 14; k++) { float x = r.Left + Hash(k + 70) * r.Width, y = r.Top + Hash(k + 80) * r.Height; for (int j = 0; j < 6; j++) { float a = j * MathF.PI / 3 + Hash(k); c.DrawLine(x, y, x + MathF.Cos(a) * 22, y + MathF.Sin(a) * 22, fern); } }
        c.Restore();
    }
    else
    {
        int cols = 5, rows = 12; float cw = r.Width / cols, rh = r.Height / rows;
        for (int gy = 0; gy < rows; gy++)
            for (int gx = 0; gx < cols; gx++)
                for (int tri = 0; tri < 2; tri++)
                {
                    int id = (gy * cols + gx) * 2 + tri;
                    float x0 = r.Left + gx * cw, y0 = r.Top + gy * rh; var cen = new SKPoint(x0 + cw * (tri == 0 ? .35f : .65f), y0 + rh * (tri == 0 ? .35f : .65f));
                    float bt = burstT - Hash(id) * .18f; if (bt <= 0) continue;
                    float vx = (cen.X - 540) * (2.2f + 2 * Hash(id + 7)), vy = -150 - 280 * Hash(id + 13);
                    float dx = vx * bt, dy = vy * bt + 1300 * bt * bt, rot = (Hash(id + 21) - .5f) * 900 * bt, a = 1 - Clamp01(bt / 1.3f);
                    if (a <= 0) continue;
                    c.Save(); c.Translate(cen.X + dx, cen.Y + dy); c.RotateDegrees(rot);
                    using var shard = new SKPath();
                    if (tri == 0) { shard.MoveTo(-cw * .35f, -rh * .35f); shard.LineTo(cw * .65f, -rh * .35f + (Hash(id + 3) - .5f) * 12); shard.LineTo(-cw * .35f, rh * .65f); }
                    else { shard.MoveTo(cw * .35f, -rh * .65f); shard.LineTo(cw * .35f, rh * .35f); shard.LineTo(-cw * .65f, rh * .35f + (Hash(id + 4) - .5f) * 12); }
                    shard.Close();
                    using var fp = new SKPaint { IsAntialias = true, Color = new SKColor(225, 240, 255, (byte)(160 * a)) }; c.DrawPath(shard, fp);
                    using var ep = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = SKColors.White.WithAlpha((byte)(230 * a)) }; c.DrawPath(shard, ep);
                    c.Restore();
                }
    }
    // cracks
    if (crackK > 0 && burstT < .05f)
    {
        c.Save(); c.ClipPath(clip, antialias: true);
        using var cp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(255, 255, 255, 230), StrokeCap = SKStrokeCap.Round };
        using var cg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 9, Color = new SKColor(150, 210, 255, 120), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) };
        for (int k = 0; k < 7; k++)
        {
            var p0 = new SKPoint(540 + (Hash(k + 400) - .5f) * 120, 1000 + Hash(k + 410) * 400);
            using var path = new SKPath(); path.MoveTo(p0);
            float ang = Hash(k + 420) * MathF.PI * 2, x = p0.X, y = p0.Y; int segs = (int)(1 + 9 * crackK);
            for (int s = 0; s < segs; s++) { ang += (Hash(k * 50 + s) - .5f) * 1.4f; x += MathF.Cos(ang) * 38; y += MathF.Sin(ang) * 38; path.LineTo(x, y); }
            c.DrawPath(path, cg); c.DrawPath(path, cp);
        }
        c.Restore();
    }
    if (burstT > 0 && burstT < .25f) Glow(c, 540, 1180, 600, new SKColor(200, 230, 255), (1 - burstT / .25f) * .5f);
    Readout(c, $"{Math.Round(temp)} °C", col);
}

// ---------------------------------------------------------------- 6 dye mix
void Dye(SKCanvas c, float u, float D, float S)
{
    var r = new SKRect(380, 760, 700, 1600);
    float TempAt(float uu) => 25 + 67 * Smooth(uu / (D * .85f));
    float temp = TempAt(u); var col = TempCol(temp);
    Glow(c, 540, 1200, 480, col, .12f);
    var water = Mix(new SKColor(0x6C, 0x9C, 0xC8), col, Clamp01(u / D) * .55f);
    float sy = Tube(c, r, .8f, water, S, 3, liquidAlpha: .55f);
    using var clip = new SKPath(); clip.AddRoundRect(r, 160, 160);
    c.Save(); c.ClipPath(clip, antialias: true);
    int b0 = BeatAt(S - u + .01f), bn = BeatAt(S);
    for (int b = Math.Max(b0, bn - 5); b <= bn; b++)
    {
        float dt = S - beats[b]; if (dt < 0) continue; var dc = TempCol(TempAt(beats[b] - (S - u)));
        float fade = 1 - Clamp01((dt - 1.6f) / 1.2f); if (fade <= 0) continue;
        float cx = r.Left + 100 + Hash(b) * (r.Width - 200);
        for (int k = 0; k < 14; k++)
        {
            float ang = Hash(b * 31 + k) * MathF.PI * 2 + dt * (1.4f + Hash(b + k)) * (k % 2 == 0 ? 1 : -1);
            float rad = 10 + dt * (40 + 60 * Hash(b * 7 + k));
            float x = cx + MathF.Cos(ang) * rad, y = sy + 30 + dt * (120 + 120 * Hash(b * 3 + k)) + MathF.Sin(ang) * rad * .6f;
            using var p = new SKPaint { IsAntialias = true, Color = dc.WithAlpha((byte)(150 * fade)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10 + dt * 14) };
            c.DrawCircle(x, y, 10 + dt * 26, p);
        }
        if (dt < .25f) { using var dp = new SKPaint { IsAntialias = true, Color = Mix(dc, SKColors.White, .3f) }; c.DrawCircle(cx, sy - 80 + 80 * dt / .25f, 12, dp); }
    }
    c.Restore();
    // pipette
    using (var pp = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 50) }) c.DrawRoundRect(new SKRect(520, 540, 560, 700), 18, 18, pp);
    using (var pb = new SKPaint { IsAntialias = true, Color = new SKColor(60, 62, 70) }) c.DrawRoundRect(new SKRect(505, 490, 575, 560), 22, 22, pb);
    Readout(c, $"{Math.Round(temp)} °C", col);
}

// ---------------------------------------------------------------- 7 flip numbers
void FlipCard(SKCanvas c, SKRect r, char oldD, char newD, float k, SKColor col)
{
    float mid = r.MidY;
    void Half(char d, bool top, float scale)
    {
        c.Save();
        c.ClipRect(top ? new SKRect(r.Left, r.Top, r.Right, mid) : new SKRect(r.Left, mid, r.Right, r.Bottom));
        c.Translate(0, mid); c.Scale(1, scale); c.Translate(0, -mid);
        using var bg = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, r.Bottom), new[] { new SKColor(40, 42, 50), new SKColor(22, 23, 28), new SKColor(30, 32, 38) }, SKShaderTileMode.Clamp) };
        c.DrawRoundRect(r, 14, 14, bg);
        using var tp = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = r.Height * .78f, Color = col };
        string s = d.ToString(); c.DrawText(s, r.MidX - tp.MeasureText(s) / 2, mid + r.Height * .28f, tp);
        if (scale < .999f) { using var sh = new SKPaint { Color = new SKColor(0, 0, 0, (byte)(160 * (1 - scale))) }; c.DrawRect(r, sh); }
        c.Restore();
    }
    Half(newD, true, 1); Half(oldD, false, 1);
    if (k < .5f) Half(oldD, true, MathF.Cos(k * MathF.PI));
    else Half(newD, false, -MathF.Cos(k * MathF.PI));
    using var line = new SKPaint { Color = new SKColor(0, 0, 0, 200), StrokeWidth = 3 }; c.DrawLine(r.Left, mid, r.Right, mid, line);
}
void Flip(SKCanvas c, float u, float D, float S)
{
    int bi = BeatAt(S); float k = Clamp01((S - beats[bi]) / .28f);
    int Val(int row, int b) => row switch { 0 => 40 + (int)(Hash(b * 3) * 55), 1 => 35 + (int)(Hash(b * 5 + 1) * 50), _ => 10 + (int)(Hash(b * 7 + 2) * 89) };
    string[] labels = { "CPU", "GPU", "LOAD" }; string[] units = { "°C", "°C", "%" };
    for (int row = 0; row < 3; row++)
    {
        int nv = Val(row, bi), ov = Val(row, bi - 1); string ns = nv.ToString("000"), os = ov.ToString("000");
        float y = 720 + row * 330; var col = row < 2 ? TempCol(nv) : (nv > 85 ? new SKColor(0xFF, 0x4D, 0x4D) : gold);
        Text(c, labels[row], 540, y - 20, 34, soft, Fonts.Orbitron, 1, 6);
        for (int d = 0; d < 3; d++)
        {
            var r = new SKRect(250 + d * 170, y, 250 + d * 170 + 150, y + 220);
            float kk = ns[d] == os[d] ? 1 : Clamp01(k * 1.3f - d * .12f);
            FlipCard(c, r, os[d], ns[d], kk, col);
        }
        Text(c, units[row], 820, y + 150, 60, col, Fonts.Exo);
    }
    Readout(c, "flips on the beat of each change", soft);
}

// ---------------------------------------------------------------- 8 HUD scanner
void Hud(SKCanvas c, float u, float D, float S)
{
    float cx = 540, cy = 1150, p = Pulse(S); float load = .5f + .45f * (.5f + .5f * MathF.Sin(S * .9f)); float temp = 55 + 35 * load;
    var col = Mix(cyan, new SKColor(0xFF, 0x4D, 0x4D), Clamp01((temp - 80) / 10));
    Glow(c, cx, cy, 520, col, .10f + .1f * p);
    using var st = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke };
    // outer segmented ring
    st.StrokeWidth = 10; st.Color = col.WithAlpha(150);
    for (int i = 0; i < 24; i++) { float a0 = i * 15 + S * 12; c.DrawArc(new SKRect(cx - 400, cy - 400, cx + 400, cy + 400), a0, 9, false, st); }
    // ticks ring
    st.StrokeWidth = 3; st.Color = col.WithAlpha(120);
    for (int i = 0; i < 120; i++) { float a = (i * 3 - S * 20) * MathF.PI / 180, r1 = i % 5 == 0 ? 330 : 345; c.DrawLine(cx + MathF.Cos(a) * r1, cy + MathF.Sin(a) * r1, cx + MathF.Cos(a) * 360, cy + MathF.Sin(a) * 360, st); }
    // load arc
    st.StrokeWidth = 26; st.Color = col.WithAlpha(50); st.StrokeCap = SKStrokeCap.Round;
    var ar = new SKRect(cx - 280, cy - 280, cx + 280, cy + 280); c.DrawArc(ar, 135, 270, false, st);
    st.Color = col; st.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 6); c.DrawArc(ar, 135, 270 * load, false, st); st.MaskFilter = null; st.StrokeCap = SKStrokeCap.Butt;
    // sweep
    float sa = S * 140 % 360;
    using (var sw = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(cx, cy), new[] { col.WithAlpha(0), col.WithAlpha(0), col.WithAlpha(110) }, new[] { 0, .82f, 1 }, SKShaderTileMode.Clamp, sa - 360, sa) })
        c.DrawCircle(cx, cy, 240, sw);
    st.StrokeWidth = 3; st.Color = col; float rad = sa * MathF.PI / 180; c.DrawLine(cx, cy, cx + MathF.Cos(rad) * 240, cy + MathF.Sin(rad) * 240, st);
    // inner ring dashes
    st.StrokeWidth = 4; st.Color = col.WithAlpha(160); for (int i = 0; i < 8; i++) c.DrawArc(new SKRect(cx - 200, cy - 200, cx + 200, cy + 200), i * 45 - S * 40, 28, false, st);
    // brackets
    float bs = 470 + 25 * p; st.StrokeWidth = 6; st.Color = col.WithAlpha((byte)(180 + 75 * p));
    foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
    { float bx = cx + sx * bs, by = cy + sy * bs; c.DrawLine(bx, by, bx - sx * 70, by, st); c.DrawLine(bx, by, bx, by - sy * 70, st); }
    Text(c, $"{Math.Round(temp)}", cx, cy + 40, 130, white, Fonts.Exo, 1, 0, true);
    Text(c, "°C   CPU", cx, cy + 100, 34, col, Fonts.Orbitron, 1, 6);
    Text(c, $"LOAD {Math.Round(load * 100)} %", cx, cy - 120, 30, col, Fonts.Orbitron, 1, 4);
    // core bars
    for (int i = 0; i < 8; i++)
    {
        float v = .3f + .7f * (.5f + .5f * MathF.Sin(S * (2 + i * .3f) + i)); float x = 220 + i * 92;
        using var bp = new SKPaint { Color = col.WithAlpha(60) }; c.DrawRect(x, 1640, 60, 70, bp);
        bp.Color = col; c.DrawRect(x, 1640 + 70 * (1 - v), 60, 70 * v, bp);
        Text(c, $"C{i + 1}", x + 30, 1745, 22, soft, Fonts.Orbitron);
    }
}

// ---------------------------------------------------------------- 9 music reactive
void Audio(SKCanvas c, float u, float D, float S)
{
    float e = Energy(S), p = Pulse(S, 6);
    Glow(c, 540, 1300, 650, gold, .08f + .25f * p);
    int n = 12;
    for (int i = 0; i < n; i++)
    {
        float band = i / (float)(n - 1);
        float lv = .12f + e * (.55f + .25f * MathF.Sin(S * (5 + i * .7f) + i * 1.7f)) * (1 - .35f * band) + p * .45f * (1 - band) + .12f * band * MathF.Abs(MathF.Sin(S * 13 + i));
        lv = Clamp01(lv);
        var col = Mix(new SKColor(0x2E, 0xE6, 0xA6), new SKColor(0xFF, 0x30, 0x60), lv);
        float x = 135 + i * 74;
        Tube(c, new SKRect(x - 28, 760, x + 28, 1620), lv, col, S + i, 1.5f);
        Glow(c, x, 1620 - lv * 800, 60, col, .3f * lv);
    }
    Readout(c, "bass hits the low tubes, highs flicker on the right", soft);
}

// ---------------------------------------------------------------- 10 boot sequence
void Boot(SKCanvas c, float u, float D, float S)
{
    var frame = new SKRect(290, 620, 790, 1720);
    float on = Clamp01(u / .25f);
    using (var fp = new SKPaint { IsAntialias = true, Color = new SKColor(14, 15, 20, (byte)(240 * on)) }) c.DrawRoundRect(frame, 26, 26, fp);
    using (var fo = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = gold.WithAlpha((byte)(140 * on)) }) c.DrawRoundRect(frame, 26, 26, fo);
    Text(c, "NemeSIS Sentinel", 540, 690, 38, gold, Fonts.Orbitron, Clamp01((u - .2f) / .3f), 2, true);
    // scanline
    float scan = Clamp01((u - .3f) / 1.0f);
    if (scan > 0 && scan < 1) { float y = frame.Top + scan * frame.Height; using var sp = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - 60), new SKPoint(0, y), new[] { cyan.WithAlpha(0), cyan.WithAlpha(120) }, SKShaderTileMode.Clamp) }; c.DrawRect(frame.Left, y - 60, frame.Width, 60, sp); using var lp = new SKPaint { Color = SKColors.White, StrokeWidth = 3 }; c.DrawLine(frame.Left, y, frame.Right, y, lp); }
    float[] target = { .62f, .48f, .71f, .35f, .55f }; string[] lab = { "CPU", "GPU", "RAM", "SSD", "NET" };
    for (int i = 0; i < 5; i++)
    {
        float t0 = .9f + i * .45f, k = u - t0; if (k < 0) continue;
        float spring = target[i] * (1 - MathF.Exp(-k * 5) * MathF.Cos(k * 14));
        var col = TempCol(30 + 60 * target[i]);
        float x = 360 + i * 90;
        Tube(c, new SKRect(x - 30, 760, x + 30, 1240), spring, col, S + i, 2, cap: false);
        Text(c, $"{Math.Round(Math.Max(0, spring) * 100)}", x, 1290, 30, white, Fonts.Exo, Clamp01(k / .2f));
        Text(c, lab[i], x, 1325, 20, soft, Fonts.Orbitron, Clamp01(k / .2f));
    }
    for (int j = 0; j < 7; j++)
    {
        float t0 = 1.6f + j * .22f, k = Clamp01((u - t0) / .5f); if (k <= 0) continue;
        float y = 1390 + j * 42, w = 400 * Smooth(k) * (.4f + .6f * Hash(j + 3));
        using var bp = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 25) }; c.DrawRoundRect(new SKRect(340, y, 740, y + 14), 7, 7, bp);
        bp.Color = Mix(cyan, gold, j / 6f); c.DrawRoundRect(new SKRect(340, y, 340 + w, y + 14), 7, 7, bp);
    }
    if (u > 4.4f) Text(c, "READY", 540, 1690, 30, new SKColor(0x2E, 0xE6, 0xA6), Fonts.Orbitron, Clamp01((u - 4.4f) / .2f) * (.6f + .4f * MathF.Sin(S * 10)), 8);
}

// ---------------------------------------------------------------- 11 holo glitch
void HoloScene(SKCanvas c, float S, float load)
{
    using var rec = new SKPaint { IsAntialias = true };
    float[] xs = { 330, 540, 750 };
    for (int i = 0; i < 3; i++)
    {
        float lv = load * (.75f + .1f * i) + .05f * MathF.Sin(S * 2 + i);
        var r = new SKRect(xs[i] - 70, 760, xs[i] + 70, 1500);
        using var outline = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = cyan.WithAlpha(200) };
        c.DrawRoundRect(r, 70, 70, outline);
        float sy = r.Bottom - 20 - lv * (r.Height - 60);
        using var fill = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, sy), new SKPoint(0, r.Bottom), new[] { cyan.WithAlpha(170), cyan.WithAlpha(60) }, SKShaderTileMode.Clamp) };
        c.Save(); using var cp = new SKPath(); cp.AddRoundRect(r, 70, 70); c.ClipPath(cp, antialias: true); c.DrawRect(r.Left, sy, r.Width, r.Bottom - sy, fill); c.Restore();
        Text(c, $"{Math.Round(lv * 100)}", xs[i], 720, 44, cyan, Fonts.Exo, 1, 0, true);
    }
    // projector beams
    using var beam = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 1600), new SKPoint(0, 700), new[] { cyan.WithAlpha(70), cyan.WithAlpha(0) }, SKShaderTileMode.Clamp), BlendMode = SKBlendMode.Plus };
    using var bpth = new SKPath(); bpth.MoveTo(470, 1600); bpth.LineTo(610, 1600); bpth.LineTo(900, 700); bpth.LineTo(180, 700); bpth.Close(); c.DrawPath(bpth, beam);
}
void Holo(SKCanvas c, float u, float D, float S)
{
    float load = .45f + .5f * Smooth(u / (D * .5f));
    using var recorder = new SKPictureRecorder();
    var rc = recorder.BeginRecording(new SKRect(0, 0, W, H)); HoloScene(rc, S, load); using var pic = recorder.EndRecording();
    float p = Pulse(S, 10); bool glitch = p > .35f && load > .7f;
    float flick = .85f + .15f * MathF.Sin(S * 47) * MathF.Sin(S * 13);
    using var paint = new SKPaint { BlendMode = SKBlendMode.Plus };
    if (!glitch)
    {
        using var lay = new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * flick)) };
        c.SaveLayer(lay); c.DrawPicture(pic); c.DrawPicture(pic); c.Restore();
    }
    else
    {
        int seed = (int)(S * 30);
        for (int s = 0; s < 18; s++)
        {
            float y0 = 640 + s * 55, off = (Hash(seed * 19 + s) - .5f) * 90 * p;
            foreach (var (dx, tint) in new[] { (-10f, new SKColor(255, 40, 80)), (0f, new SKColor(255, 255, 255)), (10f, new SKColor(40, 120, 255)) })
            {
                c.Save(); c.ClipRect(new SKRect(0, y0, W, y0 + 55)); c.Translate(off + dx * p * 1.6f, 0);
                using var tp = new SKPaint { BlendMode = SKBlendMode.Plus, ColorFilter = SKColorFilter.CreateBlendMode(tint, SKBlendMode.Modulate) };
                c.DrawPicture(pic, tp); c.Restore();
            }
        }
    }
    // scanlines
    using var sl = new SKPaint { Color = new SKColor(0, 0, 0, 90) };
    for (float y = 620 + (S * 40 % 6); y < 1620; y += 6) c.DrawRect(0, y, W, 2, sl);
    using (var base0 = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 1590), new SKPoint(0, 1650), new[] { new SKColor(120, 125, 140), new SKColor(40, 42, 50) }, SKShaderTileMode.Clamp) }) c.DrawOval(540, 1620, 180, 34, base0);
    Glow(c, 540, 1600, 160, cyan, .5f);
    Readout(c, $"load {Math.Round(load * 100)} %", cyan);
}

// ---------------------------------------------------------------- 12 orbit network
void Orbit(SKCanvas c, float u, float D, float S)
{
    float cx = 540, cy = 1150, R = 230;
    var orbits = new (float Rx, float Ry, float Rot, SKColor Col, float Speed, string Lab)[]
    {
        (420, 110, -14, new SKColor(0x2E, 0xE6, 0xA6), 1.0f, "DOWN"), (380, 140, 18, new SKColor(0xFF, 0x5C, 0xC8), .6f, "UP"), (470, 70, 4, gold, .35f, "PING"),
    };
    SKPoint Pt(int o, float a) { var (rx, ry, rot, _, _, _) = orbits[o]; float x = MathF.Cos(a) * rx, y = MathF.Sin(a) * ry, rr = rot * MathF.PI / 180; return new SKPoint(cx + x * MathF.Cos(rr) - y * MathF.Sin(rr), cy + x * MathF.Sin(rr) + y * MathF.Cos(rr)); }
    void Orbits(bool front)
    {
        for (int o = 0; o < orbits.Length; o++)
        {
            var (rx, ry, rot, col, sp, _) = orbits[o];
            using var op = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = col.WithAlpha(front ? (byte)110 : (byte)50) };
            using var path = new SKPath(); bool first = true;
            for (float a = front ? 0 : MathF.PI; a <= (front ? MathF.PI : MathF.PI * 2) + .01f; a += .05f) { var pt = Pt(o, a); if (first) { path.MoveTo(pt); first = false; } else path.LineTo(pt); }
            c.DrawPath(path, op);
            int n = o == 0 ? 26 : o == 1 ? 9 : 3;
            using var dp = new SKPaint { IsAntialias = true };
            for (int k = 0; k < n; k++)
            {
                float a = (S * sp * (1 + Pulse(S) * .5f) + k * MathF.PI * 2 / n) % (MathF.PI * 2); bool isFront = MathF.Sin(a) > 0;
                if (isFront != front) continue;
                var pt = Pt(o, a); float sz = o == 2 ? 9 : 5;
                Glow(c, pt.X, pt.Y, sz * 5, col, front ? .6f : .25f);
                dp.Color = Mix(col, SKColors.White, .5f).WithAlpha(front ? (byte)255 : (byte)120); c.DrawCircle(pt, sz, dp);
            }
        }
    }
    Orbits(false);
    Glow(c, cx, cy, R * 1.6f, new SKColor(0x40, 0x9C, 0xFF), .35f + .15f * Pulse(S));
    using (var pp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 80, cy - 90), R * 1.4f, new[] { new SKColor(0x6A, 0xC8, 0xFF), new SKColor(0x15, 0x4A, 0x9A), new SKColor(0x05, 0x10, 0x28) }, new[] { 0, .5f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, cy, R, pp);
    c.Save(); using (var cp = new SKPath()) { cp.AddCircle(cx, cy, R); c.ClipPath(cp, antialias: true); }
    using (var grid = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = new SKColor(180, 230, 255, 60) })
    {
        for (int i = -3; i <= 3; i++) { float y = cy + i * R / 4f, w = MathF.Sqrt(Math.Max(0, R * R - (y - cy) * (y - cy))); c.DrawOval(cx, y, w, w * .08f, grid); }
        for (int i = 0; i < 8; i++) { float ph = (i / 8f + S * .05f) % 1, w = MathF.Cos(ph * MathF.PI) * R; c.DrawOval(cx, cy, MathF.Abs(w), R, grid); }
    }
    // continents-like blobs
    using (var land = new SKPaint { IsAntialias = true, Color = new SKColor(0x2E, 0xE6, 0xA6, 70), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) })
        for (int i = 0; i < 7; i++) { float ph = ((Hash(i) + S * .05f) % 1) * 2 - 1; float x = cx + ph * R * 1.1f, y = cy + (Hash(i + 9) - .5f) * R * 1.4f; c.DrawOval(x, y, 40 + 40 * Hash(i + 3), 25 + 30 * Hash(i + 4), land); }
    c.Restore();
    using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, Color = new SKColor(0x8A, 0xD8, 0xFF, 120), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }) c.DrawCircle(cx, cy, R, rim);
    Orbits(true);
    Text(c, "DOWN 48.2 MB/s", 300, 1580, 40, orbits[0].Col, Fonts.Exo);
    Text(c, "UP 3.1 MB/s", 780, 1580, 40, orbits[1].Col, Fonts.Exo);
    Text(c, "ping 12 ms", 540, 1660, 30, gold, Fonts.Exo);
}

// ---------------------------------------------------------------- frame
void Frame(SKCanvas c, float v)
{
    float S = S0 + v;
    int ci = v < tC0 ? -1 : v >= tOut ? concepts.Length : Enumerable.Range(0, concepts.Length).Last(i => v >= ConceptStart(i));
    var tint = ci >= 0 && ci < concepts.Length ? new[] { cyan, new SKColor(255, 90, 40), cyan, new SKColor(255, 90, 40), new SKColor(150, 210, 255), gold, gold, cyan, gold, gold, cyan, new SKColor(70, 150, 255) }[ci] : gold;
    Background(c, v, tint);
    float p = Pulse(S, 8);
    c.Save(); float z = 1 + .012f * p; c.Translate(W / 2, H / 2); c.Scale(z); c.Translate(-W / 2, -H / 2);
    if (ci < 0)
    {
        float k = v / tC0;
        Text(c, "NemeSIS SENTINEL", W / 2, 760, 40, soft, Fonts.Orbitron, Clamp01(k * 4), 10);
        Text(c, "NEW IDEAS", W / 2, 920, 120, gold, Fonts.Orbitron, Clamp01(k * 3 - .3f), 6, true);
        Text(c, $"{concepts.Length} effects & animations", W / 2, 1020, 44, white, Fonts.Exo, Clamp01(k * 3 - .8f));
        Text(c, "drafts – not in the app yet", W / 2, 1090, 34, soft, Fonts.Label, Clamp01(k * 3 - 1.2f));
    }
    else if (ci >= concepts.Length)
    {
        float u = v - tOut;
        Text(c, "WHICH ONES SHOULD GO IN?", W / 2, 470, 52, gold, Fonts.Orbitron, Clamp01(u / .4f), 3, true);
        for (int i = 0; i < concepts.Length; i++)
        {
            float a = Clamp01((u - .15f - i * .07f) / .3f), y = 640 + (i % 6) * 150; float x = i < 6 ? 300 : 780;
            using var bp = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, (byte)(14 * a)) }; c.DrawRoundRect(new SKRect(x - 230, y - 60, x + 230, y + 50), 18, 18, bp);
            using var bo = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha((byte)(90 * a)) }; c.DrawRoundRect(new SKRect(x - 230, y - 60, x + 230, y + 50), 18, 18, bo);
            Text(c, $"{i + 1:00}", x - 180, y + 8, 30, gold, Fonts.Orbitron, a);
            Text(c, concepts[i].Title, x + 30, y + 8, concepts[i].Title.Length > 12 ? 30 : 34, white, Fonts.Exo, a);
        }
        Text(c, "produced by NemeSIS", W / 2, 1640, 36, gold, Fonts.Exo, Clamp01((u - 1.2f) / .4f));
        Text(c, "made with love ♥", W / 2, 1700, 30, soft, Fonts.Label, Clamp01((u - 1.4f) / .4f));
    }
    else
    {
        float u = v - ConceptStart(ci), D = ConceptStart(ci + 1) - ConceptStart(ci);
        float inA = Clamp01(u / .2f);
        Text(c, $"NEW IDEA  {ci + 1:00}/{concepts.Length}", W / 2, 250, 32, soft, Fonts.Orbitron, inA, 10);
        float slam = 1 + .25f * (1 - Smooth(u / .25f));
        c.Save(); c.Translate(W / 2, 345); c.Scale(slam); c.Translate(-W / 2, -345);
        Text(c, concepts[ci].Title, W / 2, 370, concepts[ci].Title.Length > 13 ? 66 : 78, gold, Fonts.Orbitron, inA, 3, true);
        c.Restore();
        Text(c, concepts[ci].Sub, W / 2, 445, 32, white, Fonts.Label, Clamp01((u - .15f) / .3f));
        c.Save(); c.ClipRect(new SKRect(0, 480, W, H));
        concepts[ci].Draw(c, u, D, S);
        c.Restore();
        Text(c, "draft – not in the app yet", W / 2, 1870, 24, soft.WithAlpha(150), Fonts.Label, inA);
        if (u < .12f) { using var fl = new SKPaint { Color = SKColors.White.WithAlpha((byte)(90 * (1 - u / .12f))) }; c.DrawRect(0, 0, W, H, fl); }
    }
    c.Restore();
    float fade = Math.Min(Clamp01(v / .4f), Clamp01((tEnd - v) / 1.2f));
    if (fade < 1) { using var bl = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(255 * (1 - fade))) }; c.DrawRect(0, 0, W, H, bl); }
}

var info = new SKImageInfo(W, H, SKColorType.Rgba8888, SKAlphaType.Premul);
using var surface = SKSurface.Create(info);
if (stills != null)
{
    foreach (var v in stills)
    {
        surface.Canvas.Clear(SKColors.Black); Frame(surface.Canvas, v);
        using var img = surface.Snapshot(); using var data = img.Encode(SKEncodedImageFormat.Jpeg, 88);
        File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(outFile)!, $"still-{v:000.00}.jpg"), data.ToArray());
    }
    Console.WriteLine($"stills ok, length {tEnd:0.00} s, song {S0:0.00}–{S0 + tEnd:0.00}");
    return;
}
string tmp = outFile + ".part.mp4";
var psi = new ProcessStartInfo("ffmpeg", $"-v error -y -f rawvideo -pix_fmt rgba -s {W}x{H} -r {FPS} -i - -c:v libx264 -crf 18 -preset veryfast -pix_fmt yuv420p \"{tmp}\"") { RedirectStandardInput = true, UseShellExecute = false };
using (var ff = Process.Start(psi)!)
{
    var buf = new byte[W * H * 4]; int frames = (int)MathF.Round(tEnd * FPS);
    using var stdin = ff.StandardInput.BaseStream;
    for (int f = 0; f < frames; f++)
    {
        surface.Canvas.Clear(SKColors.Black); Frame(surface.Canvas, f / (float)FPS); surface.Canvas.Flush();
        unsafe { fixed (byte* b = buf) surface.ReadPixels(info, (IntPtr)b, W * 4, 0, 0); }
        stdin.Write(buf, 0, buf.Length);
    }
    stdin.Close(); ff.WaitForExit();
    if (ff.ExitCode != 0) throw new Exception("ffmpeg failed");
}
File.Move(tmp, outFile, true);
Console.WriteLine($"done {tEnd:0.00} s, song {S0:0.00}–{S0 + tEnd:0.00}");
