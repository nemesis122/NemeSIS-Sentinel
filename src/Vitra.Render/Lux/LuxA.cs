#nullable disable
using SkiaSharp;
namespace Vitra.Render;

/// <summary>The Luxury 3D heroes: metal, stone, carbon and gold instead of glass.</summary>
internal static partial class Lux
{
    // 1 — luxury chronograph: steel bezel, sunburst dial, gold hand, big-date window
    static void Chrono(SKCanvas c, Side s, float cx)
    {
        float cy = 196, R = 71, rd = R - 12.5f; var tc = s.Tc;
        float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), ang = 135 + 270 * f;
        c.DrawCircle(cx + 2, cy + 8, R, Soft(A(Black, .95f), 9));
        var cr = new SKRect(cx + R - 3, cy - 8, cx + R + 9, cy + 8);
        c.DrawRoundRect(cr, 2.5f, 2.5f, FillS(LG(0, cr.Top, 0, cr.Bottom, 0xFFF4F6F8, 0xFF9AA0A8, 0xFF3A3F46)));
        for (float y = cr.Top + 2; y < cr.Bottom - 1; y += 2.4f) c.DrawLine(cr.Left + 3, y, cr.Right - 1, y, Str(A(Black, .45f), .8f));
        foreach (int sg in new[] { -1, 1 }) { c.Save(); c.RotateDegrees(sg * 33, cx, cy); c.DrawRoundRect(new SKRect(cx + R - 2, cy - 5, cx + R + 6.5f, cy + 5), 2, 2, FillS(LG(0, cy - 5, 0, cy + 5, 0xFFE8ECF0, 0xFF6A7078, 0xFF2A2E34))); c.Restore(); }
        c.DrawCircle(cx, cy, R, FillS(SW(cx, cy, -70, Steel)));
        c.DrawCircle(cx, cy, R, Str(A(Black, .6f), 1)); c.DrawCircle(cx, cy, R - 1.2f, Str(A(White, .5f), .8f));
        for (int i = 0; i < 60; i++) { float a = i * 6; bool mj = i % 5 == 0; c.DrawLine(Pol(cx, cy, R - 3, a), Pol(cx, cy, R - (mj ? 8 : 5.5f), a), Str(A(C(0xFF14161A), mj ? .85f : .5f), mj ? 1.3f : .7f)); }
        c.DrawCircle(cx, cy, R - 10, FillS(LG(0, cy - R, 0, cy + R, 0xFF15171B, 0xFF4A5058, 0xFFD8DCE2)));
        c.DrawCircle(cx, cy, rd, FillS(RG(cx, cy - 10, rd * 1.15f, 0xFF1E2A3E, 0xFF0C111A, 0xFF04060A)));
        var sb = new uint[73]; for (int i = 0; i < 73; i++) sb[i] = i % 2 == 0 ? 0x1CFFFFFFu : 0x00FFFFFFu;
        c.DrawCircle(cx, cy, rd, FillS(SW(cx, cy, Tm * 14, sb)));
        for (int i = 0; i <= 40; i++) { float a = 135 + i * 6.75f; bool mj = i % 5 == 0; c.DrawLine(Pol(cx, cy, rd - 2, a), Pol(cx, cy, rd - (mj ? 7 : 4.5f), a), Str(A(White, mj ? .95f : .45f), mj ? 1.2f : .7f)); }
        for (int i = 0; i <= 8; i++)
        {
            float a = 135 + i * 33.75f; c.Save(); c.RotateDegrees(a, cx, cy);
            c.DrawRoundRect(new SKRect(cx + rd - 20, cy - 1.7f, cx + rd - 11, cy + 1.7f), .8f, .8f, FillS(LG(0, cy - 1.7f, 0, cy + 1.7f, 0xFFFFF6CC, 0xFFD2A038, 0xFF7A5210))); c.Restore();
        }
        using (var arc = Arc(cx, cy, rd - 9.2f, rd - 9.2f, 135, 270 * f)) { c.DrawPath(arc, SoftStr(A(tc, .8f), 3, 3)); c.DrawPath(arc, Str(tc, 1.8f, true)); }
        // load sub-dial at 9 o'clock
        float sx = cx - 25, sy = cy, sr = 12;
        c.DrawCircle(sx, sy, sr + 1.2f, FillS(LG(0, sy - sr, 0, sy + sr, 0xFF000000, 0xFF6A7078)));
        c.DrawCircle(sx, sy, sr, FillS(RG(sx, sy, sr, 0xFF0A0D12, 0xFF172030)));
        for (float q = 3; q < sr; q += 2) c.DrawCircle(sx, sy, q, Str(A(White, .07f), .5f));
        for (int i = 0; i <= 10; i++) { float a = 135 + i * 27; c.DrawLine(Pol(sx, sy, sr - 1, a), Pol(sx, sy, sr - (i % 5 == 0 ? 4 : 2.5f), a), Str(A(White, .85f), .7f)); }
        float la = 135 + 270 * s.Load / 100f + 5 * MathF.Sin(Tm * 3.1f + cx); c.DrawLine(Pol(sx, sy, -3, la), Pol(sx, sy, sr - 2.5f, la), Str(C(0xFFFF4A3A), 1.2f, true)); c.DrawCircle(sx, sy, 1.6f, Fill(C(0xFFE8ECF0)));
        if (s.HasTemp) T(c, "°C", cx + 27, cy + 4, 10.5f, Fonts.LabelBold, C(0xFFE0B040));
        // big-date window
        var wr = new SKRect(cx - 21, cy + 14, cx + 21, cy + 39);
        c.DrawRoundRect(SKRect.Inflate(wr, 1.7f, 1.7f), 3, 3, FillS(LG(0, wr.Top, 0, wr.Bottom, 0xFFFFF2C0, 0xFFC8962C, 0xFF7A5210)));
        c.DrawRoundRect(wr, 2, 2, FillS(LG(0, wr.Top, 0, wr.Bottom, 0xFF000000, 0xFF141922)));
        T(c, s.Main, cx + 2, wr.Bottom - 5.2f, 22, Fonts.NumberBold, White);
        // dauphine hand
        void Hand(float ox, float oy, bool shadow)
        {
            c.Save(); c.Translate(ox, oy); c.RotateDegrees(ang, cx, cy);
            using var l = Poly(Pt(cx - 11, cy), Pt(cx, cy - 3.3f), Pt(cx + rd - 12, cy)); using var r = Poly(Pt(cx - 11, cy), Pt(cx, cy + 3.3f), Pt(cx + rd - 12, cy));
            if (shadow) { c.DrawPath(l, Soft(A(Black, .7f), 1.6f)); c.DrawPath(r, Soft(A(Black, .7f), 1.6f)); }
            else { c.DrawPath(l, Fill(C(0xFFFFF0B8))); c.DrawPath(r, Fill(C(0xFFB07C1E))); }
            c.Restore();
        }
        Hand(1.5f, 3, true); Hand(0, 0, false);
        float sa = -90 + Tm * 36 + (cx > 190 ? 140 : 0);
        c.DrawLine(Pol(cx + 1, cy + 2.5f, -13, sa), Pol(cx + 1, cy + 2.5f, rd - 5, sa), Str(A(Black, .5f), 1.1f));
        c.DrawLine(Pol(cx, cy, -13, sa), Pol(cx, cy, rd - 5, sa), Str(C(0xFFFF4A3A), 1, true)); c.DrawCircle(Pol(cx, cy, -9, sa), 2, Fill(C(0xFFFF4A3A)));
        c.DrawCircle(cx, cy, 4.2f, FillS(SW(cx, cy, 30, Gold))); c.DrawCircle(cx, cy, 4.2f, Str(A(Black, .5f), .6f)); c.DrawCircle(cx, cy, 1.4f, Fill(C(0xFF2A1C04)));
        Glare(c, cx, cy, rd);
        using (var dp = CirclePath(cx, cy, rd)) Glint(c, dp, new SKRect(cx - rd, cy - rd, cx + rd, cy + rd), 2.6f, cx > 190 ? 1.1f : .2f, .30f);
    }

    // 2 — hi-fi amplifier: champagne faceplate, warm back-lit VU meters
    static void HiFi(SKCanvas c, Side[] sd, float[] cxs)
    {
        var plate = new SKRect(cxs[0] - 81.5f, 93, cxs[^1] + 81.5f, 303);
        c.DrawRoundRect(new SKRect(plate.Left + 2, 97, plate.Right + 2, 308), 6, 6, Soft(A(Black, .9f), 5));
        c.DrawRoundRect(plate, 6, 6, FillS(LG(0, plate.Top, 0, plate.Bottom, 0xFFEADDBA, 0xFFCFBD90, 0xFFB29D6C, 0xFFC7B483)));
        Brushed(c, plate, 6, 11, .16f);
        c.DrawRoundRect(SKRect.Inflate(plate, -.7f, -.7f), 5.5f, 5.5f, StrS(LG(0, plate.Top, 0, plate.Bottom, 0xDDFFFFFF, 0x00FFFFFF, 0xAA000000), 1.3f));
        Screw(c, plate.Left + 9, 102, 3.3f, Steel, 10); Screw(c, plate.Right - 9, 102, 3.3f, Steel, 70); Screw(c, plate.Left + 9, 294, 3.3f, Steel, 120); Screw(c, plate.Right - 9, 294, 3.3f, Steel, 40);
        for (int q = 1; q < cxs.Length; q++) { float dvx = (cxs[q - 1] + cxs[q]) / 2; c.DrawLine(dvx, 108, dvx, 288, Str(A(Black, .35f), 1)); c.DrawLine(dvx + 1, 108, dvx + 1, 288, Str(A(White, .4f), .8f)); }
        for (int i = 0; i < sd.Length; i++)
        {
            var s = sd[i]; float cx = cxs[i]; var w = new SKRect(cx - 68, 106, cx + 68, 198);
            c.DrawRoundRect(SKRect.Inflate(w, 4.5f, 4.5f), 5, 5, FillS(LG(0, w.Top - 4, 0, w.Bottom + 4, 0xFF34363A, 0xFF0A0A0C)));
            c.DrawRoundRect(SKRect.Inflate(w, 4.5f, 4.5f), 5, 5, StrS(LG(0, w.Top - 4, 0, w.Bottom + 4, 0xBB000000, 0xCCFFFFFF), 1));
            c.Save(); c.ClipRoundRect(new SKRoundRect(w, 2.5f), antialias: true);
            c.DrawRect(w, FillS(RG(cx, w.Bottom + 8, 150, 0xFFFFF8DA, 0xFFF8DC92, 0xFFCE9440))); float hot = Hot(s); c.DrawRect(w, Fill(A(C(0xFFFF2A08), .42f * hot))); c.DrawRect(w, Fill(A(White, .05f + .05f * MathF.Sin(Tm * 2.4f + i))));
            float px = cx, py = w.Bottom + 22, r = 92; float AofT(float t) => 230 + Math.Clamp((t - 20) / 80f, -0.02f, 1.03f) * 80;
            using (var a1 = Arc(px, py, r, r, AofT(20), AofT(84) - AofT(20))) c.DrawPath(a1, Str(C(0xFF1A1408), 1.3f));
            using (var a2 = Arc(px, py, r + 1.2f, r + 1.2f, AofT(84), AofT(100) - AofT(84))) c.DrawPath(a2, Str(C(0xFFD02414), 3.6f));
            for (int t = 20; t <= 100; t += 4) { bool mj = (t - 20) % 20 == 0; c.DrawLine(Pol(px, py, r, AofT(t)), Pol(px, py, r - (mj ? 9 : 5), AofT(t)), Str(t >= 84 ? C(0xFFD02414) : C(0xFF1A1408), mj ? 1.5f : .8f)); }
            for (int t = 20; t <= 100; t += 20) { var p = Pol(px, py, r - 18, AofT(t)); T(c, t.ToString(), p.X, p.Y + 3.2f, 9.2f, Fonts.LabelBold, t >= 100 ? C(0xFFD02414) : C(0xFF1A1408)); }
            T(c, "°C", w.Left + 13, w.Bottom - 8, 10.5f, Fonts.LabelBold, A(C(0xFF1A1408), .8f));
            float na = AofT(s.TempF + 1.5f * MathF.Sin(Tm * 6 + i * 2) * MathF.Sin(Tm * 1.7f + i));
            c.DrawLine(Pol(px + 2.5f, py + 2, 30, na), Pol(px + 2.5f, py + 2, r - 3, na), Str(A(Black, .22f), 1.6f));
            c.DrawLine(Pol(px, py, 20, na), Pol(px, py, r - 3, na), Str(C(0xFF140E04), 1.4f, true));
            c.DrawCircle(cx, w.Bottom + 6, 17, FillS(RG(cx - 4, w.Bottom - 6, 22, 0xFF4A4C50, 0xFF101012, 0xFF000000)));
            { float lx = w.Right - 11, ly = w.Bottom - 11; bool on = hot > .25f; c.DrawCircle(lx, ly, 4.2f, Fill(C(0xFF1A1408)));
              if (on) { c.DrawCircle(lx, ly, 7, Soft(A(C(0xFFFF2A10), .9f), 4, true)); c.DrawCircle(lx, ly, 3.2f, Fill(C(0xFFFF6A50))); } else c.DrawCircle(lx, ly, 3.2f, Fill(C(0xFF5A1408))); }
            c.DrawRect(w, FillS(LGc(0, w.Top, 0, w.Top + 14, A(Black, .4f), A(Black, 0))));
            using (var g = Poly(Pt(w.Left, w.Top), Pt(w.Left + 70, w.Top), Pt(w.Left + 26, w.Bottom), Pt(w.Left, w.Bottom))) c.DrawPath(g, FillS(LGc(w.Left, 0, w.Left + 70, 0, A(White, .22f), A(White, .02f))));
            c.Restore();
            using (var wp = RectPath(w, 2.5f)) Glint(c, wp, w, 3.1f, i * 1.3f + .6f, .28f);
            Eng(c, s.MainC, cx, 241, 30, Fonts.NumberBold, C(0xFF241C0C), A(White, .65f));
            if (!s.HasLoad) continue;
            SmallKnob(c, cx - 44, 272, 13.5f, 135 + 270 * s.Load / 100f);
            Eng(c, "LOAD", cx - 22, 268, 9.6f, Fonts.LabelBold, A(C(0xFF241C0C), .8f), A(White, .5f), -1);
            Eng(c, s.Load + " %", cx - 22, 284, 15.5f, Fonts.NumberBold, C(0xFF241C0C), A(White, .6f), -1);
        }
    }
    static void SmallKnob(SKCanvas c, float x, float y, float r, float deg)
    {
        c.DrawCircle(x + 1.5f, y + 3.5f, r, Soft(A(Black, .75f), 3));
        c.DrawCircle(x, y + 1.6f, r, FillS(LG(x - r, 0, x + r, 0, 0xFF2A2D32, 0xFF8A9098, 0xFF2A2D32)));
        c.DrawCircle(x, y, r, FillS(SW(x, y, -60, Steel))); c.DrawCircle(x, y, r, Str(A(Black, .5f), .7f)); c.DrawCircle(x, y, r - 1.2f, Str(A(White, .6f), .6f));
        c.DrawLine(Pol(x, y, r * .35f, deg), Pol(x, y, r - 2.5f, deg), Str(C(0xFF16181C), 2, true));
    }

    static SKShader Carbon()
    {
        var bm = new SKBitmap(32, 32); using var k = new SKCanvas(bm);
        for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
            {
                var r = new SKRect(i * 16, j * 16, i * 16 + 16, j * 16 + 16); bool h = (i + j) % 2 == 0;
                k.DrawRect(r, FillS(h ? LG(r.Left, 0, r.Right, 0, 0xFF0B0C0E, 0xFF3C4047, 0xFF0B0C0E) : LG(0, r.Top, 0, r.Bottom, 0xFF060708, 0xFF202327, 0xFF060708)));
                for (int q = 3; q < 16; q += 4) { if (h) k.DrawLine(r.Left, r.Top + q, r.Right, r.Top + q, Str(A(Black, .35f), 1)); else k.DrawLine(r.Left + q, r.Top, r.Left + q, r.Bottom, Str(A(Black, .35f), 1)); }
            }
        return SKShader.CreateBitmap(bm, SKShaderTileMode.Repeat, SKShaderTileMode.Repeat, SKMatrix.CreateScale(.2f, .2f));
    }
    // 3 — supercar cockpit on carbon fibre
    static void Cockpit(SKCanvas c, Side s, float cx)
    {
        float cy = 198, R = 70, rf = R - 8; var red = C(0xFFFF3B30);
        c.DrawCircle(cx + 2, cy + 8, R, Soft(A(Black, .95f), 9));
        c.DrawCircle(cx, cy, R, FillS(SW(cx, cy, -60, Steel))); c.DrawCircle(cx, cy, R, Str(A(Black, .6f), 1));
        c.DrawCircle(cx, cy, R - 4.5f, FillS(LG(0, cy - R, 0, cy + R, 0xFF020203, 0xFF1A1C20, 0xFF4A4F57)));
        c.DrawCircle(cx, cy, rf, FillS(RG(cx, cy, rf, 0xFF191B20, 0xFF0C0D10, 0xFF000000)));
        float AofV(float v) => 140 + v * 2.6f;
        for (int i = 0; i <= 50; i++) { float a = 140 + i * 5.2f; bool mj = i % 5 == 0; var col = i >= 43 ? red : White; c.DrawLine(Pol(cx, cy, rf - 2, a), Pol(cx, cy, rf - (mj ? 9 : 5), a), Str(A(col, mj ? 1 : .6f), mj ? 1.6f : .8f)); }
        for (int v = 20; v <= 80; v += 20) { var p = Pol(cx, cy, rf - 17.5f, AofV(v)); T(c, v.ToString(), p.X, p.Y + 3.3f, 9.4f, Fonts.LabelBold, v >= 90 ? red : A(White, .92f)); }
        float hot = Hot(s), fl = hot > .6f ? .55f + .45f * MathF.Sin(Tm * 7) : 0;
        using (var rz = Arc(cx, cy, rf - 1.2f, rf - 1.2f, AofV(85), 15 * 2.6f)) { c.DrawPath(rz, SoftStr(A(red, .6f + .4f * fl), 3 + 4 * fl, 2.5f + 3 * fl)); c.DrawPath(rz, Str(red, 2.4f)); }
        for (int k = 0; k < 7; k++)
        {
            var p = Pol(cx, cy, rf - 29, 222 + k * 16); float thr = 56 + k * 5; bool on = s.TempF >= thr; var lc = k < 3 ? C(0xFF3EE07A) : k < 5 ? C(0xFFFFC737) : red;
            if (hot > .6f) on = fl > .5f; if (hot > .6f) lc = red;
            c.DrawCircle(p, 2.9f, Fill(C(0xFF050506)));
            if (on) { c.DrawCircle(p, 4.5f, Soft(A(lc, .9f), 3, true)); c.DrawCircle(p, 2.2f, Fill(Mix(lc, White, .35f))); } else c.DrawCircle(p, 2.2f, Fill(Mix(lc, Black, .8f)));
        }
        T(c, s.Main, cx + 2, cy + 44, 23, Fonts.NumberBold, White);
        float na = AofV(s.TempF);
        void Needle(float ox, float oy, bool sh)
        {
            c.Save(); c.Translate(ox, oy); c.RotateDegrees(na, cx, cy);
            using var n = Poly(Pt(cx - 13, cy - 2.6f), Pt(cx + rf - 9, cy - .6f), Pt(cx + rf - 9, cy + .6f), Pt(cx - 13, cy + 2.6f));
            if (sh) c.DrawPath(n, Soft(A(Black, .8f), 2)); else { c.DrawPath(n, Soft(A(red, .55f), 3, true)); c.DrawPath(n, FillS(LG(0, cy - 2.6f, 0, cy + 2.6f, 0xFFFF8A7A, 0xFFFF3B30, 0xFF9A140C))); }
            c.Restore();
        }
        float trl = Math.Clamp(s.Vel * 2.6f * .11f, -38, 38);
        for (int k = 1; k <= 9; k++) { float ga = na - trl * k / 9f; c.DrawLine(Pol(cx, cy, 12, ga), Pol(cx, cy, rf - 9, ga), Str(A(red, .30f * (1 - k / 10f) * Math.Min(1, MathF.Abs(trl) / 6f)), 2.2f, true)); }
        Needle(2, 4, true); Needle(0, 0, false);
        c.DrawCircle(cx + 1, cy + 2, 9.5f, Soft(A(Black, .8f), 2)); c.DrawCircle(cx, cy, 9, FillS(SW(cx, cy, -60, Steel))); c.DrawCircle(cx, cy, 5.2f, FillS(RG(cx - 1.5f, cy - 1.5f, 6, 0xFF4A4F57, 0xFF08090A)));
        Glare(c, cx, cy, rf, .15f);
    }

    // 4 — machined aluminium knobs with an LED ring
    static void Knobs(SKCanvas c, Side s, float cx)
    {
        float cy = 192; var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        int n = 31; for (int i = 0; i < n; i++)
        {
            float a = 135 + i * 9f; var p = Pol(cx, cy, 71, a); bool on = i <= f * (n - 1) + .001f;
            float ph = (Tm * 11) % (n + 10), cm = MathF.Exp(-MathF.Abs(i - ph) / 2.2f), hp = Hot(s) * (.5f + .5f * MathF.Sin(Tm * 5));
            if (on) { c.DrawCircle(p, 3.6f + 2.5f * cm + 2 * hp, Soft(A(tc, .85f), 3.5f + 2 * cm, true)); c.DrawCircle(p, 2.3f + .8f * cm, Fill(Mix(tc, White, .4f + .55f * cm))); }
            else { c.DrawCircle(p, 2.1f, Fill(C(0xFF1C1E22))); c.DrawCircle(p, 2.1f, Str(A(White, .1f), .6f)); }
        }
        float R = 57, deg = 135 + 270 * f;
        c.DrawCircle(cx + 5, cy + 11, R, Soft(A(Black, .95f), 9));
        c.DrawCircle(cx, cy + 5, R, FillS(LG(cx - R, 0, cx + R, 0, 0xFF16181B, 0xFF6A7078, 0xFF24272B, 0xFF7A8088, 0xFF0C0D0F)));
        c.DrawCircle(cx, cy, R, Fill(C(0xFF3A3E45)));
        for (int i = 0; i < 90; i++) { float a = i * 4, lum = .5f + .5f * Cos(a - 225); c.DrawLine(Pol(cx, cy, R - 7.5f, a), Pol(cx, cy, R - .5f, a), Str(i % 2 == 0 ? A(White, .2f + .7f * lum) : A(Black, .8f), 1.3f)); }
        c.DrawCircle(cx, cy, R, Str(A(Black, .7f), 1));
        c.DrawCircle(cx, cy, R - 8, FillS(LG(cx - R * .7f, cy - R * .7f, cx + R * .7f, cy + R * .7f, 0xFFFFFFFF, 0xFF8A9098, 0xFF22252A)));
        c.DrawCircle(cx, cy, R - 10.5f, FillS(SW(cx, cy, -55, Steel)));
        for (float q = 3; q < R - 11; q += 1.5f) c.DrawCircle(cx, cy, q, Str(A(Black, .07f), .4f));
        var p0 = Pol(cx, cy, R - 24, deg); var p1 = Pol(cx, cy, R - 13, deg);
        c.DrawLine(p0, p1, Str(C(0xFF121417), 3.6f, true)); c.DrawLine(p0, p1, SoftStr(A(tc, .9f), 3, 1.5f)); c.DrawLine(p0, p1, Str(Mix(tc, White, .25f), 1.7f, true));
        Eng(c, s.Main, cx + 3, cy + 10, 28, Fonts.NumberBold, C(0xFF121417), A(White, .9f));
        LoadLine(c, s, cx, cy + 84);
    }
}
