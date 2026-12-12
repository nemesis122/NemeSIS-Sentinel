#nullable disable
using SkiaSharp;
using Vitra.Core;
namespace Vitra.Render;

/// <summary>The 17 draft designs (premium, favourite style, realistic), built in locally for a look in the real renderer.
/// Drawn in the same 380-wide hero space as the Luxury 3D designs.</summary>
internal static class Drafts
{
    public static readonly string[] Heroes = { "x-d-ferro", "x-d-coolant", "x-d-metal", "x-d-plasma", "x-d-hourglass", "x-d-waterfall", "x-d-gyrotank", "x-d-obsidian", "x-d-lspheres", "x-d-auroratank", "x-d-knobcounter", "x-d-pendulum", "x-d-armillary", "x-d-cube", "x-d-boiler", "x-d-drop", "x-d-floatmono", "x-d-manometer", "x-d-nixie", "x-d-thermo", "x-d-pilot", "x-d-tape", "x-d-compass", "x-d-waterland", "x-d-medal" };
    static readonly int[] FilmId = { 0, 1, 2, 3, 4, 20, 21, 22, 23, 24, 25, 30, 31, 32, 33, 34, 35, 50, 51, 52, 53, 54, 55, 56, 57 };
    public static bool Is(string hero) => Array.IndexOf(Heroes, hero) >= 0;
    /// <summary>Drafts drawn once across the whole panel instead of once per part.</summary>
    public static bool Full(int index) => FilmId[index] == 56;
    public static void DrawFull(SKCanvas c, int index, Lux.Side[] sd, SKRect area, float T)
    {
        float cl = sd[0].HasLoad ? sd[0].Load / 100f : Clamp01((sd[0].TempF - 20) / 80), gl = sd.Length > 1 ? (sd[1].HasLoad ? sd[1].Load / 100f : Clamp01((sd[1].TempF - 20) / 80)) : cl;
        c.Save(); c.Translate(area.Left, 0); c.Scale(area.Width / 354f, 1); c.Translate(-13, 0);
        WaterfallLand(c, T, sd[0].TempF, sd.Length > 1 ? sd[1].TempF : sd[0].TempF, cl, gl, sd);
        c.Restore();
    }
    static float Clamp01(float x) => Math.Clamp(x, 0, 1);
    static float Ease(float x) => x <= 0 ? 0 : x >= 1 ? 1 : x < .5f ? 4 * x * x * x : 1 - MathF.Pow(-2 * x + 2, 3) / 2;
    static readonly SKColor[] StudioEnv = { new SKColor(0xFF, 0xFF, 0xFF), new SKColor(0xD8, 0xDE, 0xE8), new SKColor(0x7A, 0x82, 0x90), new SKColor(0x14, 0x16, 0x1A), new SKColor(0x05, 0x05, 0x07), new SKColor(0x3A, 0x30, 0x28), new SKColor(0x12, 0x10, 0x0E) };
    static readonly float[] StudioPos = { 0, .18f, .4f, .49f, .52f, .7f, 1 };
    [ThreadStatic] static SKCanvas RealCanvas;
    static void Blob(SKCanvas c, float x, float y, float r, SKColor col, float a)
{
    if (a <= 0 || r <= 0) return;
    using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), r, new[] { col.WithAlpha((byte)(255 * Clamp01(a))), col.WithAlpha((byte)(90 * Clamp01(a))), col.WithAlpha(0) }, new[] { 0f, .35f, 1f }, SKShaderTileMode.Clamp) };
    c.DrawCircle(x, y, r, p);
}
    static float Hash01(int n) { n = (n << 13) ^ n; return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483648f; }
    static SKColor TempCol(float tc) { tc = Math.Clamp(tc, 20, 100); var a = new[] { new SKColor(70, 160, 255), new SKColor(60, 220, 150), new SKColor(255, 190, 60), new SKColor(255, 70, 60) }; float f = (tc - 20) / 80 * 3; int i = Math.Min(2, (int)f); float k = f - i; return new SKColor((byte)(a[i].Red + (a[i + 1].Red - a[i].Red) * k), (byte)(a[i].Green + (a[i + 1].Green - a[i].Green) * k), (byte)(a[i].Blue + (a[i + 1].Blue - a[i].Blue) * k)); }
    static void FloorGlow(SKCanvas c, float cx, float y, float w, SKColor col, float k)
{
    using (var g = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(110 * k)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 14) }) c.DrawOval(new SKRect(cx - w * .62f, y - 10, cx + w * .62f, y + 14), g);
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(cx - w * .5f, y - 4, cx + w * .5f, y + 6), sh);
}
    static void ThickGlass(SKCanvas c, SKRect r, float rad, Action inside, SKColor tint)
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
    static void Chrome(SKCanvas c, SKRect r, float rad, bool gold2 = false)
{
    var cols = gold2 ? new[] { new SKColor(0xFF, 0xE9, 0xA8), new SKColor(0xB8, 0x86, 0x2E), new SKColor(0x6A, 0x46, 0x10), new SKColor(0xE8, 0xC2, 0x6A), new SKColor(0x8A, 0x60, 0x1C) }
                     : new[] { new SKColor(0xF4, 0xF7, 0xFC), new SKColor(0x8C, 0x94, 0xA2), new SKColor(0x2A, 0x2E, 0x36), new SKColor(0xC8, 0xCE, 0xD8), new SKColor(0x5A, 0x60, 0x6C) };
    using (var m = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, 0), new SKPoint(r.Right, 0), cols, new[] { 0, .25f, .5f, .75f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRoundRect(r, rad, rad, m);
    using (var top = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 90) }) c.DrawRect(r.Left + rad, r.Top, r.Width - 2 * rad, 1.2f, top);
}
    static void NumD(SKCanvas c, string v, float x, float y, float size)
{
    using (var sh = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = size, Color = SKColors.Black.WithAlpha(150), TextAlign = SKTextAlign.Center, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }) c.DrawText(v, x, y + 3, sh);
    using (var p2 = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = size, Color = SKColors.White, TextAlign = SKTextAlign.Center }) c.DrawText(v, x, y, p2);
    using (var u2 = new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = size * .3f, Color = new SKColor(255, 255, 255, 200), TextAlign = SKTextAlign.Center }) c.DrawText("°C", x, y + size * .42f, u2);
}
    static void Plinth(SKCanvas c, float cx, float y, SKColor col)
{
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(cx - 52, y + 10, cx + 52, y + 26), sh);
    using (var side = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 52, 0), new SKPoint(cx + 52, 0), new[] { new SKColor(0x30, 0x34, 0x3C), new SKColor(0xB8, 0xC0, 0xCC), new SKColor(0x22, 0x26, 0x2E) }, null, SKShaderTileMode.Clamp) }) { c.DrawRect(cx - 52, y, 104, 12, side); c.DrawOval(new SKRect(cx - 52, y + 6, cx + 52, y + 18), side); }
    using (var top = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - 8), new SKPoint(0, y + 8), new[] { new SKColor(0x5A, 0x60, 0x6C), new SKColor(0x1A, 0x1C, 0x22) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(cx - 52, y - 8, cx + 52, y + 8), top);
    using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = col, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3) }) c.DrawOval(new SKRect(cx - 38, y - 5, cx + 38, y + 5), ring);
}
    static SKShader ChromeEnv(SKRect r, float tilt = 0) => SKShader.CreateLinearGradient(new SKPoint(r.MidX + tilt, r.Top), new SKPoint(r.MidX - tilt, r.Bottom), StudioEnv, StudioPos, SKShaderTileMode.Clamp);
    static void ChromeSphere(SKCanvas c, float x, float y, float R, SKColor tint)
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
    static void Studio(SKCanvas c, float cx, SKColor col, Action obj)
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
    static void RealObj(SKCanvas c0, int id, float cx, float T, float L, float tc, SKColor col)
{
    var c = RealCanvas ?? c0; float fy = 266;
    switch (id)
    {
        case 30: // mercury pendulum: a chrome sphere swings over a glass dish, the swing grows with the load
        {
            var dish = new SKRect(cx - 50, fy - 28, cx + 50, fy);
            using (var lq = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, dish.Top + 8), new SKPoint(0, dish.Bottom), new[] { Palette.Mix(col, SKColors.White, .35).WithAlpha(230), col.WithAlpha(200) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(dish.Left + 6, dish.Top + 6, dish.Right - 6, dish.Top + 18), lq);
            using (var dg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(255, 255, 255, 150) }) { c.DrawOval(new SKRect(dish.Left, dish.Top, dish.Right, dish.Top + 22), dg); using var bowl = new SKPath(); bowl.AddArc(new SKRect(dish.Left, dish.Top - 6, dish.Right, dish.Bottom + 2), 0, 180); c.DrawPath(bowl, dg); }
            // a polished stand: two round posts and a cross bar, shaded like chrome cylinders, with ball caps
            var cyl = new[] { new SKColor(0x2A, 0x2E, 0x36), new SKColor(0xD8, 0xDE, 0xE8), SKColors.White, new SKColor(0x7A, 0x82, 0x90), new SKColor(0x1A, 0x1C, 0x22) }; var cylP = new[] { 0, .3f, .42f, .65f, 1 };
            foreach (float px0 in new[] { cx - 58f, cx + 58f })
            {
                using (var pp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(px0 - 3, 0), new SKPoint(px0 + 3, 0), cyl, cylP, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(px0 - 3, 106, px0 + 3, fy - 2), 2, 2, pp);
                using (var foot = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(px0 - 9, 0), new SKPoint(px0 + 9, 0), cyl, cylP, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(px0 - 9, fy - 6, px0 + 9, fy + 1), foot);
                ChromeSphere(c, px0, 105, 4.5f, col);
            }
            using (var bar = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 104), new SKPoint(0, 111), cyl, cylP, SKShaderTileMode.Clamp) }) c.DrawRect(cx - 56, 104, 112, 6, bar);
            using (var piv = new SKPaint { IsAntialias = true, Color = new SKColor(0x20, 0x22, 0x28) }) c.DrawCircle(cx, 110, 2.5f, piv);
            float sw = (8 + 26 * L) * MathF.Sin(T * 2.4f) * MathF.PI / 180, px = cx, py = 110, len = 104, bx = px + MathF.Sin(sw) * len, by = py + MathF.Cos(sw) * len;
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
                float ang = Phase.Of($"arm{ring}/{cx}", T, (.4f + .25f * ring) * (1 + L)) + ring, R = 44 + ring * 6, sx = Math.Max(.06f, MathF.Abs(MathF.Cos(ang)));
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
            float y = 196; using var drop = new SKPath(); drop.MoveTo(cx, 104); drop.CubicTo(cx + 4, 110, cx + 54, 162, cx + 54, 206); drop.CubicTo(cx + 54, 240, cx + 27, 258, cx, 258); drop.CubicTo(cx - 27, 258, cx - 54, 240, cx - 54, 206); drop.CubicTo(cx - 54, 162, cx - 4, 110, cx, 104); drop.Close();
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

    /// <summary>One side (CPU or GPU) of a draft design. index = position in Heroes.</summary>
    public static void Draw(SKCanvas c, int index, Lux.Side[] sd, int k, float T)
    {
        int id = FilmId[index]; var s = sd[k]; float cx = 101.5f + 177 * k;
        float L = s.HasLoad ? Math.Clamp(s.Load / 100f, 0, 1) : Clamp01((s.TempF - 20) / 80), tc = s.HasTemp ? s.TempF : 20 + 80 * L; var col = s.Tc;
        double ct = sd[0].TempF, gt = sd.Length > 1 ? sd[1].TempF : ct, cl = sd[0].HasLoad ? sd[0].Load / 100.0 : L, gl = sd.Length > 1 && sd[1].HasLoad ? sd[1].Load / 100.0 : cl;
        var r = new SKRect(cx - 62, 98, cx + 62, 290);
        Blob(c, cx, 230, 120, col, .22f);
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
                NumD(c, Math.Round(tc).ToString(), cx, 168, 44);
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
                    for (int sw = 0; sw < 5; sw++) { using var vp = new SKPath(); float ph = Phase.Of($"swirl/{cx}", T, 1 + 3 * L) + sw * 1.25f; vp.AddArc(new SKRect(res.MidX - 30, lvl + 20 + sw * 22, res.MidX + 30, lvl + 34 + sw * 22), ph * 60 % 360, 220); using var vpp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(255, 255, 255, 80) }; c.DrawPath(vp, vpp); }
                    for (int b = 0; b < 7; b++) { float bp = (Phase.Of($"bub1/{cx}", T, .3f + L) + b * .14f) % 1; using var bb = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 170) }; c.DrawCircle(res.Left + 14 + (b * 23) % 64, res.Bottom - 10 - bp * (res.Height - 40), 1.5f + b % 3, bb); }
                }, col);
                Chrome(c, new SKRect(res.Left - 5, res.Top - 12, res.Right + 5, res.Top + 2), 4); Chrome(c, new SKRect(res.Left - 5, res.Bottom - 2, res.Right + 5, res.Bottom + 12), 4);
                NumD(c, Math.Round(tc).ToString(), cx, 214, 38);
                if (k == 1)
                {
                    // tubes from both reservoirs into a chrome pump in the middle, coolant flowing through
                    float px = 190, py = 200; var cc = TempCol((float)((ct + gt) / 2)); float flowL = (float)((cl + gl) / 2);
                    using var tb = new SKPath(); tb.MoveTo(146, 134); tb.CubicTo(168, 134, px - 14, 146, px - 14, py - 30); tb.MoveTo(234, 134); tb.CubicTo(212, 134, px + 14, 146, px + 14, py - 30);
                    tb.MoveTo(px - 14, py + 30); tb.CubicTo(150, 300, 100, 300, 100, 286); tb.MoveTo(px + 14, py + 30); tb.CubicTo(230, 300, 280, 300, 280, 286);
                    using (var tg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 11, StrokeCap = SKStrokeCap.Round, Color = new SKColor(255, 255, 255, 46) }) c.DrawPath(tb, tg);
                    using (var tf = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, StrokeCap = SKStrokeCap.Round, Color = cc.WithAlpha(230), PathEffect = SKPathEffect.CreateDash(new[] { 10f, 7f }, -Phase.Of("tube", T, 30 + 120 * flowL)) }) c.DrawPath(tb, tf);
                    using (var th = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(255, 255, 255, 120) }) c.DrawPath(tb, th);
                    Chrome(c, new SKRect(px - 26, py - 36, px + 26, py + 36), 12);
                    using (var win = new SKPaint { IsAntialias = true, Color = new SKColor(8, 8, 12) }) c.DrawCircle(px, py, 18, win);
                    Blob(c, px, py, 18, cc, .7f);
                    c.Save(); c.RotateDegrees(Phase.Of("pump", T, 300 + 1400 * flowL), px, py);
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
                        for (int i = 0; i < 5; i++) { float ph = Phase.Of($"plasma{i}/{cx}", T, (.5f + .2f * i) * (.6f + L)); c.DrawCircle(r.MidX + 32 * MathF.Sin(ph + i * 2.1f), r.Bottom - 60 - 60 * L - 50 * (.5f + .5f * MathF.Sin(ph * 1.3f + i)), 12 + 4 * (i % 3), bp); }
                    }
                    c.Restore();
                    using (var chrome = new SKPaint { BlendMode = SKBlendMode.SrcIn, Shader = SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top + 14 * MathF.Sin(T * .7f)), new SKPoint(r.Left + 44, r.Top + 70 + 14 * MathF.Sin(T * .7f)), new[] { new SKColor(0xFF, 0xFF, 0xFF), new SKColor(0xC8, 0xD0, 0xDC), new SKColor(0x30, 0x34, 0x3E), new SKColor(0x08, 0x09, 0x0C), new SKColor(0x9A, 0xA4, 0xB4), new SKColor(0xFF, 0xFF, 0xFF) }, new[] { 0, .18f, .42f, .55f, .8f, 1 }, SKShaderTileMode.Mirror) }) c.DrawRect(r, chrome);
                    using (var spec = new SKPaint { BlendMode = SKBlendMode.SrcATop, Shader = SKShader.CreateRadialGradient(new SKPoint(r.Left + r.Width * .3f, r.Top + r.Height * .35f), r.Width * .5f, new[] { new SKColor(255, 255, 255, 90), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r, spec);
                    using (var tint = new SKPaint { BlendMode = SKBlendMode.SrcATop, Shader = SKShader.CreateLinearGradient(new SKPoint(0, r.Top), new SKPoint(0, r.Bottom), new[] { col.WithAlpha(8), col.WithAlpha(40) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r, tint);
                    c.Restore();
                }, new SKColor(220, 228, 240));
                NumD(c, Math.Round(tc).ToString(), cx, 168, 44);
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
                NumD(c, Math.Round(tc).ToString(), cx, 120, 30);
                break;
            }
            case 4:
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
                    using (var core = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2 + 4 * flow, StrokeCap = SKStrokeCap.Round, Color = Palette.Mix(col, SKColors.White, .4).WithAlpha(230), PathEffect = SKPathEffect.CreateDash(new[] { 9f, 5f }, -Phase.Of($"cfall/{cx}", T, 40 + 90 * flow)) }) c.DrawPath(fall, core);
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
                        float ang = Phase.Of($"gyro{ring}/{cx}", T, (.8f + .5f * ring) * (1 + L)) + ring * 1.1f, rx = 38 - ring * 8, sx2 = MathF.Abs(MathF.Cos(ang));
                        c.Save(); c.RotateDegrees(ring * 60, cx, gy);
                        using (var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - rx, 0), new SKPoint(cx + rx, 0), new[] { new SKColor(0xFF, 0xE9, 0xA8), new SKColor(0x9A, 0x6A, 0x1E), new SKColor(0xE8, 0xC2, 0x6A) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(cx - rx * Math.Max(.08f, sx2), gy - rx, cx + rx * Math.Max(.08f, sx2), gy + rx), rp);
                        c.Restore();
                    }
                    using (var core = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 4, gy - 4), 14, new[] { SKColors.White, new SKColor(0x8A, 0x92, 0xA0), new SKColor(0x22, 0x26, 0x2E) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, gy, 10, core);
                    for (int b = 0; b < 8; b++) { float bp = (Phase.Of($"bub2/{cx}", T, .3f + L * .6f) + b * .125f) % 1; using var bb = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColors.White.WithAlpha(150) }; float by = tank.Bottom - 8 - bp * (tank.Bottom - lvl - 10); if (by > lvl) c.DrawCircle(tank.Left + 12 + (b * 29) % 88, by, 1.5f + b % 3, bb); }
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
                    float ang = Phase.Of($"lorb/{cx}", T, 1.2f + L * 2) + q * MathF.PI * 2 / 26, x = cx + MathF.Cos(ang) * 38, y = cy + MathF.Sin(ang) * 11; bool front = MathF.Sin(ang) > 0;
                    if (front) continue; using var dp = new SKPaint { IsAntialias = true, Color = col.WithAlpha(150) }; c.DrawCircle(x, y, 3, dp);
                }
                using (var core = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 7, cy - 8), 26, new[] { SKColors.White, new SKColor(0xA8, 0xB0, 0xBE), new SKColor(0x2A, 0x2E, 0x36), new SKColor(0x0E, 0x10, 0x14) }, new[] { 0, .25f, .7f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, cy, 20, core);
                for (int q = 0; q < 26; q++)
                {
                    float ang = Phase.Of($"lorb/{cx}", T, 1.2f + L * 2) + q * MathF.PI * 2 / 26, x = cx + MathF.Cos(ang) * 38, y = cy + MathF.Sin(ang) * 11; if (MathF.Sin(ang) <= 0) continue;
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
                        for (int x = 0; x <= 112; x += 4) { float xx = tank.Left + x, yy = baseY + 12 * MathF.Sin(x * .05f + Phase.Of($"aur{rb}/{cx}", T, (.8f + .3f * rb) * (1 + L)) + rb * 2); if (x == 0) rp.MoveTo(xx, yy); else rp.LineTo(xx, yy); }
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
            case 50: case 51: case 52: case 53: case 54: case 55:
                Studio(c, cx, col, () => GaugeObj(c, id, cx, T, L, tc, col));
                break;
            case 57:
                Medal(c, cx, T, L, tc, k);
                break;
        }
        if (id is 0 or 2) OrbitExtras.FloorRing(c, cx, 290, 62, k == 1, T, 1, "liquid");
        if (id == 32) OrbitExtras.FloorRing(c, cx, 258, 52, k == 1, T, 1, "liquid");
        if (id == 4) NumD(c, s.Main.TrimEnd('C', '°'), cx, 150, 30);
        if (id >= 20) { using var vp = new SKPaint { IsAntialias = true, Typeface = Fonts.NumberBold, TextSize = 24, TextAlign = SKTextAlign.Center, Color = SKColors.White }; c.DrawText(s.Main, cx, 298, vp); }
    }
// ---- real instruments (ids 50–55): manometer, nixie, thermometer, pilot watch, tape reels, compass
    static void BrassRing(SKCanvas c, float x, float y, float R, float w, bool steel = false)
    {
    var cols = steel ? new[] { new SKColor(0xF4, 0xF6, 0xFA), new SKColor(0x6A, 0x70, 0x7C), new SKColor(0xD8, 0xDC, 0xE4), new SKColor(0x3A, 0x3E, 0x46), new SKColor(0xF4, 0xF6, 0xFA) }
                     : new[] { new SKColor(0xFF, 0xE6, 0xA0), new SKColor(0x8A, 0x5E, 0x1A), new SKColor(0xE8, 0xC0, 0x66), new SKColor(0x5A, 0x3C, 0x10), new SKColor(0xFF, 0xE6, 0xA0) };
    using (var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w + 4, Color = SKColors.Black.WithAlpha(150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }) c.DrawCircle(x, y + 4, R - w / 2 + 2, sh);
    using (var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, Shader = SKShader.CreateSweepGradient(new SKPoint(x, y), cols, null, SKMatrix.CreateRotationDegrees(-60, x, y)) }) c.DrawCircle(x, y, R - w / 2, p);
    using (var e = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = SKColors.Black.WithAlpha(120) }) { c.DrawCircle(x, y, R, e); c.DrawCircle(x, y, R - w, e); }
    }
    static void GlassGlare(SKCanvas c, float x, float y, float R)
    {
    c.Save(); using (var cp = new SKPath()) { cp.AddCircle(x, y, R); c.ClipPath(cp, antialias: true); }
    using (var g = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(x - R, y - R), new SKPoint(x + R * .2f, y + R * .2f), new[] { new SKColor(255, 255, 255, 70), new SKColor(255, 255, 255, 12), new SKColor(255, 255, 255, 0) }, new[] { 0, .5f, 1 }, SKShaderTileMode.Clamp) })
    { using var gp = new SKPath(); gp.AddOval(new SKRect(x - R * 1.3f, y - R * 1.4f, x + R * .6f, y + R * .1f)); c.DrawPath(gp, g); }
    using (var v = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), R, new[] { new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 90) }, new[] { 0, .8f, 1 }, SKShaderTileMode.Clamp) }) c.DrawCircle(x, y, R, v);
    c.Restore();
    }
    static void Needle(SKCanvas c, float x, float y, float deg, float len, float tail, float w, SKColor col)
    {
    float a = deg * MathF.PI / 180, ca = MathF.Cos(a), sa = MathF.Sin(a);
    using var p = new SKPath(); p.MoveTo(x + ca * len, y + sa * len); p.LineTo(x - sa * w, y + ca * w); p.LineTo(x - ca * tail, y - sa * tail); p.LineTo(x + sa * w, y - ca * w); p.Close();
    using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2) }) { c.Save(); c.Translate(2, 3); c.DrawPath(p, sh); c.Restore(); }
    using (var np = new SKPaint { IsAntialias = true, Color = col }) c.DrawPath(p, np);
    }
    static void Ticks(SKCanvas c, float x, float y, float R, float a0, float span, int n, int major, SKColor col, float lw = 1)
    {
    using var tp = new SKPaint { IsAntialias = true, StrokeWidth = lw, Color = col, StrokeCap = SKStrokeCap.Butt };
    for (int q = 0; q <= n; q++) { float a = (a0 + span * q / n) * MathF.PI / 180; float l = q % major == 0 ? 7 : 3.5f; tp.StrokeWidth = q % major == 0 ? lw * 1.6f : lw; c.DrawLine(x + MathF.Cos(a) * (R - l), y + MathF.Sin(a) * (R - l), x + MathF.Cos(a) * R, y + MathF.Sin(a) * R, tp); }
    }
    static void Label(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface? tf = null)
    { using var p = new SKPaint { IsAntialias = true, Typeface = tf ?? Fonts.LabelSemi, TextSize = size, Color = col, TextAlign = SKTextAlign.Center }; c.DrawText(s, x, y, p); }
    static void GaugeObj(SKCanvas c0, int id, float cx, float T, float L, float tc, SKColor col)
    {
    var c = RealCanvas ?? c0; float tf = Math.Clamp((tc - 20) / 80, 0, 1);
    // a few instruments read better a little larger (they had empty space around them)
    float gsc = id switch { 52 => 1.08f, 54 => 1.12f, 51 => 1.14f, _ => 1f }, gcy = id == 52 ? 225 : 182;
    c.Save(); if (gsc != 1) { c.Translate(cx, gcy); c.Scale(gsc); c.Translate(-cx, -gcy); }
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
                    using (var glow = new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = 46, TextAlign = SKTextAlign.Center, Color = new SKColor(0xFF, 0x7A, 0x1A, (byte)(235 * flick)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 7) }) c.DrawText(v[d].ToString(), tx, top + 74, glow);
                    using (var lit = new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = 46, TextAlign = SKTextAlign.Center, Style = SKPaintStyle.Stroke, StrokeWidth = 2.4f, Color = new SKColor(0xFF, 0xD0, 0x90, (byte)(255 * flick)) }) c.DrawText(v[d].ToString(), tx, top + 74, lit);
                    using (var core = new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = 46, TextAlign = SKTextAlign.Center, Style = SKPaintStyle.Stroke, StrokeWidth = .9f, Color = new SKColor(0xFF, 0xF4, 0xE0, (byte)(230 * flick)) }) c.DrawText(v[d].ToString(), tx, top + 74, core);
                    using (var refl = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0x8A, 0x30, (byte)(90 * flick)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawOval(new SKRect(tx - 12, 236, tx + 12, 244), refl);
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
            Ticks(c, cx, y, R - 9, -90, 360, 60, 5, new SKColor(0xFF, 0xFF, 0xF6), 1.2f);
            for (int q = 1; q <= 12; q++) { if (q == 12) continue; float a = (q * 30 - 90) * MathF.PI / 180; if (q % 3 == 0) Label(c, (q * 10 > 100 ? "" : (q * 10 / 3 * 3 == q * 10 ? "" : "")) + (q / 3 * 25).ToString(), cx + MathF.Cos(a) * (R - 25), y + MathF.Sin(a) * (R - 25) + 6, 16, SKColors.White, Fonts.Exo); }
            using (var tri = new SKPaint { IsAntialias = true, Color = new SKColor(0xF0, 0xEC, 0xE0) }) { using var tp = new SKPath(); tp.MoveTo(cx, y - R + 20); tp.LineTo(cx - 6, y - R + 9); tp.LineTo(cx + 6, y - R + 9); tp.Close(); c.DrawPath(tp, tri); }
            Label(c, "NemeSIS", cx, y - 22, 8.5f, new SKColor(0xF0, 0xEC, 0xE0), Fonts.Label); Label(c, "TEMP · LOAD", cx, y + 30, 7, new SKColor(0xD0, 0xCC, 0xC0), Fonts.Label);
            // small seconds subdial at 6 o'clock runs, load hand = short hand, temp = long hand (0–100 around the dial)
            float sx = cx, sy = y + 40; using (var sd = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f, Color = new SKColor(0x90, 0x8C, 0x80) }) c.DrawCircle(sx, sy, 10, sd);
            Needle(c, sx, sy, T * 36 - 90, 9, 2, 1, new SKColor(0xE0, 0x9A, 0x30));
            // lume hands: a soft green-white glow under bright hands, so they read at a glance
            var lume = new SKColor(0xF4, 0xFF, 0xE8); var glow = new SKColor(0x9A, 0xFF, 0xB0);
            float aL = -90 + 360 * L * .999f, aT = -90 + 360 * Math.Clamp(tc / 100f, 0, 1);
            foreach (var (ang, len, w) in new[] { (aL, R * .48f, 5.5f), (aT, R * .76f, 4f) })
            { float ar = ang * MathF.PI / 180; using var gp = new SKPaint { IsAntialias = true, StrokeWidth = w + 3, StrokeCap = SKStrokeCap.Round, Color = glow.WithAlpha(110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3.5f) }; c.DrawLine(cx, y, cx + MathF.Cos(ar) * len, y + MathF.Sin(ar) * len, gp); }
            Needle(c, cx, y, aL, R * .48f, 8, 5.5f, lume);
            Needle(c, cx, y, aT, R * .76f, 10, 4f, lume);
            using (var hub = new SKPaint { IsAntialias = true, Color = new SKColor(0x30, 0x32, 0x36) }) c.DrawCircle(cx, y, 4, hub);
            GlassGlare(c, cx, y, R - 6); BrassRing(c, cx, y, R, 7, true);
            break;
        }
        case 54: // tape reels: two reels turn faster with the load, a VU needle under them
        {
            var deck = new SKRect(cx - 66, 100, cx + 66, 260);
            using (var sh = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawRoundRect(new SKRect(deck.Left + 2, deck.Top + 5, deck.Right + 2, deck.Bottom + 4), 8, 8, sh);
            using (var al = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, deck.Top), new SKPoint(0, deck.Bottom), new[] { new SKColor(0x3A, 0x3D, 0x44), new SKColor(0x22, 0x24, 0x2A), new SKColor(0x14, 0x15, 0x19) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(deck, 8, 8, al);
            using (var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(255, 255, 255, 60) }) c.DrawRoundRect(deck, 8, 8, edge);
            using (var brush = new SKPaint { IsAntialias = true, StrokeWidth = .5f, Color = new SKColor(255, 255, 255, 14) }) for (int q = 0; q < 58; q++) c.DrawLine(deck.Left + 2, deck.Top + 2 + q * 2.75f, deck.Right - 2, deck.Top + 2 + q * 2.75f, brush);
            float ry = 146, rR = 28; float ang = Phase.Of($"reel/{cx}", T, 40 + 400 * L);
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
            Label(c, "VU  °C", vx, vu.Bottom - 6, 9, ink);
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
        c.Restore();
    }
// ---- a landscape with a waterfall across the whole panel (id 56)
    static void WaterfallLand(SKCanvas c, float T, double ct, double gt, double cl, double gl, Lux.Side[] sd)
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
    // layered rock: ledges across the wall (lit edge on top, shadow under it) and angular blocks, not round balls
    for (int band = 0; band < 6; band++)
    {
        float by0 = lip + 6 + band * (lake - lip - 6) / 6f;
        for (int side = 0; side < 2; side++)
        {
            float x0 = side == 0 ? r.Left : wx + ww / 2 + 6, x1 = side == 0 ? wx - ww / 2 - 6 : r.Right;
            using var ledge = new SKPath(); ledge.MoveTo(x0, by0);
            for (float x = x0; x <= x1; x += 7) ledge.LineTo(x, by0 + 3 * (Hash01((int)x * 3 + band * 31) - .5f) + 1.5f * MathF.Sin(x * .09f + band));
            using (var lit = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(0xC8, 0x98, 0x78, 70) }) c.DrawPath(ledge, lit);
            c.Save(); c.Translate(0, 2.2f); using (var dark = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, Color = new SKColor(0, 0, 0, 110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.2f) }) c.DrawPath(ledge, dark); c.Restore();
        }
    }
    for (int q = 0; q < 46; q++)
    {
        bool left = q % 2 == 0; float bx = left ? r.Left + Hash01(q * 5) * (wx - ww / 2 - r.Left - 4) : wx + ww / 2 + 4 + Hash01(q * 5) * (r.Right - wx - ww / 2 - 4), by = lip + 4 + Hash01(q * 9) * (lake - lip - 6), br = 4 + 8 * Hash01(q * 13);
        if (MathF.Abs(bx - wx) < ww / 2 + br) continue;
        var bc = Palette.Mix(new SKColor(0x56, 0x4C, 0x44), new SKColor(0x1C, 0x1A, 0x18), Hash01(q * 17) * .6 + (by - lip) / (lake - lip) * .35);
        using var blk = new SKPath(); int nv = 5 + (int)(Hash01(q * 7) * 3); float rot = Hash01(q * 11) * 6.28f;
        for (int v = 0; v < nv; v++) { float ang = rot + v * 6.283f / nv, rr = br * (.7f + .5f * Hash01(q * 19 + v)); var pt = new SKPoint(bx + MathF.Cos(ang) * rr * 1.25f, by + MathF.Sin(ang) * rr * .75f); if (v == 0) blk.MoveTo(pt); else blk.LineTo(pt); }
        blk.Close();
        using (var fp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(bx - br, by - br), new SKPoint(bx + br, by + br), new[] { Palette.Mix(bc, new SKColor(0xE0, 0xA8, 0x80), .3), bc, Palette.Mix(bc, SKColors.Black, .55) }, new[] { 0, .45f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(blk, fp);
        using (var ed = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f, Color = new SKColor(0, 0, 0, 120) }) c.DrawPath(blk, ed);
    }
    // moss and spray-wet rock near the fall
    using (var wet = new SKPaint { IsAntialias = true, Color = new SKColor(0x2E, 0x4A, 0x36, 90), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) { c.DrawOval(new SKRect(wx - ww / 2 - 26, lip + 20, wx - ww / 2 + 4, lake), wet); c.DrawOval(new SKRect(wx + ww / 2 - 4, lip + 20, wx + ww / 2 + 26, lake), wet); }
    using (var lit = new SKPaint { IsAntialias = true, StrokeWidth = 1.5f, Color = new SKColor(0xE8, 0xA0, 0x70, 90) }) { c.DrawLine(r.Left, lip - 8, wx - ww / 2 - 2, lip, lit); c.DrawLine(wx + ww / 2 + 2, lip, r.Right, lip - 12, lit); }
    // pine silhouettes on top of the cliffs
    using (var pine = new SKPaint { IsAntialias = true, Color = new SKColor(0x10, 0x14, 0x14) })
        for (int q = 0; q < 16; q++) { float x = q < 8 ? r.Left + 6 + q * 15 : wx + ww / 2 + 14 + (q - 8) * 18, by = lip - 6 - (q < 8 ? 6 - q * .8f : 10 - (q - 8)), h = 14 + 10 * Hash01(q * 3); float sway = .8f * MathF.Sin(T * 1.2f + q); using var tp = new SKPath(); tp.MoveTo(x + sway, by - h); tp.LineTo(x - h * .28f, by); tp.LineTo(x + h * .28f, by); tp.Close(); c.DrawPath(tp, pine); }
    // the fall, drawn like the Waterfall design: a curtain that widens a little towards the bottom, the river bending
    // over a bright lip, long and short streaks falling at one steady pace (the load sets the width, never the pace)
    {
        var tcol = TempCol((float)ct); var wcB = Palette.Mix(new SKColor(0x8C, 0xD8, 0xF0), tcol, .22);
        SKColor A2(SKColor x, double a) => x.WithAlpha((byte)(255 * a));
        float top = lip, bottom = lake + 2, w = ww, wb = w * 1.12f;
        using (var river = new SKPath())
        {
            river.MoveTo(wx - w / 2 - 6, lip - 10); river.LineTo(wx + w / 2 + 6, lip - 10);
            river.QuadTo(wx + w / 2 + 3, lip + 2, wx + w / 2, lip + 4); river.LineTo(wx - w / 2, lip + 4); river.QuadTo(wx - w / 2 - 3, lip + 2, wx - w / 2 - 6, lip - 10); river.Close();
            using var rv = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lip - 10), new SKPoint(0, lip + 4), new[] { A2(Palette.Mix(wcB, SKColors.Black, .45), .9), A2(wcB, .9), Palette.Mix(wcB, SKColors.White, .7) }, new[] { 0, .6f, 1 }, SKShaderTileMode.Clamp) };
            c.DrawPath(river, rv);
        }
        using (var lipL = new SKPaint { IsAntialias = true, StrokeWidth = 1.6f, Color = new SKColor(245, 252, 255, 200) }) c.DrawLine(wx - w / 2 - 2, lip + 1, wx + w / 2 + 2, lip + 1, lipL);
        using var curtain = new SKPath();
        curtain.MoveTo(wx - w / 2, top); curtain.CubicTo(wx - w / 2 - 2, top + 20, wx - wb / 2, bottom - 26, wx - wb / 2, bottom);
        curtain.LineTo(wx + wb / 2, bottom); curtain.CubicTo(wx + wb / 2, bottom - 26, wx + w / 2 + 2, top + 20, wx + w / 2, top); curtain.Close();
        var dk = Palette.Mix(wcB, SKColors.Black, .2); var lt = Palette.Mix(wcB, SKColors.White, .45);
        using (var cp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(wx - wb / 2, 0), new SKPoint(wx + wb / 2, 0), new[] { A2(dk, .55), A2(wcB, .8), A2(lt, .92), A2(wcB, .8), A2(dk, .55) }, new[] { 0, .25f, .5f, .75f, 1 }, SKShaderTileMode.Clamp) }) c.DrawPath(curtain, cp);
        c.Save(); c.ClipPath(curtain, antialias: true);
        using (var sp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round })
            for (int i = 0; i < 60; i++)
            {
                float fx = Hash01(i * 3 + 1), len = 7 + 18 * Hash01(i + 7), sp0 = 62 + 28 * Hash01(i + 11), y = top - len + ((T * sp0 + Hash01(i + 5) * 200) % (bottom - top + len));
                float kk = (y - top) / (bottom - top), half = (w + (wb - w) * kk) / 2, x = wx - half + fx * half * 2;
                sp.StrokeWidth = .5f + 1.1f * Hash01(i + 13); sp.Color = new SKColor(255, 255, 255, (byte)(60 + 120 * (1 - MathF.Abs(fx - .5f) * 1.6f)));
                c.DrawLine(x, y, x + .4f, y + len, sp);
            }
        c.Restore();
        using (var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.8f, Color = new SKColor(240, 250, 255, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.1f) }) c.DrawPath(curtain, edge);
    }
    // lake with the sky mirrored, ripples running out from the foot of the fall
    using (var lk = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, lake), new SKPoint(0, r.Bottom), new[] { new SKColor(0x6A, 0x70, 0x8A), new SKColor(0x2A, 0x30, 0x44), new SKColor(0x12, 0x16, 0x22) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(r.Left, lake, r.Width, r.Bottom - lake, lk);
    using (var refl = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xF2, 0xD8, 60), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2) }) for (int q = 0; q < 5; q++) c.DrawRect(296 - 6 + 3 * MathF.Sin(T * 2 + q), lake + 6 + q * 6, 12 - q * 1.5f, 1.4f, refl);
    for (int q = 0; q < 5; q++) { float ph = (T * .45f + q / 5f) % 1; using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColors.White.WithAlpha((byte)(140 * (1 - ph))) }; c.DrawOval(new SKRect(wx - 16 - 120 * ph, lake + 2 + 4 * ph, wx + 16 + 120 * ph, lake + 8 + 22 * ph), rp); }
    for (int q = 0; q < 9; q++) { using var fo = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }; float fx = wx - ww / 2 - 4 + q * (ww + 8) / 8f; c.DrawCircle(fx, lake + 1 + 2 * MathF.Sin(T * 5 + q), 4 + 2 * MathF.Sin(T * 3 + q * 2), fo); }
    // mist and spray at the foot, thicker with the GPU load
    for (int q = 0; q < 14; q++) { float ph = (T * .25f + q / 14f) % 1; using var mp = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)((40 + 60 * G) * (1 - ph))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 9) }; c.DrawCircle(wx + (Hash01(q * 3) - .5f) * (50 + 60 * ph), lake - 4 - 40 * ph, 10 + 14 * ph, mp); }
    for (int q = 0; q < 22; q++) { float ph = (T * 1.3f + Hash01(q * 7)) % 1, vx = (Hash01(q * 5) - .5f) * 70, x = wx + vx * ph, y = lake - 2 - 40 * ph + 60 * ph * ph; using var dp = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(200 * (1 - ph))) }; c.DrawCircle(x, y, 1 + Hash01(q) , dp); }
    // a soft rainbow in the spray when the GPU works hard
    if (G > .5f) { var rb = new[] { new SKColor(255, 80, 80, 0), new SKColor(255, 80, 80), new SKColor(255, 220, 80), new SKColor(80, 220, 120), new SKColor(80, 140, 255), new SKColor(160, 90, 255), new SKColor(160, 90, 255, 0) }; using var ap = new SKPath(); ap.AddArc(new SKRect(wx - 60, lake - 70, wx + 60, lake + 50), 200, 140); using var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 7, Shader = SKShader.CreateLinearGradient(new SKPoint(0, lake - 70), new SKPoint(0, lake - 50), rb, null, SKShaderTileMode.Clamp), Color = SKColors.White.WithAlpha((byte)(110 * (G - .5f) * 2)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }; rp.Shader = SKShader.CreateSweepGradient(new SKPoint(wx, lake - 10), new[] { new SKColor(255, 90, 90, (byte)(90 * (G - .5f) * 2)), new SKColor(255, 220, 90, (byte)(90 * (G - .5f) * 2)), new SKColor(90, 220, 140, (byte)(90 * (G - .5f) * 2)), new SKColor(90, 150, 255, (byte)(90 * (G - .5f) * 2)) }, null); c.DrawPath(ap, rp); }
    c.Restore();
    using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 30) }) c.DrawRoundRect(r, 10, 10, fr);
    // values under the scene, like the real Waterfall design
    var items = new List<(string V, string Lb, SKColor Col)>();
    foreach (var sd1 in sd) items.Add((sd1.Main, sd1.Label, sd1.Accent));
    foreach (var sd1 in sd) if (sd1.HasLoad) items.Add(($"{sd1.Load} %", sd1.Label + " LOAD", new SKColor(0xA0, 0xA8, 0xB4)));
    int ni = Math.Min(items.Count, 6); float step = (r.Width - 20) / ni;
    for (int q = 0; q < ni; q++) { float x = r.Left + 10 + step * (q + .5f); using var vp = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = ni > 4 ? 16 : 19, TextAlign = SKTextAlign.Center, Color = SKColors.White }; c.DrawText(items[q].V, x, 302, vp); using var lp = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 8.5f, TextAlign = SKTextAlign.Center, Color = items[q].Col }; c.DrawText(items[q].Lb, x, 315, lp); }
    }
// ---- a gold medal on a ribbon that turns slowly, the value embossed (id 57)
    static void Medal(SKCanvas c, float cx, float T, float L, float tc, int k)
    {
    float y = 186, R = 54, turn = MathF.Cos(T * .9f + k * 1.7f), sx = .78f + .22f * MathF.Abs(turn);
    // ribbon: two crossed bands from the top
    var rc1 = k == 0 ? new SKColor(0xB0, 0x1C, 0x20) : new SKColor(0x1C, 0x3C, 0x9A);
    for (int s = 0; s < 2; s++)
    {
        using var rp = new SKPath(); float d = s == 0 ? -1 : 1; rp.MoveTo(cx + d * 30, 104); rp.LineTo(cx + d * 30 + 26 * d * -1 + d * 26, 104); rp.LineTo(cx + d * 8, y - R + 8); rp.LineTo(cx - d * 14, y - R + 4); rp.Close();
        using var rpp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 30, 0), new SKPoint(cx + 30, 0), new[] { Palette.Mix(rc1, SKColors.Black, .4), rc1, Palette.Mix(rc1, SKColors.White, .25), rc1, Palette.Mix(rc1, SKColors.Black, .4) }, null, SKShaderTileMode.Clamp) }; c.DrawPath(rp, rpp);
        using var st = new SKPaint { IsAntialias = true, StrokeWidth = 2.5f, Color = new SKColor(0xF0, 0xE8, 0xD8, 200) }; c.DrawLine(cx + d * 30 + d * 0, 104, cx + d * -3, y - R + 6, st);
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
    // a dark enamel centre so the value reads at a glance
    using (var en = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - 6, y - 8), R - 18, new[] { new SKColor(0x22, 0x26, 0x34), new SKColor(0x0A, 0x0C, 0x12) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, y, R - 20, en);
    using (var er = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Color = new SKColor(0xFF, 0xE6, 0xA0, 200) }) c.DrawCircle(cx, y, R - 20, er);
    // embossed value: dark lower edge, bright upper edge, gold face
    string v = Math.Round(tc).ToString();
    using (var lo = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 34, TextAlign = SKTextAlign.Center, Color = new SKColor(0x5A, 0x3C, 0x10, 200) }) c.DrawText(v + "°", cx + 1.2f, y + 12 + 1.4f, lo);
    using (var hi = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 34, TextAlign = SKTextAlign.Center, Color = new SKColor(0xFF, 0xF4, 0xC8, 220) }) c.DrawText(v + "°", cx - .8f, y + 12 - .8f, hi);
    using (var fc = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 34, TextAlign = SKTextAlign.Center, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - 14), new SKPoint(0, y + 12), new[] { new SKColor(0xF8, 0xD8, 0x86), new SKColor(0xB0, 0x7E, 0x28) }, null, SKShaderTileMode.Clamp) }) c.DrawText(v + "°", cx, y + 12, fc);
    using (var lbp = new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 8, TextAlign = SKTextAlign.Center, Color = new SKColor(0xF0, 0xD8, 0x9A) }) { c.DrawText(k == 0 ? "CPU" : "GPU", cx, y - 20, lbp); c.DrawText($"LOAD {Math.Round(L * 100)} %", cx, y + 28, lbp); }
    // a light glint that crosses the face as it turns
    c.Save(); using (var cp = new SKPath()) { cp.AddCircle(cx, y, R); c.ClipPath(cp, antialias: true); }
    float gx = cx + R * 1.6f * turn; using (var gl = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(gx - 18, y - R), new SKPoint(gx + 18, y + R), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 240, 110), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawRect(cx - R, y - R, R * 2, R * 2, gl);
    c.Restore();
    c.Restore();
    }
}
