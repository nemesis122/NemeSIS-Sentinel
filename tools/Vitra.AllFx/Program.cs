using System.Reflection;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// All designs with the new live effects, 1080x1920, 30 fps, four designs a page.
// args: outDir logo firstPage lastPage (pages are 0-based, frames are numbered globally)
string outDir = args[0]; using SKImage logo = SKImage.FromEncodedData(args[1]);
int p0 = int.Parse(args[2]), p1 = int.Parse(args[3]); bool wholeBar = args.Length > 4 && args[4] == "full";
Directory.CreateDirectory(outDir);
const int W = 1080, H = 1920, FPS = 30; int PageFrames = wholeBar ? 75 : 105, Per = wholeBar ? 2 : 4;
var gold = new SKColor(0xE8, 0xB4, 0x4A); var white = new SKColor(0xEE, 0xF3, 0xF8); var soft = new SKColor(0x9F, 0xB0, 0xC2);
var hi = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
void Set(object o, string prop, object? v) => o.GetType().GetProperty(prop)!.SetValue(o, v);
var rb = new ReadoutBuilder(); var bs = new VitraSettings(); rb.Build(Profiles.Get("amd-nvidia", 0), bs); var r0 = rb.Build(Profiles.Get("amd-nvidia", 1), bs);
Readout With(double cpuT, double gpuT, double cpuL, double gpuL)
{
    var r = (Readout)typeof(Readout).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(r0, null)!;
    Set(r, "Cpu", r0.Cpu! with { Temp = cpuT, Fill = cpuT / 100 }); Set(r, "Gpu", r0.Gpu! with { Temp = gpuT, Fill = gpuT / 100 });
    Set(r, "CpuRows", r0.CpuRows.Select(x => x.Key == "cpu.load" ? x with { Fill = cpuL, Value = Math.Round(cpuL * 100).ToString("0") } : x).ToList());
    Set(r, "GpuRows", r0.GpuRows.Select(x => x.Key.EndsWith(".load") ? x with { Fill = gpuL, Value = Math.Round(gpuL * 100).ToString("0") } : x).ToList());
    return r;
}
float L(float a, float b, float u) => a + (b - a) * Math.Clamp(u, 0, 1);
Func<float, Readout> hot = u => With(L(80, 93, u * 1.6f), L(78, 90, u * 1.6f), .55, .6);
Func<float, Readout> cold = u => With(L(33, 22, u * 2), L(34, 24, u * 2), .05, .04);
Func<float, Readout> full = u => With(68, 70, L(.86f, 1, u * 2), L(.9f, 1, u * 2));
Func<float, Readout> slosh = u => { double a = u < .2 ? 38 : u < .5 ? 70 : u < .78 ? 42 : 66; double b = u < .32 ? 40 : u < .62 ? 68 : 36; return With(a, b, .3, .4); };
var red = new SKColor(0xFF, 0x5A, 0x4A); var ice = new SKColor(0x9F, 0xD8, 0xFF); var amber = new SKColor(0xFF, 0xB1, 0x3D); var green = new SKColor(0x2F, 0xE3, 0x9B);
(string Tag, SKColor Col, Func<float, Readout> V)[] Effects(Design d)
{
    if (Fx.HasLiquid(d)) return new[] { ("Dampf + Rot", red, hot), ("Frost", ice, cold), ("Funken", amber, full), ("Schwappen", green, slosh) };
    string h = d.Hero;
    if (h == "speaker") return new[] { ("Druckwellen", amber, full), ("Rot glühend", red, hot) };
    if (h == "vu") return new[] { ("Peak-Licht + Zittern", red, hot), ("Anschlag", amber, full) };
    if (h == "lava") return new[] { ("Glüht heiß", red, hot), ("Glitzern", amber, full) };
    return new[] { ("Hitze", red, hot), ("Kälte", ice, cold), ("Volllast", amber, full) };
}
void Text(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, bool center = true)
{
    using var p = new SKPaint { Typeface = tf, TextSize = size, Color = col, IsAntialias = true, SubpixelText = true };
    c.DrawText(s, center ? x - p.MeasureText(s) / 2 : x, y, p);
}
var designs = Designs.All.OrderBy(d => d.Is3D() ? 0 : 1).ToList();
int pages = (designs.Count + Per - 1) / Per;
const float Scale = 1.37f; float CropH = wholeBar ? 1080 : 600, TW = 380 * Scale, TH = CropH * Scale;
using var surface = SKSurface.Create(new SKImageInfo(W, H)); var cv = surface.Canvas;
for (int page = p0; page <= Math.Min(p1, pages - 1); page++)
{
    for (int i = 0; i < PageFrames; i++)
    {
        float u = i / (float)PageFrames, T = (page * PageFrames + i) / (float)FPS;
        using (var bg = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(W / 2, H * .45f), H * .8f, new[] { new SKColor(18, 22, 30), new SKColor(4, 5, 8) }, SKShaderTileMode.Clamp) }) cv.DrawRect(0, 0, W, H, bg);
        cv.DrawImage(logo, new SKRect(40, 44, 112, 116), hi);
        Text(cv, "NemeSIS Sentinel · alle 82 Designs", 130, 92, 46, gold, Fonts.NumberBold, false);
        Text(cv, wholeBar ? "die ganze Sidebar · Version 1.3.0 mit passenden Effekten" : "jedes Design mit dem Effekt, der zu ihm passt · Entwurf", 130, 136, 26, soft, Fonts.Label, false);
        for (int k = 0; k < Per; k++)
        {
            int idx = page * Per + k; if (idx >= designs.Count) break;
            var d = designs[idx]; var list = Effects(d); var e = list[(idx + page) % list.Length];
            var set = new VitraSettings { Design = d.Id };
            using var ss = SKSurface.Create(new SKImageInfo((int)(380 * Scale), (int)(1080 * Scale))); ss.Canvas.Scale(Scale);
            new Scene(ss.Canvas, e.V(u), set, T, logo).Draw(380, 1080, "21:47");
            using var img = ss.Snapshot();
            float x = 14 + (k % 2) * (TW + 12), y = wholeBar ? 190 : 175 + (k / 2) * (TH + 18);
            var dst = new SKRect(x, y, x + TW, y + TH);
            cv.Save(); cv.ClipRoundRect(new SKRoundRect(dst, 18), antialias: true);
            cv.DrawImage(img, new SKRect(0, 0, TW, TH), dst, hi);
            if (!wholeBar)
            using (var shade = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, dst.Bottom - 90), new SKPoint(0, dst.Bottom), new[] { SKColors.Transparent, new SKColor(0, 0, 0, 230) }, SKShaderTileMode.Clamp) }) cv.DrawRect(dst.Left, dst.Bottom - 90, TW, 90, shade);
            cv.Restore();
            float ly = wholeBar ? dst.Bottom + 52 : dst.Bottom - 20;
            Text(cv, $"{idx + 1}. {d.Name}", x + (wholeBar ? 4 : 16), ly, 28, white, Fonts.NumberBold, false);
            using var tp = new SKPaint { Typeface = Fonts.LabelBold, TextSize = 20, IsAntialias = true };
            float tw = tp.MeasureText(e.Tag) + 22;
            using (var pill = new SKPaint { IsAntialias = true, Color = e.Col.WithAlpha(230) }) cv.DrawRoundRect(dst.Right - tw - (wholeBar ? 2 : 14), ly - 26, tw, 32, 16, 16, pill);
            Text(cv, e.Tag, dst.Right - tw - (wholeBar ? -9 : 3), ly - 3, 20, new SKColor(10, 12, 16), Fonts.LabelBold, false);
            using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = new SKColor(255, 255, 255, 30) }) cv.DrawRoundRect(dst, 18, 18, fr);
        }
        Text(cv, $"Seite {page + 1} / {pages}", W / 2, 1890, 24, soft, Fonts.Label);
        using var snap = surface.Snapshot(); using var data = snap.Encode(SKEncodedImageFormat.Png, 80);
        File.WriteAllBytes(Path.Combine(outDir, $"{page * PageFrames + i:00000}.png"), data.ToArray());
    }
    Console.WriteLine($"page {page + 1}/{pages}");
}
