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
    string fl = switchTk ? "LIQUID LUXURY" : allEffects ? "EVERY EFFECT" : newFx ? "WHAT'S NEW" : "FIRST LIGHT"; float t0 = BeatT0(BeatAt(tTitle + .01f) + 4) - tTitle;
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
    Text(c, switchTk ? "The best designs. Version 1.2.0" : allEffects ? "Every effect, every animation, up close." : newFx ? "New designs, effects and features." : "Your hardware, in glass and light.", W / 2, H * .40f + 390, 38, soft, Fonts.Label, Clamp01((t - (BeatT0(BeatAt(tTitle + .01f) + 8) - tTitle)) / .6f));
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
    Text(c, newFx ? "Essentials · Phone view · Soft design change" : "Version 1.0.0", W / 2, H * .62f + 180, newFx ? 30 : 40, soft, Fonts.Exo, Window(t, 7.6f, 13.6f, 1), 6);
    float a3 = Window(t, 13.8f, 18.0f, 1.0f);
    Logo(c, W / 2, H * .40f, 230, a3);
    Text(c, "produced by NemeSIS", W / 2, H * .40f + 210, 50, gold, Fonts.Orbitron, a3, 3, glow: true);
    Text(c, "made with love ♥", W / 2, H * .40f + 290, 42, white, Fonts.LabelSemi, a3, 3);
    Text(c, args.Contains("--long-fx") ? "Music: NemeSIS" : newFx ? "Music: Katharsis – remixed by NemeSIS" : "Music: Katharsis · NemeSIS", W / 2, H * .40f + 360, 30, soft, Fonts.Label, a3);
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
var fxCh = fullFx ? fxChAll : fxCh8;
int motionFix = int.Parse(Environment.GetEnvironmentVariable("MOTION") ?? "0");
int[] motionMix = { 1, 2, 4, 5, 8 };
bool motionPrev = motionFix > 0 && args.Contains("--motion-preview");

int MotionOf(int chi) => motionFix > 0 ? motionFix : args.Contains("--motion-mix") ? motionMix[chi % motionMix.Length] : 0;
int fxLen = longFx ? 8 : zoomFx ? 4 : fullFx ? 5 : 8, fxAlarm = fxCh.Length - 1;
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
    Text(c, $"EFFECT  {ch + 1:00}/{eff.Length}", W / 2, 175, 34, soft, Fonts.Orbitron, 1, 10);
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
            c.Scale(ms); c.Translate(-dst.MidX, -dst.MidY);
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
        ("Music", 34, soft, Fonts.Label, 50), ("Katharsis – remixed by NemeSIS", 46, white, Fonts.LabelSemi, 110),
        ("Made with love ♥", 46, white, Fonts.LabelSemi, 80), ("Feel the beat", 46, gold, Fonts.Exo, 120),
        ("Yes, Gregor –", 54, gold, Fonts.Exo, 70), ("it will be online soon.", 44, white, Fonts.LabelSemi, 0),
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
    }
    Black(c, fade);
}
var effectScenes = new (string Name, float Start, float End, Action<SKCanvas, float, float> Draw, float Cam, SKColor Tint)[]
{
    ("1-intro", 0, tTitle, Intro, 0, violet), ("2-title", tTitle, tDesigns, Title, .8f, gold),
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
    float len = BeatT(64) - BeatT(48), half = len / 2; bool alarm = t >= half; float u = alarm ? t - half : t;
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
var scenes = motionPrev ? motionScenes : switchTk ? swScenes : showcase ? showScenes : heroAnim ? heroScenes : fxIdeas ? ideaScenes : longFx ? longScenes : allEffects ? effectScenes : newFx ? newScenes : fullFx ? fullScenes : tiktokFx ? fxScenes : tiktok ? tkScenes : filmScenes;
float endTime = motionPrev ? motionScenes[0].End : showcase ? 358f : heroAnim ? heroLen * heroList.Length : fxIdeas ? ideaLen * ideas.Length : longFx ? tEnd : tiktok ? tkEnd : tEnd;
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
