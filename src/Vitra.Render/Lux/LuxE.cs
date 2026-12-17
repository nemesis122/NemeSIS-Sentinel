#nullable disable
using SkiaSharp;
using static Vitra.Render.FrameKeep;
namespace Vitra.Render;

/// <summary>The Luxury 3D heroes: metal, stone, carbon and gold instead of glass.</summary>
internal static partial class Lux
{
    // 20 — camera lens
    static void Lens(SKCanvas c, Side s, float cx)
    {
        float cy = 188, R = 72, G = R - 30; var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        c.DrawCircle(cx + 2, cy + 8, R, Soft(A(Black, .95f), 9));
        c.DrawCircle(cx, cy, R, FillS(LG(0, cy - R, 0, cy + R, 0xFF4A4E57, 0xFF15171A, 0xFF050506)));
        for (int i = 0; i < 120; i++) { float a = i * 3, lum = .5f + .5f * Cos(a - 225); c.DrawLine(Pol(cx, cy, R - 5.5f, a), Pol(cx, cy, R - .6f, a), Str(i % 2 == 0 ? A(White, .06f + .3f * lum) : A(Black, .8f), 1)); }
        c.DrawCircle(cx, cy, R, Str(A(Black, .8f), 1));
        c.DrawCircle(cx, cy, R - 6.5f, FillS(LG(0, cy - R, 0, cy + R, 0xFF26282D, 0xFF0A0B0D)));
        using (var tr = Arc(cx, cy, R - 8.5f, R - 8.5f, 135, 270)) c.DrawPath(tr, Str(C(0xFF000000), 2.8f, true));
        using (var ar = Arc(cx, cy, R - 8.5f, R - 8.5f, 135, 270 * f)) { c.DrawPath(ar, SoftStr(A(tc, .9f), 4, 3)); c.DrawPath(ar, Str(Mix(tc, White, .3f), 2, true)); }
        c.DrawCircle(cx, cy, R - 11.5f, FillS(LG(0, cy - R, 0, cy + R, 0xFF1A1C20, 0xFF2E3138)));
        using (var tp = Arc(cx, cy, R - 21, R - 21, 150, 300)) { using var pt = new SKPaint { Color = A(White, .88f), IsAntialias = true, Typeface = Fonts.LabelBold, TextSize = 8.8f }; c.DrawTextOnPath("NEMESIS  SENTINEL     ·     1:1.4     ·     Ø 72 mm", tp, 6, 0, pt); }
        for (float q = R - 24.5f; q > G; q -= 1.4f) c.DrawCircle(cx, cy, q, Str(A(White, ((int)(q * 10) % 28 < 14) ? .16f : .03f), .6f));
        c.DrawCircle(cx, cy, G + .8f, FillS(LG(0, cy - G, 0, cy + G, 0xFF000000, 0xFF6A7078)));
        c.DrawCircle(cx, cy, G, FillS(RGP(cx - 10, cy - 12, G * 1.3f, new uint[] { 0xFF2A3446, 0xFF0C1018, 0xFF020304 }, new[] { 0f, .6f, 1f })));
        c.Save(); using (var gp = CirclePath(cx, cy, G)) c.ClipPath(gp, antialias: true);
        float ra = 21 + 6 * s.Load / 100f;
        c.DrawCircle(cx, cy, G - 5, Fill(C(0xFF0A0B0E)));
        for (int k = 0; k < 7; k++) { float a = k * 360f / 7 + 12 + Tm * 6; c.DrawLine(Pol(cx, cy, ra, a), Pol(cx, cy, G - 5, a + 58), Str(A(White, .16f), .7f)); }
        using (var hp = new SKPath()) { for (int k = 0; k < 7; k++) { var q = Pol(cx, cy, ra, k * 360f / 7 + 12 + Tm * 6); if (k == 0) hp.MoveTo(q); else hp.LineTo(q); } hp.Close(); c.DrawPath(hp, Fill(C(0xFF010102))); c.DrawPath(hp, Str(A(White, .28f), .7f)); c.DrawPath(hp, K(new SKPaint { Shader = RGc(cx, cy, ra, A(tc, .32f), A(tc, .05f)), IsAntialias = true, BlendMode = SKBlendMode.Plus })); }
        c.DrawOval(new SKRect(cx - 46, cy - 48, cx + 26, cy + 24), SoftStr(A(C(0xFF8A4CFF), .5f), 5, 3)); c.DrawOval(new SKRect(cx - 20, cy - 18, cx + 36, cy + 38), SoftStr(A(C(0xFF30D0A0), .38f), 4, 3)); c.DrawOval(new SKRect(cx - 16, cy - 15, cx + 20, cy + 21), SoftStr(A(C(0xFFFFB040), .30f), 3, 2.5f));
        c.Save(); c.RotateDegrees(-28, cx, cy); c.DrawRoundRect(new SKRect(cx - 19, cy - 37, cx - 3, cy - 25), 3, 3, Soft(A(White, .62f), 1.6f)); c.DrawRoundRect(new SKRect(cx + 1, cy - 36, cx + 8, cy - 27), 2, 2, Soft(A(White, .3f), 1.4f)); c.Restore();
        c.Restore();
        T(c, s.Main, cx + 2.5f, cy + 7.6f, 21.5f, Fonts.NumberBold, White);
        Glare(c, cx, cy, G, .12f);
        LoadLine(c, s, cx, cy + R + 23);
    }

    // 21 — alloy wheel, carbon brake disc glows with heat
    static void Brakes(SKCanvas c, Side s, float cx)
    {
        float cy = 186, R = 72; var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), heat = MathF.Pow(f, 1.6f), rot = Phase.Of($"luxE/{cx}", Tm, 20 + s.Load * .6f);
        c.DrawCircle(cx + 2, cy + 8, R, Soft(A(Black, .95f), 9));
        c.DrawCircle(cx, cy, R, FillS(RGP(cx, cy, R, new uint[] { 0xFF050506, 0xFF1A1B1E, 0xFF060607 }, new[] { .82f, .92f, 1f })));
        c.DrawCircle(cx, cy, R - 1, StrS(LGc(0, cy - R, 0, cy + R, A(White, .22f), A(White, 0), A(White, .08f)), 1));
        c.DrawCircle(cx, cy, R - 9, StrS(SW(cx, cy, -60, Steel), 5)); c.DrawCircle(cx, cy, R - 6.5f, Str(A(Black, .6f), .6f));
        c.DrawCircle(cx, cy, R - 11.5f, Fill(C(0xFF0A0B0D)));
        float rd = 50;
        c.DrawCircle(cx, cy, rd, FillS(SW(cx, cy, rot, Steel))); c.DrawCircle(cx, cy, rd, Fill(A(C(0xFF101114), .72f)));
        for (float q = 24; q < rd; q += 1.5f) c.DrawCircle(cx, cy, q, Str(A(Black, .08f), .4f));
        c.DrawCircle(cx, cy, rd, K(new SKPaint { Shader = RGc(cx, cy, rd, A(tc, .06f + .5f * heat), A(Mix(tc, White, .3f * heat), .12f + .8f * heat), A(tc, .06f + .6f * heat)), IsAntialias = true, BlendMode = SKBlendMode.Plus }));
        c.DrawCircle(cx, cy, rd + 3, Soft(A(tc, .5f * heat), 7, true));
        for (int k = 0; k < 48; k++) { var p = Pol(cx, cy, 28 + (k % 3) * 8, rot + k * 7.5f); c.DrawCircle(p, 1.25f, Fill(A(Black, .85f))); }
        c.DrawCircle(cx, cy, rd, Str(A(Black, .7f), .8f)); c.DrawCircle(cx, cy, 23, FillS(LG(0, cy - 23, 0, cy + 23, 0xFF4A4F57, 0xFF15171A)));
        // caliper
        using (var cal = new SKPath()) { cal.ArcTo(new SKRect(cx - 57, cy - 57, cx + 57, cy + 57), -52, 64, true); cal.ArcTo(new SKRect(cx - 31, cy - 31, cx + 31, cy + 31), 12, -64, false); cal.Close();
            c.Save(); c.Translate(1, 2.5f); c.DrawPath(cal, Soft(A(Black, .8f), 2.5f)); c.Restore();
            c.DrawPath(cal, FillS(LG(cx + 20, cy - 50, cx + 60, cy + 10, 0xFFFFE25A, 0xFFF2B81E, 0xFFA87408))); c.DrawPath(cal, Str(A(C(0xFF3A2606), .8f), .7f)); using var hi = Arc(cx, cy, 55.5f, 55.5f, -48, 56); c.DrawPath(hi, Str(A(White, .7f), .8f)); }
        foreach (float a in new[] { -40f, 0f }) { var p = Pol(cx, cy, 44, a); c.DrawCircle(p, 2.6f, FillS(RG(p.X - .7f, p.Y - .7f, 3.2f, 0xFFFFFFFF, 0xFF8A9098, 0xFF2A2D32))); }
        // spokes
        for (int k = 0; k < 5; k++)
        {
            float a = -90 + k * 72 + rot;
            using var sp = Poly(Pol(cx, cy, 17, a - 26), Pol(cx, cy, R - 11.5f, a - 6.5f), Pol(cx, cy, R - 11.5f, a + 6.5f), Pol(cx, cy, 17, a + 26));
            c.Save(); c.Translate(1.2f, 3); c.DrawPath(sp, Soft(A(Black, .7f), 2.5f)); c.Restore();
            var e0 = Pol(cx, cy, 40, a - 12); var e1 = Pol(cx, cy, 40, a + 12);
            c.DrawPath(sp, FillS(LG(e0.X, e0.Y, e1.X, e1.Y, 0xFF8A9098, 0xFF3A3E45, 0xFF1A1C20, 0xFF4A4F57))); c.DrawPath(sp, Str(A(Black, .6f), .6f));
            c.DrawLine(Pol(cx, cy, 19, a - 24), Pol(cx, cy, R - 12.5f, a - 6), Str(A(White, .5f), .7f));
        }
        c.DrawCircle(cx + 1, cy + 2.5f, 21, Soft(A(Black, .8f), 2.5f));
        c.DrawCircle(cx, cy, 20.5f, FillS(SW(cx, cy, -60, Steel))); c.DrawCircle(cx, cy, 18.4f, FillS(RGP(cx - 5, cy - 7, 27, new uint[] { 0xFF3A3E46, 0xFF101114, 0xFF030304 }, new[] { 0f, .55f, 1f })));
        T(c, s.Main, cx + 2.2f, cy + 6.8f, 19.5f, Fonts.NumberBold, White);
        LoadLine(c, s, cx, cy + R + 23);
    }

    // 22 — speaker drivers
    static void Speaker(SKCanvas c, Side s, float cx)
    {
        float cy = 186, R = 72; var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), ex = MathF.Sin(Tm * 8 + cx) * s.Load / 100f;
        c.DrawCircle(cx + 2, cy + 8, R, Soft(A(Black, .95f), 9));
        c.DrawCircle(cx, cy, R, FillS(SW(cx, cy, -70, Steel))); c.DrawCircle(cx, cy, R, Str(A(Black, .6f), 1)); c.DrawCircle(cx, cy, R - 1.2f, Str(A(White, .5f), .8f));
        for (float q = R - 10; q < R - 1; q += 1.3f) c.DrawCircle(cx, cy, q, Str(A(Black, .07f), .4f));
        for (int k = 0; k < 6; k++) { var p = Pol(cx, cy, R - 5.5f, k * 60 + 30); Screw(c, p.X, p.Y, 2.6f, Steel, k * 47); }
        c.DrawCircle(cx, cy, R - 11, FillS(LG(0, cy - R, 0, cy + R, 0xFF000000, 0xFF2A2D32)));
        using (var tr = Arc(cx, cy, R - 12.5f, R - 12.5f, 135, 270)) c.DrawPath(tr, Str(C(0xFF000000), 2.6f, true));
        using (var ar = Arc(cx, cy, R - 12.5f, R - 12.5f, 135, 270 * f)) { c.DrawPath(ar, SoftStr(A(tc, .9f), 4, 3)); c.DrawPath(ar, Str(Mix(tc, White, .3f), 1.9f, true)); }
        float rs = R - 15;
        c.DrawCircle(cx, cy, rs, Fill(C(0xFF050506)));
        c.DrawCircle(cx, cy, rs - 5.5f, StrS(LGP(cx - rs, cy - rs, cx + rs, cy + rs, new uint[] { 0xFF5A5E66, 0xFF0A0A0C, 0xFF050506, 0xFF26282D }, new[] { 0f, .4f, .7f, 1f }), 10));
        using (var sp = Arc(cx, cy, rs - 4.5f, rs - 4.5f, 205, 60)) c.DrawPath(sp, SoftStr(A(White, .4f), 2.2f, 1.2f, false));
        float rc = rs - 11 + ex * .8f;
        c.DrawCircle(cx, cy, rc, FillS(RGP(cx, cy, rc, new uint[] { 0xFF030304, 0xFF30333A, 0xFF17191C }, new[] { .3f, .82f, 1f })));
        c.DrawCircle(cx, cy, rc, FillS(SW(cx, cy, -50 + Tm * 3, new uint[] { 0x00FFFFFF, 0x26FFFFFF, 0x00FFFFFF, 0x00FFFFFF, 0x00FFFFFF, 0x1CFFFFFF, 0x00FFFFFF, 0x00FFFFFF, 0x00FFFFFF })));
        for (float q = 28; q < rc; q += 4.5f) c.DrawCircle(cx, cy, q, Str(A(White, .055f), .6f));
        c.DrawCircle(cx, cy, rc, K(new SKPaint { Shader = RGc(cx, cy, rc, A(tc, .0f), A(tc, .0f), A(tc, .11f)), IsAntialias = true, BlendMode = SKBlendMode.Plus }));
        float rcap = 24 + ex * .6f;
        c.DrawCircle(cx + 1, cy + 3, rcap, Soft(A(Black, .85f), 3));
        c.DrawCircle(cx, cy, rcap, FillS(RGP(cx - 7, cy - 9, rcap * 1.4f, new uint[] { 0xFF7A8088, 0xFF22252A, 0xFF050506 }, new[] { 0f, .5f, 1f }))); c.DrawCircle(cx, cy, rcap, Str(A(White, .22f), .7f));
        T(c, s.Main, cx + 2.5f, cy + 7.4f, 21, Fonts.NumberBold, White); Glare(c, cx, cy, rcap, .2f);
        LoadLine(c, s, cx, cy + R + 23);
    }

    // 23 — turntable
    static void Turntable(SKCanvas c, Side s, float cx, int idx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        var pl = new SKRect(cx - 82, 96, cx + 82, 302);
        c.DrawRoundRect(new SKRect(pl.Left + 2, pl.Top + 4, pl.Right + 2, pl.Bottom + 4), 9, 9, Soft(A(Black, .9f), 5));
        c.DrawRoundRect(pl, 9, 9, FillS(LG(pl.Left, pl.Top, pl.Right, pl.Bottom, 0xFF6A3E1C, 0xFF4A2810, 0xFF341A08)));
        c.Save(); c.ClipRoundRect(new SKRoundRect(pl, 9), antialias: true); var rnd = new Random(5 + idx);
        for (int i = 0; i < 46; i++) { float y = pl.Top + (float)rnd.NextDouble() * pl.Height, am = 1 + (float)rnd.NextDouble() * 3, ph = (float)rnd.NextDouble() * 6; using var g = new SKPath(); g.MoveTo(pl.Left, y); for (float x = pl.Left; x <= pl.Right; x += 6) g.LineTo(x, y + am * MathF.Sin(x * .035f + ph)); c.DrawPath(g, Str(A(rnd.NextDouble() < .6 ? Black : C(0xFFFFC890), .10f + .12f * (float)rnd.NextDouble()), .5f + (float)rnd.NextDouble())); }
        c.Restore(); c.DrawRoundRect(SKRect.Inflate(pl, -.6f, -.6f), 8.6f, 8.6f, StrS(LG(0, pl.Top, 0, pl.Bottom, 0xAAFFE0B0, 0x00FFFFFF, 0xAA000000), 1.1f));
        float px = cx - 9, py = 200, rp = 62;
        c.DrawCircle(px + 2, py + 5, rp, Soft(A(Black, .85f), 5));
        c.DrawCircle(px, py, rp, FillS(SW(px, py, -70, Steel))); c.DrawCircle(px, py, rp, Str(A(Black, .6f), .8f));
        for (int k = 0; k < 72; k++) { var p = Pol(px, py, rp - 2.8f, k * 5 + Tm * 40); c.DrawCircle(p, .8f, Fill(A(Black, .7f))); }
        c.DrawCircle(px, py, rp - 6, Fill(C(0xFF08080A)));
        for (float q = 26; q < rp - 7; q += 1.1f) c.DrawCircle(px, py, q, Str(A(White, ((int)(q * 7) % 5 == 0) ? .02f : .055f), .45f));
        c.DrawCircle(px, py, rp - 6, FillS(SW(px, py, -62, new uint[] { 0x00FFFFFF, 0x40FFFFFF, 0x00FFFFFF, 0x00FFFFFF, 0x00FFFFFF, 0x34FFFFFF, 0x00FFFFFF, 0x00FFFFFF, 0x00FFFFFF })));
        c.DrawCircle(px, py, 24.5f, FillS(RGc(px - 6, py - 8, 34, Mix(tc, White, .35f), tc, Mix(tc, Black, .35f)))); c.DrawCircle(px, py, 24.5f, Str(A(Black, .5f), .6f)); c.DrawCircle(px, py, 21.5f, Str(A(Black, .25f), .5f));
        T(c, s.Main, px + 2.2f, py + 6.8f, 20, Fonts.NumberBold, C(0xFF0C0D10));
        // tonearm
        float ax = cx + 62, ay = 122; var head = Pol(px, py, 54 - 27 * f, -32);
        c.DrawCircle(ax + 1, ay + 2.5f, 11.5f, Soft(A(Black, .8f), 2.5f)); c.DrawCircle(ax, ay, 11, FillS(SW(ax, ay, -60, Steel))); c.DrawCircle(ax, ay, 11, Str(A(Black, .5f), .6f));
        float dxa = head.X - ax, dya = head.Y - ay, la = MathF.Sqrt(dxa * dxa + dya * dya); dxa /= la; dya /= la;
        c.DrawLine(ax + 2 - dxa * 16, ay + 4 - dya * 16, head.X + 2, head.Y + 4, SoftStr(A(Black, .6f), 3.4f, 2, false));
        c.DrawLine(ax - dxa * 7, ay - dya * 7, ax - dxa * 19, ay - dya * 19, StrS(LG(ax - dya * 5, ay + dxa * 5, ax + dya * 5, ay - dxa * 5, 0xFF2A2D32, 0xFFD8DCE2, 0xFF3A3E45), 10));
        c.DrawLine(ax, ay, head.X, head.Y, StrS(LG(ax - dya * 2, ay + dxa * 2, ax + dya * 2, ay - dxa * 2, 0xFF6A7078, 0xFFFFFFFF, 0xFF8A9098), 3)); c.DrawCircle(ax, ay, 5, FillS(RG(ax - 1.5f, ay - 1.5f, 6, 0xFF5A6068, 0xFF0A0B0D)));
        c.Save(); c.Translate(head.X, head.Y); c.RotateDegrees(MathF.Atan2(dya, dxa) * 180 / PI + 22); c.DrawRoundRect(new SKRect(-3, -5, 11, 5), 1.5f, 1.5f, FillS(LG(0, -5, 0, 5, 0xFF3A3E45, 0xFF0A0B0D))); c.DrawRect(new SKRect(7, -5, 11, 5), Fill(C(0xFFC8CCD4))); c.Restore();
        if (!s.HasLoad) return;
        SmallKnob(c, cx + 66, 284, 8, 135 + 270 * s.Load / 100f);
        Eng(c, "LOAD  " + s.Load + " %", cx - 72, 291, 10.4f, Fonts.LabelBold, C(0xFFF0D8A8), A(Black, .7f), -1);
    }

    static void Flap(SKCanvas c, SKRect r, string ch, float size)
    {
        c.DrawRoundRect(new SKRect(r.Left, r.Top, r.Right, r.Bottom), 3, 3, FillS(LGP(0, r.Top, 0, r.Bottom, new uint[] { 0xFF34363C, 0xFF1E1F23, 0xFF26282D, 0xFF303238 }, new[] { 0f, .495f, .505f, 1f })));
        c.Save(); c.ClipRect(r); T(c, ch, r.MidX, r.MidY + size * .355f, size, Fonts.NumberBold, C(0xFFF4F4EE)); c.Restore();
        c.DrawRect(new SKRect(r.Left, r.MidY - 9, r.Right, r.MidY), FillS(LGc(0, r.MidY - 9, 0, r.MidY, A(Black, 0), A(Black, .32f))));
        c.DrawRect(new SKRect(r.Left, r.MidY - .7f, r.Right, r.MidY + .7f), Fill(C(0xFF000000))); c.DrawRect(new SKRect(r.Left, r.MidY + .7f, r.Right, r.MidY + 1.3f), Fill(A(White, .14f)));
        foreach (float hx in new[] { r.Left, r.Right - 2.2f }) c.DrawRect(new SKRect(hx, r.MidY - r.Height * .08f, hx + 2.2f, r.MidY + r.Height * .08f), Fill(C(0xFF000000)));
        c.DrawRoundRect(r, 3, 3, Str(A(Black, .9f), .8f)); c.DrawLine(r.Left + 3, r.Top + .8f, r.Right - 3, r.Top + .8f, Str(A(White, .16f), .6f));
    }
    // 24 — split-flap display in brushed aluminium
    static void SplitFlap(SKCanvas c, Side s, float cx, int idx)
    {
        var h = new SKRect(cx - 80, 96, cx + 80, 302);
        c.DrawRoundRect(new SKRect(h.Left + 2, h.Top + 4, h.Right + 2, h.Bottom + 4), 8, 8, Soft(A(Black, .9f), 5));
        c.DrawRoundRect(h, 8, 8, FillS(LG(0, h.Top, 0, h.Bottom, 0xFFEEF1F4, 0xFFBCC2CA, 0xFF949AA2))); Brushed(c, h, 8, 31 + idx, .13f);
        c.DrawRoundRect(SKRect.Inflate(h, -.7f, -.7f), 7.4f, 7.4f, StrS(LG(0, h.Top, 0, h.Bottom, 0xFFFFFFFF, 0x00FFFFFF, 0xAA000000), 1.3f));
        var w = new SKRect(cx - 68, 108, cx + 68, 204);
        c.DrawRoundRect(SKRect.Inflate(w, 2.5f, 2.5f), 5, 5, FillS(LG(0, w.Top, 0, w.Bottom, 0xFF2A2D32, 0xFF8A9098, 0xFFFFFFFF))); c.DrawRoundRect(w, 4, 4, Fill(C(0xFF050506)));
        string d = Math.Clamp(s.Shown, 0, 99).ToString("00");
        Flap(c, new SKRect(w.Left + 5, w.Top + 5, w.Left + 57, w.Bottom - 5), d[0].ToString(), 62); Flap(c, new SKRect(w.Left + 60, w.Top + 5, w.Left + 112, w.Bottom - 5), d[1].ToString(), 62);
        T(c, s.HasTemp ? "°C" : "%", w.Right - 11.5f, w.Top + 24, 12.5f, Fonts.LabelBold, C(0xFFF4F4EE));
        c.DrawCircle(w.Right - 11.5f, w.Bottom - 14, 3.2f, Soft(A(C(0xFFFF6A1A), .8f), 3, true)); c.DrawCircle(w.Right - 11.5f, w.Bottom - 14, 2.6f, Fill(C(0xFFFF7A2A)));
        if (s.HasLoad)
        {
        var w2 = new SKRect(cx - 68, 214, cx + 68, 256);
        c.DrawRoundRect(SKRect.Inflate(w2, 2.5f, 2.5f), 5, 5, FillS(LG(0, w2.Top, 0, w2.Bottom, 0xFF2A2D32, 0xFF8A9098, 0xFFFFFFFF))); c.DrawRoundRect(w2, 4, 4, Fill(C(0xFF050506)));
        T(c, "LOAD", w2.Left + 9, w2.MidY + 4, 11, Fonts.LabelBold, A(C(0xFFF4F4EE), .75f), -1);
        string l = Math.Clamp(s.Load, 0, 99).ToString("00");
        Flap(c, new SKRect(w2.Right - 91, w2.Top + 4, w2.Right - 64, w2.Bottom - 4), l[0].ToString(), 26); Flap(c, new SKRect(w2.Right - 62, w2.Top + 4, w2.Right - 35, w2.Bottom - 4), l[1].ToString(), 26); Flap(c, new SKRect(w2.Right - 33, w2.Top + 4, w2.Right - 5, w2.Bottom - 4), "%", 19);
        }
        for (float x = cx - 60; x <= cx + 60; x += 6) { c.DrawLine(x, 268, x, 290, Str(A(Black, .72f), 2.2f, true)); c.DrawLine(x + 1.2f, 268, x + 1.2f, 290, Str(A(White, .5f), .5f)); }
    }

    // 25 — stacks of gold and silver coins
    static void Coins(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        void Stack(float x, float val, bool gold, string num, string lab, float size, int seed)
        {
            int n = Math.Max(1, (int)MathF.Round(val * 15)); float by = 272, rx = 28, ry = 8.5f, hc = 6.6f; var m = gold ? Gold : Steel;
            c.DrawOval(new SKRect(x - rx - 6, by - 4, x + rx + 10, by + 16), Soft(A(Black, .9f), 5));
            c.DrawOval(new SKRect(x - rx - 8, by - 6, x + rx + 8, by + 14), Soft(A(gold ? C(0xFFFFC850) : C(0xFFB8C8E0), .2f), 8, true));
            float ox = 0, y = by;
            for (int i = 0; i < n; i++)
            {
                ox = (Hash(seed + i) - .5f) * 3.4f; y = by - i * hc; float xx = x + ox;
                using var side = new SKPath(); side.AddRect(new SKRect(xx - rx, y - hc, xx + rx, y)); side.AddOval(new SKRect(xx - rx, y - ry, xx + rx, y + ry));
                c.DrawPath(side, FillS(gold ? LG(xx - rx, 0, xx + rx, 0, 0xFF6A4410, 0xFFE8B840, 0xFFFFF0B4, 0xFFC8962C, 0xFF7A5210, 0xFFB8842A, 0xFF4A2E06) : LG(xx - rx, 0, xx + rx, 0, 0xFF3A3F46, 0xFFB4BAC2, 0xFFFFFFFF, 0xFFA8AEB6, 0xFF565C64, 0xFF8A9098, 0xFF2A2D32)));
                for (float q = -rx + 2; q < rx; q += 2.2f) { float yy = y + ry * MathF.Sqrt(Math.Max(0, 1 - q * q / (rx * rx))); c.DrawLine(xx + q, yy - hc + .5f, xx + q, yy - .5f, Str(A(Black, .22f), .6f)); }
                var tr = new SKRect(xx - rx, y - hc - ry, xx + rx, y - hc + ry);
                c.DrawOval(tr, FillS(gold ? LG(xx - rx, y - hc - ry, xx + rx, y - hc + ry, 0xFFFFF8D0, 0xFFE8B840, 0xFFB07C1E) : LG(xx - rx, y - hc - ry, xx + rx, y - hc + ry, 0xFFFFFFFF, 0xFFC0C6CE, 0xFF7A8088)));
                c.DrawOval(tr, Str(A(gold ? C(0xFF4A2E06) : C(0xFF2A2D32), .75f), .6f)); c.DrawOval(SKRect.Inflate(tr, -3.2f, -1.1f), Str(A(White, .55f), .5f));
            }
            float ty = y - hc; c.Save(); c.Translate(x + ox, ty); c.Scale(1, ry / rx); T(c, "N", 0, 8.5f, 24, Fonts.Exo, A(gold ? C(0xFF7A5210) : C(0xFF4A4F57), .8f), 0, null, null, false, true); c.Restore();
            Sparkle(c, x + ox - rx * .55f, ty - 2, 3 + 4 * MathF.Abs(MathF.Sin(Tm * 3 + seed)));
            T(c, num, x + 1.5f, ty - ry - 9, size, Fonts.NumberBold, White); T(c, lab, x, 295, 9.4f, Fonts.LabelBold, A(White, .5f));
        }
        Stack(s.HasLoad ? cx - 39 : cx, f, true, s.Main, s.HasTemp ? "TEMP" : "LOAD", 25, 3); if (s.HasLoad) Stack(cx + 40, s.Load / 100f, false, s.Load + "%", "LOAD", 20.5f, 40);
    }

    // 26 — Newton's cradle
    static void Cradle(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), top = 112, yb = 206, L = yb - top, r = 10.5f;
        c.DrawOval(new SKRect(cx - 80, 246, cx + 80, 274), Soft(A(Black, .9f), 5));
        using (var tp = Poly(Pt(cx - 66, 240), Pt(cx + 66, 240), Pt(cx + 76, 254), Pt(cx - 76, 254))) c.DrawPath(tp, FillS(LG(0, 240, 0, 254, 0xFF34373E, 0xFF15171A)));
        c.DrawRect(new SKRect(cx - 76, 254, cx + 76, 266), FillS(LG(0, 254, 0, 266, 0xFF1C1E22, 0xFF050506))); c.DrawLine(cx - 76, 254, cx + 76, 254, Str(A(White, .45f), .7f)); c.DrawLine(cx - 66, 240, cx + 66, 240, Str(A(White, .18f), .6f));
        void Arch(float ox, float oy, float al)
        {
            using var a = new SKPath(); a.MoveTo(cx - 56 + ox, 246 + oy); a.LineTo(cx - 56 + ox, top + 12 + oy); a.ArcTo(new SKRect(cx - 56 + ox, top + oy, cx - 32 + ox, top + 24 + oy), 180, 90, false); a.LineTo(cx + 44 + ox, top + oy); a.ArcTo(new SKRect(cx + 32 + ox, top + oy, cx + 56 + ox, top + 24 + oy), 270, 90, false); a.LineTo(cx + 56 + ox, 246 + oy);
            c.DrawPath(a, Str(A(Black, .8f * al), 5)); c.DrawPath(a, Str(A(C(0xFF9AA0A8), al), 3.6f)); c.DrawPath(a, Str(A(White, .85f * al), 1.1f));
        }
        Arch(7, -5, .45f);
        float sw = MathF.Sin(Tm * 3.6f), th = (10 + 12 * f) * PI / 180;
        for (int i = 0; i < 5; i++)
        {
            float x0 = cx + (i - 2) * 21, ang = 0; if (i == 0) ang = -th * Math.Max(0, sw); if (i == 4) ang = th * Math.Max(0, -sw);
            float bxx = x0 + L * MathF.Sin(ang), byy = top + L * MathF.Cos(ang);
            c.DrawOval(new SKRect(bxx - r, 242, bxx + r, 250), Soft(A(Black, .6f), 2.5f)); c.DrawOval(new SKRect(bxx - r, 241, bxx + r, 251), Soft(A(tc, .25f), 4, true));
            c.DrawLine(x0 + 7, top - 5, bxx, byy - r + 1, Str(A(White, .28f), .5f)); c.DrawLine(x0, top, bxx, byy - r + 1, Str(A(White, .6f), .6f));
            ChromeBall(c, bxx, byy, r, tc);
        }
        Arch(0, 0, 1);
        T(c, s.MainC, cx, 296, 23, Fonts.NumberBold, White);
    }
}
