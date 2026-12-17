#nullable disable
using SkiaSharp;
using static Vitra.Render.FrameKeep;
namespace Vitra.Render;

// Luxury 3D with liquid: glass held by chrome, brass, crystal and steel. Level and colour follow the temperature.
internal static partial class Lux
{
    /// <summary>The luxury designs with liquid. Their lower part is the glass one, like the other liquid designs.</summary>
    public static bool IsLiquid(string hero) => hero is "x-orb" or "x-gyroliquid" or "x-decanter" or "x-reactor" || Drafts.Is(hero);
    static float Lvl(Side s) => .16f + .72f * (s.HasTemp ? Math.Clamp((s.TempF - 20) / 80f, 0, 1) : Math.Clamp(s.TempF / 100f, 0, 1));
    /// <summary>Liquid inside a shape: two calm wave layers, a depth gradient and rising bubbles.</summary>
    static void Liquid(SKCanvas c, SKPath shape, SKRect b, float f, SKColor tc, int seed, float wave = 2f, int bubbles = 9)
    {
        c.Save(); c.ClipPath(shape, antialias: true);
        float y0 = b.Bottom - f * b.Height;
        // living waves: calmer at idle, higher and faster with the load, a slosh when the value moves fast
        float wl = Motion ? .45f + 1.5f * WaveL : 1, sp = Motion ? 1 + 1.2f * WaveL : 1, tilt = Motion ? Math.Clamp(WaveV / 40f, -1, 1) * 7 * MathF.Sin(Tm * 6) : 0; wave *= wl;
        float Y(float x, float ph) => y0 + wave * MathF.Sin(x * .085f + Tm * 1.9f * sp + seed + ph) + wave * .5f * MathF.Sin(x * .16f - Tm * 1.3f * sp + ph * 2) + (x - b.MidX) / Math.Max(1, b.Width) * tilt;
        using (var back = new SKPath()) { back.MoveTo(b.Left - 2, b.Bottom + 2); for (float x = b.Left - 2; x <= b.Right + 2; x += 2) back.LineTo(x, Y(x, 2.1f) - 2.2f); back.LineTo(b.Right + 2, b.Bottom + 2); back.Close(); c.DrawPath(back, Fill(A(Mix(tc, White, .45f), .55f))); }
        using var p = new SKPath(); using var top = new SKPath(); p.MoveTo(b.Left - 2, b.Bottom + 2); bool first = true;
        for (float x = b.Left - 2; x <= b.Right + 2; x += 2) { float y = Y(x, 0); p.LineTo(x, y); if (first) { top.MoveTo(x, y); first = false; } else top.LineTo(x, y); }
        p.LineTo(b.Right + 2, b.Bottom + 2); p.Close();
        c.DrawPath(p, FillS(LGc(0, y0, 0, b.Bottom, A(Mix(tc, White, .18f), .95f), A(tc, .93f), A(Mix(tc, Black, .6f), .97f))));
        c.DrawOval(new SKRect(b.MidX - b.Width * .42f, b.Bottom - b.Height * .30f, b.MidX + b.Width * .42f, b.Bottom + b.Height * .12f), Soft(A(Mix(tc, White, .55f), .42f), 7, true));
        if (Motion)
        {
            // real liquid: caustic light dancing on the floor, a meniscus at the walls
            float cTop = b.Bottom - Math.Min(b.Bottom - y0, b.Width * .5f);
            using (var cp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.1f, StrokeCap = SKStrokeCap.Round, Color = A(Mix(tc, White, .7f), .35f), BlendMode = SKBlendMode.Screen })
                for (int q = 0; q < 12; q++)
                {
                    float x = b.Left + b.Width * Hash(q * 7 + seed) + b.Width * .06f * MathF.Sin(Tm * 1.4f + q), yy = cTop + (b.Bottom - cTop) * Hash(q * 13 + seed) + 3 * MathF.Cos(Tm * 1.1f + q * 2), rr = b.Width * (.06f + .04f * MathF.Sin(Tm * 1.7f + q));
                    if (yy < y0 + 4) continue;
                    using var arc = new SKPath(); arc.AddArc(new SKRect(x - rr, yy - rr * .6f, x + rr, yy + rr * .6f), (Tm * 50 + q * 47) % 360, 120); c.DrawPath(arc, cp);
                }
        }
        c.DrawPath(top, Str(A(White, .75f), .9f));
        if (Motion) { float gu = (Tm * (.16f + .22f * WaveL) + seed * .13f) % 1, gx = b.Left + b.Width * gu; c.DrawOval(new SKRect(gx - 5, Y(gx, 0) - 1.8f, gx + 5, Y(gx, 0) + 1.8f), Soft(A(White, .8f * MathF.Sin(gu * PI)), 2, true)); }
        for (int k = 0; k < bubbles; k++)
        {
            float pp = (Tm * (.22f + .2f * Hash(k + seed)) + Hash(k + seed + 20)) % 1, x = b.Left + 5 + Hash(k + seed + 70) * (b.Width - 10) + 2 * MathF.Sin(Tm * 1.6f + k), y = b.Bottom - 3 - pp * (b.Bottom - y0 - 6), a = MathF.Sin(PI * pp) * .75f, r = 1 + 1.5f * Hash(k + seed + 40);
            c.DrawCircle(x, y, r, Str(A(White, a), .7f)); c.DrawCircle(x - r * .3f, y - r * .3f, r * .3f, Fill(A(White, a)));
        }
        c.Restore();
    }
    /// <summary>A value on top of liquid: white with a dark outline, readable on every colour.</summary>
    static void Num(SKCanvas c, string s, float x, float y, float size) { TOut(c, s, x, y, size, Fonts.NumberBold, A(Black, .75f), 3.2f); T(c, s, x, y, size, Fonts.NumberBold, White); }
    static void ChromeRing(SKCanvas c, float cx, float cy, float rx, float ry, float rot, bool front)
    {
        c.Save(); c.RotateDegrees(rot, cx, cy); using var tr = Arc(cx, cy, rx, ry, front ? 0 : 180, 180);
        c.DrawPath(tr, Str(C(front ? 0xFF4A5059 : 0xFF1E2126), 3.4f)); c.DrawPath(tr, StrS(LGc(cx - rx, 0, cx + rx, 0, A(White, .1f), A(White, front ? .75f : .25f), A(White, .1f)), .8f)); c.Restore();
    }
    // 33 — glass orb with liquid on a chrome pedestal, a chrome ring with a comet around it
    static void Orb(SKCanvas c, Side s, float cx, int i)
    {
        var tc = s.Tc; float cy = 166 + (Tilt3D ? 3f * MathF.Sin(Tq * 1.6f + i * 1.4f) : 0), R = 46, py = 250;
        c.DrawOval(new SKRect(cx - 54, py + 8, cx + 54, py + 28), Soft(A(Black, .9f), 5));
        using (var body = new SKPath()) { body.AddRect(new SKRect(cx - 46, py, cx + 46, py + 10)); body.AddOval(new SKRect(cx - 46, py + 1, cx + 46, py + 19)); c.DrawPath(body, FillS(LG(cx - 46, 0, cx + 46, 0, 0xFF08090A, 0xFF8A9098, 0xFF16181B, 0xFFDDE1E6, 0xFF4E545C, 0xFF050506))); }
        c.DrawOval(new SKRect(cx - 46, py - 9, cx + 46, py + 9), FillS(LG(0, py - 9, 0, py + 9, 0xFF3A3E46, 0xFF101114)));
        c.DrawOval(new SKRect(cx - 46, py - 9, cx + 46, py + 9), Str(A(White, .35f), .7f));
        c.DrawOval(new SKRect(cx - 30, py - 6, cx + 30, py + 6), SoftStr(A(tc, .9f), 4, 4)); c.DrawOval(new SKRect(cx - 30, py - 6, cx + 30, py + 6), Str(Mix(tc, White, .5f), 1.4f));
        using (var cone = Poly(Pt(cx - 30, py), Pt(cx + 30, py), Pt(cx + 24, cy + R - 6), Pt(cx - 24, cy + R - 6))) c.DrawPath(cone, K(new SKPaint { Shader = LGc(0, py, 0, cy + R - 8, A(tc, .32f), A(tc, .03f)), IsAntialias = true, BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }));
        float rot = -14 + (Tilt3D ? 5 * MathF.Sin(Tq * .9f + i) : 0), head = Tq * 60 + i * 150;
        ChromeRing(c, cx, cy + 2, 66, 15, rot, false); Orbit(c, cx, cy + 2, 66, 15, rot, tc, false, head, false);
        c.DrawCircle(cx, cy, R, FillS(RGP(cx, cy, R, new uint[] { 0xFF0A0C10, 0xFF10141A, 0xFF2A313B }, new[] { 0f, .8f, 1f })));
        using (var sp = CirclePath(cx, cy, R - 1.5f)) Liquid(c, sp, new SKRect(cx - R, cy - R, cx + R, cy + R), Lvl(s), tc, 7 + i * 31);
        c.DrawCircle(cx, cy, R - .8f, StrS(LGc(0, cy - R, 0, cy + R, A(White, .7f), A(White, .08f), A(tc, .8f)), 1.6f));
        Glare(c, cx, cy, R, .24f);
        c.Save(); c.RotateDegrees(-24, cx, cy); c.DrawRoundRect(new SKRect(cx - R * .62f, cy - R * .78f, cx - R * .1f, cy - R * .58f), 5, 5, Soft(A(White, .8f), 2)); c.Restore();
        Num(c, s.Main, cx + 2, cy + 9, 25);
        ChromeRing(c, cx, cy + 2, 66, 15, rot, true); Orbit(c, cx, cy + 2, 66, 15, rot, tc, true, head, false);
        LoadLine(c, s, cx, 296);
    }
    // 34 — brass gyroscope around a glass core: the rings turn, the liquid stays level
    static void GyroLiquid(SKCanvas c, Side s, float cx, int i)
    {
        var tc = s.Tc; float cy = 182, RA = 67, f = s.HasTemp ? Math.Clamp((s.TempF - 20) / 80f, 0, 1) : Math.Clamp(s.TempF / 100f, 0, 1);
        c.DrawOval(new SKRect(cx - 44, 270, cx + 44, 292), Soft(A(Black, .9f), 5));
        using (var foot = new SKPath()) { foot.AddRect(new SKRect(cx - 36, 272, cx + 36, 278)); foot.AddOval(new SKRect(cx - 36, 271, cx + 36, 285)); c.DrawPath(foot, FillS(LG(cx - 36, 0, cx + 36, 0, 0xFF5A3A0A, 0xFFFFE9A0, 0xFF9A6C18, 0xFFE0B040, 0xFF4A2E06))); }
        c.DrawOval(new SKRect(cx - 36, 265, cx + 36, 279), FillS(LG(0, 265, 0, 279, 0xFFFFF0B4, 0xFFB8842A))); c.DrawOval(new SKRect(cx - 36, 265, cx + 36, 279), Str(A(C(0xFF3A2606), .6f), .6f));
        c.DrawRect(new SKRect(cx - 3.4f, cy + RA, cx + 3.4f, 272), FillS(LG(cx - 3.4f, 0, cx + 3.4f, 0, 0xFF7A5210, 0xFFFFF0B4, 0xFFB8842A, 0xFF5A3A0A)));
        c.DrawCircle(cx + 3, cy + 6, RA, Soft(A(Black, .7f), 8));
        void Ring(float rx, float ry, float rot, float start, bool front, float w)
        {
            c.Save(); c.RotateDegrees(rot, cx, cy); using var p = Arc(cx, cy, rx, ry, start, 180);
            c.DrawPath(p, Str(C(0xFF2A1C04), w + 1.3f));
            c.DrawPath(p, StrS(LG(cx - rx, cy - ry, cx + rx, cy + ry, 0xFFFFF0B4, 0xFFC8962C, 0xFF8A5E14, 0xFFE8C060, 0xFF9A6C18), w));
            if (!front) c.DrawPath(p, Str(A(Black, .5f), w)); else { using var hl = Arc(cx, cy, MathF.Max(.5f, rx - w * .22f), MathF.Max(.5f, ry - w * .22f), start + 4, 172); c.DrawPath(hl, Str(A(White, .75f), .8f)); }
            c.Restore();
        }
        float sB = MathF.Sin(Tm * .9f + cx * .02f), sC = MathF.Sin(Tm * .7f + 1 + cx * .01f), ryB = MathF.Max(1.5f, 57 * MathF.Abs(sB)), rxC = MathF.Max(1.5f, 57 * MathF.Abs(sC));
        Ring(57, ryB, -22, sB >= 0 ? 180 : 0, false, 5); Ring(rxC, 57, 18, sC >= 0 ? 90 : 270, false, 5);
        c.DrawRect(new SKRect(cx - 1.7f, cy - RA, cx + 1.7f, cy + RA), FillS(LG(cx - 1.7f, 0, cx + 1.7f, 0, 0xFF7A5210, 0xFFFFF0B4, 0xFF7A5210)));
        c.DrawCircle(cx, cy, RA, Str(C(0xFF2A1C04), 7.6f)); c.DrawCircle(cx, cy, RA, StrS(SW(cx, cy, -60, Gold), 6.2f));
        c.DrawCircle(cx, cy, RA + 2.6f, Str(A(White, .45f), .6f)); c.DrawCircle(cx, cy, RA - 2.6f, Str(A(C(0xFF3A2606), .6f), .6f));
        using (var tr = Arc(cx, cy, RA, RA, 135, 270)) c.DrawPath(tr, Str(C(0xFF1A1204), 2.4f, true));
        using (var ar = Arc(cx, cy, RA, RA, 135, 270 * f)) { c.DrawPath(ar, SoftStr(A(tc, .9f), 3.5f, 3)); c.DrawPath(ar, Str(Mix(tc, White, .35f), 1.7f, true)); }
        foreach (float a in new[] { 90f, 270f }) { var p = Pol(cx, cy, RA, a); c.DrawCircle(p, 5, FillS(RG(p.X - 1.5f, p.Y - 1.5f, 6, 0xFFFFF8D8, 0xFFC8962C, 0xFF5A3A0A))); c.DrawCircle(p, 5, Str(A(Black, .5f), .6f)); }
        float rc = 33;
        c.DrawCircle(cx, cy, rc + 7, Soft(A(tc, .45f), 9, true));
        c.DrawCircle(cx, cy, rc, FillS(RGP(cx, cy, rc, new uint[] { 0xFF0A0C10, 0xFF10141A, 0xFF2A313B }, new[] { 0f, .8f, 1f })));
        using (var sp = CirclePath(cx, cy, rc - 1.2f)) Liquid(c, sp, new SKRect(cx - rc, cy - rc, cx + rc, cy + rc), Lvl(s), tc, 17 + i * 13, 1.6f, 7);
        c.DrawCircle(cx, cy, rc - .6f, StrS(LGc(0, cy - rc, 0, cy + rc, A(White, .7f), A(White, .08f), A(tc, .8f)), 1.3f));
        Glare(c, cx, cy, rc, .24f);
        Ring(57, ryB, -22, sB >= 0 ? 0 : 180, true, 5); Ring(rxC, 57, 18, sC >= 0 ? 270 : 90, true, 5);
        // the value sits on top of the turning rings, so a ring never runs through it
        c.DrawRoundRect(new SKRect(cx - 24, cy - 12, cx + 28, cy + 14), 9, 9, Soft(A(Black, .55f), 4));
        Num(c, s.Main, cx + 2, cy + 8, 22);
        LoadLine(c, s, cx, 302);
    }
    // 35 — cut-crystal decanter with a gold collar and a crystal stopper
    static void Decanter(SKCanvas c, Side s, float cx, int i)
    {
        var tc = s.Tc; float top = 150, bot = 266, hw = 44;
        c.DrawOval(new SKRect(cx - 50, bot - 6, cx + 50, bot + 12), Soft(A(Black, .9f), 5));
        c.DrawOval(new SKRect(cx - 40, bot - 2, cx + 40, bot + 10), Soft(A(tc, .35f), 6, true));
        using var body = new SKPath();
        body.MoveTo(cx - 9, 124); body.LineTo(cx + 9, 124); body.LineTo(cx + 11, 138); body.LineTo(cx + hw, top + 14); body.LineTo(cx + hw - 3, bot - 10); body.LineTo(cx + hw - 12, bot); body.LineTo(cx - hw + 12, bot); body.LineTo(cx - hw + 3, bot - 10); body.LineTo(cx - hw, top + 14); body.LineTo(cx - 11, 138); body.Close();
        c.DrawPath(body, FillS(LG(cx - hw, 0, cx + hw, 0, 0xFF1C2128, 0xFF0A0C10, 0xFF0E1116, 0xFF242A33)));
        Liquid(c, body, new SKRect(cx - hw, 138, cx + hw, bot), Lvl(s), tc, 41 + i * 17, 2.2f, 10);
        c.Save(); c.ClipPath(body, antialias: true);
        for (int k = -6; k <= 6; k++) { float x = cx + k * 16; c.DrawLine(x, top + 30, x + 62, bot + 4, Str(A(White, .10f), .8f)); c.DrawLine(x, top + 30, x - 62, bot + 4, Str(A(White, .10f), .8f)); }
        if (Sparks) for (int k = 0; k < 6; k++) { float ph = (Tq * .3f + Hash(k + 300 + i * 9)) % 1, a = MathF.Pow(MathF.Sin(PI * ph), 6), x = cx - 30 + Hash(k + 310 + i) * 60, y = top + 40 + Hash(k + 320 + i) * 70; if (a > .05f) c.DrawCircle(x, y, 2.2f, Soft(A(White, a * .9f), 1.6f, true)); }
        c.DrawRect(new SKRect(cx - hw, top, cx - hw + 7, bot), FillS(LGc(cx - hw, 0, cx - hw + 7, 0, A(White, .32f), A(White, 0))));
        c.DrawRect(new SKRect(cx + hw - 5, top, cx + hw, bot), FillS(LGc(cx + hw - 5, 0, cx + hw, 0, A(White, 0), A(White, .2f))));
        c.DrawRect(new SKRect(cx - hw + 12, top + 18, cx - hw + 17, bot - 16), Soft(A(White, .35f), 1.5f));
        c.Restore();
        c.DrawPath(body, StrS(LGc(0, 124, 0, bot, A(White, .7f), A(White, .15f), A(tc, .7f)), 1.3f));
        c.DrawRoundRect(new SKRect(cx - hw + 11, bot - 7, cx + hw - 11, bot), 2, 2, Fill(A(White, .12f)));
        var col = new SKRect(cx - 12.5f, 118, cx + 12.5f, 128); c.DrawRoundRect(col, 2.5f, 2.5f, FillS(LG(col.Left, 0, col.Right, 0, 0xFF5A3A0A, 0xFFFFE9A0, 0xFF9A6C18, 0xFFE0B040, 0xFF4A2E06))); c.DrawRoundRect(col, 2.5f, 2.5f, Str(A(Black, .5f), .6f));
        using (var st = Poly(Pt(cx, 94), Pt(cx + 11, 104), Pt(cx + 7, 118), Pt(cx - 7, 118), Pt(cx - 11, 104)))
        { c.DrawPath(st, FillS(LG(cx - 11, 94, cx + 11, 118, 0xFFE8F0FA, 0xFF6A7684, 0xFFC8D4E2, 0xFF39414C))); c.DrawLine(cx, 94, cx - 3, 118, Str(A(White, .6f), .6f)); c.DrawLine(cx - 11, 104, cx + 11, 104, Str(A(White, .45f), .6f)); c.DrawLine(cx, 94, cx + 5, 118, Str(A(Black, .35f), .6f)); c.DrawPath(st, Str(A(White, .6f), .7f)); }
        Num(c, s.Main, cx + 2, 226, 26);
        LoadLine(c, s, cx, 296);
    }
    // 36 — glass cylinder between machined steel caps, held by steel rods with gold bolts
    static void Reactor(SKCanvas c, Side s, float cx, int i)
    {
        var tc = s.Tc; float x = cx - 34, top = 122, bot = 258, hw = 27;
        c.DrawOval(new SKRect(x - 44, bot + 6, x + 44, bot + 24), Soft(A(Black, .9f), 5));
        c.DrawOval(new SKRect(x - 34, bot + 6, x + 34, bot + 20), Soft(A(tc, .4f), 6, true));
        foreach (float dx in new[] { -hw - 6f, hw + 6f }) c.DrawRect(new SKRect(x + dx - 1.6f, top - 6, x + dx + 1.6f, bot + 6), FillS(LG(x + dx - 1.6f, 0, x + dx + 1.6f, 0, 0xFF4E545C, 0xFFF0F2F4, 0xFF565C64)));
        var glass = new SKRect(x - hw, top, x + hw, bot); using var gp = RectPath(glass, 3);
        c.DrawPath(gp, FillS(LG(glass.Left, 0, glass.Right, 0, 0xFF222831, 0xFF0A0C10, 0xFF0C0F14, 0xFF1E242C)));
        Liquid(c, gp, glass, Lvl(s), tc, 73 + i * 23, 1.8f, 9);
        for (int k = 0; k <= 8; k++) { float y = bot - 8 - k * (bot - top - 16) / 8f; c.DrawLine(glass.Right - (k % 2 == 0 ? 9 : 5), y, glass.Right - 1, y, Str(A(White, .5f), .7f)); }
        c.DrawRect(new SKRect(glass.Left + 3, top + 4, glass.Left + 8, bot - 4), Soft(A(White, .4f), 1.6f));
        c.DrawRect(new SKRect(glass.Right - 6, top, glass.Right, bot), FillS(LGc(glass.Right - 6, 0, glass.Right, 0, A(White, 0), A(White, .16f))));
        c.DrawPath(gp, StrS(LGc(0, top, 0, bot, A(White, .6f), A(White, .12f), A(tc, .7f)), 1.1f));
        void Cap(float y0, float y1, int seed)
        {
            var r = new SKRect(x - hw - 10, y0, x + hw + 10, y1); c.DrawRoundRect(r, 3, 3, FillS(LG(r.Left, 0, r.Right, 0, 0xFF2A2E34, 0xFFDDE1E6, 0xFF565C64, 0xFFF0F2F4, 0xFF4E545C, 0xFF16181B)));
            Brushed(c, r, 3, seed, .10f, true); c.DrawRoundRect(r, 3, 3, Str(A(Black, .55f), .6f)); c.DrawLine(r.Left + 2, y0 + 1, r.Right - 2, y0 + 1, Str(A(White, .55f), .6f));
            foreach (float dx in new[] { -hw - 6f, hw + 6f }) { float my = (y0 + y1) / 2; c.DrawCircle(x + dx, my, 2.6f, FillS(RG(x + dx - .8f, my - .8f, 3.2f, 0xFFFFF8D8, 0xFFC8962C, 0xFF5A3A0A))); c.DrawCircle(x + dx, my, 2.6f, Str(A(Black, .5f), .5f)); }
        }
        Cap(top - 12, top + 2, 5); Cap(bot - 2, bot + 12, 6);
        c.DrawLine(x - hw + 2, bot - 4, x + hw - 2, bot - 4, SoftStr(A(tc, .9f), 2.4f, 2.5f));
        SideText(c, s, cx + 44, tc);
    }
}
