using System.Reflection;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// Video of the settings menu, 1080x1920, 30 fps: every page with what it changes in the sidebar.
// args: outDir logo uiDir
string outDir = args[0]; using SKImage logo = SKImage.FromEncodedData(args[1]); string ui = args[2];
Directory.CreateDirectory(outDir);
const int W = 1080, H = 1920, FPS = 30;
SKImage Ui(string n) => SKImage.FromEncodedData(Path.Combine(ui, n));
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
float L(float a, float b, float u) => a + (b - a) * Math.Clamp(u, 0, 1);
float Ease(float x) => x <= 0 ? 0 : x >= 1 ? 1 : 1 - MathF.Pow(1 - x, 3);
void Text(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, float a = 1, bool center = true)
{
    using var p = new SKPaint { Typeface = tf, TextSize = size, Color = col.WithAlpha((byte)(255 * Math.Clamp(a, 0, 1))), IsAntialias = true, SubpixelText = true };
    c.DrawText(s, center ? x - p.MeasureText(s) / 2 : x, y, p);
}
SKImage Side(VitraSettings set, Readout r, float t, int w = 380, int h = 1080, float scale = 2)
{
    using var s = SKSurface.Create(new SKImageInfo((int)(w * scale), (int)(h * scale))); s.Canvas.Scale(scale);
    new Scene(s.Canvas, r, set, t, logo).Draw(w, h, "21:47"); return s.Snapshot();
}
void Crop(SKCanvas c, SKImage img, SKRect srcCss, SKRect dst, float scale = 2, float radius = 18)
{
    var src = new SKRect(srcCss.Left * scale, srcCss.Top * scale, srcCss.Right * scale, srcCss.Bottom * scale);
    c.Save(); c.ClipRoundRect(new SKRoundRect(dst, radius), antialias: true); c.DrawImage(img, src, dst, hi); c.Restore();
    using var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = new SKColor(255, 255, 255, 35) }; c.DrawRoundRect(dst, radius, radius, fr);
}
// screenshot area on the video: 1180x800 -> 1040 wide
var shotDst = new SKRect(20, 300, 1060, 300 + 800 * 1040f / 1180);
float SX(float x) => shotDst.Left + x * shotDst.Width / 1180;
float SY(float y) => shotDst.Top + y * shotDst.Height / 800;
void Mark(SKCanvas c, SKRect r, float t)
{
    var d = new SKRect(SX(r.Left), SY(r.Top), SX(r.Right), SY(r.Bottom)); d.Inflate(4, 4);
    using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = gold.WithAlpha((byte)(150 + 100 * MathF.Sin(t * 5))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3) };
    c.DrawRoundRect(d, 12, 12, p);
}
void Shot(SKCanvas c, SKImage img, float alpha = 1)
{
    using var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(160), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 18) }; c.DrawRoundRect(SKRect.Inflate(shotDst, 4, 4), 16, 16, sh);
    c.Save(); c.ClipRoundRect(new SKRoundRect(shotDst, 14), antialias: true);
    using var p = new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * alpha)) }; c.DrawImage(img, shotDst, p); c.Restore();
}
void Bg(SKCanvas c)
{
    using var p = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(W / 2, H * .45f), H * .8f, new[] { new SKColor(18, 22, 30), new SKColor(4, 5, 8) }, SKShaderTileMode.Clamp) };
    c.DrawRect(0, 0, W, H, p);
}
void Head(SKCanvas c, int no, string title, string sub, float a)
{
    c.DrawImage(logo, new SKRect(40, 60, 104, 124), hi);
    Text(c, "Sentinel · Einstellungen", 122, 104, 30, soft, Fonts.NumberMedium, a, false);
    Text(c, no > 0 ? $"{no}. {title}" : title, W / 2, 200, 58, gold, Fonts.NumberBold, a);
    Text(c, sub, W / 2, 258, 30, white, Fonts.Label, a);
}
void Note(SKCanvas c, string[] lines, float y, float a)
{
    for (int i = 0; i < lines.Length; i++) Text(c, lines[i], W / 2, y + i * 46, 32, i == 0 ? white : soft, i == 0 ? Fonts.LabelSemi : Fonts.Label, a);
}

using var sDesigns = Ui("settings-designs.png"); using var sDesigns2 = Ui("settings-designs-2.png"); using var sDesigns3 = Ui("settings-designs-3.png");
using var sPos = Ui("settings-position.png"); using var sSens = Ui("settings-sensors.png"); using var sCol = Ui("settings-colours.png");
using var sWarn = Ui("settings-warnings.png"); using var sAnim = Ui("settings-animation.png"); using var sAbout = Ui("settings-about.png"); using var alarm = Ui("alarm.png");

using var surface = SKSurface.Create(new SKImageInfo(W, H)); var cv = surface.Canvas;
int frame = 0; float T = 0;
void Save() { using var img = surface.Snapshot(); using var d = img.Encode(SKEncodedImageFormat.Png, 80); File.WriteAllBytes(Path.Combine(outDir, $"{frame++:00000}.png"), d.ToArray()); T += 1f / FPS; }
void Section(float sec, Action<float, int> draw) { int n = (int)(sec * FPS); for (int i = 0; i < n; i++) { Bg(cv); draw(i / (float)n, n); Save(); } }
float Fade(float u, int n) { float f = u * n; return Math.Min(1, Math.Min(f / 8, (n - f) / 8)); }
var normal = With(62, 71, .47, .6);

// intro
Section(2.5f, (u, n) => { float a = Ease(u * 3); cv.DrawImage(logo, new SKRect(W / 2 - 110, 600, W / 2 + 110, 820), hi); Text(cv, "NemeSIS Sentinel", W / 2, 920, 76, gold, Fonts.NumberBold, a); Text(cv, "Das Einstellungsmenü · Version 1.3.0", W / 2, 990, 40, white, Fonts.NumberMedium, a); });
// how to open
Section(4.5f, (u, n) => {
    float a = Fade(u, n); Head(cv, 0, "Menü öffnen", "Drei Wege führen in die Einstellungen", a);
    using var side = Side(new VitraSettings { Design = "3d-coolant-loop" }, normal, T);
    var dst = new SKRect(90, 320, 990, 320 + 900 * 330f / 380); Crop(cv, side, new SKRect(0, 0, 380, 330), dst);
    float k = dst.Width / 380; var lr = new SKRect(dst.Left + 10 * k, dst.Top + 14 * k, dst.Left + 46 * k, dst.Top + 50 * k);
    using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = gold.WithAlpha((byte)(160 + 90 * MathF.Sin(T * 6))) }) cv.DrawOval(lr, ring);
    Note(cv, new[] { "1. Auf das NemeSIS-Logo oben klicken", "2. Rechtsklick irgendwo auf die Sidebar", "3. Das NemeSIS-Symbol im Infobereich (Tray) anklicken" }, 1300, a);
});
// designs
Section(7, (u, n) => {
    float a = Fade(u, n); Head(cv, 1, "Designs", "82 Designs, davon 53 in echtem 3D · Suche und Favoriten ★", a);
    var img = u < .38f ? sDesigns : u < .7f ? sDesigns2 : sDesigns3; Shot(cv, img, a);
    if (u < .38f) { Mark(cv, new SKRect(247, 73, 885, 112), T); Mark(cv, new SKRect(896, 76, 1012, 110), T); }
    string[] ids = { "3d-coolant-loop", "3d-galileo", "3d-vu-meter", "glass-cylinders", "3d-crystal-cluster", "3d-ice-cylinder" };
    var set = new VitraSettings { Design = ids[Math.Min(ids.Length - 1, (int)(u * ids.Length))] };
    using var side = Side(set, normal, T);
    Crop(cv, side, new SKRect(0, 40, 380, 360), new SKRect(240, 1080, 840, 1080 + 600 * 320f / 380));
    Text(cv, "Ein Klick auf ein Design – die Sidebar wechselt sofort", W / 2, 1660, 30, soft, Fonts.Label, a);
});
// position
Section(6, (u, n) => {
    float a = Fade(u, n); Head(cv, 2, "Position & Layout", "Rechts, links, oben, unten · Breite · 1 oder 2 Spalten", a);
    Shot(cv, sPos, a); Mark(cv, u < .5f ? new SKRect(247, 139, 1143, 286) : new SKRect(707, 300, 1153, 378), T);
    var set = new VitraSettings { Design = "3d-coolant-loop", Columns = u < .5f ? 1 : 2 };
    using var side = Side(set, normal, T, set.Width, 1080, 1.4f);
    if (set.Columns == 1) Crop(cv, side, new SKRect(0, 0, 380, 560), new SKRect(330, 1080, 750, 1080 + 420 * 560f / 380), 1.4f);
    else Crop(cv, side, new SKRect(0, 0, 760, 600), new SKRect(110, 1080, 970, 1080 + 860 * 600f / 760), 1.4f);
    Text(cv, u < .5f ? "Normale Sidebar, 1 Spalte" : "Breite Sidebar: CPU links, GPU rechts", W / 2, 1860, 32, white, Fonts.LabelSemi, a);
});
// sensors
Section(5, (u, n) => {
    float a = Fade(u, n); Head(cv, 3, "Sensors", "Jeden Sensor einzeln ein- und ausschalten · Quelle wählen", a);
    Shot(cv, sSens, a); Mark(cv, u < .5f ? new SKRect(247, 154, 1153, 233) : new SKRect(255, 405, 530, 437), T);
    Note(cv, new[] { "Quelle: eingebaut (LHM + OHM), AIDA64 oder HWiNFO", "Ausgeschaltete Sensoren verschwinden aus der Sidebar", "Deine Auswahl bleibt, auch wenn du das Design wechselst" }, 1260, a);
});
// colours
Section(6, (u, n) => {
    float a = Fade(u, n); Head(cv, 4, "Colours", "Farben für Werte und Texte · bunt oder NemeSIS · Farbe nach Temperatur", a);
    Shot(cv, sCol, a); Mark(cv, u < .5f ? new SKRect(247, 379, 1153, 443) : new SKRect(247, 303, 1153, 366), T);
    var sets = new[] { (new VitraSettings { Design = "glass-cylinders" }, "Colourful"), (new VitraSettings { Design = "glass-cylinders", Colourful = false }, "NemeSIS"), (new VitraSettings { Design = "glass-cylinders", TempGradient = true }, "nach Temperatur") };
    var r = With(L(30, 90, u), L(40, 80, u), .4, .5);
    for (int i = 0; i < 3; i++) { using var side = Side(sets[i].Item1, r, T, 380, 1080, 1.2f); var dst = new SKRect(30 + i * 345, 1100, 30 + i * 345 + 330, 1100 + 330 * 300f / 380); Crop(cv, side, new SKRect(0, 52, 380, 352), dst, 1.2f); Text(cv, sets[i].Item2, dst.MidX, dst.Bottom + 44, 28, white, Fonts.LabelSemi, a); }
});
// warnings
Section(7, (u, n) => {
    float a = Fade(u, n); Head(cv, 5, "Warnings", "Rot ab 85 °C oder 95 % Last · Alarm bei Überhitzung", a);
    Shot(cv, sWarn, a); Mark(cv, u < .45f ? new SKRect(247, 139, 1153, 357) : new SKRect(247, 370, 1153, 664), T);
    float cpu = L(78, 97, u * 1.6f);
    var r = With(cpu, L(70, 86, u), L(.6f, 1, u * 1.4f), .8, u > .6f ? $"CPU {Math.Round(cpu):0} °C" : null);
    using var side = Side(new VitraSettings { Design = "3d-coolant-loop" }, r, T, 380, 1080, 1.4f);
    Crop(cv, side, new SKRect(0, 0, 380, 520), new SKRect(60, 1080, 60 + 420, 1080 + 420 * 520f / 380), 1.4f);
    if (u > .6f) { float aa = Ease((u - .6f) * 6); using var p = new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * aa)) }; cv.DrawImage(alarm, new SKRect(520, 1300, 520 + 520, 1300 + 520 * alarm.Height / (float)alarm.Width), p); Text(cv, "+ Warnton", 780, 1300 + 520 * alarm.Height / (float)alarm.Width + 50, 30, soft, Fonts.Label, aa); }
    else { Text(cv, "Grenzen einstellbar", 770, 1420, 32, white, Fonts.LabelSemi, a); Text(cv, "alles abschaltbar", 770, 1466, 32, soft, Fonts.Label, a); }
});
// animation & effects
Section(10, (u, n) => {
    float a = Fade(u, n); Head(cv, 6, "Animation & Effekte", "Hauptschalter „Effects“ oder jeden Effekt einzeln", a);
    Shot(cv, sAnim, a);
    int k = Math.Min(3, (int)(u * 4)); float v = u * 4 - k;
    Mark(cv, new SKRect(247, 289 + k * 77, 1153, 353 + k * 77), T);
    (string Name, string Design, Readout R)[] fx = {
        ("Schwappen", "3d-coolant-loop", With(v < .3f ? 40 : v < .65f ? 72 : 46, v < .45f ? 44 : 70, .3, .4)),
        ("Dampf / Hitze ab 72 °C", "3d-bubble-column", With(L(78, 92, v * 1.4f), L(76, 89, v * 1.4f), .5, .5)),
        ("Frost / Kälte unter 35 °C", "3d-ice-cylinder", With(L(32, 22, v * 2), L(33, 24, v * 2), .05, .04)),
        ("Funken ab 88 % Last", "3d-cut-crystal", With(68, 70, L(.88f, 1, v * 2), L(.9f, 1, v * 2))) };
    using var side = Side(new VitraSettings { Design = fx[k].Design }, fx[k].R, T, 380, 1080, 1.6f);
    Crop(cv, side, new SKRect(0, 52, 380, 352), new SKRect(190, 1080, 890, 1080 + 700 * 300f / 380), 1.6f);
    Text(cv, fx[k].Name, W / 2, 1740, 36, white, Fonts.LabelSemi, a);
});
// about
Section(3.5f, (u, n) => {
    float a = Fade(u, n); Head(cv, 7, "About", "Version, Sensoren und NemeSIS", a); Shot(cv, sAbout, a);
    Note(cv, new[] { "Jede Seite hat „Reset this page“", "Alles wird automatisch gespeichert" }, 1260, a);
});
// outro
Section(2.5f, (u, n) => { float a = Ease(u * 3); cv.DrawImage(logo, new SKRect(W / 2 - 100, 640, W / 2 + 100, 840), hi); Text(cv, "NemeSIS Sentinel 1.3.0", W / 2, 940, 64, gold, Fonts.NumberBold, a); Text(cv, "Your hardware, in glass and light.", W / 2, 1005, 34, soft, Fonts.NumberMedium, a); });
Console.WriteLine($"{frame} frames");
