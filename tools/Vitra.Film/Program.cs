using System.Diagnostics;
using System.Reflection;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// "NemeSIS Sentinel – First Light": a cinematic film over the whole song. 1080x1920, 30 fps.
// Cut to the beat of "Katharsis" (beats.json: beat times, kick strength, energy at 30 fps).
// args: outDir logo uiDir [--stills t1,t2,...]
string outDir = args[0]; using SKImage logo = SKImage.FromEncodedData(args[1]); string ui = args[2];
var stills = args.SkipWhile(a => a != "--stills").Skip(1).FirstOrDefault()?.Split(',').Select(float.Parse).ToArray();
Directory.CreateDirectory(outDir);
const int W = 1080, H = 1920, FPS = 30;
var gold = new SKColor(0xE8, 0xB4, 0x4A); var white = new SKColor(0xEE, 0xF3, 0xF8); var soft = new SKColor(0x9F, 0xB0, 0xC2);
var hi = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
void Set(object o, string prop, object? v) => o.GetType().GetProperty(prop)!.SetValue(o, v);
var rb = new ReadoutBuilder(); var bs = new VitraSettings(); rb.Build(Profiles.Get("amd-nvidia", 0), bs); var r0 = rb.Build(Profiles.Get("amd-nvidia", 1), bs);
Readout With(double cpuT, double gpuT, double cpuL, double gpuL)
{
    var r = (Readout)typeof(Readout).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(r0, null)!;
    Set(r, "Cpu", r0.Cpu! with { Temp = Math.Round(cpuT), Fill = cpuT / 100 }); Set(r, "Gpu", r0.Gpu! with { Temp = Math.Round(gpuT), Fill = gpuT / 100 });
    Set(r, "CpuRows", r0.CpuRows.Select(x => x.Key == "cpu.load" ? x with { Fill = cpuL, Value = Math.Round(cpuL * 100).ToString("0") } : x).ToList());
    Set(r, "GpuRows", r0.GpuRows.Select(x => x.Key.EndsWith(".load") ? x with { Fill = gpuL, Value = Math.Round(gpuL * 100).ToString("0") } : x).ToList());
    return r;
}
Readout Live(float t) => With(58 + 10 * Math.Sin(t * .35), 66 + 9 * Math.Sin(t * .27 + 1), .45 + .3 * Math.Sin(t * .5), .6 + .3 * Math.Sin(t * .41 + 2));
float Ease(float x) => x <= 0 ? 0 : x >= 1 ? 1 : x < .5f ? 4 * x * x * x : 1 - MathF.Pow(-2 * x + 2, 3) / 2;
float Out(float x) => x <= 0 ? 0 : x >= 1 ? 1 : 1 - MathF.Pow(1 - x, 3);
float Clamp01(float x) => Math.Clamp(x, 0, 1);
float Window(float t, float a, float b, float fade) => Clamp01((t - a) / fade) * Clamp01((b - t) / fade);
var bj = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "beats.json"))).RootElement;
float[] beats = bj.GetProperty("beats").EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
float[] kicks = bj.GetProperty("kick").EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
float[] energy = bj.GetProperty("energy").EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
float Energy(float t) => energy[Math.Clamp((int)(t * FPS), 0, energy.Length - 1)];
/// <summary>Index of the last beat at time t (-1 before the first).</summary>
int BeatAt(float t) { int i = Array.BinarySearch(beats, t); if (i < 0) i = ~i - 1; return i; }
float SinceBeat(float t) { int i = BeatAt(t); return i < 0 ? 99 : t - beats[i]; }
/// <summary>1 on a beat, falling off quickly; stronger on the "one" of each bar and on hard kicks.</summary>
float Pulse(float t) { int i = BeatAt(t); if (i < 0) return 0; float k = .55f + .45f * kicks[i] + (i % 4 == 0 ? .35f : 0); return k * MathF.Exp(-(t - beats[i]) * 7f); }
float Down(float t) { int i = BeatAt(t); if (i < 0 || i % 4 != 0) return 0; return MathF.Exp(-(t - beats[i]) * 6f); }
float Bar(int n) => beats[Math.Min(beats.Length - 1, n * 4)];
void Text(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, float a = 1, float spacing = 0, bool glow = false)
{
    if (a <= 0) return;
    using var p = new SKPaint { Typeface = tf, TextSize = size, Color = col.WithAlpha((byte)(255 * Clamp01(a))), IsAntialias = true, SubpixelText = true };
    float w = p.MeasureText(s) + spacing * (s.Length - 1), cx = x - w / 2;
    using var g = glow ? new SKPaint { Typeface = tf, TextSize = size, Color = col.WithAlpha((byte)(170 * Clamp01(a))), IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * .18f) } : null;
    foreach (char ch in s)
    {
        string t1 = ch.ToString();
        if (g != null) c.DrawText(t1, cx, y, g);
        c.DrawText(t1, cx, y, p);
        cx += p.MeasureText(t1) + spacing;
    }
}
void Background(SKCanvas c, float t, SKColor tint, float strength = 1)
{
    using (var p = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(W / 2, H * .45f), H * .75f, new[] { Palette.Mix(new SKColor(7, 8, 12), tint, .08 * strength), new SKColor(1, 1, 2) }, SKShaderTileMode.Clamp) }) c.DrawRect(0, 0, W, H, p);
    var rnd = new Random(11);
    float beat = Pulse(t);
    using var dust = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2) };
    for (int i = 0; i < 80; i++)
    {
        float x0 = (float)rnd.NextDouble() * W, sp = 10 + (float)rnd.NextDouble() * 30, y = H - ((float)rnd.NextDouble() * H + t * sp * (1 + 2 * Energy(t))) % (H + 40), x = x0 + MathF.Sin(t * .4f + i) * 18;
        float a = (.06f + .22f * (float)rnd.NextDouble()) * strength * (1 + 1.6f * beat), rr = 1 + (float)rnd.NextDouble() * 2.2f;
        dust.Color = gold.WithAlpha((byte)(255 * Clamp01(a))); c.DrawCircle(x, y, rr, dust);
    }
}
void Vignette(SKCanvas c)
{
    using var p = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(W / 2, H / 2), H * .72f, new[] { SKColors.Transparent, SKColors.Transparent, new SKColor(0, 0, 0, 190) }, new[] { 0f, .72f, 1f }, SKShaderTileMode.Clamp) };
    c.DrawRect(0, 0, W, H, p);
}
void Bars(SKCanvas c) { using var p = new SKPaint { Color = SKColors.Black }; c.DrawRect(0, 0, W, 70, p); c.DrawRect(0, H - 70, W, 70, p); }
void Black(SKCanvas c, float a) { if (a <= 0) return; using var p = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(255 * Clamp01(a))) }; c.DrawRect(0, 0, W, H, p); }
void Flare(SKCanvas c, float x, float y, float k)
{
    if (k <= 0) return;
    using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), 420, new[] { gold.WithAlpha((byte)(140 * k)), gold.WithAlpha(0) }, SKShaderTileMode.Clamp) };
    c.DrawCircle(x, y, 420, p);
    using var streak = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y), new SKPoint(W, y), new[] { gold.WithAlpha(0), new SKColor(255, 230, 170, (byte)(200 * k)), gold.WithAlpha(0) }, SKShaderTileMode.Clamp), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) };
    c.DrawRect(0, y - 2.5f, W, 5, streak);
}
void Logo(SKCanvas c, float cx, float cy, float size, float a)
{
    if (a <= 0) return;
    using var glow = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, cy), size * .9f, new[] { gold.WithAlpha((byte)(90 * a)), gold.WithAlpha(0) }, SKShaderTileMode.Clamp) };
    c.DrawCircle(cx, cy, size * .9f, glow);
    using var p = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(255 * Clamp01(a))) };
    c.Save(); c.ClipRoundRect(new SKRoundRect(new SKRect(cx - size / 2, cy - size / 2, cx + size / 2, cy + size / 2), size / 2), antialias: true);
    c.DrawImage(logo, new SKRect(cx - size / 2, cy - size / 2, cx + size / 2, cy + size / 2), p); c.Restore();
}
void Sidebar(SKCanvas c, VitraSettings set, Readout r, float t, float x, float y, float scale, float alpha = 1)
{
    var rect = new SKRect(x, y, x + 380 * scale, y + 1080 * scale);
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(170 * alpha)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 22) }) c.DrawRoundRect(SKRect.Inflate(rect, 2, 2), 18, 18, sh);
    if (alpha < 1) c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * alpha)) }); else c.Save();
    c.ClipRoundRect(new SKRoundRect(rect, 16), antialias: true);
    c.Translate(x, y); c.Scale(scale);
    new Scene(c, r, set, t, logo).Draw(380, 1080, "21:47");
    c.Restore();
    using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = gold.WithAlpha((byte)(70 * alpha)) }; c.DrawRoundRect(rect, 16, 16, fr);
}
SKImage Ui(string n) => SKImage.FromEncodedData(Path.Combine(ui, n));

// ---------------------------------------------------------------- shared effects
SKColor violet = new(0x7A, 0x4C, 0xFF), blue = new(0x2F, 0x7D, 0xFF), magenta = new(0xE0, 0x3C, 0xC8);
void Stars(SKCanvas c, float t, float a)
{
    var rnd = new Random(5); using var p = new SKPaint { IsAntialias = true };
    for (int i = 0; i < 160; i++)
    {
        float x = (float)rnd.NextDouble() * W, y = (float)rnd.NextDouble() * H, tw = .4f + .6f * MathF.Abs(MathF.Sin(t * (.6f + (float)rnd.NextDouble() * 1.4f) + i));
        p.Color = SKColors.White.WithAlpha((byte)(255 * a * tw * (.15f + .5f * (float)rnd.NextDouble()))); c.DrawCircle(x, y, .6f + (float)rnd.NextDouble() * 1.1f, p);
    }
}
void Blob(SKCanvas c, float x, float y, float r, SKColor col, float a)
{
    if (a <= 0 || r <= 0) return;
    using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), r, new[] { col.WithAlpha((byte)(255 * Clamp01(a))), col.WithAlpha((byte)(90 * Clamp01(a))), col.WithAlpha(0) }, new[] { 0f, .35f, 1f }, SKShaderTileMode.Clamp) };
    c.DrawCircle(x, y, r, p);
}
/// <summary>A star being born: nebula clouds and dust spiral in and feed a core that grows brighter.</summary>
void Birth(SKCanvas c, float cx, float cy, float t, float k, float spin)
{
    // k: 0 … 1 how far the birth is
    var cols = new[] { violet, blue, gold, magenta, blue, violet };
    for (int i = 0; i < 6; i++)
    {
        float ang = i * MathF.PI / 3 + t * (.18f + .5f * k) + spin, rad = (560 - 430 * k) * (.8f + .2f * MathF.Sin(t * .7f + i));
        Blob(c, cx + MathF.Cos(ang) * rad, cy + MathF.Sin(ang) * rad * .8f, 380 - 180 * k, cols[i], .16f + .22f * k);
    }
    var rnd = new Random(3); using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
    for (int i = 0; i < 260; i++)
    {
        float r0 = 140 + (float)rnd.NextDouble() * 700, sp = .05f + (float)rnd.NextDouble() * .12f, off = (float)rnd.NextDouble(), a0 = (float)rnd.NextDouble() * MathF.Tau;
        float u = (off + t * sp * (1 + 2.5f * k)) % 1f, r = r0 * MathF.Pow(1 - u, 1.6f) + 6, ang = a0 + u * 5 + t * .3f + spin;
        float br = Clamp01(u * 1.2f) * (.25f + .75f * k);
        p.Color = (i % 3 == 0 ? SKColors.White : gold).WithAlpha((byte)(255 * br)); c.DrawCircle(cx + MathF.Cos(ang) * r, cy + MathF.Sin(ang) * r * .8f, .8f + 1.6f * (1 - u), p);
    }
    Core(c, cx, cy, k, t + spin);
}
void Core(SKCanvas c, float cx, float cy, float k, float t)
{
    if (k <= 0) return;
    float r = 4 + 60 * k * k;
    Blob(c, cx, cy, r * 7, gold, .35f * k); Blob(c, cx, cy, r * 2.6f, new SKColor(255, 236, 190), .9f * k); Blob(c, cx, cy, r, SKColors.White, 1);
    using var sp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
    for (int i = 0; i < 8; i++)
    {
        float ang = i * MathF.PI / 4 + t * .15f, len = (i % 2 == 0 ? 520 : 220) * k * (.85f + .15f * MathF.Sin(t * 3 + i));
        var end = new SKPoint(cx + MathF.Cos(ang) * len, cy + MathF.Sin(ang) * len);
        sp.Shader = SKShader.CreateLinearGradient(new SKPoint(cx, cy), end, new[] { new SKColor(255, 240, 210, (byte)(230 * k)), new SKColor(255, 200, 120, 0) }, SKShaderTileMode.Clamp);
        sp.StrokeWidth = i % 2 == 0 ? 3.2f : 1.8f; sp.Style = SKPaintStyle.Stroke; c.DrawLine(cx, cy, end.X, end.Y, sp);
    }
}
void Shock(SKCanvas c, float cx, float cy, float u)
{
    if (u <= 0 || u >= 1) return;
    float r = 40 + 1500 * Out(u);
    using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 30 * (1 - u) + 2, Color = new SKColor(255, 225, 160, (byte)(220 * (1 - u))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10), BlendMode = SKBlendMode.Plus };
    c.DrawOval(cx, cy, r, r * .85f, p);
}
void Rays(SKCanvas c, float cx, float cy, float t, float a)
{
    if (a <= 0) return;
    using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
    for (int i = 0; i < 14; i++)
    {
        float ang = i * MathF.Tau / 14 + t * .12f, w = .07f + .04f * MathF.Sin(t + i);
        using var path = new SKPath(); path.MoveTo(cx, cy);
        path.LineTo(cx + MathF.Cos(ang - w) * 1600, cy + MathF.Sin(ang - w) * 1600); path.LineTo(cx + MathF.Cos(ang + w) * 1600, cy + MathF.Sin(ang + w) * 1600); path.Close();
        p.Shader = SKShader.CreateRadialGradient(new SKPoint(cx, cy), 1400, new[] { gold.WithAlpha((byte)(70 * a)), gold.WithAlpha(0) }, SKShaderTileMode.Clamp);
        c.DrawPath(path, p);
    }
}
float Back(float x) { const float s = 1.70158f; x -= 1; return x <= -1 ? 0 : x >= 0 ? 1 : 1 + (s + 1) * x * x * x + s * x * x; }
void Slam(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, float u, float spacing = 0, float from = 2.2f, float rot = -8)
{
    if (u <= 0) return;
    float e = Back(Clamp01(u / .45f)), sc = from + (1 - from) * e;
    c.Save(); c.Translate(x, y); c.RotateDegrees(rot * (1 - Clamp01(u / .45f))); c.Scale(sc);
    Text(c, s, 0, 0, size, col, tf, Clamp01(u / .15f), spacing, glow: true);
    c.Restore();
}

// ---------------------------------------------------------------- the scenes
var lumenD = Designs.All.Where(d => d.IsLumen()).ToList(); var d3 = Designs.All.Where(d => d.Is3D()).ToList(); var rest = Designs.All.Where(d => !d.Is3D() && !d.IsLumen()).ToList();
var groups = new List<(string Title, List<Design> Items)>();
void Chunk(string title, List<Design> l) { for (int i = 0; i < l.Count; i += 3) groups.Add((title, l.Skip(i).Take(3).ToList())); }
Chunk("15 LUMEN CLASSICS", lumenD); Chunk("64 REAL 3D", d3); Chunk("29 GLASS, WATER & RGB", rest);
// 37 groups on the 37 bars from bar 3 to bar 40; the last group of a family keeps its own bar
float tTitle = beats[0], tDesigns = Bar(3), tBreak = Bar(40), tLive = Bar(44), tColours = beats[44 * 4 + 18], tOutro = 137.0f, tEnd = 158.85f;

void Intro(SKCanvas c, float t, float T)
{
    float k = Clamp01(t / 9.4f), implode = Clamp01((t - 9.35f) / .6f);
    c.Save(); float z = 1 + .12f * Ease(k); c.Scale(z, z, W / 2, H * .42f); c.RotateDegrees(6 * k, W / 2, H * .42f);
    Stars(c, t, Clamp01(t / 1.5f));
    Birth(c, W / 2, H * .42f, t, MathF.Pow(k, 1.4f) * (1 - .6f * implode), 0);
    c.Restore();
    float a = Window(t, 4.0f, 9.3f, .8f);
    Text(c, "produced by", W / 2, H * .68f, 40, soft, Fonts.Label, a, 10);
    Slam(c, "NemeSIS", W / 2, H * .68f + 110, 96, gold, Fonts.Orbitron, Clamp01((t - 4.6f) / 1.2f) * (a > 0 ? 1 : 0), 6, 1.4f, 0);
    Black(c, 1 - Clamp01(t / 1.2f)); Black(c, implode * .7f);
}
float letterStep = .3f;
void Title(SKCanvas c, float t, float T)
{
    Rays(c, W / 2, H * .42f, T, .6f + .8f * Pulse(T));
    Core(c, W / 2, H * .42f, .55f + .25f * Pulse(T), T);
    Shock(c, W / 2, H * .42f, t / 1.3f);
    Shock(c, W / 2, H * .42f, (t - (beats[4] - tTitle)) / 1.3f);
    Slam(c, "NemeSIS", W / 2, H * .40f, 128, gold, Fonts.Orbitron, t, 4);
    Slam(c, "SENTINEL", W / 2, H * .40f + 160, 128, white, Fonts.Orbitron, t - (beats[2] - tTitle), 8, 2.6f, 10);
    string fl = "FIRST LIGHT"; float t0 = beats[4] - tTitle;
    using (var p = new SKPaint { Typeface = Fonts.Exo, TextSize = 64, IsAntialias = true })
    {
        float total = p.MeasureText(fl) + 16 * (fl.Length - 1), x = W / 2 - total / 2;
        for (int i = 0; i < fl.Length; i++)
        {
            float u = t - t0 - i * letterStep, cw = p.MeasureText(fl[i].ToString());
            if (u > 0) { c.Save(); c.Translate(x + cw / 2, H * .40f + 300); c.Scale(1 + 1.2f * (1 - Back(Clamp01(u / .35f)))); Text(c, fl[i].ToString(), 0, 0, 64, gold, Fonts.Exo, Clamp01(u / .1f), 0, glow: true); c.Restore(); }
            x += cw + 16;
        }
    }
    Text(c, "Your hardware, in glass and light.", W / 2, H * .40f + 390, 38, soft, Fonts.Label, Clamp01((t - (beats[8] - tTitle)) / .6f));
}
void DesignsScene(SKCanvas c, float t, float T)
{
    int g = Math.Clamp((int)Math.Floor((T - tDesigns) / ((tBreak - tDesigns) / 37f)), 0, groups.Count - 1);
    // exact bar starts
    float start = Bar(3 + g), u = T - start; while (g + 1 < groups.Count && T >= Bar(4 + g)) { g++; start = Bar(3 + g); u = T - start; }
    while (g > 0 && T < start) { g--; start = Bar(3 + g); u = T - start; }
    var grp = groups[g]; bool newChapter = g == 0 || groups[g - 1].Title != grp.Title;
    float sc = 334f / 380, top = 600, gap = 19, x0 = (W - 3 * 334 - 2 * gap) / 2;
    int style = g % 6; float bt = Pulse(T); int bi = BeatAt(T);
    void Draw(int gi, float p, bool leaving)
    {
        var items = groups[gi].Items; float off = (3 - items.Count) * (334 + gap) / 2;
        for (int k = 0; k < items.Count; k++)
        {
            var d = items[k]; float q = Clamp01((p - (leaving ? 0 : k * .12f)) / (leaving ? .7f : .64f));
            float e = leaving ? Ease(q) : Back(q), cx = x0 + off + k * (334 + gap) + 167, cy = top + 1080 * sc / 2;
            float dx = 0, dy = 0, s = 1, rot = 0, sx = 1, a = 1;
            if (!leaving)
                switch (style)
                {
                    case 0: dx = (1 - e) * W; rot = 10 * (1 - e); break;
                    case 1: s = 1.6f - .6f * e; a = Clamp01(q * 2); break;
                    case 2: sx = Math.Max(.02f, e); rot = -6 * (1 - e); break;
                    case 3: dy = -(1 - e) * H; break;
                    case 4: dy = (1 - e) * H * .8f; rot = (k - 1) * 18 * (1 - e); break;
                    default: s = .2f + .8f * e; rot = 180 * (1 - e) * (k % 2 == 0 ? 1 : -1); a = Clamp01(q * 3); break;
                }
            else { dx = -e * W * (style % 2 == 0 ? 1 : -1); rot = -12 * e; a = 1 - e; s = 1 - .25f * e; }
            float beatS = leaving ? 1 : 1 + .03f * bt + (k == ((bi % 3) + 3) % 3 ? .035f * bt : 0);
            c.Save(); c.Translate(cx + dx, cy + dy); c.RotateDegrees(rot); c.Scale(sx * s * beatS, s * beatS);
            Sidebar(c, new VitraSettings { Design = d.Id }, Live(T + k * 1.7f), T, -167, -1080 * sc / 2, sc, a);
            if (!leaving && bt > .05f) using (var gl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = gold.WithAlpha((byte)(200 * bt)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawRoundRect(new SKRect(-167, -1080 * sc / 2, 167, 1080 * sc / 2), 16, 16, gl);
            c.Restore();
            if (!leaving)
            {
                int n = (int)Math.Ceiling(d.Name.Length * Clamp01((u - .25f) / .35f));
                Text(c, d.Name[..Math.Min(n, d.Name.Length)], cx + dx, top + 1080 * sc + 66 + dy * .3f, 32, white, Fonts.LabelSemi, a);
                int idx = Designs.All.ToList().IndexOf(d) + 1;
            }
        }
    }
    if (g > 0 && u < .45f) Draw(g - 1, u, true);
    Draw(g, u, false);
    Text(c, "108 DESIGNS", W / 2, 300, 34, soft, Fonts.Orbitron, 1, 10);
    if (newChapter) Slam(c, grp.Title, W / 2, 420, 66, gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    else Text(c, grp.Title, W / 2, 420, 66 * (1 + .04f * bt), gold, Fonts.Orbitron, 1, 5, glow: true);
    int shown = groups.Take(g).Sum(x => x.Items.Count) + grp.Items.Count;
    Text(c, shown + " / 108", W / 2, H - 170, 30, soft, Fonts.Exo, 1, 4);
}
var pages = new[] { ("settings-designs.png", "DESIGNS", "Search, favourites, 108 previews", new SKRect(240, 120, 980, 800)), ("settings-colours.png", "BACKGROUNDS", "16 colours · 9 live backgrounds", new SKRect(246, 450, 1156, 770)) };
var pageImg = pages.Select(p => Ui(p.Item1)).ToArray();
SKColor coverCol; using (var bmp = SKBitmap.FromImage(pageImg[0])) coverCol = bmp.GetPixel(100, 700);
void SettingsScene(SKCanvas c, float t, float T)
{
    int i = T < Bar(41) ? 0 : 1; float u = T - Bar(40 + i), len = Bar(41 + i) - Bar(40 + i);
    Text(c, "SETTINGS", W / 2, 300, 72, gold, Fonts.Orbitron, Clamp01(t / .6f), 8, glow: true);
    var img = pageImg[i]; float w = 1010, h = w * img.Height / img.Width;
    float e = Back(Clamp01(u / .6f)), z = 1 + .12f * Ease(Clamp01(u / len));
    var focus = pages[i].Item4; float fx = (focus.MidX - img.Width / 2f) * w / img.Width, fy = (focus.MidY - img.Height / 2f) * w / img.Width;
    c.Save(); c.Translate(W / 2 + (1 - e) * W * .9f, 900); c.RotateDegrees(-8 * (1 - e) + 1.5f * MathF.Sin(T * .6f)); c.Scale(z * (.85f + .15f * e));
    c.Translate(-fx * (z - 1) / z, -fy * (z - 1) / z);
    var dst = new SKRect(-w / 2, -h / 2, w / 2, h / 2);
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 26) }) c.DrawRoundRect(dst, 18, 18, sh);
    c.Save(); c.ClipRoundRect(new SKRoundRect(dst, 16), antialias: true); c.DrawImage(img, dst, hi);
    float k2 = w / img.Width; using (var cover = new SKPaint { Color = coverCol }) c.DrawRect(dst.Left, dst.Top + 725 * k2, 219 * k2, 75 * k2, cover);
    c.Restore();
    var fr = new SKRect(dst.Left + focus.Left * k2, dst.Top + focus.Top * k2, dst.Left + focus.Right * k2, dst.Top + focus.Bottom * k2);
    using (var mk = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = gold.WithAlpha((byte)(120 + 135 * Pulse(T))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) }) c.DrawRoundRect(fr, 12, 12, mk);
    c.Restore();
    Slam(c, pages[i].Item2, W / 2, 1450, 60, white, Fonts.Exo, u - .2f, 6, 1.8f, 0);
    Text(c, pages[i].Item3, W / 2, 1520, 34, soft, Fonts.Label, Clamp01((u - .5f) / .4f));
}
void EffectsScene(SKCanvas c, float t, float T)
{
    float u = T - Bar(42), len = tLive - Bar(42), k = Clamp01(u / (len - .3f));
    double temp = 20 + 80 * k, load = Math.Clamp((k - .55) / .4, 0, 1);
    var r = With(temp, temp - 4, .3 + .7 * load, .3 + .7 * load);
    if (temp >= 95) r.Alarm = $"CPU {Math.Round(temp)} °C";
    Text(c, "EFFECTS", W / 2, 300, 72, gold, Fonts.Orbitron, Clamp01(u / .5f), 8, glow: true);
    float sc = 1.08f; c.Save(); float z = 1 + .04f * MathF.Sin(u * 1.3f); c.Scale(z, z, W / 2, 1000); c.RotateDegrees(1.2f * MathF.Sin(u), W / 2, 1000);
    Sidebar(c, new VitraSettings { Design = "glass-cylinders" }, r, T, W / 2 - 380 * sc / 2, 390, sc);
    c.Restore();
    string label = temp < 35 ? "FROST" : temp < 72 ? "SLOSH" : temp < 85 ? "STEAM" : temp < 95 ? "RED WARNING" : "OVERHEAT ALARM";
    if (load > .85) label += " · SPARKS";
    Text(c, label, W / 2, H - 200, 58, temp >= 85 ? new SKColor(0xFF, 0x4D, 0x4D) : temp < 35 ? new SKColor(0x8F, 0xD8, 0xFF) : white, Fonts.Orbitron, 1, 5, glow: true);
    Text(c, Math.Round(temp) + " °C", W / 2, H - 130, 40, soft, Fonts.Exo, 1, 4);
}
var kinds = VitraSettings.LiveBackgrounds.Skip(1).ToArray();
void LiveScene(SKCanvas c, float t, float T)
{
    int b0 = BeatAt(tLive + .01f); int i = Math.Clamp((BeatAt(T) - b0) / 2, 0, kinds.Length - 1); float u = T - beats[b0 + i * 2];
    var r = Live(T);
    float e = Back(Clamp01(u / .35f)), z = 1.25f - .25f * e, rot = (i % 2 == 0 ? 6 : -6) * (1 - e);
    c.Save(); c.Scale(z * (1 + .03f * Pulse(T)), z * (1 + .03f * Pulse(T)), W / 2, H / 2); c.RotateDegrees(rot, W / 2, H / 2);
    Backdrop.Draw(c, kinds[i].Key, W, H, T, Math.Clamp(Energy(T) * 1.2, 0, 1), .3 + .5 * Clamp01((T - tLive) / 11));
    using (var dim = new SKPaint { Color = SKColors.Black.WithAlpha(110) }) c.DrawRect(-200, -200, W + 400, H + 400, dim);
    c.Restore();
    float sc = 1.2f; c.Save(); float bz = 1 + .025f * Pulse(T); c.Scale(bz, bz, W / 2, 1050);
    Sidebar(c, new VitraSettings { Design = "lumen-glass-tubes", LiveBackground = kinds[i].Key }, r, T, W / 2 - 380 * sc / 2, 470, sc);
    c.Restore();
    Text(c, "9 LIVE BACKGROUNDS", W / 2, 230, 56, gold, Fonts.Orbitron, 1, 5, glow: true);
    Slam(c, kinds[i].Name.ToUpperInvariant(), W / 2, 360, 78, white, Fonts.Orbitron, u, 8, 2.0f, i % 2 == 0 ? -10 : 10);
}
var cols = VitraSettings.Backgrounds;
void ColoursScene(SKCanvas c, float t, float T)
{
    int b0 = BeatAt(tColours + .01f);
    float z = 1 + .08f * Clamp01(t / (tOutro - tColours)) + .02f * Pulse(T), sc = 196f / 380;
    c.Save(); c.Scale(z, z, W / 2, H / 2); c.RotateDegrees(-2 + 4 * Clamp01(t / 9f), W / 2, H / 2);
    for (int k = 0; k < 16; k++)
    {
        int col = k % 4, row = k / 4; float x = 60 + col * (196 + 32), y = 250 + row * (380 + 14);
        float u = T - (tColours + .15f + k * .5f);
        if (u <= 0) continue;
        float e = Back(Clamp01(u / .4f));
        var set = new VitraSettings { Design = Designs.All[(k * 7 + 3) % Designs.All.Count].Id, Background = cols[k].Key };
        c.Save(); c.Translate(x + 98, y + 170); c.Scale(Math.Max(.02f, e), 1); c.RotateDegrees(8 * (1 - e));
        c.Save(); c.ClipRect(new SKRect(-98, -170, 98, 170));
        Sidebar(c, set, Live(T + k), T, -98, -170, sc, 1);
        c.Restore(); c.Restore();
        Text(c, cols[k].Name, x + 98, y + 370, 22, soft, Fonts.Label, Clamp01(u / .3f));
    }
    c.Restore();
    Slam(c, "16 BACKGROUND COLOURS", W / 2, 170, 50, gold, Fonts.Orbitron, t, 5, 2.0f, 0);
}
void Outro(SKCanvas c, float t, float T)
{
    float k = Clamp01(t / 6.5f);
    float fade = Clamp01((t - 17.5f) / 3);
    c.Save(); c.RotateDegrees(4 * t / 20, W / 2, H * .42f);
    Stars(c, t, 1 - fade);
    Birth(c, W / 2, H * .42f, t + 30, (.4f + .6f * Ease(k)) * (1 - fade), 1.3f);
    Rays(c, W / 2, H * .42f, T, Window(t, 6.5f, 15f, 1.5f) * .8f);
    c.Restore();
    Shock(c, W / 2, H * .42f, (t - 6.5f) / 1.6f);
    float a1 = Window(t, .8f, 6.4f, 1.0f);
    Text(c, "NemeSIS Sentinel", W / 2, H * .62f, 80, white, Fonts.Orbitron, a1, 4, glow: true);
    Text(c, "has been born", W / 2, H * .62f + 100, 56, soft, Fonts.Label, Window(t, 2.0f, 6.4f, 1.0f), 8);
    float a2 = Window(t, 6.5f, 13.6f, 1.0f);
    Text(c, "→", W / 2, H * .62f - 30, 60, gold, Fonts.Label, a2);
    Slam(c, "FIRST LIGHT", W / 2, H * .62f + 90, 104, gold, Fonts.Orbitron, (t - 6.5f) * (a2 > 0 ? 1 : 0), 10, 1.8f, 0);
    Text(c, "Version 1.0.0", W / 2, H * .62f + 180, 40, soft, Fonts.Exo, Window(t, 7.6f, 13.6f, 1), 6);
    float a3 = Window(t, 13.8f, 18.0f, 1.0f);
    Logo(c, W / 2, H * .40f, 230, a3);
    Text(c, "produced by NemeSIS", W / 2, H * .40f + 210, 50, gold, Fonts.Orbitron, a3, 3, glow: true);
    Text(c, "made with love ♥", W / 2, H * .40f + 290, 42, white, Fonts.LabelSemi, a3, 3);
    Text(c, "Music: Katharsis · NemeSIS", W / 2, H * .40f + 360, 30, soft, Fonts.Label, a3);
    float a4 = Window(t, 18.1f, 23.5f, .9f);
    Text(c, "Yes, Gregor –", W / 2, H * .45f, 76, gold, Fonts.Exo, a4, 3, glow: true);
    Text(c, "it will be online soon.", W / 2, H * .45f + 100, 54, white, Fonts.LabelSemi, a4, 2);
    Black(c, Clamp01((t - (tEnd - tOutro - 1.2f)) / 1.15f));
}


// ---------------------------------------------------------------- TikTok cut (60 s): song 6.38–54.08 s, then the quiet ending 146.55–158.85 s
bool tiktok = args.Contains("--tiktok");
const float tkSongA = 6.38f, tkEnd = 60f;
float tkSplit = 0, tkSongB = 0; // set after the beats are known: the outro starts on the bar after the effects
float SongTime(float v) => !tiktok ? v : v < tkSplit ? tkSongA + v : tkSongB + (v - tkSplit);
List<(string Title, List<Design> Items)> Pick(string title, params string[] ids) { var l = ids.Select(Designs.Get).ToList(); var r = new List<(string, List<Design>)>(); for (int i = 0; i < l.Count; i += 3) r.Add((title, l.Skip(i).Take(3).ToList())); return r; }
var tkGroups = new List<(string Title, List<Design> Items)>();
tkGroups.AddRange(Pick("15 LUMEN CLASSICS", lumenD.Select(d => d.Id).ToArray()));
tkGroups.AddRange(Pick("64 REAL 3D", "3d-coolant-loop", "3d-nixie-tubes", "3d-plasma-globes", "3d-glass-helix", "3d-lava-lamps", "3d-crystal-cluster", "3d-vu-meter", "3d-ringed-planet", "3d-galileo", "3d-server-rack", "3d-edison-bulbs", "3d-cooling-tower"));
int tkB0 = 8; // the designs start on beat 8 (bar 2)
float BeatT(int i) => beats[Math.Clamp(i, 0, beats.Length - 1)];
void TkIntro(SKCanvas c, float t, float T)
{
    float k = Clamp01(.35f + t / 3.3f), implode = Clamp01((t - 3.15f) / .45f);
    c.Save(); float z = 1 + .15f * k; c.Scale(z, z, W / 2, H * .42f); c.RotateDegrees(8 * k, W / 2, H * .42f);
    Stars(c, t + 5, 1);
    Birth(c, W / 2, H * .42f, t * 2 + 4, MathF.Pow(k, 1.3f) * (1 - .6f * implode), 0);
    c.Restore();
    Text(c, "produced by", W / 2, H * .68f, 40, soft, Fonts.Label, Clamp01((t - .2f) / .4f) * (1 - implode), 10);
    Slam(c, "NemeSIS", W / 2, H * .68f + 110, 96, gold, Fonts.Orbitron, (t - .5f) * (1 - implode > 0 ? 1 : 0), 6, 1.5f, 0);
    Black(c, 1 - Clamp01(t / .3f)); Black(c, implode * .7f);
}
void TkGroups(SKCanvas c, float t, float T)
{
    int bi = BeatAt(T), g = Math.Clamp((bi - tkB0) / 4, 0, tkGroups.Count - 1);
    float start = BeatT(tkB0 + g * 4), u = T - start;
    var grp = tkGroups[g]; bool newChapter = g == 0 || tkGroups[g - 1].Title != grp.Title;
    float sc = 334f / 380, top = 600, gap = 19, x0 = (W - 3 * 334 - 2 * gap) / 2;
    int style = g % 6; float bt = Pulse(T);
    void Draw(int gi, float p, bool leaving)
    {
        var items = tkGroups[gi].Items; float off = (3 - items.Count) * (334 + gap) / 2;
        for (int k = 0; k < items.Count; k++)
        {
            var d = items[k]; float q = Clamp01((p - (leaving ? 0 : k * .1f)) / (leaving ? .6f : .55f));
            float e = leaving ? Ease(q) : Back(q), cx = x0 + off + k * (334 + gap) + 167, cy = top + 1080 * sc / 2;
            float dx = 0, dy = 0, s = 1, rot = 0, sx = 1, a = 1;
            if (!leaving)
                switch (style)
                {
                    case 0: dx = (1 - e) * W; rot = 10 * (1 - e); break;
                    case 1: s = 1.6f - .6f * e; a = Clamp01(q * 2); break;
                    case 2: sx = Math.Max(.02f, e); rot = -6 * (1 - e); break;
                    case 3: dy = -(1 - e) * H; break;
                    case 4: dy = (1 - e) * H * .8f; rot = (k - 1) * 18 * (1 - e); break;
                    default: s = .2f + .8f * e; rot = 180 * (1 - e) * (k % 2 == 0 ? 1 : -1); a = Clamp01(q * 3); break;
                }
            else { dx = -e * W * (style % 2 == 0 ? 1 : -1); rot = -12 * e; a = 1 - e; s = 1 - .25f * e; }
            float beatS = leaving ? 1 : 1 + .03f * bt + (k == ((bi % 3) + 3) % 3 ? .035f * bt : 0);
            c.Save(); c.Translate(cx + dx, cy + dy); c.RotateDegrees(rot); c.Scale(sx * s * beatS, s * beatS);
            Sidebar(c, new VitraSettings { Design = d.Id }, Live(T + k * 1.7f), T, -167, -1080 * sc / 2, sc, a);
            if (!leaving && bt > .05f) using (var gl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = gold.WithAlpha((byte)(200 * bt)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawRoundRect(new SKRect(-167, -1080 * sc / 2, 167, 1080 * sc / 2), 16, 16, gl);
            c.Restore();
            if (!leaving) { int n = (int)Math.Ceiling(d.Name.Length * Clamp01((u - .2f) / .3f)); Text(c, d.Name[..Math.Min(n, d.Name.Length)], cx + dx, top + 1080 * sc + 66 + dy * .3f, 32, white, Fonts.LabelSemi, a); }
        }
    }
    if (g > 0 && u < .4f) Draw(g - 1, u, true);
    Draw(g, u, false);
    Text(c, "108 DESIGNS", W / 2, 300, 34, soft, Fonts.Orbitron, 1, 10);
    if (newChapter) Slam(c, grp.Title, W / 2, 420, 64, gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    else Text(c, grp.Title, W / 2, 420, 64 * (1 + .04f * bt), gold, Fonts.Orbitron, 1, 5, glow: true);
}
var tkKinds = new[] { "ocean", "aurora", "stars", "lava", "matrix", "sunset" }.Select(k => VitraSettings.LiveBackgrounds.First(x => x.Key == k)).ToArray();
int tkLiveB = tkB0 + 36;
void TkLive(SKCanvas c, float t, float T)
{
    int i = Math.Clamp((BeatAt(T) - tkLiveB) / 2, 0, tkKinds.Length - 1); float u = T - BeatT(tkLiveB + i * 2);
    float e = Back(Clamp01(u / .3f)), z = 1.25f - .25f * e, rot = (i % 2 == 0 ? 6 : -6) * (1 - e);
    c.Save(); c.Scale(z * (1 + .03f * Pulse(T)), z * (1 + .03f * Pulse(T)), W / 2, H / 2); c.RotateDegrees(rot, W / 2, H / 2);
    Backdrop.Draw(c, tkKinds[i].Key, W, H, T, Math.Clamp(Energy(T) * 1.2, 0, 1), .5);
    using (var dim = new SKPaint { Color = SKColors.Black.WithAlpha(110) }) c.DrawRect(-200, -200, W + 400, H + 400, dim);
    c.Restore();
    float sc = 1.2f; c.Save(); float bz = 1 + .025f * Pulse(T); c.Scale(bz, bz, W / 2, 1050);
    Sidebar(c, new VitraSettings { Design = "lumen-glass-tubes", LiveBackground = tkKinds[i].Key }, Live(T), T, W / 2 - 380 * sc / 2, 470, sc);
    c.Restore();
    Text(c, "9 LIVE BACKGROUNDS", W / 2, 230, 56, gold, Fonts.Orbitron, 1, 5, glow: true);
    Slam(c, tkKinds[i].Name.ToUpperInvariant(), W / 2, 360, 78, white, Fonts.Orbitron, u, 8, 2.0f, i % 2 == 0 ? -10 : 10);
}
int tkFxB = tkLiveB + 12;
void TkEffects(SKCanvas c, float t, float T)
{
    float k = Clamp01((T - BeatT(tkFxB)) / (BeatT(tkFxB + 8) - BeatT(tkFxB) - .2f));
    double temp = 22 + 78 * k, load = Math.Clamp((k - .5) / .4, 0, 1);
    var r = With(temp, temp - 4, .3 + .7 * load, .3 + .7 * load);
    if (temp >= 95) r.Alarm = $"CPU {Math.Round(temp)} °C";
    Slam(c, "LIVE EFFECTS", W / 2, 300, 72, gold, Fonts.Orbitron, t, 8, 2.0f, 0);
    float sc = 1.08f; c.Save(); float z = 1 + .03f * Pulse(T); c.Scale(z, z, W / 2, 1000);
    Sidebar(c, new VitraSettings { Design = "glass-cylinders" }, r, T, W / 2 - 380 * sc / 2, 390, sc);
    c.Restore();
    string label = temp < 35 ? "FROST" : temp < 72 ? "SLOSH" : temp < 85 ? "STEAM" : temp < 95 ? "RED WARNING" : "OVERHEAT ALARM";
    if (load > .85) label += " · SPARKS";
    Text(c, label, W / 2, H - 200, 58, temp >= 85 ? new SKColor(0xFF, 0x4D, 0x4D) : temp < 35 ? new SKColor(0x8F, 0xD8, 0xFF) : white, Fonts.Exo, 1, 5, glow: true);
    Text(c, Math.Round(temp) + " °C", W / 2, H - 130, 40, soft, Fonts.Exo, 1, 4);
}
int tkColB = tkFxB + 8;
void TkColours(SKCanvas c, float t, float T)
{
    float z = 1 + .06f * Clamp01(t / 4.8f) + .02f * Pulse(T), sc = 196f / 380;
    c.Save(); c.Scale(z, z, W / 2, H / 2); c.RotateDegrees(-2 + 4 * Clamp01(t / 4.8f), W / 2, H / 2);
    for (int k = 0; k < 16; k++)
    {
        int col = k % 4, row = k / 4; float x = 60 + col * (196 + 32), y = 250 + row * (380 + 14);
        float u = t - k * .15f; if (u <= 0) continue;
        float e = Back(Clamp01(u / .35f));
        var set = new VitraSettings { Design = Designs.All[(k * 7 + 3) % Designs.All.Count].Id, Background = cols[k].Key };
        c.Save(); c.Translate(x + 98, y + 170); c.Scale(Math.Max(.02f, e), 1); c.RotateDegrees(8 * (1 - e));
        c.Save(); c.ClipRect(new SKRect(-98, -170, 98, 170));
        Sidebar(c, set, Live(T + k), T, -98, -170, sc, 1);
        c.Restore(); c.Restore();
        Text(c, cols[k].Name, x + 98, y + 370, 22, soft, Fonts.Label, Clamp01(u / .3f));
    }
    c.Restore();
    Slam(c, "16 BACKGROUND COLOURS", W / 2, 170, 50, gold, Fonts.Orbitron, t, 5, 2.0f, 0);
}
void TkOutro(SKCanvas c, float t, float T)
{
    float L = tkEnd - tkSplit; // about 17 s
    float fade = Clamp01((t - (L - 2.2f)) / 2);
    c.Save(); c.RotateDegrees(4 * t / 17, W / 2, H * .42f);
    Stars(c, t, 1 - fade);
    Birth(c, W / 2, H * .42f, t * 1.4f + 30, (.45f + .55f * Ease(Clamp01(t / 4))) * (1 - fade), 1.3f);
    Rays(c, W / 2, H * .42f, t, Window(t, 4.6f, 9.6f, 1f) * .8f);
    c.Restore();
    Shock(c, W / 2, H * .42f, t / 1.3f);
    Shock(c, W / 2, H * .42f, (t - 4.6f) / 1.5f);
    Text(c, "NemeSIS Sentinel", W / 2, H * .62f, 80, white, Fonts.Orbitron, Window(t, .3f, 4.4f, .7f), 4, glow: true);
    Text(c, "has been born", W / 2, H * .62f + 100, 56, soft, Fonts.Label, Window(t, 1.1f, 4.4f, .7f), 8);
    float a2 = Window(t, 4.6f, 9.4f, .7f);
    Text(c, "→", W / 2, H * .62f - 40, 60, gold, Fonts.Label, a2);
    Slam(c, "FIRST LIGHT", W / 2, H * .62f + 60, 104, gold, Fonts.Orbitron, (t - 4.6f) * (a2 > 0 ? 1 : 0), 10, 1.8f, 0);
    Text(c, "Version 1.0.0", W / 2, H * .62f + 150, 40, soft, Fonts.Exo, Window(t, 5.3f, 9.4f, .7f), 6);
    float a3 = Window(t, 9.6f, 13.6f, .7f);
    Logo(c, W / 2, H * .40f, 230, a3);
    Text(c, "produced by NemeSIS", W / 2, H * .40f + 210, 50, gold, Fonts.Orbitron, a3, 3, glow: true);
    Text(c, "made with love ♥", W / 2, H * .40f + 290, 42, white, Fonts.LabelSemi, a3, 3);
    Text(c, "Music: Katharsis · NemeSIS", W / 2, H * .40f + 360, 30, soft, Fonts.Label, a3);
    float a4 = Window(t, 13.7f, L + 1, .6f);
    Text(c, "Yes, Gregor –", W / 2, H * .45f, 76, gold, Fonts.Exo, a4, 3, glow: true);
    Text(c, "it will be online soon.", W / 2, H * .45f + 100, 54, white, Fonts.LabelSemi, a4, 2);
    Black(c, Clamp01((t - (L - .8f)) / .7f));
}

// ---------------------------------------------------------------- timeline, camera, beat flashes
var filmScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, Intro, 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold), ("3-designs", tDesigns, tBreak, DesignsScene, 1, gold),
    ("4-settings", tBreak, Bar(42), SettingsScene, .35f, blue), ("5-effects", Bar(42), tLive, EffectsScene, .35f, new SKColor(255, 90, 60)),
    ("6-live", tLive, tColours, LiveScene, 1, violet), ("7-colours", tColours, tOutro, ColoursScene, 1, gold), ("8-outro", tOutro, tEnd, Outro, 0, gold),
};
if (tiktok) letterStep = .17f;
float V(float song) => song - tkSongA; // video time of a song time (first part)
tkSplit = V(BeatT(tkColB)); tkSongB = 158.85f - (tkEnd - tkSplit);
var tkScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("t1-intro", 0, V(beats[0]), TkIntro, 0, violet), ("t2-title", V(beats[0]), V(BeatT(tkB0)), Title, .8f, gold),
    ("t3-designs", V(BeatT(tkB0)), V(BeatT(tkLiveB)), TkGroups, 1, gold), ("t4-live", V(BeatT(tkLiveB)), V(BeatT(tkFxB)), TkLive, 1, violet),
    ("t5-effects", V(BeatT(tkFxB)), tkSplit, TkEffects, 1, new SKColor(255, 90, 60)),
    ("t7-outro", tkSplit, tkEnd, TkOutro, 0, gold),
};
var scenes = tiktok ? tkScenes : filmScenes;
float endTime = tiktok ? tkEnd : tEnd;
using var surface = SKSurface.Create(new SKImageInfo(W, H, SKColorType.Rgba8888, SKAlphaType.Premul));
var canvas = surface.Canvas;
void Frame(int si, float vT)
{
    var sc = scenes[si]; float t = vT - sc.Start, T = SongTime(vT);
    canvas.Clear(SKColors.Black);
    if (!sc.Name.EndsWith("intro") && !sc.Name.EndsWith("outro")) Background(canvas, T, sc.Tint, .8f);
    else using (var p = new SKPaint { Color = new SKColor(1, 1, 3) }) canvas.DrawRect(0, 0, W, H, p);
    float pl = Pulse(T), dn = Down(T); int bi = Math.Max(0, BeatAt(T));
    canvas.Save();
    if (sc.Cam > 0)
    {
        float z = 1 + sc.Cam * (.018f * pl + .03f * dn), rot = sc.Cam * (.7f * MathF.Sin(T * .37f) + 1.6f * dn * ((bi / 4) % 2 == 0 ? 1 : -1));
        var rnd = new Random(bi); float sh = sc.Cam * 9 * dn;
        canvas.Translate(((float)rnd.NextDouble() - .5f) * sh, ((float)rnd.NextDouble() - .5f) * sh);
        canvas.Scale(z, z, W / 2, H / 2); canvas.RotateDegrees(rot, W / 2, H / 2);
    }
    sc.Draw(canvas, t, T);
    canvas.Restore();
    // chromatic split on the "one" of each bar
    float gk = sc.Cam * dn * .9f;
    if (gk > .08f)
    {
        using var snap = surface.Snapshot(); float off = 14 * gk;
        using var red = new SKPaint { BlendMode = SKBlendMode.Plus, ColorFilter = SKColorFilter.CreateColorMatrix(new float[] { .5f * gk, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0 }) };
        using var cyan = new SKPaint { BlendMode = SKBlendMode.Plus, ColorFilter = SKColorFilter.CreateColorMatrix(new float[] { 0, 0, 0, 0, 0, 0, .35f * gk, 0, 0, 0, 0, 0, .5f * gk, 0, 0, 0, 0, 0, 1, 0 }) };
        canvas.DrawImage(snap, off, 0, red); canvas.DrawImage(snap, -off, 0, cyan);
    }
    if (sc.Cam > 0)
        using (var fl = new SKPaint { Color = new SKColor(255, 245, 225, (byte)(255 * Clamp01(sc.Cam * (.16f * dn + .04f * pl)))), BlendMode = SKBlendMode.Plus }) canvas.DrawRect(0, 0, W, H, fl);
    if (sc.Name.EndsWith("title")) using (var fl = new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * Clamp01(1 - t / .5f))) }) canvas.DrawRect(0, 0, W, H, fl);
    Vignette(canvas); Bars(canvas);
}
if (stills != null)
{
    foreach (float gt in stills)
    {
        int si = Array.FindLastIndex(scenes, s => gt >= s.Start); Frame(Math.Max(0, si), gt);
        using var img = surface.Snapshot(); using var data = img.Encode(SKEncodedImageFormat.Jpeg, 88);
        File.WriteAllBytes(Path.Combine(outDir, $"still-{gt:000.00}.jpg"), data.ToArray());
    }
    Console.WriteLine("stills ok"); return;
}
var only = Environment.GetEnvironmentVariable("SCENES")?.Split(',');
var buf = new byte[W * H * 4];
var pin = System.Runtime.InteropServices.GCHandle.Alloc(buf, System.Runtime.InteropServices.GCHandleType.Pinned);
var ptr = pin.AddrOfPinnedObject();
int totalFrames = (int)Math.Round(endTime * FPS);
for (int si = 0; si < scenes.Length; si++)
{
    var sc = scenes[si];
    int f0 = (int)Math.Round(sc.Start * FPS), f1 = si == scenes.Length - 1 ? totalFrames : (int)Math.Round(sc.End * FPS);
    if (only != null && !only.Contains(sc.Name)) continue;
    string tmp = Path.Combine(outDir, sc.Name + ".part.mp4"), fin = Path.Combine(outDir, sc.Name + ".mp4");
    var psi = new ProcessStartInfo("ffmpeg", $"-y -v error -f rawvideo -pix_fmt rgba -s {W}x{H} -r {FPS} -i - -c:v libx264 -crf 18 -preset veryfast -pix_fmt yuv420p -r {FPS} \"{tmp}\"") { RedirectStandardInput = true, UseShellExecute = false };
    using var ff = Process.Start(psi)!;
    var stdin = ff.StandardInput.BaseStream;
    for (int f = f0; f < f1; f++)
    {
        Frame(si, f / (float)FPS);
        canvas.Flush();
        surface.ReadPixels(new SKImageInfo(W, H, SKColorType.Rgba8888, SKAlphaType.Premul), ptr, W * 4, 0, 0);
        stdin.Write(buf, 0, buf.Length);
    }
    stdin.Close(); ff.WaitForExit();
    if (ff.ExitCode != 0) throw new Exception("ffmpeg failed: " + sc.Name);
    File.Move(tmp, fin, true);
    Console.WriteLine($"{sc.Name}: {f1 - f0} frames");
}
Console.WriteLine("film ok");
