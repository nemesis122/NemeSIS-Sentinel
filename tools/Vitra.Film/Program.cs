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
var bj = System.Text.Json.JsonDocument.Parse(File.ReadAllText(args.SkipWhile(a => a != "--beats").Skip(1).FirstOrDefault() ?? Path.Combine(AppContext.BaseDirectory, "beats.json"))).RootElement;
float[] beats = bj.GetProperty("beats").EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
float[] kicks = bj.GetProperty("kick").EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
bool longFx = args.Contains("--long-fx");
bool switchTk = args.Contains("--switch-tiktok");
bool zoomFx = args.Contains("--new-zoom");
bool allEffects = args.Contains("--every-effect");
bool newFx = args.Contains("--new-fx") || zoomFx || allEffects;
float[] energy = bj.GetProperty("energy").EnumerateArray().Select(x => (float)x.GetDouble()).ToArray();
float Energy(float t) => energy[Math.Clamp((int)(t * FPS), 0, energy.Length - 1)];
/// <summary>Index of the last beat at time t (-1 before the first).</summary>
int BeatAt(float t) { int i = Array.BinarySearch(beats, t); if (i < 0) i = ~i - 1; return i; }
float SinceBeat(float t) { int i = BeatAt(t); return i < 0 ? 99 : t - beats[i]; }
/// <summary>1 on a beat, falling off quickly; stronger on the "one" of each bar and on hard kicks.</summary>
float Pulse(float t) { int i = BeatAt(t); if (i < 0) return 0; float k = .55f + .45f * kicks[i] + (i % 4 == 0 ? .35f : 0); return k * MathF.Exp(-(t - beats[i]) * 7f); }
float Down(float t) { int i = BeatAt(t); if (i < 0 || i % 4 != 0) return 0; return MathF.Exp(-(t - beats[i]) * 6f); }
float BeatT0(int i) => beats[Math.Clamp(i, 0, beats.Length - 1)];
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
bool longNew = args.Contains("--new-fx") && args.Contains("--long-fx");
if (longNew)
{
    // the long cut with everything new: only the new families
    groups.Clear();
    Chunk("36 LUXURY 3D", Designs.All.Where(d => d.IsLuxury()).ToList()); Chunk("40 ALL VALUES", Designs.All.Where(d => d.IsAllValues()).ToList());
    Chunk("12 GLASS TECH", Designs.All.Where(d => d.Family == "Glass tech").ToList()); Chunk("9 AURORA GLASS", Designs.All.Where(d => d.Family == "Aurora Glass").ToList());
}
int groupTotal = groups.Sum(g => g.Items.Count);
// a jelly wobble on the beat: the sidebars squash and spring back, stronger on every second beat
float Wob(float T, int k) { if (!args.Contains("--new-fx")) return 0; int i = BeatAt(T); if (i < 0) return 0; float sb = T - beats[i]; return (i % 2 == 0 ? .05f : .028f) * MathF.Exp(-sb * 6.5f) * MathF.Sin(sb * 30 + k * .6f); }
// 37 groups on the 37 bars from bar 3 to bar 40; the last group of a family keeps its own bar
float tTitle = beats[0], tDesigns = Bar(3), tBreak = Bar(40), tLive = Bar(44), tColours = beats[44 * 4 + 18], tOutro = 137.0f, tEnd = 158.85f;
// bar layout of the film; the long cut lays the same scenes on the bars of its own song (129 BPM, 193 bars)
int dB0 = 3, gLen = 1, sB0 = 40, sLen = 1, eB0 = 42, lvLen = 2; float tColEnd = tOutro, outroLen = 21.85f, introLen = 9.9846f;
if (args.Contains("--long-fx"))
{
    tTitle = Bar(8); dB0 = 12; gLen = 2; tDesigns = Bar(12); tBreak = Bar(86); sB0 = 86; eB0 = 88; tLive = Bar(91); lvLen = 4;
    tColours = Bar(100); tColEnd = Bar(105); tOutro = Bar(185); tEnd = 358f;
}
bool layouts = args.Contains("--layouts");
bool ideasMode = args.Contains("--ideas") || args.Contains("--premium") || args.Contains("--real-drafts");
if (layouts || ideasMode) { tTitle = Bar(3); tDesigns = Bar(6); tOutro = Bar(46); tEnd = 133.0f; }
int mix = args.Contains("--mix") ? int.Parse(args.SkipWhile(a => a != "--mix").Skip(1).First()) : 0;
bool shakeFx = args.Contains("--shake") || mix > 0;
if (shakeFx) { tTitle = Bar(3); tDesigns = Bar(6); tOutro = Bar(47); tEnd = 133.0f; }

void Intro(SKCanvas c, float t, float T)
{
    float k = Clamp01(t / 9.4f), implode = Clamp01((t - 9.35f) / .6f);
    c.Save(); float z = 1 + .12f * Ease(k); c.Scale(z, z, W / 2, H * .42f); c.RotateDegrees(6 * k, W / 2, H * .42f);
    Stars(c, t, Clamp01(t / 1.5f));
    Birth(c, W / 2, H * .42f, t, MathF.Pow(k, 1.4f) * (1 - .6f * implode), 0);
    c.Restore();
    float a = Window(t, 4.0f, 9.3f, .8f);
    if (allEffects)
    {
        Slam(c, "NemeSIS", W / 2, H * .68f, 96, gold, Fonts.Orbitron, Clamp01((t - 4.2f) / 1.2f) * (a > 0 ? 1 : 0), 6, 1.4f, 0);
        Text(c, "presents", W / 2, H * .68f + 90, 44, soft, Fonts.Label, Window(t, 5.6f, 9.3f, .7f), 12);
    }
    else
    {
        Text(c, "produced by", W / 2, H * .68f, 40, soft, Fonts.Label, a, 10);
        Slam(c, "NemeSIS", W / 2, H * .68f + 110, 96, gold, Fonts.Orbitron, Clamp01((t - 4.6f) / 1.2f) * (a > 0 ? 1 : 0), 6, 1.4f, 0);
    }
    Black(c, 1 - Clamp01(t / 1.2f)); Black(c, implode * .7f);
}
float letterStep = .3f;
void Title(SKCanvas c, float t, float T)
{
    Rays(c, W / 2, H * .42f, T, .6f + .8f * Pulse(T));
    Core(c, W / 2, H * .42f, .55f + .25f * Pulse(T), T);
    Shock(c, W / 2, H * .42f, t / 1.3f);
    Shock(c, W / 2, H * .42f, (t - (BeatT0(BeatAt(tTitle + .01f) + 4) - tTitle)) / 1.3f);
    Slam(c, "NemeSIS", W / 2, H * .40f, 128, gold, Fonts.Orbitron, t, 4);
    Slam(c, "SENTINEL", W / 2, H * .40f + 160, 128, white, Fonts.Orbitron, t - (BeatT0(BeatAt(tTitle + .01f) + 2) - tTitle), 8, 2.6f, 10);
    string fl = args.Contains("--real-drafts") ? (Environment.GetEnvironmentVariable("RDTITLE") ?? $"{Designs.All.Count(d => d.Id.StartsWith("draft-"))} NEW DESIGNS") : ideasMode ? "NEW IDEAS" : mix == 5 ? "EXPLAINED" : mix == 4 ? "GLASS & WATER" : mix == 1 ? "LUXURY 3D" : mix == 2 ? "GLASS & AURORA" : mix == 3 ? "SOFT CHANGE" : layouts ? "EVERY LAYOUT" : switchTk ? "LIQUID LUXURY" : allEffects ? "EVERY EFFECT" : newFx ? "WHAT'S NEW" : "FIRST LIGHT"; float t0 = BeatT0(BeatAt(tTitle + .01f) + 4) - tTitle;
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
    Text(c, args.Contains("--real-drafts") ? "Exactly as the sidebar draws them." : ideasMode ? "Drafts – nothing built in yet." : mix == 5 ? "What it is – and how we built it." : mix == 4 ? "Liquid you can almost touch." : mix == 1 ? "Metal, gold, crystal – and liquid." : mix == 2 ? "Liquid in technical glass." : mix == 3 ? "Every design melts into the next." : layouts ? "Right, left, top, bottom, full screen." : switchTk ? "The best designs. Version 1.2.0" : allEffects ? "Every effect, every animation, up close." : newFx ? "New designs, effects and features." : "Your hardware, in glass and light.", W / 2, H * .40f + 390, 38, soft, Fonts.Label, Clamp01((t - (BeatT0(BeatAt(tTitle + .01f) + 8) - tTitle)) / .6f));
}
void DesignsScene(SKCanvas c, float t, float T)
{
    int g = Math.Clamp((int)Math.Floor((T - tDesigns) / ((tBreak - tDesigns) / 37f)), 0, groups.Count - 1);
    // exact bar starts
    float start = Bar(dB0 + g * gLen), u = T - start; while (g + 1 < groups.Count && T >= Bar(dB0 + (g + 1) * gLen)) { g++; start = Bar(dB0 + g * gLen); u = T - start; }
    while (g > 0 && T < start) { g--; start = Bar(dB0 + g * gLen); u = T - start; }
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
            c.Save(); c.Translate(cx + dx, cy + dy); c.RotateDegrees(rot); float wb = leaving ? 0 : Wob(T, k); c.Scale(sx * s * beatS * (1 + wb), s * beatS * (1 - wb));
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
    Text(c, longNew ? groupTotal + " NEW DESIGNS" : "108 DESIGNS", W / 2, 300, 34, soft, Fonts.Orbitron, 1, 10);
    if (newChapter) Slam(c, grp.Title, W / 2, 420, 66, gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    else Text(c, grp.Title, W / 2, 420, 66 * (1 + .04f * bt), gold, Fonts.Orbitron, 1, 5, glow: true);
    int shown = groups.Take(g).Sum(x => x.Items.Count) + grp.Items.Count;
    Text(c, shown + " / " + (longNew ? groupTotal : 108), W / 2, H - 170, 30, soft, Fonts.Exo, 1, 4);
}
var pages = new[] { ("settings-designs.png", "DESIGNS", "Groups, live previews, 211 designs", new SKRect(240, 120, 980, 800)), ("settings-colours.png", "BACKGROUNDS", "16 colours · 9 live backgrounds", new SKRect(246, 450, 1156, 770)) };
var pageImg = pages.Select(p => Ui(p.Item1)).ToArray();
SKColor coverCol; using (var bmp = SKBitmap.FromImage(pageImg[0])) coverCol = bmp.GetPixel(100, 700);
void SettingsScene(SKCanvas c, float t, float T)
{
    int i = T < Bar(sB0 + sLen) ? 0 : 1; float u = T - Bar(sB0 + i * sLen), len = Bar(sB0 + (i + 1) * sLen) - Bar(sB0 + i * sLen);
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
    float u = T - Bar(eB0), len = tLive - Bar(eB0), k = Clamp01(u / (len - .3f));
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
    int b0 = BeatAt(tLive + .01f); int i = Math.Clamp((BeatAt(T) - b0) / lvLen, 0, kinds.Length - 1); float u = T - beats[b0 + i * lvLen];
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
    float z = 1 + .08f * Clamp01(t / (tColEnd - tColours)) + .02f * Pulse(T), sc = 196f / 380;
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
    Text(c, newFx ? "keeps growing" : "has been born", W / 2, H * .62f + 100, 56, soft, Fonts.Label, Window(t, 2.0f, 6.4f, 1.0f), 8);
    float a2 = Window(t, 6.5f, 13.6f, 1.0f);
    Text(c, "→", W / 2, H * .62f - 30, 60, gold, Fonts.Label, a2);
    Slam(c, newFx ? Designs.All.Count + " DESIGNS" : "FIRST LIGHT", W / 2, H * .62f + 90, 104, gold, Fonts.Orbitron, (t - 6.5f) * (a2 > 0 ? 1 : 0), 10, 1.8f, 0);
    Text(c, newFx ? (Environment.GetEnvironmentVariable("OUTFEAT") ?? "Essentials · Phone view · Soft design change") : "Version 1.0.0", W / 2, H * .62f + 180, newFx ? 30 : 40, soft, Fonts.Exo, Window(t, 7.6f, 13.6f, 1), 6);
    float a3 = Window(t, 13.8f, 18.0f, 1.0f);
    Logo(c, W / 2, H * .40f, 230, a3);
    Text(c, "produced by NemeSIS", W / 2, H * .40f + 210, 50, gold, Fonts.Orbitron, a3, 3, glow: true);
    Text(c, mix == 5 ? "animation & design by NemeSIS  ·  made with love ♥" : "made with love ♥", W / 2, H * .40f + 290, mix == 5 ? 32 : 42, white, Fonts.LabelSemi, a3, 3);
    Text(c, layouts || shakeFx || ideasMode ? "Music: Shake it – X ALBO" : args.Contains("--long-fx") ? "Music: NemeSIS" : newFx ? "Music: Katharsis – remixed by NemeSIS" : "Music: Katharsis · NemeSIS", W / 2, H * .40f + 360, 30, soft, Fonts.Label, a3);
    float a4 = Window(t, 18.1f, 23.5f, .9f);
    Text(c, "Yes, Gregor –", W / 2, H * .45f, 76, gold, Fonts.Exo, a4, 3, glow: true);
    Text(c, newFx ? "it's online now." : "it will be online soon.", W / 2, H * .45f + 100, 54, white, Fonts.LabelSemi, a4, 2);
    if (newFx) { float a5 = Window(t, 18.4f, 23.5f, .6f); Text(c, "DOWNLOAD LINK IN BIO", W / 2, H * .45f + 230, 44, gold, Fonts.Orbitron, a5, 5, glow: true); Text(c, "↓", W / 2, H * .45f + 310 + 12 * MathF.Sin(t * 5), 60, gold, Fonts.LabelSemi, a5); }
    Black(c, Clamp01((t - (outroLen - 1.2f)) / 1.15f));
}


// ---------------------------------------------------------------- TikTok cut (60 s): song 6.38–54.08 s, then the quiet ending 146.55–158.85 s
bool tiktokFx = args.Contains("--tiktok-fx");
bool tiktok = args.Contains("--tiktok") || tiktokFx || switchTk;
const float tkSongA = 6.38f, tkEnd = 60f;
float tkSplit = 0, tkSongB = 0; // set after the beats are known: the outro starts on the bar after the effects
float SongTime(float v) => longFx || !tiktok ? v : v < tkSplit ? tkSongA + v : tkSongB + (v - tkSplit);
List<(string Title, List<Design> Items)> Pick(string title, params string[] ids) { var l = ids.Select(Designs.Get).ToList(); var r = new List<(string, List<Design>)>(); for (int i = 0; i < l.Count; i += 3) r.Add((title, l.Skip(i).Take(3).ToList())); return r; }
var tkGroups = new List<(string Title, List<Design> Items)>();
tkGroups.AddRange(Pick("15 LUMEN CLASSICS", lumenD.Select(d => d.Id).ToArray()));
tkGroups.AddRange(Pick("64 REAL 3D", "3d-coolant-loop", "3d-nixie-tubes", "3d-plasma-globes", "3d-glass-helix", "3d-lava-lamps", "3d-vu-meter", "3d-ringed-planet", "3d-galileo", "3d-edison-bulbs", "3d-cooling-tower"));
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
            c.Save(); c.Translate(cx + dx, cy + dy); c.RotateDegrees(rot); float wb = leaving ? 0 : Wob(T, k); c.Scale(sx * s * beatS * (1 + wb), s * beatS * (1 - wb));
            Sidebar(c, new VitraSettings { Design = d.Id }, Live(T + k * 1.7f), T, -167, -1080 * sc / 2, sc, a);
            if (!leaving && bt > .05f) using (var gl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = gold.WithAlpha((byte)(200 * bt)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawRoundRect(new SKRect(-167, -1080 * sc / 2, 167, 1080 * sc / 2), 16, 16, gl);
            c.Restore();
            if (!leaving) { int n = (int)Math.Ceiling(d.Name.Length * Clamp01((u - .2f) / .3f)); Text(c, d.Name[..Math.Min(n, d.Name.Length)], cx + dx, top + 1080 * sc + 66 + dy * .3f, 32, white, Fonts.LabelSemi, a); }
        }
    }
    if (g > 0 && u < .4f) Draw(g - 1, u, true);
    Draw(g, u, false);
    Text(c, longNew ? groupTotal + " NEW DESIGNS" : "108 DESIGNS", W / 2, 300, 34, soft, Fonts.Orbitron, 1, 10);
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
    float fade = Clamp01((t - 10.2f) / 2);
    c.Save(); c.RotateDegrees(4 * t / 12, W / 2, H * .42f);
    Stars(c, t, 1 - fade);
    Birth(c, W / 2, H * .42f, t * 1.6f + 30, (.55f + .45f * Ease(Clamp01(t / 3))) * (1 - fade), 1.3f);
    Rays(c, W / 2, H * .42f, t, Window(t, 3.2f, 7.6f, 1f) * .8f);
    c.Restore();
    Shock(c, W / 2, H * .42f, t / 1.2f);
    Shock(c, W / 2, H * .42f, (t - 3.2f) / 1.4f);
    Text(c, "NemeSIS Sentinel", W / 2, H * .62f, 80, white, Fonts.Orbitron, Window(t, .2f, 3.1f, .6f), 4, glow: true);
    Text(c, switchTk ? "keeps growing" : "has been born", W / 2, H * .62f + 100, 56, soft, Fonts.Label, Window(t, .8f, 3.1f, .6f), 8);
    float a2 = Window(t, 3.2f, 7.4f, .6f);
    Slam(c, switchTk ? "LIQUID LUXURY" : "FIRST LIGHT", W / 2, H * .62f + 60, switchTk ? 92 : 104, gold, Fonts.Orbitron, (t - 3.2f) * (a2 > 0 ? 1 : 0), 10, 1.8f, 0);
    Text(c, switchTk ? "Version 1.2.0" : "Version 1.0.0", W / 2, H * .62f + 150, 40, soft, Fonts.Exo, Window(t, 3.8f, 7.4f, .6f), 6);
    float a3 = Window(t, 7.5f, 10.2f, .6f);
    Logo(c, W / 2, H * .40f, 230, a3);
    Text(c, "produced by NemeSIS", W / 2, H * .40f + 210, 50, gold, Fonts.Orbitron, a3, 3, glow: true);
    Text(c, "made with love ♥", W / 2, H * .40f + 290, 42, white, Fonts.LabelSemi, a3, 3);
    Text(c, switchTk ? "Music: Katharsis – remixed by NemeSIS" : "Music: Katharsis · NemeSIS", W / 2, H * .40f + 360, 30, soft, Fonts.Label, a3);
    float a4 = Window(t, 10.1f, 13f, .5f);
    Text(c, "Yes, Gregor –", W / 2, H * .45f, 76, gold, Fonts.Exo, a4, 3, glow: true);
    Text(c, switchTk ? "it's online now." : "it will be online soon.", W / 2, H * .45f + 100, 54, white, Fonts.LabelSemi, a4, 2);
    Black(c, Clamp01((t - 11.6f) / .7f));
}

// ---------------------------------------------------------------- "all effects": 8 chapters (TikTok) or all 108 designs (full song)
bool fullFx = args.Contains("--full-fx") || longFx || newFx;
var fxCh8 = new (string Title, string Sub, string[] Ids)[]
{
    ("FROST", "below 35 °C the glass mists up and freezes", new[] { "glass-cylinders", "3d-coolant-loop", "lumen-liquid-glass" }),
    ("SLOSH", "the liquid swings when a value jumps", new[] { "3d-measuring-cylinders", "lumen-glass-tubes", "3d-capsule-pro" }),
    ("STEAM", "steam rises from about 72 °C", new[] { "3d-lab-flasks", "lumen-potion-bottles", "3d-glass-cookpots" }),
    ("SPARKS", "sparks fly from 88 % load", new[] { "3d-twin-turbines", "rgb-fans", "lumen-hex-crystal-tubes" }),
    ("GLOW & ICE", "designs without liquid: heat glow, ice glints", new[] { "3d-nixie-tubes", "3d-plasma-globes", "3d-edison-bulbs" }),
    ("COLOUR BY TEMPERATURE", "cold blue → green → orange → hot red", new[] { "lumen-tube-equalizer", "glass-cylinders", "3d-lava-lamps" }),
    ("RED WARNING", "from 85 °C or 95 % load", new[] { "3d-test-tube-rack", "lumen-prism-gold", "3d-crystal-cylinders" }),
    ("OVERHEAT ALARM", "95 °C for 10 s: red frame, notice and sound", new[] { "3d-coolant-loop" }),
};
(string, string, string[]) G(string title, params string[] ids) => (title, "", ids);
var fxChAll = new (string Title, string Sub, string[] Ids)[]
{
    G("BUBBLES", "glass-cylinders", "3d-bubble-column", "bubble-column"),
    G("VORTEX & FIZZ", "vortex-tubes", "3d-vortex", "fizz"),
    G("JELLY & ICE", "jelly-tubes", "jellyfish", "3d-ice-cylinder"),
    G("GLITTER", "glitter-tubes", "perfume-flacon", "fiber-optic"),
    G("CRYSTAL GLITTER", "geode", "crystal-chandelier", "3d-cut-crystal"),
    G("SNOW & ICE", "snow-globe"),
    G("PLANETS & SPHERES", "ringed-planets", "3d-ringed-planet", "3d-floating-spheres"),
    G("WATER LEVELS", "rotameter", "spirit-level", "3d-spirit-level"),
    G("LAYERS & BUBBLERS", "rainbow-layers", "gas-bubbler", "swan-neck"),
    G("FLOATS & GAUGES", "hydrometer", "3d-galileo", "3d-float-gauge"),
    G("RGB SPARKS", "rgb-rig", "rgb-waterblock", "pump-head-infinity"),
    G("RGB HARDWARE", "glass-nvme", "rgb-fans", "chip-dome"),
    G("COOLANT", "distro-plate", "rgb-reservoir", "3d-distro-plate"),
    G("COOLANT LOOPS", "3d-coolant-loop", "3d-hardline-loop", "lumen-coolant-loop"),
    G("IMMERSION & STEAM", "3d-immersion-tank", "3d-coil-condenser", "3d-copper-still"),
    G("SERVER HAZE", "3d-waterblocks"),
    G("PUMP SHOCK RINGS", "3d-pump-display", "3d-flow-meter"),
    G("NEEDLE & BATTERY", "3d-vu-meter", "3d-battery-cells", "3d-stacked-cells"),
    G("LAB STEAM", "3d-lab-flasks", "3d-round-flask", "3d-ampoule"),
    G("TEST TUBES", "3d-test-tube-rack", "3d-measuring-cylinders", "3d-u-tube"),
    G("TURBINE SPARKS", "3d-twin-turbines", "3d-cooling-tower"),
    G("HEAT GLOW", "3d-nixie-tubes", "3d-edison-bulbs", "3d-bulb-chain"),
    G("PLASMA CRACKLE", "3d-plasma-globes", "3d-crystal-orbs", "3d-liquid-light"),
    G("LAVA HEAT", "3d-lava-lamps", "lumen-lava-lamp", "3d-glass-helix"),
    G("POTIONS", "3d-apothecary-jars", "3d-glass-cookpots", "lumen-potion-bottles"),
    G("ORGAN & PRISMS", "3d-tube-organ", "3d-crystal-cylinders", "3d-hex-prism"),
    G("ACRYLIC & DRIPS", "3d-edge-lit-acrylic", "3d-drip-timer", "3d-water-drop"),
    G("NATURE IN GLASS", "3d-glass-leaf", "3d-flower-vase"),
    G("BOTTLES & CAPSULES", "3d-glass-bottle", "3d-capsule-pro", "3d-double-wall"),
    G("HELIX & RADIATOR", "3d-helix-pair", "3d-glass-radiator"),
    G("CYLINDERS", "3d-caged-cylinder", "3d-horizontal-tank", "3d-glass-drum"),
    G("MORE CYLINDERS", "3d-etched-cylinder", "3d-nested-cylinders", "3d-fluted-cylinder"),
    G("LUMEN TUBES", "lumen-tube-equalizer", "lumen-hex-crystal-tubes", "lumen-glass-tubes"),
    G("LUMEN HOLOGRAMS", "lumen-hologram-pads", "lumen-hologram-towers", "lumen-liquid-glass"),
    G("LUMEN ISOMETRIC", "lumen-isometric-core-red", "lumen-isometric-flow", "lumen-prism-gold"),
    G("LUMEN SPHERES & METAL", "lumen-glass-spheres", "lumen-crystal-prisms", "lumen-liquid-metal"),
    ("OVERHEAT ALARM", "95 °C for 10 s: red frame, notice and sound", new[] { "3d-coolant-loop" }),
};
if (longFx) fxChAll = fxChAll[..^1].Concat(new[] { fxCh8[5], fxCh8[6], fxCh8[7] }).ToArray();
if (newFx)
{
    // everything new since 1.1.0: Luxury 3D, All values, Glass tech, Aurora Glass, Essentials, 3D motion, soft glow
    var nl = new List<(string Title, string Sub, string[] Ids)>();
    void Add(string title, IEnumerable<string> ids) { var l = ids.ToList(); for (int i = 0; i < l.Count; i += 3) nl.Add((title, "", l.Skip(i).Take(3).ToArray())); }
    string[] liquid = { "lux-liquid-orbs", "lux-liquid-gyroscope", "lux-crystal-decanters" };
    nl.Add(("LIQUID LUXURY", "", liquid));
    var lux = Designs.All.Where(d => d.IsLuxury() && !liquid.Contains(d.Id)).Select(d => d.Id).ToList();
    string[] luxTitles = { "WATCH & GAUGES", "STONE & GOLD", "GEMS & TURBINES", "BRASS & CHROME", "VAULT & BULLION", "PISTONS & CRYSTAL", "BLADE & LENS", "SOUND & MOTION", "COINS & FORGE", "STEEL & STARS", "TITANIUM & STEEL" };
    for (int i = 0; i < lux.Count; i += 3) nl.Add((luxTitles[Math.Min(i / 3, luxTitles.Length - 1)], "", lux.Skip(i).Take(3).ToArray()));
    Add("ALL VALUES", Designs.All.Where(d => d.IsAllValues()).Select(d => d.Id));
    Add("GLASS TECH", Designs.All.Where(d => d.Family == "Glass tech").Select(d => d.Id));
    Add("AURORA GLASS", Designs.All.Where(d => d.Family == "Aurora Glass").Select(d => d.Id));
    nl.Add(("ESSENTIALS", "only the key values, really large", new[] { "glass-cylinders|ess", "lux-liquid-orbs|ess", "aurora-helix|ess" }));
    if (zoomFx)
    {
        nl.Add(("PHONE VIEW", "the sidebar live in your phone's browser", new[] { "@phone" }));
        nl.Add(("YOUR OWN WI-FI", "no app  ·  off until you switch it on", new[] { "@phone" }));
        foreach (var (f, ti, su) in new[] { ("settings-designs.png", "DESIGN GROUPS", "group buttons, headings, NEW marks"), ("settings-designs-group.png", "ONE GROUP", "search works inside a group"),
            ("settings-position.png", "POSITION & LAYOUT", "Essentials and Phone view switches"), ("settings-sensors.png", "SENSORS", "show only what you want"),
            ("settings-colours.png", "COLOURS", "backgrounds, liquids, colour by temperature"), ("settings-warnings.png", "WARNINGS", "red values and the overheat alarm"),
            ("settings-animation.png", "ANIMATION", "speed, hero motion, soft design change"), ("settings-animation-2.png", "EFFECTS", "every effect has its own switch") })
            nl.Add((ti, su, new[] { "@ui:" + f }));
    }
    else nl.Add(("3D MOTION & COMETS", "floating, tilting, comets on orbit rings", new[] { "lux-chronograph", "lux-gyroscope", "lux-chrome-spheres" }));
    nl.Add(("SOFT GLOW", "the liquid glows and lights the floor", new[] { "glass-cylinders", "bubble-column", "perfume-flacon" }));
    nl.Add(("OVERHEAT ALARM", "a calm red ring, frame, notice and sound", new[] { "lux-chronograph" }));
    fxChAll = nl.ToArray();
    Console.WriteLine($"new-fx: {fxChAll.Length} chapters: " + string.Join(" | ", fxChAll.Select(x => x.Title)));
}
if (mix == 1) fxChAll = fxChAll.Where(x => x.Title == "LIQUID LUXURY" || x.Title.Contains(" & ") || x.Title is "SOFT GLOW" or "OVERHEAT ALARM").ToArray();
if (mix == 2) fxChAll = fxChAll.Where(x => x.Title is "GLASS TECH" or "AURORA GLASS" or "ESSENTIALS" or "SOFT GLOW" or "LIQUID LUXURY" or "OVERHEAT ALARM").ToArray();
var fxCh = fullFx ? fxChAll : fxCh8;
int motionFix = int.Parse(Environment.GetEnvironmentVariable("MOTION") ?? "0");
int[] motionMix = { 1, 2, 4, 5, 8 };
bool motionPrev = motionFix > 0 && args.Contains("--motion-preview");

int MotionOf(int chi) => motionFix > 0 ? motionFix : args.Contains("--motion-mix") ? motionMix[chi % motionMix.Length] : 0;
int fxLen = mix is 1 or 2 ? (BeatAt(tOutro + .01f) - BeatAt(tDesigns + .01f)) / fxChAll.Length : longFx ? 8 : zoomFx ? 4 : fullFx ? 5 : 8, fxAlarm = fxCh.Length - 1;
if (fullFx)
{
    var all = fxChAll.SelectMany(x => x.Ids).Distinct().ToList();
    var missing = Designs.All.Select(d => d.Id).Except(all).ToList();
    if (!newFx && (all.Count != Designs.All.Count || missing.Count > 0)) throw new Exception("designs not covered: " + string.Join(",", missing));
}
string FxPhase(int beatInCh) => beatInCh < fxLen * .4f ? "cold: frost and ice blue" : beatInCh < fxLen * .55f ? "a value jumps: the liquid sloshes" : "hot: steam, sparks, red warning";
(Readout R, double Temp, double Load) FxValues(int ch, int k, float T, float u, int beatInCh)
{
    double temp, load;
    if (ch == fxAlarm) { temp = 97 + Math.Sin(T * 3); load = .98; }
    else if (fullFx && fxCh[ch].Title == "COLOUR BY TEMPERATURE") { float kk = Clamp01(u / (fxLen * .6f - .3f)); temp = 26 + 66 * kk; load = .3 + .4 * kk; }
    else if (fullFx && fxCh[ch].Title == "RED WARNING") { temp = 89 + 2 * Math.Sin(T * 2 + k); load = .97; }
    else if (fullFx)
    {
        if (beatInCh < fxLen * .4f) { temp = 23 + 2 * k + 1.5 * Math.Sin(T); load = .15; }
        else if (beatInCh < fxLen * .55f) { temp = 66 + 4 * k; load = .6; }
        else { temp = 89 + 2 * k + 2 * Math.Sin(T * 2 + k); load = .97 + .02 * Math.Sin(T * 5 + k); }
    }
    else switch (ch)
    {
        case 0: temp = 23 + 2 * k + 1.5 * Math.Sin(T); load = .2; break;
        case 1: temp = (beatInCh / 2) % 2 == 0 ? 36 + 3 * k : 80 - 3 * k; load = (beatInCh / 2) % 2 == 0 ? .2 : .8; break;
        case 2: temp = 79 + 3 * Math.Sin(T * 1.3 + k); load = .5; break;
        case 3: temp = 68 + 2 * k; load = .96 + .03 * Math.Sin(T * 5 + k); break;
        case 4: temp = u < 2.4f ? 84 + 2 * Math.Sin(T * 2) : 25; load = u < 2.4f ? .7 : .1; break;
        case 5: temp = 26 + 66 * Clamp01(u / 4.6f); load = .3 + .4 * Clamp01(u / 4.6f); break;
        default: temp = 89 + 2 * Math.Sin(T * 2 + k); load = .97; break;
    }
    var r = With(temp, temp - 3, load, load);
    if (ch == fxAlarm) r.Alarm = $"CPU {Math.Round(temp)} °C";
    return (r, temp, load);
}
SKCanvas? zc = null; float zT = 0, zU = 0; int zBeatIn = 0, zB0 = 0;
void FxScene(SKCanvas c, float t, float T)
{
    int fxB0 = longFx ? BeatAt(tColEnd + .01f) : fullFx ? BeatAt(tDesigns + .01f) : tkB0;
    int bi = BeatAt(T), ch = Math.Clamp((bi - fxB0) / fxLen, 0, fxCh.Length - 1), b0 = fxB0 + ch * fxLen;
    float u = T - BeatT(b0), bt = Pulse(T); int beatIn = bi - b0;
    var cur = fxCh[ch]; int style = ch % 6;
    zc = c; zT = T; zU = u; zBeatIn = beatIn; zB0 = b0;
    float sc = 334f / 380, top = 620, gap = 19, x0 = (W - 3 * 334 - 2 * gap) / 2;
    float chLen = BeatT(b0 + fxLen) - BeatT(b0), beatLen = chLen / fxLen;
    void Draw(int chi, float p, bool leaving)
    {
        var ids = fxCh[chi].Ids; bool single = ids.Length == 1; float s0 = single ? .94f : sc;
        if (zoomFx && ZoomDraw(chi, ids, p, leaving)) return;
        float w = 380 * s0, h = 1080 * s0, off = single ? (W - w) / 2 - x0 : (3 - ids.Length) * (334 + gap) / 2;
        int mo = leaving || single || ids.Length < 3 ? 0 : MotionOf(chi);
        // camera ride (4): close on the middle sidebar, top to bottom, then out to all three
        bool cam = mo == 4; if (cam)
        {
            float pr = Clamp01(p / chLen), ride = Clamp01(pr / .62f), outk = Ease(Clamp01((pr - .62f) / .3f));
            float Z = 2.15f + (1 - 2.15f) * outk, fx = W / 2, fy = (top + h * (.1f + .8f * Ease(ride))) * (1 - outk) + H / 2 * outk;
            c.Save(); c.Translate(W / 2, H / 2); c.Scale(Z); c.Translate(-fx, -fy);
        }
        if (mo == 8) { float dn = Down(T); var rr = new Random(BeatAt(T) * 7 + 3); c.Save(); c.Translate(((float)rr.NextDouble() - .5f) * 30 * dn, ((float)rr.NextDouble() - .5f) * 30 * dn); c.Scale(1 + .1f * dn, 1 + .1f * dn, W / 2, H / 2); }
        var items = new List<(int k, float z, float cx, float cy, float s, float rot, float sx, float a, bool name)>();
        float blend = Ease(Clamp01((p - .45f) / .6f));
        for (int k = 0; k < ids.Length; k++)
        {
            float q = mo == 4 ? 1 : Clamp01((p - (leaving ? 0 : k * .1f)) / (leaving ? .6f : .55f));
            float e = leaving ? Ease(q) : Back(q), cx = x0 + off + (single ? w / 2 : k * (334 + gap) + 167), cy = (single ? 540 : top) + h / 2;
            float dx = 0, dy = 0, s = 1, rot = 0, sx = 1, a = 1;
            if (!leaving && mo != 4)
                switch (style)
                {
                    case 0: dx = (1 - e) * W; rot = 10 * (1 - e); break;
                    case 1: s = 1.6f - .6f * e; a = Clamp01(q * 2); break;
                    case 2: sx = Math.Max(.02f, e); rot = -6 * (1 - e); break;
                    case 3: dy = -(1 - e) * H; break;
                    case 4: dy = (1 - e) * H * .8f; rot = (k - 1) * 18 * (1 - e); break;
                    default: s = .2f + .8f * e; rot = 180 * (1 - e) * (k % 2 == 0 ? 1 : -1); a = Clamp01(q * 3); break;
                }
            else if (leaving) { dx = -e * W * (chi % 2 == 0 ? 1 : -1); rot = -12 * e; a = 1 - e; s = 1 - .25f * e; }
            float X = cx + dx, Y = cy + dy, z = 0; bool name = !leaving && !single;
            if (mo == 1)
            {
                // card stack: every two beats the top card flies off to the left and goes to the back
                int bin = Math.Max(0, (int)(p / beatLen)), step = bin / 2; float tr = bin % 2 == 0 && bin > 0 ? Clamp01((p - bin * beatLen) / (beatLen * .8f)) : 1;
                int o1 = ((k - step) % 3 + 3) % 3, o0 = ((k - step + 1) % 3 + 3) % 3; if (step == 0) o0 = o1;
                float oe = o0 + (o1 - o0) * Ease(tr); bool flying = o0 == 0 && o1 == 2 && tr < 1;
                float tx = W / 2 + oe * 46, ty = cy + 25 - oe * 46, ts = 1.1f - oe * .1f, ta = 1 - oe * .18f, trot = (oe - 1) * 3, tz = -oe;
                if (flying) { tx -= MathF.Sin(tr * MathF.PI) * W * .62f; trot -= 16 * MathF.Sin(tr * MathF.PI); tz = tr < .5f ? 1 : -2; ta = 1; }
                X += (tx - X) * blend; Y += (ty - Y) * blend; s *= 1 + (ts - 1) * blend; rot += trot * blend; a *= 1 + (ta - 1) * blend; z = tz; name = blend < .5f;
            }
            else if (mo == 2)
            {
                // carousel: the three turn round the middle like on a turntable
                float th = (p * 62 + k * 120) * MathF.PI / 180, zc = MathF.Cos(th);
                float tx = W / 2 + 330 * MathF.Sin(th), ty = cy + 25 - 50 * (1 - zc), ts = .72f + .38f * (zc + 1) / 2, tsx = .62f + .38f * MathF.Abs(zc), ta = .45f + .55f * (zc + 1) / 2;
                X += (tx - X) * blend; Y += (ty - Y) * blend; s *= 1 + (ts - 1) * blend; sx *= 1 + (tsx - 1) * blend; a *= 1 + (ta - 1) * blend; z = zc; name = blend < .5f;
            }
            else if (mo == 8) { Y += 22 * MathF.Sin(T * 1.1f + k * 1.3f); rot += 2.5f * MathF.Sin(T * .8f + k * 2); }
            items.Add((k, z, X, Y, s, rot, sx, a, name));
        }
        foreach (var it in items.OrderBy(i => i.z))
        {
            int k = it.k;
            float beatS = leaving ? 1 : 1 + .03f * bt + (k == ((bi % 3) + 3) % 3 ? .03f * bt : 0);
            var v = FxValues(chi, k, T, leaving ? 9 : u, leaving ? 99 : beatIn);
            var set = new VitraSettings { Design = ids[k].Split('|')[0], Essentials = ids[k].EndsWith("|ess") };
            c.Save(); c.Translate(it.cx, it.cy); c.RotateDegrees(it.rot); float wb = leaving ? 0 : Wob(T, k); c.Scale(it.sx * it.s * beatS * (1 + wb), it.s * beatS * (1 - wb));
            if (mo == 5)
            {
                // split: the blocks fly apart and snap back together on the beat
                float ph = (p - 2 * beatLen) / (4 * beatLen), ex = ph <= 0 || ph >= 1 ? 0 : MathF.Pow(MathF.Sin(ph * MathF.PI), .7f);
                if (ph >= 1) ex = -.12f * MathF.Exp(-(ph - 1) * 14) * MathF.Sin((ph - 1) * 40);
                float[] cut = { 0, .27f, .52f, .76f, 1 };
                for (int j = 0; j < 4; j++)
                {
                    float y0 = -h / 2 + h * cut[j], y1 = -h / 2 + h * cut[j + 1], my = (y0 + y1) / 2, sg = (j + k) % 2 == 0 ? 1 : -1;
                    c.Save(); c.Translate(ex * 80 * sg, ex * (j - 1.5f) * 75); c.RotateDegrees(ex * 7 * sg, 0, my);
                    c.ClipRect(new SKRect(-w / 2 - 40, j == 0 ? -h / 2 - 40 : y0, w / 2 + 40, j == 3 ? h / 2 + 40 : y1));
                    Sidebar(c, set, v.R, T, -w / 2, -h / 2, s0, it.a); c.Restore();
                }
            }
            else Sidebar(c, set, v.R, T, -w / 2, -h / 2, s0, it.a);
            c.Restore();
            if (it.name) Text(c, Designs.Get(ids[k].Split('|')[0]).Name, it.cx, top + h + 60 + (it.cy - (top + h / 2)) * .3f, 30, white, Fonts.LabelSemi, it.a);
        }
        if (mo == 1 || mo == 2)
        {
            var front = items.OrderBy(i => i.z).Last(); float na = blend;
            Text(c, Designs.Get(ids[front.k].Split('|')[0]).Name, W / 2, H - 212, 34, white, Fonts.LabelSemi, na);
        }
        if (cam)
        {
            c.Restore(); float outk = Ease(Clamp01((Clamp01(p / chLen) - .62f) / .3f));
            using var sh = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, 560), new[] { SKColors.Black.WithAlpha((byte)(235 * (1 - outk))), SKColors.Black.WithAlpha((byte)(200 * (1 - outk))), SKColors.Transparent }, new[] { 0, .75f, 1 }, SKShaderTileMode.Clamp) };
            c.DrawRect(0, 0, W, 560, sh);
            using var sb2 = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, H - 260), new SKPoint(0, H), new[] { SKColors.Transparent, SKColors.Black.WithAlpha((byte)(220 * (1 - outk))) }, null, SKShaderTileMode.Clamp) };
            c.DrawRect(0, H - 260, W, 260, sb2);
        }
        if (mo == 8) c.Restore();
    }
    if (ch > 0 && u < .4f) Draw(ch - 1, u + (BeatT(b0) - BeatT(b0 - fxLen)), true);
    Draw(ch, u, false);
    var now = FxValues(ch, 0, T, u, beatIn);
    if (motionPrev) Text(c, motionFix switch { 1 => "IDEA 1 - CARD STACK", 2 => "IDEA 2 - 3D CAROUSEL", 4 => "IDEA 4 - CAMERA RIDE", 5 => "IDEA 5 - SPLIT", _ => "IDEA 8 - DROP MOMENTS" }, W / 2, 150, 30, new SKColor(0x8F, 0xD8, 0xFF), Fonts.Orbitron, 1, 6);
    Text(c, newFx ? (ch < fxAlarm ? $"WHAT'S NEW  {ch + 1:00}/{fxAlarm}" : "WHAT'S NEW") : fullFx && ch < 36 ? $"LIVE EFFECTS  {ch + 1:00}/36" : "LIVE EFFECTS", W / 2, zoomFx ? 175 : 250, 34, soft, Fonts.Orbitron, 1, 10);
    Slam(c, cur.Title, W / 2, zoomFx ? 272 : 370, cur.Title.Length > 14 ? 54 : 74, (fullFx ? ch >= fxAlarm - (longFx ? 1 : 0) : ch >= 6) ? new SKColor(0xFF, 0x4D, 0x4D) : !fullFx && ch == 0 ? new SKColor(0x8F, 0xD8, 0xFF) : gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    Text(c, fullFx && cur.Sub == "" ? (zoomFx && cur.Ids.Length > 1 && !cur.Ids[0].StartsWith("@") ? FxPhase(beatIn) + $"  ·  {Math.Round(now.Temp)} °C" : FxPhase(beatIn)) : cur.Sub, W / 2, zoomFx ? 334 : 440, 32, white, Fonts.Label, fullFx && cur.Sub == "" ? 1 : Clamp01((u - .25f) / .4f));
    string read = $"{Math.Round(now.Temp)} °C  ·  load {Math.Round(now.Load * 100)} %";
    if (!(zoomFx && (cur.Ids[0].StartsWith("@") || (cur.Ids.Length > 1 && !cur.Ids[0].EndsWith("|ess"))))) Text(c, read, W / 2, zoomFx ? H - 92 : H - 150, 40, now.Temp >= 85 || now.Load >= .95 ? new SKColor(0xFF, 0x6B, 0x6B) : now.Temp < 35 ? new SKColor(0x8F, 0xD8, 0xFF) : soft, Fonts.Exo, 1, 3);
    if (ch == fxAlarm)
    {
        // the notice in the corner of the monitor, as Sentinel shows it
        float na = Clamp01((u - .6f) / .3f); var nr = new SKRect(W - 470, H - 330, W - 40, H - 200);
        using (var bg = new SKPaint { IsAntialias = true, Color = new SKColor(30, 8, 10, (byte)(235 * na)) }) c.DrawRoundRect(nr, 16, 16, bg);
        using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = new SKColor(255, 60, 60, (byte)(255 * na * (.6f + .4f * MathF.Sin(T * 8)))) }) c.DrawRoundRect(nr, 16, 16, fr);
        Text(c, "⚠ NemeSIS Sentinel", nr.MidX, nr.Top + 48, 28, new SKColor(0xFF, 0x6B, 0x6B), Fonts.LabelBold, na);
        Text(c, $"CPU {Math.Round(now.Temp)} °C – too hot", nr.MidX, nr.Top + 94, 30, white, Fonts.LabelSemi, na);
    }
}


// ---------------------------------------------------------------- zoom cut (--new-zoom): the heroes large, the camera moves in on the effects
var heroBottoms = new Dictionary<string, float>();
float HeroBottom(VitraSettings set, Readout r)
{
    if (heroBottoms.TryGetValue(set.Design, out float b)) return b;
    using var s = SKSurface.Create(new SKImageInfo(380, 1080)); var sc = new Scene(s.Canvas, r, set, 1.3f, logo); sc.Draw(380, 1080, "21:47");
    var tops = sc.Texts.Where(x => x.Owner is "cpu" or "gpu" or "fans" or "ram" or "drives").Select(x => x.Box.Top).ToList();
    return heroBottoms[set.Design] = tops.Count > 0 ? Math.Min(560, tops.Min() - 24) : 340;
}
var uiCache = new Dictionary<string, SKImage>();
SKImage UiImg(string f) => uiCache.TryGetValue(f, out var i) ? i : uiCache[f] = Ui(f);
bool ZoomDraw(int chi, string[] ids, float p, bool leaving)
{
    var c = zc!; float T = zT, u = zU; int beatIn = zBeatIn;
    float chLen = BeatT(zB0 + fxLen) - BeatT(zB0);
    float push = leaving ? 1 : Clamp01(p / Math.Max(.5f, chLen));
    if (ids[0] == "@phone")
    {
        float e = leaving ? 1 - Ease(Clamp01(p / .5f)) : Back(Clamp01(p / .55f)), a = leaving ? 1 - Clamp01(p / .4f) : Clamp01(p * 3);
        bool second = fxCh[chi].Title.StartsWith("YOUR");
        var r = With(66 + 6 * Math.Sin(T), 70 + 5 * Math.Sin(T * .8), .55, .8);
        float z = second ? 1.12f + .1f * push : 1 + .05f * push, zx = second ? 790 : W / 2;
        c.Save(); c.Translate(zx, 1060); c.Scale(z * (.6f + .4f * e)); c.Translate(-zx, -1060);
        // the PC sidebar on the left, the phone on the right
        float pw = 300; var pc = new SKRect(40, 640, 40 + pw, 640 + pw * 1080 / 380f);
        Sidebar(c, new VitraSettings { Design = "lux-liquid-orbs" }, r, T, pc.Left, pc.Top, pw / 380, a);
        Text(c, "YOUR PC", pc.MidX, pc.Top - 28, 30, gold, Fonts.Orbitron, a, 6);
        float sw = 560, sh = sw * 1080 / 480f, bz = 18, st = 44, px = W - 40 - sw - 2 * bz, py = 470;
        var outer = new SKRect(px, py, px + sw + 2 * bz, py + sh + st + 2 * bz);
        using (var sh2 = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(180 * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 30) }) c.DrawRoundRect(new SKRect(outer.Left, outer.Top + 20, outer.Right, outer.Bottom + 20), 70, 70, sh2);
        using (var body = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(outer.Left, outer.Top), new SKPoint(outer.Right, outer.Bottom), new[] { new SKColor(0x3A, 0x3F, 0x47, (byte)(255 * a)), new SKColor(0x12, 0x14, 0x18, (byte)(255 * a)), new SKColor(0x2A, 0x2E, 0x35, (byte)(255 * a)) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(outer, 70, 70, body);
        var screen = new SKRect(px + bz, py + bz, px + bz + sw, py + bz + sh + st);
        c.Save(); c.ClipRoundRect(new SKRoundRect(screen, 54), antialias: true);
        c.DrawRect(screen, new SKPaint { Color = SKColors.Black });
        c.Translate(screen.Left, screen.Top + st); c.Scale(sw / 480f);
        new Scene(c, r, new VitraSettings { Design = "lux-liquid-orbs", SidebarWidth = 480 }, T, logo).Draw(480, 1080, "21:47");
        c.Restore();
        Text(c, "21:47", screen.Left + 70, screen.Top + 34, 26, white, Fonts.LabelSemi, a);
        Text(c, "YOUR PHONE", outer.MidX, outer.Bottom + 52, 30, gold, Fonts.Orbitron, a, 6);
        // Wi-Fi waves between them
        for (int k = 0; k < 3; k++)
        {
            float on = .35f + .65f * MathF.Pow(.5f + .5f * MathF.Cos((T * 1.6f - k * .18f) * 2 * MathF.PI), 2), rr = 26 + 22 * k;
            using var wp = new SKPath(); wp.AddArc(new SKRect(pc.Right + 20 - rr, 1000 - rr, pc.Right + 20 + rr, 1000 + rr), -40, 80);
            c.DrawPath(wp, new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = 7, StrokeCap = SKStrokeCap.Round, Color = gold.WithAlpha((byte)(255 * a * on)), IsAntialias = true });
        }
        c.Restore();
        return true;
    }
    if (ids[0].StartsWith("@ui:"))
    {
        var img = UiImg(ids[0][4..]); float e = leaving ? Ease(Clamp01(p / .5f)) : Back(Clamp01(p / .5f)), a = leaving ? 1 - Clamp01(p / .4f) : Clamp01(p * 3);
        float w = 1040, h = w * img.Height / img.Width, z = 1 + .22f * Ease(push);
        var dst = new SKRect(W / 2 - w / 2, 1060 - h / 2, W / 2 + w / 2, 1060 + h / 2);
        c.Save(); c.Translate(leaving ? -e * W : (1 - e) * W, 0);
        using (var sh2 = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(180 * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 30) }) c.DrawRoundRect(new SKRect(dst.Left, dst.Top + 20, dst.Right, dst.Bottom + 20), 26, 26, sh2);
        c.Save(); c.ClipRoundRect(new SKRoundRect(dst, 26), antialias: true);
        // the camera moves into the upper left part of the page, where the switches are
        c.Translate(dst.Left + w * .42f, dst.Top + h * .38f); c.Scale(z); c.Translate(-(dst.Left + w * .42f), -(dst.Top + h * .38f));
        c.DrawImage(img, dst, new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * a)) });
        c.Restore();
        using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha((byte)(110 * a)) }) c.DrawRoundRect(dst, 26, 26, fr);
        c.Restore();
        return true;
    }
    if (ids.Length < 2 || ids.Any(x => x.EndsWith("|ess"))) return false;
    // three heroes stacked, each cut out of its real sidebar and drawn large; the camera pushes in slowly
    const float top0 = 384, slot = 462, gapY = 40;
    for (int k = 0; k < ids.Length; k++)
    {
        var set = new VitraSettings { Design = ids[k] };
        var v = FxValues(chi, k, T, leaving ? 9 : u, leaving ? 99 : beatIn);
        float cropT = 48, cropB = HeroBottom(set, v.R) + 10, ch = cropB - cropT;
        float scale = Math.Min(1000f / 368, slot / ch), w = 368 * scale, h = ch * scale;
        float y = top0 + k * (slot + gapY) + (slot - h) / 2;
        var dst = new SKRect(W / 2 - w / 2, y, W / 2 + w / 2, y + h);
        float q = Clamp01((p - (leaving ? 0 : k * .08f)) / (leaving ? .5f : .45f)), e = leaving ? Ease(q) : Back(q), a = leaving ? 1 - q : Clamp01(q * 3);
        float dx = leaving ? -e * W * (k % 2 == 0 ? 1 : -1) : (1 - e) * W * (k % 2 == 0 ? 1 : -1);
        float z = 1 + .09f * Ease(push) + .015f * Pulse(T);
        c.Save(); c.Translate(dx, 0);
        using (var sh2 = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(170 * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 24) }) c.DrawRoundRect(new SKRect(dst.Left, dst.Top + 16, dst.Right, dst.Bottom + 16), 22, 22, sh2);
        if (a < 1) c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * a)) }); else c.Save();
        c.ClipRoundRect(new SKRoundRect(dst, 22), antialias: true);
        c.Translate(dst.MidX, dst.MidY); c.Scale(scale * z); c.Translate(-190, -(cropT + cropB) / 2);
        new Scene(c, v.R, set, T, logo).Draw(380, 1080, "21:47");
        c.Restore();
        using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha((byte)(90 * a)) }) c.DrawRoundRect(dst, 22, 22, fr);
        Text(c, Designs.Get(ids[k]).Name, W / 2, dst.Top - 9, 30, white, Fonts.LabelSemi, a);
        c.Restore();
    }
    return true;
}
// ---------------------------------------------------------------- timeline, camera, beat flashes
var filmScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, (c, t, T) => Intro(c, t * introLen / tTitle, T), 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold), ("3-designs", tDesigns, tBreak, DesignsScene, 1, gold),
    ("4-settings", tBreak, Bar(eB0), SettingsScene, .35f, blue), ("5-effects", Bar(eB0), tLive, EffectsScene, .35f, new SKColor(255, 90, 60)),
    ("6-live", tLive, tColours, LiveScene, 1, violet), ("7-colours", tColours, tColEnd, ColoursScene, 1, gold), ("8-outro", tOutro, tEnd, Outro, 0, gold),
};
if (tiktok) letterStep = .17f;
float V(float song) => song - tkSongA; // video time of a song time (first part)
tkSplit = V(BeatT(72)); tkSongB = 158.85f - (tkEnd - tkSplit); // as in the delivered TikTok cut: outro 12.3 s
var tkScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("t1-intro", 0, V(beats[0]), TkIntro, 0, violet), ("t2-title", V(beats[0]), V(BeatT(tkB0)), Title, .8f, gold),
    ("t3-designs", V(BeatT(tkB0)), V(BeatT(tkLiveB)), TkGroups, 1, gold), ("t4-live", V(BeatT(tkLiveB)), V(BeatT(tkFxB)), TkLive, 1, violet),
    ("t5-effects", V(BeatT(tkFxB)), V(BeatT(tkColB)), TkEffects, 1, new SKColor(255, 90, 60)), ("t6-colours", V(BeatT(tkColB)), tkSplit, TkColours, 1, gold),
    ("t7-outro", tkSplit, tkEnd, TkOutro, 0, gold),
};
var fxScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("t1-intro", 0, V(beats[0]), TkIntro, 0, violet), ("t2-title", V(beats[0]), V(BeatT(tkB0)), Title, .8f, gold),
    ("f3-effects", V(BeatT(tkB0)), tkSplit, FxScene, 1, new SKColor(255, 90, 60)), ("t7-outro", tkSplit, tkEnd, TkOutro, 0, gold),
};
var fullScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, Intro, 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
    ("e3-effects", tDesigns, tOutro, FxScene, 1, new SKColor(255, 90, 60)), ("8-outro", tOutro, tEnd, Outro, 0, gold),
};
int newSplitBeat = BeatAt(tDesigns + .01f) + 19 * 5;
var newScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, Intro, 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
    ("n3-new-a", tDesigns, beats[newSplitBeat], FxScene, 1, new SKColor(255, 90, 60)), ("n4-new-b", beats[newSplitBeat], tOutro, FxScene, 1, new SKColor(255, 90, 60)), ("8-outro", tOutro, tEnd, Outro, 0, gold),
};

// ---------------------------------------------------------------- every effect (--every-effect): one effect at a time, large, triggered long enough
var eff = new (string Title, string Sub, string[] Ids, int Beats, Func<float, (double C, double G, double L)> Val)[]
{
    ("HERO MOTION", "every design moves its own way", new[] { "3d-coolant-loop", "3d-lava-lamps" }, 10, u => (62, 71, .5)),
    ("BUBBLES BY LOAD", "more load, more bubbles", new[] { "glass-cylinders", "bubble-column" }, 10, u => (60, 66, .08 + .9 * Math.Clamp(u / 3.6, 0, 1))),
    ("SLOSH", "a value jumps: the liquid wobbles", new[] { "3d-measuring-cylinders", "vortex-tubes" }, 14, u => ((int)(u / 2.25f) % 2 == 0 ? 42 : 82, (int)(u / 2.25f) % 2 == 0 ? 46 : 85, .5)),
    ("LIGHT PULSE", "a sudden load spike flashes through the glass", new[] { "3d-test-tube-rack", "fizz" }, 10, u => (64, 70, u % 2.4f < 1.2f ? .08 : .97)),
    ("INK", "a big temperature change spreads like ink", new[] { "3d-capsule-pro", "perfume-flacon" }, 10, u => (u < .7f ? 48 : u < 4.4f ? 82 : 50, u < .9f ? 50 : u < 4.6f ? 84 : 52, .5)),
    ("FROST", "below 35 °C the glass mists up", new[] { "3d-glass-drum", "ringed-planets" }, 10, u => (24, 26, .15)),
    ("FREEZE", "cold for a while: the liquid freezes", new[] { "3d-etched-cylinder", "jellyfish" }, 12, u => (21, 23, .1)),
    ("STEAM", "from about 72 °C steam rises", new[] { "3d-lab-flasks", "3d-glass-cookpots" }, 10, u => (84, 86, .7)),
    ("BOIL OVER", "at the alarm temperature it boils over", new[] { "3d-round-flask", "rainbow-layers" }, 10, u => (97, 96, .9)),
    ("HEAT SHIMMER", "hot air bends over the glass", new[] { "3d-copper-still", "3d-coil-condenser" }, 8, u => (88, 90, .8)),
    ("SPARKS", "sparks fly from 88 % load", new[] { "3d-twin-turbines", "rgb-fans" }, 10, u => (72, 76, .98)),
    ("3D MOTION", "luxury designs float, tilt and wobble", new[] { "lux-gyroscope", "lux-turbines" }, 10, u => (66, 72, .6)),
    ("COMETS", "comets run on orbit rings", new[] { "lux-chronograph", "lux-vault-door" }, 10, u => (64, 70, .5)),
    ("SOFT GLOW", "the liquid glows and lights the floor", new[] { "glass-cylinders", "perfume-flacon" }, 10, u => (66, 74, .5)),
    ("COLOUR BY TEMPERATURE", "cold blue → green → orange → hot red", new[] { "3d-crystal-cylinders", "lumen-tube-equalizer" }, 10, u => (22 + 72 * Math.Clamp(u / 5.2, 0, 1), 24 + 70 * Math.Clamp(u / 5.2, 0, 1), .5)),
    ("FILL AT START", "the glasses fill up when Sentinel starts", new[] { "3d-nested-cylinders", "hydrometer" }, 10, u => (64, 70, .5)),
    ("RED WARNING", "from 85 °C or 95 % load", new[] { "lux-liquid-orbs", "3d-crystal-orbs" }, 10, u => (90, 91, .97)),
    ("SOFT DESIGN CHANGE", "the old design melts into the new one", new[] { "glass-cylinders", "lux-liquid-orbs", "aurora-helix", "lux-chronograph" }, 10, u => (63, 70, .5)),
    ("OVERHEAT ALARM", "95 °C for 10 s: red ring, frame, notice and sound", new[] { "lux-chronograph" }, 10, u => (97, 95, .98)),
};
if (mix == 4)
    eff = new (string Title, string Sub, string[] Ids, int Beats, Func<float, (double C, double G, double L)> Val)[]
    {
        ("BUBBLES", "more load, more bubbles", new[] { "bubble-column", "glass-cylinders" }, 8, u => (60, 66, .08 + .9 * Math.Clamp(u / 3.6, 0, 1))),
        ("FIZZ", "sparkling like soda", new[] { "fizz", "3d-bubble-column" }, 8, u => (66, 72, .95)),
        ("SLOSH", "a value jumps: the liquid wobbles", new[] { "vortex-tubes", "3d-measuring-cylinders" }, 8, u => ((int)(u / 1.8f) % 2 == 0 ? 42 : 82, (int)(u / 1.8f) % 2 == 0 ? 46 : 85, .5)),
        ("JELLY", "soft, slow and wobbly", new[] { "jelly-tubes", "jellyfish" }, 8, u => ((int)(u / 1.8f) % 2 == 0 ? 48 : 78, (int)(u / 1.8f) % 2 == 0 ? 52 : 80, .6)),
        ("GLITTER", "sparkles in the liquid", new[] { "glitter-tubes", "perfume-flacon" }, 8, u => (64, 70, .6)),
        ("RAINBOW", "layer on layer of colour", new[] { "rainbow-layers", "lumen-liquid-glass" }, 8, u => (62, 68, .55)),
        ("SWAN NECK", "bubbles climb through the glass", new[] { "swan-neck", "gas-bubbler" }, 8, u => (66, 72, .85)),
        ("FLOAT", "the float rides on the value", new[] { "hydrometer", "rotameter" }, 8, u => (30 + 60 * Math.Clamp(u / 4.0, 0, 1), 34 + 56 * Math.Clamp(u / 4.0, 0, 1), .5)),
        ("FROST", "below 35 °C the glass mists up", new[] { "snow-globe", "3d-glass-drum" }, 8, u => (24, 26, .15)),
        ("FREEZE", "cold for a while: the liquid freezes", new[] { "3d-ice-cylinder", "3d-etched-cylinder" }, 8, u => (21, 23, .1)),
        ("STEAM", "from about 72 °C steam rises", new[] { "3d-lab-flasks", "3d-glass-cookpots" }, 8, u => (84, 86, .7)),
        ("BOIL OVER", "at the alarm temperature it boils over", new[] { "3d-round-flask", "3d-water-drop" }, 8, u => (97, 96, .9)),
        ("LIGHT PULSE", "a load spike flashes through the glass", new[] { "3d-test-tube-rack", "fiber-optic" }, 8, u => (64, 70, u % 2.4f < 1.2f ? .08 : .97)),
        ("INK", "a big change spreads like ink", new[] { "3d-capsule-pro", "3d-glass-bottle" }, 8, u => (u < .7f ? 48 : 82, u < .9f ? 50 : 84, .5)),
        ("VORTEX", "the liquid spins", new[] { "3d-vortex", "3d-glass-helix" }, 8, u => (68, 74, .8)),
        ("CRYSTAL", "light breaks in the glass", new[] { "geode", "crystal-chandelier" }, 8, u => (62, 68, .5)),
        ("SOFT GLOW", "the liquid lights the floor", new[] { "3d-liquid-light", "ringed-planets" }, 8, u => (66, 74, .5)),
        ("COLOUR BY TEMPERATURE", "cold blue → green → orange → hot red", new[] { "3d-crystal-cylinders", "spirit-level" }, 8, u => (22 + 72 * Math.Clamp(u / 4.2, 0, 1), 24 + 70 * Math.Clamp(u / 4.2, 0, 1), .5)),
        ("OVERHEAT ALARM", "95 °C for 10 s: red frame, notice and sound", new[] { "glass-cylinders" }, 8, u => (97, 95, .98)),
    };
if (shakeFx)
{
    // the 2:13 cut on "Shake it": every effect 8 beats, a little longer where the effect needs time
    for (int i = 0; i < eff.Length; i++) eff[i].Beats = eff[i].Title switch { "SLOSH" => 12, "FREEZE" => 10, "OVERHEAT ALARM" => 14, _ => 8 };
}
void EveryEffect(SKCanvas c, float t, float T)
{
    int b0 = BeatAt(tDesigns + .01f), bi = BeatAt(T), ch = 0, cb = b0;
    while (ch < eff.Length - 1 && bi >= cb + eff[ch].Beats) { cb += eff[ch].Beats; ch++; }
    var e = eff[ch]; float u = T - BeatT(cb), len = BeatT(cb + e.Beats) - BeatT(cb);
    float a = Clamp01(u / .35f) * (ch == eff.Length - 1 ? 1 : Clamp01((len - u) / .3f)), slide = (1 - Out(Clamp01(u / .45f))) * W * (ch % 2 == 0 ? 1 : -1);
    var (vc, vg, vl) = e.Val(u);
    var r = With(vc, vg, vl, vl);
    bool alarm = e.Title == "OVERHEAT ALARM"; if (alarm) r.Alarm = $"CPU {Math.Round(vc)} °C";
    Vitra.Render.SmartFx.BootClock = e.Title == "FILL AT START" ? () => u % 2.4f - .2f : null;
    Text(c, mix == 4 ? $"GLASS & WATER  {ch + 1:00}/{eff.Length}" : $"EFFECT  {ch + 1:00}/{eff.Length}", W / 2, 175, 34, soft, Fonts.Orbitron, 1, 10);
    Slam(c, e.Title, W / 2, 272, e.Title.Length > 14 ? 58 : 74, alarm || e.Title == "RED WARNING" ? new SKColor(0xFF, 0x4D, 0x4D) : e.Title is "FROST" or "FREEZE" ? new SKColor(0x8F, 0xD8, 0xFF) : gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    Text(c, e.Sub, W / 2, 336, 32, white, Fonts.Label, Clamp01((u - .2f) / .4f));
    string read = $"CPU {Math.Round(vc)} °C  ·  load {Math.Round(vl * 100)} %";
    Text(c, read, W / 2, H - 96, 40, vc >= 85 || vl >= .95 ? new SKColor(0xFF, 0x6B, 0x6B) : vc < 35 ? new SKColor(0x8F, 0xD8, 0xFF) : soft, Fonts.Exo, 1, 3);
    c.Save(); if (alarm || e.Title == "SOFT DESIGN CHANGE") { float sp = Back(Clamp01(u / .6f)); c.Translate(W / 2, H / 2); c.Scale(.3f + .7f * sp); c.RotateDegrees((1 - sp) * 25); c.Translate(-W / 2, -H / 2); }
    if (alarm || e.Title == "SOFT DESIGN CHANGE")
    {
        float s0 = 1.2f, w = 380 * s0, h = 1080 * s0, x = (W - w) / 2, y = 400;
        if (alarm) Sidebar(c, new VitraSettings { Design = e.Ids[0] }, r, T, x, y, s0, a);
        else
        {
            int ix = Math.Min(e.Ids.Length - 1, (int)(u / (len / e.Ids.Length))); float since = u - ix * len / e.Ids.Length;
            if (ix > 0 && since < .7f) { Sidebar(c, new VitraSettings { Design = e.Ids[ix - 1] }, r, T, x, y, s0, a); Sidebar(c, new VitraSettings { Design = e.Ids[ix] }, r, T, x, y, s0, a * Ease(since / .7f)); }
            else Sidebar(c, new VitraSettings { Design = e.Ids[ix] }, r, T, x, y, s0, a);
            Text(c, Designs.Get(e.Ids[ix]).Name, W / 2, y + h + 56, 36, white, Fonts.LabelSemi, a);
        }
        if (alarm)
        {
            float na = Clamp01((u - .6f) / .3f); var nr = new SKRect(W - 470, H - 360, W - 40, H - 230);
            using (var bg = new SKPaint { IsAntialias = true, Color = new SKColor(30, 8, 10, (byte)(235 * na)) }) c.DrawRoundRect(nr, 16, 16, bg);
            using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = new SKColor(255, 60, 60, (byte)(255 * na * (.6f + .4f * MathF.Sin(T * 8)))) }) c.DrawRoundRect(nr, 16, 16, fr);
            Text(c, "⚠ NemeSIS Sentinel", nr.MidX, nr.Top + 48, 28, new SKColor(0xFF, 0x6B, 0x6B), Fonts.LabelBold, na);
            Text(c, $"CPU {Math.Round(vc)} °C – too hot", nr.MidX, nr.Top + 94, 30, white, Fonts.LabelSemi, na);
        }
    }
    else
    {
        // two designs, only the upper part with the effects, very large; the camera pushes in slowly
        const float top0 = 414, slot = 636, gapY = 70;
        for (int k = 0; k < e.Ids.Length; k++)
        {
            var set = new VitraSettings { Design = e.Ids[k] };
            float cropT = 48, cropB = HeroBottom(set, r) + 10, chh = cropB - cropT;
            float scale = Math.Min(1000f / 368, slot / chh), w = 368 * scale, h = chh * scale, y = top0 + k * (slot + gapY) + (slot - h) / 2;
            var dst = new SKRect(W / 2 - w / 2, y, W / 2 + w / 2, y + h);
            float z = 1 + .1f * Ease(Clamp01(u / len)) + .012f * Pulse(T);
            // entrance: four ways in turn, the second slot a little later; exit: both fly into the camera
            float qi = Clamp01((u - k * .12f) / .6f), ei = Back(qi), qo = Clamp01((u - (len - .32f)) / .32f), eo = Ease(qo);
            float mx = 0, my = 0, ms = 1, mr = 0, ry = 0;
            switch (ch % 4)
            {
                case 0: ms = .25f + .75f * ei; mr = (1 - ei) * (k == 0 ? -40 : 40); break;
                case 1: mx = (1 - ei) * W * (k == 0 ? -1 : 1); ry = (1 - ei) * (k == 0 ? 70 : -70); break;
                case 2: my = -(1 - ei) * H; mr = (1 - ei) * 12; break;
                default: my = (1 - ei) * H; ms = .7f + .3f * ei; break;
            }
            if (ch == eff.Length - 1) eo = 0;
            ms *= 1 + .6f * eo; float fa = a * (1 - eo);
            // floating: a slow bob and a little 3D sway while the effect plays
            my += 7 * MathF.Sin(T * 1.6f + k * 1.7f); ry += 5 * MathF.Sin(T * 1.1f + k * 2.1f); float rx = 3 * MathF.Cos(T * .9f + k);
            c.Save(); c.Translate(dst.MidX + mx, dst.MidY + my); c.RotateDegrees(mr);
            using (var v3 = new SK3dView()) { v3.RotateYDegrees(ry); v3.RotateXDegrees(rx); var m3 = v3.Matrix; c.Concat(ref m3); }
            float wbe = Wob(T, k); c.Scale(ms * (1 + wbe), ms * (1 - wbe)); c.Translate(-dst.MidX, -dst.MidY);
            float a0 = a; a = fa;
            using (var sh2 = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(170 * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 24) }) c.DrawRoundRect(new SKRect(dst.Left, dst.Top + 16, dst.Right, dst.Bottom + 16), 24, 24, sh2);
            if (a < 1) c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * a)) }); else c.Save();
            c.ClipRoundRect(new SKRoundRect(dst, 24), antialias: true);
            c.Translate(dst.MidX, dst.MidY); c.Scale(scale * z); c.Translate(-190, -(cropT + cropB) / 2);
            new Scene(c, r, set, T, logo).Draw(380, 1080, "21:47");
            c.Restore();
            using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha((byte)(90 * a)) }) c.DrawRoundRect(dst, 24, 24, fr);
            Text(c, Designs.Get(e.Ids[k]).Name, W / 2, dst.Top - 14, 32, white, Fonts.LabelSemi, a);
            c.Restore(); a = a0;
        }
    }
    c.Restore();
    Vitra.Render.SmartFx.BootClock = null;
}

// ---------------------------------------------------------------- end credits (cinema): the sun, then the credits roll, then the logo
void Credits(SKCanvas c, float t, float T)
{
    float L = tEnd - tOutro, fade = Clamp01((t - (L - 1.4f)) / 1.3f);
    c.Save(); c.RotateDegrees(4 * t / 20, W / 2, H * .42f);
    Stars(c, t, 1 - fade);
    Birth(c, W / 2, H * .30f, t + 30, (.25f + .35f * Ease(Clamp01(t / 4))) * (1 - fade), 1.3f);
    c.Restore();
    float a1 = Window(t, .5f, 4.2f, .8f);
    Text(c, "NemeSIS Sentinel", W / 2, H * .55f, 80, white, Fonts.Orbitron, a1, 4, glow: true);
    Slam(c, "EVERY EFFECT", W / 2, H * .55f + 110, 84, gold, Fonts.Orbitron, (t - 1.2f) * (a1 > 0 ? 1 : 0), 8, 1.8f, 0);
    // the roll
    var lines = new List<(string S, float Size, SKColor Col, SKTypeface Tf, float Gap)>
    {
        ("A NEMESIS PRODUCTION", 40, gold, Fonts.Orbitron, 90),
        ("Directed by", 34, soft, Fonts.Label, 50), ("NemeSIS", 58, white, Fonts.Orbitron, 100),
        ("Starring", 34, soft, Fonts.Label, 50),
    };
    foreach (var x in eff) lines.Add((x.Title, 42, white, Fonts.Exo, 58));
    lines.AddRange(new (string, float, SKColor, SKTypeface, float)[]
    {
        ("", 10, white, Fonts.Label, 50), ("Designs", 34, soft, Fonts.Label, 50), (Designs.All.Count + " designs in glass, metal and light", 40, white, Fonts.LabelSemi, 100),
        ("Music", 34, soft, Fonts.Label, 50), (shakeFx ? "Shake it – X ALBO" : "Katharsis – remixed by NemeSIS", 46, white, Fonts.LabelSemi, 110),
        ("Made with love ♥", 46, white, Fonts.LabelSemi, 80), ("Feel the beat", 46, gold, Fonts.Exo, 120),
        ("Yes, Gregor –", 54, gold, Fonts.Exo, 70), (shakeFx ? "it's online now." : "it will be online soon.", 44, white, Fonts.LabelSemi, 0),
    });
    float total = lines.Sum(x => x.Gap), r0 = 4.2f, r1 = L - 5.2f, k = Clamp01((t - r0) / (r1 - r0));
    float y = H + 60 - k * (total + H + 120);
    foreach (var x in lines)
    {
        if (x.S.Length > 0 && y > 60 && y < H - 40)
        {
            float edge = Clamp01((y - 120) / 220) * Clamp01((H - 120 - y) / 220);
            Text(c, x.S, W / 2, y, x.Size, x.Col, x.Tf, edge, x.Tf == Fonts.Orbitron ? 6 : 2, glow: x.Col == gold);
        }
        y += x.Gap;
    }
    // the last seconds: logo, made with love and a smiley with the tongue out
    float a3 = Window(t, L - 5.0f, L - .3f, .8f);
    if (a3 > 0)
    {
        Logo(c, W / 2, H * .40f, 260, a3);
        Text(c, "a NemeSIS production", W / 2, H * .40f + 220, 50, gold, Fonts.Orbitron, a3, 3, glow: true);
        if (shakeFx) { Text(c, "DOWNLOAD LINK IN BIO", W / 2, H * .40f + 360, 44, gold, Fonts.Orbitron, a3, 5, glow: true); Text(c, "↓", W / 2, H * .40f + 440 + 12 * MathF.Sin(t * 5), 60, gold, Fonts.LabelSemi, a3); }
    }
    Black(c, fade);
}
var effectScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, shakeFx ? (c, t, T) => Intro(c, t * introLen / tTitle, T) : Intro, 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
    ("x3-a", tDesigns, BeatT(BeatAt(tDesigns + .01f) + 96), EveryEffect, .6f, new SKColor(255, 90, 60)),
    ("x4-b", BeatT(BeatAt(tDesigns + .01f) + 96), tOutro, EveryEffect, .6f, new SKColor(255, 90, 60)), ("8-outro", tOutro, tEnd, Credits, 0, gold),
};

// ---------------------------------------------------------------- switch cut (--switch-tiktok): every new design, switched on the beat
bool GlassShape(Design d) => !d.IsLuxury() && !d.IsAllValues() && d.Family != "Glass tech" && d.Family != "Aurora Glass" && !d.Is3D() && !d.IsOriginal() && !d.IsLumen();
var swList = Designs.All.Where(d => d.IsLuxury()).Concat(Designs.All.Where(GlassShape)).ToList();
float BeatF(float T) { int i = BeatAt(T); if (i < 0) return 0; float a = BeatT(i), b = BeatT(i + 1); return i + (b > a ? Clamp01((T - a) / (b - a)) : 0); }
string Fam(Design d) => d.IsLuxury() ? "LUXURY 3D" : "GLASS SHAPES";
void SwitchScene(SKCanvas c, float t, float T)
{
    float bf = BeatF(T) - tkB0, sc = 334f / 380, top = 600, gap = 19, x0 = (W - 3 * 334 - 2 * gap) / 2, w = 380 * sc, h = 1080 * sc;
    var r = Live(T);
    int shownFirst = 0; float lastSwitch = 0;
    for (int k = 0; k < 3; k++)
    {
        float lb = bf - k * 2f / 3; float SL = 62f / ((swList.Count + 2) / 3); int n = Math.Max(0, (int)MathF.Floor(lb / SL)); float since = (lb - n * SL) * (BeatT(tkB0 + 2) - BeatT(tkB0)) / 2;
        int idx = n * 3 + k; if (idx >= swList.Count) { n = (swList.Count - 1 - k) / 3; idx = n * 3 + k; since = 9; } int prev = Math.Max(0, (n - 1) * 3 + k);
        if (k == 0) { shownFirst = idx; lastSwitch = since; }
        float x = x0 + k * (334 + gap), y = top + 8 * MathF.Sin(T * 1.4f + k * 1.9f);
        // the sweep: the graphic at the top goes to full scale and back in about a second after each change
        double ks = since < .35f ? 1 - Math.Pow(1 - since / .35f, 3) : since < .45f ? 1 : 1 - Math.Clamp((since - .45f) / .55f, 0, 1) * Math.Clamp((since - .45f) / .55f, 0, 1) * (3 - 2 * Math.Clamp((since - .45f) / .55f, 0, 1));
        if (n == 0 && lb < 0) ks = 0;
        var heroR = ReadoutBlend.Sweep(r, ks);
        void One(Design d, float a)
        {
            if (a <= 0) return;
            var rect = new SKRect(x, y, x + w, y + h);
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(170 * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 22) }) c.DrawRoundRect(SKRect.Inflate(rect, 4, 4), 18, 18, sh);
            if (a < 1) c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * a)) }); else c.Save();
            c.ClipRoundRect(new SKRoundRect(rect, 16), antialias: true); c.Translate(x, y); c.Scale(sc);
            new Scene(c, r, new VitraSettings { Design = d.Id }, T, logo) { HeroReadout = heroR }.Draw(380, 1080, "21:47");
            c.Restore();
            using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = gold.WithAlpha((byte)(80 * a)) }; c.DrawRoundRect(rect, 16, 16, fr);
        }
        // the soft design change: the old design melts into the new one
        float e = Ease(Clamp01(since / .5f)), a0 = Clamp01((t - .1f) / .4f);
        if (n > 0 && e < 1) One(swList[prev], a0);
        One(swList[idx], n > 0 ? e : a0);
        Text(c, swList[idx].Name, x + w / 2, top + h + 58, 28, white, Fonts.LabelSemi, n > 0 ? Clamp01(since / .3f) : a0);
    }
    var fam = Fam(swList[shownFirst]);
    Text(c, "THE BEST DESIGNS", W / 2, 250, 34, soft, Fonts.Orbitron, 1, 10);
    Slam(c, fam, W / 2, 370, 74, gold, Fonts.Orbitron, swList.FindIndex(d => Fam(d) == fam) == shownFirst ? lastSwitch : 9, 5, 2.4f, -6);
    Text(c, "soft design change  ·  sweep to full scale", W / 2, 440, 32, white, Fonts.Label, 1);
    int shown = Math.Min(swList.Count, shownFirst + 3);
    Text(c, $"{shown} / {swList.Count}", W / 2, H - 150, 40, soft, Fonts.Exo, 1, 3);
}
var swScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("t1-intro", 0, V(beats[0]), TkIntro, 0, violet), ("t2-title", V(beats[0]), V(BeatT(tkB0)), Title, .8f, gold),
    ("s3-switch", V(BeatT(tkB0)), V(BeatT(tkB0 + 32)), (c, t, T) => SwitchScene(c, t, T), .7f, gold), ("s4-switch", V(BeatT(tkB0 + 32)), tkSplit, (c, t, T) => SwitchScene(c, t + 99, T), .7f, gold), ("t7-outro", tkSplit, tkEnd, TkOutro, 0, gold),
};
// ---------------------------------------------------------------- the 4-minute cut: the phone view, live at 30 pictures a second, right after the title
void PhoneScene(SKCanvas c, float t, float T)
{
    float len = layouts ? Bar(46) - Bar(42) : BeatT(64) - BeatT(48), half = len / 2; bool alarm = t >= half; float u = alarm ? t - half : t;
    float e = Back(Clamp01(u / .55f)), a = Clamp01(u * 3) * (alarm ? 1 : Clamp01((half - u) / .25f + (alarm ? 1 : 0)));
    if (!alarm) a = Clamp01(u * 3) * Clamp01((half - u) / .2f);
    Text(c, "NEW IN SENTINEL", W / 2, 250, 34, soft, Fonts.Orbitron, 1, 10);
    Slam(c, alarm ? "ALARM ON YOUR PHONE" : "PHONE VIEW - 30 FPS", W / 2, 370, alarm ? 56 : 66, alarm ? new SKColor(0xFF, 0x4D, 0x4D) : gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    Text(c, alarm ? "red frame, notice, sound and vibration" : "every animation runs live on your phone", W / 2, 440, 32, white, Fonts.Label, Clamp01((u - .25f) / .4f));
    var r = alarm ? With(97, 95, .98, .97) : With(66 + 6 * Math.Sin(T), 70 + 5 * Math.Sin(T * .8), .55 + .35 * Math.Sin(T * 1.7), .8);
    if (alarm) r.Alarm = "CPU 97 °C";
    float push = Clamp01(u / half), z = alarm ? .8f + .06f * push : .8f + .05f * push, zx = alarm ? 700 : W / 2;
    // the phone shakes on every beat while the alarm runs: vibration
    float vib = alarm ? 7 * MathF.Exp(-SinceBeat(T) * 9) * MathF.Sin(T * 160) : 0;
    c.Save(); c.Translate(zx, 1060); c.Scale(z * (.6f + .4f * e)); c.Translate(-zx, -1060);
    float pw = 300; var pc = new SKRect(40, 640, 40 + pw, 640 + pw * 1080 / 380f);
    var set = new VitraSettings { Design = "lux-liquid-orbs", Alarm = true };
    Sidebar(c, set, r, T, pc.Left, pc.Top, pw / 380, a);
    Text(c, "YOUR PC", pc.MidX, pc.Top - 28, 30, gold, Fonts.Orbitron, a, 6);
    float sw = 560, sh = sw * 1080 / 480f, bz = 18, st = 44, px = W - 40 - sw - 2 * bz + vib, py = 470;
    var outer = new SKRect(px, py, px + sw + 2 * bz, py + sh + st + 2 * bz);
    using (var sh2 = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(180 * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 30) }) c.DrawRoundRect(new SKRect(outer.Left, outer.Top + 20, outer.Right, outer.Bottom + 20), 70, 70, sh2);
    using (var body = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(outer.Left, outer.Top), new SKPoint(outer.Right, outer.Bottom), new[] { new SKColor(0x3A, 0x3F, 0x47, (byte)(255 * a)), new SKColor(0x12, 0x14, 0x18, (byte)(255 * a)), new SKColor(0x2A, 0x2E, 0x35, (byte)(255 * a)) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(outer, 70, 70, body);
    var screen = new SKRect(px + bz, py + bz, px + bz + sw, py + bz + sh + st);
    c.Save(); c.ClipRoundRect(new SKRoundRect(screen, 54), antialias: true);
    c.DrawRect(screen, new SKPaint { Color = SKColors.Black });
    c.Save(); c.Translate(screen.Left, screen.Top + st); c.Scale(sw / 480f);
    new Scene(c, r, new VitraSettings { Design = "lux-liquid-orbs", SidebarWidth = 480, Alarm = true }, T, logo).Draw(480, 1080, "21:47");
    c.Restore();
    if (alarm)
    {
        // the page's own alarm: a pulsing red edge and the notice at the top
        float pu = .65f + .35f * MathF.Sin(T * 2 * MathF.PI);
        using (var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 14, Color = new SKColor(255, 59, 59, (byte)(255 * a * pu)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 10) }) c.DrawRoundRect(screen, 54, 54, edge);
        var nr = new SKRect(screen.Left + 20, screen.Top + 70, screen.Right - 20, screen.Top + 170);
        using (var bg = new SKPaint { IsAntialias = true, Color = new SKColor(40, 8, 10, (byte)(240 * a)) }) c.DrawRoundRect(nr, 18, 18, bg);
        using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(255, 59, 59, (byte)(255 * a)) }) c.DrawRoundRect(nr, 18, 18, fr);
        Text(c, "⚠ NemeSIS SENTINEL", nr.MidX, nr.Top + 38, 22, new SKColor(0xFF, 0x6B, 0x6B), Fonts.LabelBold, a, 2);
        Text(c, "CPU 97 °C – too hot", nr.MidX, nr.Top + 78, 28, white, Fonts.LabelSemi, a);
    }
    c.Restore();
    Text(c, "21:47", screen.Left + 70, screen.Top + 34, 26, white, Fonts.LabelSemi, a);
    Text(c, alarm ? "BEEP - BZZZ" : "YOUR PHONE", outer.MidX, outer.Bottom + 52, 30, alarm ? new SKColor(0xFF, 0x6B, 0x6B) : gold, Fonts.Orbitron, a, 6);
    for (int k = 0; k < 3; k++)
    {
        float on = .35f + .65f * MathF.Pow(.5f + .5f * MathF.Cos((T * 1.6f - k * .18f) * 2 * MathF.PI), 2), rr = 26 + 22 * k;
        using var wp = new SKPath(); wp.AddArc(new SKRect(pc.Right + 20 - rr, 1000 - rr, pc.Right + 20 + rr, 1000 + rr), -40, 80);
        c.DrawPath(wp, new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = 7, StrokeCap = SKStrokeCap.Round, Color = (alarm ? new SKColor(255, 80, 80) : gold).WithAlpha((byte)(255 * a * on)), IsAntialias = true });
    }
    c.Restore();
    if (!alarm) Text(c, "30 pictures a second  ·  your own Wi-Fi  ·  no app", W / 2, H - 110, 32, soft, Fonts.Exo, a, 2);
    else Text(c, "tap once: sound on  ·  Android vibrates", W / 2, H - 110, 32, soft, Fonts.Exo, a, 2);
}
// ---------------------------------------------------------------- every layout (--layouts): a monitor, the sidebar on every side, the camera moves in
var laySegs = new (string Kind, string Title, string Sub, int Bar0, int Bars, string[] Ids)[]
{
    ("right", "SIDEBAR RIGHT", "the classic: one column on the right", 6, 5, new[] { "lux-liquid-orbs", "lux-chronograph", "glass-cylinders", "aurora-helix", "3d-lava-lamps" }),
    ("left", "SIDEBAR LEFT", "the same sidebar on the other side", 11, 5, new[] { "lux-gyroscope", "3d-crystal-orbs", "lumen-tube-equalizer", "lux-vault-door", "perfume-flacon" }),
    ("top", "BAR AT THE TOP", "a slim bar across the whole screen", 16, 6, new[] { "lux-turbines", "3d-coolant-loop", "tech-flow-wheels", "lux-hi-fi-vu", "aurora-tubes", "lumen-hex-crystal-tubes" }),
    ("bottom", "BAR AT THE BOTTOM", "two rows, everything in view", 22, 5, new[] { "lux-crystal-decanters", "3d-twin-turbines", "lux-gold-bullion", "tech-glass-engine", "bubble-column" }),
    ("wide", "TWO COLUMNS", "more room for every value", 27, 4, new[] { "lux-tourbillon", "3d-test-tube-rack", "lux-art-deco", "aurora-bank" }),
    ("ess", "ESSENTIALS", "only the key values, really large", 31, 4, new[] { "glass-cylinders", "lux-liquid-orbs", "aurora-helix", "lux-steel-reactors" }),
    ("full", "FULL SCREEN", "the whole monitor as a dashboard", 35, 7, new[] { "lux-liquid-gyroscope", "lux-chrome-spheres", "3d-crystal-cylinders", "lux-cut-gems", "lux-carbon-cockpit", "tech-power-cells", "lux-forge" }),
};
VitraSettings LaySet(string kind, string id, int bar)
{
    var s = new VitraSettings { Design = id };
    switch (kind)
    {
        case "left": s.Edge = Edge.Left; break;
        case "top": s.Edge = Edge.Top; s.BarRows = 1; break;
        case "bottom": s.Edge = Edge.Bottom; s.BarRows = 2; break;
        case "wide": s.Columns = 2; break;
        case "ess": s.Essentials = true; break;
        case "full": s.Fullscreen = true; s.FullscreenLayout = bar % 2 == 0 ? "middle" : "left"; break;
    }
    return s;
}
SKRect LayRect(string kind, VitraSettings s) => kind switch
{
    "left" => new SKRect(0, 0, s.Width, 1080),
    "top" => new SKRect(0, 0, 1920, s.BarHeight * s.BarRows),
    "bottom" => new SKRect(0, 1080 - s.BarHeight * s.BarRows, 1920, 1080),
    "full" => new SKRect(0, 0, 1920, 1080),
    _ => new SKRect(1920 - s.Width, 0, 1920, 1080),
};
void Monitor(SKCanvas c, float T)
{
    // the bezel, the stand and a calm desktop
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 40) }) c.DrawRoundRect(new SKRect(-30, -10, 1950, 1150), 30, 30, sh);
    using (var st = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 1110), new SKPoint(0, 1300), new[] { new SKColor(0x2A, 0x2E, 0x35), new SKColor(0x10, 0x12, 0x16) }, null, SKShaderTileMode.Clamp) })
    { c.DrawRect(new SKRect(880, 1100, 1040, 1260), st); c.DrawRoundRect(new SKRect(680, 1250, 1240, 1285), 14, 14, st); }
    using (var bz = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, -30), new SKPoint(0, 1110), new[] { new SKColor(0x34, 0x38, 0x40), new SKColor(0x14, 0x16, 0x1A) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(-30, -30, 1950, 1112), 26, 26, bz);
    using (var wp = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(1920, 1080), new[] { new SKColor(0x0B, 0x10, 0x22), new SKColor(0x1A, 0x0E, 0x2C), new SKColor(0x08, 0x14, 0x1C) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(0, 0, 1920, 1080, wp);
    Blob(c, 620 + 80 * MathF.Sin(T * .2f), 420, 420, violet, .35f); Blob(c, 1250, 650 + 60 * MathF.Sin(T * .17f), 380, blue, .3f); Blob(c, 960, 300, 300, gold, .12f);
    using (var tb = new SKPaint { Color = new SKColor(10, 12, 16, 220) }) c.DrawRect(0, 1032, 1920, 48, tb);
    using (var ic = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 70) }) for (int i = -3; i <= 3; i++) c.DrawRoundRect(new SKRect(948 + i * 46, 1042, 972 + i * 46, 1066), 6, 6, ic);
}
void LayoutScene(SKCanvas c, float t, float T)
{
    int bar = Math.Max(0, BeatAt(T) / 4);
    int si = 0; for (int i = 0; i < laySegs.Length; i++) if (bar >= laySegs[i].Bar0) si = i;
    var seg = laySegs[si]; float s0 = Bar(seg.Bar0), segLen = Bar(seg.Bar0 + seg.Bars) - s0, u = T - s0, barLen = Bar(seg.Bar0 + 1) - s0;
    int k = Math.Clamp(bar - seg.Bar0, 0, seg.Ids.Length - 1); float since = T - Bar(seg.Bar0 + k);
    var set = LaySet(seg.Kind, seg.Ids[k], k); var rect = LayRect(seg.Kind, set);
    // slide in from its own edge, out again at the end
    float inK = Back(Clamp01((u - .15f) / .6f)), outK = Ease(Clamp01((u - (segLen - .5f)) / .45f)), slide = (1 - inK) + outK;
    float sx = 0, sy = 0;
    switch (seg.Kind) { case "left": sx = -rect.Width * slide; break; case "top": sy = -rect.Height * slide; break; case "bottom": sy = rect.Height * slide; break; case "full": break; default: sx = rect.Width * slide; break; }
    float fullA = seg.Kind == "full" ? Clamp01(inK) * (1 - outK) : 1;
    // camera: wide on the monitor, then close on the panel, out again before the next layout
    float zin = Ease(Clamp01((u - barLen * .75f) / 1.0f)), zout = Ease(Clamp01((u - (segLen - 1.7f)) / 1.0f)), z = zin * (1 - zout);
    float hold = Clamp01((u - barLen * .75f - 1f) / Math.Max(1, segLen - barLen * .75f - 2.7f));
    float ws = 1000f / 1920, wx = 960, wy = 540, woy = 1010;
    float cs, cx, cy; bool horiz = seg.Kind is "top" or "bottom";
    if (horiz) { cs = seg.Kind == "top" ? 2.2f : 1.6f; float m = 540 / cs; cx = m + (1920 - 2 * m) * Ease(hold); cy = rect.MidY; }
    else if (seg.Kind == "full") { cs = 1.0f; cx = 540 + 840 * Ease(hold); cy = 540; }
    else { cs = 1.3f; cx = rect.MidX; cy = 540; }
    float S = ws + (cs - ws) * z, X = wx + (cx - wx) * z, Y = wy + (cy - wy) * z, OY = woy + (1080 - woy) * z;
    c.Save(); c.Translate(W / 2, OY); c.Scale(S); c.Translate(-X, -Y);
    Monitor(c, T);
    c.Save(); c.ClipRect(new SKRect(0, 0, 1920, 1080));
    var r = Live(T); float sw = Clamp01(since / 1.0f), sweepK = k > 0 && since < 1 ? MathF.Sin(sw * MathF.PI) : 0;
    void Panel(VitraSettings ps, float a)
    {
        if (a <= 0) return;
        var pr = LayRect(seg.Kind, ps);
        c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * a)) });
        c.Translate(pr.Left + sx, pr.Top + sy); c.ClipRect(new SKRect(0, 0, pr.Width, pr.Height));
        new Scene(c, r, ps, T, logo) { HeroReadout = sweepK > 0 ? ReadoutBlend.Sweep(r, sweepK) : null }.Draw((int)pr.Width, (int)pr.Height, "21:47");
        c.Restore();
    }
    // the bars change with a hard cut on the beat: their texts sit in other places, a fade would double them
    float f = k > 0 && !horiz ? Clamp01(since / .4f) : 1;
    if (f < 1) Panel(LaySet(seg.Kind, seg.Ids[k - 1], k - 1), fullA);
    Panel(set, fullA * f);
    c.Restore(); c.Restore();
    // titles
    float ta = Clamp01(u / .3f) * (1 - outK);
    Text(c, $"LAYOUT  {si + 1}/{laySegs.Length}", W / 2, 175, 32, soft, Fonts.Orbitron, ta, 10);
    Slam(c, seg.Title, W / 2, 272, seg.Title.Length > 14 ? 62 : 74, gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    Text(c, seg.Sub, W / 2, 336, 32, white, Fonts.Label, Clamp01((u - .25f) / .4f) * (1 - outK));
    Text(c, Designs.Get(seg.Ids[k]).Name + (seg.Kind == "full" ? (set.FullscreenLayout == "left" ? "  ·  design left" : "  ·  design in the middle") : ""), W / 2, H - 110, 34, white, Fonts.LabelSemi, Clamp01(since / .3f) * (1 - outK));
}
var layScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, (c, t, T) => Intro(c, t * introLen / tTitle, T), 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
    ("l-a", tDesigns, Bar(22), LayoutScene, .5f, blue), ("l-b", Bar(22), Bar(42), LayoutScene, .5f, blue),
    ("l-top", Bar(16), Bar(22), LayoutScene, .5f, blue), ("l-bot", Bar(22), Bar(27), LayoutScene, .5f, blue),
    ("p-phone", Bar(42), Bar(46), PhoneScene, 1, blue), ("8-outro", tOutro, tEnd, (c, t, T) => Outro(c, t * outroLen / (tEnd - tOutro), T), 0, gold),
};
// ---------------------------------------------------------------- three more 2:13 cuts on "Shake it" (--mix 1|2|3)
var mixList = Designs.All.Where(d => d.Is3D()).Concat(Designs.All.Where(d => d.IsLumen())).Concat(Designs.All.Where(d => d.IsOriginal())).ToList();
string MixFam(Design d) => d.Is3D() ? "REAL 3D" : d.IsLumen() ? "LUMEN CLASSICS" : "NEMESIS ORIGINALS";
void MixSwitch(SKCanvas c, float t, float T)
{
    int b0 = BeatAt(tDesigns + .01f), total = BeatAt(tOutro + .01f) - b0; float beatLen = (BeatT(b0 + 8) - BeatT(b0)) / 8;
    float bf = BeatF(T) - b0, sc = 334f / 380, top = 600, gap = 19, x0 = (W - 3 * 334 - 2 * gap) / 2, w = 380 * sc, h = 1080 * sc;
    var r = Live(T); int shownFirst = 0; float lastSwitch = 0; float SL = (float)total / ((mixList.Count + 2) / 3);
    for (int k = 0; k < 3; k++)
    {
        float lb = bf - k * SL / 3; int n = Math.Max(0, (int)MathF.Floor(lb / SL)); float since = (lb - n * SL) * beatLen;
        int idx = n * 3 + k; if (idx >= mixList.Count) { n = (mixList.Count - 1 - k) / 3; idx = n * 3 + k; since = 9; } int prev = Math.Max(0, (n - 1) * 3 + k);
        if (k == 0) { shownFirst = idx; lastSwitch = since; }
        float x = x0 + k * (334 + gap), y = top + 8 * MathF.Sin(T * 1.4f + k * 1.9f);
        double ks = since < .35f ? 1 - Math.Pow(1 - since / .35f, 3) : since < .45f ? 1 : 1 - Math.Pow(Math.Clamp((since - .45f) / .55f, 0, 1), 2);
        if (n == 0 && lb < 0) ks = 0;
        var heroR = ReadoutBlend.Sweep(r, ks);
        float bt = Pulse(T), wb = Wob(T, k);
        void One(Design d, float a)
        {
            if (a <= 0) return;
            c.Save(); c.Translate(x + w / 2, y + h / 2); float bs = 1 + .025f * bt; c.Scale(bs * (1 + wb), bs * (1 - wb)); c.Translate(-(x + w / 2), -(y + h / 2));
            var rect = new SKRect(x, y, x + w, y + h);
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(170 * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 22) }) c.DrawRoundRect(SKRect.Inflate(rect, 2, 2), 18, 18, sh);
            if (a < 1) c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * a)) }); else c.Save();
            c.ClipRoundRect(new SKRoundRect(rect, 16), antialias: true); c.Translate(x, y); c.Scale(sc);
            new Scene(c, r, new VitraSettings { Design = d.Id }, T, logo) { HeroReadout = heroR }.Draw(380, 1080, "21:47");
            c.Restore();
            using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = gold.WithAlpha((byte)(80 * a)) }) c.DrawRoundRect(rect, 16, 16, fr);
            c.Restore();
        }
        float e = Ease(Clamp01(since / .5f)), a0 = Clamp01((t - .1f) / .4f);
        if (n > 0 && e < 1) One(mixList[prev], a0);
        One(mixList[idx], n > 0 ? e : a0);
        Text(c, mixList[idx].Name, x + w / 2, top + h + 58, 28, white, Fonts.LabelSemi, n > 0 ? Clamp01(since / .3f) : a0);
    }
    var fam = MixFam(mixList[shownFirst]);
    Text(c, "SOFT DESIGN CHANGE", W / 2, 250, 34, soft, Fonts.Orbitron, 1, 10);
    Slam(c, fam, W / 2, 370, fam.Length > 14 ? 62 : 74, gold, Fonts.Orbitron, mixList.FindIndex(d => MixFam(d) == fam) == shownFirst ? lastSwitch : 9, 5, 2.4f, -6);
    Text(c, "the old design melts into the new one  ·  sweep to full scale", W / 2, 440, 30, white, Fonts.Label, 1);
    Text(c, $"{Math.Min(mixList.Count, shownFirst + 3)} / {mixList.Count}", W / 2, H - 150, 40, soft, Fonts.Exo, 1, 3);
}
float mixMid = BeatT(BeatAt(tDesigns + .01f) + 84);
var mixScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, (c, t, T) => Intro(c, t * introLen / tTitle, T), 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
    ("m-a", tDesigns, mixMid, mix == 3 ? MixSwitch : FxScene, mix == 3 ? .7f : 1, mix == 3 ? gold : new SKColor(255, 90, 60)),
    ("m-b", mixMid, tOutro, mix == 3 ? MixSwitch : FxScene, mix == 3 ? .7f : 1, mix == 3 ? gold : new SKColor(255, 90, 60)),
    ("8-outro", tOutro, tEnd, (c, t, T) => Outro(c, t * outroLen / (tEnd - tOutro), T), 0, gold),
};
// ---------------------------------------------------------------- the explainer (--mix 5): what Sentinel is and how it was built
float TW(string s, SKTypeface tf, float size) { using var p = new SKPaint { Typeface = tf, TextSize = size }; return p.MeasureText(s); }
void TextL(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, float a = 1) => Text(c, s, x + TW(s, tf, size) / 2, y, size, col, tf, a);
float Hash01(int n) { n = (n << 13) ^ n; return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483648f; }
var emojiTf = SKTypeface.FromFile("/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf") ?? SKTypeface.Default;
var mono = SKTypeface.FromFile("/usr/share/fonts/truetype/dejavu/DejaVuSansMono.ttf") ?? SKTypeface.Default;
string[] codeLines = File.Exists(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Vitra.Render/Lux/LuxG.cs")) ? File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "../../../../../src/Vitra.Render/Lux/LuxG.cs")) : File.ReadAllLines("/home/claude/vitra-src/src/Vitra.Render/Lux/LuxG.cs");
var exCh = new (string Part, string Title, int Bars)[]
{
    ("WHAT IT IS", "WHAT IS SENTINEL?", 4), ("WHAT IT IS", "WHAT YOU SEE", 7), ("WHAT IT IS", "IT WARNS YOU", 4), ("WHAT IT IS", "YOUR STYLE", 3), ("WHAT IT IS", "ANYWHERE", 3),
    ("HOW WE BUILT IT", "HOW IT STARTED", 5), ("HOW WE BUILT IT", "MADE BY NEMESIS", 4), ("HOW WE BUILT IT", "THE TECH", 4), ("HOW WE BUILT IT", "HOW WE WORK", 3), ("HOW WE BUILT IT", "TESTED", 2), ("HOW WE BUILT IT", "IN NUMBERS", 2),
};
var exGrid = Designs.All.Where(d => d.IsLuxury() || d.Family is "Glass tech" or "Aurora Glass" || d.Is3D()).Where((d, i) => i % 3 == 0).ToList();
void Callout(SKCanvas c, float x0, float y0, float x1, float y1, string label, string sub, float a)
{
    if (a <= 0) return;
    using (var ln = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = gold.WithAlpha((byte)(230 * a)) }) { c.DrawLine(x0, y0, x0 + (x1 - x0) * Ease(a), y0 + (y1 - y0) * Ease(a), ln); }
    using (var dot = new SKPaint { IsAntialias = true, Color = gold.WithAlpha((byte)(255 * a)) }) c.DrawCircle(x0, y0, 7, dot);
    TextL(c, label, x1 + 14, y1 + 12, 36, white, Fonts.LabelSemi, a);
    if (sub.Length > 0) TextL(c, sub, x1 + 14, y1 + 52, 26, soft, Fonts.Label, a);
}
void ExplainScene(SKCanvas c, float t, float T)
{
    int bar = Math.Max(0, BeatAt(T) / 4), b0 = BeatAt(tDesigns + .01f) / 4, ci = 0, cb = b0;
    while (ci < exCh.Length - 1 && bar >= cb + exCh[ci].Bars) { cb += exCh[ci].Bars; ci++; }
    var ch = exCh[ci]; float u = T - Bar(cb), len = Bar(cb + ch.Bars) - Bar(cb), beat = (Bar(cb + 1) - Bar(cb)) / 4;
    float A(float at) => Clamp01((u - at) / .4f) * Clamp01((len - u) / .35f);
    float fade = Clamp01(u / .35f) * Clamp01((len - u) / .35f);
    Text(c, $"PART {(ch.Part == "WHAT IT IS" ? 1 : 2)}  ·  {ch.Part}", W / 2, 175, 30, soft, Fonts.Exo, fade, 8);
    Slam(c, ch.Title, W / 2, 272, ch.Title.Length > 14 ? 64 : 76, gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    var r = Live(T);
    switch (ch.Title)
    {
        case "WHAT IS SENTINEL?":
        {
            Text(c, "A hardware monitor for Windows.", W / 2, 400, 42, white, Fonts.LabelSemi, A(.4f));
            Text(c, "It sits at the edge of your screen", W / 2, 460, 36, soft, Fonts.Label, A(beat * 4));
            Text(c, "and shows what your PC is doing – live.", W / 2, 508, 36, soft, Fonts.Label, A(beat * 5));
            float S = .5f * (.92f + .08f * Ease(Clamp01(u / len)));
            c.Save(); c.Translate(W / 2, 1120); c.Scale(S); c.Translate(-960, -540);
            Monitor(c, T);
            float sl = 1 - Back(Clamp01((u - beat * 2) / .6f));
            c.Save(); c.ClipRect(new SKRect(0, 0, 1920, 1080)); c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * fade)) });
            c.Translate(1540 + 380 * sl, 0); new Scene(c, r, new VitraSettings { Design = "glass-cylinders" }, T, logo).Draw(380, 1080, "21:47"); c.Restore(); c.Restore();
            c.Restore();
            Text(c, "one portable exe  ·  no installation  ·  Windows 10/11", W / 2, H - 230, 30, gold, Fonts.Exo, A(beat * 9), 2);
            break;
        }
        case "WHAT YOU SEE":
        {
            float s0 = .98f, sx0 = 70, sy0 = 400, sw = 380 * s0, sh = 1080 * s0;
            Sidebar(c, new VitraSettings { Design = "glass-cylinders" }, r, T, sx0, sy0, s0, fade);
            // where each part really sits in the sidebar (fraction of its height) and where its label goes
            // each part framed where it really sits in the sidebar (top and bottom as fractions of its height), the label beside it
            var parts = new (float T0, float T1, float L, string Lb, string S)[]
            {
                (.055f, .30f, .17f, "CPU & GPU temperature", "the big graphic at the top"), (.305f, .445f, .33f, "CPU", "load · clock · power · voltage · fan"), (.445f, .512f, .46f, "Every core", "one glass per core"),
                (.518f, .715f, .59f, "GPU", "hotspot · load · clock · power · VRAM"), (.72f, .752f, .71f, "RAM", "used of total"), (.757f, .865f, .82f, "Drives", "temperature · read · write"), (.87f, .99f, .935f, "Network", "download · upload · link"),
            };
            int cur = -1; for (int i = 0; i < parts.Length; i++) if (u >= beat * 2 + i * beat * 3.2f) cur = i;
            for (int i = 0; i < parts.Length; i++)
            {
                float y0 = sy0 + sh * parts[i].T0, y1 = sy0 + sh * parts[i].T1, y = (y0 + y1) / 2, ly = sy0 + sh * parts[i].L, a = A(beat * 2 + i * beat * 3.2f);
                if (a <= 0) continue;
                float on = i == cur ? 1 : .35f;
                var fr = new SKRect(sx0 + 8, y0, sx0 + sw - 8, y1);
                using (var glow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, Color = gold.WithAlpha((byte)(120 * a * on)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawRoundRect(fr, 12, 12, glow);
                using (var box = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = gold.WithAlpha((byte)(255 * a * on)) }) c.DrawRoundRect(fr, 12, 12, box);
                Callout(c, sx0 + sw - 8, y, 520, ly - 10, parts[i].Lb, parts[i].S, a * (i == cur ? 1 : .7f));
            }
            Text(c, "animation & design by NemeSIS", W / 2, H - 200, 30, gold, Fonts.Orbitron, A(beat * 4), 3, glow: true);
            break;
        }
        case "IT WARNS YOU":
        {
            var hot = With(97, 95, .98, .97); hot.Alarm = "CPU 97 °C";
            Text(c, "From 85 °C or 95 % load the values turn red.", W / 2, 400, 34, white, Fonts.LabelSemi, A(.4f));
            Text(c, "95 °C for 10 seconds: the overheat alarm.", W / 2, 452, 34, white, Fonts.LabelSemi, A(beat * 4));
            float s0 = .86f; Sidebar(c, new VitraSettings { Design = "lux-chronograph" }, hot, T, 90, 540, s0, fade);
            var nr = new SKRect(500, 1260, 1030, 1400); float na = A(beat * 6);
            using (var bg = new SKPaint { IsAntialias = true, Color = new SKColor(30, 8, 10, (byte)(235 * na)) }) c.DrawRoundRect(nr, 16, 16, bg);
            using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = new SKColor(255, 60, 60, (byte)(255 * na * (.6f + .4f * MathF.Sin(T * 8)))) }) c.DrawRoundRect(nr, 16, 16, fr);
            Text(c, "⚠ NemeSIS Sentinel", nr.MidX, nr.Top + 52, 30, new SKColor(0xFF, 0x6B, 0x6B), Fonts.LabelBold, na);
            Text(c, "CPU 97 °C – too hot", nr.MidX, nr.Top + 104, 34, white, Fonts.LabelSemi, na);
            TextL(c, "a notice on the monitor", 520, 700, 32, soft, Fonts.Label, A(beat * 7));
            TextL(c, "a red frame and sound", 520, 760, 32, soft, Fonts.Label, A(beat * 8));
            TextL(c, "and on your phone too", 520, 820, 32, gold, Fonts.LabelSemi, A(beat * 10));
            break;
        }
        case "YOUR STYLE":
        {
            Text(c, "211 designs in 8 groups – every one animated.", W / 2, 400, 34, white, Fonts.LabelSemi, A(.3f));
            Text(c, "liquid · glass · metal · gold · crystal · light", W / 2, 452, 30, soft, Fonts.Label, A(beat * 3));
            float s0 = .4f, gw = 380 * s0, gh = 1080 * s0, gx = (W - 3 * gw - 2 * 40) / 2; int step = (int)(u / beat);
            for (int k = 0; k < 6; k++)
            {
                int col = k % 3, row = k / 3; var d = exGrid[(step + k * 7) % exGrid.Count];
                Sidebar(c, new VitraSettings { Design = d.Id }, r, T, gx + col * (gw + 40), 540 + row * (gh + 70), s0, fade * Clamp01((u - k * .12f) / .4f));
            }
            break;
        }
        case "ANYWHERE":
        {
            Text(c, "On every side of the screen – or on your phone.", W / 2, 400, 34, white, Fonts.LabelSemi, A(.3f));
            var lay = new[] { ("right", "Right"), ("left", "Left"), ("top", "Top"), ("bottom", "Bottom"), ("wide", "Two columns"), ("full", "Full screen") };
            float mw = 420, mh = 236;
            for (int i = 0; i < lay.Length; i++)
            {
                float a = A(i * beat * 1.5f), x = i % 2 == 0 ? 90 : W - 90 - mw, y = 520 + (i / 2) * (mh + 110);
                var m = new SKRect(x, y, x + mw, y + mh);
                using (var bz = new SKPaint { IsAntialias = true, Color = new SKColor(0x22, 0x26, 0x2C, (byte)(255 * a)) }) c.DrawRoundRect(SKRect.Inflate(m, 8, 8), 12, 12, bz);
                using (var sc2 = new SKPaint { Color = new SKColor(0x10, 0x14, 0x24, (byte)(255 * a)) }) c.DrawRect(m, sc2);
                var pr = lay[i].Item1 switch { "right" => new SKRect(m.Right - mw * .2f, m.Top, m.Right, m.Bottom), "left" => new SKRect(m.Left, m.Top, m.Left + mw * .2f, m.Bottom), "top" => new SKRect(m.Left, m.Top, m.Right, m.Top + mh * .2f), "bottom" => new SKRect(m.Left, m.Bottom - mh * .3f, m.Right, m.Bottom), "wide" => new SKRect(m.Right - mw * .4f, m.Top, m.Right, m.Bottom), _ => m };
                using (var pp = new SKPaint { Color = gold.WithAlpha((byte)(200 * a * (.75f + .25f * Pulse(T)))) }) c.DrawRect(pr, pp);
                Text(c, lay[i].Item2, m.MidX, m.Bottom + 60, 32, white, Fonts.LabelSemi, a);
            }
            break;
        }
        case "HOW IT STARTED":
        {
            var ev = new (string D, string S)[]
            {
                ("October", "the idea: a sidebar for CPU, GPU, RAM, drives, network"), ("Nov 1", "Lumen 2.0 – the sidebar before Sentinel"), ("Dec 7", "Lumen 6.3.1 – The Glass Edition"),
                ("Dec 9", "a fresh start: NemeSIS Sentinel 1.0 – First Light"), ("Dec 10", "1.1 – Living Glass"), ("Dec 11", "1.2 – Liquid Luxury  ·  1.2.1 – Live Phone"),
            };
            float x = 150, y0 = 440, gapy = 205;
            using (var ln = new SKPaint { IsAntialias = true, StrokeWidth = 4, Color = gold.WithAlpha(120) }) c.DrawLine(x, y0, x, y0 + gapy * (ev.Length - 1) * Clamp01(u / (len * .8f)), ln);
            for (int i = 0; i < ev.Length; i++)
            {
                float a = A(i * beat * 3), y = y0 + i * gapy;
                using (var dot = new SKPaint { IsAntialias = true, Color = (i >= 3 ? gold : soft).WithAlpha((byte)(255 * a)) }) c.DrawCircle(x, y, 14 + 6 * Pulse(T) * (i >= 3 ? 1 : 0), dot);
                TextL(c, ev[i].D, x + 46, y + 14, 40, i >= 3 ? gold : white, Fonts.Exo, a);
                TextL(c, ev[i].S, x + 46, y + 64, 30, soft, Fonts.Label, a);
            }
            break;
        }
        case "MADE BY NEMESIS":
        {
            void Card(float y, string who, string role, string[] lines, float a, bool lg)
            {
                var rc = new SKRect(80, y, W - 80, y + 560);
                using (var bg = new SKPaint { IsAntialias = true, Color = new SKColor(18, 20, 26, (byte)(235 * a)) }) c.DrawRoundRect(rc, 26, 26, bg);
                using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha((byte)(140 * a)) }) c.DrawRoundRect(rc, 26, 26, fr);
                if (lg) Logo(c, rc.Left + 110, rc.Top + 110, 130, a);
                TextL(c, who, rc.Left + (lg ? 200 : 60), rc.Top + 100, 58, gold, Fonts.Orbitron, a);
                TextL(c, role, rc.Left + (lg ? 200 : 60), rc.Top + 150, 30, soft, Fonts.Label, a);
                for (int i = 0; i < lines.Length; i++) TextL(c, "•  " + lines[i], rc.Left + 60, rc.Top + 250 + i * 66, 36, white, Fonts.LabelSemi, a * Clamp01((u - (lg ? 0 : beat * 6) - i * beat) / .4f));
            }
            Card(560, "NemeSIS", "idea · design · decisions", new[] { "the idea and the look", "picks every design", "tests on his own PC", "decides every release" }, A(.2f), true);
            break;
        }
        case "THE TECH":
        {
            // the real code of a design scrolls by, the design it draws next to it
            var box = new SKRect(60, 400, 680, 1560); float sc0 = Clamp01(u / len);
            using (var bg = new SKPaint { IsAntialias = true, Color = new SKColor(10, 12, 16, (byte)(240 * fade)) }) c.DrawRoundRect(box, 18, 18, bg);
            c.Save(); c.ClipRoundRect(new SKRoundRect(box, 18), antialias: true);
            using (var cp = new SKPaint { Typeface = mono, TextSize = 17, IsAntialias = true })
            {
                int first = (int)(sc0 * 60);
                for (int i = 0; i < 46 && first + i < codeLines.Length; i++)
                {
                    string ln = codeLines[first + i]; if (ln.Length > 58) ln = ln[..58];
                    cp.Color = (ln.TrimStart().StartsWith("//") ? new SKColor(0x7F, 0x9A, 0x7F) : ln.Contains("static") ? gold : new SKColor(0xC8, 0xD2, 0xDE)).WithAlpha((byte)(255 * fade));
                    c.DrawText(ln, box.Left + 18, box.Top + 34 + i * 25 - (sc0 * 60 % 1) * 25, cp);
                }
            }
            c.Restore();
            Sidebar(c, new VitraSettings { Design = "lux-liquid-orbs" }, r, T, 710, 400, .98f, fade);
            var chips = new[] { "C#  ·  .NET 8", "Avalonia  ·  SkiaSharp", "LibreHardwareMonitor + OpenHardwareMonitor", "PawnIO driver" };
            for (int i = 0; i < chips.Length; i++) Text(c, chips[i], W / 2, 1640 + i * 50, 32, i == 2 ? soft : white, Fonts.LabelSemi, A(beat * (2 + i * 2)));
            Text(c, "every design is drawn in code – no pictures", W / 2, 360, 30, gold, Fonts.Exo, A(beat * 1), 1);
            break;
        }
        case "HOW WE WORK":
        {
            var steps = new[] { "Idea", "Drafts as pictures", "NemeSIS picks", "Build", "Test", "Release" };
            float cx = W / 2, cy = 1020, R = 400; int on = (int)(u / beat) % steps.Length;
            using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = gold.WithAlpha((byte)(90 * fade)) }) c.DrawCircle(cx, cy, R, ring);
            for (int i = 0; i < steps.Length; i++)
            {
                float ang = -MathF.PI / 2 + i * 2 * MathF.PI / steps.Length, x = cx + R * MathF.Cos(ang), y = cy + R * MathF.Sin(ang), a = A(i * .15f); bool hi2 = i == on;
                using (var dot = new SKPaint { IsAntialias = true, Color = (hi2 ? gold : new SKColor(40, 44, 52)).WithAlpha((byte)(255 * a)) }) c.DrawCircle(x, y, hi2 ? 30 : 22, dot);
                Text(c, steps[i], x, y + (MathF.Sin(ang) > .3f ? 80 : -46), 36, hi2 ? gold : white, Fonts.LabelSemi, a);
            }
            Text(c, "again and again", cx, cy + 14, 40, soft, Fonts.Exo, A(beat * 3), 3);
            break;
        }
        case "TESTED":
        {
            var big = new (string N, string L)[] { ("23", "unit tests"), ("211 × 5", "designs × demo PCs, every layout"), ("0", "layout problems"), ("GitHub", "builds and checks every release itself") };
            for (int i = 0; i < big.Length; i++)
            {
                float a = A(i * beat * 1.6f), y = 520 + i * 300;
                Slam(c, big[i].N, W / 2, y, 110, i == 2 ? new SKColor(0x6B, 0xE0, 0x9A) : gold, Fonts.Orbitron, (u - i * beat * 1.6f) * (a > 0 ? 1 : 0), 4, 1.8f, 0);
                Text(c, big[i].L, W / 2, y + 70, 34, white, Fonts.LabelSemi, a);
            }
            break;
        }
        default:
        {
            // the numbers count up in a 2×2 grid
            var big = new (int N, string L)[] { (3, "days"), (4, "releases"), (211, "designs"), (1, "exe") };
            for (int i = 0; i < big.Length; i++)
            {
                float st = i * beat * .8f, a = A(st), x = i % 2 == 0 ? W * .28f : W * .72f, y = 520 + (i / 2) * 250, k = Ease(Clamp01((u - st) / .9f));
                int n = (int)MathF.Round(big[i].N * k);
                c.Save(); c.Translate(x, y); float pop = 1 + .25f * MathF.Exp(-(u - st - .9f) * 8) * (u > st + .9f ? 1 : 0); c.Scale(pop);
                Text(c, n.ToString(), 0, 0, 120, gold, Fonts.Orbitron, a, 4, glow: true); c.Restore();
                Text(c, big[i].L, x, y + 62, 36, white, Fonts.LabelSemi, a);
            }
            // the server: a rack at full load, LEDs flicker, fans race, heat rises, it shakes on every beat
            float ra = A(beat * 2), shake = 6 * Pulse(T) * MathF.Sin(T * 90);
            var rack = new SKRect(W / 2 - 250 + shake, 1050, W / 2 + 250 + shake, 1590);
            c.Save(); c.Translate(0, 40 * (1 - Back(Clamp01((u - beat * 2) / .6f))));
            // heat waves and steam above the rack
            for (int k = 0; k < 6; k++)
            {
                float hx = rack.Left + 50 + k * 80, ph = (T * .9f + k * .37f) % 1;
                using var hp = new SKPath(); hp.MoveTo(hx, rack.Top - 10);
                for (int j = 1; j <= 12; j++) hp.LineTo(hx + 10 * MathF.Sin(j * .9f + T * 6 + k), rack.Top - 10 - j * 14 * (.4f + ph));
                using (var hpp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 120, 60, (byte)(150 * ra * (1 - ph))) }) c.DrawPath(hp, hpp);
            }
            using (var glow = new SKPaint { IsAntialias = true, Color = new SKColor(255, 50, 30, (byte)(110 * ra * (.6f + .4f * MathF.Sin(T * 8)))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 40) }) c.DrawRoundRect(SKRect.Inflate(rack, 20, 20), 26, 26, glow);
            using (var body = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(rack.Left, 0), new SKPoint(rack.Right, 0), new[] { new SKColor(0x26, 0x2A, 0x31, (byte)(255 * ra)), new SKColor(0x3A, 0x3F, 0x48, (byte)(255 * ra)), new SKColor(0x1C, 0x1F, 0x25, (byte)(255 * ra)) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(rack, 18, 18, body);
            for (int unit = 0; unit < 5; unit++)
            {
                var ur = new SKRect(rack.Left + 22, rack.Top + 70 + unit * 92, rack.Right - 22, rack.Top + 70 + unit * 92 + 78);
                using (var up = new SKPaint { IsAntialias = true, Color = new SKColor(0x12, 0x14, 0x18, (byte)(255 * ra)) }) c.DrawRoundRect(ur, 8, 8, up);
                using (var vent = new SKPaint { IsAntialias = true, StrokeWidth = 3, Color = new SKColor(0x30, 0x34, 0x3C, (byte)(255 * ra)) }) for (int v = 0; v < 9; v++) c.DrawLine(ur.Left + 110 + v * 18, ur.Top + 16, ur.Left + 110 + v * 18, ur.Bottom - 16, vent);
                // a racing fan
                float fx = ur.Left + 50, fy = ur.MidY;
                using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(0x55, 0x5B, 0x66, (byte)(255 * ra)) }) c.DrawCircle(fx, fy, 30, fr);
                c.Save(); c.RotateDegrees(T * 1400 + unit * 40, fx, fy);
                using (var bl = new SKPaint { IsAntialias = true, Color = new SKColor(0x9A, 0xA4, 0xB4, (byte)(200 * ra)) }) for (int bld = 0; bld < 5; bld++) { c.RotateDegrees(72, fx, fy); c.DrawOval(new SKRect(fx - 6, fy - 27, fx + 6, fy - 4), bl); }
                c.Restore();
                // flickering LEDs, mostly red and amber
                for (int l = 0; l < 6; l++)
                {
                    float on = Hash01((int)(T * 14) * 31 + unit * 7 + l) > .35f ? 1 : .2f; var lc = l < 3 ? new SKColor(255, 60, 50) : l < 5 ? new SKColor(255, 180, 40) : new SKColor(80, 230, 120);
                    float lx = ur.Right - 150 + l * 24, ly = ur.MidY;
                    using (var lg = new SKPaint { IsAntialias = true, Color = lc.WithAlpha((byte)(255 * ra * on)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) }) c.DrawCircle(lx, ly, 6, lg);
                }
            }
            // the load meter on top: pinned at 100 %
            var mr = new SKRect(rack.Left + 22, rack.Top + 18, rack.Right - 22, rack.Top + 52);
            using (var mb = new SKPaint { IsAntialias = true, Color = new SKColor(0x12, 0x14, 0x18, (byte)(255 * ra)) }) c.DrawRoundRect(mr, 10, 10, mb);
            float fill = Ease(Clamp01((u - beat * 2.5f) / .8f));
            using (var mf = new SKPaint { IsAntialias = true, Color = new SKColor(255, 59, 59, (byte)(255 * ra * (.75f + .25f * MathF.Sin(T * 10)))) }) c.DrawRoundRect(new SKRect(mr.Left + 3, mr.Top + 3, mr.Left + 3 + (mr.Width - 6) * fill, mr.Bottom - 3), 8, 8, mf);
            Text(c, $"LOAD {Math.Round(100 * fill)} %", mr.MidX, mr.MidY + 10, 26, white, Fonts.Orbitron, ra, 3);
            c.Restore();
            // the line, with the two faces
            float sa = A(beat * 4); string sv = "The server was running at full load 24/7";
            float sw2 = TW(sv, Fonts.LabelSemi, 34);
            Text(c, sv, W / 2 - 55, 1700, 34, gold, Fonts.LabelSemi, sa);
            using (var ep = new SKPaint { Typeface = emojiTf, TextSize = 44, IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(255 * sa)) })
            {
                float ex = W / 2 + sw2 / 2 - 22;
                c.Save(); c.Translate(ex + 22, 1688); c.RotateDegrees(180 * Ease(Clamp01((u - beat * 4.5f) / .5f)) + 10 * MathF.Sin(T * 5)); c.DrawText("🙃", -22, 16, ep); c.Restore();
                c.Save(); c.Translate(ex + 82, 1688); c.Scale(1 + .2f * Pulse(T)); c.DrawText("😄", -22, 16, ep); c.Restore();
            }
            break;
        }
    }
}
var exScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, (c, t, T) => Intro(c, t * introLen / tTitle, T), 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
    ("e-a", tDesigns, Bar(27), ExplainScene, .3f, blue), ("e-b", Bar(27), tOutro, ExplainScene, .3f, violet), ("e-who", Bar(32), Bar(36), ExplainScene, .3f, violet), ("e-see", Bar(10), Bar(17), ExplainScene, .3f, blue), ("e-num", Bar(45), Bar(47), ExplainScene, .3f, violet),
    ("8-outro", tOutro, tEnd, (c, t, T) => Outro(c, t * outroLen / (tEnd - tOutro), T), 0, gold),
};
// ---------------------------------------------------------------- idea previews (--ideas): five designs, four effects and a start intro
var ideaList = new (string Title, string Sub)[]
{
    ("FERROFLUID", "magnetic liquid – spikes grow with the load"), ("COOLANT LOOP", "pump, reservoir, radiator – flow speed = load"), ("LIQUID METAL", "chrome drops merge and split"),
    ("PLASMA GLASS", "lightning inside – more load, more bolts"), ("HOURGLASS", "glowing liquid instead of sand"), ("SHOCKWAVE", "a load jump sends a wave down the sidebar"),
    ("CONDENSATION", "cold glass: drops run down"), ("HEAT HAZE", "the air shimmers above hot glass"), ("LIGHTNING", "CPU and GPU both at full load"), ("START INTRO", "the NemeSIS coin, then the sidebar slides in"),
};
SKColor TempCol(float tc) { tc = Math.Clamp(tc, 20, 100); var a = new[] { new SKColor(70, 160, 255), new SKColor(60, 220, 150), new SKColor(255, 190, 60), new SKColor(255, 70, 60) }; float f = (tc - 20) / 80 * 3; int i = Math.Min(2, (int)f); float k = f - i; return new SKColor((byte)(a[i].Red + (a[i + 1].Red - a[i].Red) * k), (byte)(a[i].Green + (a[i + 1].Green - a[i].Green) * k), (byte)(a[i].Blue + (a[i + 1].Blue - a[i].Blue) * k)); }
void GlassBack(SKCanvas c, SKRect r, float rad)
{
    using (var g = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, 0), new SKPoint(r.Right, 0), new[] { new SKColor(255, 255, 255, 34), new SKColor(255, 255, 255, 8), new SKColor(255, 255, 255, 26) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(r, rad, rad, g);
}
void GlassFront(SKCanvas c, SKRect r, float rad)
{
    using (var e = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(255, 255, 255, 90) }) c.DrawRoundRect(r, rad, rad, e);
    using (var h = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, r.Bottom), new[] { new SKColor(255, 255, 255, 120), new SKColor(255, 255, 255, 20) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(r.Left + r.Width * .12f, r.Top + 20, r.Left + r.Width * .17f, r.Bottom - 30), 6, 6, h);
}
float IdLoad(float T, int k) => .5f + .45f * MathF.Sin(T * .9f + k * 1.7f);
void IdeaDesign(SKCanvas c, int id, float T, float u, float a)
{
    for (int k = 0; k < 2; k++)
    {
        float L = IdLoad(T, k), tc = 40 + 55 * L, cx = k == 0 ? W * .29f : W * .71f; var col = TempCol(tc);
        var r = new SKRect(cx - 200, 620, cx + 200, 1400);
        c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * a)) });
        switch (id)
        {
            case 0: // ferrofluid
            {
                GlassBack(c, r, 40);
                c.Save(); c.ClipRoundRect(new SKRoundRect(r, 40), antialias: true);
                using (var pool = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Bottom - 160), new SKPoint(0, r.Bottom), new[] { new SKColor(30, 32, 40), new SKColor(4, 4, 6) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r.Left, r.Bottom - 150, r.Width, 150, pool);
                int n = 9; float baseY = r.Bottom - 145;
                for (int i = 0; i < n; i++)
                {
                    float fx = r.Left + 30 + i * (r.Width - 60) / (n - 1), mid = 1 - MathF.Abs(i - (n - 1) / 2f) / ((n - 1) / 2f);
                    float hgt = (110 + 380 * L * (.45f + .55f * mid)) * (1 + .06f * MathF.Sin(T * 7 + i)) * (1 + .15f * Pulse(T)), wdt = 34 + 18 * mid;
                    using var sp = new SKPath(); sp.MoveTo(fx - wdt, baseY + 10); sp.QuadTo(fx - wdt * .25f, baseY - hgt * .55f, fx, baseY - hgt); sp.QuadTo(fx + wdt * .25f, baseY - hgt * .55f, fx + wdt, baseY + 10); sp.Close();
                    using (var spp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(fx - wdt, 0), new SKPoint(fx + wdt, 0), new[] { new SKColor(10, 10, 14), new SKColor(70, 74, 90), new SKColor(8, 8, 10) }, new[] { 0, .42f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(sp, spp);
                    using (var hl = new SKPaint { IsAntialias = true, StrokeWidth = 2.5f, Style = SKPaintStyle.Stroke, Color = col.WithAlpha(170) }) c.DrawLine(fx - wdt * .2f, baseY - hgt * .25f, fx - 2, baseY - hgt * .9f, hl);
                }
                Blob(c, r.MidX, r.Bottom - 120, 220, col, .35f);
                c.Restore(); GlassFront(c, r, 40);
                break;
            }
            case 1: // coolant loop: reservoir, pump, radiator
            {
                var res = new SKRect(r.Left + 10, r.Top + 40, r.Left + 150, r.Top + 520); var rad = new SKRect(r.Left + 210, r.Top + 40, r.Right - 10, r.Top + 520);
                float pumpX = r.MidX, pumpY = r.Bottom - 120;
                using var loop = new SKPath(); loop.MoveTo(res.MidX, res.Bottom); loop.LineTo(res.MidX, pumpY); loop.LineTo(pumpX - 70, pumpY); loop.MoveTo(pumpX + 70, pumpY); loop.LineTo(rad.MidX, pumpY); loop.LineTo(rad.MidX, rad.Bottom); loop.MoveTo(rad.MidX, rad.Top); loop.LineTo(rad.MidX, r.Top); loop.LineTo(res.MidX, r.Top); loop.LineTo(res.MidX, res.Top);
                using (var tube = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 26, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 40) }) c.DrawPath(loop, tube);
                using (var flow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 14, StrokeCap = SKStrokeCap.Round, Color = col, PathEffect = SKPathEffect.CreateDash(new[] { 22f, 18f }, -T * (60 + 260 * L)) }) c.DrawPath(loop, flow);
                GlassBack(c, res, 24);
                float lvl = res.Top + 60;
                using (var liq = new SKPaint { IsAntialias = true, Color = col.WithAlpha(190) }) c.DrawRoundRect(new SKRect(res.Left + 6, lvl + 8 * MathF.Sin(T * 3), res.Right - 6, res.Bottom - 6), 18, 18, liq);
                for (int b = 0; b < 8; b++) { float bp = (T * (.4f + L) + b * .13f) % 1; using var bb = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = SKColors.White.WithAlpha(150) }; c.DrawCircle(res.Left + 25 + (b * 37) % 90, res.Bottom - 20 - bp * (res.Height - 90), 4 + b % 3, bb); }
                GlassFront(c, res, 24);
                using (var rp = new SKPaint { IsAntialias = true, Color = new SKColor(0x22, 0x26, 0x2E) }) c.DrawRoundRect(rad, 14, 14, rp);
                using (var fin = new SKPaint { IsAntialias = true, StrokeWidth = 3, Color = new SKColor(0x55, 0x5C, 0x68) }) for (int f = 0; f < 26; f++) c.DrawLine(rad.Left + 10, rad.Top + 14 + f * 18, rad.Right - 10, rad.Top + 14 + f * 18, fin);
                using (var rg = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(60 + 80 * L)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 18) }) c.DrawRoundRect(rad, 14, 14, rg);
                using (var pb = new SKPaint { IsAntialias = true, Color = new SKColor(0x2A, 0x2E, 0x36) }) c.DrawCircle(pumpX, pumpY, 72, pb);
                using (var pr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = col }) c.DrawCircle(pumpX, pumpY, 64, pr);
                c.Save(); c.RotateDegrees(T * (200 + 1200 * L), pumpX, pumpY);
                using (var imp = new SKPaint { IsAntialias = true, StrokeWidth = 8, StrokeCap = SKStrokeCap.Round, Color = new SKColor(0xC0, 0xC8, 0xD4) }) for (int bl = 0; bl < 6; bl++) { c.RotateDegrees(60, pumpX, pumpY); c.DrawLine(pumpX, pumpY - 12, pumpX + 14, pumpY - 50, imp); }
                c.Restore();
                break;
            }
            case 2: // liquid metal metaballs
            {
                GlassBack(c, r, 40);
                c.Save(); c.ClipRoundRect(new SKRoundRect(r, 40), antialias: true);
                c.SaveLayer();
                c.SaveLayer(new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix(new float[] { 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 28, -13 }) });
                using (var bp = new SKPaint { IsAntialias = true, Color = SKColors.White, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 22) })
                {
                    c.DrawRect(r.Left, r.Bottom - 120 - 240 * L, r.Width, 400, bp);
                    for (int i = 0; i < 7; i++) { float ph = T * (.5f + .25f * i) * (.6f + L); c.DrawCircle(r.MidX + 120 * MathF.Sin(ph + i * 2.1f), r.Bottom - 200 - 240 * L - 120 * (.5f + .5f * MathF.Sin(ph * 1.3f + i)), 34 + 10 * (i % 3), bp); }
                }
                c.Restore();
                using (var chrome = new SKPaint { BlendMode = SKBlendMode.SrcIn, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top + 40 * MathF.Sin(T)), new SKPoint(r.Left + 70, r.Top + 150 + 40 * MathF.Sin(T)), new[] { new SKColor(0xFA, 0xFC, 0xFF), new SKColor(0x8A, 0x92, 0xA0), new SKColor(0x22, 0x26, 0x2E), new SKColor(0xB8, 0xC0, 0xCC), new SKColor(0xFF, 0xFF, 0xFF) }, new[] { 0, .3f, .5f, .75f, 1 }, SKShaderTileMode.Mirror) }) c.DrawRect(r, chrome);
                using (var tint = new SKPaint { BlendMode = SKBlendMode.SrcATop, Color = col.WithAlpha(50) }) c.DrawRect(r, tint);
                c.Restore(); c.Restore(); GlassFront(c, r, 40);
                break;
            }
            case 3: // plasma glass
            {
                float cy = r.MidY, R = 190;
                using (var sph = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(r.MidX - 50, cy - 60), R * 1.3f, new[] { new SKColor(255, 255, 255, 40), new SKColor(40, 20, 80, 120), new SKColor(10, 6, 20, 220) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(r.MidX, cy, R, sph);
                int bolts = 2 + (int)(L * 9); var rng = new Random((int)(T * 12) * 13 + k * 101);
                for (int b = 0; b < bolts; b++)
                {
                    float ang = (float)(rng.NextDouble() * Math.PI * 2); using var bp2 = new SKPath(); bp2.MoveTo(r.MidX, cy); float px2 = r.MidX, py2 = cy;
                    for (int j = 1; j <= 8; j++) { float f = j / 8f; px2 = r.MidX + MathF.Cos(ang) * R * f * .95f + (float)(rng.NextDouble() - .5) * 26; py2 = cy + MathF.Sin(ang) * R * f * .95f + (float)(rng.NextDouble() - .5) * 26; bp2.LineTo(px2, py2); }
                    using (var gl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 9, Color = col.WithAlpha(120), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawPath(bp2, gl);
                    using (var core = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = SKColors.White.WithAlpha(230) }) c.DrawPath(bp2, core);
                    Blob(c, px2, py2, 30, col, .6f);
                }
                Blob(c, r.MidX, cy, 60, SKColors.White, .8f);
                using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(255, 255, 255, 110) }) c.DrawCircle(r.MidX, cy, R, rim);
                using (var bs = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, cy + R), new SKPoint(0, cy + R + 120), new[] { new SKColor(0x3A, 0x3F, 0x48), new SKColor(0x10, 0x12, 0x16) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(r.MidX - 110, cy + R - 10, r.MidX + 110, cy + R + 110), 18, 18, bs);
                break;
            }
            default: // hourglass
            {
                float cx2 = r.MidX, top = r.Top + 40, bot = r.Bottom - 40, mid = (top + bot) / 2, wdt = 170;
                using var hg = new SKPath(); hg.MoveTo(cx2 - wdt, top); hg.LineTo(cx2 + wdt, top); hg.CubicTo(cx2 + wdt, mid - 120, cx2 + 16, mid - 40, cx2 + 16, mid); hg.CubicTo(cx2 + 16, mid + 40, cx2 + wdt, mid + 120, cx2 + wdt, bot); hg.LineTo(cx2 - wdt, bot); hg.CubicTo(cx2 - wdt, mid + 120, cx2 - 16, mid + 40, cx2 - 16, mid); hg.CubicTo(cx2 - 16, mid - 40, cx2 - wdt, mid - 120, cx2 - wdt, top); hg.Close();
                using (var gb = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 20) }) c.DrawPath(hg, gb);
                c.Save(); c.ClipPath(hg, antialias: true);
                float topLvl = top + (mid - top) * L, botLvl = bot - (bot - mid) * (1 - L) * .95f;
                using (var lq = new SKPaint { IsAntialias = true, Color = col.WithAlpha(200) }) { c.DrawRect(cx2 - wdt, topLvl, wdt * 2, mid - topLvl, lq); c.DrawRect(cx2 - wdt, botLvl, wdt * 2, bot - botLvl, lq); }
                using (var st2 = new SKPaint { IsAntialias = true, StrokeWidth = 6, Color = col, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 6) }) c.DrawLine(cx2, mid - 10, cx2, botLvl, st2);
                for (int d = 0; d < 6; d++) { float dp = (T * 1.8f + d / 6f) % 1; using var dd = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(200) }; c.DrawCircle(cx2, mid + dp * (botLvl - mid), 4, dd); }
                c.Restore();
                using (var rim2 = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(255, 255, 255, 110) }) c.DrawPath(hg, rim2);
                using (var cap = new SKPaint { IsAntialias = true, Color = new SKColor(0xC8, 0x9A, 0x3C) }) { c.DrawRoundRect(new SKRect(cx2 - wdt - 20, top - 30, cx2 + wdt + 20, top), 8, 8, cap); c.DrawRoundRect(new SKRect(cx2 - wdt - 20, bot, cx2 + wdt + 20, bot + 30), 8, 8, cap); }
                break;
            }
        }
        c.Restore();
        Text(c, $"{Math.Round(tc)}°", cx, 560, 84, white, Fonts.Exo, a, 2, glow: true);
        Text(c, k == 0 ? "CPU" : "GPU", cx, 1480, 36, k == 0 ? new SKColor(0xFF, 0x9A, 0x4A) : new SKColor(0x5A, 0xA8, 0xFF), Fonts.Orbitron, a, 6);
        Text(c, $"load {Math.Round(L * 100)} %", cx, 1530, 30, soft, Fonts.Label, a);
    }
}
void IdeaEffect(SKCanvas c, int id, float T, float u, float a)
{
    // the real sidebar, large, with the effect drawn over it
    float s0 = 1.24f, sw = 380 * s0, sx = (W - sw) / 2, sy = 400; bool both = id == 8;
    var r = id == 6 ? With(22, 24, .1, .1) : id == 7 || both ? With(92, 90, .97, .96) : Live(T);
    var hz = new SKRect(sx, sy + 60 * s0, sx + sw, sy + 320 * s0);
    if (id == 7)
    {
        // heat haze: the top graphic is drawn through a turbulence displacement
        using var turb = SKShader.CreatePerlinNoiseTurbulence(.012f, .05f, 2, T * .7f);
        using var disp = SKImageFilter.CreateDisplacementMapEffect(SKColorChannel.R, SKColorChannel.G, 12, SKImageFilter.CreatePaint(new SKPaint { Shader = SKShader.CreateLocalMatrix(turb, SKMatrix.CreateTranslation(0, -T * 140)) }));
        Sidebar(c, new VitraSettings { Design = "glass-cylinders" }, r, T, sx, sy, s0, a);
        c.Save(); c.ClipRect(new SKRect(sx, sy, sx + sw, sy + 330 * s0)); c.SaveLayer(new SKPaint { ImageFilter = disp });
        Sidebar(c, new VitraSettings { Design = "glass-cylinders" }, r, T, sx, sy, s0, a); c.Restore(); c.Restore();
        using (var warm = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, sy - 120), new SKPoint(0, sy + 330 * s0), new[] { new SKColor(255, 120, 40, 0), new SKColor(255, 110, 40, (byte)(60 * a)), new SKColor(255, 110, 40, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(sx, sy - 120, sw, 330 * s0 + 120, warm);
        return;
    }
    Sidebar(c, new VitraSettings { Design = "glass-cylinders" }, r, T, sx, sy, s0, a);
    var glasses = new[] { new SKRect(sx + 35 * s0, sy + 95 * s0, sx + 165 * s0, sy + 300 * s0), new SKRect(sx + 215 * s0, sy + 95 * s0, sx + 345 * s0, sy + 300 * s0) };
    switch (id)
    {
        case 5: // shockwave: on every bar a bright band runs down the sidebar, everything it passes jumps
        {
            int bi = BeatAt(T); float since = bi >= 0 ? (T - beats[bi - bi % 4]) : 9, y = sy + since * 1400 * s0 * .55f;
            if (y < sy + 1080 * s0)
            {
                using (var band = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - 70), new SKPoint(0, y + 70), new[] { new SKColor(120, 200, 255, 0), new SKColor(160, 220, 255, (byte)(170 * a)), new SKColor(120, 200, 255, 0) }, null, SKShaderTileMode.Clamp), BlendMode = SKBlendMode.Screen }) c.DrawRect(sx, y - 70, sw, 140, band);
                for (int rr = 0; rr < 3; rr++) using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(150, 210, 255, (byte)(140 * a * (1 - rr / 3f))) }) c.DrawOval(new SKRect(sx - 30 - rr * 30, y - 16 - rr * 6, sx + sw + 30 + rr * 30, y + 16 + rr * 6), ring);
            }
            break;
        }
        case 6: // condensation: drops form and run down the cold glass
        {
            foreach (var g in glasses)
                for (int d = 0; d < 14; d++)
                {
                    float h0 = Hash01(d * 17 + (int)g.Left), speed = .05f + .25f * Hash01(d * 3 + 5), ph = (T * speed + h0) % 1;
                    float dx = g.Left + 12 + (g.Width - 24) * Hash01(d * 29 + 7), dy = g.Top + 20 + ph * (g.Height - 40), rad = 4 + 5 * Hash01(d * 11);
                    using (var trail = new SKPaint { IsAntialias = true, StrokeWidth = rad * .7f, StrokeCap = SKStrokeCap.Round, Color = new SKColor(200, 230, 255, (byte)(60 * a)) }) c.DrawLine(dx, dy - 60 * ph, dx, dy, trail);
                    using (var drop = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(dx - rad * .3f, dy - rad * .3f), rad * 1.4f, new[] { new SKColor(255, 255, 255, (byte)(230 * a)), new SKColor(160, 210, 255, (byte)(90 * a)) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(dx - rad, dy - rad * 1.25f, dx + rad, dy + rad), drop);
                }
            break;
        }
        case 8: // lightning between the two glasses
        {
            if ((int)(T * 10) % 3 != 0 || Pulse(T) > .4f)
            {
                var rng = new Random((int)(T * 20)); float x0 = glasses[0].MidX, x1 = glasses[1].MidX, y0 = glasses[0].Top + 40;
                using var lp = new SKPath(); lp.MoveTo(x0, y0);
                for (int j = 1; j < 12; j++) lp.LineTo(x0 + (x1 - x0) * j / 12f, y0 - 30 * MathF.Sin(j / 12f * MathF.PI) + (float)(rng.NextDouble() - .5) * 46);
                lp.LineTo(x1, y0);
                using (var gl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 16, Color = new SKColor(160, 120, 255, (byte)(150 * a)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 12) }) c.DrawPath(lp, gl);
                using (var core = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = SKColors.White.WithAlpha((byte)(240 * a)) }) c.DrawPath(lp, core);
                Blob(c, x0, y0, 60, new SKColor(170, 130, 255), .8f * a); Blob(c, x1, y0, 60, new SKColor(170, 130, 255), .8f * a);
            }
            break;
        }
    }
}
void IdeaIntro(SKCanvas c, float T, float u, float a)
{
    // on a monitor: the coin flashes, then the sidebar slides in with a light sweep
    float S = .52f; c.Save(); c.Translate(W / 2, 1060); c.Scale(S); c.Translate(-960, -540);
    Monitor(c, T);
    c.Save(); c.ClipRect(new SKRect(0, 0, 1920, 1080));
    float ph = u % 4.6f, coin = Clamp01(ph / .5f) * Clamp01((2.0f - ph) / .4f);
    if (coin > 0) { using (var dim = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(150 * coin)) }) c.DrawRect(0, 0, 1920, 1080, dim); Blob(c, 960, 520, 420, gold, .6f * coin); Logo(c, 960, 520, 300 * (0.8f + .2f * Back(Clamp01(ph / .6f))), coin); }
    float sl = 1 - Back(Clamp01((ph - 1.9f) / .7f));
    if (ph > 1.8f)
    {
        c.Save(); c.Translate(1540 + 380 * sl, 0); new Scene(c, Live(T), new VitraSettings { Design = "lux-liquid-orbs" }, T, logo).Draw(380, 1080, "21:47");
        float sw2 = Clamp01((ph - 2.6f) / .8f); if (sw2 > 0 && sw2 < 1) using (var sweep = new SKPaint { BlendMode = SKBlendMode.Screen, Shader = SKShader.CreateLinearGradient(new SKPoint(0, -200 + 1480 * sw2), new SKPoint(0, 1480 * sw2), new[] { new SKColor(255, 220, 150, 0), new SKColor(255, 230, 170, 150), new SKColor(255, 220, 150, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(0, 0, 380, 1080, sweep);
        c.Restore();
    }
    c.Restore(); c.Restore();
}
void IdeaScene(SKCanvas c, float t, float T)
{
    int bar = Math.Max(0, BeatAt(T) / 4); int id = Math.Clamp((bar - 6) / 4, 0, ideaList.Length - 1);
    float u = T - Bar(6 + id * 4), len = Bar(10 + id * 4) - Bar(6 + id * 4), a = Clamp01(u / .35f) * Clamp01((len - u) / .3f);
    Text(c, id < 5 ? "NEW DESIGN IDEAS" : id < 9 ? "NEW EFFECT IDEAS" : "ONE MORE IDEA", W / 2, 175, 30, soft, Fonts.Orbitron, a, 10);
    var it = ideaList[id]; string ti = $"{(id < 9 ? id + 1 : 11)} – {it.Title}";
    Slam(c, ti, W / 2, 275, ti.Length > 16 ? 60 : 70, gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    Text(c, it.Sub, W / 2, 345, 32, white, Fonts.Label, Clamp01((u - .2f) / .4f) * a);
    if (id < 5) IdeaDesign(c, id, T, u, a); else if (id < 9) IdeaEffect(c, id, T, u, a); else IdeaIntro(c, T, u, a);
    Text(c, "draft – nothing built in yet", W / 2, H - 110, 28, soft, Fonts.Exo, a, 3);
}
var idScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, (c, t, T) => Intro(c, t * introLen / tTitle, T), 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
    ("i-a", Bar(6), Bar(26), IdeaScene, .4f, blue), ("i-b", Bar(26), Bar(46), IdeaScene, .4f, violet),
    ("8-outro", tOutro, tEnd, (c, t, T) => Outro(c, t * outroLen / (tEnd - tOutro), T), 0, gold),
};
// ---------------------------------------------------------------- premium drafts (--premium): the five designs redrawn in full quality, five new effects
bool premium = args.Contains("--premium");
var premList = new (string Title, string Sub)[]
{
    ("FERROFLUID", "magnetic liquid in thick glass – spikes grow with the load"), ("COOLANT LOOP", "two reservoirs, a chrome pump between them"), ("LIQUID METAL", "chrome drops merge and split"),
    ("PLASMA GLASS", "lightning in a glass sphere on a gold base"), ("HOURGLASS", "gold frame, glowing liquid"),
    ("CAUSTICS", "the liquid throws moving light on the panel"), ("SPLASH", "a value jump splashes the liquid up"), ("DRIP & RIPPLE", "drops fall in, rings spread"),
    ("OVERLOAD CRACK", "at the alarm the glass cracks and glows – and heals"), ("AURORA RIM", "the glass edges glow in slow aurora colours"),
};
void FloorGlow(SKCanvas c, float cx, float y, float w, SKColor col, float k)
{
    using (var g = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(110 * k)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 14) }) c.DrawOval(new SKRect(cx - w * .62f, y - 10, cx + w * .62f, y + 14), g);
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(cx - w * .5f, y - 4, cx + w * .5f, y + 6), sh);
}
void ThickGlass(SKCanvas c, SKRect r, float rad, Action inside, SKColor tint)
{
    using (var back = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, 0), new SKPoint(r.Right, 0), new[] { new SKColor(255, 255, 255, 30), new SKColor(255, 255, 255, 6), new SKColor(255, 255, 255, 4), new SKColor(255, 255, 255, 22) }, new[] { 0, .3f, .7f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRoundRect(r, rad, rad, back);
    c.Save(); c.ClipRoundRect(new SKRoundRect(SKRect.Inflate(r, -5, -5), rad - 4), antialias: true); inside(); c.Restore();
    // the thickness: a dark inner edge, a bright outer edge
    using (var inner = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 7, Color = new SKColor(0, 0, 0, 90), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }) c.DrawRoundRect(SKRect.Inflate(r, -6, -6), rad - 5, rad - 5, inner);
    using (var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, r.Bottom), new[] { new SKColor(255, 255, 255, 200), new SKColor(255, 255, 255, 60), new SKColor(255, 255, 255, 150) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(r, rad, rad, edge);
    // highlights: a soft wide one and a sharp line on the left, a thin one on the right
    using (var soft2 = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left + r.Width * .08f, 0), new SKPoint(r.Left + r.Width * .3f, 0), new[] { new SKColor(255, 255, 255, 70), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(r.Left + r.Width * .08f, r.Top + 10, r.Left + r.Width * .3f, r.Bottom - 14), 8, 8, soft2);
    using (var line = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, r.Bottom), new[] { new SKColor(255, 255, 255, 230), new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 140) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(r.Left + r.Width * .13f, r.Top + 14, r.Left + r.Width * .13f + 3.5f, r.Bottom - 20), 2, 2, line);
    using (var right = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 70) }) c.DrawRoundRect(new SKRect(r.Right - r.Width * .1f, r.Top + 24, r.Right - r.Width * .1f + 2, r.Bottom - 30), 1, 1, right);
    // a tinted reflection at the very bottom: thick glass base
    using (var bs = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Bottom - 16), new SKPoint(0, r.Bottom), new[] { tint.WithAlpha(0), tint.WithAlpha(110) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(r.Left + 4, r.Bottom - 16, r.Right - 4, r.Bottom - 2), 6, 6, bs);
}
void Chrome(SKCanvas c, SKRect r, float rad, bool gold2 = false)
{
    var cols = gold2 ? new[] { new SKColor(0xFF, 0xE9, 0xA8), new SKColor(0xB8, 0x86, 0x2E), new SKColor(0x6A, 0x46, 0x10), new SKColor(0xE8, 0xC2, 0x6A), new SKColor(0x8A, 0x60, 0x1C) }
                     : new[] { new SKColor(0xF4, 0xF7, 0xFC), new SKColor(0x8C, 0x94, 0xA2), new SKColor(0x2A, 0x2E, 0x36), new SKColor(0xC8, 0xCE, 0xD8), new SKColor(0x5A, 0x60, 0x6C) };
    using (var m = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, 0), new SKPoint(r.Right, 0), cols, new[] { 0, .25f, .5f, .75f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRoundRect(r, rad, rad, m);
    using (var top = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 90) }) c.DrawRect(r.Left + rad, r.Top, r.Width - 2 * rad, 1.2f, top);
}
void Num(SKCanvas c, string v, float x, float y, float size)
{
    using (var sh = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = size, Color = SKColors.Black.WithAlpha(150), TextAlign = SKTextAlign.Center, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }) c.DrawText(v, x, y + 3, sh);
    using (var p2 = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = size, Color = SKColors.White, TextAlign = SKTextAlign.Center }) c.DrawText(v, x, y, p2);
    using (var u2 = new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = size * .3f, Color = new SKColor(255, 255, 255, 200), TextAlign = SKTextAlign.Center }) c.DrawText("°C", x, y + size * .42f, u2);
}
// ---- a more realistic kit: studio reflections, a glossy floor that mirrors the object, contact shadows
SKCanvas? RealCanvas = null;
var StudioEnv = new[] { new SKColor(0xFF, 0xFF, 0xFF), new SKColor(0xD8, 0xDE, 0xE8), new SKColor(0x7A, 0x82, 0x90), new SKColor(0x14, 0x16, 0x1A), new SKColor(0x05, 0x05, 0x07), new SKColor(0x3A, 0x30, 0x28), new SKColor(0x12, 0x10, 0x0E) };
var StudioPos = new[] { 0, .18f, .4f, .49f, .52f, .7f, 1 };
SKShader ChromeEnv(SKRect r, float tilt = 0) => SKShader.CreateLinearGradient(new SKPoint(r.MidX + tilt, r.Top), new SKPoint(r.MidX - tilt, r.Bottom), StudioEnv, StudioPos, SKShaderTileMode.Clamp);
void ChromeSphere(SKCanvas c, float x, float y, float R, SKColor tint)
{
    // env reflection squeezed into a sphere: horizon bends, a bright window top left, the coloured floor glow at the bottom
    c.Save(); using (var cp = new SKPath()) { cp.AddCircle(x, y, R); c.ClipPath(cp, antialias: true); }
    using (var env = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(x, y - R), new SKPoint(x, y + R), StudioEnv, new[] { 0, .2f, .42f, .5f, .54f, .75f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(x, y, R, env);
    using (var curve = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), R, new[] { new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 170) }, new[] { 0, .62f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(x, y, R, curve);
    using (var floor = new SKPaint { IsAntialias = true, Color = tint.WithAlpha(150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, R * .25f) }) c.DrawOval(new SKRect(x - R * .7f, y + R * .55f, x + R * .7f, y + R * 1.05f), floor);
    using (var win = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 235), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, R * .05f) }) c.DrawRoundRect(new SKRect(x - R * .62f, y - R * .72f, x - R * .18f, y - R * .38f), R * .08f, R * .08f, win);
    c.Restore();
    using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1, R * .04f), Shader = SKShader.CreateLinearGradient(new SKPoint(x, y - R), new SKPoint(x, y + R), new[] { new SKColor(255, 255, 255, 120), new SKColor(255, 255, 255, 10), tint.WithAlpha(160) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(x, y, R, rim);
    using (var spec = new SKPaint { IsAntialias = true, Color = SKColors.White }) c.DrawCircle(x - R * .42f, y - R * .5f, Math.Max(1.2f, R * .07f), spec);
}
void Studio(SKCanvas c, float cx, SKColor col, Action obj)
{
    float fy = 266;
    // glossy black floor disc
    using (var fl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, fy + 6), 80, new[] { new SKColor(0x2A, 0x2C, 0x34), new SKColor(0x0A, 0x0B, 0x0E), new SKColor(0x0A, 0x0B, 0x0E, 0) }, new[] { 0, .7f, 1 }, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(cx - 80, fy - 10, cx + 80, fy + 26), fl);
    using var rec = new SKPictureRecorder(); var rc = rec.BeginRecording(new SKRect(cx - 90, 60, cx + 90, fy + 4)); var keep = c;
    // draw the object once into a picture, then use it twice: the mirror image on the floor and the object
    RealCanvas = rc; obj(); RealCanvas = null; using var pic = rec.EndRecording();
    c.Save(); c.ClipRect(new SKRect(cx - 90, fy, cx + 90, fy + 60));
    c.SaveLayer(new SKPaint { ImageFilter = SKImageFilter.CreateBlur(1.5f, 1.5f), Color = SKColors.White.WithAlpha(90) });
    c.Translate(0, 2 * fy); c.Scale(1, -1); c.DrawPicture(pic); c.Restore();
    using (var fade = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, fy), new SKPoint(0, fy + 50), new[] { new SKColor(12, 13, 17, 0), new SKColor(12, 13, 17, 255) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(cx - 90, fy, 180, 60, fade);
    c.Restore();
    using (var ao = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }) c.DrawOval(new SKRect(cx - 44, fy - 4, cx + 44, fy + 5), ao);
    c.DrawPicture(pic);
    using (var line = new SKPaint { IsAntialias = true, Color = col.WithAlpha(70), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10) }) c.DrawOval(new SKRect(cx - 60, fy - 4, cx + 60, fy + 8), line);
}
// isometric hardware: a box seen from above-front, top diamond plus the two visible sides
void IsoBox(SKCanvas c, float cx, float cy, float w, float dd, float h, SKColor top, SKColor left, SKColor right)
{
    float hw = w / 2, hd = dd / 2;
    var T0 = new SKPoint(cx, cy - hd); var R0 = new SKPoint(cx + hw, cy); var B0 = new SKPoint(cx, cy + hd); var L0 = new SKPoint(cx - hw, cy);
    using (var lp = new SKPath()) { lp.MoveTo(L0); lp.LineTo(B0); lp.LineTo(B0.X, B0.Y + h); lp.LineTo(L0.X, L0.Y + h); lp.Close(); using var p = new SKPaint { IsAntialias = true, Color = left }; c.DrawPath(lp, p); }
    using (var rp = new SKPath()) { rp.MoveTo(B0); rp.LineTo(R0); rp.LineTo(R0.X, R0.Y + h); rp.LineTo(B0.X, B0.Y + h); rp.Close(); using var p = new SKPaint { IsAntialias = true, Color = right }; c.DrawPath(rp, p); }
    using (var tp = new SKPath()) { tp.MoveTo(T0); tp.LineTo(R0); tp.LineTo(B0); tp.LineTo(L0); tp.Close(); using var p = new SKPaint { IsAntialias = true, Color = top }; c.DrawPath(tp, p); using var e = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = new SKColor(255, 255, 255, 60) }; c.DrawPath(tp, e); }
}
SKPoint Iso(float cx, float cy, float u, float v) => new SKPoint(cx + (u - v) * .5f, cy + (u + v) * .25f);
void Pcb(SKCanvas c, float cx, float cy, float w)
{
    IsoBox(c, cx, cy, w, w / 2, 6, new SKColor(0x1E, 0x4A, 0x2C), new SKColor(0x0E, 0x24, 0x16), new SKColor(0x14, 0x30, 0x1C));
    using var tr = new SKPaint { IsAntialias = true, StrokeWidth = .8f, Color = new SKColor(0xC8, 0xA8, 0x50, 90) };
    for (int q = 0; q < 8; q++) { var a = Iso(cx, cy - w / 4, -w / 2 + 8 + q * w / 9, 6); var b = Iso(cx, cy - w / 4, -w / 2 + 8 + q * w / 9, w / 2 - 6); c.DrawLine(a, b, tr); }
    using var gp = new SKPaint { IsAntialias = true, Color = new SKColor(0xE8, 0xC2, 0x6A) };
    for (int q = 0; q < 10; q++) c.DrawCircle(Iso(cx, cy - w / 4, -w / 2 + 6 + q * (w - 12) / 9f, -w / 2 + 6 + w / 2), .9f, gp);
}
void Die(SKCanvas c, float cx, float cy, float w, float L, SKColor col, float T)
{
    IsoBox(c, cx, cy, w, w / 2, 5, new SKColor(0x18, 0x1A, 0x22), new SKColor(0x0A, 0x0B, 0x10), new SKColor(0x10, 0x11, 0x16));
    int n = 4; float cell = w / n;
    for (int a = 0; a < n; a++) for (int b = 0; b < n; b++)
    {
        float lit = Hash01(a * 7 + b * 3 + (int)(T * 3)) < L ? 1 : .15f; var cc = Palette.Mix(col, SKColors.White, .3 * lit);
        var p0 = Iso(cx, cy - w / 4, a * cell + 2 - w / 2 + w / 2, b * cell + 2); var p1 = Iso(cx, cy - w / 4, (a + 1) * cell - 2, b * cell + 2); var p2 = Iso(cx, cy - w / 4, (a + 1) * cell - 2, (b + 1) * cell - 2); var p3 = Iso(cx, cy - w / 4, a * cell + 2, (b + 1) * cell - 2);
        using var tp = new SKPath(); tp.MoveTo(p0); tp.LineTo(p1); tp.LineTo(p2); tp.LineTo(p3); tp.Close();
        using var fp = new SKPaint { IsAntialias = true, Color = cc.WithAlpha((byte)(60 + 190 * lit)), MaskFilter = lit > .5f ? SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2) : null }; c.DrawPath(tp, fp);
    }
}
void ChipObj(SKCanvas c0, int id, float cx, float T, float L, float tc, SKColor col)
{
    var c = RealCanvas ?? c0;
    switch (id)
    {
        case 40: // GPU die with HBM memory stacks
        {
            Pcb(c, cx, 236, 128); Die(c, cx, 214, 56, L, col, T);
            for (int h = 0; h < 4; h++) { float hx = cx + (h < 2 ? -46 : 46), hy = 214 + (h % 2 == 0 ? -8 : 8); for (int lay = 0; lay < 4; lay++) IsoBox(c, hx, hy - lay * 4, 18, 10, 4, new SKColor(0x3A, 0x3E, 0x48), new SKColor(0x1A, 0x1C, 0x22), new SKColor(0x26, 0x28, 0x30)); Blob(c, hx, hy - 14, 8, col, .2f + .5f * L); }
            Blob(c, cx, 206, 40, col, .3f + .5f * L);
            break;
        }
        case 41: // heatspreader: the metal lid lifts with the load, light spills out of the gap
        {
            Pcb(c, cx, 240, 120); Die(c, cx, 222, 60, L, col, T);
            float lift = 6 + 34 * L + 2 * MathF.Sin(T * 2);
            using (var spill = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(90 + 120 * L)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawOval(new SKRect(cx - 44, 210 - lift * .5f, cx + 44, 232), spill);
            IsoBox(c, cx, 214 - lift, 74, 37, 6, new SKColor(0xC8, 0xCE, 0xD8), new SKColor(0x6A, 0x70, 0x7C), new SKColor(0x90, 0x96, 0xA2));
            using (var brush = new SKPaint { IsAntialias = true, StrokeWidth = .6f, Color = new SKColor(255, 255, 255, 60) }) for (int q = -4; q <= 4; q++) c.DrawLine(cx - 30 + q * 4, 214 - lift - 8 + q * 2, cx + 6 + q * 4, 214 - lift + 10 + q * 2, brush);
            using (var lg = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 9, Color = new SKColor(40, 44, 52), TextAlign = SKTextAlign.Center }) c.DrawText("NemeSIS", cx, 214 - lift + 3, lg);
            break;
        }
        case 42: // wafer: an iridescent silicon disc, the dies light up with the load
        {
            float wy = 214;
            using (var edge = new SKPaint { IsAntialias = true, Color = new SKColor(0x40, 0x44, 0x50) }) c.DrawOval(new SKRect(cx - 62, wy - 26, cx + 62, wy + 34), edge);
            using (var disc = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(cx, wy), new[] { new SKColor(120, 160, 255), new SKColor(200, 120, 255), new SKColor(120, 230, 200), new SKColor(255, 200, 120), new SKColor(120, 160, 255) }, null, SKMatrix.CreateRotationDegrees(T * 12, cx, wy)) }) c.DrawOval(new SKRect(cx - 62, wy - 30, cx + 62, wy + 30), disc);
            using (var dark = new SKPaint { IsAntialias = true, Color = new SKColor(10, 12, 20, 150) }) c.DrawOval(new SKRect(cx - 62, wy - 30, cx + 62, wy + 30), dark);
            c.Save(); using (var cp = new SKPath()) { cp.AddOval(new SKRect(cx - 60, wy - 28, cx + 60, wy + 28)); c.ClipPath(cp, antialias: true); }
            for (int a = -6; a <= 6; a++) for (int b = -3; b <= 3; b++)
            {
                float x = cx + a * 9.5f, y = wy + b * 8 + a * 0f; bool lit = Hash01((a + 9) * 31 + (b + 9) * 7 + (int)(T * 2)) < L;
                using var dp = new SKPaint { IsAntialias = true, Color = lit ? Palette.Mix(col, SKColors.White, .3).WithAlpha(230) : new SKColor(255, 255, 255, 30) };
                c.DrawRect(x - 4, y - 3.2f, 8, 6.4f, dp);
            }
            c.Restore();
            using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = new SKColor(255, 255, 255, 120) }) { using var ap = new SKPath(); ap.AddArc(new SKRect(cx - 60, wy - 28, cx + 60, wy + 28), 200, 70); c.DrawPath(ap, hl); }
            break;
        }
        case 43: // chip with a cooler: heatpipes up into a fin stack, the fan turns with the load
        {
            Pcb(c, cx, 248, 120); IsoBox(c, cx, 232, 54, 27, 6, new SKColor(0xB8, 0xBE, 0xC8), new SKColor(0x5A, 0x60, 0x6C), new SKColor(0x80, 0x86, 0x92));
            using (var hp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, StrokeCap = SKStrokeCap.Round, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 30, 0), new SKPoint(cx + 30, 0), new[] { new SKColor(0x8A, 0x46, 0x1C), new SKColor(0xF0, 0xA0, 0x60), new SKColor(0x8A, 0x46, 0x1C) }, null, SKShaderTileMode.Mirror) })
                for (int q = 0; q < 3; q++) { using var pp = new SKPath(); pp.MoveTo(cx - 16 + q * 16, 228); pp.LineTo(cx - 16 + q * 16, 150); c.DrawPath(pp, hp); }
            for (int f = 0; f < 18; f++) IsoBox(c, cx, 150 + f * 4.2f, 84, 42, 1.4f, new SKColor(0xD0, 0xD6, 0xE0, 230), new SKColor(0x70, 0x76, 0x82), new SKColor(0x9A, 0xA0, 0xAC));
            float fx = cx + 30, fy = 186;
            using (var fr = new SKPaint { IsAntialias = true, Color = new SKColor(0x16, 0x18, 0x1E) }) c.DrawOval(new SKRect(fx - 12, fy - 34, fx + 12, fy + 34), fr);
            c.Save(); c.Translate(fx, fy); c.Scale(.32f, 1); c.RotateDegrees(T * (200 + 1400 * L));
            using (var bl = new SKPaint { IsAntialias = true, Color = new SKColor(0x40, 0x44, 0x4E) }) for (int b = 0; b < 7; b++) { c.RotateDegrees(360 / 7f); c.DrawOval(new SKRect(-6, -30, 6, -6), bl); }
            c.Restore();
            using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = col.WithAlpha(200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2) }) c.DrawOval(new SKRect(fx - 12, fy - 34, fx + 12, fy + 34), ring);
            break;
        }
        case 44: // die shot: the real chip seen from above, cores light up with the load
        {
            c.Save(); c.Translate(cx, 186); c.RotateDegrees(-8 + 3 * MathF.Sin(T * .6f)); c.Scale(1, .78f);
            var sq = new SKRect(-56, -56, 56, 56);
            using (var bg = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(-56, -56), new SKPoint(56, 56), new[] { new SKColor(0x2A, 0x24, 0x3A), new SKColor(0x10, 0x12, 0x1E), new SKColor(0x22, 0x30, 0x3A) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(sq, bg);
            using (var cache = new SKPaint { IsAntialias = true, Color = new SKColor(0xC8, 0x9A, 0x3C, 120) }) c.DrawRect(-46, -8, 92, 16, cache);
            using (var grid = new SKPaint { IsAntialias = true, StrokeWidth = .5f, Color = new SKColor(255, 220, 160, 80) }) for (int q = -44; q <= 44; q += 4) c.DrawLine(q, -8, q, 8, grid);
            for (int core = 0; core < 8; core++)
            {
                int row = core / 4, colI = core % 4; var r2 = new SKRect(-46 + colI * 23.5f, row == 0 ? -48 : 12, -46 + colI * 23.5f + 20, row == 0 ? -12 : 48);
                bool lit = Hash01(core * 13 + (int)(T * 2.5f)) < L;
                using var cp = new SKPaint { IsAntialias = true, Color = lit ? Palette.Mix(col, SKColors.White, .25).WithAlpha(220) : new SKColor(0x30, 0x38, 0x4A) }; c.DrawRect(r2, cp);
                using var cl2 = new SKPaint { IsAntialias = true, StrokeWidth = .5f, Color = new SKColor(0, 0, 0, 90) }; for (float y = r2.Top + 3; y < r2.Bottom; y += 4) c.DrawLine(r2.Left + 2, y, r2.Right - 2, y, cl2);
                if (lit) Blob(c, r2.MidX, r2.MidY, 22, col, .4f);
            }
            using (var fr2 = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Shader = ChromeEnv(sq) }) c.DrawRect(sq, fr2);
            c.Restore();
            break;
        }
        default: // liquid chip: a glass water block on the chip, coolant flowing through
        {
            Pcb(c, cx, 248, 120); Die(c, cx, 232, 52, L, col, T);
            float by = 204;
            IsoBox(c, cx, by, 78, 39, 22, new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 22), new SKColor(255, 255, 255, 30));
            using (var lq = new SKPaint { IsAntialias = true, Color = col.WithAlpha(150) }) { using var lp = new SKPath(); var a = Iso(cx, by - 19.5f, 4, 4); lp.MoveTo(a); lp.LineTo(Iso(cx, by - 19.5f, 74, 4)); lp.LineTo(Iso(cx, by - 19.5f, 74, 35)); lp.LineTo(Iso(cx, by - 19.5f, 4, 35)); lp.Close(); c.Save(); c.Translate(0, 8); c.DrawPath(lp, lq); c.Restore(); }
            using (var flow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, StrokeCap = SKStrokeCap.Round, Color = Palette.Mix(col, SKColors.White, .5).WithAlpha(220), PathEffect = SKPathEffect.CreateDash(new[] { 6f, 5f }, -T * (20 + 80 * L)) })
                for (int q = 0; q < 4; q++) c.DrawLine(Iso(cx, by - 11, 10, 8 + q * 7), Iso(cx, by - 11, 70, 8 + q * 7), flow);
            for (int ft = 0; ft < 2; ft++) { var fp = Iso(cx, by - 19.5f, 20 + ft * 38, 18); using (var ch = new SKPaint { IsAntialias = true, Shader = ChromeEnv(new SKRect(fp.X - 6, fp.Y - 22, fp.X + 6, fp.Y)) }) c.DrawRect(fp.X - 5, fp.Y - 22, 10, 18, ch); using (var tube = new SKPaint { IsAntialias = true, StrokeWidth = 7, StrokeCap = SKStrokeCap.Round, Color = col.WithAlpha(170) }) c.DrawLine(fp.X, fp.Y - 22, fp.X + (ft == 0 ? -14 : 14), 96, tube); }
            Blob(c, cx, by, 46, col, .3f + .4f * L);
            break;
        }
    }
}
void RealObj(SKCanvas c0, int id, float cx, float T, float L, float tc, SKColor col)
{
    var c = RealCanvas ?? c0; float fy = 266;
    switch (id)
    {
        case 30: // mercury pendulum: a chrome sphere swings over a glass dish, the swing grows with the load
        {
            var dish = new SKRect(cx - 50, fy - 28, cx + 50, fy);
            using (var lq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, dish.Top + 8), new SKPoint(0, dish.Bottom), new[] { Palette.Mix(col, SKColors.White, .35).WithAlpha(230), col.WithAlpha(200) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(dish.Left + 6, dish.Top + 6, dish.Right - 6, dish.Top + 18), lq);
            using (var dg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(255, 255, 255, 150) }) { c.DrawOval(new SKRect(dish.Left, dish.Top, dish.Right, dish.Top + 22), dg); using var bowl = new SKPath(); bowl.AddArc(new SKRect(dish.Left, dish.Top - 6, dish.Right, dish.Bottom + 2), 0, 180); c.DrawPath(bowl, dg); }
            using (var post = new SKPaint { IsAntialias = true, Shader = ChromeEnv(new SKRect(cx + 50, 90, cx + 58, fy)) }) { c.DrawRect(cx + 52, 92, 6, fy - 92, post); c.DrawRect(cx - 4, 88, 62, 6, post); }
            float sw = (8 + 26 * L) * MathF.Sin(T * 2.4f) * MathF.PI / 180, px = cx, py = 94, len = 120, bx = px + MathF.Sin(sw) * len, by = py + MathF.Cos(sw) * len;
            using (var wire = new SKPaint { IsAntialias = true, StrokeWidth = 1.2f, Color = new SKColor(200, 205, 215) }) c.DrawLine(px, py, bx, by - 16, wire);
            ChromeSphere(c, bx, by, 17, col);
            for (int r2 = 0; r2 < 3; r2++) { float ph = (T * .9f + r2 / 3f) % 1; using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColors.White.WithAlpha((byte)(140 * (1 - ph))) }; c.DrawOval(new SKRect(bx - 8 - 30 * ph, dish.Top + 10 - 2 * ph, bx + 8 + 30 * ph, dish.Top + 14 + 2 * ph), rp); }
            break;
        }
        case 31: // armillary sphere: chrome and glass rings round a glowing liquid core
        {
            float y = 172;
            Blob(c, cx, y, 30, col, .6f);
            using (var core = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 5, y - 6), 18, new[] { SKColors.White, Palette.Mix(col, SKColors.White, .3), col.WithAlpha(230) }, new[] { 0, .3f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, 15, core);
            for (int ring = 0; ring < 4; ring++)
            {
                float ang = T * (.4f + .25f * ring) * (1 + L) + ring, R = 44 + ring * 6, sx = Math.Max(.06f, MathF.Abs(MathF.Cos(ang)));
                c.Save(); c.RotateDegrees(ring * 45 + 15, cx, y);
                var rr = new SKRect(cx - R * sx, y - R, cx + R * sx, y + R);
                using (var shadow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5, Color = SKColors.Black.WithAlpha(110) }) c.DrawOval(new SKRect(rr.Left + 1, rr.Top + 2, rr.Right + 1, rr.Bottom + 2), shadow);
                using (var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Shader = ChromeEnv(rr, 20) }) c.DrawOval(rr, rp);
                using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 170) }) { using var ap = new SKPath(); ap.AddArc(rr, 200, 60); c.DrawPath(ap, hl); }
                c.Restore();
            }
            using (var stand = new SKPaint { IsAntialias = true, Shader = ChromeEnv(new SKRect(cx - 4, y + 60, cx + 4, fy)) }) c.DrawRect(cx - 3, y + 62, 6, fy - y - 64, stand);
            using (var foot = new SKPaint { IsAntialias = true, Shader = ChromeEnv(new SKRect(cx - 34, fy - 14, cx + 34, fy)) }) c.DrawOval(new SKRect(cx - 34, fy - 12, cx + 34, fy), foot);
            break;
        }
        case 32: // liquid cube: a thick glass cube with chrome edges, the liquid tilts and settles
        {
            var front = new SKRect(cx - 44, 132, cx + 36, 254); float d = 18;
            using var back = new SKPath(); back.AddRect(new SKRect(front.Left + d, front.Top - d * .7f, front.Right + d, front.Bottom - d * .7f));
            using (var bg = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 14) }) c.DrawPath(back, bg);
            float lvl = front.Bottom - (front.Height - 16) * Math.Clamp((tc - 20) / 80, .12f, 1), tilt = 7 * MathF.Sin(T * 1.6f) * (.3f + L);
            using var liq = new SKPath(); liq.MoveTo(front.Left + 3, lvl + tilt); liq.LineTo(front.Left + 3 + d, lvl + tilt - d * .7f); liq.LineTo(front.Right - 3 + d, lvl - tilt - d * .7f); liq.LineTo(front.Right - 3 + d, front.Bottom - d * .7f - 3); liq.LineTo(front.Right - 3, front.Bottom - 3); liq.LineTo(front.Left + 3, front.Bottom - 3); liq.Close();
            using (var lq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lvl), new SKPoint(0, front.Bottom), new[] { col.WithAlpha(200), Palette.Mix(col, SKColors.Black, .4).WithAlpha(220) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(liq, lq);
            using (var surf = new SKPaint { IsAntialias = true, Color = Palette.Mix(col, SKColors.White, .45).WithAlpha(230) }) { using var sp = new SKPath(); sp.MoveTo(front.Left + 3, lvl + tilt); sp.LineTo(front.Left + 3 + d, lvl + tilt - d * .7f); sp.LineTo(front.Right - 3 + d, lvl - tilt - d * .7f); sp.LineTo(front.Right - 3, lvl - tilt); sp.Close(); c.DrawPath(sp, surf); }
            for (int b = 0; b < 8; b++) { float bp = (T * .45f + b * .125f) % 1; using var bb = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColors.White.WithAlpha(150) }; float by = front.Bottom - 8 - bp * (front.Bottom - lvl - 6); c.DrawCircle(front.Left + 12 + (b * 23) % 70, by, 1.4f + b % 3 * .6f, bb); }
            using (var gl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(front.Left, 0), new SKPoint(front.Right, 0), new[] { new SKColor(255, 255, 255, 50), new SKColor(255, 255, 255, 8), new SKColor(255, 255, 255, 30) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(front, gl);
            void Edge(float x0, float y0, float x1, float y1) { using var ep = new SKPaint { IsAntialias = true, StrokeWidth = 3, StrokeCap = SKStrokeCap.Round, Shader = ChromeEnv(new SKRect(Math.Min(x0, x1) - 2, Math.Min(y0, y1), Math.Max(x0, x1) + 2, Math.Max(y0, y1) + 1), 6) }; c.DrawLine(x0, y0, x1, y1, ep); }
            Edge(front.Left, front.Top, front.Right, front.Top); Edge(front.Left, front.Bottom, front.Right, front.Bottom); Edge(front.Left, front.Top, front.Left, front.Bottom); Edge(front.Right, front.Top, front.Right, front.Bottom);
            Edge(front.Left, front.Top, front.Left + d, front.Top - d * .7f); Edge(front.Right, front.Top, front.Right + d, front.Top - d * .7f); Edge(front.Left + d, front.Top - d * .7f, front.Right + d, front.Top - d * .7f); Edge(front.Right + d, front.Top - d * .7f, front.Right + d, front.Bottom - d * .7f); Edge(front.Right, front.Bottom, front.Right + d, front.Bottom - d * .7f);
            using (var hl = new SKPaint { IsAntialias = true, StrokeWidth = 3, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 130) }) c.DrawLine(front.Left + 10, front.Top + 10, front.Left + 10, front.Bottom - 18, hl);
            break;
        }
        case 33: // brass boiler: a riveted brass tank with a glass sight tube and a pressure gauge
        {
            var tank = new SKRect(cx - 40, 120, cx + 30, 256);
            using (var body = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(tank.Left, 0), new SKPoint(tank.Right, 0), new[] { new SKColor(0x4A, 0x30, 0x0E), new SKColor(0xE8, 0xC2, 0x6A), new SKColor(0xFF, 0xEC, 0xB0), new SKColor(0xA8, 0x76, 0x2A), new SKColor(0x3A, 0x24, 0x0A) }, new[] { 0, .3f, .42f, .7f, 1 }, SKShaderTileMode.Clamp) }) { c.DrawRoundRect(tank, 30, 16, body); }
            using (var band = new SKPaint { IsAntialias = true, Color = new SKColor(0x2A, 0x1A, 0x06, 120) }) { c.DrawRect(tank.Left, 150, tank.Width, 3, band); c.DrawRect(tank.Left, 226, tank.Width, 3, band); }
            using (var rv = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xE4, 0xA0) }) for (int q = 0; q < 6; q++) { c.DrawCircle(tank.Left + 8 + q * 11, 146, 1.6f, rv); c.DrawCircle(tank.Left + 8 + q * 11, 233, 1.6f, rv); }
            var tube = new SKRect(cx + 38, 130, cx + 50, 250);
            using (var tb = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 30) }) c.DrawRoundRect(tube, 6, 6, tb);
            float lvl = tube.Bottom - (tube.Height - 8) * Math.Clamp((tc - 20) / 80, .1f, 1) + 2 * MathF.Sin(T * 3);
            using (var lq = new SKPaint { IsAntialias = true, Color = col.WithAlpha(230) }) c.DrawRoundRect(new SKRect(tube.Left + 2, lvl, tube.Right - 2, tube.Bottom - 2), 4, 4, lq);
            using (var te = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(255, 255, 255, 170) }) c.DrawRoundRect(tube, 6, 6, te);
            using (var fit = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, 10), new[] { new SKColor(0xFF, 0xE9, 0xA8), new SKColor(0x8A, 0x60, 0x1C) }, null, SKShaderTileMode.Mirror) }) { c.DrawRect(cx + 28, 132, 14, 6, fit); c.DrawRect(cx + 28, 242, 14, 6, fit); }
            float gx = cx - 5, gy = 190, gr = 19;
            using (var gb = new SKPaint { IsAntialias = true, Color = new SKColor(0xF2, 0xEC, 0xDC) }) c.DrawCircle(gx, gy, gr, gb);
            using (var gt = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = new SKColor(0x30, 0x26, 0x18) }) for (int q = 0; q <= 10; q++) { float a = (-225 + 27 * q) * MathF.PI / 180; c.DrawLine(gx + MathF.Cos(a) * (gr - 5), gy + MathF.Sin(a) * (gr - 5), gx + MathF.Cos(a) * (gr - 2), gy + MathF.Sin(a) * (gr - 2), gt); }
            float na = (-225 + 270 * L + 3 * MathF.Sin(T * 9)) * MathF.PI / 180;
            using (var nd = new SKPaint { IsAntialias = true, StrokeWidth = 1.8f, StrokeCap = SKStrokeCap.Round, Color = new SKColor(0xC0, 0x20, 0x18) }) c.DrawLine(gx, gy, gx + MathF.Cos(na) * (gr - 5), gy + MathF.Sin(na) * (gr - 5), nd);
            using (var bez = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Shader = SKShader.CreateSweepGradient(new SKPoint(gx, gy), new[] { new SKColor(0xFF, 0xE9, 0xA8), new SKColor(0x6A, 0x46, 0x10), new SKColor(0xFF, 0xE9, 0xA8) }, null) }) c.DrawCircle(gx, gy, gr, bez);
            using (var gl = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 60) }) c.DrawOval(new SKRect(gx - 13, gy - 15, gx + 5, gy - 5), gl);
            for (int st = 0; st < 3; st++) { float ph = (T * .5f + st / 3f) % 1; using var sp = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(60 * (1 - ph) * Clamp01((tc - 60) / 30))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }; c.DrawCircle(cx - 5 + 6 * MathF.Sin(ph * 5 + st), 112 - ph * 40, 6 + 10 * ph, sp); }
            break;
        }
        case 34: // glass drop: a huge drop of glass filled with liquid
        {
            float y = 196; using var drop = new SKPath(); drop.MoveTo(cx, 100); drop.CubicTo(cx + 18, 140, cx + 52, 170, cx + 52, 206); drop.CubicTo(cx + 52, 240, cx + 26, 258, cx, 258); drop.CubicTo(cx - 26, 258, cx - 52, 240, cx - 52, 206); drop.CubicTo(cx - 52, 170, cx - 18, 140, cx, 100); drop.Close();
            using (var gb = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 14, y - 10), 70, new[] { new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 8), new SKColor(255, 255, 255, 40) }, new[] { 0, .7f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(drop, gb);
            c.Save(); c.ClipPath(drop, antialias: true);
            float lvl = 258 - 150 * Math.Clamp((tc - 20) / 80, .12f, 1);
            using var wave = new SKPath(); wave.MoveTo(cx - 60, 270); for (int x = -60; x <= 60; x += 6) wave.LineTo(cx + x, lvl + 3 * MathF.Sin(x * .1f + T * 3)); wave.LineTo(cx + 60, 270); wave.Close();
            using (var lq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lvl), new SKPoint(0, 258), new[] { Palette.Mix(col, SKColors.White, .3).WithAlpha(230), col.WithAlpha(210), Palette.Mix(col, SKColors.Black, .5).WithAlpha(230) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(wave, lq);
            Blob(c, cx, 240, 40, col, .5f);
            for (int b = 0; b < 10; b++) { float bp = (T * .4f + b * .1f) % 1; using var bb = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColors.White.WithAlpha(150) }; float by = 252 - bp * (252 - lvl); c.DrawCircle(cx - 30 + (b * 13) % 60, by, 1.3f + b % 3 * .6f, bb); }
            c.Restore();
            using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 100), new SKPoint(0, 258), new[] { new SKColor(255, 255, 255, 220), new SKColor(255, 255, 255, 60), col.WithAlpha(200) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(drop, rim);
            using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 170) }) { using var hp = new SKPath(); hp.MoveTo(cx - 38, 196); hp.CubicTo(cx - 38, 176, cx - 26, 158, cx - 14, 146); c.DrawPath(hp, hl); }
            using (var dot = new SKPaint { IsAntialias = true, Color = SKColors.White }) c.DrawCircle(cx - 32, 214, 2.4f, dot);
            break;
        }
        default: // floating monolith over a pool of liquid, rippling under it
        {
            float hover = 6 * MathF.Sin(T * 1.4f);
            var pool = new SKRect(cx - 56, fy - 20, cx + 56, fy - 2);
            using (var pl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, pool.MidY), 56, new[] { Palette.Mix(col, SKColors.White, .3).WithAlpha(230), col.WithAlpha(160), col.WithAlpha(40) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(pool, pl);
            for (int r2 = 0; r2 < 3; r2++) { float ph = (T * .7f + r2 / 3f) % 1; using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColors.White.WithAlpha((byte)(150 * (1 - ph))) }; c.DrawOval(new SKRect(cx - 14 - 40 * ph, pool.MidY - 3 - 6 * ph, cx + 14 + 40 * ph, pool.MidY + 3 + 6 * ph), rp); }
            var m = new SKRect(cx - 24, 104 + hover, cx + 24, 224 + hover);
            using (var shadow = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(120), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawOval(new SKRect(cx - 26, pool.MidY - 4, cx + 26, pool.MidY + 4), shadow);
            using (var face = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(m.Left, m.Top), new SKPoint(m.Right, m.Bottom), new[] { new SKColor(0x3A, 0x3C, 0x46), new SKColor(0x08, 0x08, 0x0C), new SKColor(0x1A, 0x1B, 0x22), new SKColor(0x04, 0x04, 0x06) }, new[] { 0, .4f, .62f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRect(m, face);
            using (var side = new SKPaint { IsAntialias = true, Color = new SKColor(0x02, 0x02, 0x03) }) { using var sp = new SKPath(); sp.MoveTo(m.Right, m.Top); sp.LineTo(m.Right + 12, m.Top - 8); sp.LineTo(m.Right + 12, m.Bottom - 8); sp.LineTo(m.Right, m.Bottom); sp.Close(); c.DrawPath(sp, side); }
            using (var topf = new SKPaint { IsAntialias = true, Color = new SKColor(0x4A, 0x4C, 0x56) }) { using var tp = new SKPath(); tp.MoveTo(m.Left, m.Top); tp.LineTo(m.Left + 12, m.Top - 8); tp.LineTo(m.Right + 12, m.Top - 8); tp.LineTo(m.Right, m.Top); tp.Close(); c.DrawPath(tp, topf); }
            using (var glow = new SKPaint { IsAntialias = true, Color = col.WithAlpha(200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) }) c.DrawRect(m.Left + 2, m.Bottom - 6 - 100 * Math.Clamp((tc - 20) / 80, .1f, 1), 3, 100 * Math.Clamp((tc - 20) / 80, .1f, 1), glow);
            using (var edge = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 110) }) c.DrawLine(m.Left, m.Top, m.Left, m.Bottom, edge);
            break;
        }
    }
}
// ---- real instruments (ids 50–55): manometer, nixie, thermometer, pilot watch, tape reels, compass
void BrassRing(SKCanvas c, float x, float y, float R, float w, bool steel = false)
{
    var cols = steel ? new[] { new SKColor(0xF4, 0xF6, 0xFA), new SKColor(0x6A, 0x70, 0x7C), new SKColor(0xD8, 0xDC, 0xE4), new SKColor(0x3A, 0x3E, 0x46), new SKColor(0xF4, 0xF6, 0xFA) }
                     : new[] { new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x8A, 0x5E, 0x1A), new SKColor(0xE8, 0xC0, 0x66), new SKColor(0x5A, 0x3C, 0x10), new SKColor(0xFF, 0xE6, 0xA0) };
    using (var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w + 4, Color = SKColors.Black.WithAlpha(150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }) c.DrawCircle(x, y + 4, R - w / 2 + 2, sh);
    using (var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, Shader = SKShader.CreateSweepGradient(new SKPoint(x, y), cols, null, SKMatrix.CreateRotationDegrees(-60, x, y)) }) c.DrawCircle(x, y, R - w / 2, p);
    using (var e = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = SKColors.Black.WithAlpha(120) }) { c.DrawCircle(x, y, R, e); c.DrawCircle(x, y, R - w, e); }
}
void GlassGlare(SKCanvas c, float x, float y, float R)
{
    c.Save(); using (var cp = new SKPath()) { cp.AddCircle(x, y, R); c.ClipPath(cp, antialias: true); }
    using (var g = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(x - R, y - R), new SKPoint(x + R * .2f, y + R * .2f), new[] { new SKColor(255, 255, 255, 70), new SKColor(255, 255, 255, 12), new SKColor(255, 255, 255, 0) }, new[] { 0, .5f, 1 }, SKShaderTileMode.Clamp) })
    { using var gp = new SKPath(); gp.AddOval(new SKRect(x - R * 1.3f, y - R * 1.4f, x + R * .6f, y + R * .1f)); c.DrawPath(gp, g); }
    using (var v = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), R, new[] { new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 90) }, new[] { 0, .8f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(x, y, R, v);
    c.Restore();
}
void Needle(SKCanvas c, float x, float y, float deg, float len, float tail, float w, SKColor col)
{
    float a = deg * MathF.PI / 180, ca = MathF.Cos(a), sa = MathF.Sin(a);
    using var p = new SKPath(); p.MoveTo(x + ca * len, y + sa * len); p.LineTo(x - sa * w, y + ca * w); p.LineTo(x - ca * tail, y - sa * tail); p.LineTo(x + sa * w, y - ca * w); p.Close();
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2) }) { c.Save(); c.Translate(2, 3); c.DrawPath(p, sh); c.Restore(); }
    using (var np = new SKPaint { IsAntialias = true, Color = col }) c.DrawPath(p, np);
}
void Ticks(SKCanvas c, float x, float y, float R, float a0, float span, int n, int major, SKColor col, float lw = 1)
{
    using var tp = new SKPaint { IsAntialias = true, StrokeWidth = lw, Color = col, StrokeCap = SKStrokeCap.Butt };
    for (int q = 0; q <= n; q++) { float a = (a0 + span * q / n) * MathF.PI / 180; float l = q % major == 0 ? 7 : 3.5f; tp.StrokeWidth = q % major == 0 ? lw * 1.6f : lw; c.DrawLine(x + MathF.Cos(a) * (R - l), y + MathF.Sin(a) * (R - l), x + MathF.Cos(a) * R, y + MathF.Sin(a) * R, tp); }
}
void Label(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface? tf = null)
{ using var p = new SKPaint { IsAntialias = true, Typeface = tf ?? Fonts.LabelSemi, TextSize = size, Color = col, TextAlign = SKTextAlign.Center }; c.DrawText(s, x, y, p); }
void GaugeObj(SKCanvas c0, int id, float cx, float T, float L, float tc, SKColor col)
{
    var c = RealCanvas ?? c0; float tf = Math.Clamp((tc - 20) / 80, 0, 1);
    var ink = new SKColor(0x22, 0x1C, 0x14); var cream = new SKColor(0xF0, 0xE8, 0xD4);
    switch (id)
    {
        case 50: // manometer: a brass pressure gauge on a pipe, the needle trembles
        {
            float y = 168, R = 64;
            // pipe with a hex nut down to the floor
            Chrome(c, new SKRect(cx - 7, y + R - 6, cx + 7, 262), 3, true);
            using (var hex = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 16, 0), new SKPoint(cx + 16, 0), new[] { new SKColor(0x6A, 0x46, 0x10), new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0xB8, 0x86, 0x2E), new SKColor(0x5A, 0x3C, 0x10) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(cx - 16, 238, 32, 14, hex);
            using (var dial = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 10, y - 14), R, new[] { new SKColor(0xFA, 0xF4, 0xE4), cream, new SKColor(0xC8, 0xBE, 0xA6) }, new[] { 0, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, R - 6, dial);
            // red zone 85–100 °C
            using (var rz = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5, Color = new SKColor(0xB8, 0x24, 0x1C) }) { using var ap = new SKPath(); ap.AddArc(new SKRect(cx - R + 15, y - R + 15, cx + R - 15, y + R - 15), -225 + 270 * .81f, 270 * .19f); c.DrawPath(ap, rz); }
            Ticks(c, cx, y, R - 10, -225, 270, 40, 5, ink);
            for (int q = 0; q <= 8; q++) { float a = (-225 + 270 * q / 8f) * MathF.PI / 180; Label(c, (20 + q * 10).ToString(), cx + MathF.Cos(a) * (R - 26), y + MathF.Sin(a) * (R - 26) + 3.5f, 9, ink); }
            Label(c, "°C", cx, y - 18, 10, ink); Label(c, "NemeSIS", cx, y + 26, 8, new SKColor(0x6A, 0x50, 0x28), Fonts.Label);
            float tremble = .8f * MathF.Sin(T * 37) + .5f * MathF.Sin(T * 23);
            Needle(c, cx, y, -225 + 270 * tf + tremble, R - 16, 12, 3, new SKColor(0x1A, 0x16, 0x12));
            using (var hub = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 2, y - 2), 7, new[] { new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x6A, 0x46, 0x10) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, 6, hub);
            GlassGlare(c, cx, y, R - 6); BrassRing(c, cx, y, R, 9);
            break;
        }
        case 51: // nixie tubes: glowing orange digits in glass, a bar tube for the load
        {
            string v = Math.Round(tc).ToString("00"); if (v.Length > 2) v = v[^2..];
            // walnut base
            var bse = new SKRect(cx - 62, 234, cx + 62, 262);
            using (var wood = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, bse.Top), new SKPoint(0, bse.Bottom), new[] { new SKColor(0x7A, 0x48, 0x26), new SKColor(0x4A, 0x28, 0x12), new SKColor(0x2A, 0x16, 0x0A) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(bse, 4, 4, wood);
            using (var grain = new SKPaint { IsAntialias = true, StrokeWidth = .7f, Style = SKPaintStyle.Stroke, Color = new SKColor(0x20, 0x10, 0x04, 90) }) for (int g = 0; g < 5; g++) { using var gp = new SKPath(); gp.MoveTo(bse.Left + 4, bse.Top + 5 + g * 5); for (int x = 0; x <= 116; x += 8) gp.LineTo(bse.Left + 4 + x, bse.Top + 5 + g * 5 + 1.5f * MathF.Sin(x * .09f + g)); c.DrawPath(gp, grain); }
            float[] xs = { cx - 40, cx - 10 }; float tw = 26, top = 116, bot = 232;
            for (int d = 0; d < 3; d++)
            {
                float tx = d < 2 ? xs[d] : cx + 34; var tr = new SKRect(tx - tw / 2, top, tx + tw / 2, bot);
                using (var tube = new SKPaint { IsAntialias = true, Color = new SKColor(0x10, 0x0C, 0x0A, 230) }) c.DrawRoundRect(tr, 13, 13, tube);
                // the wire mesh behind the digits
                using (var mesh = new SKPaint { IsAntialias = true, StrokeWidth = .5f, Color = new SKColor(0x80, 0x70, 0x60, 60) }) for (int m = 0; m < 9; m++) c.DrawLine(tr.Left + 3 + m * 2.6f, top + 12, tr.Left + 3 + m * 2.6f, bot - 12, mesh);
                if (d < 2)
                {
                    // unlit digits stacked behind, then the lit one
                    using (var off = new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = 46, TextAlign = SKTextAlign.Center, Style = SKPaintStyle.Stroke, StrokeWidth = .7f, Color = new SKColor(0x70, 0x60, 0x50, 60) }) c.DrawText("8", tx, top + 74, off);
                    float flick = .92f + .08f * MathF.Sin(T * 53 + d * 7);
                    using (var glow = new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = 46, TextAlign = SKTextAlign.Center, Color = new SKColor(0xFF, 0x7A, 0x1A, (byte)(170 * flick)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }) c.DrawText(v[d].ToString(), tx, top + 74, glow);
                    using (var lit = new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = 46, TextAlign = SKTextAlign.Center, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(0xFF, 0xC0, 0x70, (byte)(255 * flick)) }) c.DrawText(v[d].ToString(), tx, top + 74, lit);
                }
                else
                {
                    // IN-9 style bar: the orange column rises with the load
                    float h = (bot - top - 26) * L; using (var bar = new SKPaint { IsAntialias = true, StrokeWidth = 3, Color = new SKColor(0xFF, 0x8A, 0x2A), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3) }) c.DrawLine(tx, bot - 13, tx, bot - 13 - h, bar);
                    using (var wire = new SKPaint { IsAntialias = true, StrokeWidth = .8f, Color = new SKColor(0x90, 0x80, 0x70, 120) }) c.DrawLine(tx, top + 13, tx, bot - 13, wire);
                    Label(c, "LOAD", tx, bot + 0, 0, SKColors.Transparent);
                }
                // glass: rim, vertical highlight, getter-silvered top
                using (var cap = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(tr.Left, 0), new SKPoint(tr.Right, 0), new[] { new SKColor(0x40, 0x44, 0x4C), new SKColor(0xC0, 0xC6, 0xD0), new SKColor(0x30, 0x34, 0x3A) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(tr.Left + 3, top + 1, tr.Right - 3, top + 12), cap);
                using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(255, 255, 255, 90) }) c.DrawRoundRect(tr, 13, 13, rim);
                using (var hl = new SKPaint { IsAntialias = true, StrokeWidth = 2.5f, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 110) }) c.DrawLine(tr.Left + 5, top + 18, tr.Left + 5, bot - 20, hl);
                using (var sock = new SKPaint { IsAntialias = true, Color = new SKColor(0x18, 0x18, 0x1A) }) c.DrawRect(tr.Left + 2, bot - 4, tw - 4, 6, sock);
            }
            Label(c, "°C", cx - 25, 250, 9, new SKColor(0xF0, 0xD8, 0xB0));
            Label(c, "LOAD", cx + 34, 250, 8, new SKColor(0xF0, 0xD8, 0xB0));
            break;
        }
        case 52: // thermometer: a glass tube on an engraved brass plate, the red column rises
        {
            var plate = new SKRect(cx - 34, 98, cx + 34, 262);
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawRoundRect(new SKRect(plate.Left + 3, plate.Top + 5, plate.Right + 3, plate.Bottom + 4), 8, 8, sh);
            using (var br = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(plate.Left, plate.Top), new SKPoint(plate.Right, plate.Bottom), new[] { new SKColor(0xF2, 0xD4, 0x84), new SKColor(0xB0, 0x80, 0x30), new SKColor(0xE0, 0xBA, 0x60), new SKColor(0x8A, 0x5E, 0x1A) }, new[] { 0, .4f, .65f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRoundRect(plate, 8, 8, br);
            using (var brush = new SKPaint { IsAntialias = true, StrokeWidth = .5f, Color = new SKColor(255, 240, 200, 40) }) for (int q = 0; q < 60; q++) c.DrawLine(plate.Left + 2, plate.Top + 3 + q * 2.7f, plate.Right - 2, plate.Top + 3 + q * 2.7f, brush);
            using (var scr = new SKPaint { IsAntialias = true, Color = new SKColor(0x5A, 0x3C, 0x10) }) { c.DrawCircle(cx, plate.Top + 8, 3, scr); c.DrawCircle(cx, plate.Bottom - 8, 3, scr); }
            float t0 = 118, t1 = 226, bulbY = 238, tx = cx - 4;
            // engraved scale 20–100 on the right
            for (int q = 0; q <= 16; q++) { float yy = t1 - (t1 - t0) * q / 16f; using var tk = new SKPaint { IsAntialias = true, StrokeWidth = q % 2 == 0 ? 1.2f : .7f, Color = ink }; c.DrawLine(tx + 7, yy, tx + (q % 2 == 0 ? 16 : 12), yy, tk); if (q % 4 == 0) { using var tp = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 8, Color = ink }; c.DrawText((20 + q * 5).ToString(), tx + 18, yy + 3, tp); } }
            Label(c, "°C", tx - 16, 124, 8, ink);
            // tube, mercury-red column, bulb
            using (var tube = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 70) }) c.DrawRoundRect(new SKRect(tx - 4, t0 - 8, tx + 4, bulbY), 4, 4, tube);
            float lvl = t1 - (t1 - t0) * tf + .6f * MathF.Sin(T * 3);
            var red = new SKColor(0xC8, 0x1E, 0x18);
            using (var colp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(tx - 2, 0), new SKPoint(tx + 2, 0), new[] { new SKColor(0x70, 0x08, 0x06), red, new SKColor(0xFF, 0x70, 0x60), new SKColor(0x80, 0x0C, 0x08) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(tx - 2, lvl, 4, bulbY - lvl, colp);
            using (var bulb = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(tx - 2, bulbY - 2), 9, new[] { new SKColor(0xFF, 0x90, 0x80), red, new SKColor(0x60, 0x06, 0x04) }, new[] { 0, .5f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(tx, bulbY, 8, bulb);
            using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 150) }) { c.DrawRoundRect(new SKRect(tx - 4, t0 - 8, tx + 4, bulbY - 6), 4, 4, rim); c.DrawCircle(tx, bulbY, 8.5f, rim); }
            using (var hl = new SKPaint { IsAntialias = true, StrokeWidth = 1.2f, Color = new SKColor(255, 255, 255, 200) }) c.DrawLine(tx - 2.4f, t0 - 4, tx - 2.4f, bulbY - 10, hl);
            // load: a small brass rider on the left edge
            float ry = t1 - (t1 - t0) * L; using (var rd = new SKPaint { IsAntialias = true, Color = new SKColor(0x2A, 0x1E, 0x0C) }) { using var rp = new SKPath(); rp.MoveTo(plate.Left + 6, ry - 4); rp.LineTo(plate.Left + 13, ry); rp.LineTo(plate.Left + 6, ry + 4); rp.Close(); c.DrawPath(rp, rd); }
            Label(c, "LOAD", plate.Left + 13, 254, 7, ink);
            break;
        }
        case 53: // pilot watch: black dial, lume hands, steel case, the big hand shows the temperature
        {
            float y = 172, R = 66;
            using (var lug = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 30, 0), new SKPoint(cx + 30, 0), new[] { new SKColor(0x50, 0x54, 0x5C), new SKColor(0xD8, 0xDC, 0xE4), new SKColor(0x40, 0x44, 0x4C) }, null, SKShaderTileMode.Clamp) }) { c.DrawRoundRect(new SKRect(cx - 28, y - R - 14, cx + 28, y - R + 10), 4, 4, lug); c.DrawRoundRect(new SKRect(cx - 28, y + R - 10, cx + 28, y + R + 14), 4, 4, lug); }
            Chrome(c, new SKRect(cx + R - 2, y - 9, cx + R + 10, y + 9), 3);
            using (var dial = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, y - 20), R, new[] { new SKColor(0x26, 0x28, 0x2C), new SKColor(0x10, 0x11, 0x13) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, R - 6, dial);
            Ticks(c, cx, y, R - 9, -90, 360, 60, 5, new SKColor(0xE8, 0xE6, 0xDC), .9f);
            for (int q = 1; q <= 12; q++) { if (q == 12) continue; float a = (q * 30 - 90) * MathF.PI / 180; if (q % 3 == 0) Label(c, (q * 10 > 100 ? "" : (q * 10 / 3 * 3 == q * 10 ? "" : "")) + (q / 3 * 25).ToString(), cx + MathF.Cos(a) * (R - 25), y + MathF.Sin(a) * (R - 25) + 5, 13, new SKColor(0xF0, 0xEC, 0xE0), Fonts.Exo); }
            using (var tri = new SKPaint { IsAntialias = true, Color = new SKColor(0xF0, 0xEC, 0xE0) }) { using var tp = new SKPath(); tp.MoveTo(cx, y - R + 20); tp.LineTo(cx - 6, y - R + 9); tp.LineTo(cx + 6, y - R + 9); tp.Close(); c.DrawPath(tp, tri); }
            Label(c, "NemeSIS", cx, y - 22, 8, new SKColor(0xC8, 0xC4, 0xB8), Fonts.Label); Label(c, "TEMP · LOAD", cx, y + 30, 6.5f, new SKColor(0x90, 0x8C, 0x80), Fonts.Label);
            // small seconds subdial at 6 o'clock runs, load hand = short hand, temp = long hand (0–100 around the dial)
            float sx = cx, sy = y + 40; using (var sd = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f, Color = new SKColor(0x90, 0x8C, 0x80) }) c.DrawCircle(sx, sy, 10, sd);
            Needle(c, sx, sy, T * 36 - 90, 9, 2, 1, new SKColor(0xE0, 0x9A, 0x30));
            var lume = new SKColor(0xE8, 0xF0, 0xD8);
            Needle(c, cx, y, -90 + 360 * L * .999f, R * .45f, 8, 4.5f, lume);
            Needle(c, cx, y, -90 + 360 * Math.Clamp(tc / 100f, 0, 1), R * .72f, 10, 3.2f, lume);
            using (var hub = new SKPaint { IsAntialias = true, Color = new SKColor(0x30, 0x32, 0x36) }) c.DrawCircle(cx, y, 4, hub);
            GlassGlare(c, cx, y, R - 6); BrassRing(c, cx, y, R, 7, true);
            break;
        }
        case 54: // tape reels: two reels turn faster with the load, a VU needle under them
        {
            var deck = new SKRect(cx - 66, 100, cx + 66, 260);
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawRoundRect(new SKRect(deck.Left + 2, deck.Top + 5, deck.Right + 2, deck.Bottom + 4), 8, 8, sh);
            using (var al = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, deck.Top), new SKPoint(0, deck.Bottom), new[] { new SKColor(0xC8, 0xCC, 0xD2), new SKColor(0x9A, 0x9E, 0xA6), new SKColor(0x70, 0x74, 0x7C) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(deck, 8, 8, al);
            using (var brush = new SKPaint { IsAntialias = true, StrokeWidth = .5f, Color = new SKColor(255, 255, 255, 35) }) for (int q = 0; q < 58; q++) c.DrawLine(deck.Left + 2, deck.Top + 2 + q * 2.75f, deck.Right - 2, deck.Top + 2 + q * 2.75f, brush);
            float ry = 146, rR = 28; float ang = T * (40 + 400 * L);
            for (int s = 0; s < 2; s++)
            {
                float rx = cx + (s == 0 ? -32 : 32), pack = s == 0 ? 10 + 12 * (1 - tf) : 10 + 12 * tf;
                using (var tape = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(rx, ry), pack + 6, new[] { new SKColor(0x3A, 0x2A, 0x1C), new SKColor(0x22, 0x18, 0x10) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(rx, ry, pack + 6, tape);
                c.Save(); c.RotateDegrees(ang, rx, ry);
                using (var reel = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(rx, ry), new[] { new SKColor(0xE8, 0xEC, 0xF2, 150), new SKColor(0x60, 0x66, 0x70, 150), new SKColor(0xE8, 0xEC, 0xF2, 150), new SKColor(0x60, 0x66, 0x70, 150), new SKColor(0xE8, 0xEC, 0xF2, 150) }, null) })
                { using var rp = new SKPath(); rp.AddCircle(rx, ry, rR); for (int h = 0; h < 3; h++) { float a = h * MathF.PI * 2 / 3; rp.AddCircle(rx + MathF.Cos(a) * 15, ry + MathF.Sin(a) * 15, 8, SKPathDirection.CounterClockwise); } rp.FillType = SKPathFillType.EvenOdd; c.DrawPath(rp, reel); }
                using (var hubp = new SKPaint { IsAntialias = true, Color = new SKColor(0x20, 0x22, 0x26) }) c.DrawCircle(rx, ry, 5, hubp);
                using (var spk = new SKPaint { IsAntialias = true, StrokeWidth = 1.5f, Color = new SKColor(0xD0, 0xD4, 0xDA) }) for (int h = 0; h < 3; h++) { float a = h * MathF.PI * 2 / 3 + MathF.PI / 3; c.DrawLine(rx, ry, rx + MathF.Cos(a) * 4, ry + MathF.Sin(a) * 4, spk); }
                c.Restore();
                using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 120) }) c.DrawCircle(rx, ry, rR, rim);
            }
            // tape path over the head
            using (var tp = new SKPaint { IsAntialias = true, StrokeWidth = 1.6f, Style = SKPaintStyle.Stroke, Color = new SKColor(0x3A, 0x2A, 0x1C) }) { using var p = new SKPath(); p.MoveTo(cx - 32 - 14, ry + 14); p.LineTo(cx - 14, ry + 34); p.LineTo(cx + 14, ry + 34); p.LineTo(cx + 32 + 14, ry + 14); c.DrawPath(p, tp); }
            Chrome(c, new SKRect(cx - 8, ry + 30, cx + 8, ry + 40), 2);
            // VU meter with the temperature
            var vu = new SKRect(cx - 40, 194, cx + 40, 250);
            using (var vb = new SKPaint { IsAntialias = true, Color = new SKColor(0xF4, 0xE6, 0xB8) }) c.DrawRoundRect(vu, 3, 3, vb);
            using (var vl = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xD8, 0x80, 90), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawRect(vu.Left + 4, vu.Top + 4, vu.Width - 8, vu.Height - 8, vl);
            float vx = cx, vy = vu.Bottom + 10; using (var arc = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = ink }) { using var ap = new SKPath(); ap.AddArc(new SKRect(vx - 44, vy - 44, vx + 44, vy + 44), -135, 90); c.DrawPath(ap, arc); }
            using (var rz = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(0xB8, 0x24, 0x1C) }) { using var ap = new SKPath(); ap.AddArc(new SKRect(vx - 41, vy - 41, vx + 41, vy + 41), -65, 20); c.DrawPath(ap, rz); }
            Ticks(c, vx, vy, 44, -135, 90, 8, 2, ink, .8f);
            Label(c, "VU  °C", vx, vu.Bottom - 6, 7, ink);
            Needle(c, vx, vy, -135 + 90 * tf + .8f * MathF.Sin(T * 17), 46, 0, 1, new SKColor(0x18, 0x14, 0x10));
            using (var vr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(0x30, 0x32, 0x36) }) c.DrawRoundRect(vu, 3, 3, vr);
            break;
        }
        default: // compass: a brass compass under a glass dome, the needle swings to the load
        {
            float y = 172, R = 64;
            using (var dial = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 10, y - 14), R, new[] { new SKColor(0xF6, 0xEE, 0xD8), new SKColor(0xE2, 0xD4, 0xB0), new SKColor(0xB8, 0xA4, 0x7A) }, new[] { 0, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, R - 6, dial);
            Ticks(c, cx, y, R - 9, -90, 360, 72, 6, ink, .8f);
            string[] nesw = { "N", "E", "S", "W" }; for (int q = 0; q < 4; q++) { float a = (q * 90 - 90) * MathF.PI / 180; Label(c, nesw[q], cx + MathF.Cos(a) * (R - 24), y + MathF.Sin(a) * (R - 24) + 5, 12, q == 0 ? new SKColor(0xA8, 0x1C, 0x16) : ink, Fonts.Exo); }
            // compass rose
            for (int q = 0; q < 8; q++)
            {
                float a = q * MathF.PI / 4 - MathF.PI / 2, len = q % 2 == 0 ? R - 34 : R - 46, a1 = a + MathF.PI / 2;
                for (int half = 0; half < 2; half++)
                {
                    using var rp = new SKPath(); rp.MoveTo(cx + MathF.Cos(a) * len, y + MathF.Sin(a) * len); rp.LineTo(cx + MathF.Cos(a1) * (half == 0 ? 6 : -6), y + MathF.Sin(a1) * (half == 0 ? 6 : -6)); rp.LineTo(cx, y); rp.Close();
                    using var rpp = new SKPaint { IsAntialias = true, Color = half == 0 ? new SKColor(0x6A, 0x56, 0x34, 120) : new SKColor(0x3A, 0x2C, 0x18, 90) }; c.DrawPath(rp, rpp);
                }
            }
            // load scale on the outer track: 0 at N, 100 at full circle
            float swing = 4 * MathF.Sin(T * 2.3f) * MathF.Exp(-((T % 4) * .6f)) + 1.2f * MathF.Sin(T * 1.1f);
            float deg = -90 + 360 * L * .97f + swing; float a2 = deg * MathF.PI / 180, ca = MathF.Cos(a2), sa = MathF.Sin(a2), nl = R - 18;
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(90), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f) })
            { using var sp = new SKPath(); sp.MoveTo(cx + ca * nl + 2, y + sa * nl + 4); sp.LineTo(cx - sa * 6 + 2, y + ca * 6 + 4); sp.LineTo(cx - ca * nl + 2, y - sa * nl + 4); sp.LineTo(cx + sa * 6 + 2, y - ca * 6 + 4); sp.Close(); c.DrawPath(sp, sh); }
            for (int half = 0; half < 2; half++)
            {
                float s2 = half == 0 ? 1 : -1; using var np = new SKPath(); np.MoveTo(cx + ca * nl * s2, y + sa * nl * s2); np.LineTo(cx - sa * 6, y + ca * 6); np.LineTo(cx + sa * 6, y - ca * 6); np.Close();
                using var npp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - sa * 6, y + ca * 6), new SKPoint(cx + sa * 6, y - ca * 6), half == 0 ? new[] { new SKColor(0xE0, 0x40, 0x30), new SKColor(0x90, 0x14, 0x0E) } : new[] { new SKColor(0xE8, 0xEC, 0xF2), new SKColor(0x70, 0x76, 0x80) }, null, SKShaderTileMode.Clamp) }; c.DrawPath(np, npp);
            }
            using (var hub = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 1.5f, y - 1.5f), 5, new[] { new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x6A, 0x46, 0x10) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, 4.5f, hub);
            Label(c, $"LOAD {Math.Round(L * 100)} %", cx, y + 30, 7.5f, ink);
            GlassGlare(c, cx, y, R - 6); BrassRing(c, cx, y, R, 9);
            using (var ringtop = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, y - R - 4), 7, new[] { new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x6A, 0x46, 0x10) }, null, SKShaderTileMode.Clamp) }) { using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Shader = ringtop.Shader }; c.DrawCircle(cx, y - R - 8, 7, rp); }
            break;
        }
    }
}
// ---- a landscape with a waterfall across the whole panel (id 56)
void WaterfallLand(SKCanvas c, float T, double ct, double gt, double cl, double gl)
{
    var r = new SKRect(16, 70, 364, 278); float L = (float)cl, G = (float)gl;
    c.Save(); c.ClipRoundRect(new SKRoundRect(r, 10), antialias: true);
    // dusk sky
    using (var sky = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, 200), new[] { new SKColor(0x1A, 0x22, 0x3A), new SKColor(0x4A, 0x4C, 0x6E), new SKColor(0xD8, 0x9A, 0x6A) }, new[] { 0, .55f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRect(r, sky);
    for (int s = 0; s < 30; s++) { using var sp = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(60 + 120 * (.5f + .5f * MathF.Sin(T * 2 + s)))) }; c.DrawCircle(r.Left + Hash01(s * 3) * r.Width, r.Top + Hash01(s * 7 + 1) * 50, .7f, sp); }
    using (var moon = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xF2, 0xD8), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) }) c.DrawCircle(300, 96, 9, moon);
    // drifting clouds
    for (int k = 0; k < 4; k++) { float x = (r.Left - 60 + ((T * (4 + k) + k * 97) % (r.Width + 120))); using var cp = new SKPaint { IsAntialias = true, Color = new SKColor(0xE8, 0xB0, 0x90, 50), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }; c.DrawOval(new SKRect(x, 108 + k * 9, x + 70, 120 + k * 9), cp); }
    // far mountains, two layers
    void Ridge(float baseY, float amp, float seed, SKColor top, SKColor bot)
    {
        using var p = new SKPath(); p.MoveTo(r.Left, r.Bottom); for (float x = r.Left; x <= r.Right + 4; x += 4) p.LineTo(x, baseY - amp * (.5f + .5f * MathF.Sin(x * .021f + seed)) * (.6f + .4f * MathF.Sin(x * .057f + seed * 2)) - 6 * MathF.Sin(x * .13f + seed)); p.LineTo(r.Right, r.Bottom); p.Close();
        using var pp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, baseY - amp), new SKPoint(0, baseY + 40), new[] { top, bot }, null, SKShaderTileMode.Clamp) }; c.DrawPath(p, pp);
    }
    Ridge(150, 46, 1.3f, new SKColor(0x7A, 0x66, 0x86), new SKColor(0x4A, 0x40, 0x5C));
    Ridge(158, 26, 4.1f, new SKColor(0x4A, 0x44, 0x5E), new SKColor(0x2A, 0x2A, 0x3A));
    // the cliff: a dark rock wall left and right, the river comes over its edge in the middle
    float wx = 190, lip = 166, ww = 30 + 26 * L, lake = 238;
    using (var rock = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lip), new SKPoint(0, lake), new[] { new SKColor(0x3A, 0x34, 0x30), new SKColor(0x1A, 0x18, 0x16) }, null, SKShaderTileMode.Clamp) })
    {
        using var lp = new SKPath(); lp.MoveTo(r.Left, lake); lp.LineTo(r.Left, lip - 8); lp.CubicTo(90, lip - 14, 140, lip - 2, wx - ww / 2 - 2, lip); lp.LineTo(wx - ww / 2 - 6, lake); lp.Close(); c.DrawPath(lp, rock);
        using var rp = new SKPath(); rp.MoveTo(r.Right, lake); rp.LineTo(r.Right, lip - 12); rp.CubicTo(300, lip - 18, 240, lip - 4, wx + ww / 2 + 2, lip); rp.LineTo(wx + ww / 2 + 6, lake); rp.Close(); c.DrawPath(rp, rock);
    }
    using (var crack = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = new SKColor(0, 0, 0, 90) }) for (int q = 0; q < 14; q++) { float x = Hash01(q) < .5f ? r.Left + 6 + Hash01(q * 5) * (wx - ww / 2 - 30) : wx + ww / 2 + 10 + Hash01(q * 5) * (r.Right - wx - ww / 2 - 16), y = lip + 6 + Hash01(q * 9) * 70; c.DrawLine(x, y, x + 6 - 12 * Hash01(q * 2), y + 10, crack); }
    for (int q = 0; q < 70; q++)
    {
        bool left = q % 2 == 0; float bx = left ? r.Left + Hash01(q * 5) * (wx - ww / 2 - r.Left - 4) : wx + ww / 2 + 4 + Hash01(q * 5) * (r.Right - wx - ww / 2 - 4), by = lip + 2 + Hash01(q * 9) * (lake - lip - 2), br = 5 + 9 * Hash01(q * 13);
        if (MathF.Abs(bx - wx) < ww / 2 + br * .6f) continue;
        var bc = Palette.Mix(new SKColor(0x52, 0x4A, 0x44), new SKColor(0x1E, 0x1C, 0x1A), Hash01(q * 17) * .7 + (by - lip) / (lake - lip) * .3);
        using var bp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(bx - br * .35f, by - br * .4f), br * 1.3f, new[] { Palette.Mix(bc, new SKColor(0xE8, 0xA8, 0x80), .25), bc, Palette.Mix(bc, SKColors.Black, .6) }, new[] { 0, .5f, 1 }, SKShaderTileMode.Clamp) };
        c.DrawOval(new SKRect(bx - br, by - br * .7f, bx + br, by + br * .7f), bp);
    }
    // moss and spray-wet rock near the fall
    using (var wet = new SKPaint { IsAntialias = true, Color = new SKColor(0x2E, 0x4A, 0x36, 90), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) { c.DrawOval(new SKRect(wx - ww / 2 - 26, lip + 20, wx - ww / 2 + 4, lake), wet); c.DrawOval(new SKRect(wx + ww / 2 - 4, lip + 20, wx + ww / 2 + 26, lake), wet); }
    using (var lit = new SKPaint { IsAntialias = true, StrokeWidth = 1.5f, Color = new SKColor(0xE8, 0xA0, 0x70, 90) }) { c.DrawLine(r.Left, lip - 8, wx - ww / 2 - 2, lip, lit); c.DrawLine(wx + ww / 2 + 2, lip, r.Right, lip - 12, lit); }
    // pine silhouettes on top of the cliffs
    using (var pine = new SKPaint { IsAntialias = true, Color = new SKColor(0x10, 0x14, 0x14) })
        for (int q = 0; q < 16; q++) { float x = q < 8 ? r.Left + 6 + q * 15 : wx + ww / 2 + 14 + (q - 8) * 18, by = lip - 6 - (q < 8 ? 6 - q * .8f : 10 - (q - 8)), h = 14 + 10 * Hash01(q * 3); float sway = .8f * MathF.Sin(T * 1.2f + q); using var tp = new SKPath(); tp.MoveTo(x + sway, by - h); tp.LineTo(x - h * .28f, by); tp.LineTo(x + h * .28f, by); tp.Close(); c.DrawPath(tp, pine); }
    // the fall: many streaks sliding down, faster and wider with the CPU load
    c.Save(); using (var fp = new SKPath()) { fp.MoveTo(wx - ww / 2, lip - 2); fp.LineTo(wx + ww / 2, lip - 2); fp.LineTo(wx + ww / 2 + 6, lake); fp.LineTo(wx - ww / 2 - 6, lake); fp.Close(); c.ClipPath(fp, antialias: true);
        using (var body = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, lip), new SKPoint(0, lake), new[] { new SKColor(0x9A, 0xC8, 0xE0), new SKColor(0x5A, 0x8C, 0xAC), new SKColor(0xD8, 0xEE, 0xF8) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(wx - ww, lip - 2, ww * 2, lake - lip + 2, body);
        float speed = 60 + 140 * L;
        for (int q = 0; q < 46; q++)
        {
            float x = wx - ww / 2 - 4 + Hash01(q * 11) * (ww + 8), len = 14 + 26 * Hash01(q * 5), y = lip - 30 + ((T * speed * (.8f + .4f * Hash01(q * 3)) + Hash01(q * 7) * 200) % (lake - lip + 60));
            using var sp = new SKPaint { IsAntialias = true, StrokeWidth = .8f + 1.6f * Hash01(q * 13), StrokeCap = SKStrokeCap.Round, Color = SKColors.White.WithAlpha((byte)(90 + 140 * Hash01(q * 17))) }; c.DrawLine(x, y, x + .06f * (y - lip) * (x < wx ? -1 : 1), y + len, sp);
        }
        c.Restore(); }
    // the lip where the water bends over
    using (var lipP = new SKPaint { IsAntialias = true, Color = new SKColor(0xE8, 0xF6, 0xFF, 220), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 1.5f) }) c.DrawOval(new SKRect(wx - ww / 2 - 1, lip - 5, wx + ww / 2 + 1, lip + 2), lipP);
    // lake with the sky mirrored, ripples running out from the foot of the fall
    using (var lk = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, lake), new SKPoint(0, r.Bottom), new[] { new SKColor(0x6A, 0x70, 0x8A), new SKColor(0x2A, 0x30, 0x44), new SKColor(0x12, 0x16, 0x22) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r.Left, lake, r.Width, r.Bottom - lake, lk);
    using (var refl = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xF2, 0xD8, 60), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2) }) for (int q = 0; q < 5; q++) c.DrawRect(296 - 6 + 3 * MathF.Sin(T * 2 + q), lake + 6 + q * 6, 12 - q * 1.5f, 1.4f, refl);
    for (int q = 0; q < 5; q++) { float ph = (T * (.35f + .4f * L) + q / 5f) % 1; using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColors.White.WithAlpha((byte)(140 * (1 - ph))) }; c.DrawOval(new SKRect(wx - 16 - 120 * ph, lake + 2 + 4 * ph, wx + 16 + 120 * ph, lake + 8 + 22 * ph), rp); }
    for (int q = 0; q < 9; q++) { using var fo = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }; float fx = wx - ww / 2 - 4 + q * (ww + 8) / 8f; c.DrawCircle(fx, lake + 1 + 2 * MathF.Sin(T * 5 + q), 4 + 2 * MathF.Sin(T * 3 + q * 2), fo); }
    // mist and spray at the foot, thicker with the GPU load
    for (int q = 0; q < 14; q++) { float ph = (T * .25f + q / 14f) % 1; using var mp = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)((40 + 60 * G) * (1 - ph))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 9) }; c.DrawCircle(wx + (Hash01(q * 3) - .5f) * (50 + 60 * ph), lake - 4 - 40 * ph, 10 + 14 * ph, mp); }
    for (int q = 0; q < 22; q++) { float ph = (T * 1.3f + Hash01(q * 7)) % 1, vx = (Hash01(q * 5) - .5f) * 70, x = wx + vx * ph, y = lake - 2 - 40 * ph + 60 * ph * ph; using var dp = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(200 * (1 - ph))) }; c.DrawCircle(x, y, 1 + Hash01(q) , dp); }
    // a soft rainbow in the spray when the GPU works hard
    if (G > .5f) { var rb = new[] { new SKColor(255, 80, 80, 0), new SKColor(255, 80, 80), new SKColor(255, 220, 80), new SKColor(80, 220, 120), new SKColor(80, 140, 255), new SKColor(160, 90, 255), new SKColor(160, 90, 255, 0) }; using var ap = new SKPath(); ap.AddArc(new SKRect(wx - 60, lake - 70, wx + 60, lake + 50), 200, 140); using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 7, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lake - 70), new SKPoint(0, lake - 50), rb, null, SKShaderTileMode.Clamp), Color = SKColors.White.WithAlpha((byte)(110 * (G - .5f) * 2)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }; rp.Shader = SKShader.CreateSweepGradient(new SKPoint(wx, lake - 10), new[] { new SKColor(255, 90, 90, (byte)(90 * (G - .5f) * 2)), new SKColor(255, 220, 90, (byte)(90 * (G - .5f) * 2)), new SKColor(90, 220, 140, (byte)(90 * (G - .5f) * 2)), new SKColor(90, 150, 255, (byte)(90 * (G - .5f) * 2)) }, null); c.DrawPath(ap, rp); }
    c.Restore();
    using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 30) }) c.DrawRoundRect(r, 10, 10, fr);
    // values under the scene, like the real Waterfall design
    var vals = new (string V, string Lb, SKColor Col)[] { ($"{Math.Round(ct)}°", "CPU", new SKColor(0xFF, 0x8A, 0x3A)), ($"{Math.Round(gt)}°", "GPU", new SKColor(0xFF, 0xB0, 0x3A)), ($"{Math.Round(cl * 100)} %", "CPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)), ($"{Math.Round(gl * 100)} %", "GPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)) };
    for (int q = 0; q < 4; q++) { float x = 56 + q * 89; using var vp = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 19, TextAlign = SKTextAlign.Center, Color = SKColors.White }; c.DrawText(vals[q].V, x, 302, vp); using var lp = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 8.5f, TextAlign = SKTextAlign.Center, Color = vals[q].Col }; c.DrawText(vals[q].Lb, x, 315, lp); }
}
// ---- a gold medal on a ribbon that turns slowly, the value embossed (id 57)
void Medal(SKCanvas c, float cx, float T, float L, float tc, int k)
{
    float y = 186, R = 54, turn = MathF.Cos(T * .9f + k * 1.7f), sx = .78f + .22f * MathF.Abs(turn);
    // ribbon: two crossed bands from the top
    var rc1 = k == 0 ? new SKColor(0xB0, 0x1C, 0x20) : new SKColor(0x1C, 0x3C, 0x9A);
    for (int s = 0; s < 2; s++)
    {
        using var rp = new SKPath(); float d = s == 0 ? -1 : 1; rp.MoveTo(cx + d * 30, 84); rp.LineTo(cx + d * 30 + 26 * d * -1 + d * 26, 84); rp.LineTo(cx + d * 8, y - R + 8); rp.LineTo(cx - d * 14, y - R + 4); rp.Close();
        using var rpp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 30, 0), new SKPoint(cx + 30, 0), new[] { Palette.Mix(rc1, SKColors.Black, .4), rc1, Palette.Mix(rc1, SKColors.White, .25), rc1, Palette.Mix(rc1, SKColors.Black, .4) }, null, SKShaderTileMode.Clamp) }; c.DrawPath(rp, rpp);
        using var st = new SKPaint { IsAntialias = true, StrokeWidth = 2.5f, Color = new SKColor(0xF0, 0xE8, 0xD8, 200) }; c.DrawLine(cx + d * 30 + d * 0, 84, cx + d * -3, y - R + 6, st);
    }
    // the clasp ring
    using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 6, 0), new SKPoint(cx + 6, 0), new[] { new SKColor(0x6A, 0x46, 0x10), new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x6A, 0x46, 0x10) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(cx - 5, y - R - 8, cx + 5, y - R + 4), ring);
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 7) }) c.DrawOval(new SKRect(cx - R * sx + 4, y - R + 8, cx + R * sx + 4, y + R + 8), sh);
    c.Save(); c.Translate(cx, y); c.Scale(sx, 1); c.Translate(-cx, -y);
    // edge thickness on the turning side
    using (var edge = new SKPaint { IsAntialias = true, Color = new SKColor(0x7A, 0x52, 0x14) }) c.DrawCircle(cx + 4 * turn, y, R, edge);
    float sweep = T * 25 + k * 60;
    using (var gold = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(cx, y), new[] { new SKColor(0xFF, 0xEC, 0xB0), new SKColor(0xB8, 0x86, 0x2E), new SKColor(0xF0, 0xC8, 0x6A), new SKColor(0x7A, 0x52, 0x14), new SKColor(0xFF, 0xEC, 0xB0) }, null, SKMatrix.CreateRotationDegrees(sweep, cx, y)) }) c.DrawCircle(cx, y, R, gold);
    // milled edge
    using (var mill = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = new SKColor(0x5A, 0x3C, 0x10, 140) }) for (int q = 0; q < 90; q++) { float a = q * MathF.PI * 2 / 90; c.DrawLine(cx + MathF.Cos(a) * (R - 4), y + MathF.Sin(a) * (R - 4), cx + MathF.Cos(a) * R, y + MathF.Sin(a) * R, mill); }
    // sunk field
    using (var field = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 10, y - 12), R, new[] { new SKColor(0xF2, 0xCC, 0x74), new SKColor(0xC8, 0x96, 0x3A), new SKColor(0x9A, 0x6A, 0x1E) }, new[] { 0, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, R - 9, field);
    using (var inner = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = new SKColor(0x5A, 0x3C, 0x10, 160) }) c.DrawCircle(cx, y, R - 9, inner);
    // laurel leaves round the field
    for (int side = 0; side < 2; side++) for (int q = 0; q < 7; q++)
    {
        float a = (side == 0 ? 120 + q * 17 : 60 - q * 17) * MathF.PI / 180, lx = cx + MathF.Cos(a) * (R - 16), ly = y + MathF.Sin(a) * (R - 16);
        c.Save(); c.RotateDegrees(a * 180 / MathF.PI + (side == 0 ? 90 : -90) + 30 * (side == 0 ? 1 : -1), lx, ly);
        using var lf = new SKPaint { IsAntialias = true, Color = new SKColor(0x8A, 0x5E, 0x1A) }; c.DrawOval(new SKRect(lx - 2.5f, ly - 6, lx + 2.5f, ly + 6), lf);
        using var lh = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xE6, 0xA0, 160) }; c.DrawOval(new SKRect(lx - 1.6f, ly - 5, lx + .4f, ly + 3), lh);
        c.Restore();
    }
    // embossed value: dark lower edge, bright upper edge, gold face
    string v = Math.Round(tc).ToString();
    using (var lo = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 34, TextAlign = SKTextAlign.Center, Color = new SKColor(0x5A, 0x3C, 0x10, 200) }) c.DrawText(v + "°", cx + 1.2f, y + 12 + 1.4f, lo);
    using (var hi = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 34, TextAlign = SKTextAlign.Center, Color = new SKColor(0xFF, 0xF4, 0xC8, 220) }) c.DrawText(v + "°", cx - .8f, y + 12 - .8f, hi);
    using (var fc = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 34, TextAlign = SKTextAlign.Center, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - 14), new SKPoint(0, y + 12), new[] { new SKColor(0xF8, 0xD8, 0x86), new SKColor(0xB0, 0x7E, 0x28) }, null, SKShaderTileMode.Clamp) }) c.DrawText(v + "°", cx, y + 12, fc);
    using (var lbp = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 8, TextAlign = SKTextAlign.Center, Color = new SKColor(0x5A, 0x3C, 0x10) }) { c.DrawText(k == 0 ? "CPU" : "GPU", cx, y - 20, lbp); c.DrawText($"LOAD {Math.Round(L * 100)} %", cx, y + 28, lbp); }
    // a light glint that crosses the face as it turns
    c.Save(); using (var cp = new SKPath()) { cp.AddCircle(cx, y, R); c.ClipPath(cp, antialias: true); }
    float gx = cx + R * 1.6f * turn; using (var gl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(gx - 18, y - R), new SKPoint(gx + 18, y + R), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 240, 110), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(cx - R, y - R, R * 2, R * 2, gl);
    c.Restore();
    c.Restore();
}
// ---- more real objects (ids 60–65)
void MoreObj(SKCanvas c0, int id, float cx, float T, float L, float tc, SKColor col, int k)
{
    var c = RealCanvas ?? c0; float tf = Math.Clamp((tc - 20) / 80, 0, 1);
    var ink = new SKColor(0x22, 0x1C, 0x14); var cream = new SKColor(0xF0, 0xE8, 0xD4);
    switch (id)
    {
        case 60: // barometer: brass dial on a carved walnut board
        {
            var board = new SKRect(cx - 50, 92, cx + 50, 262);
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawRoundRect(new SKRect(board.Left + 3, board.Top + 6, board.Right + 3, board.Bottom + 4), 50, 50, sh);
            using (var wood = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(board.Left, 0), new SKPoint(board.Right, 0), new[] { new SKColor(0x3A, 0x1E, 0x0C), new SKColor(0x8A, 0x52, 0x2A), new SKColor(0x5A, 0x30, 0x14), new SKColor(0x2A, 0x14, 0x08) }, new[] { 0, .35f, .7f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRoundRect(board, 50, 50, wood);
            using (var grain = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f, Color = new SKColor(0x18, 0x0A, 0x02, 90) }) for (int g = 0; g < 9; g++) { using var gp = new SKPath(); float x0 = board.Left + 10 + g * 10; gp.MoveTo(x0, board.Top + 10); for (int y = 0; y <= 150; y += 10) gp.LineTo(x0 + 2 * MathF.Sin(y * .06f + g), board.Top + 10 + y); c.DrawPath(gp, grain); }
            float y0 = 160, R = 42;
            using (var dial = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 8, y0 - 10), R, new[] { new SKColor(0xFA, 0xF2, 0xDE), cream, new SKColor(0xC8, 0xBA, 0x98) }, new[] { 0, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y0, R - 4, dial);
            Ticks(c, cx, y0, R - 8, -225, 270, 32, 4, ink, .8f);
            string[] w = { "STORM", "RAIN", "CHANGE", "FAIR", "DRY" }; for (int q = 0; q < 5; q++) { float a = (-225 + 270 * q / 4f) * MathF.PI / 180; Label(c, w[q], cx + MathF.Cos(a) * (R - 20), y0 + MathF.Sin(a) * (R - 20) + 2.5f, 5.5f, ink); }
            Label(c, "°C", cx, y0 + 18, 7, ink);
            // brass set pointer stays at the load, the black hand shows the temperature
            Needle(c, cx, y0, -225 + 270 * L, R - 10, 4, 1.4f, new SKColor(0xC8, 0x96, 0x3A));
            Needle(c, cx, y0, -225 + 270 * tf + .6f * MathF.Sin(T * 2.1f), R - 12, 8, 2.4f, new SKColor(0x14, 0x12, 0x10));
            using (var hub = new SKPaint { IsAntialias = true, Color = new SKColor(0xB8, 0x86, 0x2E) }) c.DrawCircle(cx, y0, 3.5f, hub);
            GlassGlare(c, cx, y0, R - 4); BrassRing(c, cx, y0, R, 6);
            // a little spirit thermometer above
            Chrome(c, new SKRect(cx - 3, 102, cx + 3, 112), 2, true);
            break;
        }
        case 61: // metronome: a wooden pyramid, the pendulum ticks faster with the load
        {
            float top = 98, bot = 262;
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(cx - 54, bot - 6, cx + 54, bot + 8), sh);
            using var body = new SKPath(); body.MoveTo(cx - 14, top); body.LineTo(cx + 14, top); body.LineTo(cx + 50, bot); body.LineTo(cx - 50, bot); body.Close();
            using (var wood = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 50, 0), new SKPoint(cx + 50, 0), new[] { new SKColor(0x2A, 0x10, 0x06), new SKColor(0x7A, 0x34, 0x16), new SKColor(0xA0, 0x48, 0x20), new SKColor(0x4A, 0x1C, 0x0A) }, new[] { 0, .4f, .55f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(body, wood);
            using (var gloss = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 40) }) { using var gp = new SKPath(); gp.MoveTo(cx - 8, top + 4); gp.LineTo(cx - 3, top + 4); gp.LineTo(cx - 30, bot - 6); gp.LineTo(cx - 40, bot - 6); gp.Close(); c.DrawPath(gp, gloss); }
            // the scale plate with tempo marks
            var plate = new SKRect(cx - 9, top + 14, cx + 9, bot - 34);
            using (var pl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(plate.Left, 0), new SKPoint(plate.Right, 0), new[] { new SKColor(0xB8, 0x86, 0x2E), new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x8A, 0x5E, 0x1A) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(plate, pl);
            using (var tk = new SKPaint { IsAntialias = true, StrokeWidth = .7f, Color = ink }) for (int q = 0; q < 16; q++) c.DrawLine(plate.Left + 2, plate.Top + 4 + q * 6.5f, plate.Left + (q % 4 == 0 ? 8 : 5), plate.Top + 4 + q * 6.5f, tk);
            // pendulum: period from the load, the weight's height from the temperature
            float freq = .5f + 1.6f * L, ang = 26 * MathF.Sin(T * MathF.PI * freq), px = cx, py = bot - 24;
            c.Save(); c.RotateDegrees(ang, px, py);
            using (var rod = new SKPaint { IsAntialias = true, StrokeWidth = 2.4f, Shader = SKShader.CreateLinearGradient(new SKPoint(px - 1.2f, 0), new SKPoint(px + 1.2f, 0), new[] { new SKColor(0x70, 0x76, 0x80), SKColors.White, new SKColor(0x60, 0x66, 0x70) }, null, SKShaderTileMode.Clamp) }) c.DrawLine(px, py, px, top - 8, rod);
            float wy = top + 10 + (py - top - 40) * (1 - tf);
            using (var wt = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(px - 8, 0), new SKPoint(px + 8, 0), new[] { new SKColor(0x6A, 0x46, 0x10), new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0xB8, 0x86, 0x2E), new SKColor(0x5A, 0x3C, 0x10) }, null, SKShaderTileMode.Clamp) }) { using var wp = new SKPath(); wp.MoveTo(px - 6, wy - 7); wp.LineTo(px + 6, wy - 7); wp.LineTo(px + 9, wy + 7); wp.LineTo(px - 9, wy + 7); wp.Close(); c.DrawPath(wp, wt); }
            c.Restore();
            using (var foot = new SKPaint { IsAntialias = true, Color = new SKColor(0x1A, 0x0A, 0x04) }) c.DrawRect(cx - 52, bot - 4, 104, 6, foot);
            using (var pv = new SKPaint { IsAntialias = true, Color = new SKColor(0xB8, 0x86, 0x2E) }) c.DrawCircle(px, py, 3, pv);
            break;
        }
        case 62: // pocket watch with an open back: the gears turn with the load
        {
            float y = 176, R = 60;
            using (var chain = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(0xC8, 0x96, 0x3A), PathEffect = SKPathEffect.CreateDash(new[] { 4f, 2f }, 0) }) { using var cp = new SKPath(); cp.MoveTo(cx, y - R - 12); cp.CubicTo(cx + 20, 86, cx + 50, 90, cx + 62, 100); c.DrawPath(cp, chain); }
            using (var bow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3.5f, Color = new SKColor(0xD8, 0xA8, 0x4A) }) c.DrawOval(new SKRect(cx - 9, y - R - 18, cx + 9, y - R - 4), bow);
            Chrome(c, new SKRect(cx - 6, y - R - 8, cx + 6, y - R + 2), 2, true);
            using (var bg = new SKPaint { IsAntialias = true, Color = new SKColor(0x1A, 0x16, 0x12) }) c.DrawCircle(cx, y, R - 6, bg);
            // gears
            void Gear(float gx, float gy, float gr, int teeth, float rot, SKColor gc)
            {
                using var gp = new SKPath(); for (int q = 0; q < teeth * 2; q++) { float a = (rot + q * 180f / teeth) * MathF.PI / 180, rr = q % 2 == 0 ? gr : gr - 3; var pt = new SKPoint(gx + MathF.Cos(a) * rr, gy + MathF.Sin(a) * rr); if (q == 0) gp.MoveTo(pt); else gp.LineTo(pt); } gp.Close();
                using var gpp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(gx - gr, gy - gr), new SKPoint(gx + gr, gy + gr), new[] { Palette.Mix(gc, SKColors.White, .4), gc, Palette.Mix(gc, SKColors.Black, .5) }, null, SKShaderTileMode.Clamp) }; c.DrawPath(gp, gpp);
                using var hole = new SKPaint { IsAntialias = true, Color = new SKColor(0x1A, 0x16, 0x12) }; for (int s2 = 0; s2 < 4; s2++) { float a = (rot + s2 * 90) * MathF.PI / 180; c.DrawCircle(gx + MathF.Cos(a) * gr * .5f, gy + MathF.Sin(a) * gr * .5f, gr * .2f, hole); }
                using var jw = new SKPaint { IsAntialias = true, Color = new SKColor(0xC0, 0x20, 0x30) }; c.DrawCircle(gx, gy, 2.2f, jw);
            }
            float sp = T * (20 + 160 * L);
            Gear(cx - 16, y - 14, 24, 16, sp, new SKColor(0xD8, 0xA8, 0x4A));
            Gear(cx + 22, y - 4, 16, 11, -sp * 24 / 16 + 8, new SKColor(0xC8, 0xCC, 0xD4));
            Gear(cx + 4, y + 28, 18, 12, -sp * 24 / 18 + 4, new SKColor(0xC8, 0x96, 0x3A));
            // balance wheel ticking
            float bal = 140 * MathF.Sin(T * MathF.PI * 5); using (var bw = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(0xE8, 0xEC, 0xF2) }) { c.DrawCircle(cx - 28, y + 24, 11, bw); float a = bal * MathF.PI / 180; c.DrawLine(cx - 28 - MathF.Cos(a) * 11, y + 24 - MathF.Sin(a) * 11, cx - 28 + MathF.Cos(a) * 11, y + 24 + MathF.Sin(a) * 11, bw); }
            // temperature on a small enamel subdial
            float sx = cx + 26, sy = y + 30; using (var sd = new SKPaint { IsAntialias = true, Color = cream }) c.DrawCircle(sx, sy, 13, sd);
            Ticks(c, sx, sy, 12, -225, 270, 8, 2, ink, .7f);
            Needle(c, sx, sy, -225 + 270 * tf, 10, 2, 1.2f, new SKColor(0x1A, 0x3A, 0x9A));
            GlassGlare(c, cx, y, R - 6); BrassRing(c, cx, y, R, 8);
            break;
        }
        case 63: // chart recorder: a pen writes the temperature on a moving paper drum
        {
            var box = new SKRect(cx - 64, 100, cx + 64, 258);
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawRoundRect(new SKRect(box.Left + 3, box.Top + 6, box.Right + 3, box.Bottom + 4), 6, 6, sh);
            using (var case1 = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, box.Top), new SKPoint(0, box.Bottom), new[] { new SKColor(0x4A, 0x50, 0x48), new SKColor(0x2A, 0x2E, 0x28) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(box, 6, 6, case1);
            var paper = new SKRect(box.Left + 10, box.Top + 12, box.Right - 10, box.Bottom - 30);
            using (var pp = new SKPaint { IsAntialias = true, Color = new SKColor(0xF4, 0xF0, 0xE2) }) c.DrawRect(paper, pp);
            float scroll = (T * 14) % 10;
            using (var grid = new SKPaint { IsAntialias = true, StrokeWidth = .5f, Color = new SKColor(0x40, 0x90, 0x70, 120) }) { for (float x = paper.Left - scroll; x < paper.Right; x += 10) if (x > paper.Left) c.DrawLine(x, paper.Top, x, paper.Bottom, grid); for (int q = 1; q < 6; q++) c.DrawLine(paper.Left, paper.Top + q * paper.Height / 6, paper.Right, paper.Top + q * paper.Height / 6, grid); }
            // the trace: history moving left, the pen at the right
            float penX = paper.Right - 18; using (var tr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, Color = new SKColor(0x1A, 0x30, 0x9A) })
            { using var tp = new SKPath(); for (float x = paper.Left; x <= penX; x += 2) { float age = (penX - x) / 14f, v = Math.Clamp(tf + .12f * MathF.Sin((T - age) * 1.7f + k) * (1 - .3f * MathF.Sin(x)) + .04f * MathF.Sin((T - age) * 9), 0, 1), yy = paper.Bottom - 4 - v * (paper.Height - 8); if (x == paper.Left) tp.MoveTo(x, yy); else tp.LineTo(x, yy); } c.DrawPath(tp, tr); }
            float penY = paper.Bottom - 4 - tf * (paper.Height - 8);
            using (var arm = new SKPaint { IsAntialias = true, StrokeWidth = 1.6f, Color = new SKColor(0xC8, 0xCC, 0xD4) }) c.DrawLine(paper.Right + 6, paper.MidY, penX, penY, arm);
            using (var pen = new SKPaint { IsAntialias = true, Color = new SKColor(0x1A, 0x30, 0x9A) }) c.DrawCircle(penX, penY, 2.4f, pen);
            using (var glass = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(paper.Left, paper.Top), new SKPoint(paper.Right, paper.Bottom), new[] { new SKColor(255, 255, 255, 60), new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 20) }, new[] { 0, .5f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRect(paper, glass);
            // a load lamp and a brass name plate
            using (var lamp = new SKPaint { IsAntialias = true, Color = Palette.Mix(new SKColor(0x30, 0x10, 0x08), new SKColor(0xFF, 0x50, 0x30), L), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2 + 3 * L) }) c.DrawCircle(box.Left + 16, box.Bottom - 15, 5, lamp);
            Label(c, $"LOAD {Math.Round(L * 100)} %", box.Left + 42, box.Bottom - 12, 7, new SKColor(0xD8, 0xDC, 0xD0));
            using (var np = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, box.Bottom - 22), new SKPoint(0, box.Bottom - 8), new[] { new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x8A, 0x5E, 0x1A) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(box.Right - 54, box.Bottom - 22, box.Right - 10, box.Bottom - 8), 2, 2, np);
            Label(c, "°C REC", box.Right - 32, box.Bottom - 12, 7, ink);
            break;
        }
        default: // oil lamp: brass base, glass chimney, the flame grows with the load
        {
            float bot = 262;
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(cx - 44, bot - 6, cx + 44, bot + 8), sh);
            // warm light on the wall behind
            using (var wl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, 150), 90, new[] { new SKColor(0xFF, 0xA8, 0x50, (byte)(60 + 80 * L)), new SKColor(0xFF, 0x80, 0x30, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, 150, 90, wl);
            using var fount = new SKPath(); fount.MoveTo(cx - 40, bot); fount.CubicTo(cx - 44, bot - 30, cx - 36, 208, cx - 14, 200); fount.LineTo(cx + 14, 200); fount.CubicTo(cx + 36, 208, cx + 44, bot - 30, cx + 40, bot); fount.Close();
            using (var br = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 44, 0), new SKPoint(cx + 44, 0), new[] { new SKColor(0x5A, 0x3C, 0x10), new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0xB8, 0x86, 0x2E), new SKColor(0x6A, 0x46, 0x10), new SKColor(0x3A, 0x24, 0x08) }, new[] { 0, .3f, .5f, .8f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(fount, br);
            // oil level window shows the temperature
            var win = new SKRect(cx - 18, 222, cx + 18, 246); using (var wb = new SKPaint { IsAntialias = true, Color = new SKColor(0x20, 0x14, 0x08) }) c.DrawRoundRect(win, 4, 4, wb);
            float lvl = win.Bottom - 2 - (win.Height - 4) * tf; using (var oil = new SKPaint { IsAntialias = true, Color = new SKColor(0xE8, 0xA0, 0x30, 220) }) c.DrawRect(win.Left + 2, lvl, win.Width - 4, win.Bottom - 2 - lvl, oil);
            using (var wr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(0xFF, 0xE6, 0xA0) }) c.DrawRoundRect(win, 4, 4, wr);
            Chrome(c, new SKRect(cx - 18, 190, cx + 18, 202), 3, true);
            // chimney
            using var ch = new SKPath(); ch.MoveTo(cx - 14, 190); ch.CubicTo(cx - 30, 170, cx - 28, 140, cx - 12, 124); ch.LineTo(cx - 10, 96); ch.LineTo(cx + 10, 96); ch.LineTo(cx + 12, 124); ch.CubicTo(cx + 28, 140, cx + 30, 170, cx + 14, 190); ch.Close();
            // the flame
            float fh = 16 + 34 * L, flick = 1 + .08f * MathF.Sin(T * 13) + .05f * MathF.Sin(T * 29 + k), sway = 1.5f * MathF.Sin(T * 3.1f + k);
            using (var halo = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xA0, 0x40, (byte)(120 + 100 * L)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10 + 8 * L) }) c.DrawOval(new SKRect(cx - 14, 186 - fh * flick - 6, cx + 14, 190), halo);
            using var fl = new SKPath(); fl.MoveTo(cx - 6, 188); fl.CubicTo(cx - 8, 180, cx - 4 + sway, 188 - fh * flick * .6f, cx + sway * 1.4f, 188 - fh * flick); fl.CubicTo(cx + 4 + sway, 188 - fh * flick * .6f, cx + 8, 180, cx + 6, 188); fl.Close();
            using (var fp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 188), new SKPoint(0, 188 - fh), new[] { new SKColor(0x50, 0x80, 0xFF), new SKColor(0xFF, 0xF4, 0xC0), new SKColor(0xFF, 0xB0, 0x40), new SKColor(0xFF, 0x60, 0x10, 0) }, new[] { 0, .2f, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(fl, fp);
            using (var gl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 28, 0), new SKPoint(cx + 28, 0), new[] { new SKColor(255, 255, 255, 60), new SKColor(255, 240, 220, 14), new SKColor(255, 255, 255, 40) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(ch, gl);
            using (var gr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(255, 255, 255, 120) }) c.DrawPath(ch, gr);
            using (var hl = new SKPaint { IsAntialias = true, StrokeWidth = 2.5f, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 120) }) c.DrawLine(cx - 20, 168, cx - 18, 140, hl);
            break;
        }
    }
}
// ---- a volcano landscape across the whole panel (id 65): the lava glows with the temperature
void VolcanoLand(SKCanvas c, float T, double ct, double gt, double cl, double gl)
{
    var r = new SKRect(16, 70, 364, 278); float tf = (float)Math.Clamp((ct - 20) / 80, 0, 1), L = (float)cl, G = (float)gl;
    c.Save(); c.ClipRoundRect(new SKRoundRect(r, 10), antialias: true);
    using (var sky = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, 220), new[] { new SKColor(0x10, 0x0C, 0x16), new SKColor(0x3A, 0x18, 0x1A), new SKColor((byte)(0x80 + 0x60 * tf), 0x38, 0x18) }, new[] { 0, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRect(r, sky);
    for (int s = 0; s < 24; s++) { using var sp = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(40 + 90 * (.5f + .5f * MathF.Sin(T * 2 + s)))) }; c.DrawCircle(r.Left + Hash01(s * 3) * r.Width, r.Top + Hash01(s * 7 + 1) * 40, .7f, sp); }
    float vx = 190, peak = 118;
    // ash plume rising, bigger with the GPU load
    for (int q = 0; q < 16; q++) { float ph = (T * .08f + q / 16f) % 1; using var ap = new SKPaint { IsAntialias = true, Color = new SKColor(0x50, 0x44, 0x44, (byte)((90 + 80 * G) * (1 - ph))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10) }; c.DrawCircle(vx + 30 * ph + 10 * MathF.Sin(T * .5f + q), peak - 10 - 70 * ph, 10 + (20 + 16 * G) * ph, ap); }
    using (var glow = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0x60, 0x20, (byte)(80 + 120 * tf)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 18) }) c.DrawOval(new SKRect(vx - 40, peak - 30, vx + 40, peak + 20), glow);
    // far ridge, the cone
    using (var far = new SKPaint { IsAntialias = true, Color = new SKColor(0x2A, 0x1C, 0x22) }) { using var fp = new SKPath(); fp.MoveTo(r.Left, 210); for (float x = r.Left; x <= r.Right; x += 6) fp.LineTo(x, 196 - 14 * MathF.Sin(x * .03f + 1) - 6 * MathF.Sin(x * .11f)); fp.LineTo(r.Right, r.Bottom); fp.LineTo(r.Left, r.Bottom); fp.Close(); c.DrawPath(fp, far); }
    using var cone = new SKPath(); cone.MoveTo(vx - 140, 236); cone.CubicTo(vx - 70, 200, vx - 30, 140, vx - 14, peak); cone.LineTo(vx + 14, peak); cone.CubicTo(vx + 30, 140, vx + 70, 200, vx + 150, 236); cone.Close();
    using (var cp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(vx - 100, 0), new SKPoint(vx + 100, 0), new[] { new SKColor(0x1A, 0x14, 0x14), new SKColor(0x3A, 0x2C, 0x28), new SKColor(0x14, 0x10, 0x10) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(cone, cp);
    // lava rivers down the slope, flowing faster with the CPU load
    var lavaC = new[] { new SKColor(0xFF, 0xF0, 0xA0), new SKColor(0xFF, 0x90, 0x20), new SKColor(0xC0, 0x20, 0x08) };
    for (int rv = 0; rv < 3; rv++)
    {
        using var lp = new SKPath(); float side = rv - 1; lp.MoveTo(vx + side * 6, peak + 2); lp.CubicTo(vx + side * 20 + 8 * MathF.Sin(rv), 160, vx + side * 46 - 6, 196, vx + side * 70 + 10 * (rv - 1), 236);
        using (var lg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 8 + 6 * tf, Color = new SKColor(0xFF, 0x50, 0x10, (byte)(90 + 100 * tf)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }) c.DrawPath(lp, lg);
        using (var lv = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f + 2 * tf, StrokeCap = SKStrokeCap.Round, Shader = SKShader.CreateLinearGradient(new SKPoint(0, peak), new SKPoint(0, 236), lavaC, null, SKShaderTileMode.Clamp) }) c.DrawPath(lp, lv);
        using (var fl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 220, 200), PathEffect = SKPathEffect.CreateDash(new[] { 3f, 9f }, -T * (10 + 50 * L) - rv * 5) }) c.DrawPath(lp, fl);
    }
    // crater and spatter, more with the CPU load
    using (var crater = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xD0, 0x60), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3) }) c.DrawOval(new SKRect(vx - 14, peak - 3, vx + 14, peak + 3), crater);
    int nb = 6 + (int)(18 * L); for (int q = 0; q < nb; q++) { float ph = (T * .9f + Hash01(q * 7)) % 1, sx2 = (Hash01(q * 5 + (int)(T * .9f + Hash01(q * 7))) - .5f) * 80, x = vx + sx2 * ph, y = peak - 70 * ph + 110 * ph * ph; using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xB0, 0x40, (byte)(240 * (1 - ph))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 1.5f) }; c.DrawCircle(x, y, 1.4f, dp); }
    // a lake in the front reflecting the glow
    using (var lk = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, 236), new SKPoint(0, r.Bottom), new[] { new SKColor(0x5A, 0x24, 0x18), new SKColor(0x14, 0x0C, 0x10) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r.Left, 236, r.Width, r.Bottom - 236, lk);
    for (int q = 0; q < 8; q++) { using var rp = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0x90, 0x30, (byte)(90 - q * 9)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.5f) }; float w2 = 30 - q * 2 + 4 * MathF.Sin(T * 2 + q); c.DrawRect(vx - w2 / 2 + 3 * MathF.Sin(T * 1.3f + q), 240 + q * 4.5f, w2, 1.3f, rp); }
    using (var sh = new SKPaint { IsAntialias = true, Color = new SKColor(0x08, 0x06, 0x08) }) { using var sp = new SKPath(); sp.MoveTo(r.Left, 244); sp.CubicTo(60, 232, 90, 238, 120, 246); sp.LineTo(120, r.Bottom); sp.LineTo(r.Left, r.Bottom); sp.Close(); c.DrawPath(sp, sh); using var sp2 = new SKPath(); sp2.MoveTo(r.Right, 240); sp2.CubicTo(320, 232, 290, 240, 266, 250); sp2.LineTo(266, r.Bottom); sp2.LineTo(r.Right, r.Bottom); sp2.Close(); c.DrawPath(sp2, sh); }
    c.Restore();
    using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 30) }) c.DrawRoundRect(r, 10, 10, fr);
    var vals = new (string V, string Lb, SKColor Col)[] { ($"{Math.Round(ct)}°", "CPU", new SKColor(0xFF, 0x8A, 0x3A)), ($"{Math.Round(gt)}°", "GPU", new SKColor(0xFF, 0xB0, 0x3A)), ($"{Math.Round(cl * 100)} %", "CPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)), ($"{Math.Round(gl * 100)} %", "GPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)) };
    for (int q = 0; q < 4; q++) { float x = 56 + q * 89; using var vp = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 19, TextAlign = SKTextAlign.Center, Color = SKColors.White }; c.DrawText(vals[q].V, x, 302, vp); using var lp = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 8.5f, TextAlign = SKTextAlign.Center, Color = vals[q].Col }; c.DrawText(vals[q].Lb, x, 315, lp); }
}
// ---- even more real objects (ids 70–75)
void More2Obj(SKCanvas c0, int id, float cx, float T, float L, float tc, SKColor col, int k)
{
    var c = RealCanvas ?? c0; float tf = Math.Clamp((tc - 20) / 80, 0, 1);
    var ink = new SKColor(0x22, 0x1C, 0x14); var cream = new SKColor(0xF0, 0xE8, 0xD4);
    switch (id)
    {
        case 70: // ship's engine telegraph: brass drum, the lever follows the load
        {
            float y = 164, R = 58;
            // pedestal
            using (var ped = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 16, 0), new SKPoint(cx + 16, 0), new[] { new SKColor(0x5A, 0x3C, 0x10), new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0xB8, 0x86, 0x2E), new SKColor(0x4A, 0x30, 0x0C) }, new[] { 0, .35f, .6f, 1 }, SKShaderTileMode.Clamp) }) { using var pp = new SKPath(); pp.MoveTo(cx - 12, y + R - 6); pp.LineTo(cx + 12, y + R - 6); pp.LineTo(cx + 24, 258); pp.LineTo(cx - 24, 258); pp.Close(); c.DrawPath(pp, ped); }
            using (var dial = new SKPaint { IsAntialias = true, Color = cream }) c.DrawCircle(cx, y, R - 7, dial);
            string[] w = { "FULL", "HALF", "SLOW", "STOP", "SLOW", "HALF", "FULL" };
            for (int q = 0; q < 7; q++)
            {
                float a0 = -180 + q * 180 / 7f;
                using (var seg = new SKPaint { IsAntialias = true, Color = q == 3 ? new SKColor(0xF0, 0xE8, 0xD4) : q < 3 ? new SKColor(0xB8, 0x24, 0x1C, 40) : new SKColor(0x1A, 0x40, 0x9A, 30) }) { using var sp = new SKPath(); sp.MoveTo(cx, y); sp.ArcTo(new SKRect(cx - R + 8, y - R + 8, cx + R - 8, y + R - 8), a0, 180 / 7f, false); sp.Close(); c.DrawPath(sp, seg); }
                float am = (a0 + 90 / 7f) * MathF.PI / 180; c.Save(); c.RotateDegrees(a0 + 90 / 7f + 90, cx + MathF.Cos(am) * (R - 22), y + MathF.Sin(am) * (R - 22)); Label(c, w[q], cx + MathF.Cos(am) * (R - 22), y + MathF.Sin(am) * (R - 22) + 2, 5.5f, ink); c.Restore();
            }
            using (var ln = new SKPaint { IsAntialias = true, StrokeWidth = .8f, Color = ink }) c.DrawLine(cx - R + 8, y, cx + R - 8, y, ln);
            Label(c, "AHEAD", cx, y + 16, 7, new SKColor(0x1A, 0x40, 0x9A)); Label(c, $"{Math.Round(tc)}°C", cx, y + 30, 9, ink, Fonts.Exo);
            // the handle: two levers, angle from the load
            float ang = -180 + 180 * L; float a = ang * MathF.PI / 180;
            using (var lv = new SKPaint { IsAntialias = true, StrokeWidth = 5, StrokeCap = SKStrokeCap.Round, Shader = SKShader.CreateLinearGradient(new SKPoint(cx, y), new SKPoint(cx + MathF.Cos(a) * R, y + MathF.Sin(a) * R), new[] { new SKColor(0xB8, 0x86, 0x2E), new SKColor(0xFF, 0xE6, 0xA0) }, null, SKShaderTileMode.Clamp) }) c.DrawLine(cx, y, cx + MathF.Cos(a) * (R + 8), y + MathF.Sin(a) * (R + 8), lv);
            using (var knob = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx + MathF.Cos(a) * (R + 10) - 2, y + MathF.Sin(a) * (R + 10) - 2), 7, new[] { new SKColor(0xFF, 0xF4, 0xD0), new SKColor(0x8A, 0x5E, 0x1A) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx + MathF.Cos(a) * (R + 10), y + MathF.Sin(a) * (R + 10), 6, knob);
            using (var hub = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 2, y - 2), 9, new[] { new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x6A, 0x46, 0x10) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, 8, hub);
            GlassGlare(c, cx, y, R - 7); BrassRing(c, cx, y, R, 10);
            break;
        }
        case 71: // kitchen scale: an enamel dial and a steel pan, the pan sinks with the load
        {
            float sink = 6 * L + .5f * MathF.Sin(T * 3 + k);
            var body = new SKRect(cx - 50, 140, cx + 50, 258);
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawRoundRect(new SKRect(body.Left + 3, body.Top + 6, body.Right + 3, body.Bottom + 4), 18, 18, sh);
            using (var en = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(body.Left, 0), new SKPoint(body.Right, 0), new[] { new SKColor(0x6A, 0x9A, 0x8A), new SKColor(0xB8, 0xE0, 0xD0), new SKColor(0x7A, 0xAE, 0x9C), new SKColor(0x4A, 0x70, 0x64) }, new[] { 0, .3f, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRoundRect(body, 18, 18, en);
            float y = 198, R = 36;
            using (var dial = new SKPaint { IsAntialias = true, Color = cream }) c.DrawCircle(cx, y, R, dial);
            Ticks(c, cx, y, R - 3, -90, 360, 40, 5, ink, .8f);
            for (int q = 0; q < 8; q++) { float a = (q * 45 - 90) * MathF.PI / 180; Label(c, (20 + q * 10).ToString(), cx + MathF.Cos(a) * (R - 15), y + MathF.Sin(a) * (R - 15) + 3, 7, ink); }
            Label(c, "°C", cx, y + 14, 6.5f, ink);
            Needle(c, cx, y, -90 + 360 * Math.Clamp((tc - 20) / 80, 0, .99f) * .9999f, R - 6, 4, 1.4f, new SKColor(0xC0, 0x20, 0x18));
            using (var hub = new SKPaint { IsAntialias = true, Color = new SKColor(0x30, 0x30, 0x30) }) c.DrawCircle(cx, y, 2.5f, hub);
            GlassGlare(c, cx, y, R); using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(0xD8, 0xDC, 0xE4) }) c.DrawCircle(cx, y, R + 1.5f, rim);
            // the pan with weights
            Chrome(c, new SKRect(cx - 4, 120 + sink, cx + 4, 142), 2);
            using (var pan = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 60, 0), new SKPoint(cx + 60, 0), new[] { new SKColor(0x6A, 0x70, 0x7C), new SKColor(0xF4, 0xF6, 0xFA), new SKColor(0x9A, 0xA0, 0xAA), new SKColor(0x4A, 0x50, 0x5A) }, new[] { 0, .3f, .6f, 1 }, SKShaderTileMode.Clamp) }) { using var pp = new SKPath(); pp.MoveTo(cx - 60, 112 + sink); pp.LineTo(cx + 60, 112 + sink); pp.CubicTo(cx + 50, 124 + sink, cx - 50, 124 + sink, cx - 60, 112 + sink); c.DrawPath(pp, pan); c.DrawOval(new SKRect(cx - 60, 108 + sink, cx + 60, 116 + sink), pan); }
            int nw = 1 + (int)(L * 3.99f); for (int q = 0; q < nw; q++) { float wx = cx - 30 + q * 20, wh = 12 + 4 * (q % 2); using var wp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(wx - 7, 0), new SKPoint(wx + 7, 0), new[] { new SKColor(0x6A, 0x46, 0x10), new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x8A, 0x5E, 0x1A) }, null, SKShaderTileMode.Clamp) }; c.DrawRoundRect(new SKRect(wx - 7, 110 + sink - wh, wx + 7, 112 + sink), 2, 2, wp); c.DrawCircle(wx, 108 + sink - wh, 3, wp); }
            break;
        }
        case 72: // rev counter: chrome bezel, black face, red line – the needle is the load
        {
            float y = 172, R = 64;
            using (var face = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, y - 18), R, new[] { new SKColor(0x2A, 0x2C, 0x30), new SKColor(0x08, 0x08, 0x0A) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, R - 6, face);
            using (var red = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, Color = new SKColor(0xD0, 0x20, 0x18) }) { using var ap = new SKPath(); ap.AddArc(new SKRect(cx - R + 14, y - R + 14, cx + R - 14, y + R - 14), -225 + 270 * .8f, 270 * .2f); c.DrawPath(ap, red); }
            Ticks(c, cx, y, R - 10, -225, 270, 40, 4, new SKColor(0xF0, 0xF0, 0xF0), 1);
            for (int q = 0; q <= 10; q++) { float a = (-225 + 27 * q) * MathF.PI / 180; Label(c, q.ToString(), cx + MathF.Cos(a) * (R - 26), y + MathF.Sin(a) * (R - 26) + 4, 10, q >= 8 ? new SKColor(0xFF, 0x50, 0x40) : SKColors.White, Fonts.Exo); }
            Label(c, "x1000 r/min", cx, y + 22, 6.5f, new SKColor(0xA0, 0xA0, 0xA0));
            // a small digital window with the temperature
            var wnd = new SKRect(cx - 18, y + 28, cx + 18, y + 42); using (var wb = new SKPaint { IsAntialias = true, Color = new SKColor(0x10, 0x18, 0x10) }) c.DrawRoundRect(wnd, 2, 2, wb);
            using (var dt = new SKPaint { IsAntialias = true, Typeface = Fonts.Orbitron, TextSize = 9, TextAlign = SKTextAlign.Center, Color = new SKColor(0xFF, 0x9A, 0x30), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 1) }) c.DrawText($"{Math.Round(tc)}°C", cx, wnd.Bottom - 3.5f, dt);
            float rev = Math.Clamp(L + .03f * MathF.Sin(T * 11) + .02f * MathF.Sin(T * 23), 0, 1);
            Needle(c, cx, y, -225 + 270 * rev, R - 12, 14, 2.6f, new SKColor(0xFF, 0x40, 0x20));
            using (var cap = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 2, y - 2), 9, new[] { new SKColor(0x60, 0x64, 0x6C), new SKColor(0x10, 0x10, 0x12) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, 8, cap);
            if (rev > .8f) using (var sl = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0x30, 0x20), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) }) c.DrawCircle(cx + 30, y - 30, 3.5f, sl);
            GlassGlare(c, cx, y, R - 6); BrassRing(c, cx, y, R, 7, true);
            break;
        }
        case 73: // lava lamp: wax blobs rise faster and bigger when it gets hotter
        {
            float top = 102, bot = 258;
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(cx - 40, bot - 6, cx + 40, bot + 8), sh);
            using var glass = new SKPath(); glass.MoveTo(cx - 14, top + 18); glass.LineTo(cx + 14, top + 18); glass.LineTo(cx + 30, 212); glass.LineTo(cx - 30, 212); glass.Close();
            var wax = Palette.Mix(new SKColor(0xFF, 0x40, 0x30), new SKColor(0xFF, 0xA0, 0x20), 1 - tf);
            using (var liq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, top + 18), new SKPoint(0, 212), new[] { new SKColor(0x40, 0x10, 0x40, 230), new SKColor(0x80, 0x20, 0x50, 230) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(glass, liq);
            c.Save(); c.ClipPath(glass, antialias: true);
            using (var bp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 6, 160), 40, new[] { Palette.Mix(wax, SKColors.White, .35), wax }, null, SKShaderTileMode.Clamp) })
            {
                c.DrawOval(new SKRect(cx - 32, 200, cx + 32, 220), bp);
                for (int q = 0; q < 5; q++) { float sp = .04f + .1f * tf, ph = (T * sp + q / 5f) % 1, yy = 206 - ph * 92, rr = 5 + 6 * Hash01(q * 3) + 4 * tf, xx = cx + 8 * MathF.Sin(T * .6f + q * 2) * (1 - ph * .5f); c.DrawOval(new SKRect(xx - rr, yy - rr * (1.2f + .3f * MathF.Sin(T + q)), xx + rr, yy + rr * (1.2f - .3f * MathF.Sin(T + q))), bp); }
            }
            c.Restore();
            using (var gl = new SKPaint { IsAntialias = true, StrokeWidth = 2.5f, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 110) }) c.DrawLine(cx - 12, top + 26, cx - 24, 204, gl);
            using (var glow = new SKPaint { IsAntialias = true, Color = wax.WithAlpha((byte)(40 + 60 * L)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 16) }) c.DrawOval(new SKRect(cx - 40, 130, cx + 40, 220), glow);
            // chrome cap and base
            using (var ch = new SKPaint { IsAntialias = true, Shader = ChromeEnv(new SKRect(cx - 30, top, cx + 30, top + 20)) }) { using var cp = new SKPath(); cp.MoveTo(cx - 6, top); cp.LineTo(cx + 6, top); cp.LineTo(cx + 15, top + 20); cp.LineTo(cx - 15, top + 20); cp.Close(); c.DrawPath(cp, ch); }
            using (var ch2 = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 34, 0), new SKPoint(cx + 34, 0), new[] { new SKColor(0x3A, 0x3E, 0x46), new SKColor(0xF4, 0xF6, 0xFA), new SKColor(0x8A, 0x90, 0x9A), new SKColor(0x2A, 0x2E, 0x36) }, new[] { 0, .3f, .6f, 1 }, SKShaderTileMode.Clamp) }) { using var bp2 = new SKPath(); bp2.MoveTo(cx - 30, 210); bp2.LineTo(cx + 30, 210); bp2.LineTo(cx + 16, 234); bp2.LineTo(cx + 36, bot); bp2.LineTo(cx - 36, bot); bp2.LineTo(cx - 16, 234); bp2.Close(); c.DrawPath(bp2, ch2); }
            Label(c, $"LOAD {Math.Round(L * 100)} %", cx, 250, 7, new SKColor(0x20, 0x22, 0x28));
            break;
        }
        default: // stopwatch: chrome case with a crown, the big hand sweeps, the sub dial counts the temperature
        {
            float y = 180, R = 62;
            Chrome(c, new SKRect(cx - 7, y - R - 14, cx + 7, y - R + 2), 3);
            using (var crown = new SKPaint { IsAntialias = true, Shader = ChromeEnv(new SKRect(cx - 10, y - R - 26, cx + 10, y - R - 12)) }) c.DrawRoundRect(new SKRect(cx - 11, y - R - 26, cx + 11, y - R - 14), 4, 4, crown);
            using (var bow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = new SKColor(0xC8, 0xCC, 0xD4) }) c.DrawOval(new SKRect(cx - 14, y - R - 40, cx + 14, y - R - 18), bow);
            using (var face = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 10, y - 14), R, new[] { SKColors.White, new SKColor(0xF0, 0xEE, 0xE8), new SKColor(0xC8, 0xC6, 0xC0) }, new[] { 0, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, R - 6, face);
            Ticks(c, cx, y, R - 9, -90, 360, 60, 5, ink, .8f);
            for (int q = 1; q <= 12; q++) { float a = (q * 30 - 90) * MathF.PI / 180; Label(c, (q * 5).ToString(), cx + MathF.Cos(a) * (R - 22), y + MathF.Sin(a) * (R - 22) + 3.5f, 8.5f, q % 3 == 0 ? new SKColor(0xB8, 0x24, 0x1C) : ink, Fonts.Exo); }
            // sub dial: temperature
            float sx = cx, sy = y + 22; using (var sd = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = ink }) c.DrawCircle(sx, sy, 13, sd);
            Ticks(c, sx, sy, 12, -225, 270, 8, 2, ink, .6f); Label(c, "°C", sx, sy + 8, 5, ink);
            Needle(c, sx, sy, -225 + 270 * tf, 11, 2, 1.1f, ink);
            // the sweep hand: one turn every few seconds, faster with the load
            float sweep = (T * (30 + 90 * L)) % 360;
            Needle(c, cx, y, sweep - 90, R - 12, 14, 1.6f, new SKColor(0xC0, 0x20, 0x18));
            using (var hub = new SKPaint { IsAntialias = true, Color = new SKColor(0xC0, 0x20, 0x18) }) c.DrawCircle(cx, y, 3.5f, hub);
            GlassGlare(c, cx, y, R - 6); BrassRing(c, cx, y, R, 7, true);
            break;
        }
    }
}
// ---- a lighthouse on a rocky coast across the whole panel (id 74): the beam turns faster with the load
void LighthouseLand(SKCanvas c, float T, double ct, double gt, double cl, double gl)
{
    var r = new SKRect(16, 70, 364, 278); float L = (float)cl, G = (float)gl, tf = (float)Math.Clamp((ct - 20) / 80, 0, 1);
    c.Save(); c.ClipRoundRect(new SKRoundRect(r, 10), antialias: true);
    using (var sky = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, 210), new[] { new SKColor(0x0C, 0x14, 0x28), new SKColor(0x22, 0x34, 0x54), new SKColor(0x4A, 0x5C, 0x78) }, new[] { 0, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRect(r, sky);
    for (int s = 0; s < 34; s++) { using var sp = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(50 + 120 * (.5f + .5f * MathF.Sin(T * 2 + s)))) }; c.DrawCircle(r.Left + Hash01(s * 3) * r.Width, r.Top + Hash01(s * 7 + 1) * 70, .7f, sp); }
    for (int k = 0; k < 3; k++) { float x = r.Left - 80 + ((T * (5 + k * 2) + k * 120) % (r.Width + 160)); using var cp = new SKPaint { IsAntialias = true, Color = new SKColor(0x8A, 0x9A, 0xB4, 40), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10) }; c.DrawOval(new SKRect(x, 96 + k * 14, x + 90, 112 + k * 14), cp); }
    float lx = 110, lampY = 118, sea = 214;
    // the turning beam
    float ang = (T * (30 + 120 * L)) % 360, aR = ang * MathF.PI / 180, reach = 260, spread = .14f;
    float side = MathF.Cos(aR), vis = .35f + .65f * MathF.Abs(side);
    using (var beam = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(lx, lampY), reach, new[] { new SKColor(0xFF, 0xF4, 0xC8, (byte)(150 * vis)), new SKColor(0xFF, 0xF4, 0xC8, 0) }, null, SKShaderTileMode.Clamp), BlendMode = SKBlendMode.Screen })
    { using var bp = new SKPath(); float len = reach * MathF.Abs(side) + 30; bp.MoveTo(lx, lampY); bp.LineTo(lx + side * len, lampY - len * spread - 4); bp.LineTo(lx + side * len, lampY + len * spread * .6f + 4); bp.Close(); c.DrawPath(bp, beam); }
    // sea with moving swell, rougher with the GPU load
    using (var sp = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, sea), new SKPoint(0, r.Bottom), new[] { new SKColor(0x1E, 0x34, 0x4E), new SKColor(0x0A, 0x14, 0x22) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r.Left, sea, r.Width, r.Bottom - sea, sp);
    for (int w = 0; w < 7; w++)
    {
        float yy = sea + 4 + w * 9, amp = (1.5f + 3 * G) * (1 + w * .2f); using var wp = new SKPath(); wp.MoveTo(r.Left, yy);
        for (float x = r.Left; x <= r.Right; x += 5) wp.LineTo(x, yy + amp * MathF.Sin(x * (.05f - w * .004f) + T * (1 + G) + w));
        using var wpp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(0x9A, 0xB8, 0xD8, (byte)(70 - w * 7)) }; c.DrawPath(wp, wpp);
    }
    // moon path on the water
    using (var moon = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xF6, 0xE0), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) }) c.DrawCircle(300, 98, 8, moon);
    for (int q = 0; q < 7; q++) { using var mp = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xF6, 0xE0, (byte)(110 - q * 12)) }; float w2 = 16 - q * 1.6f + 3 * MathF.Sin(T * 2 + q); c.DrawRect(300 - w2 / 2 + 2 * MathF.Sin(T * 1.5f + q), sea + 6 + q * 8, w2, 1.2f, mp); }
    // rocky headland and the tower
    using (var rock = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 180), new SKPoint(0, r.Bottom), new[] { new SKColor(0x3A, 0x36, 0x34), new SKColor(0x12, 0x10, 0x10) }, null, SKShaderTileMode.Clamp) })
    { using var rp = new SKPath(); rp.MoveTo(r.Left, r.Bottom); rp.LineTo(r.Left, 196); rp.CubicTo(50, 186, 80, 190, 96, 194); rp.LineTo(128, 194); rp.CubicTo(150, 198, 170, 214, 190, 232); rp.CubicTo(200, 246, 170, 262, 150, r.Bottom); rp.Close(); c.DrawPath(rp, rock); }
    // surf at the rocks
    for (int q = 0; q < 10; q++) { float ph = (T * .6f + q / 10f) % 1; using var fp = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)((120 + 100 * G) * (1 - ph))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }; c.DrawCircle(160 + q * 4 + 10 * ph, 236 + q * 2.5f - 14 * MathF.Sin(ph * MathF.PI), 2 + 3 * ph, fp); }
    var tw = new SKPath(); tw.MoveTo(lx - 13, 196); tw.LineTo(lx - 8, lampY + 12); tw.LineTo(lx + 8, lampY + 12); tw.LineTo(lx + 13, 196); tw.Close();
    using (var tp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(lx - 13, 0), new SKPoint(lx + 13, 0), new[] { new SKColor(0x8A, 0x8C, 0x90), new SKColor(0xF0, 0xF0, 0xEC), new SKColor(0x6A, 0x6C, 0x70) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(tw, tp);
    c.Save(); c.ClipPath(tw, antialias: true); using (var band = new SKPaint { IsAntialias = true, Color = new SKColor(0xB0, 0x20, 0x1C, 230) }) { c.DrawRect(lx - 14, 140, 28, 12, band); c.DrawRect(lx - 14, 166, 28, 12, band); } c.Restore(); tw.Dispose();
    using (var gal = new SKPaint { IsAntialias = true, Color = new SKColor(0x20, 0x20, 0x22) }) { c.DrawRect(lx - 11, lampY + 10, 22, 3, gal); c.DrawRect(lx - 8, lampY - 12, 16, 3, gal); using var roof = new SKPath(); roof.MoveTo(lx - 9, lampY - 11); roof.LineTo(lx, lampY - 20); roof.LineTo(lx + 9, lampY - 11); roof.Close(); c.DrawPath(roof, gal); }
    using (var lamp = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xF0, 0xB0), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4 + 3 * tf) }) c.DrawRect(lx - 6, lampY - 9, 12, 18, lamp);
    // a lit window in the keeper's house
    using (var house = new SKPaint { IsAntialias = true, Color = new SKColor(0x1A, 0x18, 0x18) }) { c.DrawRect(lx + 16, 182, 26, 14, house); using var rf = new SKPath(); rf.MoveTo(lx + 14, 183); rf.LineTo(lx + 29, 172); rf.LineTo(lx + 44, 183); rf.Close(); c.DrawPath(rf, house); }
    using (var win = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xC0, 0x60), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2) }) c.DrawRect(lx + 26, 186, 6, 5, win);
    c.Restore();
    using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 30) }) c.DrawRoundRect(r, 10, 10, fr);
    var vals = new (string V, string Lb, SKColor Col)[] { ($"{Math.Round(ct)}°", "CPU", new SKColor(0xFF, 0x8A, 0x3A)), ($"{Math.Round(gt)}°", "GPU", new SKColor(0xFF, 0xB0, 0x3A)), ($"{Math.Round(cl * 100)} %", "CPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)), ($"{Math.Round(gl * 100)} %", "GPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)) };
    for (int q = 0; q < 4; q++) { float x = 56 + q * 89; using var vp = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 19, TextAlign = SKTextAlign.Center, Color = SKColors.White }; c.DrawText(vals[q].V, x, 302, vp); using var lp = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 8.5f, TextAlign = SKTextAlign.Center, Color = vals[q].Col }; c.DrawText(vals[q].Lb, x, 315, lp); }
}
// ---- whole-panel scenes (ids 80–85): underwater, city, desert, campfire, planet, cabin
void SceneLand(SKCanvas c, int id, float T, double ct, double gt, double cl, double gl)
{
    var r = new SKRect(16, 70, 364, 278); float L = (float)cl, G = (float)gl, tf = (float)Math.Clamp((ct - 20) / 80, 0, 1), gf = (float)Math.Clamp((gt - 20) / 80, 0, 1);
    c.Save(); c.ClipRoundRect(new SKRoundRect(r, 10), antialias: true);
    SKPaint P(SKColor col, float blur = 0) => new SKPaint { IsAntialias = true, Color = col, MaskFilter = blur > 0 ? SKMaskFilter.CreateBlur(SKBlurStyle.Normal, blur) : null };
    void Grad(SKRect rr, float y0, float y1, SKColor[] cols, float[]? pos = null) { using var p = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, y0), new SKPoint(0, y1), cols, pos, SKShaderTileMode.Clamp) }; c.DrawRect(rr, p); }
    void Stars(int n, float h) { for (int s = 0; s < n; s++) { using var sp = P(SKColors.White.WithAlpha((byte)(50 + 140 * (.5f + .5f * MathF.Sin(T * 2 + s))))); c.DrawCircle(r.Left + Hash01(s * 3) * r.Width, r.Top + Hash01(s * 7 + 1) * h, .7f, sp); } }
    switch (id)
    {
        case 80: // underwater reef: light rays, fish swim faster with the CPU load, bubbles with the GPU load
        {
            Grad(r, r.Top, r.Bottom, new[] { new SKColor(0x2A, 0x9A, 0xC0), new SKColor(0x10, 0x4A, 0x74), new SKColor(0x06, 0x1A, 0x30) }, new[] { 0, .5f, 1 });
            for (int q = 0; q < 6; q++) { float x = r.Left + 30 + q * 60 + 14 * MathF.Sin(T * .4f + q); using var rp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, 240), new[] { new SKColor(255, 255, 255, 60), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) }; using var ray = new SKPath(); ray.MoveTo(x - 6, r.Top); ray.LineTo(x + 6, r.Top); ray.LineTo(x + 30, 240); ray.LineTo(x + 4, 240); ray.Close(); c.DrawPath(ray, rp); }
            // sand and coral
            using (var sand = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 240), new SKPoint(0, r.Bottom), new[] { new SKColor(0xC8, 0xB0, 0x80), new SKColor(0x6A, 0x58, 0x3C) }, null, SKShaderTileMode.Clamp) }) { using var sp = new SKPath(); sp.MoveTo(r.Left, 250); for (float x = r.Left; x <= r.Right; x += 8) sp.LineTo(x, 246 + 4 * MathF.Sin(x * .05f)); sp.LineTo(r.Right, r.Bottom); sp.LineTo(r.Left, r.Bottom); sp.Close(); c.DrawPath(sp, sand); }
            var coralCols = new[] { new SKColor(0xFF, 0x70, 0x60), new SKColor(0xFF, 0xA0, 0x40), new SKColor(0xD0, 0x50, 0xA0), new SKColor(0x50, 0xD0, 0xB0) };
            for (int q = 0; q < 9; q++) { float x = r.Left + 12 + q * 39 + 8 * Hash01(q), h = 20 + 26 * Hash01(q * 3); var cc = coralCols[q % 4]; using var cp = new SKPaint { IsAntialias = true, StrokeWidth = 4, StrokeCap = SKStrokeCap.Round, Style = SKPaintStyle.Stroke, Color = cc }; for (int b = -1; b <= 1; b++) { float sw = 3 * MathF.Sin(T * 1.2f + q + b); using var bp = new SKPath(); bp.MoveTo(x, 250); bp.QuadTo(x + b * 8, 250 - h * .5f, x + b * 12 + sw, 250 - h * (b == 0 ? 1 : .75f)); c.DrawPath(bp, cp); } }
            // fish school
            for (int f = 0; f < 9; f++)
            {
                float sp = 18 + 50 * L, x = r.Left - 20 + ((T * sp * (.8f + .4f * Hash01(f)) + Hash01(f * 5) * 400) % (r.Width + 40)), y = 120 + 90 * Hash01(f * 7) + 6 * MathF.Sin(T * 2 + f), sz = 6 + 5 * Hash01(f * 11);
                var fc = f % 3 == 0 ? new SKColor(0xFF, 0xA0, 0x20) : f % 3 == 1 ? new SKColor(0x40, 0xC8, 0xFF) : new SKColor(0xFF, 0xE0, 0x40);
                using var fp = new SKPath(); fp.MoveTo(x + sz, y); fp.CubicTo(x + sz * .4f, y - sz * .6f, x - sz * .6f, y - sz * .5f, x - sz, y); fp.LineTo(x - sz * 1.6f, y - sz * .5f + MathF.Sin(T * 12 + f) * 1.5f); fp.LineTo(x - sz * 1.6f, y + sz * .5f + MathF.Sin(T * 12 + f) * 1.5f); fp.LineTo(x - sz, y); fp.CubicTo(x - sz * .6f, y + sz * .5f, x + sz * .4f, y + sz * .6f, x + sz, y); fp.Close();
                using var fpp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - sz), new SKPoint(0, y + sz), new[] { Palette.Mix(fc, SKColors.White, .3), fc, Palette.Mix(fc, SKColors.Black, .4) }, null, SKShaderTileMode.Clamp) }; c.DrawPath(fp, fpp);
                using var eye = P(SKColors.Black); c.DrawCircle(x + sz * .5f, y - sz * .1f, 1, eye);
            }
            for (int b = 0; b < 8 + (int)(20 * G); b++) { float ph = (T * .3f + Hash01(b * 3)) % 1, x = r.Left + 20 + Hash01(b * 5) * (r.Width - 40) + 4 * MathF.Sin(T * 3 + b), y = 250 - ph * 190; using var bp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = SKColors.White.WithAlpha((byte)(180 * (1 - ph * .5f))) }; c.DrawCircle(x, y, 1.2f + 2 * Hash01(b), bp); }
            break;
        }
        case 81: // city at night: windows light up with the CPU load, traffic flows with the GPU load
        {
            Grad(r, r.Top, 230, new[] { new SKColor(0x0A, 0x0E, 0x22), new SKColor(0x2A, 0x1E, 0x46), new SKColor(0x6A, 0x30, 0x50) }, new[] { 0, .6f, 1 }); Stars(20, 50);
            using (var moon = P(new SKColor(0xFF, 0xF2, 0xD8))) c.DrawCircle(80, 100, 8, moon);
            for (int layer = 0; layer < 2; layer++)
            {
                float baseY = 236; int nb = layer == 0 ? 14 : 10;
                for (int b = 0; b < nb; b++)
                {
                    float bw = layer == 0 ? 26 : 36, x = r.Left - 6 + b * (r.Width + 12) / nb + (layer == 0 ? 0 : 8), h = (layer == 0 ? 80 : 50) + (layer == 0 ? 70 : 60) * Hash01(b * 7 + layer * 31);
                    var bc = layer == 0 ? new SKColor(0x1A, 0x1C, 0x2C) : new SKColor(0x0C, 0x0E, 0x16);
                    using (var bp = P(bc)) c.DrawRect(x, baseY - h, bw - 3, h, bp);
                    if (layer == 0 && b % 4 == 1) { using var ant = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = bc }; c.DrawLine(x + bw / 2, baseY - h, x + bw / 2, baseY - h - 14, ant); using var bl = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0x30, 0x30, (byte)(255 * (.5f + .5f * MathF.Sin(T * 3 + b)))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2) }; c.DrawCircle(x + bw / 2, baseY - h - 14, 1.5f, bl); }
                    for (int wy = 0; wy < (int)(h / 8) - 1; wy++) for (int wx = 0; wx < (int)(bw / 7); wx++)
                    {
                        float hsh = Hash01(b * 131 + wy * 17 + wx * 7 + layer * 999 + (int)(T * .3f + Hash01(b + wy) * 3)); bool on = hsh < .15f + .7f * L;
                        if (!on) continue; var wc = hsh < .3f ? new SKColor(0xFF, 0xD8, 0x90) : new SKColor(0xC8, 0xE0, 0xFF);
                        using var wp = P(wc.WithAlpha((byte)(layer == 0 ? 150 : 230))); c.DrawRect(x + 3 + wx * 7, baseY - h + 5 + wy * 8, 3, 4, wp);
                    }
                }
            }
            // street with traffic and the river reflection
            using (var st = P(new SKColor(0x10, 0x10, 0x16))) c.DrawRect(r.Left, 236, r.Width, 8, st);
            int cars = 3 + (int)(10 * G); for (int q = 0; q < cars; q++) { float dir = q % 2 == 0 ? 1 : -1, x = dir > 0 ? r.Left + ((T * (40 + 60 * G) + Hash01(q * 3) * 400) % (r.Width + 20)) - 10 : r.Right - ((T * (40 + 60 * G) + Hash01(q * 3) * 400) % (r.Width + 20)) + 10; using var cp = new SKPaint { IsAntialias = true, Color = dir > 0 ? new SKColor(0xFF, 0xF0, 0xC0) : new SKColor(0xFF, 0x30, 0x20), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2) }; c.DrawCircle(x, dir > 0 ? 238 : 242, 1.4f, cp); }
            Grad(new SKRect(r.Left, 244, r.Right, r.Bottom), 244, r.Bottom, new[] { new SKColor(0x1A, 0x1A, 0x30), new SKColor(0x06, 0x06, 0x10) });
            for (int q = 0; q < 40; q++) { float x = r.Left + Hash01(q * 9) * r.Width, y = 248 + Hash01(q * 4) * 26; using var rp = P((Hash01(q) < .5f ? new SKColor(0xFF, 0xD8, 0x90) : new SKColor(0xC8, 0xE0, 0xFF)).WithAlpha((byte)(40 + 80 * L)), 1); c.DrawRect(x + 2 * MathF.Sin(T * 2 + q), y, 6, 1, rp); }
            break;
        }
        case 82: // desert: dunes, a huge sun – the heat shimmer grows with the temperature
        {
            Grad(r, r.Top, 230, new[] { new SKColor(0x4A, 0x7A, 0xC0), new SKColor(0xE8, 0xB0, 0x70), new SKColor(0xFF, 0xD0, 0x90) }, new[] { 0, .7f, 1 });
            float sunY = 150 + 30 * (1 - tf); using (var sun = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(250, sunY), 60, new[] { new SKColor(0xFF, 0xFA, 0xE0), new SKColor(0xFF, 0xC0, 0x60, 120), new SKColor(0xFF, 0x90, 0x40, 0) }, new[] { 0, .35f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(250, sunY, 60, sun);
            for (int d = 0; d < 4; d++)
            {
                float baseY = 196 + d * 22; var dc = new[] { new SKColor(0xD8, 0x9A, 0x58), new SKColor(0xC8, 0x80, 0x40), new SKColor(0xB0, 0x68, 0x30), new SKColor(0x90, 0x50, 0x22) }[d];
                using var dp = new SKPath(); dp.MoveTo(r.Left, r.Bottom); for (float x = r.Left; x <= r.Right + 4; x += 4) dp.LineTo(x, baseY - 16 * MathF.Sin(x * (.016f + d * .004f) + d * 1.7f) - 6 * MathF.Sin(x * .05f + d)); dp.LineTo(r.Right, r.Bottom); dp.Close();
                using var dpp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, 0), new SKPoint(r.Right, 0), new[] { Palette.Mix(dc, SKColors.Black, .35), dc, Palette.Mix(dc, SKColors.White, .15) }, null, SKShaderTileMode.Clamp) }; c.DrawPath(dp, dpp);
            }
            // sand blown off the crests with the CPU load
            for (int q = 0; q < 10 + (int)(30 * L); q++) { float ph = (T * .7f + Hash01(q * 3)) % 1, x = r.Left + Hash01(q * 5) * r.Width + 60 * ph, y = 200 + Hash01(q * 7) * 50 - 10 * ph; using var sp = P(new SKColor(0xF0, 0xD0, 0xA0, (byte)(160 * (1 - ph)))); c.DrawCircle(x, y, .9f, sp); }
            // a camel caravan walking slowly
            for (int q = 0; q < 3; q++) { float x = r.Left + ((T * 6 + q * 22) % (r.Width + 60)) - 30, y = 208 + 2 * MathF.Sin(x * .016f + 1.7f * 0); using var cm = P(new SKColor(0x30, 0x1C, 0x10)); c.DrawOval(new SKRect(x - 8, y - 12, x + 6, y - 5), cm); c.DrawOval(new SKRect(x - 5, y - 16, x + 1, y - 10), cm); using var lg = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = new SKColor(0x30, 0x1C, 0x10) }; float st = 2 * MathF.Sin(T * 4 + q); c.DrawLine(x - 6, y - 6, x - 6 + st, y, lg); c.DrawLine(x + 4, y - 6, x + 4 - st, y, lg); c.DrawLine(x + 5, y - 9, x + 9, y - 15, lg); c.DrawCircle(x + 10, y - 15, 1.6f, cm); }
            // heat shimmer: horizontal waves over the dunes
            for (int q = 0; q < 6; q++) { using var hp = P(new SKColor(255, 240, 220, (byte)(30 + 60 * tf)), 2); float y = 190 + q * 7; using var wp = new SKPath(); wp.MoveTo(r.Left, y); for (float x = r.Left; x <= r.Right; x += 6) wp.LineTo(x, y + (1 + 2 * tf) * MathF.Sin(x * .1f + T * 4 + q)); hp.Style = SKPaintStyle.Stroke; hp.StrokeWidth = 1.2f; c.DrawPath(wp, hp); }
            break;
        }
        case 83: // campfire in the woods: the flames grow with the CPU load, sparks with the GPU load
        {
            Grad(r, r.Top, r.Bottom, new[] { new SKColor(0x06, 0x0A, 0x16), new SKColor(0x10, 0x16, 0x22), new SKColor(0x1A, 0x14, 0x10) }, new[] { 0, .6f, 1 }); Stars(40, 80);
            float fx = 190, fy = 246, fh = 30 + 50 * L;
            using (var glow = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(fx, fy - 20), 160, new[] { new SKColor(0xFF, 0x90, 0x30, (byte)(90 + 80 * L)), new SKColor(0xFF, 0x60, 0x10, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(fx, fy - 20, 160, glow);
            // pine trees lit from below
            for (int q = 0; q < 12; q++) { float x = r.Left + q * 32 + 10 * Hash01(q), h = 70 + 60 * Hash01(q * 3), lit = Math.Clamp(1 - MathF.Abs(x - fx) / 180, 0, 1); var tc = Palette.Mix(new SKColor(0x06, 0x0C, 0x0A), new SKColor(0x5A, 0x30, 0x14), lit * (.4f + .4f * L)); using var tp = P(tc); for (int t2 = 0; t2 < 3; t2++) { using var pp = new SKPath(); float ty = 250 - h + t2 * h * .28f, tw = 10 + t2 * 6 + h * .06f; pp.MoveTo(x, ty); pp.LineTo(x - tw, ty + h * .42f); pp.LineTo(x + tw, ty + h * .42f); pp.Close(); c.DrawPath(pp, tp); } }
            using (var ground = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(fx, fy), 170, new[] { new SKColor(0x6A, 0x3A, 0x18), new SKColor(0x14, 0x0E, 0x0A) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r.Left, 248, r.Width, r.Bottom - 248, ground);
            // stones and logs
            for (int q = 0; q < 8; q++) { float a = q * MathF.PI / 4; using var sp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(fx + MathF.Cos(a) * 28 - 2, fy + MathF.Sin(a) * 7 - 2), 8, new[] { new SKColor(0xA0, 0x80, 0x70), new SKColor(0x30, 0x28, 0x24) }, null, SKShaderTileMode.Clamp) }; c.DrawOval(new SKRect(fx + MathF.Cos(a) * 28 - 7, fy + MathF.Sin(a) * 7 - 4, fx + MathF.Cos(a) * 28 + 7, fy + MathF.Sin(a) * 7 + 4), sp); }
            using (var log = new SKPaint { IsAntialias = true, StrokeWidth = 7, StrokeCap = SKStrokeCap.Round, Color = new SKColor(0x4A, 0x2A, 0x14) }) { c.DrawLine(fx - 22, fy + 2, fx + 18, fy - 8, log); c.DrawLine(fx + 22, fy + 2, fx - 18, fy - 8, log); }
            // flames: layered tongues
            for (int layer = 0; layer < 3; layer++)
            {
                var fc = new[] { new SKColor(0xD0, 0x30, 0x08), new SKColor(0xFF, 0x90, 0x20), new SKColor(0xFF, 0xF0, 0xA0) }[layer]; float sc = 1 - layer * .28f;
                for (int t2 = 0; t2 < 5; t2++)
                {
                    float ox = (t2 - 2) * 8 * sc, hh = fh * sc * (.6f + .4f * MathF.Abs(MathF.Sin(T * (5 + t2) + t2 * 1.7f + layer))) * (t2 == 2 ? 1 : .75f), sw = 4 * MathF.Sin(T * 7 + t2);
                    using var fp = new SKPath(); fp.MoveTo(fx + ox - 8 * sc, fy - 6); fp.CubicTo(fx + ox - 8 * sc, fy - 6 - hh * .4f, fx + ox + sw - 2, fy - 6 - hh * .7f, fx + ox + sw, fy - 6 - hh); fp.CubicTo(fx + ox + sw + 2, fy - 6 - hh * .7f, fx + ox + 8 * sc, fy - 6 - hh * .4f, fx + ox + 8 * sc, fy - 6); fp.Close();
                    using var fpp = new SKPaint { IsAntialias = true, Color = fc.WithAlpha(220), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.5f) }; c.DrawPath(fp, fpp);
                }
            }
            for (int q = 0; q < 6 + (int)(24 * G); q++) { float ph = (T * .6f + Hash01(q * 3)) % 1, x = fx + (Hash01(q * 5) - .5f) * 30 + 20 * MathF.Sin(T * 2 + q) * ph, y = fy - 20 - ph * 150; using var sp = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xC0, 0x50, (byte)(255 * (1 - ph))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 1.5f) }; c.DrawCircle(x, y, 1.1f, sp); }
            break;
        }
        case 84: // a ringed planet with moons: the moons orbit faster with the load, the storm glows with the heat
        {
            Grad(r, r.Top, r.Bottom, new[] { new SKColor(0x04, 0x04, 0x0C), new SKColor(0x0A, 0x0C, 0x1C) }); Stars(70, 210);
            using (var neb = new SKPaint { IsAntialias = true, Color = new SKColor(0x6A, 0x30, 0x90, 60), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 30) }) c.DrawOval(new SKRect(40, 90, 200, 170), neb);
            float px = 190, py = 172, pr = 52;
            void Ring(bool front) { using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 10, Shader = SKShader.CreateLinearGradient(new SKPoint(px - 110, 0), new SKPoint(px + 110, 0), new[] { new SKColor(0xC8, 0xB0, 0x90, 60), new SKColor(0xE8, 0xD8, 0xC0, 200), new SKColor(0xA0, 0x88, 0x70, 140), new SKColor(0xE8, 0xD8, 0xC0, 200), new SKColor(0xC8, 0xB0, 0x90, 60) }, null, SKShaderTileMode.Clamp) }; c.Save(); c.RotateDegrees(-14, px, py); c.ClipRect(front ? new SKRect(px - 140, py, px + 140, py + 60) : new SKRect(px - 140, py - 60, px + 140, py)); c.DrawOval(new SKRect(px - 100, py - 18, px + 100, py + 18), rp); c.Restore(); }
            Ring(false);
            c.Save(); using (var cp = new SKPath()) { cp.AddCircle(px, py, pr); c.ClipPath(cp, antialias: true); }
            for (int b = 0; b < 9; b++) { var bc = new[] { new SKColor(0xD8, 0xB0, 0x80), new SKColor(0xB0, 0x80, 0x50), new SKColor(0xE8, 0xC8, 0x98) }[b % 3]; using var bp = P(bc); float y = py - pr + b * pr * 2 / 9f; using var wp = new SKPath(); wp.MoveTo(px - pr, y); for (float x = px - pr; x <= px + pr; x += 4) wp.LineTo(x, y + 2 * MathF.Sin(x * .1f + T * .5f + b)); wp.LineTo(px + pr, y + pr * 2 / 9f + 2); wp.LineTo(px - pr, y + pr * 2 / 9f + 2); wp.Close(); c.DrawPath(wp, bp); }
            float stormX = px - 12 + ((T * 6) % 40) - 20; using (var storm = new SKPaint { IsAntialias = true, Color = Palette.Mix(new SKColor(0xC0, 0x70, 0x40), new SKColor(0xFF, 0x40, 0x20), tf).WithAlpha(230), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2) }) c.DrawOval(new SKRect(stormX - 10, py + 10, stormX + 10, py + 17), storm);
            using (var shade = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(px - 22, py - 22), pr * 1.6f, new[] { new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 40), new SKColor(0, 0, 0, 220) }, new[] { 0, .5f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(px, py, pr, shade);
            c.Restore();
            Ring(true);
            for (int m = 0; m < 3; m++) { float sp = (.2f + .6f * (m == 2 ? G : L)) * (1 - m * .2f), a = T * sp + m * 2.1f, mr = 76 + m * 22, mx = px + MathF.Cos(a) * mr, my = py + MathF.Sin(a) * mr * .3f - MathF.Cos(a) * mr * .25f * .2f; bool behind = MathF.Sin(a) < 0; if (behind && MathF.Abs(mx - px) < pr) continue; using var mp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(mx - 1.5f, my - 1.5f), 5, new[] { new SKColor(0xF0, 0xF0, 0xF0), new SKColor(0x60, 0x60, 0x68) }, null, SKShaderTileMode.Clamp) }; c.DrawCircle(mx, my, 3.5f + m, mp); }
            break;
        }
        default: // snowy cabin: snow falls, the chimney smokes with the CPU load, the windows glow with the heat
        {
            Grad(r, r.Top, 220, new[] { new SKColor(0x10, 0x18, 0x30), new SKColor(0x30, 0x40, 0x68), new SKColor(0x7A, 0x88, 0xA8) }, new[] { 0, .6f, 1 }); Stars(26, 60);
            void Mtn(float baseY, float amp, float seed, SKColor col) { using var p = new SKPath(); p.MoveTo(r.Left, r.Bottom); for (float x = r.Left; x <= r.Right + 4; x += 4) p.LineTo(x, baseY - amp * MathF.Abs(MathF.Sin(x * .015f + seed)) - 8 * MathF.Sin(x * .07f + seed)); p.LineTo(r.Right, r.Bottom); p.Close(); using var pp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, baseY - amp), new SKPoint(0, baseY + 20), new[] { SKColors.White, col }, null, SKShaderTileMode.Clamp) }; c.DrawPath(p, pp); }
            Mtn(190, 70, .6f, new SKColor(0x5A, 0x6A, 0x8A)); Mtn(214, 40, 2.4f, new SKColor(0x8A, 0x98, 0xB8));
            using (var snow = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 230), new SKPoint(0, r.Bottom), new[] { new SKColor(0xE8, 0xF0, 0xFF), new SKColor(0x9A, 0xAA, 0xC8) }, null, SKShaderTileMode.Clamp) }) { using var sp = new SKPath(); sp.MoveTo(r.Left, 236); sp.CubicTo(120, 226, 240, 240, r.Right, 230); sp.LineTo(r.Right, r.Bottom); sp.LineTo(r.Left, r.Bottom); sp.Close(); c.DrawPath(sp, snow); }
            // pines with snow
            for (int q = 0; q < 8; q++) { float x = q < 4 ? r.Left + 14 + q * 22 : 270 + (q - 4) * 24, h = 30 + 16 * Hash01(q); using var tp = P(new SKColor(0x10, 0x28, 0x20)); using var sp2 = P(new SKColor(0xF0, 0xF6, 0xFF)); for (int t2 = 0; t2 < 3; t2++) { float ty = 236 - h + t2 * h * .3f, tw = 6 + t2 * 3; using var pp = new SKPath(); pp.MoveTo(x, ty); pp.LineTo(x - tw, ty + h * .4f); pp.LineTo(x + tw, ty + h * .4f); pp.Close(); c.DrawPath(pp, tp); c.DrawOval(new SKRect(x - tw * .6f, ty + h * .3f, x + tw * .6f, ty + h * .4f), sp2); } }
            // the log cabin
            float hx = 190, hy = 232;
            using (var wall = new SKPaint { IsAntialias = true, Color = new SKColor(0x5A, 0x34, 0x1C) }) c.DrawRect(hx - 34, hy - 30, 68, 30, wall);
            using (var lg = new SKPaint { IsAntialias = true, StrokeWidth = .8f, Color = new SKColor(0x2A, 0x16, 0x08) }) for (int q = 1; q < 6; q++) c.DrawLine(hx - 34, hy - 30 + q * 5, hx + 34, hy - 30 + q * 5, lg);
            using (var roof = P(new SKColor(0x3A, 0x22, 0x14))) { using var rp = new SKPath(); rp.MoveTo(hx - 42, hy - 28); rp.LineTo(hx, hy - 56); rp.LineTo(hx + 42, hy - 28); rp.Close(); c.DrawPath(rp, roof); }
            using (var rs = P(new SKColor(0xF0, 0xF6, 0xFF))) { using var rp = new SKPath(); rp.MoveTo(hx - 44, hy - 27); rp.LineTo(hx, hy - 58); rp.LineTo(hx + 44, hy - 27); rp.LineTo(hx + 38, hy - 31); rp.LineTo(hx, hy - 52); rp.LineTo(hx - 38, hy - 31); rp.Close(); c.DrawPath(rp, rs); }
            using (var ch = P(new SKColor(0x4A, 0x40, 0x3C))) c.DrawRect(hx + 16, hy - 58, 8, 18, ch);
            var winC = Palette.Mix(new SKColor(0xFF, 0xC0, 0x60), new SKColor(0xFF, 0x70, 0x20), tf);
            using (var wg = new SKPaint { IsAntialias = true, Color = winC.WithAlpha((byte)(60 + 80 * tf)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10) }) c.DrawOval(new SKRect(hx - 40, hy - 26, hx + 40, hy + 12), wg);
            using (var wn = new SKPaint { IsAntialias = true, Color = winC, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 1.5f) }) { c.DrawRect(hx - 24, hy - 22, 12, 10, wn); c.DrawRect(hx + 12, hy - 22, 12, 10, wn); }
            using (var fr = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = new SKColor(0x2A, 0x16, 0x08) }) { c.DrawLine(hx - 18, hy - 22, hx - 18, hy - 12, fr); c.DrawLine(hx + 18, hy - 22, hx + 18, hy - 12, fr); }
            using (var door = P(new SKColor(0x2A, 0x16, 0x08))) c.DrawRect(hx - 5, hy - 16, 10, 16, door);
            for (int q = 0; q < 10; q++) { float ph = (T * (.12f + .2f * L) + q / 10f) % 1; using var sp = P(new SKColor(0xD0, 0xD8, 0xE8, (byte)((60 + 80 * L) * (1 - ph))), 5); c.DrawCircle(hx + 20 + 30 * ph + 6 * MathF.Sin(T + q), hy - 62 - 70 * ph, 4 + 10 * ph, sp); }
            // falling snow, heavier with the GPU load
            for (int q = 0; q < 30 + (int)(60 * G); q++) { float sp = .15f + .1f * Hash01(q * 3), ph = (T * sp + Hash01(q * 5)) % 1, x = r.Left + Hash01(q * 7) * r.Width + 8 * MathF.Sin(T * 1.3f + q), y = r.Top + ph * (r.Height); using var fp = P(SKColors.White.WithAlpha((byte)(160 + 80 * Hash01(q)))); c.DrawCircle(x, y, .8f + 1.2f * Hash01(q * 11), fp); }
            break;
        }
    }
    c.Restore();
    using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 30) }) c.DrawRoundRect(r, 10, 10, fr);
    var vals = new (string V, string Lb, SKColor Col)[] { ($"{Math.Round(ct)}°", "CPU", new SKColor(0xFF, 0x8A, 0x3A)), ($"{Math.Round(gt)}°", "GPU", new SKColor(0xFF, 0xB0, 0x3A)), ($"{Math.Round(cl * 100)} %", "CPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)), ($"{Math.Round(gl * 100)} %", "GPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)) };
    for (int q = 0; q < 4; q++) { float x = 56 + q * 89; using var vp = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 19, TextAlign = SKTextAlign.Center, Color = SKColors.White }; c.DrawText(vals[q].V, x, 302, vp); using var lp = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 8.5f, TextAlign = SKTextAlign.Center, Color = vals[q].Col }; c.DrawText(vals[q].Lb, x, 315, lp); }
}
// ---- Lumen classics redrawn in the realistic style (ids 90–97)
void LumObj(SKCanvas c0, int id, float cx, float T, float L, float tc, SKColor col, int k)
{
    var c = RealCanvas ?? c0; float tf = Math.Clamp((tc - 20) / 80, 0, 1);
    var ink = new SKColor(0x22, 0x1C, 0x14);
    SKPaint P(SKColor cc, float blur = 0, bool solid = false) => new SKPaint { IsAntialias = true, Color = cc, MaskFilter = blur > 0 ? SKMaskFilter.CreateBlur(solid ? SKBlurStyle.Solid : SKBlurStyle.Normal, blur) : null };
    switch (id)
    {
        case 90: // porthole reef: a brass porthole with bolts, a reef behind the thick glass
        {
            float y = 172, R = 62, IR = R - 12;
            c.Save(); using (var cp = new SKPath()) { cp.AddCircle(cx, y, IR); c.ClipPath(cp, antialias: true); }
            using (var w = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - IR), new SKPoint(0, y + IR), new[] { new SKColor(0x40, 0xB0, 0xD0), new SKColor(0x10, 0x50, 0x80), new SKColor(0x06, 0x20, 0x38) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, IR, w);
            for (int q = 0; q < 4; q++) { float x = cx - 30 + q * 20 + 6 * MathF.Sin(T * .5f + q); using var rp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - IR), new SKPoint(0, y + 20), new[] { new SKColor(255, 255, 255, 70), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) }; using var ray = new SKPath(); ray.MoveTo(x - 3, y - IR); ray.LineTo(x + 3, y - IR); ray.LineTo(x + 14, y + 20); ray.LineTo(x + 4, y + 20); ray.Close(); c.DrawPath(ray, rp); }
            using (var sand = P(new SKColor(0xC8, 0xA8, 0x78))) c.DrawOval(new SKRect(cx - IR - 10, y + 26, cx + IR + 10, y + IR + 30), sand);
            var cc2 = new[] { new SKColor(0xFF, 0x70, 0x60), new SKColor(0xFF, 0xA0, 0x40), new SKColor(0xD0, 0x50, 0xA0), new SKColor(0x50, 0xD0, 0xB0) };
            for (int q = 0; q < 6; q++) { float x = cx - 40 + q * 16, h = 14 + 12 * Hash01(q * 3 + k); using var p = new SKPaint { IsAntialias = true, StrokeWidth = 3, StrokeCap = SKStrokeCap.Round, Style = SKPaintStyle.Stroke, Color = cc2[q % 4] }; for (int b = -1; b <= 1; b++) { using var bp = new SKPath(); bp.MoveTo(x, y + 36); bp.QuadTo(x + b * 5, y + 36 - h * .5f, x + b * 8 + 2 * MathF.Sin(T * 1.3f + q + b), y + 36 - h); c.DrawPath(bp, p); } }
            for (int f = 0; f < 5; f++) { float sp = 14 + 40 * L, x = cx - IR - 10 + ((T * sp * (.8f + .4f * Hash01(f + k * 9)) + Hash01(f * 5 + k) * 200) % (IR * 2 + 20)), yy = y - 26 + 44 * Hash01(f * 7 + k) + 4 * MathF.Sin(T * 2 + f), sz = 5 + 3 * Hash01(f * 11); var fc = f % 2 == 0 ? new SKColor(0xFF, 0xA0, 0x20) : new SKColor(0x40, 0xC8, 0xFF); using var fp = new SKPath(); fp.MoveTo(x + sz, yy); fp.QuadTo(x, yy - sz * .7f, x - sz, yy); fp.LineTo(x - sz * 1.6f, yy - sz * .5f); fp.LineTo(x - sz * 1.6f, yy + sz * .5f); fp.LineTo(x - sz, yy); fp.QuadTo(x, yy + sz * .7f, x + sz, yy); fp.Close(); using var fpp = P(fc); c.DrawPath(fp, fpp); }
            for (int b = 0; b < 6 + (int)(10 * tf); b++) { float ph = (T * .4f + Hash01(b * 3 + k)) % 1; using var bp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = SKColors.White.WithAlpha(170) }; c.DrawCircle(cx - 30 + Hash01(b * 5) * 60, y + 30 - ph * 80, 1 + 1.5f * Hash01(b), bp); }
            c.Restore();
            GlassGlare(c, cx, y, IR); BrassRing(c, cx, y, R, 13);
            using (var bolt = new SKPaint { IsAntialias = true, Shader = null }) for (int q = 0; q < 8; q++) { float a = q * MathF.PI / 4 + MathF.PI / 8, bx = cx + MathF.Cos(a) * (R - 6.5f), by = y + MathF.Sin(a) * (R - 6.5f); using var bpp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(bx - 1, by - 1), 4, new[] { new SKColor(0xFF, 0xF0, 0xC0), new SKColor(0x6A, 0x46, 0x10) }, null, SKShaderTileMode.Clamp) }; c.DrawCircle(bx, by, 3.2f, bpp); }
            break;
        }
        case 91: // champagne tower: coupes stacked, the bubbles and the pour follow the load, the fill shows the temperature
        {
            float baseY = 254; int[] rows = { 3, 2, 1 };
            float cw = 30, chh = 34; var champ = new SKColor(0xF4, 0xD8, 0x80);
            for (int rI = 0; rI < 3; rI++) for (int q = 0; q < rows[rI]; q++)
            {
                float x = cx + (q - (rows[rI] - 1) / 2f) * cw, yb = baseY - rI * chh;
                float fill = Math.Clamp(tf * 3 - (2 - rI) * .2f - .1f, .15f, 1);
                using (var stem = new SKPaint { IsAntialias = true, StrokeWidth = 1.8f, Color = new SKColor(255, 255, 255, 140) }) { c.DrawLine(x, yb - 2, x, yb - 16, stem); c.DrawOval(new SKRect(x - 8, yb - 3, x + 8, yb + 1), stem); }
                using var bowl = new SKPath(); bowl.MoveTo(x - 14, yb - 30); bowl.CubicTo(x - 14, yb - 18, x - 6, yb - 16, x, yb - 16); bowl.CubicTo(x + 6, yb - 16, x + 14, yb - 18, x + 14, yb - 30); bowl.Close();
                c.Save(); c.ClipPath(bowl, antialias: true); float lv = yb - 16 - 14 * fill; using (var wine = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lv), new SKPoint(0, yb - 16), new[] { Palette.Mix(champ, SKColors.White, .3), champ, new SKColor(0xC8, 0x98, 0x30) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(x - 15, lv, 30, yb - lv, wine);
                for (int b = 0; b < 4; b++) { float ph = (T * (.6f + 1.4f * L) + b * .25f + q * .3f) % 1; using var bp = P(SKColors.White.WithAlpha((byte)(200 * (1 - ph)))); c.DrawCircle(x - 6 + b * 4, yb - 17 - ph * 12, .8f, bp); }
                c.Restore();
                using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.1f, Color = new SKColor(255, 255, 255, 170) }) { c.DrawPath(bowl, rim); c.DrawOval(new SKRect(x - 14, yb - 32, x + 14, yb - 28), rim); }
                using (var hl = new SKPaint { IsAntialias = true, StrokeWidth = 1.6f, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 150) }) c.DrawLine(x - 10, yb - 27, x - 7, yb - 20, hl);
            }
            // the pour from a bottle neck, stronger with the load
            float topY = baseY - 2 * chh - 30; using (var pour = new SKPaint { IsAntialias = true, StrokeWidth = .8f + 2.4f * L, StrokeCap = SKStrokeCap.Round, Color = champ.WithAlpha(220) }) c.DrawLine(cx + 2, topY - 26, cx, topY, pour);
            using (var neck = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 6, 0), new SKPoint(cx + 10, 0), new[] { new SKColor(0x0A, 0x2A, 0x14), new SKColor(0x3A, 0x7A, 0x44), new SKColor(0x06, 0x18, 0x0C) }, null, SKShaderTileMode.Clamp) }) { c.Save(); c.RotateDegrees(-60, cx + 4, topY - 28); c.DrawRoundRect(new SKRect(cx - 2, topY - 70, cx + 10, topY - 26), 4, 4, neck); using var foil = P(new SKColor(0xD8, 0xB0, 0x50)); c.DrawRect(cx - 2, topY - 70, 12, 14, foil); c.Restore(); }
            break;
        }
        case 92: // plasma globe: lightning tendrils reach the glass, more and brighter with the load
        {
            float y = 168, R = 56;
            using (var bse = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 34, 0), new SKPoint(cx + 34, 0), new[] { new SKColor(0x10, 0x10, 0x14), new SKColor(0x5A, 0x5C, 0x66), new SKColor(0x18, 0x18, 0x1C) }, null, SKShaderTileMode.Clamp) }) { using var bp = new SKPath(); bp.MoveTo(cx - 24, y + R - 6); bp.LineTo(cx + 24, y + R - 6); bp.LineTo(cx + 36, 260); bp.LineTo(cx - 36, 260); bp.Close(); c.DrawPath(bp, bse); }
            using (var inside = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, y), R, new[] { new SKColor(0x40, 0x10, 0x60, 200), new SKColor(0x10, 0x06, 0x20, 220) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, R, inside);
            var pc = Palette.Mix(new SKColor(0xC0, 0x60, 0xFF), new SKColor(0xFF, 0x60, 0xC0), tf);
            int n = 4 + (int)(8 * L);
            for (int q = 0; q < n; q++)
            {
                float a0 = q * MathF.PI * 2 / n + .6f * MathF.Sin(T * .7f + q * 1.3f) + T * .3f, tx = cx + MathF.Cos(a0) * (R - 2), ty = y + MathF.Sin(a0) * (R - 2);
                using var lp = new SKPath(); lp.MoveTo(cx, y); for (int s = 1; s <= 8; s++) { float f = s / 8f; lp.LineTo(cx + (tx - cx) * f + 5 * MathF.Sin(T * 17 + q * 3 + s * 2.1f) * (1 - f * .5f), y + (ty - y) * f + 5 * MathF.Cos(T * 13 + q * 5 + s * 1.7f) * (1 - f * .5f)); }
                using (var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = pc.WithAlpha(90), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }) c.DrawPath(lp, g);
                using (var b = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = Palette.Mix(pc, SKColors.White, .6) }) c.DrawPath(lp, b);
                using (var hit = P(pc.WithAlpha(200), 4)) c.DrawCircle(tx, ty, 4, hit);
            }
            using (var core = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 3, y - 3), 12, new[] { SKColors.White, pc, new SKColor(0x20, 0x08, 0x30) }, new[] { 0, .4f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, 10, core);
            GlassGlare(c, cx, y, R);
            using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(255, 255, 255, 120) }) c.DrawCircle(cx, y, R, rim);
            break;
        }
        case 93: // water wheel: a wooden wheel under a trough, it turns with the load
        {
            float y = 180, R = 52;
            // trough
            using (var tr = P(new SKColor(0x5A, 0x34, 0x18))) c.DrawRect(cx - 70, 110, 66, 8, tr);
            using (var wtr = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 116), new SKPoint(0, y), new[] { new SKColor(0x9A, 0xD0, 0xF0, 230), new SKColor(0x40, 0x90, 0xC8, 180) }, null, SKShaderTileMode.Clamp) }) { using var wp = new SKPath(); wp.MoveTo(cx - 8, 114); wp.CubicTo(cx + 4, 116, cx + 8, 124, cx + 6, 136); wp.LineTo(cx - 2, 136); wp.CubicTo(cx - 2, 124, cx - 6, 120, cx - 14, 118); wp.Close(); c.DrawPath(wp, wtr); }
            for (int q = 0; q < 10; q++) { float ph = (T * (1 + 2 * L) + q / 10f) % 1; using var sp = P(SKColors.White.WithAlpha((byte)(180 * (1 - ph)))); c.DrawCircle(cx - 4 + 4 * MathF.Sin(q), 116 + ph * 20, 1, sp); }
            float rot = T * (20 + 80 * L);
            using (var rimP = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, Color = new SKColor(0x6A, 0x40, 0x1E) }) { c.DrawCircle(cx, y, R, rimP); rimP.StrokeWidth = 4; c.DrawCircle(cx, y, R - 14, rimP); }
            for (int q = 0; q < 12; q++)
            {
                float a = (rot + q * 30) * MathF.PI / 180, ca = MathF.Cos(a), sa = MathF.Sin(a);
                using (var sp = new SKPaint { IsAntialias = true, StrokeWidth = 2.5f, Color = new SKColor(0x5A, 0x34, 0x18) }) c.DrawLine(cx, y, cx + ca * (R - 14), y + sa * (R - 14), sp);
                using var pad = new SKPath(); pad.MoveTo(cx + ca * (R - 16) - sa * 5, y + sa * (R - 16) + ca * 5); pad.LineTo(cx + ca * (R + 6) - sa * 5, y + sa * (R + 6) + ca * 5); pad.LineTo(cx + ca * (R + 6) + sa * 3, y + sa * (R + 6) - ca * 3); pad.LineTo(cx + ca * (R - 16) + sa * 3, y + sa * (R - 16) - ca * 3); pad.Close();
                using (var pp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - R, y - R), new SKPoint(cx + R, y + R), new[] { new SKColor(0xA0, 0x68, 0x38), new SKColor(0x4A, 0x2A, 0x12) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(pad, pp);
            }
            using (var hub = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 2, y - 2), 9, new[] { new SKColor(0x9A, 0x9C, 0xA4), new SKColor(0x2A, 0x2C, 0x30) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, 8, hub);
            // pool below with splash
            using (var pool = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 236), new SKPoint(0, 262), new[] { new SKColor(0x40, 0x90, 0xC8, 220), new SKColor(0x10, 0x30, 0x50, 230) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(cx - 66, 232, cx + 66, 262), pool);
            for (int q = 0; q < 8; q++) { float ph = (T * 1.5f + q / 8f) % 1; using var sp = P(SKColors.White.WithAlpha((byte)(200 * (1 - ph)))); c.DrawCircle(cx + 30 + 20 * ph * (Hash01(q) - .3f), 236 - 16 * MathF.Sin(ph * MathF.PI), 1.3f, sp); }
            using (var post = P(new SKColor(0x3A, 0x22, 0x10))) { c.DrawRect(cx - 4, y, 8, 70, post); }
            break;
        }
        case 94: // marble run: steel balls roll down zigzag rails, faster with the load
        {
            using (var board = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 60, 0), new SKPoint(cx + 60, 0), new[] { new SKColor(0x6A, 0x44, 0x22), new SKColor(0xB0, 0x7A, 0x44), new SKColor(0x5A, 0x38, 0x1A) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(cx - 60, 96, cx + 60, 262), 6, 6, board);
            using (var grain = new SKPaint { IsAntialias = true, StrokeWidth = .6f, Color = new SKColor(0x30, 0x18, 0x08, 70) }) for (int g = 0; g < 14; g++) c.DrawLine(cx - 56 + g * 8.3f, 100, cx - 54 + g * 8.3f, 258, grain);
            var pts = new List<SKPoint>(); for (int z = 0; z < 5; z++) { float yy = 110 + z * 30; bool left = z % 2 == 0; pts.Add(new SKPoint(left ? cx - 48 : cx + 48, yy)); pts.Add(new SKPoint(left ? cx + 44 : cx - 44, yy + 22)); }
            using (var rail = new SKPaint { IsAntialias = true, StrokeWidth = 3, StrokeCap = SKStrokeCap.Round, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 100), new SKPoint(0, 260), new[] { new SKColor(0xE8, 0xEC, 0xF2), new SKColor(0x8A, 0x90, 0x9A) }, null, SKShaderTileMode.Clamp) })
                for (int q = 0; q < pts.Count - 1; q += 2) { c.DrawLine(pts[q].X, pts[q].Y, pts[q + 1].X, pts[q + 1].Y, rail); c.DrawLine(pts[q].X, pts[q].Y + 5, pts[q + 1].X, pts[q + 1].Y + 5, rail); }
            using (var post = P(new SKColor(0x2A, 0x18, 0x0A))) for (int q = 0; q < pts.Count; q++) c.DrawCircle(pts[q].X, pts[q].Y + 2.5f, 2, post);
            // balls: number of balls from the temperature, speed from the load
            int nb = 2 + (int)(4 * tf); float total = pts.Count / 2f;
            for (int b = 0; b < nb; b++)
            {
                float u = (T * (.06f + .2f * L) + b / (float)nb) % 1 * total; int seg = Math.Min((int)u, (int)total - 1); float f = u - seg; var p0 = pts[seg * 2]; var p1 = pts[seg * 2 + 1];
                float bx = p0.X + (p1.X - p0.X) * f, by = p0.Y + (p1.Y - p0.Y) * f - 2;
                using (var sh = P(SKColors.Black.WithAlpha(90), 2)) c.DrawCircle(bx + 2, by + 3, 5, sh);
                ChromeSphere(c, bx, by, 5, col);
            }
            break;
        }
        case 95: // studio mixer: a channel strip – the fader is the load, the VU meter the temperature
        {
            var strip = new SKRect(cx - 40, 96, cx + 40, 262);
            using (var sh = P(SKColors.Black.WithAlpha(170), 6)) c.DrawRoundRect(new SKRect(strip.Left + 3, strip.Top + 6, strip.Right + 3, strip.Bottom + 4), 6, 6, sh);
            using (var al = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(strip.Left, 0), new SKPoint(strip.Right, 0), new[] { new SKColor(0x2A, 0x2C, 0x32), new SKColor(0x4A, 0x4E, 0x56), new SKColor(0x22, 0x24, 0x28) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(strip, 6, 6, al);
            // three knobs
            for (int q = 0; q < 3; q++)
            {
                float ky = 112 + q * 22, kx = cx - 14, ang = -135 + 270 * Hash01(q * 7 + k) * (.6f + .4f * MathF.Sin(T * .3f + q));
                using (var kb = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(kx - 2, ky - 2), 9, new[] { new SKColor(0x6A, 0x6E, 0x78), new SKColor(0x18, 0x1A, 0x1E) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(kx, ky, 8, kb);
                var kc = new[] { new SKColor(0xFF, 0x50, 0x40), new SKColor(0x40, 0xC0, 0xFF), new SKColor(0xFF, 0xD0, 0x40) }[q]; float a = (ang - 90) * MathF.PI / 180; using (var mk = new SKPaint { IsAntialias = true, StrokeWidth = 1.6f, Color = kc }) c.DrawLine(kx, ky, kx + MathF.Cos(a) * 7, ky + MathF.Sin(a) * 7, mk);
                Label(c, new[] { "HI", "MID", "LO" }[q], cx + 12, ky + 3, 7, new SKColor(0xB0, 0xB4, 0xBC));
            }
            // VU LED ladder: temperature, flickering
            int leds = 14, lit = (int)(leds * Math.Clamp(tf + .05f * MathF.Sin(T * 9 + k), 0, 1));
            for (int q = 0; q < leds; q++) { var lc = q < 9 ? new SKColor(0x40, 0xE0, 0x60) : q < 12 ? new SKColor(0xFF, 0xC0, 0x30) : new SKColor(0xFF, 0x40, 0x30); bool on = q < lit; using var lp = new SKPaint { IsAntialias = true, Color = on ? lc : lc.WithAlpha(40), MaskFilter = on ? SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 1.5f) : null }; c.DrawRoundRect(new SKRect(cx + 22, 248 - q * 7, cx + 32, 253 - q * 7), 1, 1, lp); }
            // fader slot and cap
            using (var slot = P(new SKColor(0x08, 0x08, 0x0A))) c.DrawRoundRect(new SKRect(cx - 16, 176, cx - 12, 254), 2, 2, slot);
            using (var sc = new SKPaint { IsAntialias = true, StrokeWidth = .6f, Color = new SKColor(0xB0, 0xB4, 0xBC) }) for (int q = 0; q <= 8; q++) c.DrawLine(cx - 24, 178 + q * 9.5f, cx - 19, 178 + q * 9.5f, sc);
            float fy = 250 - 72 * L;
            using (var cap = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, fy - 7), new SKPoint(0, fy + 7), new[] { new SKColor(0xF0, 0xF2, 0xF6), new SKColor(0x8A, 0x90, 0x9A), new SKColor(0x4A, 0x50, 0x5A) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(cx - 24, fy - 7, cx - 4, fy + 7), 2, 2, cap);
            using (var cl = new SKPaint { IsAntialias = true, StrokeWidth = 1.4f, Color = new SKColor(0x20, 0x20, 0x24) }) c.DrawLine(cx - 22, fy, cx - 6, fy, cl);
            break;
        }
        default: // radar scope: green sweep, blips for each core – the sweep speeds up with the load
        {
            float y = 172, R = 60;
            using (var scr = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, y), R, new[] { new SKColor(0x0A, 0x2A, 0x14), new SKColor(0x02, 0x0C, 0x06) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, R - 6, scr);
            using (var grid = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f, Color = new SKColor(0x40, 0xFF, 0x80, 60) }) { for (int q = 1; q <= 3; q++) c.DrawCircle(cx, y, (R - 6) * q / 3f, grid); c.DrawLine(cx - R + 6, y, cx + R - 6, y, grid); c.DrawLine(cx, y - R + 6, cx, y + R - 6, grid); }
            float sw = (T * (60 + 180 * L)) % 360;
            c.Save(); using (var cp = new SKPath()) { cp.AddCircle(cx, y, R - 6); c.ClipPath(cp, antialias: true); }
            using (var sweep = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(cx, y), new[] { new SKColor(0x40, 0xFF, 0x80, 0), new SKColor(0x40, 0xFF, 0x80, 0), new SKColor(0x40, 0xFF, 0x80, 150) }, new[] { 0, .75f, 1 }, SKMatrix.CreateRotationDegrees(sw, cx, y)) }) c.DrawCircle(cx, y, R - 6, sweep);
            for (int q = 0; q < 8; q++) { float ba = Hash01(q * 7 + k) * 360, br = 10 + Hash01(q * 3 + k) * (R - 20) * (.5f + .5f * tf), age = ((sw - ba) % 360 + 360) % 360 / 360f; using var bp = P(new SKColor(0x80, 0xFF, 0xA0, (byte)(255 * (1 - age))), 2, true); float a = ba * MathF.PI / 180; c.DrawCircle(cx + MathF.Cos(a) * br, y + MathF.Sin(a) * br, 2.2f, bp); }
            c.Restore();
            using (var ln = new SKPaint { IsAntialias = true, StrokeWidth = 1.4f, Color = new SKColor(0xA0, 0xFF, 0xC0) }) { float a = sw * MathF.PI / 180; c.DrawLine(cx, y, cx + MathF.Cos(a) * (R - 6), y + MathF.Sin(a) * (R - 6), ln); }
            Label(c, $"{Math.Round(tc)}°C", cx, y + R - 18, 8, new SKColor(0x80, 0xFF, 0xA0), Fonts.Orbitron);
            GlassGlare(c, cx, y, R - 6); BrassRing(c, cx, y, R, 8, true);
            using (var bolt = new SKPaint { IsAntialias = true, Color = new SKColor(0x30, 0x32, 0x38) }) for (int q = 0; q < 4; q++) { float a = q * MathF.PI / 2 + MathF.PI / 4; c.DrawCircle(cx + MathF.Cos(a) * (R - 3.5f), y + MathF.Sin(a) * (R - 3.5f), 2, bolt); }
            break;
        }
    }
}
// ---- Tokyo neon street across the whole panel (id 97): signs flicker on with the load, rain on the street
void TokyoLand(SKCanvas c, float T, double ct, double gt, double cl, double gl)
{
    var r = new SKRect(16, 70, 364, 278); float L = (float)cl, G = (float)gl, tf = (float)Math.Clamp((ct - 20) / 80, 0, 1);
    SKPaint P(SKColor cc, float blur = 0) => new SKPaint { IsAntialias = true, Color = cc, MaskFilter = blur > 0 ? SKMaskFilter.CreateBlur(SKBlurStyle.Normal, blur) : null };
    c.Save(); c.ClipRoundRect(new SKRoundRect(r, 10), antialias: true);
    using (var sky = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, 230), new[] { new SKColor(0x08, 0x06, 0x14), new SKColor(0x2A, 0x10, 0x3A) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r, sky);
    // two rows of buildings narrowing to a vanishing point
    float vx = 190, vy = 190;
    using (var lw = new SKPaint { IsAntialias = true, Color = new SKColor(0x12, 0x10, 0x1C) }) { using var p = new SKPath(); p.MoveTo(r.Left, r.Top); p.LineTo(vx - 30, vy - 40); p.LineTo(vx - 30, vy + 30); p.LineTo(r.Left, r.Bottom); p.Close(); c.DrawPath(p, lw); using var p2 = new SKPath(); p2.MoveTo(r.Right, r.Top); p2.LineTo(vx + 30, vy - 40); p2.LineTo(vx + 30, vy + 30); p2.LineTo(r.Right, r.Bottom); p2.Close(); c.DrawPath(p2, lw); }
    using (var far = new SKPaint { IsAntialias = true, Color = new SKColor(0x1A, 0x14, 0x2A) }) c.DrawRect(vx - 30, vy - 40, 60, 70, far);
    // vertical neon signs on both sides
    var neon = new[] { new SKColor(0xFF, 0x30, 0x80), new SKColor(0x30, 0xE0, 0xFF), new SKColor(0xFF, 0xB0, 0x30), new SKColor(0x90, 0x50, 0xFF), new SKColor(0x40, 0xFF, 0x90) };
    string[] words = { "NEMESIS", "SENTINEL", "CPU", "GPU", "24/7", "RAMEN", "BAR", "HOTEL" };
    for (int s = 0; s < 8; s++)
    {
        bool left = s % 2 == 0; float depth = (s / 2) / 4f, x = left ? r.Left + 14 + depth * 120 : r.Right - 14 - depth * 120, h = 90 * (1 - depth * .6f), w = 16 * (1 - depth * .5f), y0 = 92 + depth * 40;
        bool on = Hash01(s * 13 + (int)(T * 2.5f)) < .5f + .5f * L || s < 2; float flick = on ? (.8f + .2f * MathF.Sin(T * 40 + s)) : .15f;
        var nc = neon[s % neon.Length];
        using (var box = P(new SKColor(0x10, 0x08, 0x14))) c.DrawRect(x - w / 2, y0, w, h, box);
        using (var glow = P(nc.WithAlpha((byte)(120 * flick)), 8)) c.DrawRect(x - w / 2 - 3, y0 - 3, w + 6, h + 6, glow);
        using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, Color = nc.WithAlpha((byte)(255 * flick)) }) c.DrawRect(x - w / 2, y0, w, h, fr);
        string word = words[s]; float ls = h / (word.Length + 1);
        for (int ch = 0; ch < word.Length; ch++) { using var tp = new SKPaint { IsAntialias = true, Typeface = Fonts.Orbitron, TextSize = Math.Min(w * .7f, ls * .9f), TextAlign = SKTextAlign.Center, Color = Palette.Mix(nc, SKColors.White, .5).WithAlpha((byte)(255 * flick)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 1.2f) }; c.DrawText(word[ch].ToString(), x, y0 + ls * (ch + 1) + 2, tp); }
    }
    // wet street with reflections
    using (var st = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, vy + 30), new SKPoint(0, r.Bottom), new[] { new SKColor(0x14, 0x10, 0x1E), new SKColor(0x06, 0x04, 0x0A) }, null, SKShaderTileMode.Clamp) }) { using var sp = new SKPath(); sp.MoveTo(vx - 30, vy + 30); sp.LineTo(vx + 30, vy + 30); sp.LineTo(r.Right - 30, r.Bottom); sp.LineTo(r.Left + 30, r.Bottom); sp.Close(); c.DrawPath(sp, st); }
    for (int s = 0; s < 8; s++) { bool left = s % 2 == 0; float depth = (s / 2) / 4f, x = left ? r.Left + 50 + depth * 90 : r.Right - 50 - depth * 90; var nc = neon[s % neon.Length]; for (int q = 0; q < 5; q++) { using var rp = P(nc.WithAlpha((byte)(70 - q * 12)), 1.5f); c.DrawRect(x - 6 + 3 * MathF.Sin(T * 2 + q + s), 240 + q * 7, 12 - q, 1.5f, rp); } }
    // rain, heavier with the GPU load
    using (var rain = new SKPaint { IsAntialias = true, StrokeWidth = .7f, Color = new SKColor(0xC0, 0xC8, 0xE0, 110) }) for (int q = 0; q < 30 + (int)(70 * G); q++) { float ph = (T * (1.4f + .4f * Hash01(q)) + Hash01(q * 3)) % 1, x = r.Left + Hash01(q * 7) * r.Width, y = r.Top + ph * r.Height; c.DrawLine(x, y, x - 2, y + 8, rain); }
    // a figure with an umbrella walking
    float px = r.Left + ((T * 8) % (r.Width + 40)) - 20; using (var fig = P(new SKColor(0x04, 0x02, 0x06))) { c.DrawRect(px - 2, 238, 4, 16, fig); using var um = new SKPath(); um.AddArc(new SKRect(px - 10, 228, px + 10, 244), 180, 180); c.DrawPath(um, fig); }
    c.Restore();
    using (var fr2 = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 30) }) c.DrawRoundRect(r, 10, 10, fr2);
    var vals = new (string V, string Lb, SKColor Col)[] { ($"{Math.Round(ct)}°", "CPU", new SKColor(0xFF, 0x8A, 0x3A)), ($"{Math.Round(gt)}°", "GPU", new SKColor(0xFF, 0xB0, 0x3A)), ($"{Math.Round(cl * 100)} %", "CPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)), ($"{Math.Round(gl * 100)} %", "GPU LOAD", new SKColor(0xA0, 0xA8, 0xB4)) };
    for (int q = 0; q < 4; q++) { float x = 56 + q * 89; using var vp = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 19, TextAlign = SKTextAlign.Center, Color = SKColors.White }; c.DrawText(vals[q].V, x, 302, vp); using var lp = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 8.5f, TextAlign = SKTextAlign.Center, Color = vals[q].Col }; c.DrawText(vals[q].Lb, x, 315, lp); }
}
// a chrome plinth with a glowing ring, like Chrome Spheres
void Plinth(SKCanvas c, float cx, float y, SKColor col)
{
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(cx - 52, y + 10, cx + 52, y + 26), sh);
    using (var side = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 52, 0), new SKPoint(cx + 52, 0), new[] { new SKColor(0x30, 0x34, 0x3C), new SKColor(0xB8, 0xC0, 0xCC), new SKColor(0x22, 0x26, 0x2E) }, null, SKShaderTileMode.Clamp) }) { c.DrawRect(cx - 52, y, 104, 12, side); c.DrawOval(new SKRect(cx - 52, y + 6, cx + 52, y + 18), side); }
    using (var top = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - 8), new SKPoint(0, y + 8), new[] { new SKColor(0x5A, 0x60, 0x6C), new SKColor(0x1A, 0x1C, 0x22) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(cx - 52, y - 8, cx + 52, y + 8), top);
    using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = col, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3) }) c.DrawOval(new SKRect(cx - 38, y - 5, cx + 38, y + 5), ring);
}
// the new top part, drawn in the sidebar's own 380×1080 space over the hero panel
// values that step to a new level every two bars (so the designs react), with a smooth glide
float premTarget(int step, int k) => new[] { .12f, .38f, .62f, .92f, .5f, .78f }[(int)(Hash01(step * 7 + k * 3) * 6) % 6];
int stepB = int.TryParse(Environment.GetEnvironmentVariable("STEPBEATS"), out var sbv) ? sbv : 8; bool springV = Environment.GetEnvironmentVariable("SPRING") != null;
float premJump(float T, int k) { int b = BeatAt(T); if (b < 0) return 9; int st = b / stepB; return T - beats[st * stepB]; }
float premLoad(float T, int k) { int b = Math.Max(0, BeatAt(T)), st = b / stepB; float since = T - beats[st * stepB], from = premTarget(st - 1, k), to = premTarget(st, k); return from + (to - from) * (springV ? (float)ReadoutBlend.Spring(since / .8f) : Ease(Clamp01(since / .5f))) + .03f * MathF.Sin(T * 2 + k); }
void PremiumHero(SKCanvas c, int id, float T, double ct, double gt, double cl, double gl)
{
    var panel = new SKRect(8, 60, 372, 326);
    using (var pb = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, panel.Top), new SKPoint(0, panel.Bottom), new[] { new SKColor(0x17, 0x18, 0x1E), new SKColor(0x0C, 0x0D, 0x11) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(panel, 14, 14, pb);
    using (var pe = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 26) }) c.DrawRoundRect(panel, 14, 14, pe);
    if (id >= 100) { NewIdeas.Draw(c, id, T, ct, gt, cl, gl); return; }
    if (id == 56) { WaterfallLand(c, T, ct, gt, cl, gl); return; }
    if (id == 65) { VolcanoLand(c, T, ct, gt, cl, gl); return; }
    if (id == 74) { LighthouseLand(c, T, ct, gt, cl, gl); return; }
    if (id >= 80 && id <= 85) { SceneLand(c, id, T, ct, gt, cl, gl); return; }
    if (id == 97) { TokyoLand(c, T, ct, gt, cl, gl); return; }
    c.Save(); c.ClipRoundRect(new SKRoundRect(panel, 14), antialias: true);
    for (int k = 0; k < 2; k++)
    {
        float L = (float)(k == 0 ? cl : gl), tc = (float)(k == 0 ? ct : gt), cx = k == 0 ? 100 : 280; var col = TempCol(tc);
        var r = new SKRect(cx - 62, 98, cx + 62, 290);
        using (var dot = new SKPaint { IsAntialias = true, Color = (k == 0 ? new SKColor(0xFF, 0xB0, 0x3A) : new SKColor(0x3A, 0xE0, 0x8A)) }) c.DrawCircle(cx - 70, 80, 4, dot);
        using (var lab = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 13, Color = k == 0 ? new SKColor(0xFF, 0x8A, 0x3A) : new SKColor(0x5A, 0xA8, 0xFF) }) c.DrawText(k == 0 ? "CPU" : "GPU", cx - 60, 85, lab);
        // light from the liquid falls on the panel behind and below
        Blob(c, cx, 230, 120, col, .22f);
        // the object lives: a slow 3D sway, a jelly wobble on the beat and a bounce when its value jumps
        float sinceJump = premJump(T, k), bounce = sinceJump < 1.2f ? MathF.Exp(-sinceJump * 4) * MathF.Sin(sinceJump * 22) : 0, wbo = Wob(T, k);
        c.Save(); c.Translate(cx, 290); c.RotateDegrees(1.6f * MathF.Sin(T * .7f + k * 2)); c.Scale((1 + wbo) * (1 + .05f * bounce), (1 - wbo) * (1 - .05f * bounce)); c.Translate(-cx, -290);
        if (id == 4) { int cyc = Math.Max(0, BeatAt(T)) / 16; float fp = Ease(Clamp01((T - beats[cyc * 16]) / .9f)); c.RotateDegrees(180 * (cyc + fp), cx, 195); }
        switch (id)
        {
            case 0:
            {
                FloorGlow(c, cx, 292, 124, col, .7f);
                ThickGlass(c, r, 22, () =>
                {
                    float baseY = r.Bottom - 46;
                    using (var pool = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, baseY), new SKPoint(0, r.Bottom), new[] { new SKColor(28, 30, 38), new SKColor(2, 2, 4) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r.Left, baseY, r.Width, r.Bottom - baseY, pool);
                    using (var sheen = new SKPaint { IsAntialias = true, Color = col.WithAlpha(90) }) c.DrawOval(new SKRect(r.Left + 10, baseY - 3, r.Right - 10, baseY + 5), sheen);
                    int n = 7;
                    for (int i = 0; i < n; i++)
                    {
                        float mid = 1 - MathF.Abs(i - (n - 1) / 2f) / ((n - 1) / 2f), fx = r.Left + 16 + i * (r.Width - 32) / (n - 1);
                        float hgt = (14 + 110 * L * (.35f + .65f * mid)) * (1 + .05f * MathF.Sin(T * 6 + i * 1.3f)), wdt = 9 + 6 * mid;
                        using var sp = new SKPath(); sp.MoveTo(fx - wdt, baseY + 4); sp.CubicTo(fx - wdt * .45f, baseY - hgt * .3f, fx - 1.5f, baseY - hgt * .8f, fx, baseY - hgt); sp.CubicTo(fx + 1.5f, baseY - hgt * .8f, fx + wdt * .45f, baseY - hgt * .3f, fx + wdt, baseY + 4); sp.Close();
                        using (var body = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(fx - wdt, 0), new SKPoint(fx + wdt, 0), new[] { new SKColor(4, 4, 6), new SKColor(52, 56, 68), new SKColor(8, 8, 10), col.WithAlpha(200) }, new[] { 0, .38f, .7f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(sp, body);
                        using (var hl = new SKPaint { IsAntialias = true, StrokeWidth = 1.2f, Style = SKPaintStyle.Stroke, Color = new SKColor(255, 255, 255, 170) }) c.DrawLine(fx - wdt * .35f, baseY - hgt * .2f, fx - .6f, baseY - hgt * .92f, hl);
                    }
                }, col);
                Num(c, Math.Round(tc).ToString(), cx, 168, 44);
                break;
            }
            case 1:
            {
                FloorGlow(c, cx, 292, 110, col, .8f);
                var res = new SKRect(cx - 46, 112, cx + 46, 272);
                ThickGlass(c, res, 16, () =>
                {
                    float lvl = res.Top + 24 + 3 * MathF.Sin(T * 2.4f + k);
                    using (var liq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lvl), new SKPoint(0, res.Bottom), new[] { col.WithAlpha(235), col.WithAlpha(160), new SKColor(10, 10, 14, 200) }, new[] { 0, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRect(res.Left, lvl, res.Width, res.Bottom - lvl, liq);
                    using (var men = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 120) }) c.DrawOval(new SKRect(res.Left + 4, lvl - 3, res.Right - 4, lvl + 3), men);
                    for (int sw = 0; sw < 5; sw++) { using var vp = new SKPath(); float ph = T * (1 + 3 * L) + sw * 1.25f; vp.AddArc(new SKRect(res.MidX - 30, lvl + 20 + sw * 22, res.MidX + 30, lvl + 34 + sw * 22), ph * 60 % 360, 220); using var vpp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(255, 255, 255, 80) }; c.DrawPath(vp, vpp); }
                    for (int b = 0; b < 7; b++) { float bp = (T * (.3f + L) + b * .14f) % 1; using var bb = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 170) }; c.DrawCircle(res.Left + 14 + (b * 23) % 64, res.Bottom - 10 - bp * (res.Height - 40), 1.5f + b % 3, bb); }
                }, col);
                Chrome(c, new SKRect(res.Left - 5, res.Top - 12, res.Right + 5, res.Top + 2), 4); Chrome(c, new SKRect(res.Left - 5, res.Bottom - 2, res.Right + 5, res.Bottom + 12), 4);
                Num(c, Math.Round(tc).ToString(), cx, 214, 38);
                if (k == 1)
                {
                    // tubes from both reservoirs into a chrome pump in the middle, coolant flowing through
                    float px = 190, py = 200; var cc = TempCol((float)((ct + gt) / 2)); float flowL = (float)((cl + gl) / 2);
                    using var tb = new SKPath(); tb.MoveTo(100, 100); tb.CubicTo(100, 70, 150, 70, px - 14, py - 30); tb.MoveTo(280, 100); tb.CubicTo(280, 70, 230, 70, px + 14, py - 30);
                    tb.MoveTo(px - 14, py + 30); tb.CubicTo(150, 300, 100, 300, 100, 286); tb.MoveTo(px + 14, py + 30); tb.CubicTo(230, 300, 280, 300, 280, 286);
                    using (var tg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 11, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 46) }) c.DrawPath(tb, tg);
                    using (var tf = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, StrokeCap = SKStrokeCap.Round, Color = cc.WithAlpha(230), PathEffect = SKPathEffect.CreateDash(new[] { 10f, 7f }, -T * (30 + 120 * flowL)) }) c.DrawPath(tb, tf);
                    using (var th = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(255, 255, 255, 120) }) c.DrawPath(tb, th);
                    Chrome(c, new SKRect(px - 26, py - 36, px + 26, py + 36), 12);
                    using (var win = new SKPaint { IsAntialias = true, Color = new SKColor(8, 8, 12) }) c.DrawCircle(px, py, 18, win);
                    Blob(c, px, py, 18, cc, .7f);
                    c.Save(); c.RotateDegrees(T * (300 + 1400 * flowL), px, py);
                    using (var imp = new SKPaint { IsAntialias = true, StrokeWidth = 3, StrokeCap = SKStrokeCap.Round, Color = new SKColor(0xE0, 0xE6, 0xEE) }) for (int bl = 0; bl < 6; bl++) { c.RotateDegrees(60, px, py); c.DrawLine(px, py - 3, px + 6, py - 15, imp); }
                    c.Restore();
                    using (var wr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = new SKColor(255, 255, 255, 150) }) c.DrawCircle(px, py, 18, wr);
                }
                break;
            }
            case 2:
            {
                FloorGlow(c, cx, 292, 124, new SKColor(200, 210, 230), .5f);
                ThickGlass(c, r, 22, () =>
                {
                    c.SaveLayer();
                    c.SaveLayer(new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix(new float[] { 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 0, 0, 30, -14 }) });
                    using (var bp = new SKPaint { IsAntialias = true, Color = SKColors.White, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) })
                    {
                        c.DrawRect(r.Left, r.Bottom - 30 - 60 * L, r.Width, 120, bp);
                        for (int i = 0; i < 5; i++) { float ph = T * (.5f + .2f * i) * (.6f + L); c.DrawCircle(r.MidX + 32 * MathF.Sin(ph + i * 2.1f), r.Bottom - 60 - 60 * L - 50 * (.5f + .5f * MathF.Sin(ph * 1.3f + i)), 12 + 4 * (i % 3), bp); }
                    }
                    c.Restore();
                    using (var chrome = new SKPaint { BlendMode = SKBlendMode.SrcIn, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top + 10 * MathF.Sin(T)), new SKPoint(r.Left + 26, r.Top + 46 + 10 * MathF.Sin(T)), new[] { new SKColor(0xFA, 0xFC, 0xFF), new SKColor(0x8A, 0x92, 0xA0), new SKColor(0x16, 0x18, 0x1E), new SKColor(0xB8, 0xC0, 0xCC), new SKColor(0xFF, 0xFF, 0xFF) }, new[] { 0, .3f, .5f, .75f, 1 }, SKShaderTileMode.Mirror) }) c.DrawRect(r, chrome);
                    using (var tint = new SKPaint { BlendMode = SKBlendMode.SrcATop, Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, r.Bottom), new[] { col.WithAlpha(20), col.WithAlpha(90) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r, tint);
                    c.Restore();
                }, new SKColor(220, 228, 240));
                Num(c, Math.Round(tc).ToString(), cx, 168, 44);
                break;
            }
            case 3:
            {
                float cy = 182, R = 60;
                FloorGlow(c, cx, 292, 120, col, .8f);
                Chrome(c, new SKRect(cx - 46, 244, cx + 46, 286), 8, true);
                using (var kn = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = new SKColor(0x5A, 0x3E, 0x10, 160) }) for (int q = 0; q < 16; q++) c.DrawLine(cx - 42 + q * 5.6f, 250, cx - 42 + q * 5.6f, 280, kn);
                Chrome(c, new SKRect(cx - 30, 236, cx + 30, 248), 3);
                using (var sph = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, cy), R, new[] { new SKColor(30, 14, 50, 230), new SKColor(12, 6, 22, 245), new SKColor(40, 30, 70, 250) }, new[] { 0, .85f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, cy, R, sph);
                int bolts = 2 + (int)(L * 8); var rng = new Random((int)(T * 14) * 13 + k * 101);
                for (int b = 0; b < bolts; b++)
                {
                    float ang = (float)(rng.NextDouble() * Math.PI * 2); using var bp2 = new SKPath(); bp2.MoveTo(cx, cy); float px2 = cx, py2 = cy;
                    for (int j = 1; j <= 7; j++) { float f = j / 7f; px2 = cx + MathF.Cos(ang) * R * f * .96f + (float)(rng.NextDouble() - .5) * 9; py2 = cy + MathF.Sin(ang) * R * f * .96f + (float)(rng.NextDouble() - .5) * 9; bp2.LineTo(px2, py2); }
                    using (var gl2 = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = col.WithAlpha(150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }) c.DrawPath(bp2, gl2);
                    using (var core = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.1f, Color = SKColors.White.WithAlpha(235) }) c.DrawPath(bp2, core);
                    Blob(c, px2, py2, 9, col, .8f);
                }
                Blob(c, cx, cy, 22, SKColors.White, .9f); Blob(c, cx, cy, 34, col, .6f);
                using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, StrokeCap = SKStrokeCap.Round, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - R, cy - R), new SKPoint(cx, cy), new[] { new SKColor(255, 255, 255, 200), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) }) { using var arc = new SKPath(); arc.AddArc(new SKRect(cx - R + 8, cy - R + 8, cx + R - 8, cy + R - 8), 200, 70); c.DrawPath(arc, hl); }
                using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, Color = new SKColor(255, 255, 255, 130) }) c.DrawCircle(cx, cy, R, rim);
                Num(c, Math.Round(tc).ToString(), cx, 120, 30);
                break;
            }
            case 10: // tesla coil: copper windings, a torus on top, arcs grow with the load
            {
                FloorGlow(c, cx, 292, 110, col, .8f);
                Chrome(c, new SKRect(cx - 44, 270, cx + 44, 290), 6, true);
                using (var core = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 18, 0), new SKPoint(cx + 18, 0), new[] { new SKColor(0x5A, 0x2E, 0x12), new SKColor(0xE8, 0x9A, 0x5A), new SKColor(0x6A, 0x34, 0x14) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(cx - 16, 160, cx + 16, 272), 4, 4, core);
                using (var wind = new SKPaint { IsAntialias = true, StrokeWidth = 1.4f, Color = new SKColor(0x3A, 0x1C, 0x08, 180) }) for (float y = 162; y < 270; y += 3.2f) c.DrawLine(cx - 16, y, cx + 16, y + 1, wind);
                using (var tor = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 138), new SKPoint(0, 166), new[] { new SKColor(0xF4, 0xF7, 0xFC), new SKColor(0x7A, 0x82, 0x90), new SKColor(0x2A, 0x2E, 0x36), new SKColor(0xC8, 0xCE, 0xD8) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(cx - 44, 140, cx + 44, 166), tor);
                int arcs = 2 + (int)(L * 7); var rng = new Random((int)(T * 16) * 7 + k * 31);
                for (int b = 0; b < arcs; b++)
                {
                    float ang = (float)(rng.NextDouble() * Math.PI * 2), len2 = 30 + 40 * L * (float)rng.NextDouble(); using var ap = new SKPath(); float px = cx + MathF.Cos(ang) * 44, py = 153 + MathF.Sin(ang) * 12; ap.MoveTo(px, py);
                    for (int j = 1; j <= 6; j++) { px += MathF.Cos(ang) * len2 / 6 + (float)(rng.NextDouble() - .5) * 10; py += -len2 / 9 + (float)(rng.NextDouble() - .5) * 10; ap.LineTo(px, py); }
                    using (var g2 = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = new SKColor(150, 140, 255, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }) c.DrawPath(ap, g2);
                    using (var c2 = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.1f, Color = SKColors.White }) c.DrawPath(ap, c2);
                }
                Num(c, Math.Round(tc).ToString(), cx, 228, 30);
                break;
            }
            case 11: // vacuum tube: glass bulb, glowing filament and plates, the glow follows the load
            {
                FloorGlow(c, cx, 292, 110, new SKColor(255, 140, 60), .4f + .6f * L);
                Chrome(c, new SKRect(cx - 40, 262, cx + 40, 290), 6, true);
                for (int pin = 0; pin < 5; pin++) Chrome(c, new SKRect(cx - 30 + pin * 14, 286, cx - 26 + pin * 14, 296), 1);
                var bulb = new SKRect(cx - 46, 104, cx + 46, 266);
                using var bp = new SKPath(); bp.AddRoundRect(new SKRoundRect(bulb, 46, 46));
                using (var gl2 = new SKPaint { IsAntialias = true, Color = new SKColor(255, 160, 80, (byte)(40 + 70 * L)) }) c.DrawPath(bp, gl2);
                using (var plate = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 24, 0), new SKPoint(cx + 24, 0), new[] { new SKColor(0x30, 0x32, 0x38), new SKColor(0x8A, 0x90, 0x9C), new SKColor(0x30, 0x32, 0x38) }, null, SKShaderTileMode.Clamp) }) { c.DrawRect(cx - 26, 150, 10, 90, plate); c.DrawRect(cx + 16, 150, 10, 90, plate); }
                Blob(c, cx, 196, 40, new SKColor(255, 120, 40), .5f + .5f * L); Blob(c, cx, 196, 16, new SKColor(255, 220, 160), .6f + .4f * L);
                using (var fil = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(255, 230, 180) }) { using var fp2 = new SKPath(); fp2.MoveTo(cx - 6, 240); for (int z = 0; z < 8; z++) fp2.LineTo(cx + (z % 2 == 0 ? 6 : -6), 236 - z * 10); c.DrawPath(fp2, fil); }
                using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = new SKColor(255, 255, 255, 140) }) c.DrawPath(bp, rim);
                using (var hl = new SKPaint { IsAntialias = true, StrokeWidth = 4, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 150) }) c.DrawLine(cx - 32, 132, cx - 32, 226, hl);
                Num(c, Math.Round(tc).ToString(), cx, 148, 30);
                break;
            }
            case 12: // prism: a white beam enters a glass prism and fans out into a spectrum, wider with more load
            {
                FloorGlow(c, cx, 292, 120, col, .5f);
                using var pr = new SKPath(); pr.MoveTo(cx, 150); pr.LineTo(cx + 52, 262); pr.LineTo(cx - 52, 262); pr.Close();
                using (var beam = new SKPaint { IsAntialias = true, StrokeWidth = 4, Color = SKColors.White.WithAlpha(230), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3) }) c.DrawLine(cx - 70, 230, cx - 22, 208, beam);
                var spec = new[] { new SKColor(255, 60, 60), new SKColor(255, 170, 40), new SKColor(255, 240, 60), new SKColor(60, 230, 120), new SKColor(60, 150, 255), new SKColor(170, 80, 255) };
                for (int sp = 0; sp < spec.Length; sp++) { float ey = 200 + (sp - 2.5f) * (4 + 9 * L); using var rp = new SKPaint { IsAntialias = true, StrokeWidth = 3 + 2 * L, Color = spec[sp].WithAlpha(210), BlendMode = SKBlendMode.Screen, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2) }; c.DrawLine(cx + 22, 214, cx + 74, ey, rp); }
                using (var gb = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 52, 0), new SKPoint(cx + 52, 0), new[] { new SKColor(255, 255, 255, 60), new SKColor(255, 255, 255, 18), new SKColor(200, 220, 255, 50) }, null, SKShaderTileMode.Clamp) }) c.DrawPath(pr, gb);
                using (var re = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(255, 255, 255, 190) }) c.DrawPath(pr, re);
                Chrome(c, new SKRect(cx - 58, 262, cx + 58, 276), 4);
                Num(c, Math.Round(tc).ToString(), cx, 128, 30);
                break;
            }
            case 13: // mag-lev: a chrome sphere floats over a base, higher when hotter, a glowing ring below
            {
                float hover = 190 - 40 * L + 4 * MathF.Sin(T * 2.2f + k);
                Chrome(c, new SKRect(cx - 56, 262, cx + 56, 290), 10);
                using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = col, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) }) c.DrawOval(new SKRect(cx - 40, 258, cx + 40, 268), ring);
                for (int f = 0; f < 3; f++) { float fp3 = (T * .8f + f / 3f) % 1; using var fl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = col.WithAlpha((byte)(160 * (1 - fp3))) }; c.DrawOval(new SKRect(cx - 40 + 10 * fp3, 262 - (262 - hover - 30) * fp3 - 4, cx + 40 - 10 * fp3, 262 - (262 - hover - 30) * fp3 + 4), fl); }
                using (var sh2 = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(120), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(cx - 28, 256, cx + 28, 266), sh2);
                using (var sph = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 12, hover - 14), 50, new[] { new SKColor(0xFF, 0xFF, 0xFF), new SKColor(0xA8, 0xB0, 0xBE), new SKColor(0x30, 0x34, 0x3C), new SKColor(0x10, 0x12, 0x16) }, new[] { 0, .25f, .7f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, hover, 34, sph);
                using (var refl = new SKPaint { IsAntialias = true, Color = col.WithAlpha(120) }) c.DrawOval(new SKRect(cx - 24, hover + 18, cx + 24, hover + 30), refl);
                Num(c, Math.Round(tc).ToString(), cx, 128, 30);
                break;
            }
            case 14: // neon: the number itself as bent glass neon tubes, flickering on at the start of each bar
            {
                FloorGlow(c, cx, 292, 120, col, .9f);
                using (var plate = new SKPaint { IsAntialias = true, Color = new SKColor(10, 10, 14) }) c.DrawRoundRect(new SKRect(cx - 62, 110, cx + 62, 280), 12, 12, plate);
                using (var scr = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 30) }) foreach (var (qx, qy) in new[] { (-54f, 118f), (54f, 118f), (-54f, 272f), (54f, 272f) }) c.DrawCircle(cx + qx, qy, 3, scr);
                int bb = Math.Max(0, BeatAt(T)); float since2 = T - beats[bb - bb % 4]; float on = since2 < .25f ? ((int)(since2 * 40) % 2 == 0 ? .3f : 1) : 1;
                string v = Math.Round(tc).ToString();
                using (var tube = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 86, TextAlign = SKTextAlign.Center, Style = SKPaintStyle.Stroke, StrokeWidth = 5, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round, Color = col.WithAlpha((byte)(200 * on)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawText(v, cx, 222, tube);
                using (var core = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 86, TextAlign = SKTextAlign.Center, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round, Color = SKColors.White.WithAlpha((byte)(240 * on)) }) c.DrawText(v, cx, 222, core);
                using (var lab2 = new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = 14, TextAlign = SKTextAlign.Center, Color = col.WithAlpha((byte)(200 * on)) }) c.DrawText("°C", cx, 252, lab2);
                break;
            }
            case 15: // champagne flutes: crystal flutes, rising bubbles, the level is the temperature
            {
                FloorGlow(c, cx, 292, 90, col, .6f);
                using var fl = new SKPath(); fl.MoveTo(cx - 34, 104); fl.CubicTo(cx - 34, 170, cx - 18, 210, cx - 4, 220); fl.LineTo(cx - 4, 276); fl.LineTo(cx + 4, 276); fl.LineTo(cx + 4, 220); fl.CubicTo(cx + 18, 210, cx + 34, 170, cx + 34, 104); fl.Close();
                using var bowl = new SKPath(); bowl.MoveTo(cx - 32, 106); bowl.CubicTo(cx - 32, 170, cx - 17, 208, cx, 216); bowl.CubicTo(cx + 17, 208, cx + 32, 170, cx + 32, 106); bowl.Close();
                using (var gb = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 22) }) c.DrawPath(fl, gb);
                c.Save(); c.ClipPath(bowl, antialias: true); float lvl2 = 216 - 104 * Math.Clamp((tc - 20) / 80, .1f, 1);
                using (var lq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lvl2), new SKPoint(0, 216), new[] { col.WithAlpha(230), Palette.Mix(col, new SKColor(255, 220, 120), .4).WithAlpha(230) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(cx - 34, lvl2, 68, 220 - lvl2, lq);
                for (int b = 0; b < 14; b++) { float bp2 = (T * (.4f + .5f * L) + b * .071f) % 1; using var bb2 = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(200 * (1 - bp2 * .5f))) }; c.DrawCircle(cx - 8 + (b * 7) % 16 + 1.5f * MathF.Sin(T * 5 + b), 214 - bp2 * (214 - lvl2), 1 + (b % 3) * .5f, bb2); }
                using (var foam = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(190) }) c.DrawOval(new SKRect(cx - 30, lvl2 - 3, cx + 30, lvl2 + 3), foam);
                c.Restore();
                using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, Color = new SKColor(255, 255, 255, 170) }) c.DrawPath(fl, rim);
                using (var foot = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 60) }) c.DrawOval(new SKRect(cx - 30, 272, cx + 30, 284), foot);
                using (var hl2 = new SKPaint { IsAntialias = true, StrokeWidth = 3, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 160) }) c.DrawLine(cx - 24, 116, cx - 22, 166, hl2);
                Num(c, Math.Round(tc).ToString(), cx, 160, 28);
                break;
            }
            case 16: // hologram: a glass disc projects the value as a turning hologram
            {
                Chrome(c, new SKRect(cx - 50, 268, cx + 50, 286), 8);
                using (var disc = new SKPaint { IsAntialias = true, Color = col.WithAlpha(180), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) }) c.DrawOval(new SKRect(cx - 44, 262, cx + 44, 272), disc);
                using (var cone = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 268), new SKPoint(0, 110), new[] { col.WithAlpha(110), col.WithAlpha(0) }, null, SKShaderTileMode.Clamp) }) { using var cp = new SKPath(); cp.MoveTo(cx - 44, 267); cp.LineTo(cx - 60, 110); cp.LineTo(cx + 60, 110); cp.LineTo(cx + 44, 267); cp.Close(); c.DrawPath(cp, cone); }
                float turn = MathF.Cos(T * 1.3f + k);
                c.Save(); c.Translate(cx, 190); c.Scale(Math.Max(.08f, MathF.Abs(turn)), 1);
                using (var hp = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 64, TextAlign = SKTextAlign.Center, Color = col.WithAlpha(230), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2) }) c.DrawText(Math.Round(tc).ToString(), 0, 18, hp);
                c.Restore();
                using (var scan = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = SKColors.Black.WithAlpha(70) }) for (float y = 140; y < 240; y += 4) c.DrawLine(cx - 60, y + (T * 20) % 4, cx + 60, y + (T * 20) % 4, scan);
                using (var ring2 = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = col.WithAlpha(160) }) c.DrawOval(new SKRect(cx - 54, 228 - 6, cx + 54, 228 + 6), ring2);
                break;
            }
            case 17: // infinity mirror: a tunnel of light rings, deeper with more load
            {
                using (var fr = new SKPaint { IsAntialias = true, Color = new SKColor(8, 8, 12) }) c.DrawRoundRect(new SKRect(cx - 62, 108, cx + 62, 284), 14, 14, fr);
                int rings = 4 + (int)(L * 9); float vx = cx + 6 * MathF.Sin(T * .8f + k), vy = 196 + 4 * MathF.Cos(T * .7f);
                for (int q = rings; q >= 0; q--)
                {
                    float f = MathF.Pow(.78f, q + (T * 1.5f % 1)), w2 = 56 * f, h2 = 80 * f; var rr2 = new SKRect(vx - w2, vy - h2, vx + w2, vy + h2);
                    using (var lp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f * f + .5f, Color = col.WithAlpha((byte)(255 * f)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3 * f) }) c.DrawRoundRect(rr2, 10 * f, 10 * f, lp);
                }
                Chrome(c, new SKRect(cx - 66, 104, cx + 66, 112), 3); Chrome(c, new SKRect(cx - 66, 280, cx + 66, 288), 3);
                Num(c, Math.Round(tc).ToString(), cx, 206, 34);
                break;
            }
            case 20: // chrome waterfall: liquid falls over polished chrome steps, more load – more flow
            {
                Plinth(c, cx, 262, col);
                var steps = new[] { new SKRect(cx - 50, 128, cx + 10, 142), new SKRect(cx - 24, 172, cx + 36, 186), new SKRect(cx - 50, 216, cx + 10, 230) };
                float flow = .35f + .65f * L;
                for (int st2 = 0; st2 < 3; st2++)
                {
                    var sr = steps[st2]; Chrome(c, sr, 5);
                    using (var film = new SKPaint { IsAntialias = true, Color = col.WithAlpha(150) }) c.DrawRoundRect(new SKRect(sr.Left + 4, sr.Top - 3, sr.Right - 4, sr.Top + 2), 2, 2, film);
                    float ex = st2 == 1 ? sr.Left + 4 : sr.Right - 4, ty = st2 < 2 ? steps[st2 + 1].Top - 2 : 254, dir = st2 == 1 ? -1 : 1;
                    using var fall = new SKPath(); fall.MoveTo(ex, sr.Top); fall.CubicTo(ex + dir * 16, sr.Top, ex + dir * 10, ty - 10, ex + dir * 6, ty);
                    using (var wide = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5 + 10 * flow, StrokeCap = SKStrokeCap.Round, Color = col.WithAlpha(110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }) c.DrawPath(fall, wide);
                    using (var core = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2 + 4 * flow, StrokeCap = SKStrokeCap.Round, Color = Palette.Mix(col, SKColors.White, .4).WithAlpha(230), PathEffect = SKPathEffect.CreateDash(new[] { 9f, 5f }, -T * (40 + 90 * flow)) }) c.DrawPath(fall, core);
                    Blob(c, ex + dir * 6, ty, 14, col, .5f);
                }
                using (var mist = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(40), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawOval(new SKRect(cx - 40, 246, cx + 50, 262), mist);
                break;
            }
            case 21: // brass gyro in a glass tank of liquid
            {
                Plinth(c, cx, 262, col);
                var tank = new SKRect(cx - 56, 104, cx + 56, 256);
                ThickGlass(c, tank, 18, () =>
                {
                    float lvl = tank.Bottom - (tank.Height - 20) * Math.Clamp((tc - 20) / 80, .15f, 1);
                    using (var lq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lvl), new SKPoint(0, tank.Bottom), new[] { col.WithAlpha(150), col.WithAlpha(90) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(tank.Left, lvl, tank.Width, tank.Bottom - lvl, lq);
                    using (var men = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 110) }) c.DrawOval(new SKRect(tank.Left + 4, lvl - 2, tank.Right - 4, lvl + 2), men);
                    float gy = 180;
                    for (int ring = 0; ring < 3; ring++)
                    {
                        float ang = T * (.8f + .5f * ring) * (1 + L) + ring * 1.1f, rx = 38 - ring * 8, sx2 = MathF.Abs(MathF.Cos(ang));
                        c.Save(); c.RotateDegrees(ring * 60, cx, gy);
                        using (var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - rx, 0), new SKPoint(cx + rx, 0), new[] { new SKColor(0xFF, 0xE9, 0xA8), new SKColor(0x9A, 0x6A, 0x1E), new SKColor(0xE8, 0xC2, 0x6A) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(cx - rx * Math.Max(.08f, sx2), gy - rx, cx + rx * Math.Max(.08f, sx2), gy + rx), rp);
                        c.Restore();
                    }
                    using (var core = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 4, gy - 4), 14, new[] { SKColors.White, new SKColor(0x8A, 0x92, 0xA0), new SKColor(0x22, 0x26, 0x2E) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, gy, 10, core);
                    for (int b = 0; b < 8; b++) { float bp = (T * (.3f + L * .6f) + b * .125f) % 1; using var bb = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColors.White.WithAlpha(150) }; float by = tank.Bottom - 8 - bp * (tank.Bottom - lvl - 10); if (by > lvl) c.DrawCircle(tank.Left + 12 + (b * 29) % 88, by, 1.5f + b % 3, bb); }
                }, col);
                break;
            }
            case 22: // obsidian monolith with a glass window of liquid
            {
                Plinth(c, cx, 262, col);
                using var mono = new SKPath(); mono.MoveTo(cx - 40, 256); mono.LineTo(cx - 46, 120); mono.LineTo(cx - 10, 100); mono.LineTo(cx + 44, 112); mono.LineTo(cx + 40, 256); mono.Close();
                using (var ob = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 46, 100), new SKPoint(cx + 44, 256), new[] { new SKColor(0x2A, 0x2C, 0x34), new SKColor(0x06, 0x06, 0x09), new SKColor(0x14, 0x15, 0x1A), new SKColor(0x02, 0x02, 0x04) }, new[] { 0, .35f, .6f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(mono, ob);
                using (var facet = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 26) }) { using var fp = new SKPath(); fp.MoveTo(cx - 46, 120); fp.LineTo(cx - 10, 100); fp.LineTo(cx - 2, 140); fp.Close(); c.DrawPath(fp, facet); }
                using (var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, Color = new SKColor(255, 255, 255, 90) }) c.DrawPath(mono, edge);
                var win = new SKRect(cx - 16, 124, cx + 16, 246);
                ThickGlass(c, win, 14, () =>
                {
                    float lvl = win.Bottom - (win.Height - 10) * Math.Clamp((tc - 20) / 80, .1f, 1);
                    using (var lq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lvl), new SKPoint(0, win.Bottom), new[] { Palette.Mix(col, SKColors.White, .3).WithAlpha(255), col.WithAlpha(200) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(win.Left, lvl, win.Width, win.Bottom - lvl, lq);
                    for (int b = 0; b < 6; b++) { float bp = (T * .5f + b / 6f) % 1; using var bb = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(160) }; float by = win.Bottom - 6 - bp * (win.Bottom - lvl - 8); if (by > lvl) c.DrawCircle(win.Left + 9 + (b * 7) % 14, by, 1.4f, bb); }
                }, col);
                Blob(c, cx, 200, 40, col, .3f);
                break;
            }
            case 23: // liquid sphere: a glass sphere with a chrome core, a ring of liquid orbits round it
            {
                Plinth(c, cx, 262, col);
                float cy = 172, R = 58;
                using (var sph = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 18, cy - 22), R * 1.3f, new[] { new SKColor(255, 255, 255, 50), new SKColor(255, 255, 255, 10), new SKColor(255, 255, 255, 34) }, new[] { 0, .7f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, cy, R, sph);
                c.Save(); using (var cp = new SKPath()) { cp.AddCircle(cx, cy, R - 3); c.ClipPath(cp, antialias: true); }
                float lvl = cy + R - 2 * R * Math.Clamp((tc - 20) / 80, .12f, .6f);
                using (var pool = new SKPaint { IsAntialias = true, Color = col.WithAlpha(150) }) c.DrawRect(cx - R, lvl, 2 * R, R * 2, pool);
                using (var men = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 120) }) c.DrawOval(new SKRect(cx - R, lvl - 3, cx + R, lvl + 3), men);
                c.Restore();
                for (int q = 0; q < 26; q++)
                {
                    float ang = T * (1.2f + L * 2) + q * MathF.PI * 2 / 26, x = cx + MathF.Cos(ang) * 38, y = cy + MathF.Sin(ang) * 11; bool front = MathF.Sin(ang) > 0;
                    if (front) continue; using var dp = new SKPaint { IsAntialias = true, Color = col.WithAlpha(150) }; c.DrawCircle(x, y, 3, dp);
                }
                using (var core = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 7, cy - 8), 26, new[] { SKColors.White, new SKColor(0xA8, 0xB0, 0xBE), new SKColor(0x2A, 0x2E, 0x36), new SKColor(0x0E, 0x10, 0x14) }, new[] { 0, .25f, .7f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, cy, 20, core);
                for (int q = 0; q < 26; q++)
                {
                    float ang = T * (1.2f + L * 2) + q * MathF.PI * 2 / 26, x = cx + MathF.Cos(ang) * 38, y = cy + MathF.Sin(ang) * 11; if (MathF.Sin(ang) <= 0) continue;
                    using var dp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x - 1, y - 1), 4, new[] { SKColors.White, col }, null, SKShaderTileMode.Clamp) }; c.DrawCircle(x, y, 3.4f, dp);
                }
                using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 150) }) { using var arc = new SKPath(); arc.AddArc(new SKRect(cx - R + 8, cy - R + 8, cx + R - 8, cy + R - 8), 200, 60); c.DrawPath(arc, hl); }
                using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, Color = new SKColor(255, 255, 255, 140) }) c.DrawCircle(cx, cy, R, rim);
                break;
            }
            case 24: // aurora tank: a glass tank of water, aurora ribbons drift through it
            {
                Plinth(c, cx, 262, col);
                var tank = new SKRect(cx - 56, 104, cx + 56, 256);
                ThickGlass(c, tank, 14, () =>
                {
                    using (var wat = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, tank.Top + 14), new SKPoint(0, tank.Bottom), new[] { new SKColor(20, 40, 60, 140), new SKColor(6, 12, 22, 200) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(tank.Left, tank.Top + 14, tank.Width, tank.Height, wat);
                    var ac = new[] { new SKColor(80, 255, 170), new SKColor(90, 170, 255), new SKColor(190, 100, 255) };
                    for (int rb = 0; rb < 3; rb++)
                    {
                        using var rp = new SKPath(); float baseY = tank.Top + 50 + rb * 34;
                        for (int x = 0; x <= 112; x += 4) { float xx = tank.Left + x, yy = baseY + 12 * MathF.Sin(x * .05f + T * (.8f + .3f * rb) * (1 + L) + rb * 2); if (x == 0) rp.MoveTo(xx, yy); else rp.LineTo(xx, yy); }
                        using (var gp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 16, Color = ac[rb].WithAlpha(70), BlendMode = SKBlendMode.Screen, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 7) }) c.DrawPath(rp, gp);
                        using (var lp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = ac[rb].WithAlpha(220), BlendMode = SKBlendMode.Screen }) c.DrawPath(rp, lp);
                    }
                    for (int b = 0; b < 10; b++) { float bp = (T * .4f + b * .1f) % 1; using var bb = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColors.White.WithAlpha(140) }; c.DrawCircle(tank.Left + 10 + (b * 31) % 92, tank.Bottom - 6 - bp * (tank.Height - 30), 1.4f + b % 3, bb); }
                    using (var men = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 90) }) c.DrawOval(new SKRect(tank.Left + 4, tank.Top + 12, tank.Right - 4, tank.Top + 16), men);
                }, col);
                break;
            }
            case 25: // knob counter: a machined knob with a brass counter in its window, the notch shows the load
            {
                Plinth(c, cx, 262, col);
                float cy = 176, R = 62;
                using (var sh2 = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(160), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawCircle(cx, cy + 6, R, sh2);
                using (var knurl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(cx, cy), new[] { new SKColor(0xE8, 0xEC, 0xF2), new SKColor(0x50, 0x56, 0x60), new SKColor(0xD0, 0xD6, 0xDE), new SKColor(0x40, 0x44, 0x4C), new SKColor(0xE8, 0xEC, 0xF2) }, null) }) c.DrawCircle(cx, cy, R, knurl);
                using (var ridge = new SKPaint { IsAntialias = true, StrokeWidth = 1.2f, Color = new SKColor(0, 0, 0, 90) }) for (int q = 0; q < 72; q++) { float a2 = q * MathF.PI * 2 / 72; c.DrawLine(cx + MathF.Cos(a2) * (R - 6), cy + MathF.Sin(a2) * (R - 6), cx + MathF.Cos(a2) * R, cy + MathF.Sin(a2) * R, ridge); }
                using (var face = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(cx, cy), new[] { new SKColor(0x9A, 0xA2, 0xAE), new SKColor(0x3A, 0x3E, 0x46), new SKColor(0xB8, 0xBE, 0xC8), new SKColor(0x30, 0x34, 0x3C), new SKColor(0x9A, 0xA2, 0xAE) }, null, SKMatrix.CreateRotationDegrees(T * 10, cx, cy)) }) c.DrawCircle(cx, cy, R - 8, face);
                float notch = -135 + 270 * L; using (var np = new SKPaint { IsAntialias = true, StrokeWidth = 4, StrokeCap = SKStrokeCap.Round, Color = col }) { float a2 = notch * MathF.PI / 180 - MathF.PI / 2; c.DrawLine(cx + MathF.Cos(a2) * (R - 22), cy + MathF.Sin(a2) * (R - 22), cx + MathF.Cos(a2) * (R - 12), cy + MathF.Sin(a2) * (R - 12), np); }
                using (var arcP = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, StrokeCap = SKStrokeCap.Round, Color = col.WithAlpha(200) }) { using var ap = new SKPath(); ap.AddArc(new SKRect(cx - R + 14, cy - R + 14, cx + R - 14, cy + R - 14), -225, 270 * L); c.DrawPath(ap, arcP); }
                var wnd = new SKRect(cx - 34, cy - 14, cx + 34, cy + 14);
                using (var wb = new SKPaint { IsAntialias = true, Color = new SKColor(10, 10, 12) }) c.DrawRoundRect(wnd, 4, 4, wb);
                string v2 = Math.Round(tc).ToString("000"); float roll = (T * 2) % 1;
                for (int dg = 0; dg < 3; dg++)
                {
                    var dr = new SKRect(wnd.Left + 3 + dg * 21.5f, wnd.Top + 2, wnd.Left + 22 + dg * 21.5f, wnd.Bottom - 2);
                    using (var drum = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, dr.Top), new SKPoint(0, dr.Bottom), new[] { new SKColor(0x5A, 0x40, 0x14), new SKColor(0xE8, 0xC2, 0x6A), new SKColor(0x5A, 0x40, 0x14) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(dr, drum);
                    using (var dt = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 20, TextAlign = SKTextAlign.Center, Color = new SKColor(0x20, 0x16, 0x06) }) c.DrawText(v2[dg].ToString(), dr.MidX, dr.MidY + 7, dt);
                }
                using (var gl3 = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 40) }) c.DrawRect(wnd.Left, wnd.Top, wnd.Width, wnd.Height / 2, gl3);
                break;
            }
            case 30: case 31: case 32: case 33: case 34: case 35:
                Studio(c, cx, col, () => RealObj(c, id, cx, T, L, tc, col));
                break;
            case 40: case 41: case 42: case 43: case 44: case 45:
                Studio(c, cx, col, () => ChipObj(c, id, cx, T, L, tc, col));
                break;
            case 57:
                Medal(c, cx, T, L, tc, k);
                break;
            case 70: case 71: case 72: case 73: case 75:
                Studio(c, cx, col, () => More2Obj(c, id, cx, T, L, tc, col, k));
                break;
            case 90: case 91: case 92: case 93: case 94: case 95: case 96:
                Studio(c, cx, col, () => LumObj(c, id, cx, T, L, tc, col, k));
                break;
            case 60: case 61: case 62: case 63: case 64:
                Studio(c, cx, col, () => MoreObj(c, id, cx, T, L, tc, col, k));
                break;
            case 50: case 51: case 52: case 53: case 54: case 55:
                Studio(c, cx, col, () => GaugeObj(c, id, cx, T, L, tc, col));
                break;
            default:
            {
                float top = 108, bot = 282, mid = (top + bot) / 2, wdt = 44;
                FloorGlow(c, cx, 292, 130, col, .8f);
                using var hg = new SKPath(); hg.MoveTo(cx - wdt, top); hg.LineTo(cx + wdt, top); hg.CubicTo(cx + wdt, mid - 34, cx + 5, mid - 12, cx + 5, mid); hg.CubicTo(cx + 5, mid + 12, cx + wdt, mid + 34, cx + wdt, bot); hg.LineTo(cx - wdt, bot); hg.CubicTo(cx - wdt, mid + 34, cx - 5, mid + 12, cx - 5, mid); hg.CubicTo(cx - 5, mid - 12, cx - wdt, mid - 34, cx - wdt, top); hg.Close();
                using (var gb = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 18) }) c.DrawPath(hg, gb);
                c.Save(); c.ClipPath(hg, antialias: true);
                float topLvl = top + 8 + (mid - top - 8) * (1 - L), botLvl = bot - (bot - mid - 6) * L;
                using (var lq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, top), new SKPoint(0, bot), new[] { col.WithAlpha(240), col.WithAlpha(170) }, null, SKShaderTileMode.Clamp) }) { c.DrawRect(cx - wdt, topLvl, wdt * 2, mid - topLvl, lq); c.DrawRect(cx - wdt, botLvl, wdt * 2, bot - botLvl, lq); }
                using (var st2 = new SKPaint { IsAntialias = true, StrokeWidth = 2.5f, Color = col, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3) }) c.DrawLine(cx, mid - 4, cx, botLvl, st2);
                Blob(c, cx, botLvl, 26, col, .5f);
                using (var hs = new SKPaint { IsAntialias = true, StrokeWidth = 2.5f, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 160) }) { c.DrawLine(cx - wdt + 10, top + 12, cx - 14, mid - 24, hs); c.DrawLine(cx - 14, mid + 24, cx - wdt + 10, bot - 14, hs); }
                c.Restore();
                using (var rim2 = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, Color = new SKColor(255, 255, 255, 140) }) c.DrawPath(hg, rim2);
                Chrome(c, new SKRect(cx - 58, top - 12, cx + 58, top), 4, true); Chrome(c, new SKRect(cx - 58, bot, cx + 58, bot + 12), 4, true);
                for (int col2 = 0; col2 < 2; col2++) Chrome(c, new SKRect(col2 == 0 ? cx - 56 : cx + 50, top, col2 == 0 ? cx - 50 : cx + 56, bot), 3, true);
                break;
            }
        }
        c.Restore();
        if (id == 4) Num(c, Math.Round(tc).ToString(), cx, 150, 30);
        // reactions on top: splash on a jump, steam when hot, sparks at full load, a soft glow that breathes
        if (sinceJump < 1f && id < 50)
            for (int d = 0; d < 12; d++)
            {
                float vx = (Hash01(d * 13 + k * 7 + (int)(T - sinceJump)) - .5f) * 130, vy = -110 - 90 * Hash01(d * 5 + k), x = cx + vx * sinceJump, y = 150 + vy * sinceJump + 330 * sinceJump * sinceJump;
                if (y > 170) continue;
                using (var dp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x - 1, y - 1), 4, new[] { new SKColor(255, 255, 255, 240), col.WithAlpha(220) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(x, y, 2.2f + 2 * Hash01(d + k), dp);
            }
        if (tc > 72 && id < 50)
            for (int w = 0; w < 5; w++)
            {
                float ph = (T * .45f + w * .2f + k * .1f) % 1, sx = cx - 30 + w * 15 + 8 * MathF.Sin(T * 1.3f + w);
                using (var stp = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, (byte)(70 * (1 - ph) * Clamp01((tc - 72) / 15))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 7) }) c.DrawCircle(sx + 10 * MathF.Sin(ph * 6 + w), 100 - ph * 40, 9 + 12 * ph, stp);
            }
        if (L > .85f && id < 50)
            for (int sp = 0; sp < 8; sp++)
            {
                float ph = (T * 1.6f + sp * .125f) % 1, x = cx - 50 + Hash01(sp * 3 + k + (int)(T * 1.6f)) * 100, y = 270 - ph * 170;
                using (var spp = new SKPaint { IsAntialias = true, Color = new SKColor(255, 210, 120, (byte)(230 * (1 - ph))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2) }) c.DrawCircle(x, y, 1.6f, spp);
            }
        Blob(c, cx, 286, 70, col, .12f + .12f * Pulse(T));
        if (id >= 20 && !(id >= 30)) { } if (id >= 20) { using var vp = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 30, TextAlign = SKTextAlign.Center, Color = SKColors.White }; c.DrawText($"{Math.Round(tc)}°C", cx, 312, vp); }
    }
    c.Restore();
}
// new effects drawn over the real glass cylinders design, in its 380×1080 space
void PremiumFx(SKCanvas c, int id, float T, Readout r)
{
    var gl = new[] { new SKRect(35, 95, 165, 300), new SKRect(215, 95, 345, 300) };
    for (int k = 0; k < 2; k++)
    {
        var g = gl[k]; var h = k == 0 ? r.Cpu! : r.Gpu!; float fill = (float)h.Fill, lvl = g.Bottom - 22 - fill * (g.Height - 40); var col = TempCol((float)h.Temp);
        switch (id)
        {
            case 5: // caustics: dancing light cells in the liquid and on the floor under the glass
            {
                void Cells(SKRect area, bool floor, byte alpha)
                {
                    c.Save(); if (floor) { using var ep = new SKPath(); ep.AddOval(area); c.ClipPath(ep, antialias: true); } else c.ClipRect(area);
                    for (int q = 0; q < 46; q++)
                    {
                        float hx = Hash01(q * 7 + k * 50), hy = Hash01(q * 13 + k * 31), x = area.Left + area.Width * hx + 8 * MathF.Sin(T * 1.7f + q), y = area.Top + area.Height * hy + 5 * MathF.Cos(T * 1.3f + q * 2);
                        float rr = (floor ? 7 : 9) + 4 * MathF.Sin(T * 2 + q), start = (T * 60 + q * 47) % 360;
                        using var arc = new SKPath(); arc.AddArc(new SKRect(x - rr, y - rr * (floor ? .45f : 1), x + rr, y + rr * (floor ? .45f : 1)), start, 110 + 40 * MathF.Sin(T + q));
                        using (var ap = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, alpha), BlendMode = SKBlendMode.Screen }) c.DrawPath(arc, ap);
                        using (var ac = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, StrokeCap = SKStrokeCap.Round, Color = col.WithAlpha((byte)(alpha * .6f)), BlendMode = SKBlendMode.Screen, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2) }) c.DrawPath(arc, ac);
                    }
                    c.Restore();
                }
                Cells(new SKRect(g.Left + 8, lvl + 6, g.Right - 8, g.Bottom - 14), false, 120);
                Cells(new SKRect(g.MidX - 82, g.Bottom - 6, g.MidX + 82, g.Bottom + 26), true, 170);
                break;
            }
            case 6: // splash: on every second beat the liquid jumps and throws droplets
            {
                int bi = BeatAt(T); if (bi < 0) break; int b2 = bi - bi % 2; float st = T - beats[b2]; if (st > 1.1f) break;
                c.Save(); c.ClipRect(new SKRect(g.Left - 20, 60, g.Right + 20, g.Bottom));
                float crown = MathF.Sin(Clamp01(st / .35f) * MathF.PI);
                using (var cr = new SKPaint { IsAntialias = true, Color = col.WithAlpha(220) })
                {
                    using var cpath = new SKPath(); cpath.MoveTo(g.Left + 10, lvl);
                    for (int i = 0; i <= 8; i++) { float xx = g.Left + 10 + i * (g.Width - 20) / 8f; cpath.LineTo(xx, lvl - crown * (i % 2 == 0 ? 6 : 22) * (1 - MathF.Abs(i - 4) / 5f)); }
                    cpath.LineTo(g.Right - 10, lvl + 6); cpath.LineTo(g.Left + 10, lvl + 6); cpath.Close(); c.DrawPath(cpath, cr);
                }
                for (int d = 0; d < 12; d++)
                {
                    float vx = (Hash01(d * 13 + k * 7 + b2) - .5f) * 120, vy = -140 - 120 * Hash01(d * 5 + b2), x = g.MidX + vx * st, y = lvl + vy * st + 420 * st * st;
                    if (y > lvl + 2) continue;
                    using (var dp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x - 1, y - 1), 4, new[] { new SKColor(255, 255, 255, 240), col.WithAlpha(220) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(x, y, 3.5f + 3 * Hash01(d), dp);
                }
                c.Restore();
                break;
            }
            case 7: // drip and ripple
            {
                float period = 1.6f, ph = (T + k * .7f) % period, fallT = .45f;
                if (ph < fallT) { float y = g.Top + 14 + (lvl - g.Top - 14) * (ph / fallT) * (ph / fallT); using (var dp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(g.MidX - 1, y - 2), 5, new[] { new SKColor(255, 255, 255, 240), col.WithAlpha(230) }, null, SKShaderTileMode.Clamp) }) { using var dpath = new SKPath(); dpath.MoveTo(g.MidX, y - 8); dpath.CubicTo(g.MidX + 5, y - 2, g.MidX + 4, y + 4, g.MidX, y + 4); dpath.CubicTo(g.MidX - 4, y + 4, g.MidX - 5, y - 2, g.MidX, y - 8); c.DrawPath(dpath, dp); } }
                else for (int ring = 0; ring < 3; ring++)
                {
                    float rt = ph - fallT - ring * .12f; if (rt < 0) continue; float rw = 6 + rt * 90, ra = Clamp01(1 - rt / .9f);
                    using (var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = new SKColor(255, 255, 255, (byte)(200 * ra)) }) c.DrawOval(new SKRect(g.MidX - Math.Min(rw, g.Width / 2 - 8), lvl - 3, g.MidX + Math.Min(rw, g.Width / 2 - 8), lvl + 3), rp);
                }
                break;
            }
            case 8: // overload crack: glowing cracks grow over the glass while it is too hot
            {
                float grow = .45f + .55f * Clamp01((T % 4.8f) / 1.6f), flick = .75f + .25f * MathF.Sin(T * 23 + k);
                var rng = new Random(77 + k);
                c.Save(); c.ClipRoundRect(new SKRoundRect(g, 18), antialias: true);
                for (int cr2 = 0; cr2 < 7; cr2++)
                {
                    using var cp = new SKPath(); float x = g.Left + 20 + (float)rng.NextDouble() * (g.Width - 40), y = g.Top + 30 + (float)rng.NextDouble() * 60; cp.MoveTo(x, y);
                    int segs = (int)(8 * grow);
                    for (int sgi = 0; sgi < segs; sgi++) { x += (float)(rng.NextDouble() - .5) * 26; y += 8 + (float)rng.NextDouble() * 14; cp.LineTo(x, y); }
                    using (var glw = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 8, Color = new SKColor(255, 200, 60, (byte)(200 * flick)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }) c.DrawPath(cp, glw);
                    using (var crk = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, Color = new SKColor(255, 230, 200, (byte)(240 * flick)) }) c.DrawPath(cp, crk);
                }
                c.Restore();
                break;
            }
            default: // aurora rim
            {
                using var sh = SKShader.CreateSweepGradient(new SKPoint(g.MidX, g.MidY), new[] { new SKColor(80, 255, 180), new SKColor(80, 160, 255), new SKColor(190, 90, 255), new SKColor(255, 120, 200), new SKColor(80, 255, 180) }, null, SKShaderTileMode.Clamp, T * 40 + k * 90, T * 40 + k * 90 + 360);
                using (var glw = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 7, Shader = sh, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawRoundRect(g, 18, 18, glw);
                using (var ln = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.8f, Shader = sh }) c.DrawRoundRect(g, 18, 18, ln);
                break;
            }
        }
    }
}
void PremScene(SKCanvas c, float t, float T)
{
    if (Environment.GetEnvironmentVariable("SPLASHTEST") != null)
    {
        // the real app effects: the CPU value jumps at 20.0 s
        var rj = With(T < 20 ? 45 : 88, 60, .5, .5);
        Sidebar(c, new VitraSettings { Design = Environment.GetEnvironmentVariable("SPLASHTEST") ?? "glass-cylinders" }, rj, T, 160, 200, 2.0f, 1);
        return;
    }
    bool desOnly = args.Contains("--premium-designs"); int per = desOnly ? 8 : 4;
    int bar = Math.Max(0, BeatAt(T) / 4); int id = Math.Clamp((bar - 6) / per, 0, desOnly ? 4 : premList.Length - 1);
    var plist = Environment.GetEnvironmentVariable("PREMLIST")?.Split(',').Select(int.Parse).ToArray();
    if (plist != null) { per = int.Parse(Environment.GetEnvironmentVariable("PREMPER") ?? "2"); id = plist[Math.Clamp((bar - 6) / per, 0, plist.Length - 1)]; }
    int slot = plist != null ? Math.Clamp((bar - 6) / per, 0, plist.Length - 1) : id;
    float u = T - Bar(6 + slot * per), len = Bar(6 + (slot + 1) * per) - Bar(6 + slot * per), a = Clamp01(u / .35f) * Clamp01((len - u) / .3f);
    if (Environment.GetEnvironmentVariable("PREMID") is string pid) id = int.Parse(pid);

    Text(c, id >= 100 ? $"20 NEW IDEAS  {id - 99}/20" : id >= 90 ? "FROM LUMEN – IN THE NEW STYLE" : id >= 80 ? "WHOLE SCENES" : id >= 60 ? "MORE REAL OBJECTS" : id >= 50 ? "REAL INSTRUMENTS" : id >= 40 ? "HARDWARE – LIKE SILICON DIE" : id >= 30 ? "MORE REALISTIC" : id >= 20 ? "IN THE STYLE OF YOUR FAVOURITES" : id >= 10 ? "MORE DESIGN IDEAS" : id < 5 ? $"NEW DESIGNS – PREMIUM DRAFTS  {id + 1}/5" : "NEW EFFECT IDEAS", W / 2, 175, 30, soft, Fonts.Orbitron, a, 8);
    var more = new Dictionary<int, (string Title, string Sub)> { [10] = ("TESLA COIL", "copper coil, chrome torus – arcs grow with the load"), [11] = ("VACUUM TUBE", "a glowing valve – the glow follows the load"), [12] = ("PRISM", "a beam splits into a spectrum – wider with more load"), [13] = ("MAG-LEV", "a chrome sphere floats higher when it gets hotter"), [14] = ("NEON", "the number itself as glass neon tubes"), [15] = ("CHAMPAGNE", "crystal flutes, rising bubbles"), [16] = ("HOLOGRAM", "a glass disc projects the value"), [17] = ("INFINITY MIRROR", "a tunnel of light – deeper with more load"), [20] = ("CHROME WATERFALL", "liquid falls over polished chrome steps"), [21] = ("BRASS GYRO TANK", "a brass gyroscope turns in a tank of liquid"), [22] = ("OBSIDIAN GLASS", "an obsidian monolith with a glass window of liquid"), [23] = ("LIQUID SPHERES", "a glass sphere, a chrome core, liquid orbiting"), [24] = ("AURORA TANK", "aurora ribbons drift through a tank of water"), [25] = ("KNOB COUNTER", "a machined knob with a brass counter"), [30] = ("MERCURY PENDULUM", "a chrome sphere swings over a dish of liquid"), [31] = ("ARMILLARY", "chrome rings turn round a glowing liquid core"), [32] = ("LIQUID CUBE", "a glass cube with chrome edges, the liquid tilts"), [33] = ("BRASS BOILER", "riveted brass, a sight glass, a pressure gauge"), [34] = ("GLASS DROP", "a huge drop of glass filled with liquid"), [35] = ("FLOATING MONOLITH", "obsidian hovering over a rippling pool"), [40] = ("GPU DIE + HBM", "a graphics chip with memory stacks – cores light with the load"), [41] = ("HEATSPREADER", "the metal lid lifts with the load, light spills out"), [42] = ("WAFER", "an iridescent silicon disc – dies light up"), [43] = ("CHIP + COOLER", "heatpipes, a fin stack and a fan that follows the load"), [44] = ("DIE SHOT", "the chip from above – cores light up with the load"), [45] = ("LIQUID CHIP", "a glass water block, coolant flowing through"), [50] = ("MANOMETER", "a brass pressure gauge – the needle trembles"), [51] = ("NIXIE TUBES", "glowing digits in glass, a bar tube for the load"), [52] = ("THERMOMETER", "a glass tube on an engraved brass plate"), [53] = ("PILOT WATCH", "steel case, lume hands – temperature and load"), [54] = ("TAPE REELS", "reels turn faster with the load, a VU needle"), [55] = ("COMPASS", "brass and glass – the needle swings to the load"), [56] = ("WATERFALL LANDSCAPE", "cliffs, pines, a lake – the fall grows with the load"), [57] = ("GOLD MEDAL", "an embossed gold medal on a ribbon, slowly turning"), [60] = ("BAROMETER", "brass dial on carved walnut"), [61] = ("METRONOME", "the pendulum ticks faster with the load"), [62] = ("POCKET WATCH", "an open back – the gears turn with the load"), [63] = ("CHART RECORDER", "a pen writes the temperature on paper"), [64] = ("OIL LAMP", "brass and glass – the flame grows with the load"), [65] = ("VOLCANO", "lava glows with the heat, ash rises with the load"), [70] = ("SHIP TELEGRAPH", "brass – the lever follows the load"), [71] = ("KITCHEN SCALE", "enamel and steel – the pan sinks with the load"), [72] = ("REV COUNTER", "chrome bezel, red line – the needle is the load"), [73] = ("LAVA LAMP", "the wax rises faster when it gets hotter"), [74] = ("LIGHTHOUSE", "a rocky coast at night – the beam turns with the load"), [75] = ("STOPWATCH", "chrome case – the hand sweeps faster with the load"), [80] = ("CORAL REEF", "fish swim faster with the load, bubbles rise"), [81] = ("CITY AT NIGHT", "windows light up with the load, traffic flows"), [82] = ("DESERT", "dunes and a huge sun – the heat shimmer grows"), [83] = ("CAMPFIRE", "the flames grow with the load, sparks fly"), [84] = ("RINGED PLANET", "moons orbit faster with the load"), [85] = ("SNOWY CABIN", "snow falls, the chimney smokes with the load"), [90] = ("PORTHOLE REEF", "a brass porthole, a reef behind thick glass"), [91] = ("CHAMPAGNE TOWER", "coupes fill with the heat, bubbles with the load"), [92] = ("PLASMA GLOBE", "lightning reaches the glass – more with the load"), [93] = ("WATER WHEEL", "a wooden wheel turns with the load"), [94] = ("MARBLE RUN", "steel balls roll faster with the load"), [95] = ("STUDIO MIXER", "the fader is the load, the LEDs the heat"), [96] = ("RADAR", "the sweep speeds up with the load"), [97] = ("TOKYO NEON", "signs flicker on with the load, rain on the street") };
    var it = id < premList.Length ? premList[id] : id >= 100 ? NewIdeas.Info[id] : more[id]; Slam(c, it.Title, W / 2, 275, it.Title.Length > 13 ? 62 : 72, gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    Text(c, it.Sub, W / 2, 345, 30, white, Fonts.Label, Clamp01((u - .2f) / .4f) * a);
    float s0 = 1.24f, sw = 380 * s0, sx = (W - sw) / 2, sy = 400;
    double ct = id == 8 ? 97 : 40 + 52 * IdLoad(T, 0), gt = id == 8 ? 95 : 40 + 52 * IdLoad(T, 1), cl = id == 8 ? .98 : IdLoad(T, 0), glo = id == 8 ? .97 : IdLoad(T, 1);
    if (desOnly) { cl = premLoad(T, 0); glo = premLoad(T, 1); ct = 32 + 64 * cl; gt = 32 + 64 * glo; }
    var r = With(ct, gt, cl, glo); if (id == 8) r.Alarm = "CPU 97 °C";
    c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * a)) });
    Sidebar(c, new VitraSettings { Design = "glass-cylinders" }, r, T, sx, sy, s0, 1);
    c.Save(); c.Translate(sx, sy); c.Scale(s0);
    if (id < 5 || id >= 10) PremiumHero(c, id, T, ct, gt, cl, glo); else PremiumFx(c, id, T, r);
    c.Restore(); c.Restore();
    Text(c, "draft – nothing built in yet", W / 2, H - 110, 28, soft, Fonts.Exo, a, 3);
}
var premScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, (c, t, T) => Intro(c, t * introLen / tTitle, T), 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
    ("p-a", Bar(6), Bar(26), PremScene, .3f, blue), ("p-b", Bar(26), Bar(46), PremScene, .3f, violet),
    ("8-outro", tOutro, tEnd, (c, t, T) => Outro(c, t * outroLen / (tEnd - tOutro), T), 0, gold),
};
// ---------------------------------------------------------------- the 17 drafts in the real renderer (--real-drafts): exactly as the sidebar draws them
var draftIds = Environment.GetEnvironmentVariable("RDLIST") is string rdl ? rdl.Split(',').Select(x => Designs.Get(x)).ToList() : Designs.All.Where(d => d.Id.StartsWith("draft-")).ToList();
void RealDraftScene(SKCanvas c, float t, float T)
{
    int b0 = BeatAt(tDesigns + .01f); float per = (BeatAt(tOutro + .01f) - b0) / (float)draftIds.Count, bf = BeatF(T) - b0;
    int id = Math.Clamp((int)(bf / per), 0, draftIds.Count - 1); float st = BeatT(b0 + (int)MathF.Round(id * per)), en = BeatT(b0 + (int)MathF.Round((id + 1) * per)), u = T - st;
    float a = Clamp01(u / .35f) * Clamp01((en - T) / .3f);
    var d = draftIds[id];
    Text(c, $"{Environment.GetEnvironmentVariable("RDHEAD") ?? "NEW DESIGNS – AS IN THE SIDEBAR"}  {id + 1}/{draftIds.Count}", W / 2, 175, 28, soft, Fonts.Orbitron, Clamp01(u / .3f), 6);
    Slam(c, d.Name.ToUpperInvariant(), W / 2, 275, d.Name.Length > 14 ? 60 : 70, gold, Fonts.Orbitron, u, 5, 2.4f, -6);
    // what was changed on this design (old vs new videos)
    var notes = (Environment.GetEnvironmentVariable("RDNOTES") ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('=', 2)).Where(x => x.Length == 2).ToDictionary(x => x[0], x => x[1]);
    if (notes.TryGetValue(d.Id, out var note)) Text(c, note, W / 2, 338, 30, white, Fonts.Label, Clamp01((u - .15f) / .4f));
    double cl = premLoad(T, 0), gl = premLoad(T, 1); var r = With(32 + 64 * cl, 32 + 64 * gl, cl, gl);
    float s0 = 1.24f, sw = 380 * s0, sx = (W - sw) / 2, sy = 380;
    // the previous design fades out under the new one, like the soft design change in the app
    if (id > 0 && u < .5f) Sidebar(c, new VitraSettings { Design = draftIds[id - 1].Id }, r, T, sx, sy, s0, 1 - Clamp01(u / .5f));
    Sidebar(c, new VitraSettings { Design = d.Id }, r, T, sx, sy, s0, id > 0 ? Clamp01(u / .5f) : a);
    Text(c, "rendered by Sentinel itself – local test, not released", W / 2, H - 110, 26, soft, Fonts.Exo, 1, 2);
}
var rdScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, (c, t, T) => Intro(c, t * introLen / tTitle, T), 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
    ("r-a", tDesigns, Bar(26), RealDraftScene, .3f, blue), ("r-b", Bar(26), tOutro, RealDraftScene, .3f, violet),
    ("8-outro", tOutro, tEnd, (c, t, T) => Outro(c, t * outroLen / (tEnd - tOutro), T), 0, gold),
};
var longScenes = filmScenes[..^1].Concat(new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("p-phone", BeatT(48), BeatT(64), PhoneScene, 1, blue),
    ("e9-effects", tColEnd, args.Contains("--motion-mix") ? BeatT(BeatAt(tColEnd + .01f) + 20 * fxLen) : tOutro, FxScene, 1, new SKColor(255, 90, 60)),
    ("e9b-effects", args.Contains("--motion-mix") ? BeatT(BeatAt(tColEnd + .01f) + 20 * fxLen) : tOutro, tOutro, FxScene, 1, new SKColor(255, 90, 60)), ("8-outro", tOutro, tEnd, (c, t, T) => Outro(c, t * outroLen / (tEnd - tOutro), T), 0, gold),
}).ToArray();

// ---------------------------------------------------------------- "new effects" drafts: 8 effects on real designs, 5 s each
bool fxIdeas2 = args.Contains("--effect-ideas2");
bool fxIdeas3 = args.Contains("--effect-ideas3");
bool fxIdeas = args.Contains("--effect-ideas") || fxIdeas2 || fxIdeas3;
const float ideaLen = 5f;
var ideas = new (string Title, string Sub, string Design)[]
{
    ("BOOT-UP", "the sidebar powers on: scan line, panels, values count up", "3d-mainboard"),
    ("LOAD-SPIKE GLITCH", "the picture glitches when the load jumps to 100 %", "3d-gpu-hbm"),
    ("VALUE RIPPLE", "every change sends a ripple through the glass", "glass-cylinders"),
    ("FROST CREEP", "when the PC is cold, frost grows in from the edges", "3d-cryo-chamber"),
    ("HEAT EMBERS", "when it is hot, embers rise and the air shimmers", "3d-heatpipe-tower"),
    ("ALARM SHAKE", "at 95 °C the sidebar shakes and pulses red", "3d-liquid-fans"),
    ("GLASS SHINE", "a light reflection sweeps over the glass now and then", "lumen-glass-tubes"),
};
if (fxIdeas2) ideas = new (string Title, string Sub, string Design)[]
{
    ("OVERFLOW", "at 100 % the liquid spills over and runs down", "glass-cylinders"),
    ("FOAM CROWN", "under high load the liquid foams up", "3d-lab-flasks"),
    ("CONDENSATION", "cold glass fogs up, droplets run down", "3d-cryo-chamber"),
    ("WATER CAUSTICS", "light dances over the panels like in a pool", "3d-coolant-loop"),
    ("RGB WAVE", "a rainbow wave runs through every bar in sync", "rgb-fans"),
    ("SMOKE WISPS", "when hot, thin smoke curls up from the hardware", "3d-power-phases"),
    ("LIGHT RAYS", "rays of light fan out from the hero with the load", "3d-hologram-fan"),
};
float H01(int i) { uint x = (uint)i * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u; x = (x >> 22) ^ x; return (x & 0xFFFFFF) / (float)0x1000000; }
if (fxIdeas3) ideas = new (string Title, string Sub, string Design)[]
{
    ("TIDAL WAVE", "a wave of water rolls over the sidebar and drains away", "3d-coolant-loop"),
    ("STEAM VENTS", "when hot, steam puffs out of the glass and the panels", "glass-cylinders"),
    ("RAIN RINGS", "drops fall onto the glass and leave rings", "lumen-glass-tubes"),
    ("BOILING", "at high temperature the liquid boils over", "3d-lab-flasks"),
    ("SURFACE WAVES", "the liquid in every bar sways with waves", "3d-water-chiller"),
    ("UNDERWATER", "the whole sidebar sinks underwater: light, bubbles, wobble", "3d-liquid-fans"),
    ("STEAM WIPE", "steam fogs the glass and a wiper clears it", "3d-glass-drum"),
    ("WATERFALL EDGE", "water pours down the edges of the sidebar", "3d-radiator-loop"),
    ("SPLASH", "when a value jumps, liquid splashes from the bar", "3d-pump-impeller"),
    ("GEYSER", "at overheat a water column erupts from the hero", "3d-heatpipe-tower"),
};
SKImage SideImage(VitraSettings set, Readout r, float t)
{
    using var surf = SKSurface.Create(new SKImageInfo(380, 1080, SKColorType.Rgba8888, SKAlphaType.Premul));
    new Scene(surf.Canvas, r, set, t, logo).Draw(380, 1080, "21:47"); return surf.Snapshot();
}
void IdeasScene(SKCanvas c, float t, float T)
{
    Background(c, t, gold, .6f);
    int ch = Math.Clamp((int)(t / ideaLen), 0, ideas.Length - 1); float u = t - ch * ideaLen; var (title, sub, design) = ideas[ch]; int num = ch; if (fxIdeas2) ch += 8; if (fxIdeas3) ch += 16;
    float inA = Clamp01(u / .35f) * Clamp01((ideaLen - u) / .3f);
    Text(c, $"NEW EFFECT  {num + 1:00}/{ideas.Length}", W / 2, 150, 30, soft, Fonts.Orbitron, inA, 8);
    Text(c, title, W / 2, 235, title.Length > 14 ? 56 : 66, gold, Fonts.Orbitron, inA, 3, true);
    Text(c, sub, W / 2, 292, 28, white, Fonts.Label, inA);
    Text(c, "draft – not in the app yet", W / 2, 1890, 22, soft.WithAlpha(150), Fonts.Label, inA);
    var set = new VitraSettings { Design = design };
    float s = 1.42f, x = (W - 380 * s) / 2, y = 330; var sr = new SKRect(x, y, x + 380 * s, y + 1080 * s);
    float heroY = y + 200 * s, heroX = sr.MidX;
    Readout r = Live(t);
    float shakeX = 0, shakeY = 0;
    switch (ch)
    {
        case 0: { float k = Clamp01(u / 2.4f); r = With(58 * Out(k), 66 * Out(k), .47 * Out(k), .88 * Out(k)); break; }
        case 1: { bool spike = (u > 1.2f && u < 1.7f) || (u > 3.1f && u < 3.5f); r = With(64, spike ? 79 : 66, spike ? .99 : .42, spike ? .99 : .5); break; }
        case 2: { int step = (int)(u / 1f); r = With(52 + step * 7, 60 + step * 5, .4 + step * .1, .5 + step * .08); break; }
        case 3: { float k = Clamp01(u / 2f); r = With(70 + 15 * k, 72, .5 + .5 * k, .6 + .4 * k); break; }
        case 4: r = With(24, 27, .06, .04); break;
        case 5: r = With(90 + 2 * MathF.Sin(t * 2), 84, .95, .9); break;
        case 8: { float k = Clamp01(u / 1.2f); r = With(70 + 30 * k, 66, .6 + .4 * k, .55); break; }
        case 9: r = With(82 + 3 * MathF.Sin(t * 2), 79, .97, .93); break;
        case 10: r = With(22, 25, .05, .04); break;
        case 11: r = Live(t); break;
        case 12: r = Live(t); break;
        case 13: { bool hi = (u % 1.5f) < .5f; r = With(66, 70, hi ? .99 : .35, hi ? .95 : .4); break; }
        case 14: r = With(91 + 2 * MathF.Sin(t * 2), 82, .9, .7); break;
        case 15: { float k = .5f + .5f * MathF.Sin(t * 1.4f); r = With(60 + 20 * k, 65, .3 + .7 * k, .4 + .5 * k); break; }
        case 16: case 18: case 21: case 23: r = Live(t); break;
        case 17: r = With(92 + 2 * MathF.Sin(t * 2), 88, .9, .85); break;
        case 19: r = With(95 + 2 * MathF.Sin(t * 3), 90, .97, .95); break;
        case 20: { float k = .5f + .5f * MathF.Sin(t * 1.1f); r = With(55 + 15 * k, 62, .35 + .45 * k, .5 + .3 * k); break; }
        case 22: r = With(20, 23, .05, .04); break;
        case 24: { int st = (int)(u / 1.25f); bool hi = st % 2 == 1; r = With(hi ? 78 : 52, hi ? 80 : 58, hi ? .92 : .3, hi ? .95 : .35); break; }
        case 25: { float k = Clamp01(u / 1.5f); r = With(80 + 19 * k, 75 + 20 * k, .7 + .29 * k, .7 + .29 * k); if (u > 1.4f && u < 3.2f) { shakeX = 3 * MathF.Sin(t * 70); shakeY = 2 * MathF.Sin(t * 53); } break; }
        case 6: r = With(97 + MathF.Sin(t * 3), 88, .98, .95); r.Alarm = "CPU 97 °C"; shakeX = 7 * MathF.Sin(t * 61) * (MathF.Sin(t * 6) > 0 ? 1 : .25f); shakeY = 4 * MathF.Sin(t * 47); break;
    }
    c.Save(); c.Translate(shakeX, shakeY);
    if (ch == 0)
    {
        float k = Clamp01((u - .2f) / 1.6f), scan = sr.Top + sr.Height * k;
        c.Save(); c.ClipRect(new SKRect(0, 0, W, scan)); Sidebar(c, set, r, T, x, y, s, inA); c.Restore();
        if (k > 0 && k < 1) { using var gl = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, scan - 90), new SKPoint(0, scan), new[] { new SKColor(0x4D, 0xE8, 0xFF, 0), new SKColor(0x4D, 0xE8, 0xFF, 150) }, SKShaderTileMode.Clamp), BlendMode = SKBlendMode.Plus }; c.DrawRect(sr.Left, scan - 90, sr.Width, 90, gl); using var ln = new SKPaint { Color = SKColors.White, StrokeWidth = 3 }; c.DrawLine(sr.Left - 10, scan, sr.Right + 10, scan, ln); }
        float fl = u > 1.8f && u < 2.2f ? 1 - Math.Abs(u - 2f) / .2f : 0; if (fl > 0) { using var f = new SKPaint { Color = SKColors.White.WithAlpha((byte)(80 * fl)), BlendMode = SKBlendMode.Plus }; c.DrawRoundRect(sr, 16, 16, f); }
    }
    else if (ch == 1)
    {
        bool spike = (u > 1.2f && u < 1.7f) || (u > 3.1f && u < 3.5f);
        using var img = SideImage(set, r, T);
        if (!spike) Sidebar(c, set, r, T, x, y, s, inA);
        else
        {
            int seed = (int)(t * 25);
            for (int sl = 0; sl < 24; sl++)
            {
                float sy = sl * 45f, off = (H01(seed * 31 + sl) - .5f) * 70 * (H01(seed + sl * 7) > .55f ? 1 : .1f);
                foreach (var (dx, tint) in new[] { (-9f, new SKColor(255, 40, 80)), (0f, SKColors.White), (9f, new SKColor(40, 140, 255)) })
                {
                    c.Save(); c.ClipRect(new SKRect(sr.Left - 40, y + sy * s, sr.Right + 40, y + (sy + 45) * s));
                    using var p = new SKPaint { BlendMode = SKBlendMode.Plus, ColorFilter = SKColorFilter.CreateBlendMode(tint, SKBlendMode.Modulate), FilterQuality = SKFilterQuality.High };
                    c.DrawImage(img, new SKRect(sr.Left + off + dx, sr.Top, sr.Right + off + dx, sr.Bottom), p); c.Restore();
                }
            }
            using var scanl = new SKPaint { Color = new SKColor(0, 0, 0, 70) }; for (float yy = sr.Top; yy < sr.Bottom; yy += 5) c.DrawRect(sr.Left, yy, sr.Width, 2, scanl);
        }
    }
    else if (ch == 21)
    {
        using var img = SideImage(set, r, T); float sh = 1080f / 270;
        using var ip = new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * inA)) };
        for (int sl = 0; sl < 270; sl++)
        {
            float sy = sl * sh, off = 7 * MathF.Sin(sy * .018f + t * 2.6f) + 3 * MathF.Sin(sy * .05f - t * 3.7f);
            c.DrawImage(img, new SKRect(0, sy, 380, sy + sh + .6f), new SKRect(sr.Left + off, y + sy * s, sr.Right + off, y + (sy + sh + .6f) * s), ip);
        }
    }
    else Sidebar(c, set, r, T, x, y, s, inA);
    // overlays
    c.Save(); c.ClipRoundRect(new SKRoundRect(sr, 16), antialias: true);


    void Puff(float px, float py, float vx, float vy, int n, int seed, float life, float r0, float r1, byte a)
    {
        using var pp = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 14) };
        for (int i = 0; i < n; i++)
        {
            float lf = life * (.7f + .6f * H01(seed + i * 13)), k = ((t + H01(seed + i * 7) * lf) % lf) / lf;
            float qx = px + vx * k + 30 * (H01(seed + i * 5) - .5f) * (1 + 3 * k) + 14 * MathF.Sin(t * 2 + i), qy = py + vy * k;
            pp.Color = new SKColor(235, 238, 245, (byte)(a * Clamp01(k * 6) * (1 - k))); c.DrawCircle(qx, qy, r0 + (r1 - r0) * k, pp);
        }
    }
    float[] barRows = { 348, 371, 394, 518, 541, 564, 586, 609, 632 };
    float trL = sr.Left + sr.Width * .325f, trW = sr.Width * .34f;
    if (ch == 16)
    {
        float env = Clamp01(u / 2.2f) * Clamp01((4.8f - u) / 1.3f); env = env * env * (3 - 2 * env);
        if (env > .01f)
        {
            float L = sr.Bottom - sr.Height * .62f * env;
            using var path = new SKPath(); path.MoveTo(sr.Left, sr.Bottom);
            for (float xx = sr.Left; xx <= sr.Right + 6; xx += 6) path.LineTo(xx, L + 16 * MathF.Sin(xx * .018f + t * 3.2f) + 8 * MathF.Sin(xx * .043f - t * 2.1f));
            path.LineTo(sr.Right, sr.Bottom); path.Close();
            using var wp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, L - 20), new SKPoint(0, sr.Bottom), new[] { new SKColor(70, 180, 255, 120), new SKColor(10, 60, 170, 170) }, SKShaderTileMode.Clamp) };
            c.DrawPath(path, wp);
            using var foam = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5, Color = new SKColor(255, 255, 255, 200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3) };
            using var top = new SKPath(); for (float xx = sr.Left; xx <= sr.Right + 6; xx += 6) { float yy = L + 16 * MathF.Sin(xx * .018f + t * 3.2f) + 8 * MathF.Sin(xx * .043f - t * 2.1f); if (xx == sr.Left) top.MoveTo(xx, yy); else top.LineTo(xx, yy); }
            c.DrawPath(top, foam);
            c.Save(); c.ClipPath(path, antialias: true);
            using var cp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(180, 235, 255, 60), BlendMode = SKBlendMode.Plus };
            for (int i = 0; i < 14; i++) { using var cl = new SKPath(); float y0 = L + 40 + i * 60; for (float xx = sr.Left; xx <= sr.Right; xx += 10) { float yy = y0 + 18 * MathF.Sin(xx * .03f + t * 1.7f + i); if (xx == sr.Left) cl.MoveTo(xx, yy); else cl.LineTo(xx, yy); } c.DrawPath(cl, cp); }
            using var bp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(255, 255, 255, 150) };
            for (int i = 0; i < 30; i++) { float k = ((t * .5f + H01(i)) % 1f); c.DrawCircle(sr.Left + H01(i + 40) * sr.Width + 8 * MathF.Sin(t * 3 + i), sr.Bottom - k * (sr.Bottom - L), 3 + 5 * H01(i + 9), bp); }
            c.Restore();
        }
    }
    if (ch == 17)
    {
        Puff(sr.Left + sr.Width * .27f, y + 92 * s, 0, -330, 16, 11, 2.2f, 18, 70, 150);
        Puff(sr.Left + sr.Width * .73f, y + 92 * s, 0, -300, 14, 23, 2.4f, 16, 64, 120);
        foreach (var (vy0, side, sd) in new[] { (520f, -1f, 41), (760f, 1f, 57), (1000f, -1f, 77), (1240f, 1f, 91) })
            if (((t * .6f + sd * .37f) % 2f) < 1.1f) Puff(side < 0 ? sr.Left + 6 : sr.Right - 6, vy0 + 330, -side * 170, -120, 8, sd, 1.1f, 8, 40, 130);
    }
    if (ch == 18)
    {
        for (int i = 0; i < 14; i++)
        {
            float per = 1.6f, ph = t / per + H01(i * 3), k = ph % 1f; int cyc = (int)ph;
            float dx = sr.Left + sr.Width * (.08f + .84f * H01(i * 97 + cyc * 13)), dy = sr.Top + sr.Height * (.05f + .9f * H01(i * 31 + cyc * 7));
            if (k < .12f) { float f = k / .12f; using var sp = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeWidth = 3, Color = new SKColor(220, 240, 255, 180) }; c.DrawLine(dx, dy - 120 * (1 - f) - 40, dx, dy - 120 * (1 - f), sp); continue; }
            float q = (k - .12f) / .88f;
            for (int rr = 0; rr < 3; rr++)
            {
                float rad = (q - rr * .12f) * 150; if (rad <= 0) continue;
                using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f - rr * .6f, Color = new SKColor(200, 235, 255, (byte)(200 * (1 - q))) };
                c.DrawOval(dx, dy, rad, rad * .42f, rp);
            }
            if (q < .3f) { using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(230, 245, 255, (byte)(220 * (1 - q / .3f))) }; for (int j = 0; j < 5; j++) { float a = MathF.PI * (1.1f + .8f * j / 4f); c.DrawCircle(dx + MathF.Cos(a) * 60 * q / .3f, dy + MathF.Sin(a) * 45 * q / .3f + 200 * q * q, 2.5f, dp); } }
        }
    }
    if (ch == 19)
    {
        using var bf = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 40) };
        using var bs = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(255, 255, 255, 190) };
        foreach (float gx in new[] { .3f, .7f })
            for (int i = 0; i < 26; i++)
            {
                float lf = .7f + .5f * H01(i + (int)(gx * 100)), k = ((t + H01(i * 5 + (int)(gx * 50)) * lf) % lf) / lf;
                float bx = sr.Left + sr.Width * gx + (H01(i * 11 + (int)(gx * 9)) - .5f) * 90 + 6 * MathF.Sin(t * 6 + i), by = y + (235 - 110 * k) * s, rad = 3 + 13 * k * H01(i + 3) + 3;
                if (k < .9f) { c.DrawCircle(bx, by, rad, bf); c.DrawCircle(bx, by, rad, bs); }
                else { float q = (k - .9f) / .1f; using var pop = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(255, 255, 255, (byte)(200 * (1 - q))) }; c.DrawCircle(bx, by, rad + 14 * q, pop); }
            }
        Puff(sr.Left + sr.Width * .3f, y + 110 * s, 0, -230, 10, 5, 1.8f, 14, 55, 120);
        Puff(sr.Left + sr.Width * .7f, y + 110 * s, 0, -230, 10, 9, 1.8f, 14, 55, 120);
    }
    if (ch == 20)
    {
        float[] wRows = { 349, 373, 397, 532, 556, 580, 604, 628, 652 };
        var fills = r.CpuRows.Take(3).Select(z => (float)z.Fill).Concat(r.GpuRows.Take(6).Select(z => (float)z.Fill)).ToArray();
        for (int row = 0; row < wRows.Length && row < fills.Length; row++)
        {
            float ry = y + wRows[row] * s, fw = trW * Math.Clamp(fills[row], 0, 1);
            c.Save(); c.ClipRoundRect(new SKRoundRect(new SKRect(trL, ry - 7, trL + fw, ry + 7), 7), antialias: true);
            using var hi = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, Color = new SKColor(255, 255, 255, 170) };
            using var lo = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5, Color = new SKColor(0, 0, 0, 70) };
            using var wv = new SKPath(); using var wv2 = new SKPath();
            for (float xx = trL; xx <= trL + trW; xx += 3)
            {
                float yy = ry - 1 + 3.2f * MathF.Sin(xx * .07f - t * 5 + row) , y2 = ry + 4 + 2.5f * MathF.Sin(xx * .07f - t * 5 + row + 1.5f);
                if (xx == trL) { wv.MoveTo(xx, yy); wv2.MoveTo(xx, y2); } else { wv.LineTo(xx, yy); wv2.LineTo(xx, y2); }
            }
            c.DrawPath(wv2, lo); c.DrawPath(wv, hi); c.Restore();
        }
    }
    if (ch == 21)
    {
        using var tint = new SKPaint { Color = new SKColor(0, 70, 150, 60) }; c.DrawRect(sr, tint);
        for (int i = 0; i < 6; i++)
        {
            float bx = sr.Left + sr.Width * (.1f + .17f * i) + 40 * MathF.Sin(t * .7f + i), wdt = 40 + 30 * H01(i);
            using var sh = new SKPath(); sh.MoveTo(bx, sr.Top); sh.LineTo(bx + wdt, sr.Top); sh.LineTo(bx + wdt + 260, sr.Bottom); sh.LineTo(bx + 120, sr.Bottom); sh.Close();
            using var shp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(0, sr.Top), new SKPoint(0, sr.Bottom), new[] { new SKColor(140, 220, 255, (byte)(55 + 25 * MathF.Sin(t * 1.3f + i))), new SKColor(140, 220, 255, 0) }, SKShaderTileMode.Clamp) };
            c.DrawPath(sh, shp);
        }
        using var bs = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.8f, Color = new SKColor(220, 245, 255, 170) };
        for (int i = 0; i < 40; i++) { float k = ((t * (.25f + .2f * H01(i + 3)) + H01(i)) % 1f); c.DrawCircle(sr.Left + H01(i + 50) * sr.Width + 10 * MathF.Sin(t * 3 + i), sr.Bottom - k * sr.Height, 2.5f + 7 * H01(i + 9), bs); }
    }
    if (ch == 22)
    {
        float fog = Clamp01(u / 2f), wipe = Clamp01((u - 2.5f) / 1.3f), wy = sr.Top - 30 + (sr.Height + 60) * wipe;
        c.SaveLayer(null);
        using var fp = new SKPaint { Color = new SKColor(225, 232, 240, (byte)(130 * fog)) }; c.DrawRect(sr, fp);
        using var blob = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 30) };
        for (int i = 0; i < 26; i++) { blob.Color = new SKColor(240, 244, 250, (byte)(70 * fog)); c.DrawCircle(sr.Left + H01(i) * sr.Width, sr.Top + H01(i + 30) * sr.Height, 60 + 80 * H01(i + 60), blob); }
        using var dp = new SKPaint { IsAntialias = true };
        for (int i = 0; i < 60; i++) { float dx = sr.Left + H01(i + 5) * sr.Width, dy = sr.Top + H01(i + 9) * sr.Height, rr = (2 + 4 * H01(i + 13)) * fog; dp.Color = new SKColor(255, 255, 255, (byte)(160 * fog)); c.DrawCircle(dx, dy, rr, dp); }
        if (wipe > 0) { using var clr = new SKPaint { BlendMode = SKBlendMode.DstOut, Color = SKColors.Black }; c.DrawRect(sr.Left, sr.Top, sr.Width, wy - sr.Top, clr); }
        c.Restore();
        if (wipe > 0 && wipe < 1)
        {
            using var blade = new SKPaint { IsAntialias = true, Color = new SKColor(25, 25, 30, 235) }; c.DrawRoundRect(sr.Left - 4, wy - 7, sr.Width + 8, 14, 7, 7, blade);
            using var shine = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 120), StrokeWidth = 2 }; c.DrawLine(sr.Left, wy - 4, sr.Right, wy - 4, shine);
            using var wet = new SKPaint { IsAntialias = true, Color = new SKColor(230, 240, 255, 200) }; for (int i = 0; i < 30; i++) c.DrawCircle(sr.Left + H01(i + 70) * sr.Width, wy + 9 + 3 * H01(i), 2 + 3 * H01(i + 2), wet);
        }
    }
    if (ch == 23)
    {
        foreach (float side in new[] { -1f, 1f })
        {
            float ex = side < 0 ? sr.Left : sr.Right - 46;
            using var sheet = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(ex, 0), new SKPoint(ex + 46, 0), side < 0 ? new[] { new SKColor(120, 200, 255, 120), new SKColor(120, 200, 255, 0) } : new[] { new SKColor(120, 200, 255, 0), new SKColor(120, 200, 255, 120) }, SKShaderTileMode.Clamp) };
            c.DrawRect(ex, sr.Top, 46, sr.Height, sheet);
            for (int j = 0; j < 12; j++)
            {
                float lx = ex + 3 + j * 3.6f, ln = 50 + 70 * H01(j + (int)(side * 9 + 20));
                using var st = new SKPaint { IsAntialias = true, StrokeWidth = 2.2f, Color = new SKColor(210, 240, 255, (byte)(120 + 90 * H01(j))), PathEffect = SKPathEffect.CreateDash(new[] { ln, 24 + 40 * H01(j + 3) }, -t * (700 + 200 * H01(j + 5))) };
                c.DrawLine(lx, sr.Top, lx, sr.Bottom, st);
            }
            Puff(ex + 23, sr.Bottom - 10, side * -40, -90, 10, (int)(side * 7 + 30), 1.2f, 10, 46, 150);
        }
        using var lip = new SKPaint { Color = new SKColor(190, 230, 255, 160), StrokeWidth = 4 }; c.DrawLine(sr.Left, sr.Top + 2, sr.Left + 46, sr.Top + 2, lip); c.DrawLine(sr.Right - 46, sr.Top + 2, sr.Right, sr.Top + 2, lip);
    }
    if (ch == 24)
    {
        int st = (int)(u / 1.25f); float since = u - st * 1.25f;
        if (st > 0 && since < .9f)
        {
            bool hi = st % 2 == 1; float q = since;
            foreach (var (row, val, col) in new[] { (0, hi ? .92f : .3f, new SKColor(0xFF, 0x5A, 0x5A)), (5, hi ? .95f : .35f, new SKColor(0x3C, 0xE0, 0x9A)) })
            {
                float ex = trL + trW * val, ey = y + barRows[row] * s;
                using var dp = new SKPaint { IsAntialias = true };
                for (int i = 0; i < 22; i++)
                {
                    float vx = (H01(i + row * 40 + st * 3) - .35f) * 380, vy = -(220 + 380 * H01(i + 17 + row)), px = ex + vx * q, py = ey + vy * q + 1100 * q * q;
                    dp.Color = Palette.Mix(col, SKColors.White, .35).WithAlpha((byte)(240 * (1 - q / .9f))); c.DrawCircle(px, py, 2.5f + 4 * H01(i + 4), dp);
                }
                using var crown = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = col.WithAlpha((byte)(220 * (1 - q / .9f))) };
                c.DrawOval(ex, ey, 10 + 70 * q, 4 + 18 * q, crown);
            }
        }
    }
    if (ch == 25 && u > 1.5f)
    {
        float k = Clamp01((u - 1.5f) / .5f) * Clamp01((4.6f - u) / .8f), cx0 = sr.MidX, base0 = y + 180 * s, topY = sr.Top - 40 + (base0 - sr.Top) * (1 - k);
        using var col = new SKPath(); int n = 30;
        for (int i = 0; i <= n; i++) { float q = i / (float)n, yy = base0 + (topY - base0) * q, w = (26 + 40 * q) * k + 8 * MathF.Sin(t * 14 + q * 9); if (i == 0) col.MoveTo(cx0 - w, yy); else col.LineTo(cx0 - w, yy); }
        for (int i = n; i >= 0; i--) { float q = i / (float)n, yy = base0 + (topY - base0) * q, w = (26 + 40 * q) * k + 8 * MathF.Sin(t * 13 + q * 7 + 2); col.LineTo(cx0 + w, yy); }
        col.Close();
        using var cp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx0 - 60, 0), new SKPoint(cx0 + 60, 0), new[] { new SKColor(90, 190, 255, 120), new SKColor(235, 250, 255, 230), new SKColor(90, 190, 255, 120) }, SKShaderTileMode.Clamp) };
        c.DrawPath(col, cp);
        using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(210, 240, 255, 220) };
        for (int i = 0; i < 50; i++) { float lf = 1.1f, q = ((t + H01(i) * lf) % lf) / lf, side = H01(i + 3) > .5f ? 1 : -1, vx = side * (80 + 260 * H01(i + 7)), px = cx0 + vx * q, py = topY + 40 - 300 * q + 900 * q * q; dp.Color = new SKColor(210, 240, 255, (byte)(220 * k * (1 - q))); c.DrawCircle(px, py, 2 + 4 * H01(i + 9), dp); }
        Puff(cx0, base0, 0, -120, 12, 3, 1.4f, 20, 80, (byte)(160 * k));
        Puff(cx0, topY + 30, 0, -60, 10, 8, 1.6f, 20, 70, (byte)(120 * k));
    }
    if (ch == 8 && u > 1.2f)
    {
        float k = Clamp01((u - 1.2f) / 2.6f); var col = new SKColor(0xFF, 0x3C, 0x34);
        float cl = sr.Left + sr.Width * .13f, cr = sr.Left + sr.Width * .40f, rim = y + 97 * s, bot = y + 248 * s;
        using var lip = new SKPaint { IsAntialias = true, Color = col.WithAlpha(235) };
        c.DrawOval(new SKRect(cl - 8 * Clamp01(k * 4), rim - 10, cr + 8 * Clamp01(k * 4), rim + 14), lip);
        using var hi = new SKPaint { IsAntialias = true, Color = new SKColor(255, 200, 190, 150), Style = SKPaintStyle.Stroke, StrokeWidth = 3 };
        c.DrawArc(new SKRect(cl, rim - 8, cr, rim + 10), 200, 140, false, hi);
        using var dp = new SKPaint { IsAntialias = true };
        float[] xs = { .0f, .08f, .3f, .55f, .78f, .93f, 1f };
        for (int i = 0; i < xs.Length; i++)
        {
            float dx = cl + (cr - cl) * xs[i] + (xs[i] == 0 ? -4 : xs[i] == 1 ? 4 : 0), len = (bot - rim) * Clamp01(k * (1.1f + .9f * H01(i + 2)) - .15f * H01(i));
            if (len <= 2) continue;
            using var tr = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeWidth = 7 + 7 * H01(i + 5), Shader = SKShader.CreateLinearGradient(new SKPoint(0, rim), new SKPoint(0, rim + len), new[] { col.WithAlpha(240), Palette.Mix(col, SKColors.Black, .2).WithAlpha(230) }, SKShaderTileMode.Clamp) };
            c.DrawLine(dx, rim + 4, dx, rim + len, tr);
            dp.Color = col.WithAlpha(245); c.DrawCircle(dx, rim + len, tr.StrokeWidth * .75f, dp);
            dp.Color = new SKColor(255, 255, 255, 170); c.DrawCircle(dx - 2, rim + len - 3, 2.2f, dp);
        }
        float pk = Clamp01((k - .45f) / .55f);
        if (pk > 0) { using var pud = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(200 * pk)) }; c.DrawOval(new SKPoint((cl + cr) / 2, bot), new SKSize((cr - cl) * (.55f + .35f * pk), 9 * pk + 2), pud); }
    }
    if (ch == 9)
    {
        using var fp = new SKPaint { IsAntialias = true }; using var fo = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = new SKColor(255, 255, 255, 140) };
        foreach (float gx in new[] { .28f, .72f })
            for (int i = 0; i < 46; i++)
            {
                float bx = sr.Left + sr.Width * gx + (H01(i * 3 + (int)(gx * 10)) - .5f) * 150, by = y + (128 + 18 * MathF.Sin(t * 3 + i)) * s - H01(i + 7) * 40 - 20 * MathF.Max(0, MathF.Sin(t * 2 + i * .3f));
                float rr = 6 + 12 * H01(i + 11); fp.Color = new SKColor(255, 250, 240, (byte)(150 + 80 * H01(i))); c.DrawCircle(bx, by, rr, fp); c.DrawCircle(bx, by, rr, fo);
            }
    }
    if (ch == 10)
    {
        float k = Clamp01(u / 1.2f);
        using var fogp = new SKPaint { Color = new SKColor(225, 235, 245, (byte)(34 * k)) }; c.DrawRect(sr, fogp);
        using var dp = new SKPaint { IsAntialias = true };
        for (int i = 0; i < 70; i++)
        {
            float speed = H01(i) > .75f ? 40 + 120 * H01(i + 3) : 0, dx = sr.Left + H01(i + 5) * sr.Width, dy0 = sr.Top + H01(i + 9) * sr.Height, dy = dy0 + ((u * speed) % sr.Height), rr = 3 + 6 * H01(i + 13);
            if (speed > 0) { using var trail = new SKPaint { Color = new SKColor(255, 255, 255, (byte)(60 * k)), StrokeWidth = rr * .9f, StrokeCap = SKStrokeCap.Round }; c.DrawLine(dx, Math.Max(dy0, dy - 120), dx, dy, trail); }
            using var drop = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(dx - rr * .3f, dy - rr * .3f), rr * 1.3f, new[] { new SKColor(255, 255, 255, (byte)(230 * k)), new SKColor(180, 210, 240, (byte)(90 * k)) }, SKShaderTileMode.Clamp) }; c.DrawCircle(dx, dy, rr, drop);
        }
    }
    if (ch == 11)
    {
        using var cp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, BlendMode = SKBlendMode.Plus, Color = new SKColor(0x6A, 0xD8, 0xFF, 70), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2) };
        for (int i = 0; i < 26; i++)
        {
            using var path = new SKPath(); float x0 = sr.Left - 40 + i * 24;
            for (float yy = sr.Top; yy <= sr.Bottom; yy += 10) { float xx = x0 + 30 * MathF.Sin(yy * .02f + t * 1.6f + i) + 18 * MathF.Sin(yy * .05f - t * 2.3f); if (yy == sr.Top) path.MoveTo(xx, yy); else path.LineTo(xx, yy); }
            c.DrawPath(path, cp);
        }
        for (int i = 0; i < 30; i++)
        {
            using var path = new SKPath(); float y0 = sr.Top + i * 54;
            for (float xx = sr.Left; xx <= sr.Right; xx += 10) { float yy = y0 + 22 * MathF.Sin(xx * .025f + t * 1.3f + i * 1.7f) + 12 * MathF.Sin(xx * .06f + t * 2.1f); if (xx == sr.Left) path.MoveTo(xx, yy); else path.LineTo(xx, yy); }
            c.DrawPath(path, cp);
        }
    }
    if (ch == 12)
    {
        float band = (t * 420) % (sr.Height + 600) - 300;
        var cols = new[] { new SKColor(255, 60, 90), new SKColor(255, 200, 40), new SKColor(60, 255, 140), new SKColor(60, 180, 255), new SKColor(190, 90, 255), new SKColor(255, 60, 90) };
        using var wave = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(0, sr.Top + band - 300), new SKPoint(0, sr.Top + band + 300), cols.Select(cc => cc.WithAlpha(95)).ToArray(), null, SKShaderTileMode.Decal) };
        c.DrawRect(sr, wave);
    }
    if (ch == 13 && (u % 1.5f) < .75f)
    {
        float[] rows = { 348, 371, 394, 518, 541, 564, 586, 609, 632 };
        float tl = sr.Left + sr.Width * .325f, tw = sr.Width * .34f;
        for (int row = 0; row < rows.Length; row++)
        {
            float k = (u % 1.5f) / .55f - row * .05f; if (k < 0 || k > 1.25f) continue;
            float ry = y + rows[row] * s, px = tl + tw * k;
            c.Save(); c.ClipRect(new SKRect(tl, ry - 14, tl + tw, ry + 14));
            using var st = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(px - 110, 0), new SKPoint(px, 0), new[] { new SKColor(0xB0, 0x70, 0xFF, 0), new SKColor(255, 255, 255, 235) }, SKShaderTileMode.Clamp) };
            c.DrawRoundRect(px - 110, ry - 5, 110, 10, 5, 5, st);
            using var hd = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(new SKPoint(px, ry), 18, new[] { new SKColor(255, 255, 255, 230), new SKColor(0xB0, 0x70, 0xFF, 0) }, SKShaderTileMode.Clamp) }; c.DrawCircle(px, ry, 18, hd);
            c.Restore();
        }
    }
    if (ch == 14)
    {
        using var sm = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 7) };
        for (int i = 0; i < 12; i++)
        {
            float life = 2.6f + H01(i) * 1.6f, k = ((t + H01(i + 4) * life) % life) / life, sx = sr.Left + sr.Width * (.22f + .56f * H01(i + 8));
            using var path = new SKPath(); float y0 = y + 165 * s - k * 40; path.MoveTo(sx, y0);
            for (int seg = 1; seg <= 18; seg++) { float q = seg / 18f; path.LineTo(sx + 26 * MathF.Sin(q * 7 + t * 1.8f + i) * q, y0 - q * 150 * s * (.4f + k)); }
            sm.StrokeWidth = 6 + 14 * k; sm.Color = new SKColor(215, 215, 225, (byte)(150 * MathF.Sin(MathF.PI * k))); c.DrawPath(path, sm);
        }
    }
    if (ch == 15)
    {
        float k = .5f + .5f * MathF.Sin(t * 1.4f); var cx0 = heroX; var cy0 = y + 210 * s;
        for (int i = 0; i < 14; i++)
        {
            float a = i / 14f * MathF.PI * 2 + t * .25f, w = .09f + .05f * H01(i);
            using var ray = new SKPath(); ray.MoveTo(cx0, cy0); ray.LineTo(cx0 + MathF.Cos(a - w) * 1400, cy0 + MathF.Sin(a - w) * 1400); ray.LineTo(cx0 + MathF.Cos(a + w) * 1400, cy0 + MathF.Sin(a + w) * 1400); ray.Close();
            using var rp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(new SKPoint(cx0, cy0), 900, new[] { new SKColor(255, 200, 140, (byte)(75 * k)), new SKColor(255, 200, 140, 0) }, SKShaderTileMode.Clamp) };
            c.DrawPath(ray, rp);
        }
    }
    if (ch == 2)
    {
        float since = u % 1f; var col = new SKColor(0x4D, 0xE8, 0xFF);
        for (int k = 0; k < 3; k++) { float rr = (since - k * .1f) * 420; if (rr <= 0) continue; using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5 - k, Color = col.WithAlpha((byte)(200 * (1 - since))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4), BlendMode = SKBlendMode.Plus }; c.DrawOval(heroX, heroY, rr, rr * .55f, rp); }
        if (since < .2f) { using var f = new SKPaint { Color = col.WithAlpha((byte)(60 * (1 - since / .2f))), BlendMode = SKBlendMode.Plus }; c.DrawRect(sr, f); }
    }
    if (ch == 3 && r.Cpu != null && (r.CpuRows.FirstOrDefault(q => q.Key == "cpu.load")?.Fill ?? 0) > .9)
    {
        int seed = (int)(t * 14);
        for (int b = 0; b < 3; b++)
        {
            float x0 = sr.Left + 30 + H01(seed * 5 + b) * (sr.Width - 60), x1 = sr.Left + 30 + H01(seed * 7 + b + 50) * (sr.Width - 60), y0 = y + 70 * s, y1 = y + 340 * s;
            using var path = new SKPath(); path.MoveTo(x0, y0); for (int i = 1; i <= 12; i++) { float k = i / 12f; path.LineTo(x0 + (x1 - x0) * k + (H01(seed * 13 + b * 40 + i) - .5f) * 60, y0 + (y1 - y0) * k); }
            using var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 14, Color = new SKColor(0x9A, 0xC8, 0xFF, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 9), BlendMode = SKBlendMode.Plus }; c.DrawPath(path, g);
            using var core = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = SKColors.White }; c.DrawPath(path, core);
        }
        using var fl = new SKPaint { Color = new SKColor(180, 210, 255, (byte)(40 * H01(seed))), BlendMode = SKBlendMode.Plus }; c.DrawRect(sr, fl);
    }
    if (ch == 4)
    {
        float depth = 30 + 170 * Clamp01(u / 3.5f);
        using var vg = new SKPaint { BlendMode = SKBlendMode.Plus };
        foreach (var (ax, ay, bx, by) in new[] { (0f, 0f, 1f, 0f), (0f, 1f, 1f, 1f), (0f, 0f, 0f, 1f), (1f, 0f, 1f, 1f) })
        {
            for (int i = 0; i < 160; i++)
            {
                float k = H01(i * 3 + (int)(ax * 7 + ay * 13 + bx * 17)), d = depth * MathF.Pow(H01(i * 7 + 5), 2.2f);
                float px = sr.Left + (ax + (bx - ax) * k) * sr.Width, py = sr.Top + (ay + (by - ay) * k) * sr.Height;
                if (ax == bx) px += ax == 0 ? d : -d; else py += ay == 0 ? d : -d;
                float sz = 3 + 9 * H01(i + 11) * (1 - d / (depth + 1));
                using var fp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(230, 245, 255, (byte)(200 * (1 - d / (depth + 1)))) };
                for (int a = 0; a < 6; a++) { float an = a * MathF.PI / 3 + k; c.DrawLine(px, py, px + MathF.Cos(an) * sz, py + MathF.Sin(an) * sz, fp); }
            }
        }
        using var vig = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(sr.MidX, sr.MidY), sr.Height * .62f, new[] { new SKColor(200, 230, 255, 0), new SKColor(200, 230, 255, (byte)(90 * Clamp01(u / 3f))) }, new[] { .55f, 1 }, SKShaderTileMode.Clamp), BlendMode = SKBlendMode.Plus }; c.DrawRect(sr, vig);
    }
    if (ch == 5)
    {
        using var ep = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
        for (int i = 0; i < 120; i++)
        {
            float life = 2.4f + H01(i) * 1.6f, k = ((t + H01(i + 50) * life) % life) / life;
            float ex = sr.Left + H01(i + 100) * sr.Width + 30 * MathF.Sin(t * 2 + i) * k, ey = sr.Bottom - k * sr.Height * 1.05f;
            var col = Palette.Mix(new SKColor(0xFF, 0xE0, 0x80), new SKColor(0xFF, 0x30, 0x10), k); float a = (1 - k) * (.6f + .4f * MathF.Sin(t * 20 + i));
            using var gl = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(ex, ey), 16, new[] { col.WithAlpha((byte)(160 * a)), col.WithAlpha(0) }, SKShaderTileMode.Clamp), BlendMode = SKBlendMode.Plus }; c.DrawCircle(ex, ey, 16, gl);
            ep.Color = col.WithAlpha((byte)(255 * Clamp01(a))); c.DrawCircle(ex, ey, 2.4f + 2 * H01(i + 3), ep);
        }
        using var haze = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 10, Color = new SKColor(255, 120, 40, 34), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 7), BlendMode = SKBlendMode.Plus };
        for (int k = 0; k < 10; k++) { using var w = new SKPath(); float y0 = sr.Bottom - ((t * 90 + k * 160) % sr.Height); for (float xx = sr.Left; xx <= sr.Right; xx += 8) { float yy = y0 + 10 * MathF.Sin(xx * .04f + t * 5 + k); if (xx == sr.Left) w.MoveTo(xx, yy); else w.LineTo(xx, yy); } c.DrawPath(w, haze); }
    }
    if (ch == 6)
    {
        float p = .5f + .5f * MathF.Sin(t * 8);
        using var vig = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(sr.MidX, sr.MidY), sr.Height * .6f, new[] { new SKColor(255, 30, 40, 0), new SKColor(255, 30, 40, (byte)(150 * p)) }, new[] { .45f, 1 }, SKShaderTileMode.Clamp) }; c.DrawRect(sr, vig);
    }
    if (ch == 7)
    {
        float k = (u % 1.7f) / 1.1f;
        if (k <= 1)
        {
            float cx = sr.Left - 200 + (sr.Width + 400) * k;
            using var band = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 90, 0), new SKPoint(cx + 90, 0), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 110), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp) };
            c.Save(); c.Skew(-.35f, 0); c.Translate(sr.MidY * .35f, 0); c.DrawRect(cx - 90, sr.Top, 180, sr.Height, band); c.Restore();
        }
    }
    c.Restore();
    if (ch == 6)
    {
        float p = .5f + .5f * MathF.Sin(t * 8);
        using var ban = new SKPaint { IsAntialias = true, Color = new SKColor(200, 20, 30, (byte)(200 + 55 * p)) }; c.DrawRoundRect(new SKRect(sr.Left + 30, sr.Top + 380 * s, sr.Right - 30, sr.Top + 380 * s + 90), 14, 14, ban);
        Text(c, "OVERHEAT  CPU 97 °C", sr.MidX, sr.Top + 380 * s + 56, 30, SKColors.White, Fonts.Orbitron, 1, 1);
    }
    c.Restore();
}

// ---------------------------------------------------------------- hero animation drafts (--hero-anim)
bool heroAnim5 = args.Contains("--hero-anim5"), heroAnim4 = args.Contains("--hero-anim4"), heroAnim3 = args.Contains("--hero-anim3"), heroAnim2 = args.Contains("--hero-anim2"), heroAnim = args.Contains("--hero-anim") || heroAnim2 || heroAnim3 || heroAnim4 || heroAnim5, heroGrid = Environment.GetEnvironmentVariable("HERO_GRID") == "1";
const float heroLen = 4.5f;
const int heroTop = 300; var heroBmp = new SKBitmap(1080, 820, SKColorType.Rgba8888, SKAlphaType.Premul); var heroCv = new SKCanvas(heroBmp);
var heroIdeas = new (string Title, string Sub, string Design)[]
{
    ("GLASS CYLINDERS", "liquid sloshes in waves, bubbles rise, steam when hot", "glass-cylinders"),
    ("LAB FLASKS", "the flasks boil, bubbles burst, steam from the necks", "3d-lab-flasks"),
    ("COOLANT LOOP", "coolant flows through the tubes, reservoir swirls", "3d-coolant-loop"),
    ("LN2 POT", "liquid nitrogen boils, cold fog overflows the rim", "3d-ln2-pot"),
    ("GLASS TUBES", "wave surfaces in every tube, bubble streams", "lumen-glass-tubes"),
    ("PUMP IMPELLER", "a vortex spins in the pump with the load", "3d-pump-impeller"),
    ("HEAT PIPE TOWER", "heat shimmer and steam rise from the fins", "3d-heatpipe-tower"),
    ("RADIATOR LOOP", "water flows through the glass radiator", "3d-radiator-loop"),
    ("CRYO CHAMBER", "cold fog swirls, frost sparkles", "3d-cryo-chamber"),
    ("LIQUID RAM", "liquid in the RAM sticks sways, bubbles", "3d-liquid-ram"),
    ("WATER CHILLER", "water level waves, condensation drips", "3d-water-chiller"),
    ("CRYO DEWAR", "cold vapour streams from the valve, frost creeps", "3d-cryo-dewar"),
    ("GLASS BACKPLATE", "coolant streams through the GPU channel", "3d-glass-backplate"),
    ("TWIN LN2 POTS", "both pots boil, fog spills and mixes", "3d-twin-ln2-pots"),
    ("DRY ICE BOX", "dry ice fog rolls over the edge of the box", "3d-dry-ice-box"),
};
var heroIdeas2 = new (string Title, string Sub, string Design)[]
{
    ("IMMERSION TANK", "bubbles stream off the hardware, the surface ripples", "3d-immersion-tank"),
    ("HARDLINE LOOP", "coolant pulses race through the hard tubes", "3d-hardline-loop"),
    ("GLASS COOKPOTS", "the pots boil, the lids rattle, steam escapes", "3d-glass-cookpots"),
    ("WATER DROP", "a drop falls, splashes and leaves rings", "3d-water-drop"),
    ("DRIP TIMER", "drops fall faster with the load", "3d-drip-timer"),
    ("COOLING TOWER", "a big plume of steam rises from the tower", "3d-cooling-tower"),
    ("COPPER STILL", "the still steams and condensate drips out", "3d-copper-still"),
    ("U-TUBE", "the liquid swings from one arm to the other", "3d-u-tube"),
    ("HORIZONTAL TANK", "waves roll from end to end inside the tank", "3d-horizontal-tank"),
    ("LIQUID FANS", "liquid swirls around inside the fan rings", "3d-liquid-fans"),
    ("VAPOR CHAMBER", "vapour rises, condenses and flows back", "3d-vapor-chamber"),
    ("LN2 POUR", "the nitrogen stream pours and splashes into fog", "3d-ln2-pour"),
    ("PELTIER PLATE", "one side frosts up, the other shimmers with heat", "3d-peltier-plate"),
    ("ROUND FLASK", "the round flask boils with big rolling bubbles", "3d-round-flask"),
};
var heroIdeas3 = new (string Title, string Sub, string Design)[]
{
    ("WATERBLOCKS", "coolant swirls through the blocks, light flows along", "3d-waterblocks"),
    ("DISTRO PLATE", "coolant runs through the channels of the plate", "3d-distro-plate"),
    ("TEST TUBE RACK", "the tubes fizz, foam and steam", "3d-test-tube-rack"),
    ("GLASS HELIX", "liquid spirals up the helix", "3d-glass-helix"),
    ("APOTHECARY JARS", "potions swirl and glow, sparkles drift up", "3d-apothecary-jars"),
    ("MEASURING CYLINDERS", "a drop falls in, the level ripples", "3d-measuring-cylinders"),
    ("FLOW METER", "the float dances, the stream rushes past", "3d-flow-meter"),
    ("FLOWER VASE", "water ripples, petals drift down", "3d-flower-vase"),
    ("GLASS BOTTLE", "the bottle fizzes like soda", "3d-glass-bottle"),
    ("HELIX PAIR", "two streams twist around each other", "3d-helix-pair"),
    ("GALILEO", "light ripples through the column, bubbles rise", "3d-galileo"),
    ("COIL CONDENSER", "steam goes in, drops come out", "3d-coil-condenser"),
    ("ICE CYLINDER", "the ice melts and drips, cold mist", "3d-ice-cylinder"),
    ("DOUBLE WALL", "liquid circulates between the two walls", "3d-double-wall"),
};
var heroIdeas4 = new (string Title, string Sub, string Design)[]
{
    ("LIQUID PHYSICS", "when a value jumps, the liquid really sloshes and splashes", "glass-cylinders"),
    ("BOIL-OVER", "at overheat the liquid foams up and spills over", "3d-round-flask"),
    ("INK DROP", "a temperature change spreads through the liquid like ink", "3d-apothecary-jars"),
    ("FREEZE", "when the PC is cold the liquid slowly freezes over", "glass-cylinders"),
    ("CAUSTIC LIGHT", "light through the liquid dances on the floor below", "3d-lab-flasks"),
    ("ENERGY PULSE", "on a load spike a ring of light runs up the liquid", "3d-test-tube-rack"),
    ("BOOT FILL", "at start-up the glasses are poured full", "glass-cylinders"),
    ("DOWNLOAD DROPS", "every download drops into the drive glass", "lumen-glass-tubes"),
    ("HEAT SHIMMER", "real heat haze bends the air above hot glass", "glass-cylinders"),
    ("BUBBLES = LOAD", "the more load, the more bubbles – live", "3d-coolant-loop"),
};
var heroIdeas5 = new (string Title, string Sub, string Design)[]
{
    ("LIQUID PHYSICS", "a value jumps: the liquid sloshes and splashes", "glass-cylinders"),
    ("ENERGY PULSE", "a load spike: a ring of light runs up the liquid", "3d-test-tube-rack"),
    ("INK DROP", "the temperature jumps: the new colour spreads like ink", "3d-apothecary-jars"),
    ("FREEZE", "below 32 °C the liquid freezes over", "3d-coolant-loop"),
    ("BOIL-OVER", "at the alarm limit the liquid foams over", "3d-round-flask"),
    ("BOOT FILL", "at start the glasses are poured full", "glass-cylinders"),
    ("HEAT SHIMMER", "from 80 °C the air above the glasses shimmers", "3d-heatpipe-tower"),
    ("CAUSTIC LIGHT", "light through the liquid dances under the glass", "3d-lab-flasks"),
    ("BUBBLES BY LOAD", "more and faster bubbles under load", "3d-coolant-loop"),
};
var heroList = heroAnim5 ? heroIdeas5 : heroAnim4 ? heroIdeas4 : heroAnim3 ? heroIdeas3 : heroAnim2 ? heroIdeas2 : heroIdeas;
void HeroScene(SKCanvas c, float t, float T)
{
    int ch = Math.Clamp((int)(t / heroLen), 0, heroList.Length - 1); float u = t - ch * heroLen; var (title, sub, design) = heroList[ch]; int num = ch; if (heroAnim2) ch += 16; if (heroAnim3) ch += 32; if (heroAnim4) ch += 48; if (heroAnim5) ch += 64;
    float inA = Clamp01(u / .35f) * Clamp01((heroLen - u) / .3f);
    Text(c, heroAnim5 ? $"SMART EFFECT  {num + 1:00}/10" : $"HERO ANIMATION  {num + 1:00}/{heroList.Length}", W / 2, 150, 30, soft, Fonts.Orbitron, inA, 8);
    Text(c, title, W / 2, 235, title.Length > 14 ? 56 : 66, gold, Fonts.Orbitron, inA, 3, true);
    Text(c, sub, W / 2, 292, 28, white, Fonts.Label, inA);
    Text(c, "draft – not in the app yet", W / 2, 1890, 22, soft.WithAlpha(150), Fonts.Label, inA);
    var set = new VitraSettings { Design = design, FxHeroMotion = !heroAnim4 };
    float s = 2.7f, x = (W - 380 * s) / 2, y = 440 - 50 * s;
    SKPoint P(float ux, float uy) => new(x + ux * s, y + uy * s);
    var hr = new SKRect();
    Readout r = Live(t);
    r = ch switch
    {
        0 => With(87, 79, .8, .7), 1 => With(87, 79, .9, .85), 2 => With(51, 59, .5, .6), 3 or 9 => With(22, 25, .3, .2),
        4 => With(65, 67, .5, .6), 5 => With(66, 60, .36, .5), 6 => With(51, 60, .73, .6), 7 => With(88, 80, .9, .8),
        8 => With(65, 57, .5, .6), 10 => With(60, 62, .5, .5), 11 => With(51, 60, .62, .5), 12 => With(65, 60, .53, .5),
        13 => With(60, 57, .5, .9), 14 => With(51, 63, .5, .6), 15 => With(51, 60, .39, .5),
        48 => With(87, 79, .8, .7), 49 => With(97 + MathF.Sin(t * 3), 96, .98, .97), 55 => With(65, 67, .5, .6), 51 => With(22, 25, .05, .04), 52 => With(87, 79, .9, .85), 53 => With(64, 70, (u % 1.5f) < .4f ? .98 : .4, .6),
        54 => With(87 * Out(Clamp01((u - .3f) / 2.6f)), 79 * Out(Clamp01((u - .45f) / 2.6f)), .5, .5), 56 => With(96, 93, .95, .9),
        57 => With(51, 59, .05 + .95 * Clamp01((u - .3f) / 3.6f), .05 + .9 * Clamp01((u - .3f) / 3.6f)),
        64 => u > 1 && u < 2.8f ? With(84, 76, .4, .5) : With(58, 52, .4, .5),
        65 => With(64, 70, (u > 1 && u < 1.8f) || (u > 3 && u < 3.6f) ? .98 : .3, .6),
        66 => u > .8f ? With(78, 52, .5, .5) : With(56, 72, .5, .5),
        67 => With(22, 24, .2, .2), 68 => With(97, 98, .9, .9), 69 => With(64, 70, .5, .6), 70 => With(92, 88, .9, .85), 71 => With(70, 66, .5, .5),
        72 => With(51, 59, .05 + .95 * Clamp01((u - .3f) / 3.6f), .05 + .9 * Clamp01((u - .3f) / 3.6f)),
        _ => With(64, 70, .55, .65)
    };
    Vitra.Render.SmartFx.BootClock = ch == 69 ? () => u - .2f : null;
    float hb = ch is 0 or 48 or 51 or 54 or 56 or 64 or 69 ? 287 : ch is 4 or 55 ? 291 : 308;
    hr = new SKRect(x + 8 * s, y + 50 * s, x + 372 * s, y + hb * s);
    // hero card only
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(170 * inA)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 22) }) c.DrawRoundRect(hr, 26, 26, sh);
    c.SaveLayer(new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * inA)) });
    c.ClipRoundRect(new SKRoundRect(hr, 26), antialias: true);
    heroCv.Clear(SKColors.Transparent); heroCv.Save(); heroCv.Translate(x, y - heroTop); heroCv.Scale(s); new Scene(heroCv, r, set, T, logo).Draw(380, 1080, "21:47"); heroCv.Restore();
    c.DrawBitmap(heroBmp, 0, heroTop);
    SKColor Col(float ux, float uy) { var q = P(ux, uy); int px = Math.Clamp((int)q.X, 0, W - 1), py = Math.Clamp((int)(q.Y - heroTop), 0, heroBmp.Height - 1); return heroBmp.GetPixel(px, py); }
    if (Environment.GetEnvironmentVariable("HERO_APPONLY") != "1") HeroFx(c, ch, t, u, s, x, y, P, Col, r);
    if (heroGrid)
    {
        using var gp = new SKPaint { Color = new SKColor(0, 255, 120, 110), StrokeWidth = 1 };
        for (int gx = 0; gx <= 380; gx += 20) c.DrawLine(P(gx, 0), P(gx, 400), gp);
        for (int gy = 40; gy <= 320; gy += 20) c.DrawLine(P(0, gy), P(380, gy), gp);
        for (int gx = 0; gx <= 380; gx += 40) Text(c, gx.ToString(), P(gx, 0).X + 14, P(0, 60).Y, 18, new SKColor(0, 255, 120), Fonts.Label);
        for (int gy = 60; gy <= 320; gy += 20) Text(c, gy.ToString(), P(4, 0).X + 16, P(0, gy).Y + 6, 18, new SKColor(0, 255, 120), Fonts.Label);
    }
    c.Restore();
    using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha((byte)(90 * inA)) }; c.DrawRoundRect(hr, 26, 26, fr);
}
void HeroFx(SKCanvas c, int ch, float t, float u, float s, float x, float y, Func<float, float, SKPoint> P, Func<float, float, SKColor> Col, Readout r)
{
    float U(float v) => v * s;
    void Parts(float ux, float uy, float vx, float vy, float grav, float spread, int n, int seed, float life, float r0, float r1, byte a, SKColor col, float blur = 5)
    {
        using var pp = new SKPaint { IsAntialias = true, MaskFilter = blur > 0 ? SKMaskFilter.CreateBlur(SKBlurStyle.Normal, blur * s) : null };
        for (int i = 0; i < n; i++)
        {
            float lf = life * (.7f + .6f * H01(seed + i * 13)), k = ((t + H01(seed + i * 7) * lf) % lf) / lf, rnd = H01(seed + i * 5) - .5f;
            float qx = ux + spread * rnd + vx * k * (1 + .6f * rnd) + 4 * MathF.Sin(t * 2 + i) * k, qy = uy + vy * k + grav * k * k;
            pp.Color = col.WithAlpha((byte)(a * Clamp01(k * 6) * (1 - k))); c.DrawCircle(P(qx, qy), U(r0 + (r1 - r0) * k), pp);
        }
    }
    void Steam(float ux, float uy, float vy, int n, int seed, float r1 = 22, byte a = 140, float spread = 10) => Parts(ux, uy, 0, vy, 0, spread, n, seed, 2.2f, 5, r1, a, new SKColor(235, 238, 245));
    void Bubbles(float x0, float x1, float yb, float yt, int n, int seed, float speed, float rmax, byte a = 190, Func<float, float>? halfW = null)
    {
        using var bf = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, (byte)(a / 5)) };
        using var bs = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.45f), Color = new SKColor(255, 255, 255, a) };
        for (int i = 0; i < n; i++)
        {
            float lf = (yb - yt) / speed * (.7f + .6f * H01(seed + i)), k = ((t + H01(seed + i * 3) * lf) % lf) / lf, by = yb - (yb - yt) * k;
            float cx = (x0 + x1) / 2, hw = halfW?.Invoke(by) ?? (x1 - x0) / 2, bx = cx + (H01(seed + i * 11) - .5f) * 1.7f * hw + 1.5f * MathF.Sin(t * 5 + i), rr = .8f + rmax * H01(seed + i * 17) * (.5f + .5f * k);
            if (k < .93f) { c.DrawCircle(P(bx, by), U(rr), bf); c.DrawCircle(P(bx, by), U(rr), bs); }
            else { float q = (k - .93f) / .07f; bs.Color = new SKColor(255, 255, 255, (byte)(a * (1 - q))); c.DrawCircle(P(bx, by), U(rr + 3 * q), bs); bs.Color = new SKColor(255, 255, 255, a); }
        }
    }
    void Wave(float x0, float x1, float surf, float amp, float ph, float tilt, SKColor col, float depth = 7)
    {
        float cx = (x0 + x1) / 2; using var path = new SKPath(); using var top = new SKPath();
        for (float ux = x0; ux <= x1 + .01f; ux += 1f)
        {
            float yy = surf + amp * MathF.Sin(ux * .11f + ph) + .5f * amp * MathF.Sin(ux * .27f - ph * 1.3f) + tilt * (ux - cx);
            var q = P(ux, yy); if (ux == x0) { path.MoveTo(q); top.MoveTo(q); } else { path.LineTo(q); top.LineTo(q); }
        }
        path.LineTo(P(x1, surf + amp + depth)); path.LineTo(P(x0, surf + amp + depth)); path.Close();
        using var fp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(P(0, surf - amp - 2), P(0, surf + amp + depth), new[] { Palette.Mix(col, SKColors.White, .25).WithAlpha(250), col.WithAlpha(235), col.WithAlpha(0) }, new[] { 0f, .55f, 1f }, SKShaderTileMode.Clamp) };
        c.DrawPath(path, fp);
        using var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.7f), Color = new SKColor(255, 255, 255, 190), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, U(.4f)) };
        c.DrawPath(top, hl);
    }
    void Glints(float x0, float x1, float y0, float y1, int n, int seed, SKColor col)
    {
        using var gp = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeWidth = U(.45f) };
        for (int i = 0; i < n; i++)
        {
            float k = .5f + .5f * MathF.Sin(t * (2 + 3 * H01(seed + i)) + i * 2.3f); if (k < .55f) continue; float a = (k - .55f) / .45f, rr = U(1 + 3 * a);
            var q = P(x0 + (x1 - x0) * H01(seed + i * 7), y0 + (y1 - y0) * H01(seed + i * 9)); gp.Color = col.WithAlpha((byte)(255 * a));
            c.DrawLine(q.X - rr, q.Y, q.X + rr, q.Y, gp); c.DrawLine(q.X, q.Y - rr, q.X, q.Y + rr, gp);
        }
    }
    void Boil(float cx, float cy, float rx, float ry, int n, int seed)
    {
        using var bp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
        for (int i = 0; i < n; i++)
        {
            float lf = .5f + .4f * H01(seed + i), k = ((t + H01(seed + i * 3) * lf) % lf) / lf; int cyc = (int)((t + H01(seed + i * 3) * lf) / lf);
            float a = H01(seed + i * 7 + cyc * 31) * MathF.PI * 2, d = MathF.Sqrt(H01(seed + i * 5 + cyc * 17)) * .85f;
            var q = P(cx + MathF.Cos(a) * rx * d, cy + MathF.Sin(a) * ry * d); bp.Color = new SKColor(255, 255, 255, (byte)(220 * (1 - k)));
            c.DrawOval(q.X, q.Y, U(1 + 4 * k), U(.5f + 2 * k), bp);
        }
    }
    void Flow((float, float)[] pts, int n, float speed, SKColor col, float size, float phase = 0)
    {
        float[] seg = new float[pts.Length]; float tot = 0; for (int i = 1; i < pts.Length; i++) { tot += MathF.Sqrt(MathF.Pow(pts[i].Item1 - pts[i - 1].Item1, 2) + MathF.Pow(pts[i].Item2 - pts[i - 1].Item2, 2)); seg[i] = tot; }
        SKPoint At(float d) { for (int i = 1; i < pts.Length; i++) if (d <= seg[i]) { float f = (d - seg[i - 1]) / Math.Max(.001f, seg[i] - seg[i - 1]); return P(pts[i - 1].Item1 + (pts[i].Item1 - pts[i - 1].Item1) * f, pts[i - 1].Item2 + (pts[i].Item2 - pts[i - 1].Item2) * f); } return P(pts[^1].Item1, pts[^1].Item2); }
        using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
        for (int j = 0; j < n; j++)
        {
            float d = ((t * speed + j * tot / n + phase) % tot + tot) % tot; bool big = j % 4 == 0;
            for (int tr = 0; tr < (big ? 5 : 1); tr++) { var q = At(Math.Max(0, d - tr * 3)); float rr = U(size * (big ? 1.6f : 1) * (1 - tr * .15f)); gp.Shader = SKShader.CreateRadialGradient(q, rr, new[] { Palette.Mix(col, SKColors.White, .6).WithAlpha((byte)(230 * (1 - tr * .17f))), col.WithAlpha(0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, rr, gp); }
        }
    }
    SKColor Avg(float ux, float uy) { int rr = 0, gg = 0, bb = 0; for (int i = 0; i < 9; i++) { var k = Col(ux + (i % 3 - 1) * 5, uy + (i / 3 - 1) * 5); rr += k.Red; gg += k.Green; bb += k.Blue; } var m = new SKColor((byte)(rr / 9), (byte)(gg / 9), (byte)(bb / 9)); return m; }
    float slosh = MathF.Sin(t * 1.9f);
    switch (ch)
    {
        case 0:
            foreach (var (x0, x1, surf, sd) in new[] { (52f, 150f, 134f, 1), (230f, 327f, 145f, 2) })
            {
                Bubbles(x0 + 6, x1 - 6, 250, surf + 4, 14, sd * 40, 45, 3.2f);
                Wave(x0 + 1, x1 - 1, surf - 1, 2.6f + 1.4f * MathF.Abs(slosh), t * 3.4f + sd, .09f * slosh, Avg((x0 + x1) / 2 - 18, surf + 45));
                Steam((x0 + x1) / 2, 104, -70, 12, sd * 7, 26, 120, 50);
            }
            break;
        case 1:
            foreach (var (cx, surf, sd) in new[] { (118f, 158f, 1), (262f, 166f, 2) })
            {
                Bubbles(cx - 45, cx + 45, 244, surf, 24, sd * 30, 55, 3.6f, 200, yy => Math.Max(6, 7 + (yy - 118) * .33f));
                Steam(cx, 104, -75, 14, sd * 13, 26, 150, 6);
                Parts(cx, 106, 0, -40, 0, 3, 6, sd * 77, .7f, 2, 7, 200, SKColors.White, 1.2f);
            }
            break;
        case 2:
            foreach (var (cx, surf, sd) in new[] { (122f, 168f, 1), (258f, 160f, 2) })
            {
                using var sw = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.7f), StrokeCap = SKStrokeCap.Round };
                for (int k = 0; k < 7; k++)
                {
                    float yy = surf + 8 + (244 - surf - 8) * k / 6f, ang = (t * 260 + k * 47 + sd * 90) % 360; var o = P(cx - 21, yy - 3.5f); var o2 = P(cx + 21, yy + 3.5f);
                    sw.Color = new SKColor(255, 255, 255, 120); c.DrawArc(new SKRect(o.X, o.Y, o2.X, o2.Y), ang, 110, false, sw);
                }
                Bubbles(cx - 4, cx + 4, 248, surf + 2, 16, sd * 50, 70, 2.2f);
                Wave(cx - 25, cx + 25, surf - 1, 2.2f, t * 4.5f + sd, .05f * slosh, Avg(cx - 8, surf + 30));
            }
            break;
        case 3:
            Boil(172, 108, 48, 7, 26, 3);
            Steam(172, 104, -60, 10, 9, 24, 110, 70);
            foreach (float side in new[] { -1f, 1f }) Parts(172 + side * 46, 110, side * 25, 150, 40, 10, 14, (int)(side * 9 + 20), 2.6f, 5, 24, 150, new SKColor(215, 235, 255));
            Parts(172, 278, 0, -6, 0, 200, 14, 61, 3f, 12, 30, 110, new SKColor(215, 235, 255));
            break;
        case 4:
        {
            float[] cxs = { 71.5f, 130.7f, 190, 249, 308 }, surfs = { 134.4f, 128.9f, 162.2f, 167.8f, 175.9f };
            for (int i = 0; i < 5; i++)
            {
                Bubbles(cxs[i] - 9, cxs[i] + 9, 226, surfs[i] + 3, 8, i * 21, 40, 1.8f);
                Wave(cxs[i] - 14, cxs[i] + 14, surfs[i] - 1, 1.8f + .8f * MathF.Abs(slosh), t * 3.8f + i * 1.1f, .06f * MathF.Sin(t * 1.9f - i * .7f), Avg(cxs[i] + 4, surfs[i] + 22), 5);
            }
            break;
        }
        case 5:
        {
            float[] cubes = { 101, 140, 173, 207, 240, 276 };
            using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
            for (int i = 0; i < cubes.Length; i++)
                for (int k = 0; k < 2; k++)
                {
                    float q = ((t * .55f + H01(i) + k * .5f) % 1f); var o = P(cubes[i], 161); rp.Color = new SKColor(220, 245, 255, (byte)(200 * (1 - q)));
                    c.DrawOval(o.X, o.Y, U(6 + 20 * q), U(1.5f + 4 * q), rp);
                }
            using var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.4f), Color = new SKColor(255, 255, 255, 110) };
            for (int k = 0; k < 4; k++) { using var pth = new SKPath(); for (float ux = 84; ux <= 294; ux += 2) { var q = P(ux, 165 + k * 22 + 2 * MathF.Sin(ux * .08f + t * 2.4f + k)); if (ux == 84) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, sh); }
            Bubbles(90, 290, 262, 166, 18, 5, 22, 1.5f, 150);
            Parts(189, 150, 0, -30, 0, 200, 16, 7, 3f, 8, 24, 70, new SKColor(220, 240, 255));
            Glints(84, 294, 160, 255, 14, 9, SKColors.White);
            break;
        }
        case 6:
        {
            var o = P(187, 191); float spd = 2f + 5f * (float)r.CpuRows.First().Fill;
            using var sp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
            for (int i = 0; i < 18; i++)
            {
                using var pth = new SKPath(); float a0 = i / 18f * MathF.PI * 2 + t * spd;
                for (int k = 0; k <= 20; k++) { float rr = 88 - k * 3.4f, a = a0 + k * .09f; var q = new SKPoint(o.X + MathF.Cos(a) * U(rr), o.Y + MathF.Sin(a) * U(rr)); if (k == 0) pth.MoveTo(q); else pth.LineTo(q); }
                sp.StrokeWidth = U(.8f); sp.Shader = SKShader.CreateRadialGradient(o, U(90), new[] { new SKColor(150, 230, 255, 0), new SKColor(150, 230, 255, 150) }, SKShaderTileMode.Clamp); c.DrawPath(pth, sp);
            }
            using var bs = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.45f), Color = new SKColor(255, 255, 255, 200) };
            for (int i = 0; i < 26; i++) { float k = ((t * .5f + H01(i)) % 1f), rr = 85 * (1 - k), a = H01(i + 9) * 6.28f + t * spd + k * 3; c.DrawCircle(o.X + MathF.Cos(a) * U(rr), o.Y + MathF.Sin(a) * U(rr), U(1 + 1.6f * H01(i + 3)), bs); }
            break;
        }
        case 7:
        {
            c.Save(); c.ClipRect(new SKRect(P(109, 102).X, P(109, 102).Y, P(264, 250).X, P(264, 250).Y));
            for (int k = 0; k < 4; k++)
            {
                float q = ((t * .45f + k * .25f) % 1f), yy = 250 - 150 * q; var a = P(0, yy - 10); var b = P(0, yy + 10);
                using var hp = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(a, b, new[] { new SKColor(255, 110, 30, 0), new SKColor(255, 110, 30, (byte)(110 * MathF.Sin(MathF.PI * q))), new SKColor(255, 110, 30, 0) }, SKShaderTileMode.Clamp) };
                c.DrawRect(new SKRect(P(109, 0).X, a.Y, P(264, 0).X, b.Y), hp);
            }
            c.Restore();
            using var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.6f), Color = new SKColor(255, 220, 190, 60), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(.6f)) };
            for (int i = 0; i < 9; i++) { using var pth = new SKPath(); float bx = 115 + i * 18; for (float uy = 100; uy >= 55; uy -= 1.5f) { var q = P(bx + 3 * MathF.Sin(uy * .25f + t * 6 + i), uy); if (uy == 100) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, sh); }
            foreach (float px in new[] { 155f, 169f, 183f, 196f }) Steam(px, 90, -40, 5, (int)px, 12, 110, 3);
            break;
        }
        case 8:
        {
            using var fp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            foreach (var (x0, x1, sd) in new[] { (62f, 143f, 1), (199f, 273f, 2) })
                for (int i = 0; i < 9; i++)
                {
                    float k = ((t * .6f + i / 9f) % 1f), ux = x0 + (x1 - x0) * k; var q = P(ux, 139);
                    fp.Shader = SKShader.CreateRadialGradient(q, U(4), new[] { new SKColor(255, 255, 255, 220), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp); c.DrawOval(q.X, q.Y, U(4), U(1.6f), fp);
                }
            using var ap = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
            foreach (var (cx, sd) in new[] { (101f, 0), (189f, 1), (278f, 2) })
                for (int k = 0; k < 3; k++) { float q = ((t * .7f + k / 3f + sd * .2f) % 1f); var o = P(cx, 208); ap.Color = new SKColor(180, 230, 255, (byte)(120 * (1 - q))); c.DrawCircle(o, U(28 + 26 * q), ap); }
            Bubbles(62, 143, 141, 137, 0, 0, 1, 1);
            break;
        }
        case 9:
        {
            c.Save(); c.ClipRect(new SKRect(P(126, 86).X, P(126, 86).Y, P(257, 286).X, P(257, 286).Y));
            using var fp = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(6)) };
            for (int i = 0; i < 16; i++) { float a = t * (.8f + .4f * H01(i)) + i * .9f, yy = 100 + 180 * H01(i + 5) + 6 * MathF.Sin(t + i); var q = P(191 + MathF.Cos(a) * 52, yy + MathF.Sin(a) * 6); fp.Color = new SKColor(220, 240, 255, (byte)(55 + 45 * MathF.Sin(a))); c.DrawCircle(q, U(14 + 8 * H01(i + 2)), fp); }
            c.Restore();
            Glints(130, 252, 95, 280, 20, 4, new SKColor(220, 245, 255));
            Parts(191, 282, 0, 8, 0, 120, 16, 33, 3f, 10, 28, 120, new SKColor(215, 235, 255));
            break;
        }
        case 10:
        {
            float[] cxs = { 115, 165, 214, 264 };
            for (int i = 0; i < 4; i++)
            {
                Bubbles(cxs[i] - 12, cxs[i] + 12, 172, 149, 6, i * 9, 18, 1.4f);
                Wave(cxs[i] - 16.5f, cxs[i] + 16.5f, 146, 1.6f + 1.2f * MathF.Abs(MathF.Sin(t * 2.2f - i * .9f)), t * 4 - i * 1.2f, .08f * MathF.Sin(t * 2.2f - i * .9f), Avg(cxs[i] + 4, 162), 5);
            }
            break;
        }
        case 11:
        {
            Bubbles(240, 295, 250, 181, 14, 3, 38, 2.6f);
            Wave(239, 296, 178, 2.2f + 1.2f * MathF.Abs(slosh), t * 3.6f, .07f * slosh, Avg(270, 215));
            var pts = new List<SKPoint>(); for (int k = 0; k < 8; k++) { float yy = 122 + k * 17; pts.Add(P(k % 2 == 0 ? 80 : 198, yy)); pts.Add(P(k % 2 == 0 ? 198 : 80, yy + 8)); }
            using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            for (int j = 0; j < 3; j++)
            {
                float pos = ((t * .35f + j / 3f) % 1f) * (pts.Count - 1); int i0 = (int)pos; float f = pos - i0; var a = pts[i0]; var b = pts[Math.Min(i0 + 1, pts.Count - 1)]; var q = new SKPoint(a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f);
                gp.Shader = SKShader.CreateRadialGradient(q, U(9), new[] { new SKColor(170, 240, 255, 230), new SKColor(80, 200, 255, 0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, U(9), gp);
            }
            using var dp = new SKPaint { IsAntialias = true };
            for (int i = 0; i < 12; i++)
            {
                float lf = 3f + 2 * H01(i), k = ((t + H01(i + 4) * lf) % lf) / lf, dx = 62 + 255 * H01(i * 7 + 1), dy = 103 + 150 * k * k;
                if (dx > 76 && dx < 205 && dy > 112) continue;
                using var tr = new SKPaint { IsAntialias = true, StrokeWidth = U(.5f), Color = new SKColor(230, 245, 255, 80) }; c.DrawLine(P(dx, 103), P(dx, dy), tr);
                dp.Color = new SKColor(235, 248, 255, 220); c.DrawCircle(P(dx, dy), U(1.2f), dp);
            }
            break;
        }
        case 12:
            foreach (float side in new[] { -1f, 1f }) Parts(157 + side * 3, 117, side * 55, -45, 0, 3, 16, (int)(side * 5 + 40), 1.1f, 3, 15, 200, new SKColor(225, 240, 255), 3);
            Steam(157, 110, -60, 10, 4, 24, 120, 8);
            {
                float grow = Clamp01(u / 3.5f), ft = 292 - 150 * grow;
                c.Save(); c.ClipRect(new SKRect(P(121, 128).X, P(121, 128).Y, P(207, 292).X, P(207, 292).Y));
                using var fg = new SKPaint { Shader = SKShader.CreateLinearGradient(P(0, ft), P(0, 292), new[] { new SKColor(235, 248, 255, 0), new SKColor(235, 248, 255, 120), new SKColor(245, 252, 255, 190) }, new[] { 0f, .35f, 1f }, SKShaderTileMode.Clamp) };
                c.DrawRect(new SKRect(P(121, ft).X, P(121, ft).Y, P(207, 292).X, P(207, 292).Y), fg);
                using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.3f), Color = new SKColor(255, 255, 255, 170), StrokeCap = SKStrokeCap.Round };
                for (int i = 0; i < 22; i++)
                {
                    float cx = 124 + 80 * H01(i + 3), cy = ft + 8 + (292 - ft) * H01(i + 8), rr = 1.5f + 2.5f * H01(i + 5); if (cy > 290) continue;
                    for (int k = 0; k < 6; k++) { float a = k * MathF.PI / 3 + i; c.DrawLine(P(cx, cy), P(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr), fr); }
                }
                c.Restore();
                Glints(120, 208, 140, 292, 12, 11, SKColors.White);
            }
            Parts(165, 292, 0, 6, 0, 120, 12, 71, 3f, 8, 22, 110, new SKColor(215, 235, 255));
            break;
        case 13:
        {
            var path = new[] { (81f, 147f), (300f, 147f), (300f, 183f), (82f, 183f), (82f, 211f), (304f, 211f) };
            float[] segs = new float[path.Length]; float tot = 0; for (int i = 1; i < path.Length; i++) { tot += MathF.Abs(path[i].Item1 - path[i - 1].Item1) + MathF.Abs(path[i].Item2 - path[i - 1].Item2); segs[i] = tot; }
            SKPoint At(float d) { for (int i = 1; i < path.Length; i++) if (d <= segs[i]) { float f = (d - segs[i - 1]) / (segs[i] - segs[i - 1]); return P(path[i - 1].Item1 + (path[i].Item1 - path[i - 1].Item1) * f, path[i - 1].Item2 + (path[i].Item2 - path[i - 1].Item2) * f); } return P(path[^1].Item1, path[^1].Item2); }
            using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            for (int j = 0; j < 22; j++)
            {
                float d = ((t * 130 + j * tot / 22f) % tot); var q = At(d); bool pulse = j % 5 == 0;
                gp.Shader = SKShader.CreateRadialGradient(q, U(pulse ? 9 : 4), new[] { new SKColor(220, 255, 220, pulse ? (byte)240 : (byte)170), new SKColor(80, 255, 120, 0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, U(pulse ? 9 : 4), gp);
            }
            break;
        }
        case 14:
            foreach (var (cx, rx, sd) in new[] { (123f, 34f, 1), (258f, 33f, 2) })
            {
                Boil(cx, 132, rx, 6.5f, 18, sd * 9);
                Steam(cx, 126, -55, 8, sd * 3, 20, 110, 40);
                foreach (float side in new[] { -1f, 1f }) Parts(cx + side * rx, 134, side * 18, 115, 30, 8, 9, sd * 20 + (int)side * 3 + 5, 2.6f, 4, 20, 150, new SKColor(215, 235, 255));
            }
            Parts(190, 255, 0, -5, 0, 180, 16, 88, 3f, 12, 30, 110, new SKColor(215, 235, 255));
            break;
        case 16:
        {
            float[] xs = { 100, 159, 219, 280 };
            for (int i = 0; i < 4; i++) Bubbles(xs[i] - 22, xs[i] + 22, 250, 128, 22, i * 31, 45, 1.6f, 180);
            Bubbles(92, 108, 195, 128, 14, 91, 70, 1.2f, 210); Bubbles(150, 168, 205, 128, 14, 93, 70, 1.2f, 210);
            using var wl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.6f), Color = new SKColor(200, 255, 230, 170) };
            for (int k = 0; k < 2; k++) { using var pth = new SKPath(); for (float ux = 62; ux <= 320; ux += 2) { var q = P(ux, 126 + k * 4 + 1.6f * MathF.Sin(ux * .09f + t * (3 + k) + k)); if (ux == 62) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, wl); }
            Parts(190, 118, 0, -35, 0, 230, 14, 5, 2.6f, 8, 22, 70, new SKColor(220, 255, 240));
            break;
        }
        case 17:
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
        case 18:
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                Boil(cx, 199, 44, 7, 26, sd * 7);
                Bubbles(cx - 40, cx + 40, 250, 202, 18, sd * 19, 45, 4.5f, 200);
                Steam(cx, 166, -90, 16, sd * 11, 30, 150, 60);
                Parts(cx + 50, 172, 18, -50, 0, 4, 6, sd * 23, 1.2f, 3, 12, 170, SKColors.White, 2);
            }
            break;
        case 19:
        {
            using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
            using var rs = new SKPaint { IsAntialias = true, StrokeWidth = U(.4f), StrokeCap = SKStrokeCap.Round };
            foreach (var (x0, x1, top, sd) in new[] { (70f, 166f, 165f, 1), (214f, 310f, 158f, 2) })
            {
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
        case 20:
            foreach (var (cx, surf, sd) in new[] { (118f, 192f, 1), (262f, 174f, 2) })
            {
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
        case 21:
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                var zz = new[] { (cx - 16, 128f), (cx + 16, 140f), (cx - 16, 160f), (cx + 16, 172f), (cx - 16, 192f), (cx + 16, 204f), (cx - 16, 222f), (cx, 238f) };
                using var dp = new SKPaint { IsAntialias = true };
                for (int j = 0; j < 5; j++)
                {
                    float pos = ((t * .55f + j / 5f + sd * .1f) % 1f) * (zz.Length - 1); int i0 = (int)pos; float f = pos - i0; var a = zz[i0]; var b = zz[Math.Min(i0 + 1, zz.Length - 1)];
                    var q = P(a.Item1 + (b.Item1 - a.Item1) * f, a.Item2 + (b.Item2 - a.Item2) * f); dp.Color = new SKColor(200, 235, 255, 230); c.DrawCircle(q, U(2.2f), dp);
                    dp.Color = new SKColor(255, 255, 255, 200); c.DrawCircle(q.X - U(.6f), q.Y - U(.6f), U(.7f), dp);
                }
                using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
                float rq = (t * 2.75f + sd * .3f) % 1f; rp.Color = new SKColor(255, 255, 255, (byte)(200 * (1 - rq))); var o = P(cx, 240); c.DrawOval(o.X, o.Y, U(4 + 12 * rq), U(1 + 2.5f * rq), rp);
            }
            break;
        case 22:
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                Parts(cx, 140, 10, -95, 0, 18, 26, sd * 17, 3f, 9, 38, 170, new SKColor(235, 238, 245), 6);
                Parts(cx, 140, 25, -60, 0, 10, 10, sd * 29, 2.2f, 6, 24, 120, new SKColor(245, 245, 250), 4);
            }
            break;
        case 23:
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
        case 24:
            foreach (var (lx, rx, ll, rl, sd) in new[] { (91.7f, 142.8f, 180.6f, 211f, 1), (236f, 288f, 175f, 215.6f, 2) })
            {
                float d = 9 * MathF.Sin(t * 2.4f + sd);
                var lc = Avg(lx, ll + 30); var rc = Avg(rx, rl + 25);
                foreach (var (ax, lvl, dd, col) in new[] { (lx, ll, d, lc), (rx, rl, -d, rc) })
                {
                    using var lp = new SKPaint { IsAntialias = true, Color = col }; using var bg = new SKPaint { IsAntialias = true, Color = new SKColor(52, 58, 64) };
                    var a = P(ax - 3.6f, lvl - Math.Max(0, dd)); var b = P(ax + 3.6f, lvl + Math.Max(0, -dd));
                    if (dd > 0) c.DrawRect(new SKRect(a.X, a.Y, b.X, P(0, lvl + 1).Y), lp); else c.DrawRect(new SKRect(a.X, P(0, lvl - 1).Y, b.X, b.Y), bg);
                    using var hl = new SKPaint { IsAntialias = true, StrokeWidth = U(.8f), Color = new SKColor(255, 255, 255, 220) }; float my = lvl - dd; c.DrawLine(P(ax - 3.6f, my), P(ax + 3.6f, my), hl);
                }
            }
            break;
        case 25:
            foreach (var (x0, x1, top, sd) in new[] { (70f, 169f, 195f, 1), (214f, 311f, 193f, 2) })
            {
                float sl = MathF.Sin(t * 1.7f + sd);
                Wave(x0 + 1, x1 - 1, top + 1, 2.4f + 1.2f * MathF.Abs(sl), t * 3 + sd, .1f * sl, Avg((x0 + x1) / 2, top + 25), 6);
                Bubbles(x0 + 4, x1 - 4, 236, top + 4, 10, sd * 11, 25, 2f);
            }
            break;
        case 26:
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
        case 27:
        {
            var o = P(190, 166);
            using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.8f) };
            for (int k = 0; k < 4; k++) { float q = (t * .45f + k * .25f) % 1f; rp.Color = new SKColor(255, 200, 150, (byte)(170 * (1 - q))); c.DrawOval(o.X, o.Y, U(10 + 105 * q), U(6 + 62 * q), rp); }
            using var dp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            for (int i = 0; i < 26; i++) { float a = H01(i) * 6.28f, q = 1 - ((t * .35f + H01(i + 7)) % 1f); var pq = new SKPoint(o.X + MathF.Cos(a) * U(110 * q), o.Y + MathF.Sin(a) * U(66 * q)); dp.Shader = SKShader.CreateRadialGradient(pq, U(3), new[] { new SKColor(140, 210, 255, (byte)(220 * Math.Min(1, q * 3))), new SKColor(140, 210, 255, 0) }, SKShaderTileMode.Clamp); c.DrawCircle(pq, U(3), dp); }
            break;
        }
        case 28:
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
        case 29:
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
        case 30:
        {
            using var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.6f), Color = new SKColor(255, 200, 150, 80), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(.6f)) };
            for (int i = 0; i < 10; i++) { using var pth = new SKPath(); float bx = 135 + i * 16; for (float uy = 130; uy >= 80; uy -= 1.5f) { var q = P(bx + 3 * MathF.Sin(uy * .25f + t * 6 + i), uy); if (uy == 130) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, sh); }
            float pg = .5f + .5f * MathF.Sin(t * 2.5f); using var gl = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(P(0, 128), P(0, 158), new[] { new SKColor(255, 110, 40, (byte)(90 * pg)), new SKColor(255, 110, 40, 0) }, SKShaderTileMode.Clamp) }; c.DrawRect(new SKRect(P(129, 128).X, P(129, 128).Y, P(287, 158).X, P(287, 158).Y), gl);
            using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.35f), StrokeCap = SKStrokeCap.Round, Color = new SKColor(240, 250, 255, 210) };
            for (int i = 0; i < 24; i++) { float cx = 132 + 152 * H01(i + 3), cy = 236 + 8 * H01(i + 7), rr = 1.5f + 2.5f * H01(i + 5); for (int k = 0; k < 6; k++) { float a = k * MathF.PI / 3 + i; c.DrawLine(P(cx, cy), P(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr), fr); } }
            Glints(130, 286, 214, 244, 14, 8, new SKColor(220, 245, 255));
            Parts(208, 244, 0, 40, 0, 150, 16, 21, 2.8f, 6, 22, 130, new SKColor(215, 235, 255));
            break;
        }
        case 31:
            foreach (var (cx, surf, sd) in new[] { (118f, 198f, 1), (262f, 193f, 2) })
            {
                Bubbles(cx - 38, cx + 38, 262, surf + 2, 22, sd * 9, 50, 5.5f, 210, yy => MathF.Sqrt(Math.Max(20, 44 * 44 - (yy - 224) * (yy - 224))) * .85f);
                Boil(cx, surf + 1, 38, 5, 18, sd * 3);
                Steam(cx, 120, -70, 12, sd * 5, 24, 140, 6);
            }
            break;
        case 32:
            foreach (var (x0, x1, top, bot, px, sd) in new[] { (68f, 151f, 170.6f, 222f, 85.6f, 1), (196f, 320f, 166.7f, 224f, 215f, 2) })
            {
                c.Save(); c.ClipRect(new SKRect(P(x0, top).X, P(x0, top).Y, P(x1, bot).X, P(x1, bot).Y));
                using var sp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.8f), BlendMode = SKBlendMode.Plus };
                for (int i = 0; i < 6; i++) { using var pth = new SKPath(); float y0 = top + 6 + i * (bot - top - 8) / 6; for (float ux = x0; ux <= x1; ux += 2) { var q = P(ux, y0 + 3 * MathF.Sin(ux * .12f - t * 4 + i)); if (ux == x0) pth.MoveTo(q); else pth.LineTo(q); } sp.Shader = SKShader.CreateLinearGradient(P(x0 + ((t * 60 + i * 30) % (x1 - x0 + 60)) - 60, 0), P(x0 + ((t * 60 + i * 30) % (x1 - x0 + 60)), 0), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 120), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp); c.DrawPath(pth, sp); }
                c.Restore();
                Bubbles(x0 + 4, x1 - 4, bot - 2, top + 3, 12, sd * 9, 30, 2f);
                Wave(x0 + 1, x1 - 1, top, 1.6f + .8f * MathF.Abs(slosh), t * 3.6f + sd, .05f * slosh, Avg((x0 + x1) / 2 + 10, top + 25), 5);
                Parts(px, top - 4, 0, 12, 0, 3, 8, sd * 5, .6f, 1.5f, 3.5f, 220, SKColors.White, 0);
            }
            break;
        case 33:
            Bubbles(236, 249, 232, 196, 12, 7, 45, 1.6f);
            Wave(234.5f, 250.5f, 194, 1.3f, t * 4, .05f * slosh, Avg(243, 215), 4);
            Flow(new[] { (168f, 140.6f), (236f, 140.6f) }, 5, 60, new SKColor(255, 150, 200), 2.5f);
            Flow(new[] { (86f, 219f), (210f, 219f) }, 6, 70, new SKColor(255, 170, 80), 2.5f);
            Bubbles(131, 160, 163, 146, 6, 3, 15, 1.4f);
            foreach (float fy in new[] { 141.7f, 196.2f }) { using var ap = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) }; for (int k = 0; k < 2; k++) { float q = (t * .8f + k * .5f) % 1f; ap.Color = new SKColor(180, 255, 230, (byte)(120 * (1 - q))); c.DrawCircle(P(289, fy), U(20 + 14 * q), ap); } }
            break;
        case 34:
            foreach (var (x0, x1, top, sd) in new[] { (77f, 170.5f, 151.7f, 1), (209f, 303f, 146f, 2) })
            {
                Bubbles(x0 + 4, x1 - 4, 214, top + 3, 12, sd * 13, 28, 2f);
                Wave(x0 + 1, x1 - 1, top, 1.8f + .8f * MathF.Abs(slosh), t * 3.4f + sd, .05f * slosh, Avg((x0 + x1) / 2 + 10, top + 30), 5);
            }
            Flow(new[] { (123f, 216f), (123f, 253.4f), (284f, 253.4f) }, 8, 70, new SKColor(255, 200, 90), 2.6f);
            Flow(new[] { (255.6f, 216f), (255.6f, 253.4f), (95.6f, 253.4f) }, 8, 70, new SKColor(255, 150, 210), 2.6f, 20);
            Flow(new[] { (62f, 274f), (318f, 274f) }, 7, 90, new SKColor(150, 220, 255), 2.4f);
            break;
        case 35:
        {
            float[] xs = { 90, 140, 190, 240, 289 }, tops = { 156, 148, 173, 188, 99 };
            for (int i = 0; i < 5; i++)
            {
                Bubbles(xs[i] - 10, xs[i] + 10, 254, tops[i] + 2, 12, i * 17, 55, 1.4f, 200);
                using var fp = new SKPaint { IsAntialias = true }; for (int j = 0; j < 9; j++) { float a = (j / 9f) * 6.28f + t * 1.5f + i; fp.Color = new SKColor(255, 255, 255, (byte)(150 + 60 * MathF.Sin(t * 4 + j))); c.DrawCircle(P(xs[i] + MathF.Cos(a) * 8 * H01(j + i * 9), tops[i] - 1.5f + MathF.Sin(a) * 2), U(1.4f + 1.2f * H01(j + 3)), fp); }
                if (i < 2) Steam(xs[i], tops[i] - 4, -60, 7, i * 9 + 1, 16, 110, 6);
            }
            break;
        }
        case 36:
            foreach (var (cx, ltop, col, sd) in new[] { (118f, 161f, new SKColor(255, 230, 90), 1), (262f, 161f, new SKColor(255, 150, 60), 2) })
            {
                using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                for (int j = 0; j < 7; j++)
                {
                    float k = (t * .25f + j / 7f) % 1f, yy = 262 - (262 - ltop) * k, a = (262 - yy) / 32f * MathF.PI * 2 + sd, front = MathF.Sin(a);
                    for (int tr = 0; tr < 5; tr++) { float a2 = a - tr * .12f, y2 = yy + tr * .6f; var q = P(cx + 37 * MathF.Cos(a2), y2 + 4 * MathF.Sin(a2)); float rr = U(3.6f * (1 - tr * .15f)); gp.Shader = SKShader.CreateRadialGradient(q, rr, new[] { Palette.Mix(col, SKColors.White, .6).WithAlpha((byte)((front > 0 ? 240 : 110) * (1 - tr * .18f))), col.WithAlpha(0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, rr, gp); }
                }
            }
            break;
        case 37:
            foreach (var (cx, top, sd) in new[] { (118f, 205.6f, 1), (262f, 197f, 2) })
            {
                c.Save(); c.ClipRect(new SKRect(P(cx - 48, top + 2).X, P(cx - 48, top + 2).Y, P(cx + 48, 278).X, P(cx + 48, 278).Y));
                using var sp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(1.2f), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(.8f)) };
                for (int i = 0; i < 5; i++) { using var pth = new SKPath(); for (float a = 0; a <= 6.3f; a += .1f) { float rr = 12 + i * 7 + 3 * MathF.Sin(a * 3 + t * 2); var q = P(cx + MathF.Cos(a + t * (.6f + i * .15f) * (i % 2 == 0 ? 1 : -1)) * rr * 1.3f, top + 38 + MathF.Sin(a + t * .6f) * rr * .45f); if (a == 0) pth.MoveTo(q); else pth.LineTo(q); } sp.Color = new SKColor(255, 240, 200, (byte)(60 + 30 * MathF.Sin(t * 2 + i))); c.DrawPath(pth, sp); }
                c.Restore();
                Glints(cx - 40, cx + 40, 150, top + 70, 12, sd * 7, new SKColor(255, 240, 200));
                Parts(cx, top - 2, 0, -60, 0, 50, 10, sd * 11, 2.6f, .8f, 1.6f, 230, new SKColor(255, 240, 190), .5f);
            }
            break;
        case 38:
            foreach (var (cx, surf, sd) in new[] { (118.6f, 178f, 1), (262f, 171f, 2) })
            {
                Wave(cx - 19, cx + 19, surf, 1.5f + 1.5f * MathF.Abs(MathF.Sin(t * 2 + sd)), t * 4 + sd, .05f * slosh, Avg(cx + 6, surf + 30), 5);
                float k = (t * .6f + sd * .5f) % 1f; using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(230, 245, 255, 230) };
                if (k < .3f) c.DrawCircle(P(cx, 100 + (surf - 100) * (k / .3f) * (k / .3f)), U(1.8f), dp);
                else { float q = (k - .3f) / .7f; using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) }; for (int rr = 0; rr < 2; rr++) { float rad = (q - rr * .2f) * 18; if (rad <= 0) continue; rp.Color = new SKColor(255, 255, 255, (byte)(220 * (1 - q))); var o = P(cx, surf); c.DrawOval(o.X, o.Y, U(rad), U(rad * .3f), rp); } }
                Bubbles(cx - 15, cx + 15, 258, surf + 3, 10, sd * 13, 30, 1.8f);
            }
            break;
        case 39:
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
        case 40:
            foreach (var (cx, surf, fx, sd) in new[] { (118f, 222f, 119f, 1), (262f, 216.7f, 263f, 2) })
            {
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
        case 41:
            foreach (var (cx, surf, sd) in new[] { (118f, 212f, 1), (262f, 207f, 2) })
            {
                for (int st = 0; st < 5; st++) Bubbles(cx - 20 + st * 10 - 1, cx - 20 + st * 10 + 1, 278, surf + 1, 7, sd * 30 + st * 7, 70 + 20 * H01(st), 1.1f, 220);
                using var fp = new SKPaint { IsAntialias = true }; for (int j = 0; j < 16; j++) { float xx = cx - 22 + 44 * H01(j + sd * 13); fp.Color = new SKColor(255, 255, 255, (byte)(140 + 80 * MathF.Sin(t * 5 + j))); c.DrawCircle(P(xx, surf - 1 + 1.2f * MathF.Sin(t * 6 + j)), U(1 + 1.4f * H01(j + 2)), fp); }
                Bubbles(cx - 4, cx + 4, surf - 2, 125, 6, sd * 50, 40, 1f, 180);
            }
            break;
        case 42:
            foreach (var (col, ph) in new[] { (new SKColor(255, 210, 80), 0f), (new SKColor(255, 140, 50), MathF.PI) })
            {
                using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                for (int j = 0; j < 9; j++)
                {
                    float k = (t * .22f + j / 9f) % 1f, yy = 266 - (266 - 168) * k, a = (266 - yy) / 26f * MathF.PI * 2 + ph;
                    for (int tr = 0; tr < 5; tr++) { float a2 = a - tr * .13f; var q = P(190 + 45 * MathF.Cos(a2), yy + tr * .5f + 4 * MathF.Sin(a2)); float rr = U(3.6f * (1 - tr * .15f)); gp.Shader = SKShader.CreateRadialGradient(q, rr, new[] { Palette.Mix(col, SKColors.White, .6).WithAlpha((byte)((MathF.Sin(a) > 0 ? 240 : 100) * (1 - tr * .18f))), col.WithAlpha(0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, rr, gp); }
                }
            }
            break;
        case 43:
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                c.Save(); c.ClipRect(new SKRect(P(cx - 22, 118).X, P(cx - 22, 118).Y, P(cx + 22, 268).X, P(cx + 22, 268).Y));
                using var cp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.6f), Color = new SKColor(200, 235, 255, 70), BlendMode = SKBlendMode.Plus };
                for (int i = 0; i < 10; i++) { using var pth = new SKPath(); float y0 = 120 + i * 15; for (float ux = cx - 22; ux <= cx + 22; ux += 1.5f) { var q = P(ux, y0 + 4 * MathF.Sin(ux * .3f + t * 2.2f + i)); if (ux == cx - 22) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, cp); }
                c.Restore();
                Bubbles(cx - 16, cx + 16, 266, 122, 10, sd * 23, 25, 1.4f, 170);
                using var gl = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(P(0, 118 + ((t * 50) % 150)), P(0, 138 + ((t * 50) % 150)), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp) };
                c.DrawRect(new SKRect(P(cx - 22, 118).X, P(cx - 22, 118).Y, P(cx + 22, 268).X, P(cx + 22, 268).Y), gl);
            }
            break;
        case 44:
            foreach (var (cx, col, sd) in new[] { (118f, new SKColor(255, 220, 120), 1), (262f, new SKColor(255, 200, 120), 2) })
            {
                Parts(cx + 40, 146, -30, -10, 0, 4, 8, sd * 5, 1.4f, 3, 9, 160, new SKColor(240, 240, 248), 2);
                using var dp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
                for (int j = 0; j < 5; j++) { float k = (t * .3f + j / 5f) % 1f, yy = 125 + 120 * k, a = k * 7 * 6.28f; var q = P(cx + 16 * MathF.Cos(a), yy + 3 * MathF.Sin(a)); dp.Shader = SKShader.CreateRadialGradient(q, U(3.5f), new[] { col.WithAlpha(230), col.WithAlpha(0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, U(3.5f), dp); }
                float dk = (t * .9f + sd * .3f) % 1f; using var drp = new SKPaint { IsAntialias = true, Color = new SKColor(230, 240, 255, (byte)(230 * (1 - dk))) };
                c.DrawCircle(P(cx - 40 + 6 * dk, 252 + 30 * dk * dk), U(1.6f), drp);
            }
            break;
        case 45:
            foreach (var (cx, surf, sd) in new[] { (118f, 180.6f, 1), (262f, 176f, 2) })
            {
                using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(230, 245, 255, 230) };
                using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f) };
                for (int i = 0; i < 3; i++) { float k = (t * .7f + i / 3f + sd * .2f) % 1f, dx = cx - 12 + 12 * i; if (k < .4f) c.DrawCircle(P(dx, 187 + 6 * (k / .4f)), U(1.2f), dp); else { float q = (k - .4f) / .6f; rp.Color = new SKColor(255, 255, 255, (byte)(180 * (1 - q))); var o = P(dx, 194); c.DrawOval(o.X, o.Y, U(2 + 9 * q), U(.6f + 2 * q), rp); } }
                Parts(cx, 125, 0, -15, 0, 40, 10, sd * 9, 3f, 8, 18, 90, new SKColor(220, 240, 255));
                Parts(cx, 128, 0, 20, 0, 50, 6, sd * 19, 3f, 6, 14, 70, new SKColor(220, 240, 255));
                for (int i = 0; i < 6; i++) { float lf = 3f + H01(i), k = ((t + H01(i + 4 + sd) * lf) % lf) / lf, side = i % 2 == 0 ? -1 : 1, dx = cx + side * (31 + 1.5f * H01(i)), dy = 140 + 140 * k * k; using var tr = new SKPaint { IsAntialias = true, StrokeWidth = U(.4f), Color = new SKColor(230, 245, 255, 70) }; c.DrawLine(P(dx, 140), P(dx, dy), tr); c.DrawCircle(P(dx, dy), U(1f), dp); }
                Bubbles(cx - 26, cx + 26, 278, 192, 8, sd * 3, 22, 1.5f);
            }
            break;
        case 46:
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
        case 47:
        {
            using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            foreach (var (gx, up, col) in new[] { (145.6f, true, new SKColor(255, 150, 60)), (236f, true, new SKColor(255, 150, 60)), (178f, false, new SKColor(255, 230, 100)), (202f, false, new SKColor(255, 230, 100)) })
                for (int j = 0; j < 6; j++) { float k = (t * .35f + j / 6f + gx * .01f) % 1f, yy = up ? 268 - 100 * k : 168 + 100 * k; var q = P(gx + 2 * MathF.Sin(t * 3 + j), yy); gp.Shader = SKShader.CreateRadialGradient(q, U(3), new[] { Palette.Mix(col, SKColors.White, .5).WithAlpha(220), col.WithAlpha(0) }, SKShaderTileMode.Clamp); c.DrawCircle(q, U(3), gp); }
            Wave(132.5f, 159f, 163, 1.4f, t * 4, .05f * slosh, Avg(146, 190), 4);
            Wave(222f, 250.5f, 163, 1.4f, t * 4 + 2, -.05f * slosh, Avg(236, 190), 4);
            break;
        }
        case 48:
        {
            float kick = u < 2.6f ? .6f : 2.6f, since = u - kick, A = since < 0 ? 0 : 11 * MathF.Exp(-since * 1.5f);
            foreach (var (x0, x1, surf, sd) in new[] { (52f, 150f, 134f, 1), (230f, 327f, 145f, 2) })
            {
                float w = x1 - x0, tilt = (2 * A / w) * MathF.Cos(6.5f * since + sd * .4f);
                Wave(x0 + 1, x1 - 1, surf - 1, 1.6f + A * .22f, t * 4 + sd, tilt, Avg((x0 + x1) / 2 - 18, surf + 45), 8 + A);
                if (since > 0 && since < .7f) foreach (float side in new[] { -1f, 1f }) Parts(side < 0 ? x0 + 6 : x1 - 6, surf - 6, -side * 14, -45, 110, 6, 8, sd * 9 + (int)side * 4 + 30, .7f, 1.2f, 2.2f, 230, Palette.Mix(Avg((x0 + x1) / 2 - 18, surf + 45), SKColors.White, .3), 0);
                Bubbles(x0 + 6, x1 - 6, 250, surf + 4, 10 + (int)(A * 2), sd * 40, 45 + A * 6, 3f);
            }
            break;
        }
        case 49:
            foreach (var (cx, surf, sd) in new[] { (118f, 176f, 1), (262f, 177f, 2) })
            {
                float k = Clamp01(u / 1.8f), foamTop = surf - (surf - 112) * k;
                Bubbles(cx - 38, cx + 38, 262, surf + 2, 26, sd * 9, 60, 5.5f, 210, yy => MathF.Sqrt(Math.Max(20, 44 * 44 - (yy - 224) * (yy - 224))) * .85f);
                using var fp = new SKPaint { IsAntialias = true };
                for (int i = 0; i < 40; i++) { float q = H01(i + sd * 50), yy = surf - (surf - foamTop) * q, hw = yy < 172 ? 6 : 6 + (yy - 172) * 1.4f; fp.Color = new SKColor(255, 248, 230, (byte)(200 + 50 * H01(i + 3))); c.DrawCircle(P(cx + (H01(i + 7) - .5f) * 2 * hw + 1.2f * MathF.Sin(t * 6 + i), yy + 1.5f * MathF.Sin(t * 4 + i)), U(1.6f + 2.2f * H01(i + 9)), fp); }
                if (k >= 1) foreach (float side in new[] { -1f, 1f })
                    for (int i = 0; i < 10; i++)
                    {
                        float q = ((t * .45f + i / 10f + sd * .1f) % 1f); var path = new[] { (7f, 114f), (14f, 128f), (34f, 158f), (46f, 205f), (42f, 250f) };
                        float pos = q * (path.Length - 1); int i0 = (int)pos; float f = pos - i0; var a = path[i0]; var b = path[Math.Min(i0 + 1, path.Length - 1)];
                        fp.Color = new SKColor(255, 248, 230, (byte)(230 * (1 - q * .6f))); c.DrawCircle(P(cx + side * (a.Item1 + (b.Item1 - a.Item1) * f), a.Item2 + (b.Item2 - a.Item2) * f), U(2.2f + 1.5f * H01(i)), fp);
                    }
                Steam(cx, 112, -70, 12, sd * 5, 26, 170, 8);
            }
            break;
        case 50:
            foreach (var (cx, top, delay, col, sd) in new[] { (118f, 205.6f, .2f, new SKColor(210, 30, 40), 1), (262f, 197f, 1.1f, new SKColor(40, 90, 230), 2) })
            {
                float uu = u - delay; using var dp = new SKPaint { IsAntialias = true, Color = col };
                if (uu > 0 && uu < .4f) c.DrawCircle(P(cx + 8, 120 + (top - 120) * (uu / .4f) * (uu / .4f)), U(2.4f), dp);
                if (uu > .4f)
                {
                    float k = Clamp01((uu - .4f) / 3f);
                    c.Save(); c.ClipRect(new SKRect(P(cx - 48, top + 1).X, P(cx - 48, top + 1).Y, P(cx + 48, 280).X, P(cx + 48, 280).Y));
                    using var tint = new SKPaint { Color = col.WithAlpha((byte)(80 * k)) }; c.DrawRect(new SKRect(P(cx - 48, top + 1).X, P(cx - 48, top + 1).Y, P(cx + 48, 280).X, P(cx + 48, 280).Y), tint);
                    using var ink = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(3)) };
                    for (int i = 0; i < 22; i++)
                    {
                        float a = H01(i + sd * 30) * 6.28f, sp = 8 + 30 * H01(i + 5), q = Clamp01((uu - .4f - H01(i + 9) * .4f) / 2.6f);
                        if (q <= 0) continue;
                        float xx = cx + 8 + MathF.Cos(a) * sp * q + 4 * MathF.Sin(t * 2 + i), yy = top + 4 + (55 * H01(i + 3) + 10) * Out(q) + 3 * MathF.Sin(t * 1.5f + i * 2);
                        ink.Color = col.WithAlpha((byte)(150 * (1 - q * .55f))); c.DrawCircle(P(xx, yy), U(2 + 10 * q * (.5f + H01(i + 11))), ink);
                    }
                    c.Restore();
                    using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f), Color = new SKColor(255, 255, 255, (byte)(200 * Clamp01(1 - (uu - .4f) * 1.5f))) }; var o = P(cx + 8, top); float rq = Clamp01((uu - .4f) * 1.5f); c.DrawOval(o.X, o.Y, U(4 + 30 * rq), U(1 + 5 * rq), rp);
                }
            }
            break;
        case 51:
        {
            float k = Clamp01((u - .2f) / 3.6f);
            foreach (var (x0, x1, surf, sd) in new[] { (52f, 150f, 224.4f, 1), (230f, 327f, 220f, 2) })
            {
                c.Save(); c.ClipRect(new SKRect(P(x0, 100).X, P(x0, 100).Y, P(x1, 258).X, P(x1, 258).Y));
                using var fg = new SKPaint { Shader = SKShader.CreateLinearGradient(P(0, 255), P(0, 105), new[] { new SKColor(235, 248, 255, (byte)(150 * k)), new SKColor(235, 248, 255, (byte)(40 * k)) }, SKShaderTileMode.Clamp) };
                c.DrawRect(new SKRect(P(x0, 100).X, P(x0, 100).Y, P(x1, 258).X, P(x1, 258).Y), fg);
                using var dl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = U(.45f), Color = new SKColor(245, 252, 255, 230) };
                for (int i = 0; i < 18; i++)
                {
                    bool left = i % 2 == 0; float sy = 110 + 145 * H01(i + sd * 20), len = (14 + 34 * H01(i + 5)) * k, dir = left ? 1 : -1, sx = left ? x0 + 1 : x1 - 1, ang = (H01(i + 9) - .5f) * .8f;
                    float ex = sx + dir * len * MathF.Cos(ang), ey = sy + len * MathF.Sin(ang); c.DrawLine(P(sx, sy), P(ex, ey), dl);
                    for (int b = 1; b <= 3; b++) { float f = b / 4f, bx = sx + (ex - sx) * f, by = sy + (ey - sy) * f, bl = len * .3f * (1 - f); c.DrawLine(P(bx, by), P(bx + dir * bl * .5f, by - bl * .85f), dl); c.DrawLine(P(bx, by), P(bx + dir * bl * .5f, by + bl * .85f), dl); }
                }
                c.Restore();
                using var ice = new SKPaint { IsAntialias = true, Color = new SKColor(235, 248, 255, (byte)(210 * k)) }; var o = P((x0 + x1) / 2, surf); c.DrawOval(o.X, o.Y, U((x1 - x0) / 2 - 2), U(6), ice);
                Glints(x0, x1, 110, 252, 12, sd * 7, SKColors.White);
                Parts((x0 + x1) / 2, 104, 0, 14, 0, 60, 8, sd * 3, 3f, 6, 16, (byte)(110 * k), new SKColor(220, 240, 255));
            }
            break;
        }
        case 52:
            foreach (var (cx, sd) in new[] { (118f, 1), (262f, 2) })
            {
                var col = Avg(cx, 225); var o = P(cx, 268);
                c.Save(); using (var cp = new SKPath()) { cp.AddOval(new SKRect(o.X - U(70), o.Y - U(17), o.X + U(70), o.Y + U(17))); c.ClipPath(cp, antialias: true); }
                using var cl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(1.1f), BlendMode = SKBlendMode.Plus, Color = Palette.Mix(col, SKColors.White, .4).WithAlpha(120), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, U(.5f)) };
                for (int i = 0; i < 9; i++) { using var pth = new SKPath(); for (float ux = cx - 72; ux <= cx + 72; ux += 2) { var q = P(ux, 252 + i * 4 + 2.5f * MathF.Sin(ux * .15f + t * 2.2f + i * 1.3f) + 1.5f * MathF.Sin(ux * .31f - t * 3.1f)); if (ux == cx - 72) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, cl); }
                for (int i = 0; i < 9; i++) { using var pth = new SKPath(); for (float uy = 250; uy <= 286; uy += 1.5f) { var q = P(cx - 64 + i * 16 + 5 * MathF.Sin(uy * .25f + t * 1.8f + i), uy); if (uy == 250) pth.MoveTo(q); else pth.LineTo(q); } c.DrawPath(pth, cl); }
                using var gl = new SKPaint { BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(o, U(70), new[] { col.WithAlpha(90), col.WithAlpha(0) }, SKShaderTileMode.Clamp) }; c.DrawOval(o.X, o.Y, U(70), U(17), gl);
                c.Restore();
                using var sh = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(P(0, 160), P(0, 250), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 240, 220, 55) }, SKShaderTileMode.Clamp) };
                for (int i = 0; i < 3; i++) { float sx = cx - 20 + i * 20 + 6 * MathF.Sin(t * .8f + i); using var ray = new SKPath(); ray.MoveTo(P(sx - 2, 165)); ray.LineTo(P(sx + 2, 165)); ray.LineTo(P(sx + 9, 250)); ray.LineTo(P(sx - 9, 250)); ray.Close(); c.DrawPath(ray, sh); }
            }
            break;
        case 53:
        {
            float[] xs = { 90, 140, 190, 240, 289 }, tops = { 156, 148, 173, 188, 99 };
            float ph = u % 1.5f;
            using var gp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
            for (int i = 0; i < 5; i++)
            {
                float q = (ph - i * .04f) / .55f; if (q < 0 || q > 1) continue;
                float yy = 254 - (254 - tops[i]) * Out(q); var o = P(xs[i], yy);
                gp.Shader = SKShader.CreateRadialGradient(o, U(14), new[] { new SKColor(255, 255, 255, (byte)(220 * (1 - q * .5f))), new SKColor(200, 160, 255, 0) }, SKShaderTileMode.Clamp); c.DrawOval(o.X, o.Y, U(14), U(4.5f), gp);
                using var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.9f), Color = new SKColor(255, 255, 255, (byte)(230 * (1 - q * .4f))) }; c.DrawOval(o.X, o.Y, U(12), U(3.2f), ring);
                if (q > .85f) { var tp = P(xs[i], tops[i]); gp.Shader = SKShader.CreateRadialGradient(tp, U(18), new[] { new SKColor(255, 255, 255, 150), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp); c.DrawCircle(tp, U(18), gp); }
                Bubbles(xs[i] - 10, xs[i] + 10, 254, tops[i] + 2, 8, i * 17, 40, 1.4f, 180);
            }
            break;
        }
        case 54:
            foreach (var (x0, x1, delay, top, sd) in new[] { (52f, 150f, .3f, .87f, 1), (230f, 327f, .45f, .79f, 2) })
            {
                float k = Clamp01((u - delay) / 2.6f), f = top * Out(k), surf = 255 - 139 * f, cx = (x0 + x1) / 2 + 10; var col = f > .08f ? Avg((x0 + x1) / 2 - 18, 248) : new SKColor(240, 120, 70);
                if (k < 1 && u > delay - .2f)
                {
                    using var st = new SKPaint { IsAntialias = true, StrokeCap = SKStrokeCap.Round, StrokeWidth = U(3.2f), Shader = SKShader.CreateLinearGradient(P(0, 70), P(0, surf), new[] { Palette.Mix(col, SKColors.White, .3), col }, SKShaderTileMode.Clamp) };
                    c.DrawLine(P(cx, 66), P(cx + .6f * MathF.Sin(t * 20), surf), st);
                    Parts(cx, surf - 2, 0, -18, 60, 14, 10, sd * 7, .5f, 1, 2, 230, Palette.Mix(col, SKColors.White, .4), 0);
                    Bubbles(cx - 14, cx + 14, 252, surf + 3, 16, sd * 11, 70, 2.4f);
                }
                if (f > .05f) Wave(x0 + 1, x1 - 1, surf - 1, k < 1 ? 2.8f : 1.2f + 1.6f * MathF.Max(0, 1 - (u - delay - 2.6f)), t * 5 + sd, 0, col, 6);
            }
            break;
        case 55:
            foreach (var (cx, surf, label, ph0) in new[] { (308f, 175.9f, "+120 MB", 0f), (249f, 167.8f, "+36 MB", .75f) })
            {
                float k = ((u + ph0) % 1.5f) / 1.5f; var col = Avg(cx, surf + 20); using var dp = new SKPaint { IsAntialias = true, Color = Palette.Mix(col, SKColors.White, .2) };
                if (k < .3f) { float f = k / .3f; c.DrawCircle(P(cx, 86 + (surf - 86) * f * f), U(2.4f), dp); }
                else
                {
                    float q = (k - .3f) / .7f;
                    using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = U(.5f), Color = new SKColor(255, 255, 255, (byte)(220 * (1 - q))) }; var o = P(cx, surf + 4); c.DrawOval(o.X, o.Y, U(4 + 9 * q), U(1 + 2 * q), rp);
                    if (q < .35f) for (int j = 0; j < 5; j++) { float a = MathF.PI * (1.15f + .7f * j / 4f), f = q / .35f; dp.Color = Palette.Mix(col, SKColors.White, .3).WithAlpha((byte)(230 * (1 - f))); c.DrawCircle(P(cx + MathF.Cos(a) * 9 * f, surf + 2 + MathF.Sin(a) * 10 * f + 10 * f * f), U(1f), dp); }
                    var lp = P(cx - 30, surf - 6 - 26 * q); Text(c, label, lp.X, lp.Y, 32, Palette.Mix(col, SKColors.White, .6), Fonts.LabelBold, 1 - q * q);
                }
            }
            break;
        case 56:
        {
            float y0 = P(0, 56).Y, y1 = P(0, 128).Y, xl = P(40, 0).X, xr = P(340, 0).X;
            using var ip = new SKPaint { FilterQuality = SKFilterQuality.Medium };
            for (float yy = y0; yy < y1; yy += 2)
            {
                float f = Clamp01((yy - y0) / (y1 - y0)), off = (4.5f * MathF.Sin(yy * .045f + t * 9) + 2.5f * MathF.Sin(yy * .11f - t * 13)) * (.3f + .7f * f);
                c.DrawBitmap(heroBmp, new SKRect(xl, yy - heroTop, xr, yy - heroTop + 2.4f), new SKRect(xl + off, yy, xr + off, yy + 2.4f), ip);
            }
            foreach (float cx in new[] { 101f, 278f }) Steam(cx, 104, -50, 6, (int)cx, 20, 90, 30);
            break;
        }
        case 57:
        {
            float ld = .05f + .95f * Clamp01((u - .3f) / 3.6f);
            foreach (var (cx, surf, sd) in new[] { (122f, 168f, 1), (258f, 160f, 2) })
                Bubbles(cx - 22, cx + 22, 248, surf + 2, 2 + (int)(46 * ld), sd * 31, 20 + 90 * ld, 1 + 2.6f * ld, 210);
            var lp = P(190, 80); Text(c, $"LOAD {ld * 100:0} %", lp.X, lp.Y, 34, white, Fonts.Orbitron, 1, 2, true);
            break;
        }
        case 15:
            Boil(174, 158, 85, 5, 22, 13);
            Parts(174, 166, 0, 105, 25, 170, 14, 17, 3f, 6, 22, 90, new SKColor(215, 240, 255));
            Parts(174, 274, 0, -4, 0, 230, 8, 29, 3.5f, 10, 26, 70, new SKColor(215, 240, 255));
            break;
    }
}
var heroScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[] { ("y-hero", 0, heroLen * heroList.Length, HeroScene, 0, gold) };

// ---------------------------------------------------------------- showcase (--showcase): everything on the full song
bool showcase = args.Contains("--showcase");
string uiDir2 = Environment.GetEnvironmentVariable("UI2") ?? "/tmp/ui2";
void TitleCard(SKCanvas c, float t, string title, string sub, float len)
{
    float a = Clamp01(t / .4f) * Clamp01((len - t) / .35f);
    Stars(c, t, a * .8f);
    Text(c, title, W / 2, H * .47f, title.Length > 12 ? 92 : 110, gold, Fonts.Orbitron, a, 6, true);
    Text(c, sub, W / 2, H * .47f + 90, 36, white, Fonts.Label, a);
}
void ShowIntro(SKCanvas c, float t, float T)
{
    Stars(c, t, Clamp01(t / 1.5f));
    Logo(c, W / 2, H * .36f, 300, Clamp01((t - .3f) / 1.2f));
    Text(c, "NemeSIS", W / 2, H * .55f, 120, gold, Fonts.Orbitron, Clamp01((t - 1.2f) / .8f), 6, true);
    Text(c, "SENTINEL", W / 2, H * .55f + 110, 74, white, Fonts.Orbitron, Clamp01((t - 1.8f) / .8f), 14);
    Text(c, "Everything – designs, animations, effects, settings", W / 2, H * .55f + 200, 34, soft, Fonts.Label, Clamp01((t - 2.8f) / .8f));
    Black(c, Clamp01((t - 7.5f) / .5f));
}
void ShowOutro(SKCanvas c, float t, float T)
{
    Stars(c, t, 1);
    Logo(c, W / 2, H * .34f, 260, Clamp01(t / 1f));
    Text(c, "NemeSIS Sentinel", W / 2, H * .52f, 84, gold, Fonts.Orbitron, Clamp01((t - .5f) / .8f), 4, true);
    Text(c, "147 designs · 48 hero animations · 10 smart effects", W / 2, H * .52f + 90, 34, white, Fonts.Label, Clamp01((t - 1.2f) / .8f));
    Text(c, "Your hardware, in glass and light.", W / 2, H * .52f + 150, 32, soft, Fonts.Label, Clamp01((t - 1.8f) / .8f));
    Text(c, "Music: NemeSIS", W / 2, H * .86f, 30, soft, Fonts.Label, Clamp01((t - 2.4f) / .8f), 6);
    Black(c, Clamp01((t - 10.6f) / 1.2f));
}
var allDesigns = Designs.All.ToArray();
const float designLen = 1f;
void ShowDesigns(SKCanvas c, float t, float T)
{
    Vitra.Render.SmartFx.BootClock = null;
    int i = Math.Clamp((int)(t / designLen), 0, allDesigns.Length - 1); var d = allDesigns[i];
    Text(c, $"DESIGN  {i + 1:000} / {allDesigns.Length}", W / 2, 150, 30, soft, Fonts.Orbitron, 1, 8);
    Text(c, d.Name.ToUpperInvariant(), W / 2, 235, d.Name.Length > 16 ? 50 : 62, gold, Fonts.Orbitron, 1, 3, true);
    Text(c, d.Family, W / 2, 292, 28, white, Fonts.Label, 1);
    var set = new VitraSettings { Design = d.Id };
    float sc = 1.42f, x = (W - 380 * sc) / 2;
    Sidebar(c, set, Live(T), T, x, 330, sc, 1);
}
var heroAll = heroIdeas.Concat(heroIdeas2).Concat(heroIdeas3).ToArray();
const float heroShowLen = 1.8f;
void ShowHero(SKCanvas c, float t, float T)
{
    Vitra.Render.SmartFx.BootClock = null;
    int i = Math.Clamp((int)(t / heroShowLen), 0, heroAll.Length - 1); float u = t - i * heroShowLen; var (title, sub, design) = heroAll[i];
    Text(c, $"HERO MOTION  {i + 1:00} / {heroAll.Length}", W / 2, 150, 30, soft, Fonts.Orbitron, 1, 8);
    Text(c, Designs.Get(design).Name.ToUpperInvariant(), W / 2, 235, 58, gold, Fonts.Orbitron, 1, 3, true);
    Text(c, sub, W / 2, 292, 28, white, Fonts.Label, Clamp01(u / .25f));
    var set = new VitraSettings { Design = design };
    float s = 2.7f, x = (W - 380 * s) / 2, y = 440 - 50 * s, hb = design == "glass-cylinders" ? 287 : design == "lumen-glass-tubes" ? 291 : 308;
    var hr = new SKRect(x + 8 * s, y + 50 * s, x + 372 * s, y + hb * s);
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 22) }) c.DrawRoundRect(hr, 26, 26, sh);
    c.Save(); c.ClipRoundRect(new SKRoundRect(hr, 26), antialias: true);
    heroCv.Clear(SKColors.Transparent); heroCv.Save(); heroCv.Translate(x, y - heroTop); heroCv.Scale(s); new Scene(heroCv, Live(T), set, T, logo).Draw(380, 1080, "21:47"); heroCv.Restore();
    c.DrawBitmap(heroBmp, 0, heroTop);
    c.Restore();
    using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha(90) }; c.DrawRoundRect(hr, 26, 26, fr);
    // the whole sidebar small underneath
    Sidebar(c, set, Live(T), T, (W - 380 * .78f) / 2, 1080, .78f, 1);
}
void ShowDownload(SKCanvas c, float t, float T)
{
    Text(c, "SMART EFFECT  10/10", W / 2, 150, 30, soft, Fonts.Orbitron, 1, 8);
    Text(c, "DOWNLOAD DROPS", W / 2, 235, 66, gold, Fonts.Orbitron, 1, 3, true);
    Text(c, "while downloading, drops fall into the drive glass", W / 2, 292, 28, white, Fonts.Label, 1);
    var r = Live(T); if (r.Net != null) Set(r, "Net", r.Net with { DownFill = .7 });
    var set = new VitraSettings { Design = "glass-cylinders" };
    float sc = 2.3f, x = (W - 380 * sc) / 2;
    c.Save(); c.ClipRect(new SKRect(0, 340, W, H - 60));
    Sidebar(c, set, r, T, x, 1100 - 917 * sc, sc, 1);
    c.Restore();
}
var setPages = new (string File, string Title, string Sub)[]
{
    ("settings-designs.png", "DESIGNS", "all 147 designs with live previews"), ("settings-designs-2.png", "DESIGNS", "Real 3D, NemeSIS originals, Lumen"), ("settings-designs-3.png", "DESIGNS", "and many more"),
    ("settings-position.png", "POSITION & LAYOUT", "right, left, top, two columns, width"), ("settings-sensors.png", "SENSORS", "every sensor on your PC, switch by switch"),
    ("settings-colours.png", "COLOURS", "colour by temperature, backgrounds"), ("settings-warnings.png", "WARNINGS", "overheat alarm with sound"),
    ("settings-animation.png", "ANIMATION", "effects and the new hero motion"), ("settings-animation-2.png", "SMART EFFECTS", "each smart effect has its own switch"),
    ("settings-about.png", "ABOUT", "PawnIO driver with one-click install"),
};
const float setLen = 3.5f;
var setImgs = new Dictionary<string, SKImage>();
void ShowSettings(SKCanvas c, float t, float T)
{
    int i = Math.Clamp((int)(t / setLen), 0, setPages.Length - 1); float u = t - i * setLen; var (file, title, sub) = setPages[i];
    if (!setImgs.TryGetValue(file, out var img)) setImgs[file] = img = SKImage.FromEncodedData(Path.Combine(uiDir2, file));
    float a = Clamp01(u / .3f) * Clamp01((setLen - u) / .25f);
    Text(c, "SETTINGS", W / 2, 150, 30, soft, Fonts.Orbitron, 1, 8);
    Text(c, title, W / 2, 235, 62, gold, Fonts.Orbitron, a, 3, true);
    Text(c, sub, W / 2, 292, 30, white, Fonts.Label, a);
    float z = 1 + .05f * (u / setLen), w = 1020 * z, h = w * img.Height / img.Width, cx = W / 2, cy = 960;
    var dst = new SKRect(cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2);
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 30) }) c.DrawRoundRect(dst, 18, 18, sh);
    c.Save(); c.ClipRoundRect(new SKRoundRect(dst, 18), antialias: true);
    using (var p = new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * a)) }) c.DrawImage(img, dst, p);
    c.Restore();
    using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha((byte)(110 * a)) }; c.DrawRoundRect(dst, 18, 18, fr);
}
var barBmp = new SKBitmap(1920, 220, SKColorType.Rgba8888, SKAlphaType.Premul); var barCv = new SKCanvas(barBmp);
void ShowLayouts(SKCanvas c, float t, float T)
{
    int i = Math.Clamp((int)(t / 4f), 0, 2); float u = t - i * 4f, a = Clamp01(u / .3f) * Clamp01((4f - u) / .25f);
    string[] titles = { "SIDEBAR", "TWO COLUMNS", "BAR ON TOP" }, subs = { "right or left of your screen", "wide: CPU left, GPU right", "a slim bar along the top edge" };
    Text(c, "LAYOUTS", W / 2, 150, 30, soft, Fonts.Orbitron, 1, 8);
    Text(c, titles[i], W / 2, 235, 62, gold, Fonts.Orbitron, a, 3, true);
    Text(c, subs[i], W / 2, 292, 30, white, Fonts.Label, a);
    var set = new VitraSettings { Design = "glass-cylinders" };
    if (i == 0) Sidebar(c, set, Live(T), T, (W - 380 * 1.42f) / 2, 330, 1.42f, a);
    else if (i == 1) { set.Columns = 2; float sc = 1020f / 760; c.Save(); c.Translate((W - 760 * sc) / 2, 380); c.Scale(sc); using (var l = new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * a)) }) c.SaveLayer(l); new Scene(c, Live(T), set, T, logo).Draw(760, 1080, "21:47"); c.Restore(); c.Restore(); }
    else
    {
        set.Edge = Edge.Top;
        barCv.Clear(SKColors.Transparent); new Scene(barCv, Live(T), set, T, logo).Draw(1920, 220, "21:47");
        using var p = new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * a)) };
        float sc = 1020f / 960;
        c.DrawBitmap(barBmp, new SKRect(0, 0, 960, 220), new SKRect(30, 700, 30 + 960 * sc, 700 + 220 * sc), p);
        c.DrawBitmap(barBmp, new SKRect(960, 0, 1920, 220), new SKRect(30, 1000, 30 + 960 * sc, 1000 + 220 * sc), p);
        Text(c, "left half", W / 2, 690 - 14, 24, soft, Fonts.Label, a); Text(c, "right half", W / 2, 990 - 14, 24, soft, Fonts.Label, a);
    }
}
var showScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("s01-intro", 0, 8, ShowIntro, 0, gold),
    ("s02-t1", 8, 11, (c, t, T) => TitleCard(c, t, "147 DESIGNS", "every design, live", 3), 0, gold),
    ("s03-designs", 11, 11 + 147 * designLen, ShowDesigns, 0, gold),
    ("s04-t2", 158, 161, (c, t, T) => TitleCard(c, t, "HERO MOTION", "48 designs move their own way", 3), 0, gold),
    ("s05-hero", 161, 161 + 48 * heroShowLen, ShowHero, 0, gold),
    ("s06-t3", 247.4f, 250.4f, (c, t, T) => TitleCard(c, t, "SMART EFFECTS", "effects that react to your PC", 3), 0, gold),
    ("s07-smart", 250.4f, 250.4f + 9 * heroLen, (c, t, T) => HeroScene(c, t, T), 0, gold),
    ("s08-download", 290.9f, 295.4f, ShowDownload, 0, gold),
    ("s09-t4", 295.4f, 298.4f, (c, t, T) => TitleCard(c, t, "SETTINGS", "everything can be switched", 3), 0, gold),
    ("s10-settings", 298.4f, 298.4f + 10 * setLen, ShowSettings, 0, gold),
    ("s11-layouts", 333.4f, 345.4f, ShowLayouts, 0, gold),
    ("s12-outro", 345.4f, 358f, ShowOutro, 0, gold),
};
if (showcase) { heroAnim5 = true; heroList = heroIdeas5; }
var ideaScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[] { ("y-ideas", 0, ideaLen * ideas.Length, IdeasScene, 0, gold) };
var motionScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[] { ("m-preview", BeatT(BeatAt(tColEnd + .01f) + 4 * fxLen), BeatT(BeatAt(tColEnd + .01f) + 6 * fxLen), FxScene, 1, new SKColor(255, 90, 60)) };
var scenes = args.Contains("--real-drafts") ? rdScenes : args.Contains("--premium") ? premScenes : ideasMode ? idScenes : mix == 5 ? exScenes : mix is > 0 and < 4 ? mixScenes : layouts ? layScenes : motionPrev ? motionScenes : switchTk ? swScenes : showcase ? showScenes : heroAnim ? heroScenes : fxIdeas ? ideaScenes : longFx ? longScenes : allEffects ? effectScenes : newFx ? newScenes : fullFx ? fullScenes : tiktokFx ? fxScenes : tiktok ? tkScenes : filmScenes;
float endTime = ideasMode || mix > 0 || layouts ? tEnd : motionPrev ? motionScenes[0].End : showcase ? 358f : heroAnim ? heroLen * heroList.Length : fxIdeas ? ideaLen * ideas.Length : longFx ? tEnd : tiktok ? tkEnd : tEnd;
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
if (args.Contains("--hero-clips"))
{
    // close-ups of the hero of each design in RDLIST, rendered big by the app's own renderer (for video edits)
    float hs = float.Parse(Environment.GetEnvironmentVariable("HSCALE") ?? "2.4", System.Globalization.CultureInfo.InvariantCulture);
    float hlen = float.Parse(Environment.GetEnvironmentVariable("HLEN") ?? "5", System.Globalization.CultureInfo.InvariantCulture);
    bool whole = Environment.GetEnvironmentVariable("WHOLE") == "1";   // the whole sidebar instead of the hero
    int hw = (int)((whole ? 380 : 364) * hs) & ~1, hh = (int)((whole ? 1080 : 296) * hs) & ~1;
    using var hsurf = SKSurface.Create(new SKImageInfo(hw, hh, SKColorType.Rgba8888, SKAlphaType.Premul)); var hc = hsurf.Canvas;
    var hbuf = new byte[hw * hh * 4]; var hpin = System.Runtime.InteropServices.GCHandle.Alloc(hbuf, System.Runtime.InteropServices.GCHandleType.Pinned); var hptr = hpin.AddrOfPinnedObject();
    int di = 0;
    foreach (var d in draftIds)
    {
        string pre = Environment.GetEnvironmentVariable("WHOLE") == "1" ? "side" : "hero";
        string tmp = Path.Combine(outDir, $"{pre}-{d.Id}.part.mp4"), fin = Path.Combine(outDir, $"{pre}-{d.Id}.mp4");
        var hpsi = new ProcessStartInfo("ffmpeg", $"-y -v error -f rawvideo -pix_fmt rgba -s {hw}x{hh} -r {FPS} -i - -c:v libx264 -crf 17 -preset veryfast -pix_fmt yuv420p -r {FPS} \"{tmp}\"") { RedirectStandardInput = true, UseShellExecute = false };
        using var hff = Process.Start(hpsi)!; var hin = hff.StandardInput.BaseStream;
        float T0 = 20 + (di++ % 9) * 7.3f;   // each design gets another stretch of the value changes
        for (int f = 0; f < (int)(hlen * FPS); f++)
        {
            float T = T0 + f / (float)FPS;
            double cl = premLoad(T, 0), gl = premLoad(T, 1); var r = With(32 + 64 * cl, 32 + 64 * gl, cl, gl);
            hc.Clear(new SKColor(8, 9, 12)); hc.Save();
            Sidebar(hc, new VitraSettings { Design = d.Id, SmartShimmer = Environment.GetEnvironmentVariable("NOSHIMMER") != "1" }, r, T, whole ? 0 : -8 * hs, whole ? 0 : -56 * hs, hs);
            hc.Restore(); hc.Flush();
            hsurf.ReadPixels(new SKImageInfo(hw, hh, SKColorType.Rgba8888, SKAlphaType.Premul), hptr, hw * 4, 0, 0);
            hin.Write(hbuf, 0, hbuf.Length);
        }
        hin.Close(); hff.WaitForExit(); File.Move(tmp, fin, true); Console.WriteLine($"hero {d.Id}");
    }
    hpin.Free(); return;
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
