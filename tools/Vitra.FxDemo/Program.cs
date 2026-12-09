using System.Reflection;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// Draft video of the new effects, 1080x1920, 30 fps: the sidebar on a monitor, and a close-up below.
// Every picture is drawn by the real Sentinel renderer with scripted values.
string outDir = args[0]; string logoPath = args[1]; string? alarmPath = args.Length > 2 ? args[2] : null;
Directory.CreateDirectory(outDir);
const int W = 1080, H = 1920, FPS = 30;
using SKImage logo = SKImage.FromEncodedData(logoPath);
using SKImage? alarmImg = alarmPath != null && File.Exists(alarmPath) ? SKImage.FromEncodedData(alarmPath) : null;
var gold = new SKColor(0xE8, 0xB4, 0x4A); var white = new SKColor(0xEE, 0xF3, 0xF8); var soft = new SKColor(0x9F, 0xB0, 0xC2);
var hi = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };

void Set(object o, string prop, object? v) => o.GetType().GetProperty(prop)!.SetValue(o, v);
var baseSet = new VitraSettings();
var rb = new ReadoutBuilder(); rb.Build(Profiles.Get("amd-nvidia", 0), baseSet); var r0 = rb.Build(Profiles.Get("amd-nvidia", 1), baseSet);
Readout With(double cpuT, double gpuT, double cpuL, double gpuL, string? alarm = null)
{
    var r = (Readout)typeof(Readout).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(r0, null)!;
    Set(r, "Cpu", r0.Cpu! with { Temp = cpuT, Fill = cpuT / 100 }); Set(r, "Gpu", r0.Gpu! with { Temp = gpuT, Fill = gpuT / 100 });
    Set(r, "CpuRows", r0.CpuRows.Select(x => x.Key == "cpu.load" ? x with { Fill = cpuL, Value = Math.Round(cpuL * 100).ToString("0") } : x).ToList());
    Set(r, "GpuRows", r0.GpuRows.Select(x => x.Key.EndsWith(".load") ? x with { Fill = gpuL, Value = Math.Round(gpuL * 100).ToString("0") } : x).ToList());
    r.Alarm = alarm; return r;
}

void Text(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, float alpha = 1)
{
    using var p = new SKPaint { Typeface = tf, TextSize = size, Color = col.WithAlpha((byte)(255 * Math.Clamp(alpha, 0, 1))), IsAntialias = true, SubpixelText = true };
    c.DrawText(s, x - p.MeasureText(s) / 2, y, p);
}
float Ease(float x) => x <= 0 ? 0 : x >= 1 ? 1 : 1 - MathF.Pow(1 - x, 3);
float Lerp(float a, float b, float u) => a + (b - a) * Math.Clamp(u, 0, 1);

// segments: name, seconds, caption, design, settings tweak, values(t)
var segs = new List<(string Cap, string Sub, float Sec, Func<float, string> Design, Action<VitraSettings> Tweak, Func<float, Readout> Values)>
{
    ("40 · Flüssigkeit schwappt", "Wenn ein Wert springt, schwappt das Wasser nach", 7, _ => "3d-coolant-loop", _ => { },
        u => { double a = u < .2 ? 40 : u < .45 ? 82 : u < .7 ? 48 : 76; double b = u < .3 ? 45 : u < .55 ? 80 : u < .8 ? 38 : 70; return With(a, b, .3, .4); }),
    ("41 · Dampf und Hitzeflimmern", "Ab etwa 75 °C steigt Dampf auf, ab 85 °C wird es rot", 7, _ => "3d-coolant-loop", _ => { },
        u => With(Lerp(68, 93, u * 1.3f), Lerp(66, 90, u * 1.3f), .55, .6)),
    ("42 · Frost und Kondenswasser", "Wenn der PC kühl ist, beschlägt das Glas", 6, _ => "3d-ice-cylinder", _ => { },
        u => With(Lerp(42, 26, u * 1.5f), Lerp(44, 28, u * 1.5f), .05, .03)),
    ("43 · Funken und Glut", "Bei Volllast sprühen Funken aus der Flüssigkeit", 6, _ => "3d-cut-crystal", _ => { },
        u => With(79, 81, Lerp(.7f, 1f, u * 2), Lerp(.75f, 1f, u * 2))),
    ("44 · Farbe nach Temperatur", "Kalt blau → grün → orange → heiß rot", 8, _ => "glass-cylinders", s => s.TempGradient = true,
        u => With(Lerp(25, 92, u), Lerp(30, 88, u), .4, .5)),
    ("44 · auch in 3D", "Die Flüssigkeit nimmt die Temperatur-Farbe an", 6, _ => "3d-bubble-column", s => s.TempGradient = true,
        u => With(Lerp(28, 90, u), Lerp(35, 86, u), .4, .5)),
    ("Alarm bei Überhitzung", "Roter Rahmen, Hinweis in der Ecke und Warnton", 6, _ => "3d-coolant-loop", _ => { },
        u => With(97, 84, 1, .9, u > .2 ? "CPU 97 °C" : null)),
    ("Breite Sidebar · 2 Spalten", "CPU links, GPU rechts, mehr Sensoren sichtbar", 7, _ => "3d-coolant-loop", s => { s.Columns = 2; },
        u => With(Lerp(60, 88, u), Lerp(66, 80, u), Lerp(.4f, .97f, u), .7)),
};

// desktop wallpaper (drawn once)
SKImage Wallpaper()
{
    using var surf = SKSurface.Create(new SKImageInfo(1920, 1080)); var c = surf.Canvas;
    using (var p = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(1920, 1080), new[] { new SKColor(10, 16, 34), new SKColor(34, 14, 48), new SKColor(6, 8, 14) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(0, 0, 1920, 1080, p);
    using (var p = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 120) })
    { p.Color = new SKColor(60, 90, 220, 90); c.DrawCircle(520, 380, 300, p); p.Color = new SKColor(200, 60, 160, 70); c.DrawCircle(1100, 760, 340, p); }
    // two app windows
    using (var win = new SKPaint { IsAntialias = true, Color = new SKColor(22, 26, 34, 235) }) { c.DrawRoundRect(140, 120, 860, 560, 14, 14, win); c.DrawRoundRect(760, 420, 640, 420, 14, 14, win); }
    using (var bar = new SKPaint { Color = new SKColor(34, 40, 52) }) { c.DrawRect(140, 120, 860, 40, bar); c.DrawRect(760, 420, 640, 40, bar); }
    using (var line = new SKPaint { Color = new SKColor(60, 70, 88) }) for (int i = 0; i < 9; i++) { c.DrawRoundRect(180, 200 + i * 48, 500 + (i * 97 % 260), 14, 7, 7, line); if (i < 6) c.DrawRoundRect(800, 500 + i * 48, 300 + (i * 61 % 200), 14, 7, 7, line); }
    using (var tb = new SKPaint { Color = new SKColor(16, 18, 24, 245) }) c.DrawRect(0, 1032, 1920, 48, tb);
    using (var ic = new SKPaint { IsAntialias = true }) for (int i = 0; i < 7; i++) { ic.Color = i == 0 ? new SKColor(80, 150, 255) : new SKColor(120, 130, 150); c.DrawRoundRect(800 + i * 46, 1042, 30, 30, 7, 7, ic); }
    return surf.Snapshot();
}
using var wall = Wallpaper();

int total = (int)(segs.Sum(s => s.Sec) * FPS) + 3 * FPS + 2 * FPS, frame = 0;
void Save(SKSurface s) { using var img = s.Snapshot(); using var d = img.Encode(SKEncodedImageFormat.Png, 80); File.WriteAllBytes(Path.Combine(outDir, $"{frame++:00000}.png"), d.ToArray()); }

var monitor = new SKRect(40, 300, 1040, 862.5f); // 1000 x 562.5 screen
void Monitor(SKCanvas c, SKImage desk)
{
    using var bez = new SKPaint { IsAntialias = true, Color = new SKColor(14, 16, 20) };
    var outer = new SKRect(monitor.Left - 14, monitor.Top - 14, monitor.Right + 14, monitor.Bottom + 30);
    c.DrawRoundRect(outer, 16, 16, bez);
    using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(60, 66, 76) }; c.DrawRoundRect(outer, 16, 16, edge);
    Text(c, "NemeSIS", outer.MidX, outer.Bottom - 9, 14, new SKColor(110, 118, 130), Fonts.LabelSemi);
    using var neck = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, outer.Bottom), new SKPoint(0, outer.Bottom + 90), new[] { new SKColor(40, 44, 52), new SKColor(20, 22, 26) }, SKShaderTileMode.Clamp) };
    c.DrawRect(outer.MidX - 40, outer.Bottom, 80, 80, neck); c.DrawRoundRect(outer.MidX - 190, outer.Bottom + 76, 380, 18, 9, 9, neck);
    c.DrawImage(desk, monitor, hi);
    using var gl = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(monitor.Left, monitor.Top), new SKPoint(monitor.Left + 400, monitor.Bottom), new[] { new SKColor(255, 255, 255, 18), SKColors.Transparent }, SKShaderTileMode.Clamp) };
    c.DrawRect(monitor, gl);
}

SKImage Desk(SKImage side, int sideW, bool alarmOn, float alarmA)
{
    using var surf = SKSurface.Create(new SKImageInfo(1920, 1080)); var c = surf.Canvas;
    c.DrawImage(wall, 0, 0);
    c.DrawImage(side, new SKRect(1920 - sideW, 0, 1920, 1032), hi);
    if (alarmOn && alarmImg != null) { float w = alarmImg.Width, h = alarmImg.Height; using var p = new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * alarmA)) }; c.DrawImage(alarmImg, new SKRect(1920 - sideW - w - 24, 1032 - h - 24, 1920 - sideW - 24, 1032 - 24), p); }
    return surf.Snapshot();
}

void Background(SKCanvas c)
{
    using var p = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(W / 2, H * .45f), H * .8f, new[] { new SKColor(18, 22, 30), new SKColor(4, 5, 8) }, SKShaderTileMode.Clamp) };
    c.DrawRect(0, 0, W, H, p);
}

using var surface = SKSurface.Create(new SKImageInfo(W, H));
var cv = surface.Canvas;
// intro
for (int i = 0; i < 3 * FPS; i++)
{
    Background(cv); float a = Ease(i / 25f);
    cv.DrawImage(logo, new SKRect(W / 2 - 110, 560, W / 2 + 110, 780), hi);
    Text(cv, "NemeSIS Sentinel", W / 2, 880, 78, gold, Fonts.NumberBold, a);
    Text(cv, "Neue Effekte · Entwurf", W / 2, 960, 44, white, Fonts.NumberMedium, a);
    Text(cv, "40 · 41 · 42 · 43 · 44 · 51 + Warnung, Alarm, 2 Spalten", W / 2, 1030, 30, soft, Fonts.Label, a);
    Save(surface);
}
float T = 0;
foreach (var seg in segs)
{
    int n = (int)(seg.Sec * FPS);
    for (int i = 0; i < n; i++)
    {
        float u = i / (float)n; T += 1f / FPS;
        var set = new VitraSettings { Design = seg.Design(u) }; seg.Tweak(set);
        var r = seg.Values(u);
        int sw = set.Columns == 2 ? 760 : 380, sh = 1032;
        using var ss = SKSurface.Create(new SKImageInfo(sw * 2, sh * 2)); ss.Canvas.Scale(2);
        new Scene(ss.Canvas, r, set, T, logo).Draw(sw, sh, "21:47");
        using var side = ss.Snapshot();
        using var desk = Desk(side, sw, r.Alarm != null, Ease((u - .25f) * 5));
        Background(cv);
        float fa = Math.Min(1, Math.Min(i / 8f, (n - i) / 8f));
        Text(cv, seg.Cap, W / 2, 150, 56, gold, Fonts.NumberBold, fa);
        Text(cv, seg.Sub, W / 2, 215, 32, white, Fonts.Label, fa);
        Monitor(cv, desk);
        // close-up of the hero (and the top of the panels)
        float crop = set.Columns == 2 ? 470 : 312;
        var src = new SKRect(0, 40 * 2, sw * 2, (40 + crop) * 2);
        float zw = set.Columns == 2 ? 1000 : 960, zh = zw * src.Height / src.Width;
        var dst = new SKRect(W / 2 - zw / 2, 1010, W / 2 + zw / 2, 1010 + zh);
        if (dst.Bottom > 1860) { float k = (1860 - 1010) / zh; zw *= k; zh *= k; dst = new SKRect(W / 2 - zw / 2, 1010, W / 2 + zw / 2, 1010 + zh); }
        // lines from the sidebar on the monitor to the close-up
        float sx0 = monitor.Right - sw * monitor.Width / 1920f, sy1 = monitor.Top + (40 + crop) * monitor.Height / 1080f;
        using (var ln = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha(110) })
        { cv.DrawLine(sx0, monitor.Top + 40 * monitor.Height / 1080f, dst.Left, dst.Top, ln); cv.DrawLine(monitor.Right, sy1, dst.Right, dst.Top, ln); cv.DrawRect(sx0, monitor.Top + 40 * monitor.Height / 1080f, monitor.Right - sx0, sy1 - monitor.Top - 40 * monitor.Height / 1080f, ln); }
        cv.Save(); cv.ClipRoundRect(new SKRoundRect(dst, 22), antialias: true); cv.DrawImage(side, src, dst, hi); cv.Restore();
        using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = gold.WithAlpha(150) }) cv.DrawRoundRect(dst, 22, 22, fr);
        Text(cv, "Entwurf · noch nicht in der App", W / 2, 1895, 24, soft, Fonts.Label);
        Save(surface);
    }
}
for (int i = 0; i < 2 * FPS; i++)
{
    Background(cv); float a = Ease(i / 20f);
    cv.DrawImage(logo, new SKRect(W / 2 - 90, 640, W / 2 + 90, 820), hi);
    Text(cv, "Welche sollen rein?", W / 2, 920, 64, gold, Fonts.NumberBold, a);
    Text(cv, "NemeSIS Sentinel", W / 2, 990, 34, soft, Fonts.NumberMedium, a);
    Save(surface);
}
Console.WriteLine($"{frame} frames");
