#nullable disable
using SkiaSharp;
using static Vitra.Render.FrameKeep;
namespace Vitra.Render;

/// <summary>The Luxury 3D heroes: metal, stone, carbon and gold instead of glass.</summary>
internal static partial class Lux
{
    // 5 — polished obsidian slabs with a light seam
    static void Monolith(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        float x0 = cx - 46, x1 = cx + 28, yt = 106, yb = 286, dx = 18, dy = -9, mx = (x0 + x1) / 2 + 3, br = .78f + .22f * MathF.Sin(Tm * 2.4f + cx * .02f) + .5f * Hot(s);
        c.DrawOval(new SKRect(cx - 86, 96, cx + 86, 304), FillS(RGc(cx, 200, 104, A(tc, .30f * br), A(tc, .10f * br), A(tc, 0))));
        c.DrawOval(new SKRect(cx - 74, yb - 6, cx + 74, yb + 12), Soft(A(tc, .45f * br), 7, true));
        using (var side = Poly(Pt(x1, yt), Pt(x1 + dx, yt + dy), Pt(x1 + dx, yb + dy), Pt(x1, yb))) { c.DrawPath(side, FillS(LG(0, yt, 0, yb, 0xFF0E0F12, 0xFF020203))); c.DrawPath(side, FillS(LGc(x1, 0, x1 + dx, 0, A(tc, .0f), A(tc, .16f)))); }
        using (var top = Poly(Pt(x0, yt), Pt(x0 + dx, yt + dy), Pt(x1 + dx, yt + dy), Pt(x1, yt))) c.DrawPath(top, FillS(LG(x0, yt + dy, x1 + dx, yt, 0xFF4A4F58, 0xFF1E2025)));
        var fr = new SKRect(x0, yt, x1, yb);
        c.DrawRect(fr, FillS(LG(x0, yt, x1, yb, 0xFF1E2026, 0xFF0B0C0E, 0xFF040405)));
        c.Save(); c.ClipRect(fr, antialias: true);
        using (var g1 = Poly(Pt(x0 + 30, yt), Pt(x0 + 52, yt), Pt(x0 - 10, yb), Pt(x0 - 32, yb))) c.DrawPath(g1, Fill(A(White, .07f)));
        using (var g2 = Poly(Pt(x0 + 62, yt), Pt(x0 + 68, yt), Pt(x0 + 6, yb), Pt(x0, yb))) c.DrawPath(g2, Fill(A(White, .045f)));
        c.DrawRect(new SKRect(x0, yt, x1, yt + 46), FillS(LGc(0, yt, 0, yt + 46, A(White, .10f), A(White, 0))));
        c.DrawRect(new SKRect(x0, yb - 50, x1, yb), FillS(LGc(0, yb - 50, 0, yb, A(tc, 0), A(tc, .16f))));
        c.Restore();
        c.DrawLine(x0, yt, x1, yt, Str(A(White, .55f), .8f)); c.DrawLine(x1, yt, x1, yb, Str(A(White, .28f), .7f)); c.DrawLine(x0, yt, x0, yb, Str(A(White, .12f), .7f));
        c.DrawLine(x0 + dx, yt + dy, x1 + dx, yt + dy, Str(A(White, .2f), .6f));
        float sx = x0 + 9, s0 = yb - 9, s1 = yt + 11, sl = s0 - (s0 - s1) * f;
        c.DrawLine(sx, s0, sx, s1, Str(C(0xFF000000), 3.6f, true)); c.DrawLine(sx + .9f, s0, sx + .9f, s1, Str(A(White, .07f), .6f));
        c.DrawLine(sx, s0, sx, sl, SoftStr(A(tc, .9f), 5, 4)); c.DrawLine(sx, s0, sx, sl, Str(Mix(tc, White, .45f), 2, true));
        for (int k = 0; k < 2; k++) { float pp = ((Tm * .9f + k * .5f + cx * .003f) % 1), pyy = s0 - (s0 - sl) * pp; c.DrawCircle(sx, pyy, 4.5f, Soft(A(Mix(tc, White, .5f), .95f * MathF.Sin(PI * pp)), 3, true)); c.DrawCircle(sx, pyy, 1.3f, Fill(A(White, MathF.Sin(PI * pp)))); }
        using (var fp = RectPath(fr)) Glint(c, fp, fr, 2.9f, cx > 190 ? 1.4f : .3f, .16f);
        TGlow(c, s.Main, mx + 3, 192, 33, Fonts.NumberBold, tc, 7, .95f); T(c, s.Main, mx + 3, 192, 33, Fonts.NumberBold, Mix(tc, White, .6f));
        if (s.HasLoad) { T(c, "LOAD", mx + 2, 221, 9.4f, Fonts.LabelBold, A(White, .5f)); T(c, s.Load + " %", mx + 2, 240, 15.5f, Fonts.NumberBold, A(White, .88f)); }
        c.DrawRect(new SKRect(x0, yb, x1, yb + 18), FillS(LGc(0, yb, 0, yb + 18, A(White, .08f), A(White, 0))));
    }

    static void Marble(SKCanvas c, SKRect r, int seed)
    {
        c.DrawRect(r, FillS(LG(r.Left, r.Top, r.Right, r.Bottom, 0xFF121317, 0xFF08090A, 0xFF101114)));
        var rnd = new Random(seed);
        void Vein(float x, float y, float th, int steps, float w, SKColor col, float blur, int depth)
        {
            using var p = new SKPath(); p.MoveTo(x, y);
            for (int i = 0; i < steps; i++)
            {
                th += (float)(rnd.NextDouble() - .5) * .7f; x += MathF.Cos(th) * 7; y += MathF.Sin(th) * 7; p.LineTo(x, y);
                if (depth > 0 && rnd.NextDouble() < .07) Vein(x, y, th + (rnd.NextDouble() < .5 ? .7f : -.7f), steps / 3, w * .6f, col, blur, depth - 1);
            }
            var pt = blur > 0 ? SoftStr(col, w, blur, false) : Str(col, w, true); pt.StrokeJoin = SKStrokeJoin.Round; c.DrawPath(p, pt);
        }
        for (int i = 0; i < 7; i++) Vein(r.Left + (float)rnd.NextDouble() * r.Width, r.Top - 5, 1.2f + (float)rnd.NextDouble() * .8f, 60, 9 + (float)rnd.NextDouble() * 12, A(White, .05f), 7, 0);
        for (int i = 0; i < 9; i++) Vein(r.Left + (float)rnd.NextDouble() * r.Width, r.Top - 5, 1.0f + (float)rnd.NextDouble() * 1.1f, 60, .7f, A(White, .22f), .5f, 1);
        for (int i = 0; i < 5; i++) { float x = r.Left + (float)rnd.NextDouble() * r.Width, th = 1.0f + (float)rnd.NextDouble() * 1.1f; var st = rnd; Vein(x, r.Top - 5, th, 60, .9f, A(C(0xFFE6B84A), .75f), 0, 1); }
    }
    // 6 — art deco: black marble, gold sunburst
    static void Deco(SKCanvas c, Side s, float cx)
    {
        float by = 274, sy = 1.78f; int n = 9; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1); float fl = f * n, shm = 170 + ((Tm * 120 + (cx > 190 ? 90 : 0)) % 330);
        c.DrawOval(new SKRect(cx - 84, by - 160, cx + 84, by + 30), Soft(A(Black, .6f), 14));
        c.Save(); c.Translate(cx, by); c.Scale(1, sy);
        for (int i = 0; i < n; i++)
        {
            float a0 = 270 + (180 + i * 180f / n + 1.4f - 270) * Unfold, a1 = 270 + (180 + (i + 1) * 180f / n - 1.4f - 270) * Unfold, ro = i % 2 == 0 ? 82 : 71, ri = 35;
            using var w = new SKPath(); w.ArcTo(new SKRect(-ro, -ro, ro, ro), a0, a1 - a0, true); w.ArcTo(new SKRect(-ri, -ri, ri, ri), a1, a0 - a1, false); w.Close();
            float amt = Math.Clamp(fl - i, 0, 1);
            c.DrawPath(w, FillS(LG(0, -ro, 0, 0, 0xFF1C170C, 0xFF0C0A06))); c.DrawPath(w, Str(A(C(0xFFD2A038), .55f), .7f));
            if (amt > 0)
            {
                c.SaveLayer(K(new SKPaint { Color = White.WithAlpha((byte)(255 * amt)) }));
                c.DrawPath(w, Soft(A(C(0xFFFFC850), .35f), 5, true));
                c.DrawPath(w, FillS(RGP(0, 0, ro, new uint[] { 0xFF7A5210, 0xFFC8962C, 0xFFFFF0B4, 0xFFE0AE3C, 0xFF9A6C18 }, new[] { .40f, .55f, .74f, .9f, 1f })));
                c.DrawLine(Pol(0, 0, ri, a0), Pol(0, 0, ro, a0), Str(A(White, .75f), .8f)); c.DrawLine(Pol(0, 0, ri, a1), Pol(0, 0, ro, a1), Str(A(C(0xFF3A2606), .8f), .9f));
                float bo = Hot(s) * (.5f + .5f * MathF.Sin(Tm * 6 - i * .5f)); if (bo > .02f) c.DrawPath(w, K(new SKPaint { Color = A(C(0xFFFFE0A0), .45f * bo), IsAntialias = true, BlendMode = SKBlendMode.Plus }));
                c.Restore();
            }
        }
        using (var ar = Arc(0, 0, 31, 31, 180, 180)) c.DrawPath(ar, Str(C(0xFFE0B040), 1));
        using (var ar = Arc(0, 0, 27.5f, 27.5f, 180, 180)) c.DrawPath(ar, Str(A(C(0xFFE0B040), .5f), .5f));
        c.Restore();
        using (var dm = Poly(Pt(cx, by - 52), Pt(cx + 3.2f, by - 46), Pt(cx, by - 40), Pt(cx - 3.2f, by - 46))) c.DrawPath(dm, FillS(LG(cx - 3, 0, cx + 3, 0, 0xFFFFF0B4, 0xFFB8842A)));
        T(c, s.Main, cx + 2.5f, by - 8.8f, 27, Fonts.NumberBold, A(Black, .9f), 0, null, null, false);
        T(c, s.Main, cx + 2, by - 10, 27, Fonts.NumberBold, White, 0, LG(0, by - 31, 0, by - 9, 0xFFFFF8D8, 0xFFF0C050, 0xFFB07C1E));
        c.DrawRect(new SKRect(cx - 84, by + 2, cx + 84, by + 5.5f), FillS(LG(0, by + 2, 0, by + 5.5f, 0xFFFFF0B4, 0xFFC8962C, 0xFF7A5210)));
        c.DrawRect(new SKRect(cx - 66, by + 7.5f, cx + 66, by + 10), FillS(LG(0, by + 7.5f, 0, by + 10, 0xFFFFE49A, 0xFF9A6C18)));
        if (s.HasLoad) T(c, "LOAD  " + s.Load + " %", cx, by + 24.5f, 10.6f, Fonts.LabelBold, C(0xFFE6BE5A));
    }

    // 7 — brilliant-cut gems on velvet
    static void Gem(SKCanvas c, Side s, float cx, int idx)
    {
        var tc = s.Tc; float cy = 180, R = 57, rt = 26, rs = 40, la = 225 + 70 * MathF.Sin(Tm * 1.5f + idx * 2); int fi = 0, flash = (int)(Tm * 3 + idx * 3) * 7 % 32;
        var box = new SKRect(cx - 83, 94, cx + 83, 300);
        c.DrawRoundRect(box, 10, 10, FillS(RG(cx, cy + 6, 135, 0xFF261A46, 0xFF120C24, 0xFF06050C)));
        c.DrawRoundRect(SKRect.Inflate(box, -3, -3), 8, 8, Str(A(C(0xFFE0B040), .35f), .7f));
        c.DrawOval(new SKRect(cx - R - 10, cy + R * .45f, cx + R + 10, cy + R + 22), Soft(A(Black, .8f), 8));
        c.DrawCircle(cx, cy + 4, R + 4, Soft(A(tc, .45f), 14, true));
        SKPoint Tk(int k) => Pol(cx, cy, rt, k * 45 + 22.5f + GemRot); SKPoint Sk(int k) => Pol(cx, cy, rs, k * 45 + GemRot); SKPoint Gk(int k) => Pol(cx, cy, R, k * 45 + 22.5f + GemRot); SKPoint Gm(int k) => Pol(cx, cy, R, k * 45 + GemRot);
        var dark = Mix(tc, Black, .82f); var rnd = new Random(31 + idx * 7);
        SKColor Shade(float b) => b < .5f ? Mix(dark, tc, b * 2) : Mix(tc, White, (b - .5f) * 1.9f);
        void Facet(float th, float b, params SKPoint[] p)
        {
            b = Math.Clamp(b + (float)(rnd.NextDouble() - .5) * .22f, .02f, 1); if (fi++ == flash) b = 1;
            float mx = p.Average(q => q.X), my = p.Average(q => q.Y);
            using var path = Poly(p); c.DrawPath(path, FillS(LGc(mx - 9 * Cos(225), my - 9 * Sin(225), mx + 9 * Cos(225), my + 9 * Sin(225), Shade(b * .78f), Shade(Math.Min(1, b * 1.2f)))));
            c.DrawPath(path, Str(A(White, .26f), .45f));
        }
        for (int k = 0; k < 8; k++)
        {
            float th = k * 45 + GemRot, l = Cos(th - la);
            Facet(th - 11, .38f + .5f * Cos(th - 11 - la - 20), Sk(k), Gk(k - 1), Gm(k));
            Facet(th + 11, .46f + .5f * Cos(th + 11 - la + 30), Sk(k), Gm(k), Gk(k));
            Facet(th + 22.5f, .42f + .42f * Cos(th + 22.5f - la), Tk(k), Sk(k), Gk(k), Sk(k + 1));
            Facet(th, .62f + .38f * l, Tk(k - 1), Tk(k), Sk(k));
        }
        using (var tb = new SKPath())
        {
            tb.MoveTo(Tk(0)); for (int k = 1; k < 8; k++) tb.LineTo(Tk(k)); tb.Close();
            c.DrawPath(tb, FillS(LGc(cx - rt, cy - rt, cx + rt, cy + rt, Shade(.74f), Shade(.36f))));
            c.Save(); c.ClipPath(tb, antialias: true);
            for (int k = 0; k < 8; k++) using (var st = Poly(Pt(cx, cy), Pol(cx, cy, rt + 4, k * 45 + 4), Pol(cx, cy, rt + 4, k * 45 + 24))) c.DrawPath(st, Fill(k % 2 == 0 ? A(White, .13f) : A(Black, .16f)));
            c.Restore(); c.DrawPath(tb, Str(A(White, .4f), .5f));
        }
        c.DrawCircle(cx, cy, R + 2.6f, StrS(SW(cx, cy, -50, Steel), 3.6f)); c.DrawCircle(cx, cy, R + 4.6f, Str(A(Black, .6f), .6f));
        for (int k = 0; k < 4; k++) { var p = Pol(cx, cy, R + 1, 45 + k * 90); c.DrawCircle(p.X + .6f, p.Y + 1, 5.2f, Soft(A(Black, .7f), 1.5f)); c.DrawCircle(p, 4.8f, FillS(RG(p.X - 1.4f, p.Y - 1.6f, 6, 0xFFFFFFFF, 0xFFA8AEB6, 0xFF3A3F46))); }
        void Star(float x, float y, float r)
        {
            c.DrawCircle(x, y, r * .45f, Soft(A(White, .9f), r * .3f, true));
            using var a = Poly(Pt(x - r, y), Pt(x, y - r * .12f), Pt(x + r, y), Pt(x, y + r * .12f)); using var b = Poly(Pt(x, y - r), Pt(x + r * .12f, y), Pt(x, y + r), Pt(x - r * .12f, y));
            c.DrawPath(a, Fill(White)); c.DrawPath(b, Fill(White));
        }
        for (int k = 0; k < 5; k++) { float tw = MathF.Pow(MathF.Max(0, MathF.Sin(Tm * 3.2f + k * 1.9f + idx)), 3); if (tw < .05f) continue; var sp = k % 2 == 0 ? Sk((k * 3 + 5) % 8) : Gk((k * 5 + 6) % 8); Star(sp.X, sp.Y, 3 + 8 * tw); }
        TOut(c, s.Main, cx + 2.5f, cy + 8.5f, 23, Fonts.NumberBold, A(Black, .6f), 3.2f); T(c, s.Main, cx + 2.5f, cy + 8.5f, 23, Fonts.NumberBold, White);
        if (!s.HasLoad || Compact) return;
        var pl = new SKRect(cx - 46, 259, cx + 46, 284);
        c.DrawRoundRect(new SKRect(pl.Left + 1, pl.Top + 2.5f, pl.Right + 1, pl.Bottom + 2.5f), 3, 3, Soft(A(Black, .8f), 2.5f));
        c.DrawRoundRect(pl, 3, 3, FillS(LG(0, pl.Top, 0, pl.Bottom, 0xFF2A2C32, 0xFF141519, 0xFF0C0D10))); Brushed(c, pl, 3, 5 + idx, .08f);
        c.DrawRoundRect(SKRect.Inflate(pl, -.6f, -.6f), 2.6f, 2.6f, StrS(LG(0, pl.Top, 0, pl.Bottom, 0xEEFFFFFF, 0x00FFFFFF, 0x99000000), 1));
        Eng(c, "LOAD  " + s.Load + " %", cx, pl.MidY + 4, 11.2f, Fonts.LabelBold, C(0xFFE8C880), A(Black, .8f));
    }

    // 8 — jet turbines with a glowing core
    static void Turbine(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float cy = 188, R = 70, rb = R - 11, rh = 25, f = Math.Clamp(s.TempF / 100f, 0, 1);
        c.DrawCircle(cx + 2, cy + 8, R, Soft(A(Black, .95f), 9));
        { float h0 = Hot(s); if (h0 > 0) for (int k = 0; k < 2; k++) { float pp = (Tm * 1.3f + k * .5f) % 1; c.DrawCircle(cx, cy, R + 2 + 20 * pp, K(new SKPaint { Color = A(tc, .7f * h0 * (1 - pp)), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f) })); } }
        c.DrawCircle(cx, cy, R, FillS(LG(0, cy - R, 0, cy + R, 0xFF9AA0A8, 0xFF3A3E45, 0xFF0C0D10)));
        c.DrawCircle(cx, cy, R, Str(A(Black, .7f), 1)); c.DrawCircle(cx, cy, R - 1, StrS(LGc(0, cy - R, 0, cy, A(White, .6f), A(White, 0)), .8f));
        c.DrawCircle(cx, cy, R - 7.5f, FillS(LG(0, cy - R, 0, cy + R, 0xFF030304, 0xFF1C1E22, 0xFF6A7078)));
        c.DrawCircle(cx, cy, rb, Fill(C(0xFF020203)));
        float hot = Hot(s), pu = .5f + .5f * MathF.Sin(Tm * 4 + cx); c.DrawCircle(cx, cy, rb, FillS(RGc(cx, cy, rb, Mix(tc, White, .55f + .45f * hot), Mix(tc, White, .5f * hot), A(Mix(tc, White, .3f * hot), .55f + .35f * hot + .1f * pu), A(tc, .12f + .5f * hot))));
        c.Save(); using (var cp = new SKPath()) { cp.AddCircle(cx, cy, rb); c.ClipPath(cp, antialias: true); }
        int n = 18;
        for (int i = 0; i < n; i++)
        {
            float a = i * 360f / n + 7 + Phase.Of($"turb/{cx}", Tm, 36 + .8f * s.Load + 1.4f * MathF.Max(0, s.TempF - 62)); using var b = new SKPath(); var lead = new List<SKPoint>(); var trail = new List<SKPoint>();
            for (int q = 0; q <= 8; q++) { float t = q / 8f, r = rh - 2 + (rb + 2 - rh + 2) * t, tw = 30 * MathF.Pow(t, 1.15f); lead.Add(Pol(cx, cy, r, a + tw)); trail.Add(Pol(cx, cy, r, a + tw + 13.5f + 3 * t)); }
            b.MoveTo(lead[0]); foreach (var p in lead.Skip(1)) b.LineTo(p); for (int q = 8; q >= 0; q--) b.LineTo(trail[q]); b.Close();
            var m0 = lead[5]; var m1 = trail[5];
            c.DrawPath(b, FillS(LG(m0.X, m0.Y, m1.X, m1.Y, 0xFFE4E9EF, 0xFF7A828C, 0xFF24272C, 0xFF0A0B0D)));
            using var le = new SKPath(); le.MoveTo(lead[0]); foreach (var p in lead.Skip(1)) le.LineTo(p); c.DrawPath(le, Str(A(White, .7f), .6f));
        }
        c.DrawCircle(cx, cy, rb, FillS(RGP(cx, cy, rb, new uint[] { 0x00000000, 0x00000000, 0xB0000000 }, new[] { 0f, .72f, 1f })));
        c.Restore();
        c.DrawCircle(cx + 1, cy + 3, rh + 1, Soft(A(Black, .85f), 3));
        c.DrawCircle(cx, cy, rh, FillS(RGP(cx - 8, cy - 10, rh * 1.5f, new uint[] { 0xFF7A8088, 0xFF24272C, 0xFF060708 }, new[] { 0f, .5f, 1f })));
        c.DrawCircle(cx, cy, rh, Str(A(White, .22f), .7f));
        TGlow(c, s.Main, cx + 2.5f, cy + 7.6f, 21.5f, Fonts.NumberBold, tc, 4, .8f); T(c, s.Main, cx + 2.5f, cy + 7.6f, 21.5f, Fonts.NumberBold, White);
        using (var tr = Arc(cx, cy, R - 3.8f, R - 3.8f, 135, 270)) c.DrawPath(tr, Str(A(Black, .75f), 2.6f, true));
        using (var ar = Arc(cx, cy, R - 3.8f, R - 3.8f, 135, 270 * f)) { c.DrawPath(ar, SoftStr(A(tc, .9f), 3.5f, 3)); c.DrawPath(ar, Str(Mix(tc, White, .3f), 1.8f, true)); }
        LoadLine(c, s, cx, cy + R + 23);
    }
}
