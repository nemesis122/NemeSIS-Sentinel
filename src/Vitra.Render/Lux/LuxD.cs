#nullable disable
using SkiaSharp;
using static Vitra.Render.FrameKeep;
namespace Vitra.Render;

/// <summary>The Luxury 3D heroes: metal, stone, carbon and gold instead of glass.</summary>
internal static partial class Lux
{
    // 13 — skeleton watch movement with a tourbillon
    static void Tourbillon(SKCanvas c, Side s, float cx)
    {
        float cy = 172, R = 64, rp = R - 7; var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        c.DrawCircle(cx + 2, cy + 7, R, Soft(A(Black, .95f), 8));
        using (var tr = Arc(cx, cy, R + 5.5f, R + 5.5f, 135, 270)) c.DrawPath(tr, Str(C(0xFF1C1E22), 2.4f, true));
        using (var ar = Arc(cx, cy, R + 5.5f, R + 5.5f, 135, 270 * f)) { c.DrawPath(ar, SoftStr(A(tc, .9f), 3.5f, 3)); c.DrawPath(ar, Str(Mix(tc, White, .3f), 1.8f, true)); }
        c.DrawCircle(cx, cy, R, FillS(SW(cx, cy, -70, Steel))); c.DrawCircle(cx, cy, R, Str(A(Black, .6f), 1)); c.DrawCircle(cx, cy, R - 1.2f, Str(A(White, .5f), .8f));
        c.DrawCircle(cx, cy, R - 5, FillS(LG(0, cy - R, 0, cy + R, 0xFF15171B, 0xFF4A5058, 0xFFD8DCE2)));
        float tx = cx + 2, ty = cy + 24, tr0 = 25;
        c.Save(); using (var cp = CirclePath(cx, cy, rp)) c.ClipPath(cp, antialias: true);
        c.DrawCircle(cx, cy, rp, Fill(C(0xFF3A3F47)));
        c.Save(); c.RotateDegrees(-28, cx, cy); for (float x = cx - rp - 12; x < cx + rp + 12; x += 10) c.DrawRect(new SKRect(x, cy - rp - 12, x + 10, cy + rp + 12), FillS(LG(x, 0, x + 10, 0, 0xFF565C65, 0xFFC4CAD4, 0xFF4A5058))); c.Restore();
        c.DrawCircle(cx, cy, rp, FillS(RGc(cx, cy, rp, A(Black, 0), A(Black, .0f), A(Black, .45f))));
        c.DrawCircle(tx, ty, tr0 + 2.5f, Fill(C(0xFF07080A))); c.DrawCircle(tx, ty, tr0 + 2.5f, StrS(LG(0, ty - tr0, 0, ty + tr0, 0xFF000000, 0xFFF0F2F4), 1.3f));
        c.Restore();
        Gear(c, cx - 23, cy - 25, 23, 30, Tm * 22, Gold, 5); Gear(c, cx + 21, cy - 31, 15, 20, -Tm * 33.7f + 9, Gold, 4); Gear(c, cx + 40, cy - 6, 10, 14, Tm * 50, Steel, 3);
        foreach (var (jx, jy) in new[] { (cx - 44, cy + 14), (cx - 6, cy - 50), (cx + 44, cy + 22) }) { c.DrawCircle(jx, jy, 3.6f, FillS(SW(jx, jy, 20, Gold))); c.DrawCircle(jx, jy, 2.1f, FillS(RG(jx - .6f, jy - .6f, 2.6f, 0xFFFFB0C0, 0xFFD0143C, 0xFF5A0818))); }
        float osc = 150 * MathF.Sin(Tm * 6 + cx);
        using (var sp = new SKPath()) { for (float a = 0; a < 360 * 4.2f; a += 12) { var q = Pol(tx, ty, 2 + a / 360f * 3.3f, a + osc * .35f); if (a == 0) sp.MoveTo(q); else sp.LineTo(q); } c.DrawPath(sp, Str(C(0xFF5A8CFF), .7f)); }
        c.DrawCircle(tx + .8f, ty + 1.5f, tr0 - 4, Str(A(Black, .7f), 3.4f)); c.DrawCircle(tx, ty, tr0 - 4, StrS(SW(tx, ty, osc, Gold), 3.2f));
        for (int k = 0; k < 3; k++) c.DrawLine(Pol(tx, ty, 2, osc + k * 120), Pol(tx, ty, tr0 - 5, osc + k * 120), StrS(SW(tx, ty, osc, Gold), 1.7f));
        for (int k = 0; k < 4; k++) { var p = Pol(tx, ty, tr0 - 4, osc + 45 + k * 90); c.DrawCircle(p, 1.8f, Fill(C(0xFFFFF0B4))); }
        c.Save(); c.RotateDegrees(-22, tx, ty);
        c.DrawRoundRect(new SKRect(tx - tr0 - 7, ty - 2.2f, tx + tr0 + 7, ty + 5.2f), 3.5f, 3.5f, Soft(A(Black, .7f), 1.5f));
        c.DrawRoundRect(new SKRect(tx - tr0 - 7, ty - 3.4f, tx + tr0 + 7, ty + 3.4f), 3.4f, 3.4f, FillS(LG(0, ty - 3.4f, 0, ty + 3.4f, 0xFFFFFFFF, 0xFFA8AEB6, 0xFF4E545C)));
        foreach (float ex in new[] { tx - tr0 - 3, tx + tr0 + 3 }) { c.DrawCircle(ex, ty, 2.5f, FillS(RG(ex - .7f, ty - .7f, 3, 0xFF9ABCFF, 0xFF1A3CC0, 0xFF081440))); c.DrawLine(ex - 1.6f, ty, ex + 1.6f, ty, Str(A(Black, .7f), .7f)); }
        c.Restore();
        c.DrawCircle(tx, ty, 3.4f, FillS(SW(tx, ty, 0, Gold))); c.DrawCircle(tx, ty, 1.9f, FillS(RG(tx - .5f, ty - .5f, 2.4f, 0xFFFFB0C0, 0xFFD0143C, 0xFF5A0818)));
        Glare(c, cx, cy, rp, .15f);
        T(c, s.MainC, cx, 279, 26, Fonts.NumberBold, White); LoadLine(c, s, cx, 299);
    }

    // 14 — bank vault door
    static void Vault(SKCanvas c, Side s, float cx)
    {
        float cy = 186, R = 72, rD = R - 11; var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        c.DrawCircle(cx + 2, cy + 8, R, Soft(A(Black, .95f), 9));
        c.DrawCircle(cx, cy, R, FillS(SW(cx, cy, -70, Steel))); c.DrawCircle(cx, cy, R, Str(A(Black, .6f), 1)); c.DrawCircle(cx, cy, R, Fill(A(Black, .22f)));
        for (int k = 0; k < 12; k++) { var p = Pol(cx, cy, R - 5, k * 30 + 15); c.DrawCircle(p.X + .5f, p.Y + .9f, 3, Soft(A(Black, .8f), 1)); c.DrawCircle(p, 2.7f, FillS(RG(p.X - .8f, p.Y - .9f, 3.4f, 0xFFFFFFFF, 0xFF9AA0A8, 0xFF2A2D32))); }
        c.DrawCircle(cx, cy, rD + 1.6f, FillS(LG(0, cy - R, 0, cy + R, 0xFF000000, 0xFF1C1E22, 0xFFD8DCE2)));
        c.DrawCircle(cx, cy, rD, FillS(SW(cx, cy, -40, Steel))); c.DrawCircle(cx, cy, rD, Fill(A(C(0xFF14161A), .34f)));
        for (float q = 3; q < rD; q += 1.4f) c.DrawCircle(cx, cy, q, Str(A(Black, .07f), .4f));
        using (var tr = Arc(cx, cy, rD - 5, rD - 5, 135, 270)) c.DrawPath(tr, Str(C(0xFF050506), 3.4f, true));
        using (var ar = Arc(cx, cy, rD - 5, rD - 5, 135, 270 * f)) { c.DrawPath(ar, SoftStr(A(tc, .9f), 4, 3)); c.DrawPath(ar, Str(Mix(tc, White, .35f), 1.9f, true)); }
        c.DrawCircle(cx, cy, rD - 11, Str(A(Black, .5f), .8f)); c.DrawCircle(cx, cy, rD - 11.8f, Str(A(White, .35f), .6f));
        float rot = -90 + s.Load * 1.1f + Tm * 14, rw = 37;
        c.DrawCircle(cx + 2, cy + 5, rw, SoftStr(A(Black, .8f), 7, 3, false));
        for (int k = 0; k < 5; k++)
        {
            float a = rot + k * 72; c.Save(); c.RotateDegrees(a, cx, cy);
            c.DrawRect(new SKRect(cx + 22, cy - 2.8f, cx + rw + 10, cy + 2.8f), FillS(LG(0, cy - 2.8f, 0, cy + 2.8f, 0xFFFFFFFF, 0xFF9AA0A8, 0xFF3A3F46))); c.Restore();
        }
        c.DrawCircle(cx, cy, rw, StrS(SW(cx, cy, 30, Steel), 6)); c.DrawCircle(cx, cy, rw + 3, Str(A(Black, .5f), .6f)); c.DrawCircle(cx, cy, rw - 3, Str(A(Black, .5f), .6f)); c.DrawCircle(cx, cy, rw + 1.2f, StrS(LGc(0, cy - rw, 0, cy, A(White, .8f), A(White, 0)), .8f));
        for (int k = 0; k < 5; k++) { var p = Pol(cx, cy, rw + 11, rot + k * 72); c.DrawCircle(p.X + 1, p.Y + 2.5f, 6, Soft(A(Black, .8f), 2)); ChromeBall(c, p.X, p.Y, 6, tc); }
        c.DrawCircle(cx + 1, cy + 3, 25, Soft(A(Black, .8f), 3));
        c.DrawCircle(cx, cy, 24.5f, FillS(SW(cx, cy, -60, Steel))); c.DrawCircle(cx, cy, 22, FillS(RGP(cx - 6, cy - 8, 32, new uint[] { 0xFF3A3E46, 0xFF101114, 0xFF030304 }, new[] { 0f, .55f, 1f })));
        T(c, s.Main, cx + 2.5f, cy + 7.4f, 21, Fonts.NumberBold, White); Glare(c, cx, cy, 22, .2f);
        LoadLine(c, s, cx, cy + R + 23);
    }

    static void Bar(SKCanvas c, float x0, float x1, float yt, float yb, float ins, float dep, float lit)
    {
        using var fr = Poly(Pt(x0, yb), Pt(x1, yb), Pt(x1 - ins, yt), Pt(x0 + ins, yt)); using var tp = Poly(Pt(x0 + ins, yt), Pt(x1 - ins, yt), Pt(x1 - ins * 1.9f, yt - dep), Pt(x0 + ins * 1.9f, yt - dep));
        c.Save(); c.Translate(1.5f, 3); c.DrawPath(fr, Soft(A(Black, .8f), 3)); c.Restore();
        c.DrawPath(fr, FillS(LG(0, yt, 0, yb, 0xFF2A2210, 0xFF120E06))); c.DrawPath(tp, FillS(LG(0, yt - dep, 0, yt, 0xFF3A3018, 0xFF221A0A))); c.DrawPath(fr, Str(A(C(0xFFD2A038), .4f), .6f)); c.DrawPath(tp, Str(A(C(0xFFD2A038), .4f), .6f));
        if (lit <= 0) return;
        c.SaveLayer(K(new SKPaint { Color = White.WithAlpha((byte)(255 * lit)) }));
        c.DrawPath(fr, FillS(LGP(x0, yt, x1, yb, new uint[] { 0xFFFFE89A, 0xFFE2AE34, 0xFFFFD86A, 0xFFA87418 }, new[] { 0f, .45f, .6f, 1f }))); c.DrawPath(tp, FillS(LG(x0, 0, x1, 0, 0xFFFFF8D0, 0xFFF4C858, 0xFFFFF0B0)));
        c.DrawLine(x0 + ins, yt, x1 - ins, yt, Str(A(White, .85f), .8f)); c.DrawLine(x0 + ins, yt, x0, yb, Str(A(White, .5f), .7f)); c.DrawLine(x1 - ins, yt, x1, yb, Str(A(C(0xFF5A3A08), .7f), .8f)); c.DrawLine(x0, yb, x1, yb, Str(A(C(0xFF5A3A08), .8f), 1));
        c.Restore();
    }
    // 15 — gold bullion
    static void Bullion(SKCanvas c, Side s, float cx)
    {
        float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), fl = f * 6;
        c.DrawOval(new SKRect(cx - 84, 276, cx + 84, 304), Soft(A(C(0xFFFFC850), .22f), 9, true));
        var slots = new (float x, float y)[] { (cx - 48, 204), (cx, 204), (cx + 48, 204), (cx - 24, 170), (cx + 24, 170), (cx, 136) };
        for (int i = 0; i < 6; i++) Bar(c, slots[i].x - 22, slots[i].x + 22, slots[i].y, slots[i].y + 26, 4.5f, 6, Math.Clamp(fl - i, 0, 1));
        int top = Math.Clamp((int)MathF.Ceiling(fl) - 1, 0, 5); Sparkle(c, slots[top].x - 12, slots[top].y - 2, 4 + 5 * MathF.Abs(MathF.Sin(Tm * 3 + cx)));
        Bar(c, cx - 78, cx + 78, 244, 296, 11, 9, 1);
        Eng(c, s.Main, cx + 3, 277, 28, Fonts.NumberBold, C(0xFF5A3A08), A(C(0xFFFFF8D8), .9f));
        if (s.HasLoad) Eng(c, "LOAD  " + s.Load + " %", cx, 291, 9.4f, Fonts.LabelBold, A(C(0xFF5A3A08), .9f), A(C(0xFFFFF8D8), .7f));
        using (var bp = Poly(Pt(cx - 78, 296), Pt(cx + 78, 296), Pt(cx + 67, 244), Pt(cx - 67, 244))) Glint(c, bp, new SKRect(cx - 78, 244, cx + 78, 296), 2.8f, cx > 190 ? 1.2f : .1f, .35f);
    }

    static readonly uint[] Rose = { 0xFFFFE4D4, 0xFFD98C6A, 0xFFFFD0B8, 0xFF8A4A30, 0xFFFFDCC8, 0xFFC87A58, 0xFFFFD4BE, 0xFF904E34, 0xFFFFE4D4 };
    // 16 — rose-gold rings on piano black
    static void RoseRings(SKCanvas c, Side s, float cx)
    {
        float cy = 192; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        var pl = new SKRect(cx - 82, 96, cx + 82, 302);
        c.DrawRoundRect(pl, 10, 10, FillS(LG(pl.Left, pl.Top, pl.Right, pl.Bottom, 0xFF1C1D21, 0xFF070708, 0xFF0E0F11)));
        c.Save(); c.ClipRoundRect(new SKRoundRect(pl, 10), antialias: true);
        using (var g1 = Poly(Pt(pl.Left + 40, pl.Top), Pt(pl.Left + 84, pl.Top), Pt(pl.Left + 4, pl.Bottom), Pt(pl.Left - 40, pl.Bottom))) c.DrawPath(g1, Fill(A(White, .045f)));
        using (var g2 = Poly(Pt(pl.Left + 100, pl.Top), Pt(pl.Left + 110, pl.Top), Pt(pl.Left + 30, pl.Bottom), Pt(pl.Left + 20, pl.Bottom))) c.DrawPath(g2, Fill(A(White, .03f)));
        c.Restore(); c.DrawRoundRect(SKRect.Inflate(pl, -.5f, -.5f), 9.6f, 9.6f, StrS(LG(0, pl.Top, 0, pl.Bottom, 0x99FFD0B8, 0x22FFD0B8, 0x66C87A58), .8f));
        void Ring(float r, float w, float fr)
        {
            c.DrawCircle(cx, cy, r, Str(C(0xFF000000), w + 2.4f)); c.DrawCircle(cx, cy, r, StrS(LG(0, cy - r, 0, cy + r, 0xFF000000, 0xFF24262B), w)); c.DrawCircle(cx, cy, r + w / 2 + 1.2f, StrS(LGc(0, cy - r, 0, cy + r, A(White, 0), A(White, .22f)), .6f));
            if (fr <= .002f) return; float sw = 359.9f * Math.Min(fr, 1);
            using var a = Arc(cx, cy, r, r, -90, sw);
            c.Save(); c.Translate(1, 2.2f); c.DrawPath(a, SoftStr(A(Black, .8f), w, 2, false)); c.Restore();
            var pm = StrS(SW(cx, cy, -40, Rose), w); pm.StrokeCap = SKStrokeCap.Round; c.DrawPath(a, pm);
            using var hi = Arc(cx, cy, r - w * .2f, r - w * .2f, -90, sw); c.DrawPath(hi, Str(A(White, .75f), .9f, true));
            using var lo = Arc(cx, cy, r + w * .3f, r + w * .3f, -90, sw); c.DrawPath(lo, Str(A(C(0xFF4A2010), .55f), .8f, true));
            var e = Pol(cx, cy, r, -90 + sw); c.DrawCircle(e, w * .36f, FillS(RG(e.X - .6f, e.Y - .6f, w * .5f, 0xFFFFFFFF, 0xFFDDE6F4, 0xFF8A9AB8))); Sparkle(c, e.X, e.Y, w * (.7f + .5f * MathF.Abs(MathF.Sin(Tm * 3.3f + r))));
        }
        Ring(69, 8.5f, f); if (s.HasLoad) Ring(54.5f, 6.5f, s.Load / 100f);
        T(c, s.Main, cx + 3.5f, cy + 5, 31, Fonts.NumberBold, White);
        if (s.HasLoad) T(c, "LOAD  " + s.Load + " %", cx, cy + 24, 9.6f, Fonts.LabelBold, C(0xFFE8AE92));
    }

    // 17 — engine pistons, cut open
    static void Pistons(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        float xl = cx - 76, xr = cx + 6, yT = 102, yB = 286, bl = xl + 9, br = xr - 9, bx = (bl + br) / 2;
        float strokeA = MathF.Sin(Tm * 4 + cx) * 7 * (.4f + f), pc = 206 - 70 * f + strokeA;
        c.DrawRect(new SKRect(xl + 2, yT + 6, xr + 4, yB + 5), Soft(A(Black, .9f), 5));
        c.DrawRect(new SKRect(xl - 3, yT + 16, xr + 3, yB), FillS(LG(xl, 0, xr, 0, 0xFF2E3138, 0xFF1A1C20, 0xFF101114)));
        c.DrawRect(new SKRect(bl, yT + 16, br, yB), Fill(C(0xFF060708)));
        c.Save(); c.ClipRect(new SKRect(bl, yT + 16, br, yB), antialias: true);
        c.DrawRect(new SKRect(bl, yT + 16, br, pc), K(new SKPaint { Shader = RGc(bx, yT + 18, 90, Mix(tc, White, .6f), A(tc, .85f), A(tc, .15f + .5f * f)), IsAntialias = true }));
        // rod
        float crx = bx + 9 * MathF.Cos(Tm * 4 + cx), cry = yB + 6;
        using (var rod = Poly(Pt(bx - 4.5f, pc + 36), Pt(bx + 4.5f, pc + 36), Pt(crx + 7, cry), Pt(crx - 7, cry))) { c.DrawPath(rod, FillS(LG(bx - 7, 0, bx + 7, 0, 0xFF4E545C, 0xFFD8DCE2, 0xFF6A7078))); c.DrawLine(bx, pc + 44, crx, cry - 6, Str(A(Black, .35f), 2.4f)); }
        c.DrawCircle(crx, cry, 13, FillS(SW(crx, cry, 0, Steel))); c.DrawCircle(crx, cry, 6, Fill(C(0xFF0A0B0D)));
        // piston
        var pr = new SKRect(bl + .6f, pc, br - .6f, pc + 50);
        c.DrawRoundRect(pr, 2.5f, 2.5f, FillS(LGP(pr.Left, 0, pr.Right, 0, new uint[] { 0xFF7A8088, 0xFFF4F6F8, 0xFFC0C6CE, 0xFF8A9098, 0xFF5A6068 }, new[] { 0f, .25f, .55f, .85f, 1f })));
        c.DrawRect(new SKRect(pr.Left, pc, pr.Right, pc + 2), Fill(A(White, .8f)));
        for (int k = 0; k < 3; k++) { float gy = pc + 6 + k * 5.5f; c.DrawRect(new SKRect(pr.Left, gy, pr.Right, gy + 2), Fill(C(0xFF16181C))); c.DrawRect(new SKRect(pr.Left, gy + 2, pr.Right, gy + 2.7f), Fill(A(White, .6f))); }
        c.DrawCircle(bx, pc + 36, 8.5f, FillS(LG(0, pc + 28, 0, pc + 45, 0xFF3A3F46, 0xFFE8ECF0))); c.DrawCircle(bx, pc + 36, 6, FillS(SW(bx, pc + 36, 20, Steel))); c.DrawCircle(bx, pc + 36, 2.2f, Fill(C(0xFF16181C)));
        c.DrawRect(new SKRect(bl, yT + 16, br, yT + 26), FillS(LGc(0, yT + 16, 0, yT + 26, A(Black, .55f), A(Black, 0))));
        c.Restore();
        foreach (float wx in new[] { xl, xr - 9 }) c.DrawRect(new SKRect(wx, yT + 16, wx + 9, yB), FillS(LG(wx, 0, wx + 9, 0, 0xFF4E545C, 0xFFE4E8EC, 0xFF6A7078)));
        // head
        var hd = new SKRect(xl - 5, yT, xr + 5, yT + 17);
        c.DrawRoundRect(hd, 3, 3, FillS(LG(0, hd.Top, 0, hd.Bottom, 0xFF9AA0A8, 0xFF4A4F57, 0xFF1E2025))); c.DrawRoundRect(hd, 3, 3, Str(A(Black, .6f), .7f)); c.DrawLine(hd.Left + 3, hd.Top + 1, hd.Right - 3, hd.Top + 1, Str(A(White, .6f), .7f));
        for (float x = hd.Left + 8; x < hd.Right - 6; x += 7) if (MathF.Abs(x - bx) > 9) c.DrawLine(x, hd.Top + 4, x, hd.Bottom - 4, Str(A(Black, .5f), 1.6f));
        c.DrawRect(new SKRect(bx - 3.5f, yT - 9, bx + 3.5f, yT + 2), FillS(LG(bx - 3.5f, 0, bx + 3.5f, 0, 0xFFC8CCD4, 0xFFFFFFFF, 0xFF9AA0A8))); c.DrawRect(new SKRect(bx - 5.5f, yT - 1, bx + 5.5f, yT + 5), FillS(LG(0, yT - 1, 0, yT + 5, 0xFFE8ECF0, 0xFF5A6068)));
        c.DrawCircle(bx, yT + 19, 5 + 3 * f, Soft(A(Mix(tc, White, .7f), .9f), 3, true));
        SideText(c, s, cx + 49, tc);
    }

    // 18 — quartz crystals lit from inside
    static void Crystals(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), by = 262, pul = .85f + .15f * MathF.Sin(Tm * 2.6f + cx);
        c.DrawOval(new SKRect(cx - 78, by - 60, cx + 78, by + 26), Soft(A(tc, .42f * pul), 16, true));
        void Cr(float bx, float len, float w, float ang, float bright)
        {
            c.Save(); c.Translate(bx, by); c.RotateDegrees(ang); float l1 = len - w * .75f, ff = Math.Clamp(f * 1.05f, .05f, .95f);
            var quartz = C(0xFFCFD8E6);
            SKShader Sh(float lum, float al) => SKShader.CreateLinearGradient(Pt(0, 0), Pt(0, -len), new[] { A(Mix(tc, White, .55f * lum), 1), A(Mix(tc, White, .25f * lum), .95f), A(Mix(Mix(tc, quartz, .75f), Black, .35f * (1 - lum)), al), A(Mix(quartz, Black, .45f * (1 - lum)), al * .8f) }, new[] { 0f, ff * .8f, Math.Min(1, ff + .12f), 1f }, SKShaderTileMode.Clamp);
            using var L = Poly(Pt(-w / 2, 0), Pt(-w / 6, 0), Pt(-w / 6, -l1), Pt(0, -len), Pt(-w / 2, -l1)); using var M = Poly(Pt(-w / 6, 0), Pt(w / 6, 0), Pt(w / 6, -l1), Pt(0, -len), Pt(-w / 6, -l1)); using var Rr = Poly(Pt(w / 6, 0), Pt(w / 2, 0), Pt(w / 2, -l1), Pt(0, -len), Pt(w / 6, -l1));
            using var all = Poly(Pt(-w / 2, 0), Pt(w / 2, 0), Pt(w / 2, -l1), Pt(0, -len), Pt(-w / 2, -l1));
            c.DrawPath(all, Soft(A(tc, .5f * bright * pul), 5, true)); c.DrawPath(all, Fill(A(C(0xFF0A0C10), .8f)));
            c.DrawPath(L, FillS(Sh(.55f * bright, .6f))); c.DrawPath(M, FillS(Sh(1f * bright, .78f))); c.DrawPath(Rr, FillS(Sh(.2f * bright, .5f)));
            c.DrawPath(all, Str(A(White, .55f), .6f)); c.DrawLine(-w / 6, 0, -w / 6, -l1, Str(A(White, .5f), .5f)); c.DrawLine(w / 6, 0, w / 6, -l1, Str(A(White, .3f), .5f)); c.DrawLine(-w / 6, -l1, 0, -len, Str(A(White, .6f), .5f)); c.DrawLine(w / 6, -l1, 0, -len, Str(A(White, .4f), .5f));
            c.Restore();
        }
        Cr(cx - 46, 72, 19, -33, .8f); Cr(cx + 48, 80, 19, 31, .8f); Cr(cx, 152, 31, 1, 1); Cr(cx - 22, 110, 25, -15, .95f); Cr(cx + 25, 120, 25, 13, .95f); Cr(cx - 9, 54, 17, -7, 1); Cr(cx + 12, 46, 15, 11, 1);
        using (var rock = Poly(Pt(cx - 66, by + 12), Pt(cx - 54, by - 2), Pt(cx - 30, by - 6), Pt(cx - 8, by - 1), Pt(cx + 14, by - 7), Pt(cx + 40, by - 3), Pt(cx + 62, by + 3), Pt(cx + 68, by + 12)))
        { c.DrawPath(rock, FillS(LG(0, by - 7, 0, by + 12, 0xFF3A3D44, 0xFF0C0D10))); c.DrawPath(rock, Str(A(White, .25f), .6f)); c.DrawPath(rock, K(new SKPaint { Shader = LGc(0, by - 7, 0, by + 6, A(tc, .55f), A(tc, 0)), IsAntialias = true, BlendMode = SKBlendMode.Plus })); }
        Sparkle(c, cx + 1, by - 150, 3 + 5 * MathF.Abs(MathF.Sin(Tm * 2.8f + cx)));
        T(c, s.MainC, cx, 298, 23, Fonts.NumberBold, White);
    }

    // 19 — katana, drawn further the hotter it gets
    static void Katana(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), bx = cx - 52, ex = 16 + f * 86, y0 = 166, ym = y0 + ex;
        c.DrawRect(new SKRect(bx - 5, 104, bx + 11, 298), Soft(A(Black, .9f), 5));
        // handle
        var hr = new SKRect(bx - 6.5f, 100, bx + 6.5f, 153);
        c.DrawRoundRect(hr, 2, 2, Fill(C(0xFFE9E1C8))); c.Save(); c.ClipRoundRect(new SKRoundRect(hr, 2), antialias: true);
        for (float y = 94; y < 160; y += 10.5f)
        {
            using var d1 = Poly(Pt(bx - 7, y), Pt(bx - 7, y + 5.4f), Pt(bx + 7, y + 15.9f), Pt(bx + 7, y + 10.5f)); using var d2 = Poly(Pt(bx + 7, y), Pt(bx + 7, y + 5.4f), Pt(bx - 7, y + 15.9f), Pt(bx - 7, y + 10.5f));
            c.DrawPath(d1, FillS(LG(bx - 7, 0, bx + 7, 0, 0xFF24262C, 0xFF4A4E57, 0xFF15161A))); c.DrawPath(d2, FillS(LG(bx - 7, 0, bx + 7, 0, 0xFF15161A, 0xFF3C4048, 0xFF0C0D10))); c.DrawPath(d2, Str(A(Black, .5f), .5f));
        }
        c.DrawRect(hr, FillS(LGc(hr.Left, 0, hr.Right, 0, A(Black, .45f), A(Black, 0), A(Black, .55f)))); c.Restore();
        c.DrawCircle(bx, 127, 2.4f, FillS(SW(bx, 127, 0, Gold)));
        c.DrawRoundRect(new SKRect(bx - 7.5f, 94, bx + 7.5f, 102), 2.5f, 2.5f, FillS(LG(bx - 7.5f, 0, bx + 7.5f, 0, 0xFF8A5E14, 0xFFFFF0B4, 0xFFC8962C, 0xFF6A4410)));
        // guard and collar
        c.DrawOval(new SKRect(bx - 18, 151.5f, bx + 18, 162.5f), Soft(A(Black, .8f), 2));
        c.DrawOval(new SKRect(bx - 18, 150, bx + 18, 160), FillS(LG(bx - 18, 0, bx + 18, 0, 0xFF6A4410, 0xFFFFF0B4, 0xFFC8962C, 0xFFFFE08A, 0xFF5A3A0A))); c.DrawOval(new SKRect(bx - 18, 150, bx + 18, 160), Str(A(C(0xFF2A1C04), .7f), .6f)); c.DrawOval(new SKRect(bx - 14, 151.6f, bx + 14, 157.6f), Str(A(White, .45f), .5f));
        c.DrawRect(new SKRect(bx - 5.6f, 158, bx + 5.6f, y0), FillS(LG(bx - 5.6f, 0, bx + 5.6f, 0, 0xFF8A5E14, 0xFFFFF0B4, 0xFFC8962C)));
        // blade
        var bl = new SKRect(bx - 5, y0, bx + 5, ym + 3);
        c.DrawRect(new SKRect(bx + 3, y0, bx + 7, ym), Soft(A(tc, .9f), 4, true));
        c.DrawRect(bl, FillS(LGP(bl.Left, 0, bl.Right, 0, new uint[] { 0xFF6A7078, 0xFFDDE2E8, 0xFF9AA0A8, 0xFFC8CED6 }, new[] { 0f, .3f, .36f, 1f })));
        using (var hm = new SKPath()) { hm.MoveTo(bx + 5, y0); for (float y = y0; y <= ym + 3; y += 2) hm.LineTo(bx + 1.6f + 1.2f * MathF.Sin(y * .55f) + .6f * MathF.Sin(y * 1.3f), y); hm.LineTo(bx + 5, ym + 3); hm.Close(); c.DrawPath(hm, Fill(A(White, .8f))); }
        c.DrawLine(bx + 4.7f, y0, bx + 4.7f, ym, Str(White, .6f)); c.DrawRect(bl, K(new SKPaint { Shader = LGc(0, y0, 0, ym, A(tc, .0f), A(tc, .28f)), IsAntialias = true, BlendMode = SKBlendMode.Plus }));
        // scabbard
        var sr = new SKRect(bx - 7, ym, bx + 7, 294);
        c.DrawRoundRect(sr, 3, 3, FillS(LGP(sr.Left, 0, sr.Right, 0, new uint[] { 0xFF000000, 0xFF4A4E57, 0xFF0C0D10, 0xFF000000 }, new[] { 0f, .28f, .5f, 1f })));
        c.DrawRect(new SKRect(sr.Left, ym, sr.Right, ym + 4.5f), FillS(LG(sr.Left, 0, sr.Right, 0, 0xFF8A5E14, 0xFFFFF0B4, 0xFFC8962C, 0xFF6A4410)));
        if (ym + 26 < 284) { c.DrawRect(new SKRect(sr.Left - 1, ym + 20, sr.Right + 1, ym + 26), FillS(LG(sr.Left, 0, sr.Right, 0, 0xFF7A1410, 0xFFE84A3A, 0xFF8A1C14))); c.DrawCircle(sr.Right + 2, ym + 23, 2.6f, Fill(C(0xFFC8302A))); }
        c.DrawRoundRect(new SKRect(sr.Left, 286, sr.Right, 294), 3, 3, FillS(LG(sr.Left, 0, sr.Right, 0, 0xFF8A5E14, 0xFFFFF0B4, 0xFFC8962C, 0xFF6A4410)));
        SideText(c, s, cx + 26, tc);
    }
}
