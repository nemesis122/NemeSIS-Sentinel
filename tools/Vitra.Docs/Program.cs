using System.Reflection;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// English pictures for the README and the release: banner, all designs, effects, warnings, wide sidebar.
string outDir = args[0]; using SKImage logo = SKImage.FromEncodedData(args[1]); string ui = args[2];
Directory.CreateDirectory(outDir);
var gold = new SKColor(0xE8, 0xB4, 0x4A); var white = new SKColor(0xEE, 0xF3, 0xF8); var soft = new SKColor(0x9F, 0xB0, 0xC2);
var hi = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
void Set(object o, string prop, object? v) => o.GetType().GetProperty(prop)!.SetValue(o, v);
var rb = new ReadoutBuilder(); var bs = new VitraSettings(); rb.Build(Profiles.Get("amd-nvidia", 0), bs); var r0 = rb.Build(Profiles.Get("amd-nvidia", 1), bs);
Readout With(double cpuT, double gpuT, double cpuL, double gpuL, string? alarm = null)
{
    var r = (Readout)typeof(Readout).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(r0, null)!;
    Set(r, "Cpu", r0.Cpu! with { Temp = cpuT, Fill = cpuT / 100 }); Set(r, "Gpu", r0.Gpu! with { Temp = gpuT, Fill = gpuT / 100 });
    Set(r, "CpuRows", r0.CpuRows.Select(x => x.Key == "cpu.load" ? x with { Fill = cpuL, Value = Math.Round(cpuL * 100).ToString("0") } : x).ToList());
    Set(r, "GpuRows", r0.GpuRows.Select(x => x.Key.EndsWith(".load") ? x with { Fill = gpuL, Value = Math.Round(gpuL * 100).ToString("0") } : x).ToList());
    r.Alarm = alarm; return r;
}
SKImage Side(VitraSettings set, Readout r, float t, int w = 380, int h = 1080, float scale = 2)
{
    using var s = SKSurface.Create(new SKImageInfo((int)(w * scale), (int)(h * scale))); s.Canvas.Scale(scale);
    new Scene(s.Canvas, r, set, t, logo).Draw(w, h, "21:47"); return s.Snapshot();
}
SKImage Animated(VitraSettings set, Func<Readout> r, float t, int w = 380, int h = 1080, float scale = 2)
{
    // run the effects for a moment so sloshing and particles settle like in the app
    SKImage? last = null; for (int i = 0; i < 12; i++) { last?.Dispose(); last = Side(set, r(), t - (11 - i) / 30f, w, h, scale); } return last!;
}
void Text(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, bool center = true)
{
    using var p = new SKPaint { Typeface = tf, TextSize = size, Color = col, IsAntialias = true, SubpixelText = true };
    c.DrawText(s, center ? x - p.MeasureText(s) / 2 : x, y, p);
}
void Bg(SKCanvas c, int w, int h) { using var p = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(w / 2, h * .4f), Math.Max(w, h) * .8f, new[] { new SKColor(18, 22, 30), new SKColor(4, 5, 8) }, SKShaderTileMode.Clamp) }; c.DrawRect(0, 0, w, h, p); }
void Save(SKSurface s, string name) { using var img = s.Snapshot(); using var d = img.Encode(SKEncodedImageFormat.Png, 90); File.WriteAllBytes(Path.Combine(outDir, name), d.ToArray()); Console.WriteLine(name); }
void Round(SKCanvas c, SKImage img, SKRect src, SKRect dst, float rad = 16) { c.Save(); c.ClipRoundRect(new SKRoundRect(dst, rad), antialias: true); c.DrawImage(img, src, dst, hi); c.Restore(); using var f = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = new SKColor(255, 255, 255, 30) }; c.DrawRoundRect(dst, rad, rad, f); }
var normal = With(62, 71, .47, .6);

// banner: three full sidebars
{
    int W = 1960, H = 1100; using var s = SKSurface.Create(new SKImageInfo(W, H)); var c = s.Canvas; Bg(c, W, H);
    c.DrawImage(logo, new SKRect(70, 90, 250, 270), hi);
    Text(c, "NemeSIS Sentinel", 280, 190, 84, gold, Fonts.NumberBold, false);
    Text(c, "Your hardware, in glass and light.", 286, 250, 40, white, Fonts.NumberMedium, false);
    Text(c, "1.1.0 · Living Glass", 286, 300, 30, soft, Fonts.Label, false);
    string[] lines = { "147 designs, 89 in real 3D", "48 designs with their own hero motion", "10 smart effects that react to your PC", "15 Lumen classics, 14 NemeSIS originals", "red warnings and overheat alarm", "PawnIO driver with one-click install", "portable single exe for Windows" };
    for (int i = 0; i < lines.Length; i++) { using var dot = new SKPaint { IsAntialias = true, Color = gold }; c.DrawCircle(96, 409 + i * 58, 6, dot); Text(c, lines[i], 118, 420 + i * 58, 34, white, Fonts.Label, false); }
    string[] ids = { "3d-coolant-loop", "lumen-glass-tubes", "3d-cooling-tower" }; string[] bgs = { "off", "aurora", "off" };
    for (int i = 0; i < 3; i++) { using var side = Animated(new VitraSettings { Design = ids[i], LiveBackground = bgs[i] }, () => normal, 2 + i); float x = 1010 + i * 310; Round(c, side, new SKRect(0, 0, 760, 2160), new SKRect(x, 60, x + 290, 60 + 290 * 1080 / 380f)); }
    Save(s, "banner.png");
}
// all designs grid (hero crops)
{
    var ds = Designs.All.OrderBy(d => d.Is3D() ? 0 : 1).ToList(); int cols = 8, tw = 300, th = 250, gap = 14, rows = (ds.Count + cols - 1) / cols;
    int W = cols * (tw + gap) + gap, H = 150 + rows * (th + 46 + gap); using var s = SKSurface.Create(new SKImageInfo(W, H)); var c = s.Canvas; Bg(c, W, H);
    Text(c, $"All {ds.Count} designs · {ds.Count(d => d.Is3D())} in real 3D", W / 2, 90, 56, gold, Fonts.NumberBold);
    for (int i = 0; i < ds.Count; i++)
    {
        using var side = Side(new VitraSettings { Design = ds[i].Id }, normal, 1.3f, 380, 1080, 1);
        float x = gap + (i % cols) * (tw + gap), y = 140 + (i / cols) * (th + 46 + gap);
        Round(c, side, new SKRect(0, 52, 380, 52 + 380 * th / (float)tw), new SKRect(x, y, x + tw, y + th), 12);
        Text(c, ds[i].Name, x + tw / 2, y + th + 32, 22, white, Fonts.LabelSemi);
    }
    Save(s, "designs.png");
}
// effects
{
    (string Name, string Sub, string Id, Func<Readout> R)[] fx = {
        ("Steam", "from 72 °C, red from 85 °C", "3d-coolant-loop", () => With(92, 89, .5, .5)),
        ("Frost", "below 35 °C", "3d-ice-cylinder", () => With(24, 26, .05, .04)),
        ("Sparks", "from 88 % load", "3d-cut-crystal", () => With(68, 70, 1, 1)),
        ("Slosh", "when a value jumps", "3d-glass-drum", () => With(70, 66, .3, .4)) };
    int W = 1800, H = 600; using var s = SKSurface.Create(new SKImageInfo(W, H)); var c = s.Canvas; Bg(c, W, H);
    Text(c, "Live effects – only where they fit the design, each one switchable", W / 2, 80, 46, gold, Fonts.NumberBold);
    for (int i = 0; i < 4; i++)
    {
        var f = fx[i]; Func<Readout> R = f.R;
        if (f.Name == "Slosh") { int n = 0; R = () => n++ < 4 ? With(35, 38, .3, .4) : With(68, 66, .3, .4); }
        using var side = Animated(new VitraSettings { Design = f.Id }, R, 3);
        float x = 40 + i * 435; Round(c, side, new SKRect(0, 104, 760, 620), new SKRect(x, 130, x + 410, 130 + 410 * 516 / 760f));
        Text(c, f.Name, x + 205, 130 + 410 * 516 / 760f + 70, 40, white, Fonts.NumberBold); Text(c, f.Sub, x + 205, 130 + 410 * 516 / 760f + 112, 28, soft, Fonts.Label);
    }
    Save(s, "effects.png");
}
// warnings + alarm + wide
{
    int W = 1820, H = 1230; using var s = SKSurface.Create(new SKImageInfo(W, H)); var c = s.Canvas; Bg(c, W, H);
    Text(c, "Warnings, alarm and the wide sidebar", W / 2, 80, 50, gold, Fonts.NumberBold);
    using var hotSide = Animated(new VitraSettings { Design = "3d-coolant-loop" }, () => With(97, 84, 1, .9, "CPU 97 °C"), 4);
    Round(c, hotSide, new SKRect(0, 0, 760, 1500), new SKRect(40, 130, 440, 130 + 400 * 1500 / 760f));
    Text(c, "red from 85 °C / 95 % · alarm frame", 240, 1180, 26, soft, Fonts.Label);
    using var alarm = SKImage.FromEncodedData(Path.Combine(ui, "alarm.png"));
    c.DrawImage(alarm, new SKRect(40, 1060 - 400 * alarm.Height / (float)alarm.Width - 0, 440, 1060), hi);
    using var wide = Animated(new VitraSettings { Design = "3d-coolant-loop", Columns = 2 }, () => normal, 5, 760, 1080, 1.4f);
    Round(c, wide, new SKRect(0, 0, 760 * 1.4f, 1080 * 1.4f), new SKRect(520, 130, 520 + 700, 130 + 700 * 1080 / 760f));
    Text(c, "two columns: CPU left, GPU right", 520 + 350, 1180, 26, soft, Fonts.Label);
    Text(c, "Settings → Position & Layout → Columns", 1500, 640, 28, white, Fonts.LabelSemi);
    Save(s, "warnings-wide.png");
}
foreach (var n in new[] { "settings-designs.png", "settings-position.png", "settings-sensors.png", "settings-colours.png", "settings-warnings.png", "settings-animation.png", "settings-about.png" }) File.Copy(Path.Combine(ui, n), Path.Combine(outDir, n), true);
