using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// VITRA 1.0 showcase video, 1080x1920 (TikTok), 30 fps. Every sidebar is drawn by the real VITRA renderer.
string outDir = args[0]; string logoPath = args[1]; string uiDir = args[2];
Directory.CreateDirectory(outDir);
const int W = 1080, H = 1920, FPS = 30;
using SKImage logo = SKImage.FromEncodedData(logoPath);
SKImage? Ui(string n) { string p = Path.Combine(uiDir, n); return File.Exists(p) ? SKImage.FromEncodedData(p) : null; }
using var uiDesigns = Ui("settings-designs.png"); using var uiSensors = Ui("settings-sensors.png"); using var uiPos = Ui("settings-position.png");
var gold = new SKColor(0xE8, 0xB4, 0x4A); var white = new SKColor(0xEE, 0xF3, 0xF8); var soft = new SKColor(0x9F, 0xB0, 0xC2);
var hi = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };

SKImage Sidebar(string id, Edge edge, float t, int w, int h, string profile = "amd-nvidia")
{
    var set = new VitraSettings { Design = id, Edge = edge };
    var rb = new ReadoutBuilder(); rb.Build(Profiles.Get(profile, (int)(t * 2)), set);
    var r = rb.Build(Profiles.Get(profile, (int)(t * 2) + 1), set);
    using var surf = SKSurface.Create(new SKImageInfo(w * 2, h * 2));
    surf.Canvas.Scale(2);
    new Scene(surf.Canvas, r, set, t, logo).Draw(w, h, "21:47");
    return surf.Snapshot();
}
void Text(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, float alpha = 1, Align a = Align.Center)
{
    using var p = new SKPaint { Typeface = tf, TextSize = size, Color = col.WithAlpha((byte)(255 * Math.Clamp(alpha, 0, 1))), IsAntialias = true, SubpixelText = true };
    float w = p.MeasureText(s);
    c.DrawText(s, a == Align.Center ? x - w / 2 : a == Align.Right ? x - w : x, y, p);
}
float Ease(float x) => x <= 0 ? 0 : x >= 1 ? 1 : 1 - MathF.Pow(1 - x, 3);
void Fade(SKCanvas c, float a) { if (a <= 0) return; using var p = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(255 * Math.Clamp(a, 0, 1))) }; c.DrawRect(0, 0, W, H, p); }
void Bg(SKCanvas c, float t)
{
    using var p = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(W / 2, H * 0.42f), H * 0.75f, new[] { new SKColor(18, 22, 30), new SKColor(4, 5, 8) }, SKShaderTileMode.Clamp) };
    c.DrawRect(0, 0, W, H, p);
    using var dot = new SKPaint { IsAntialias = true };
    for (int i = 0; i < 40; i++)
    {
        float x = Glass.Rnd(i) * W, y = H - (t * (20 + Glass.Rnd(i + 3) * 40) + Glass.Rnd(i + 7) * H) % H;
        dot.Color = new SKColor(255, 255, 255, (byte)(20 + 30 * Glass.Rnd(i + 9)));
        c.DrawCircle(x, y, 1.5f + Glass.Rnd(i + 2) * 3, dot);
    }
}
void Img(SKCanvas c, SKImage img, SKRect dst, float alpha = 1, float radius = 18)
{
    c.Save();
    c.ClipRoundRect(new SKRoundRect(dst, radius), antialias: true);
    using var p = new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * alpha)) };
    c.DrawImage(img, dst, p);
    c.Restore();
}

var designs = Designs.All;
// timeline (frames)
var scenes = new List<(string Name, int Frames)>
{
    ("coin", 105), ("title", 105), ("designs", designs.Count * 42), ("grid", 105), ("positions", 120), ("settings", 150), ("features", 135), ("outro", 135)
};
int total = scenes.Sum(s => s.Frames), frame = 0;
SKImage? gridImg = null;
foreach (var (name, frames) in scenes)
for (int f = 0; f < frames; f++, frame++)
{
    float t = frame / (float)FPS, u = f / (float)frames, local = f / (float)FPS;
    using var surf = SKSurface.Create(new SKImageInfo(W, H));
    var c = surf.Canvas;
    Bg(c, t);
    float edgeFade = Math.Max(1 - f / 12f, f > frames - 12 ? (f - (frames - 12)) / 12f : 0);
    switch (name)
    {
        case "coin":
        {
            float a = Ease(f / 30f), s = 560 + 40 * Ease(u);
            c.Save(); c.Translate(W / 2, H * 0.42f); c.RotateDegrees(-6 + 6 * Ease(f / 45f));
            Img(c, logo, new SKRect(-s / 2, -s / 2, s / 2, s / 2), a, s / 2); c.Restore();
            Text(c, "presents", W / 2, H * 0.42f + 400, 56, soft, Fonts.Label, Ease((f - 35) / 25f));
            break;
        }
        case "title":
        {
            float a = Ease(f / 20f);
            Text(c, "VITRA", W / 2, H * 0.47f, 250 + 20 * u, gold, Fonts.NumberBold, a);
            Text(c, "Your hardware, in glass.", W / 2, H * 0.47f + 110, 60, white, Fonts.NumberMedium, Ease((f - 25) / 20f));
            Text(c, "The new sidebar by NemeSIS", W / 2, H * 0.47f + 190, 40, soft, Fonts.Label, Ease((f - 45) / 20f));
            break;
        }
        case "designs":
        {
            int i = f / 42, k = f % 42; var d = designs[i];
            using var img = Sidebar(d.Id, Edge.Right, t, 380, 1080);
            float sc = 1.52f, w = 380 * sc, h = 1080 * sc, x = (W - w) / 2 + (1 - Ease(k / 8f)) * 120, y = 250;
            Img(c, img, new SKRect(x, y, x + w, y + h), Ease(k / 6f), 26);
            Text(c, d.Name, W / 2, 150, 72, white, Fonts.NumberBold, Ease(k / 8f));
            Text(c, $"{i + 1} / {designs.Count}  ·  {d.Family}", W / 2, 205, 34, gold, Fonts.Label, Ease(k / 8f));
            if (k < 4) Fade(c, 0.5f - k * 0.12f);
            break;
        }
        case "grid":
        {
            if (gridImg == null)
            {
                using var gs = SKSurface.Create(new SKImageInfo(1000, 1500));
                for (int i = 0; i < designs.Count; i++)
                {
                    using var img = Sidebar(designs[i].Id, Edge.Right, 1.3f, 380, 1080);
                    float cw = 1000 / 7f, ch = cw * 1080 / 380f; int col = i % 7, row = i / 7;
                    gs.Canvas.DrawImage(img, new SKRect(col * cw + 4, row * (ch + 10), (col + 1) * cw - 4, row * (ch + 10) + ch), hi);
                }
                gridImg = gs.Snapshot();
            }
            float z = 1.08f - 0.08f * Ease(u);
            float gw = 1000 * z, gh = 1500 * z;
            Img(c, gridImg, new SKRect((W - gw) / 2, 330, (W + gw) / 2, 330 + gh), Ease(f / 15f), 0);
            Text(c, "21 animated glass designs", W / 2, 200, 66, white, Fonts.NumberBold, Ease(f / 15f));
            break;
        }
        case "positions":
        {
            Text(c, "Left · Right · Top · Bottom", W / 2, 200, 62, white, Fonts.NumberBold, Ease(f / 15f));
            Text(c, "every design, every position", W / 2, 260, 36, gold, Fonts.Label, Ease(f / 15f));
            string[] ids = { "glass-cylinders", "vortex-tubes", "fizz", "ringed-planets" };
            Edge[] edges = { Edge.Right, Edge.Left, Edge.Top, Edge.Bottom };
            for (int q = 0; q < 4; q++)
            {
                float dh = 382, dw = dh * 16 / 9f, dx = (W - dw) / 2, dy = 320 + q * (dh + 24);
                float a = Ease((f - q * 8) / 15f);
                using var desk = SKSurface.Create(new SKImageInfo(1920, 1080));
                using (var dp = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, 1080), new[] { new SKColor(16, 24, 40), new SKColor(8, 10, 16) }, SKShaderTileMode.Clamp) }) desk.Canvas.DrawRect(0, 0, 1920, 1080, dp);
                using (var wp = new SKPaint { Color = new SKColor(30, 34, 44), IsAntialias = true }) desk.Canvas.DrawRoundRect(560, 300, 800, 480, 18, 18, wp);
                bool hor = edges[q] is Edge.Top or Edge.Bottom;
                using var sb = Sidebar(ids[q], edges[q], t, hor ? 1920 : 380, hor ? 220 : 1080);
                var rect = edges[q] switch { Edge.Right => new SKRect(1540, 0, 1920, 1080), Edge.Left => new SKRect(0, 0, 380, 1080), Edge.Top => new SKRect(0, 0, 1920, 220), _ => new SKRect(0, 860, 1920, 1080) };
                desk.Canvas.DrawImage(sb, rect, hi);
                using var dimg = desk.Snapshot();
                Img(c, dimg, new SKRect(dx, dy, dx + dw, dy + dh), a, 14);
            }
            break;
        }
        case "settings":
        {
            var shots = new[] { uiDesigns, uiSensors, uiPos }.Where(x => x != null).ToArray();
            string[] caps = { "Search · favourites · one click", "Every sensor, sorted by area", "Monitor · size · autostart" };
            int idx = Math.Min(shots.Length - 1, f / 50), k = f % 50;
            Text(c, "Clean settings", W / 2, 200, 66, white, Fonts.NumberBold, Ease(f / 15f));
            Text(c, caps[idx], W / 2, 262, 38, gold, Fonts.Label, Ease(k / 10f));
            var img = shots[idx]!; float sw = W - 80, sh = sw * img.Height / img.Width, zoom = 1 + 0.04f * k / 50f;
            c.Save(); c.Translate(W / 2, 360 + sh / 2); c.Scale(zoom);
            Img(c, img, new SKRect(-sw / 2, -sh / 2, sw / 2, sh / 2), Ease(k / 8f), 16); c.Restore();
            using var side = Sidebar("glitter-tubes", Edge.Right, t, 380, 1080);
            float sideH = H - (380 + sh) - 80, sideW = sideH * 380 / 1080;
            if (sideH > 300) Img(c, side, new SKRect(W / 2 - sideW / 2, 400 + sh, W / 2 + sideW / 2, 400 + sh + sideH), Ease(f / 20f), 14);
            break;
        }
        case "features":
        {
            string[] lines = { "LibreHardwareMonitor + OpenHardwareMonitor", "AIDA64 · HWiNFO optional", "CPU · GPU · iGPU · fans · RAM · drives · network", "Values never jump", "Hides in full-screen games", "Starts with Windows, no UAC prompt" };
            Text(c, "Built right", W / 2, 330, 80, gold, Fonts.NumberBold, Ease(f / 15f));
            for (int q = 0; q < lines.Length; q++)
                Text(c, lines[q], W / 2, 520 + q * 120, 44, white, Fonts.LabelSemi, Ease((f - 12 - q * 12) / 12f));
            using var side = Sidebar("bubble-column", Edge.Right, t, 380, 1080);
            Img(c, side, new SKRect(W / 2 - 150, 1280, W / 2 + 150, 1280 + 852), Ease((f - 70) / 20f) * 0.9f, 14);
            break;
        }
        case "outro":
        {
            Img(c, logo, new SKRect(W / 2 - 220, H * 0.28f - 220, W / 2 + 220, H * 0.28f + 220), Ease(f / 20f), 220);
            Text(c, "VITRA 1.0", W / 2, H * 0.28f + 360, 110, gold, Fonts.NumberBold, Ease((f - 10) / 20f));
            Text(c, "a NemeSIS production", W / 2, H * 0.28f + 450, 50, white, Fonts.NumberMedium, Ease((f - 25) / 20f));
            Text(c, "made with love", W / 2 - 30, H * 0.28f + 560, 46, soft, Fonts.Label, Ease((f - 40) / 20f));
            // a heart drawn as a path
            float hx = W / 2 + 175, hy = H * 0.28f + 545, hs = 34 * (1 + 0.08f * MathF.Sin(t * 6));
            using (var hp = new SKPath())
            {
                hp.MoveTo(hx, hy + hs * 0.55f);
                hp.CubicTo(hx - hs * 1.1f, hy - hs * 0.1f, hx - hs * 0.55f, hy - hs * 0.95f, hx, hy - hs * 0.4f);
                hp.CubicTo(hx + hs * 0.55f, hy - hs * 0.95f, hx + hs * 1.1f, hy - hs * 0.1f, hx, hy + hs * 0.55f);
                using var hpaint = new SKPaint { Color = new SKColor(0xFF, 0x4D, 0x6D, (byte)(255 * Ease((f - 40) / 20f))), IsAntialias = true };
                c.DrawPath(hp, hpaint);
            }
            Text(c, "link in bio", W / 2, H * 0.28f + 700, 44, gold, Fonts.LabelSemi, Ease((f - 55) / 20f));
            break;
        }
    }
    if (name is "coin") Fade(c, 1 - Ease(f / 25f));
    else if (name != "designs") Fade(c, Math.Max(0, 1 - f / 12f) * 0.8f);
    if (frame > total - 25) Fade(c, (frame - (total - 25)) / 25f);
    using var snap = surf.Snapshot(); using var data = snap.Encode(SKEncodedImageFormat.Jpeg, 92);
    File.WriteAllBytes(Path.Combine(outDir, $"{frame:00000}.jpg"), data.ToArray());
}
Console.WriteLine($"{total} frames");
