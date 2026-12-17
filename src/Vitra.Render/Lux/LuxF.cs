#nullable disable
using SkiaSharp;
using static Vitra.Render.FrameKeep;
namespace Vitra.Render;

/// <summary>The Luxury 3D heroes: metal, stone, carbon and gold instead of glass.</summary>
internal static partial class Lux
{
    // 27 — glowing steel on the anvil
    static void Forge(SKCanvas c, Side s, float cx)
    {
        var bb = BB(s.TempF); float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), fl = .9f + .1f * MathF.Sin(Tm * 5 + cx);
        c.DrawOval(new SKRect(cx - 70, 280, cx + 70, 300), Soft(A(Black, .9f), 5));
        using (var an = new SKPath())
        {
            an.MoveTo(cx - 78, 224); an.QuadTo(cx - 56, 215, cx - 34, 214); an.LineTo(cx + 58, 214); an.LineTo(cx + 58, 227); an.LineTo(cx + 24, 231); an.QuadTo(cx + 12, 244, cx + 16, 258); an.LineTo(cx + 42, 270); an.LineTo(cx + 42, 288); an.LineTo(cx - 38, 288); an.LineTo(cx - 38, 270); an.LineTo(cx - 14, 258); an.QuadTo(cx - 10, 242, cx - 24, 233); an.LineTo(cx - 48, 231); an.QuadTo(cx - 66, 230, cx - 78, 224); an.Close();
            c.DrawPath(an, FillS(LGP(0, 214, 0, 288, new uint[] { 0xFF6A7078, 0xFF2A2D32, 0xFF101114, 0xFF1C1E22 }, new[] { 0f, .25f, .7f, 1f })));
            c.DrawPath(an, FillS(LGc(cx - 78, 0, cx + 58, 0, A(White, .16f), A(White, 0), A(Black, .3f))));
            c.Save(); c.ClipPath(an, antialias: true); c.DrawOval(new SKRect(cx - 60, 204, cx + 64, 250), K(new SKPaint { Shader = RGc(cx + 2, 214, 62, A(bb, .85f * f * fl), A(bb, .25f * f), A(bb, 0)), IsAntialias = true, BlendMode = SKBlendMode.Plus })); c.Restore();
            c.DrawPath(an, Str(A(Black, .7f), .8f)); c.DrawLine(cx - 34, 214.5f, cx + 58, 214.5f, Str(A(White, .6f), .8f)); c.DrawLine(cx - 38, 270.5f, cx + 42, 270.5f, Str(A(White, .22f), .6f));
        }
        float x0 = cx - 36, x1 = cx + 36, yt = 198, yb = 213, dx = 12, dy = -7;
        c.DrawRect(new SKRect(x0 - 6, yt - 12, x1 + dx + 6, yb + 6), Soft(A(bb, .85f * f * fl), 12, true));
        using (var tp = Poly(Pt(x0, yt), Pt(x0 + dx, yt + dy), Pt(x1 + dx, yt + dy), Pt(x1, yt))) c.DrawPath(tp, FillS(LGc(x0, 0, x1, 0, Mix(bb, White, .5f * f), Mix(bb, White, .25f * f))));
        using (var sd = Poly(Pt(x1, yt), Pt(x1 + dx, yt + dy), Pt(x1 + dx, yb + dy), Pt(x1, yb))) c.DrawPath(sd, Fill(Mix(bb, Black, .4f)));
        c.DrawRect(new SKRect(x0, yt, x1, yb), FillS(LGc(0, yt, 0, yb, Mix(bb, White, .3f * f), bb, Mix(bb, Black, .3f))));
        for (int k = 0; k < 9; k++) { float sx = x0 + 4 + Hash(k + (int)cx) * (x1 - x0 - 10), sy = yt + 2 + Hash(k + 30) * (yb - yt - 5); c.DrawOval(new SKRect(sx, sy, sx + 3 + 4 * Hash(k + 60), sy + 1.6f), Fill(A(Black, .28f))); }
        c.DrawLine(x0, yt, x1, yt, Str(A(White, .5f * f + .15f), .7f));
        for (int k = 0; k < 12 && Sparks; k++) { float pp = (Tq * (.7f + .5f * Hash(k + 3)) + Hash(k + 11)) % 1, ex = cx + (Hash(k + 50) - .5f) * 80 + 14 * pp * (Hash(k + 90) - .5f), ey = yt - 4 - pp * 50, al = (1 - pp) * f; c.DrawCircle(ex, ey, 1.8f, Soft(A(bb, al), 1.6f, true)); c.DrawCircle(ex, ey, .7f, Fill(A(Mix(bb, White, .7f), al))); }
        var nc = Mix(Mix(bb, C(0xFFFF7A30), .3f), White, .45f);
        TGlow(c, s.Main, cx + 4, 172, 38, Fonts.NumberBold, bb, 8, .9f * (f + .2f)); T(c, s.Main, cx + 4, 172, 38, Fonts.NumberBold, nc);
        LoadLine(c, s, cx, 303);
    }

    // 28 — burnt titanium exhaust tips
    static void Exhaust(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float cy = 184, ox = cx + 12, rx = 56, ry = 64, f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), fl = .85f + .15f * MathF.Sin(Tm * 6 + cx);
        c.DrawOval(new SKRect(ox - rx, cy - ry + 10, ox + rx + 6, cy + ry + 12), Soft(A(Black, .9f), 8));
        using (var body = new SKPath()) { body.MoveTo(ox, cy - ry); body.LineTo(cx - 84, cy - ry + 12); body.LineTo(cx - 84, cy + ry - 12); body.LineTo(ox, cy + ry); body.ArcTo(new SKRect(ox - rx, cy - ry, ox + rx, cy + ry), 90, -180, false); body.Close();
            c.DrawPath(body, FillS(LGP(0, cy - ry, 0, cy + ry, new uint[] { 0xFF7A8088, 0xFFF0F2F4, 0xFFA8AEB6, 0xFF3A3F46, 0xFF15171A, 0xFF6A7078 }, new[] { 0f, .16f, .34f, .66f, .9f, 1f })));
            c.Save(); c.ClipPath(body, antialias: true);
            c.DrawRect(new SKRect(cx - 90, cy - ry, ox + rx, cy + ry), K(new SKPaint { Shader = LGP(cx - 70, 0, ox + 30, 0, new uint[] { 0x00C8962C, 0x99E0A040, 0xAAB03CC0, 0xBB3A5CFF, 0x9930C0E0 }, new[] { 0f, .32f, .55f, .78f, 1f }), BlendMode = SKBlendMode.Overlay }));
            c.DrawRect(new SKRect(cx - 90, cy - ry, ox + rx, cy + ry), K(new SKPaint { Shader = LGP(cx - 70, 0, ox + 30, 0, new uint[] { 0x00C8962C, 0x55E0A040, 0x66B03CC0, 0x773A5CFF, 0x5530C0E0 }, new[] { 0f, .32f, .55f, .78f, 1f }) }));
            c.DrawRect(new SKRect(cx - 90, cy - ry, cx - 50, cy + ry), FillS(LGc(cx - 88, 0, cx - 50, 0, A(Black, .95f), A(Black, 0))));
            for (float y = cy - ry; y < cy + ry; y += .9f) c.DrawLine(cx - 90, y, ox + rx, y, Str(A(Hash((int)(y * 7)) > .5f ? White : Black, .05f), .5f));
            c.Restore(); }
        var rim = new SKRect(ox - rx, cy - ry, ox + rx, cy + ry);
        c.DrawOval(rim, FillS(SW(ox, cy, -80, new uint[] { 0xFF3A5CFF, 0xFFB03CC0, 0xFFE0A040, 0xFFE8ECF0, 0xFF30C0E0, 0xFF3A5CFF, 0xFF8A3CC8, 0xFFE0A040, 0xFF3A5CFF }))); c.DrawOval(rim, Fill(A(C(0xFF20242C), .22f)));
        c.DrawOval(rim, Str(A(Black, .6f), .8f)); c.DrawOval(SKRect.Inflate(rim, -1.3f, -1.3f), StrS(LGc(0, cy - ry, 0, cy + ry, A(White, .85f), A(White, 0), A(White, .25f)), .9f));
        var inn = SKRect.Inflate(rim, -6.5f, -6.5f);
        c.DrawOval(inn, FillS(LG(0, cy - ry, 0, cy + ry, 0xFF000000, 0xFF0C0D10))); c.DrawOval(inn, FillS(LGc(inn.Left, 0, inn.Right, 0, A(Mix(tc, White, .2f), .15f + .55f * f), A(tc, .08f), A(Black, 0))));
        c.Save(); using (var ip = new SKPath()) { ip.AddOval(inn); c.ClipPath(ip, antialias: true); }
        for (int k = 1; k <= 3; k++) c.DrawOval(new SKRect(inn.Left - k * 9, inn.Top + k * 7, inn.Right - k * 15, inn.Bottom - k * 7), Str(A(White, .07f), .7f));
        c.DrawOval(new SKRect(ox - 48, cy - 40, ox + 14, cy + 40), K(new SKPaint { Shader = RGc(ox - 16, cy, 42, A(Mix(tc, White, .65f), (.3f + .7f * f) * fl), A(tc, (.25f + .6f * f) * fl), A(tc, 0)), IsAntialias = true, BlendMode = SKBlendMode.Plus }));
        c.Restore();
        TOut(c, s.Main, ox + 4, cy + 9.5f, 27, Fonts.NumberBold, A(Black, .7f), 3.4f); T(c, s.Main, ox + 4, cy + 9.5f, 27, Fonts.NumberBold, White);
        LoadLine(c, s, cx, cy + ry + 30);
    }

    // 29 — bare silicon die, isometric
    static void Die(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), my = 238, pu = .8f + .2f * MathF.Sin(Tm * 3 + cx);
        SKPoint[] Dia(float y, float hw, float hh) => new[] { Pt(cx, y - hh), Pt(cx + hw, y), Pt(cx, y + hh), Pt(cx - hw, y) };
        void Box(float y, float hw, float hh, float th, SKShader top, uint l0, uint l1, uint r0, uint r1)
        {
            var d = Dia(y, hw, hh);
            using var lf = Poly(d[3], d[2], Pt(d[2].X, d[2].Y + th), Pt(d[3].X, d[3].Y + th)); using var rf = Poly(d[2], d[1], Pt(d[1].X, d[1].Y + th), Pt(d[2].X, d[2].Y + th)); using var tp = Poly(d);
            c.DrawPath(lf, FillS(LG(0, y, 0, y + hh + th, l0, l1))); c.DrawPath(rf, FillS(LG(0, y, 0, y + hh + th, r0, r1))); c.DrawPath(tp, FillS(top)); c.DrawPath(tp, Str(A(White, .28f), .6f));
        }
        c.DrawOval(new SKRect(cx - 78, my + 16, cx + 78, my + 58), Soft(A(Black, .9f), 6)); c.DrawOval(new SKRect(cx - 70, my + 14, cx + 70, my + 54), Soft(A(tc, .25f * pu), 9, true));
        Box(my, 74, 37, 7, LG(cx - 74, my, cx + 74, my, 0xFF1A4634, 0xFF0C2018, 0xFF143828), 0xFF0E2A1E, 0xFF040C08, 0xFF081A12, 0xFF020604);
        for (int k = 0; k < 12; k++) { float u = (k + .5f) / 12f; var a = Pt(cx - 74 + 74 * u, my + 37 * u); c.DrawLine(a.X + .8f, a.Y + 2, a.X + .8f, a.Y + 6, Str(C(0xFFE8B840), 1.6f)); var b = Pt(cx + 74 * u, my + 37 - 37 * u); c.DrawLine(b.X + .8f, b.Y + 2, b.X + .8f, b.Y + 6, Str(C(0xFFA87A1C), 1.6f)); }
        c.Save(); using (var cl = Poly(Dia(my, 72, 36))) c.ClipPath(cl, antialias: true);
        for (int k = -9; k <= 9; k++) { float o = k * 8; c.DrawLine(cx + o - 74, my + o * .5f + 37 - 74, cx + o + 74, my + o * .5f + 37, Str(A(C(0xFFE8B840), k % 3 == 0 ? .34f : .13f), .6f)); c.DrawLine(cx + o + 74, my - o * .5f - 37 + 0, cx + o - 74, my - o * .5f + 37, Str(A(C(0xFFE8B840), k % 3 == 0 ? .2f : .08f), .5f)); }
        c.Restore();
        foreach (var (ux, uy) in new[] { (-46f, 0f), (46f, 0f), (0f, 24f), (0f, -24f) }) { var q = Dia(my + uy - 2, 6, 3); using var cp = Poly(q); using var cs = Poly(q[3], q[2], q[1], Pt(q[1].X, q[1].Y + 3), Pt(q[2].X, q[2].Y + 3), Pt(q[3].X, q[3].Y + 3)); c.Save(); c.Translate(ux, 0); c.DrawPath(cs, Fill(C(0xFF6A5A3A))); c.DrawPath(cp, Fill(C(0xFFC8B48A))); c.Restore(); }
        float dy0 = my - 6;
        c.DrawOval(new SKRect(cx - 44, dy0 - 16, cx + 44, dy0 + 26), Soft(A(tc, (.35f + .5f * f) * pu), 9, true));
        Box(dy0, 36, 18, 5, LG(cx - 36, dy0 - 10, cx + 36, dy0 + 10, 0xFF5A32A8, 0xFF2A6AC8, 0xFF30C0A8, 0xFFE0B040), 0xFF3A3F46, 0xFF15171A, 0xFF22252A, 0xFF08090A);
        c.Save(); using (var cl2 = Poly(Dia(dy0, 36, 18))) { c.ClipPath(cl2, antialias: true); for (int k = -8; k <= 8; k++) { float o = k * 4.5f; c.DrawLine(cx + o - 36, dy0 + o * .5f - 18, cx + o + 36, dy0 + o * .5f + 18, Str(A(White, .16f), .4f)); c.DrawLine(cx + o + 36, dy0 - o * .5f - 18, cx + o - 36, dy0 - o * .5f + 18, Str(A(Black, .2f), .4f)); }
            c.DrawRect(new SKRect(cx - 36, dy0 - 18, cx + 36, dy0 + 18), K(new SKPaint { Color = A(tc, (.25f + .55f * f) * pu), BlendMode = SKBlendMode.Plus })); }
        c.Restore();
        using (var cone = Poly(Pt(cx - 30, dy0), Pt(cx + 30, dy0), Pt(cx + 44, 126), Pt(cx - 44, 126))) c.DrawPath(cone, K(new SKPaint { Shader = LGc(0, dy0, 0, 126, A(tc, .30f * pu), A(tc, .03f)), IsAntialias = true, BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }));
        Rise(c, cx, dy0 - 4, 130, 70, tc, 8, .7f, 17 + (int)cx);
        TGlow(c, s.Main, cx + 4, 166, 38, Fonts.NumberBold, tc, 7, .9f); T(c, s.Main, cx + 4, 166, 38, Fonts.NumberBold, Mix(tc, White, .7f));
        if (s.HasLoad) T(c, "LOAD  " + s.Load + " %", cx, 186, 10.8f, Fonts.LabelBold, A(White, .7f));
    }

    // 30 — brass astrolabe, night-blue enamel
    static void Astrolabe(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float cy = 194, R = 68, f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), ang = 135 + 270 * f, ri = R - 13;
        c.DrawCircle(cx, cy - R - 8, 7, StrS(SW(cx, cy - R - 8, 20, Gold), 2.8f)); c.DrawCircle(cx, cy - R - 8, 8.6f, Str(A(Black, .5f), .5f));
        using (var th = Poly(Pt(cx - 9, cy - R + 3), Pt(cx - 5, cy - R - 3), Pt(cx + 5, cy - R - 3), Pt(cx + 9, cy - R + 3))) c.DrawPath(th, FillS(LG(cx - 9, 0, cx + 9, 0, 0xFF8A5E14, 0xFFFFF0B4, 0xFFB8842A)));
        c.DrawCircle(cx + 2, cy + 8, R, Soft(A(Black, .95f), 9));
        c.DrawCircle(cx, cy, R, FillS(SW(cx, cy, -70, Gold))); c.DrawCircle(cx, cy, R, Str(A(C(0xFF2A1C04), .8f), 1)); c.DrawCircle(cx, cy, R - 1.2f, Str(A(White, .55f), .7f));
        for (int i = 0; i < 72; i++) { float a = i * 5; bool mj = i % 6 == 0; c.DrawLine(Pol(cx, cy, R - 2.5f, a), Pol(cx, cy, R - (mj ? 9.5f : 6), a), Str(A(C(0xFF3A2606), mj ? .9f : .6f), mj ? 1.1f : .6f)); }
        c.DrawCircle(cx, cy, ri + 1.3f, FillS(LG(0, cy - R, 0, cy + R, 0xFF2A1C04, 0xFFFFF0B4)));
        c.DrawCircle(cx, cy, ri, FillS(RGP(cx, cy - 8, ri * 1.2f, new uint[] { 0xFF1E3270, 0xFF0C163A, 0xFF050A1C }, new[] { 0f, .6f, 1f })));
        for (int k = 0; k < 26; k++) { var p = Pol(cx, cy, 28 + Hash(k) * (ri - 31), Hash(k + 40) * 360); float tw = .4f + .6f * MathF.Abs(MathF.Sin(Tm * 2 + k)); c.DrawCircle(p, .5f + Hash(k + 80), Fill(A(C(0xFFFFE9A0), tw))); }
        c.DrawCircle(cx, cy, 44, Str(A(C(0xFFE0B040), .4f), .6f)); c.DrawCircle(cx, cy, 34, Str(A(C(0xFFE0B040), .3f), .5f));
        using (var tr = Arc(cx, cy, ri - 2.5f, ri - 2.5f, 135, 270 * f)) { c.DrawPath(tr, SoftStr(A(tc, .9f), 3.5f, 3)); c.DrawPath(tr, Str(Mix(tc, White, .3f), 1.7f, true)); }
        // rete
        float rr = Tm * 8 + s.Load; c.Save(); c.RotateDegrees(rr, cx, cy);
        c.DrawCircle(cx, cy - 9, 36, Str(A(Black, .6f), 3.4f)); c.DrawCircle(cx, cy - 9, 36, StrS(SW(cx, cy - 9, 30, Gold), 2.4f));
        for (int k = 0; k < 7; k++) { float a = k * 51.4f + 12; var b0 = Pol(cx, cy - 9, 36, a - 7); var b1 = Pol(cx, cy - 9, 36, a + 7); var tip = Pol(cx, cy - 9, 36 + 9 + 5 * Hash(k), a + 14); using var thn = new SKPath(); thn.MoveTo(b0); thn.QuadTo(Pol(cx, cy - 9, 42, a + 2), tip); thn.QuadTo(Pol(cx, cy - 9, 39, a + 9), b1); thn.Close(); c.DrawPath(thn, FillS(SW(cx, cy, a, Gold))); c.DrawPath(thn, Str(A(C(0xFF2A1C04), .6f), .4f)); }
        c.Restore();
        // alidade
        c.Save(); c.RotateDegrees(ang, cx, cy);
        c.DrawRect(new SKRect(cx - ri + 1, cy - 1.8f + 2, cx + ri - 1, cy + 1.8f + 2), Soft(A(Black, .55f), 1.5f));
        c.DrawRect(new SKRect(cx - ri + 1, cy - 1.8f, cx + ri - 1, cy + 1.8f), FillS(LG(0, cy - 1.8f, 0, cy + 1.8f, 0xFFFFF6CC, 0xFFD2A038, 0xFF7A5210)));
        using (var ptr = Poly(Pt(cx + ri - 12, cy - 5), Pt(cx + ri + 9, cy), Pt(cx + ri - 12, cy + 5))) { c.DrawPath(ptr, FillS(LG(0, cy - 5, 0, cy + 5, 0xFFFFF6CC, 0xFFC8962C, 0xFF6A4410))); c.DrawPath(ptr, Str(A(C(0xFF2A1C04), .7f), .5f)); }
        c.Restore();
        c.DrawCircle(cx + 1, cy + 2.5f, 25, Soft(A(Black, .8f), 3));
        c.DrawCircle(cx, cy, 25, FillS(SW(cx, cy, 30, Gold))); c.DrawCircle(cx, cy, 22.4f, FillS(RGP(cx - 5, cy - 7, 30, new uint[] { 0xFF2A428A, 0xFF0E1A44, 0xFF050A1C }, new[] { 0f, .6f, 1f })));
        T(c, s.Main, cx + 2.7f, cy + 8.6f, 21.5f, Fonts.NumberBold, A(Black, .8f), 0, null, null, false); T(c, s.Main, cx + 2.2f, cy + 7.6f, 21.5f, Fonts.NumberBold, White, 0, LG(0, cy - 9, 0, cy + 8, 0xFFFFF8D8, 0xFFF0C050, 0xFFC08C28));
        Glare(c, cx, cy, 22.4f, .2f);
        LoadLine(c, s, cx, cy + R + 21);
    }

    // 31 — anodised titanium honeycomb
    static void Honeycomb(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float cy = 188, sz = 16.6f, f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), fl = f * 18;
        var ring = new List<(int q, int r)>(); int[,] dir = { { 1, 0 }, { 0, 1 }, { -1, 1 }, { -1, 0 }, { 0, -1 }, { 1, -1 } };
        foreach (int rad in new[] { 2 }) { int q = 0, r = -rad; ring.Add((q, r)); for (int d = 0; d < 6; d++) for (int st = 0; st < rad; st++) { q += dir[(d + 0) % 6, 0]; r += dir[(d + 0) % 6, 1]; if (ring.Count < 6 * rad) ring.Add((q, r)); } }
        var cells = new List<SKPoint>(); foreach (var (q, r) in ring) cells.Add(Pt(cx + sz * 1.732f * (q + r / 2f), cy + sz * 1.5f * r));
        c.DrawCircle(cx, cy, 70, Soft(A(tc, .22f), 16, true));
        int n = cells.Count; fl = f * n;
        for (int i = 0; i < n; i++)
        {
            var p = cells[i]; float amt = Math.Clamp(fl - i, 0, 1), wv = .8f + .2f * MathF.Sin(Tm * 4 - i * .6f);
            using var o = Hex(p.X, p.Y, sz - 1.1f); using var inn = Hex(p.X, p.Y, sz - 4.2f);
            c.Save(); c.Translate(1, 2.2f); c.DrawPath(o, Soft(A(Black, .8f), 2)); c.Restore();
            c.DrawPath(o, FillS(SW(p.X, p.Y, 0, new uint[] { 0xFF2A2D32, 0xFF15171A, 0xFF4A4F57, 0xFFD8DCE2, 0xFFF4F6F8, 0xFF8A9098, 0xFF2A2D32 })));
            c.DrawPath(inn, FillS(LG(p.X - sz, p.Y - sz, p.X + sz, p.Y + sz, 0xFF4A4F57, 0xFF22252A, 0xFF15171A)));
            if (amt > 0) { var hc = Mix(tc, i % 3 == 0 ? C(0xFF6A4CFF) : i % 3 == 1 ? C(0xFFFFC040) : tc, .22f); c.DrawPath(o, Soft(A(tc, .6f * amt * wv), 4, true)); c.DrawPath(inn, FillS(LGc(p.X - sz, p.Y - sz, p.X + sz, p.Y + sz, A(Mix(hc, White, .55f), amt), A(hc, amt), A(Mix(hc, Black, .35f), amt)))); c.DrawPath(inn, Str(A(White, .5f * amt), .5f)); }
            c.DrawPath(o, Str(A(Black, .7f), .6f));
        }
        using (var bo = Hex(cx, cy, 36.5f, 0)) using (var bi = Hex(cx, cy, 32, 0))
        {
            c.Save(); c.Translate(1.5f, 3); c.DrawPath(bo, Soft(A(Black, .85f), 3)); c.Restore();
            c.DrawPath(bo, FillS(SW(cx, cy, 0, new uint[] { 0xFF2A2D32, 0xFF15171A, 0xFF4A4F57, 0xFFD8DCE2, 0xFFF4F6F8, 0xFF8A9098, 0xFF2A2D32 }))); c.DrawPath(bo, Str(A(Black, .7f), .7f));
            c.DrawPath(bi, FillS(RGP(cx - 8, cy - 12, 46, new uint[] { 0xFF30333A, 0xFF101114, 0xFF030304 }, new[] { 0f, .55f, 1f }))); c.DrawPath(bi, SoftStr(A(tc, .7f), 2, 2)); c.DrawPath(bi, Str(A(Mix(tc, White, .3f), .9f), .9f));
        }
        T(c, s.Main, cx + 3.2f, cy + 9.4f, 27, Fonts.NumberBold, White);
        LoadLine(c, s, cx, 284);
    }

    // 32 — aircraft throttle quadrant
    static void Throttle(SKCanvas c, Side s, float cx, int idx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        var pl = new SKRect(cx - 82, 96, cx + 82, 304);
        c.DrawRoundRect(new SKRect(pl.Left + 2, pl.Top + 4, pl.Right + 2, pl.Bottom + 4), 8, 8, Soft(A(Black, .9f), 5));
        c.DrawRoundRect(pl, 8, 8, FillS(LG(0, pl.Top, 0, pl.Bottom, 0xFF383B42, 0xFF1E2025, 0xFF14161A))); Brushed(c, pl, 8, 41 + idx, .09f);
        c.DrawRoundRect(SKRect.Inflate(pl, -.7f, -.7f), 7.4f, 7.4f, StrS(LG(0, pl.Top, 0, pl.Bottom, 0x99FFFFFF, 0x00FFFFFF, 0xCC000000), 1.2f));
        Screw(c, pl.Left + 10, pl.Top + 10, 3, Steel, 15); Screw(c, pl.Right - 10, pl.Top + 10, 3, Steel, 80); Screw(c, pl.Left + 10, pl.Bottom - 10, 3, Steel, 130); Screw(c, pl.Right - 10, pl.Bottom - 10, 3, Steel, 55);
        for (int k = 0; k < (s.HasLoad ? 2 : 1); k++)
        {
            float lx = (s.HasLoad ? cx - 39 + k * 78 : cx), val = k == 0 ? f : s.Load / 100f, y0 = 242, y1 = 124, ky = y0 - val * (y0 - y1) + (k == 1 ? 1.2f * MathF.Sin(Tm * 3) : 0); var col = k == 0 ? tc : C(0xFF3ED6A0);
            var slot = new SKRect(lx - 5.5f, y1 - 10, lx + 5.5f, y0 + 10);
            c.DrawRoundRect(SKRect.Inflate(slot, 1.4f, 1.4f), 7, 7, FillS(LG(0, slot.Top, 0, slot.Bottom, 0xFF000000, 0xFF8A9098))); c.DrawRoundRect(slot, 5.5f, 5.5f, Fill(C(0xFF030304)));
            for (int i = 0; i <= 10; i++) { float ty = y0 - i * (y0 - y1) / 10f; bool on = i / 10f <= val + .001f, mj = i % 5 == 0; c.DrawLine(lx - 12 - (mj ? 9 : 5), ty, lx - 12, ty, Str(on ? col : A(White, .32f), mj ? 1.5f : .9f)); if (on) c.DrawLine(lx - 12 - (mj ? 9 : 5), ty, lx - 12, ty, SoftStr(A(col, .6f), 2, 1.5f)); }
            c.DrawLine(lx, y0 + 5, lx, ky, SoftStr(A(col, .8f), 4, 3)); c.DrawLine(lx, y0 + 5, lx, ky, Str(Mix(col, White, .3f), 2.2f, true));
            c.DrawRect(new SKRect(lx - 3, ky, lx + 3, ky + 18), FillS(LG(lx - 3, 0, lx + 3, 0, 0xFF5A6068, 0xFFF4F6F8, 0xFF6A7078)));
            var kn = new SKRect(lx - 21, ky - 13, lx + 21, ky + 8);
            c.DrawRoundRect(new SKRect(kn.Left + 2, kn.Top + 5, kn.Right + 3, kn.Bottom + 7), 8, 8, Soft(A(Black, .85f), 4));
            c.DrawRoundRect(new SKRect(kn.Left, kn.Top + 4, kn.Right, kn.Bottom + 4), 8, 8, Fill(k == 0 ? C(0xFF6A7078) : C(0xFF000000)));
            c.DrawRoundRect(kn, 8, 8, FillS(k == 0 ? LGP(0, kn.Top, 0, kn.Bottom, new uint[] { 0xFFFFFFFF, 0xFFE4E8EC, 0xFFAAB0B8 }, new[] { 0f, .5f, 1f }) : LGP(0, kn.Top, 0, kn.Bottom, new uint[] { 0xFF6A7078, 0xFF26282D, 0xFF0A0B0D }, new[] { 0f, .4f, 1f })));
            c.DrawRoundRect(SKRect.Inflate(kn, -.6f, -.6f), 7.6f, 7.6f, StrS(LGc(0, kn.Top, 0, kn.Bottom, A(White, .9f), A(White, 0)), .8f));
            for (int g = -2; g <= 2; g++) { c.DrawLine(lx + g * 6, kn.Top + 4.5f, lx + g * 6, kn.Bottom - 4.5f, Str(A(Black, k == 0 ? .28f : .7f), 1.3f, true)); c.DrawLine(lx + g * 6 + 1, kn.Top + 4.5f, lx + g * 6 + 1, kn.Bottom - 4.5f, Str(A(White, k == 0 ? .7f : .12f), .5f)); }
            T(c, k == 0 && s.HasTemp ? "TEMP" : "LOAD", lx, 268, 9.4f, Fonts.LabelBold, A(White, .5f));
            T(c, k == 0 ? s.Main : s.Load + "%", lx + (k == 0 ? 2 : 0), 291, 21.5f, Fonts.NumberBold, White);
        }
    }
}
