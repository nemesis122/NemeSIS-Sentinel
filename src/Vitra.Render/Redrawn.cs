using SkiaSharp;
using static Vitra.Render.FrameKeep;

namespace Vitra.Render;

/// <summary>Real-3D heroes drawn live instead of from a baked picture: VU Meter (dark, warm-lit meters with a bright
/// needle), Horizontal Tank (large lying glass tanks on chrome saddles) and Nested Cylinders (clear outer glass, a glowing
/// inner cylinder). Coordinates are the baked hero's own 356 × 300 space; the values and labels come from its manifest.</summary>
internal static class Redrawn
{
    public static bool Has(string hero) => hero is "vu" or "cyhorizontal" or "cynested";

    static SKPaint F(SKColor c) => new() { IsAntialias = true, Color = c };
    static SKPaint FS(SKShader s) => new() { IsAntialias = true, Shader = s };
    static SKPaint S(SKColor c, float w) => new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, Color = c, StrokeCap = SKStrokeCap.Round };
    static SKPaint Soft(SKColor c, float blur, bool plus = false) => new() { IsAntialias = true, Color = c, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, blur), BlendMode = plus ? SKBlendMode.Plus : SKBlendMode.SrcOver };
    static SKShader V(float y0, float y1, params SKColor[] c) => SKShader.CreateLinearGradient(new SKPoint(0, y0), new SKPoint(0, y1), c, null, SKShaderTileMode.Clamp);
    static SKShader Hz(float x0, float x1, params SKColor[] c) => SKShader.CreateLinearGradient(new SKPoint(x0, 0), new SKPoint(x1, 0), c, null, SKShaderTileMode.Clamp);
    static SKColor A(SKColor c, float a) => c.WithAlpha((byte)Math.Clamp(255 * a, 0, 255));
    static SKColor Mix(SKColor a, SKColor b, float k) => new((byte)(a.Red + (b.Red - a.Red) * k), (byte)(a.Green + (b.Green - a.Green) * k), (byte)(a.Blue + (b.Blue - a.Blue) * k), (byte)(a.Alpha + (b.Alpha - a.Alpha) * k));
    static readonly SKColor White = SKColors.White, Black = SKColors.Black;
    static readonly SKColor[] Chrome = { new(0x30, 0x33, 0x3A), new(0xE8, 0xEC, 0xF2), new(0x5A, 0x60, 0x6A), new(0x16, 0x18, 0x1C), new(0xB8, 0xBE, 0xC8), new(0x3A, 0x3E, 0x46) };
    static float H(int n) { uint x = (uint)n * 2654435761u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return (x & 0xFFFFFF) / 16777216f; }

    public static void Draw(SKCanvas c, string hero, float ox, float oy, float s, double? cpuT, double? gpuT, double cpuL, double gpuL, float t, bool animate, Vitra.Core.VitraSettings? settings = null)
    {
        c.Save(); c.Translate(ox, oy); c.Scale(s);
        for (int k = 0; k < 2; k++)
        {
            double? tp = k == 0 ? cpuT : gpuT; if (tp == null && k == 1) continue;
            float temp = (float)(tp ?? 50), L = (float)Math.Clamp(k == 0 ? cpuL : gpuL, 0, 1), cx = k == 0 ? 88 : 268, fill = Math.Clamp((temp - 20) / 80f, 0, 1);
            var col = Fx.HeatColour(temp, settings, k);
            switch (hero)
            {
                case "vu": Vu(c, cx, temp, col, t, k, animate); break;
                case "cyhorizontal": Tank(c, cx, fill, L, col, t, k, animate); break;
                case "cynested": Nested(c, cx, fill, L, col, t, k, animate); break;
            }
        }
        c.Restore();
    }

    // ---------------------------------------------------------------- VU meter: black face, warm backlight, bright needle
    static void Vu(SKCanvas c, float cx, float temp, SKColor col, float t, int k, bool animate)
    {
        var box = new SKRect(cx - 80, 92, cx + 80, 214);
        c.DrawRoundRect(new SKRect(box.Left + 2, box.Top + 5, box.Right + 2, box.Bottom + 6), 8, 8, Soft(A(Black, .8f), 6));
        c.DrawRoundRect(box, 8, 8, FS(V(box.Top, box.Bottom, new SKColor(0x3A, 0x3D, 0x44), new SKColor(0x16, 0x17, 0x1B))));
        c.DrawRoundRect(box, 8, 8, S(A(White, .28f), 1));
        var face = new SKRect(box.Left + 8, box.Top + 8, box.Right - 8, box.Bottom - 8);
        c.Save(); c.ClipRoundRect(new SKRoundRect(face, 4), antialias: true);
        c.DrawRect(face, FS(SKShader.CreateRadialGradient(new SKPoint(cx, face.Bottom + 10), 150, new[] { new SKColor(0x6A, 0x3A, 0x10), new SKColor(0x2A, 0x16, 0x06), new SKColor(0x0A, 0x08, 0x06) }, new[] { 0, .45f, 1 }, SKShaderTileMode.Clamp)));
        float px = cx, py = face.Bottom + 6, R = 86;
        float Ang(float v) => -140 + Math.Clamp((v - 20) / 80f, -.02f, 1.03f) * 100;
        var amber = new SKColor(0xFF, 0xC8, 0x70); var red = new SKColor(0xFF, 0x50, 0x38);
        using (var arc = new SKPath()) { arc.AddArc(new SKRect(px - R, py - R, px + R, py + R), Ang(20), Ang(85) - Ang(20)); c.DrawPath(arc, S(A(amber, .9f), 1.4f)); }
        using (var arc = new SKPath()) { arc.AddArc(new SKRect(px - R - 1, py - R - 1, px + R + 1, py + R + 1), Ang(85), Ang(100) - Ang(85)); c.DrawPath(arc, S(red, 3.4f)); }
        SKPoint P(float r, float a) => new(px + r * MathF.Cos(a * MathF.PI / 180), py + r * MathF.Sin(a * MathF.PI / 180));
        for (int v = 20; v <= 100; v += 5) { bool mj = v % 20 == 0; c.DrawLine(P(R, Ang(v)), P(R - (mj ? 9 : 5), Ang(v)), S(v >= 85 ? red : amber, mj ? 1.6f : .9f)); }
        foreach (int v in new[] { 20, 40, 60, 80, 100 }) { var p = P(R - 19, Ang(v)); c.DrawText(v.ToString(), p.X, p.Y + 3.5f, K(new SKPaint { IsAntialias = true, Typeface = Fonts.LabelBold, TextSize = 9.5f, TextAlign = SKTextAlign.Center, Color = v >= 100 ? red : amber })); }
        c.DrawText("°C", face.Left + 14, face.Bottom - 8, K(new SKPaint { IsAntialias = true, Typeface = Fonts.LabelBold, TextSize = 10.5f, Color = A(amber, .85f) }));
        // the needle: bright, with a soft glow and a little life in it
        float na = Ang(temp + (animate ? 1.2f * MathF.Sin(t * 6 + k * 2) * MathF.Sin(t * 1.7f + k) : 0));
        c.DrawLine(P(14, na), P(R - 3, na), Soft(A(new SKColor(0xFF, 0x9A, 0x40), .8f), 3, true));
        c.DrawLine(P(14, na), P(R - 3, na), S(new SKColor(0xFF, 0xF2, 0xE0), 1.6f));
        c.DrawCircle(px, py - 4, 13, FS(SKShader.CreateRadialGradient(new SKPoint(px - 3, py - 8), 16, new[] { new SKColor(0x5A, 0x5C, 0x62), new SKColor(0x10, 0x10, 0x12) }, null, SKShaderTileMode.Clamp)));
        // glass over the face: a soft reflection across the top
        using (var g = new SKPath()) { g.MoveTo(face.Left, face.Top); g.LineTo(face.Left + 70, face.Top); g.LineTo(face.Left + 26, face.Bottom); g.LineTo(face.Left, face.Bottom); g.Close(); c.DrawPath(g, FS(Hz(face.Left, face.Left + 70, A(White, .14f), A(White, .01f)))); }
        c.DrawRect(face.Left, face.Top, face.Width, 12, FS(V(face.Top, face.Top + 12, A(Black, .45f), A(Black, 0))));
        c.Restore();
        // the overload lamp
        bool hot = temp >= 85; var lp = new SKPoint(box.Right - 14, box.Bottom - 14);
        if (hot) c.DrawCircle(lp, 7, Soft(A(red, .9f), 4, true));
        c.DrawCircle(lp, 3.4f, F(hot ? new SKColor(0xFF, 0x7A, 0x60) : new SKColor(0x4A, 0x14, 0x0C)));
    }

    // ---------------------------------------------------------------- Horizontal tank: a big lying glass tank on chrome saddles
    static void Tank(SKCanvas c, float cx, float fill, float L, SKColor col, float t, int k, bool animate)
    {
        float hw = 72, top = 140, bot = 220, ry = (bot - top) / 2, cy = (top + bot) / 2;
        OrbitExtras.FloorPlate(c, cx, 262, 74, animate ? t : 0);
        foreach (float sx in new[] { cx - 42, cx + 42 })
        {
            using var sad = new SKPath(); sad.MoveTo(sx - 12, 258); sad.LineTo(sx - 8, bot - 6); sad.LineTo(sx + 8, bot - 6); sad.LineTo(sx + 12, 258); sad.Close();
            c.DrawPath(sad, FS(Hz(sx - 12, sx + 12, Chrome)));
        }
        var body = new SKRect(cx - hw, top, cx + hw, bot);
        c.DrawCircle(cx, cy, 80, FS(SKShader.CreateRadialGradient(new SKPoint(cx, cy), 80, new[] { A(col, .16f), A(col, 0) }, null, SKShaderTileMode.Clamp)));
        using var rr = new SKPath(); rr.AddRoundRect(body, ry, ry);
        c.DrawPath(rr, F(A(White, .05f)));
        // the liquid inside: its level is the temperature, a wave on top that grows with the load
        float lvl = bot - 4 - (bot - top - 8) * (.12f + .85f * fill), amp = (animate ? 1 : 0) * (1 + 3 * L);
        c.Save(); c.ClipPath(rr, antialias: true);
        using (var lq = new SKPath())
        {
            lq.MoveTo(body.Left, bot + 2);
            for (float x = body.Left; x <= body.Right; x += 3) lq.LineTo(x, lvl + amp * MathF.Sin(x * .09f + t * 3 * (1 + L) + k) + amp * .5f * MathF.Sin(x * .2f - t * 2.2f));
            lq.LineTo(body.Right, bot + 2); lq.Close();
            c.DrawPath(lq, FS(V(lvl, bot, Mix(col, White, .25f), col, Mix(col, Black, .5f))));
        }
        for (int i = 0; i < 16; i++)
        {
            float ph = animate ? (t * (.3f + .3f * H(i + k * 31)) + H(i * 7 + k)) % 1 : H(i * 7 + k), x = body.Left + 14 + (body.Width - 28) * H(i * 3 + k * 17), y = bot - 4 - (bot - 4 - lvl) * ph;
            if (y > lvl + 2) c.DrawCircle(x, y, 1 + 1.6f * H(i + 5), S(A(White, .6f), .8f));
        }
        c.DrawRect(body.Left, top, body.Width, 14, FS(V(top, top + 16, A(White, .32f), A(White, 0))));
        c.DrawRect(body.Left, bot - 12, body.Width, 12, FS(V(bot - 12, bot, A(Black, 0), A(Black, .35f))));
        c.Restore();
        c.DrawPath(rr, S(A(White, .55f), 1.3f));
        // chrome end caps with a rim
        foreach (int side in new[] { -1, 1 })
        {
            var cap = new SKRect(side < 0 ? body.Left - 6 : body.Right - 10, top - 4, side < 0 ? body.Left + 10 : body.Right + 6, bot + 4);
            c.DrawRoundRect(cap, 6, 6, FS(V(cap.Top, cap.Bottom, Chrome)));
            c.DrawRoundRect(cap, 6, 6, S(A(White, .45f), .8f));
        }
        c.DrawLine(body.Left + 14, top + 6, body.Right - 14, top + 6, S(A(White, .7f), 1.4f));
    }

    // ---------------------------------------------------------------- Nested cylinders: clear outer glass, a glowing inner one
    static void Nested(SKCanvas c, float cx, float fill, float L, SKColor col, float t, int k, bool animate)
    {
        float ow = 34, iw = 17, top = 90, bot = 272;
        OrbitExtras.FloorRing(c, cx, bot + 6, 38, k == 1, animate ? t : 0, 1, "liquid");
        if (animate) Lux.Comet(c, cx, 190, 44, 14, k, col, false, t);
        c.DrawRect(cx - ow - 18, top, (ow + 18) * 2, bot - top, FS(Hz(cx - ow - 18, cx + ow + 18, A(col, 0), A(col, .12f), A(col, 0))));
        // inner cylinder: the liquid, glowing in the temperature colour
        var inner = new SKRect(cx - iw, top + 16, cx + iw, bot - 10);
        float lvl = inner.Bottom - inner.Height * (.1f + .88f * fill);
        c.Save(); c.ClipRect(inner);
        c.DrawRect(inner.Left, lvl, inner.Width, inner.Bottom - lvl, FS(Hz(inner.Left, inner.Right, Mix(col, Black, .35f), Mix(col, White, .3f), col, Mix(col, Black, .45f))));
        c.DrawRect(inner.Left - 6, lvl - 8, inner.Width + 12, 16, Soft(A(Mix(col, White, .5f), .7f), 5, true));
        for (int i = 0; i < 9; i++)
        {
            float ph = animate ? (t * (.35f + .3f * H(i + k * 9)) + H(i * 5 + k)) % 1 : H(i * 5 + k), x = inner.Left + 4 + (inner.Width - 8) * H(i * 3 + k * 7), y = inner.Bottom - 3 - (inner.Bottom - lvl - 3) * ph;
            if (y > lvl + 2) c.DrawCircle(x, y, 1 + 1.2f * H(i + 2), S(A(White, .6f), .7f));
        }
        c.Restore();
        c.DrawRect(inner, S(A(White, .35f), 1));
        c.DrawRect(inner.Left + 3, inner.Top + 4, 2.5f, inner.Height - 8, F(A(White, .45f)));
        // outer glass: clear, a bright edge left, a soft one right
        var outer = new SKRect(cx - ow, top, cx + ow, bot);
        c.DrawRect(outer, F(A(White, .04f)));
        c.DrawRect(outer.Left + 4, outer.Top + 6, 4, outer.Height - 12, FS(Hz(outer.Left + 4, outer.Left + 8, A(White, .1f), A(White, .55f), A(White, .1f))));
        c.DrawRect(outer.Right - 9, outer.Top + 6, 3, outer.Height - 12, F(A(White, .18f)));
        c.DrawRect(outer, S(A(White, .5f), 1.2f));
        // chrome caps
        c.DrawRoundRect(new SKRect(outer.Left - 4, top - 8, outer.Right + 4, top + 2), 3, 3, FS(Hz(outer.Left - 4, outer.Right + 4, Chrome)));
        c.DrawRoundRect(new SKRect(outer.Left - 4, bot - 2, outer.Right + 4, bot + 8), 3, 3, FS(Hz(outer.Left - 4, outer.Right + 4, Chrome)));
        if (animate) Lux.Comet(c, cx, 190, 44, 14, k, col, true, t);
    }
}
