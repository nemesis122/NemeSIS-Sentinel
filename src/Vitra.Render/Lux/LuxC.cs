#nullable disable
using SkiaSharp;
using static Vitra.Render.FrameKeep;
namespace Vitra.Render;

/// <summary>The Luxury 3D heroes: metal, stone, carbon and gold instead of glass.</summary>
internal static partial class Lux
{
    // 9 — isometric heatsink towers, fins glow with heat
    static void Tower(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        float x0 = cx - 82, w = 68, dx = 22, dy = -9, yb = 266, sp = 10.6f, th = 2.6f; int n = 15; float fl = f * n;
        c.DrawOval(new SKRect(x0 - 6, yb + 6, x0 + w + dx + 10, yb + 30), Soft(A(Black, .9f), 6));
        c.DrawOval(new SKRect(x0 - 4, yb - 2, x0 + w + dx + 6, yb + 26), Soft(A(tc, .30f), 9, true));
        // base block
        float bx0 = x0 + 10, bx1 = x0 + w - 6, by0 = yb + 6, by1 = yb + 19;
        using (var bt = Poly(Pt(bx0, by0), Pt(bx1, by0), Pt(bx1 + dx * .8f, by0 + dy * .8f), Pt(bx0 + dx * .8f, by0 + dy * .8f))) c.DrawPath(bt, FillS(LG(bx0, 0, bx1 + dx, 0, 0xFFF0B080, 0xFFB86A3A)));
        using (var bsd = Poly(Pt(bx1, by0), Pt(bx1 + dx * .8f, by0 + dy * .8f), Pt(bx1 + dx * .8f, by1 + dy * .8f), Pt(bx1, by1))) c.DrawPath(bsd, FillS(LG(0, by0, 0, by1, 0xFF7A3E1C, 0xFF3A1A08)));
        c.DrawRect(new SKRect(bx0, by0, bx1, by1), FillS(LG(0, by0, 0, by1, 0xFFE89C68, 0xFFB86A3A, 0xFF6A3414)));
        // heat pipes
        float ytop = yb - (n - 1) * sp;
        for (int k = 0; k < 3; k++) { float px = x0 + 17 + k * 20 + dx * .5f, pw = 3.6f; c.DrawRect(new SKRect(px - pw, ytop + dy * .5f - 7, px + pw, yb + 6), FillS(LG(px - pw, 0, px + pw, 0, 0xFF6A3414, 0xFFFFC090, 0xFFB86A3A, 0xFF4A220A))); }
        for (int i = 0; i < n; i++)
        {
            float y = yb - i * sp; float amt = Math.Clamp(fl - i, 0, 1); bool on = amt > 0; float heat = on ? (.35f + .65f * (1 - i / MathF.Max(1, fl))) * (.72f + .28f * MathF.Sin(Tm * 3.5f - i * .75f)) : 0;
            using var top = Poly(Pt(x0, y), Pt(x0 + w, y), Pt(x0 + w + dx, y + dy), Pt(x0 + dx, y + dy));
            c.DrawPath(top, FillS(LG(x0, y, x0 + w + dx, y + dy, 0xFFC6CCD4, 0xFF8A9098, 0xFF565C64)));
            if (on) c.DrawPath(top, Fill(A(tc, (.28f + .3f * heat) * amt)));
            if (i < n - 1) c.DrawPath(top, FillS(LGc(0, y + dy, 0, y, A(Black, .78f), A(Black, .25f))));
            using var sd = Poly(Pt(x0 + w, y), Pt(x0 + w + dx, y + dy), Pt(x0 + w + dx, y + dy + th), Pt(x0 + w, y + th));
            c.DrawPath(sd, Fill(Mix(C(0xFF4A4F57), tc, .55f * amt)));
            var fe = new SKRect(x0, y, x0 + w, y + th);
            c.DrawRect(fe, FillS(LG(x0, 0, x0 + w, 0, 0xFFF2F4F6, 0xFFA8AEB6, 0xFFD8DCE2)));
            if (on) { c.DrawRect(fe, Soft(A(tc, (.55f + .4f * heat) * amt), 3.2f, true)); c.DrawRect(fe, FillS(LGc(x0, 0, x0 + w, 0, A(Mix(tc, White, .65f), amt), A(Mix(tc, White, .25f), amt)))); }
        }
        for (int k = 0; k < 3; k++)
        {
            float px = x0 + 17 + k * 20 + dx * .5f, py = ytop + dy * .5f;
            c.DrawRect(new SKRect(px - 4.2f, py - 6, px + 4.2f, py), FillS(LG(px - 4.2f, 0, px + 4.2f, 0, 0xFF7A3E1C, 0xFFFFC898, 0xFFC87840, 0xFF5A2A0E)));
            c.DrawOval(new SKRect(px - 4.2f, py - 2, px + 4.2f, py + 2), Fill(C(0xFF8A4A22)));
            c.DrawOval(new SKRect(px - 4.2f, py - 8, px + 4.2f, py - 4), FillS(LG(px - 4, py - 8, px + 4, py - 4, 0xFFFFE0C0, 0xFFD88850)));
        }
        for (int k = 0; k < 14 && Sparks; k++)
        {
            float pp = (Tq * (.45f + .3f * Hash(k + 40)) + Hash(k)) % 1, ex = x0 + dx * .5f + 4 + Hash(k + 9) * (w - 8) + 5 * MathF.Sin(Tq * 3 + k), ey = ytop - 6 - pp * (12 + 14 * Hot(s)), al = MathF.Sin(PI * pp) * (.25f * f + .75f * Hot(s));
            c.DrawCircle(ex, ey, 2.6f, Soft(A(tc, al), 2, true)); c.DrawCircle(ex, ey, .8f, Fill(A(Mix(tc, White, .6f), al)));
        }
        float tx = cx + 49;
        T(c, s.Main, tx + 3, 190, 35, Fonts.NumberBold, White);
        if (s.HasTemp) T(c, "°C", tx, 207, 10.5f, Fonts.LabelBold, A(tc, .95f));
        if (s.HasLoad) { c.DrawLine(tx - 22, 218, tx + 22, 218, Str(A(White, .14f), .8f)); T(c, "LOAD", tx, 234, 9.4f, Fonts.LabelBold, A(White, .5f)); T(c, s.Load + " %", tx, 253, 16, Fonts.NumberBold, A(White, .9f)); }
    }

    static void Drum(SKCanvas c, SKRect r, float val, float size)
    {
        c.Save(); c.ClipRect(r, antialias: true);
        c.DrawRect(r, FillS(LGP(0, r.Top, 0, r.Bottom, new uint[] { 0xFF000000, 0xFF2A2C30, 0xFF3C3F44, 0xFF222428, 0xFF000000 }, new[] { 0f, .28f, .5f, .74f, 1f })));
        float pitch = r.Height * .80f; int d0 = (int)MathF.Floor(val); float fr = val - d0;
        for (int j = -1; j <= 2; j++)
        {
            int d = ((d0 + j) % 10 + 10) % 10; float q = j - fr; c.Save(); c.Translate(r.MidX, r.MidY + q * pitch); c.Scale(1, 1 - .28f * MathF.Min(1, MathF.Abs(q)));
            T(c, d.ToString(), 0, size * .355f, size, Fonts.NumberBold, C(0xFFF6F0DC), 0, null, null, false, true); c.Restore();
        }
        c.DrawRect(r, FillS(LGP(0, r.Top, 0, r.Bottom, new uint[] { 0xF8000000, 0x00000000, 0x00000000, 0xF8000000 }, new[] { 0f, .30f, .70f, 1f })));
        c.DrawRect(new SKRect(r.Left, r.Top + r.Height * .30f, r.Right, r.Top + r.Height * .36f), Fill(A(White, .06f)));
        c.Restore(); c.DrawRect(r, Str(A(Black, .95f), 1));
    }
    // 10 — brass mechanical counters
    static void Counter(SKCanvas c, Side s, float cx, int idx)
    {
        var h = new SKRect(cx - 79, 74, cx + 79, 316);
        c.DrawRoundRect(new SKRect(h.Left + 2, h.Top + 4, h.Right + 2, h.Bottom + 5), 7, 7, Soft(A(Black, .95f), 5));
        c.DrawRoundRect(h, 7, 7, FillS(LGP(0, h.Top, 0, h.Bottom, new uint[] { 0xFFF6DC96, 0xFFCDA650, 0xFF9E782A, 0xFFC49C44 }, new[] { 0f, .3f, .8f, 1f })));
        Brushed(c, h, 7, 21 + idx, .15f);
        c.DrawRoundRect(SKRect.Inflate(h, -.7f, -.7f), 6.4f, 6.4f, StrS(LG(0, h.Top, 0, h.Bottom, 0xEEFFFFFF, 0x00FFFFFF, 0xAA000000), 1.3f));
        c.DrawRoundRect(SKRect.Inflate(h, -6, -6), 3, 3, Str(A(C(0xFF4A3208), .5f), .8f)); c.DrawRoundRect(SKRect.Inflate(h, -6.8f, -6.8f), 2.6f, 2.6f, Str(A(White, .3f), .5f));
        Screw(c, h.Left + 13, h.Top + 13, 3.6f, Gold, 20 + idx * 50); Screw(c, h.Right - 13, h.Top + 13, 3.6f, Gold, 95); Screw(c, h.Left + 13, h.Bottom - 13, 3.6f, Gold, 140); Screw(c, h.Right - 13, h.Bottom - 13, 3.6f, Gold, 60 + idx * 30);
        var dk = C(0xFF2E2006); var lt = A(C(0xFFFFF4D0), .75f);
        Eng(c, s.Label, cx, h.Top + 24, 14.5f, Fonts.LabelBold, dk, lt);
        Eng(c, s.HasTemp ? "TEMPERATURE  °C" : "LOAD  %", cx, h.Top + 40, 9.4f, Fonts.LabelBold, A(dk, .85f), lt);
        var w = new SKRect(cx - 54, h.Top + 52, cx + 54, h.Top + 128);
        c.DrawRoundRect(SKRect.Inflate(w, 3.5f, 3.5f), 4, 4, FillS(LG(0, w.Top - 3, 0, w.Bottom + 3, 0xFF3A2606, 0xFF8A6420, 0xFFFFF0B8)));
        c.DrawRoundRect(w, 2, 2, Fill(Black));
        float tv = Math.Clamp(s.Wheel, 0, 99.9f), un = tv % 10, cr0 = Math.Clamp(un - 9, 0, 1), ten = MathF.Floor(tv / 10) + cr0 * cr0 * (3 - 2 * cr0);
        Drum(c, new SKRect(w.Left + 2, w.Top + 2, w.Left + 53.5f, w.Bottom - 2), ten, 52); Drum(c, new SKRect(w.Left + 54.5f, w.Top + 2, w.Left + 106, w.Bottom - 2), un, 52);
        Rec(c, s.Main, new SKRect(w.Left + 8, w.Top + 14, w.Right - 8, w.Bottom - 14), 46);
        c.Save(); c.ClipRoundRect(new SKRoundRect(w, 2), antialias: true);
        using (var g = Poly(Pt(w.Left + 14, w.Top), Pt(w.Left + 46, w.Top), Pt(w.Left + 10, w.Bottom), Pt(w.Left - 22, w.Bottom))) c.DrawPath(g, Fill(A(White, .06f)));
        c.Restore();
        using (var wp = RectPath(w, 2)) Glint(c, wp, w, 3.3f, idx * 1.5f + .5f, .22f);
        if (s.HasLoad)
        {
        Eng(c, "LOAD %", cx - 54, h.Top + 172, 10.2f, Fonts.LabelBold, A(dk, .9f), lt, -1);
        var w2 = new SKRect(cx + 0, h.Top + 149, cx + 54, h.Top + 187);
        c.DrawRoundRect(SKRect.Inflate(w2, 3, 3), 3.5f, 3.5f, FillS(LG(0, w2.Top - 3, 0, w2.Bottom + 3, 0xFF3A2606, 0xFF8A6420, 0xFFFFF0B8)));
        c.DrawRoundRect(w2, 2, 2, Fill(Black));
        string l = Math.Clamp(s.Load, 0, 99).ToString("00");
        for (int k = 0; k < 2; k++) Drum(c, new SKRect(w2.Left + 1.5f + k * 26f, w2.Top + 1.5f, w2.Left + 1.5f + k * 26f + 25f, w2.Bottom - 1.5f), l[k] - '0' + (k == 1 ? .06f * MathF.Sin(Tm * 5 + idx) : 0), 25);
        Rec(c, s.Load + "%", new SKRect(w2.Left + 6, w2.Top + 8, w2.Right - 6, w2.Bottom - 8), 22);
        }
        if (!string.IsNullOrEmpty(s.Name) && !Compact) Eng(c, s.Name, cx, h.Bottom - 22, 10f, Fonts.LabelBold, A(dk, .85f), lt);
    }

    // 11 — levitating chrome spheres
    static void Sphere(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float cy = 164 + 3.4f * MathF.Sin(Tm * 2.2f + cx * .02f), R = 42, f = Math.Clamp((s.TempF - 20) / 80f, 0, 1), py = 247;
        // pedestal
        using (var body = new SKPath()) { body.AddRect(new SKRect(cx - 50, py, cx + 50, py + 12)); body.AddOval(new SKRect(cx - 50, py + 1, cx + 50, py + 23)); c.DrawOval(new SKRect(cx - 56, py + 8, cx + 56, py + 30), Soft(A(Black, .9f), 5)); c.DrawPath(body, FillS(LG(cx - 50, 0, cx + 50, 0, 0xFF08090A, 0xFF565C64, 0xFF16181B, 0xFF4A4F57, 0xFF050506))); }
        c.DrawOval(new SKRect(cx - 50, py - 11, cx + 50, py + 11), FillS(LG(0, py - 11, 0, py + 11, 0xFF34373E, 0xFF101114)));
        c.DrawOval(new SKRect(cx - 50, py - 11, cx + 50, py + 11), Str(A(White, .3f), .7f));
        c.DrawOval(new SKRect(cx - 37, py - 8, cx + 37, py + 8), SoftStr(A(tc, .9f), 4, 4)); c.DrawOval(new SKRect(cx - 37, py - 8, cx + 37, py + 8), Str(Mix(tc, White, .5f), 1.5f));
        c.DrawOval(new SKRect(cx - 24, py - 5, cx + 24, py + 5), Soft(A(Black, .75f), 3));
        using (var cone = Poly(Pt(cx - 37, py), Pt(cx + 37, py), Pt(cx + 26, cy + R - 4), Pt(cx - 26, cy + R - 4))) c.DrawPath(cone, K(new SKPaint { Shader = LGc(0, py, 0, cy + R - 6, A(tc, .30f), A(tc, .02f)), IsAntialias = true, BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }));
        for (int k = 0; k < 10 && Sparks; k++)
        {
            float pp = (Tq * (.5f + .3f * Hash(k + 3)) + Hash(k + 20)) % 1, ex = cx + (Hash(k + 70) - .5f) * 62 * (1 - .35f * pp), ey = py - pp * (py - cy - R + 2), al = MathF.Sin(PI * pp) * .9f;
            c.DrawCircle(ex, ey, 2.4f, Soft(A(tc, al), 2, true)); c.DrawCircle(ex, ey, .8f, Fill(A(Mix(tc, White, .7f), al)));
        }
        float orx = 64, ory = 15 + 4 * MathF.Sin(Tm * 1.7f + cx), rot = -13 + 8 * MathF.Sin(Tm * 1.2f + cx * .03f), ha = (Tm * 110 + cx) % 360;
        void Ring(bool front)
        {
            c.Save(); c.RotateDegrees(rot, cx, cy + 2);
            using var tr = Arc(cx, cy + 2, orx, ory, front ? 0 : 180, 180);
            c.DrawPath(tr, Str(C(front ? 0xFF3E434B : 0xFF1C1F24), 3.2f)); c.DrawPath(tr, StrS(LGc(0, cy + 2 - ory, 0, cy + 2 + ory, A(White, .05f), A(White, .45f)), .7f));
            float sw = f * 360, part = front ? Math.Min(sw, 180) : Math.Max(sw - 180, 0);
            if (part > 0) { using var lit = Arc(cx, cy + 2, orx, ory, front ? 180 : 360, -part); c.DrawPath(lit, SoftStr(A(tc, front ? .9f : .5f), 4, 3)); c.DrawPath(lit, Str(front ? Mix(tc, White, .4f) : Mix(tc, Black, .25f), 1.9f, true)); }
            float lo = front ? 0 : 180, h1 = ha < lo ? ha + 360 : ha, h0 = MathF.Max(h1 - 46, lo); h1 = MathF.Min(h1, lo + 180);
            if (Orbits && h1 > h0 && h1 - 46 < lo + 180 && h1 >= lo) { using var cm = Arc(cx, cy + 2, orx, ory, h0, h1 - h0); c.DrawPath(cm, SoftStr(A(White, front ? .9f : .45f), 4.5f, 3)); c.DrawPath(cm, Str(A(White, front ? .95f : .5f), 1.6f, true)); }
            c.Restore();
        }
        Ring(false);
        c.DrawCircle(cx, cy, R, FillS(RGP(cx - R * .28f, cy - R * .34f, R * 1.45f, new uint[] { 0xFFD4DAE4, 0xFF6A727E, 0xFF191B20, 0xFF020203 }, new[] { 0f, .34f, .72f, 1f })));
        c.Save(); using (var sp = new SKPath()) { sp.AddCircle(cx, cy, R); c.ClipPath(sp, antialias: true); }
        c.DrawOval(new SKRect(cx - R * 1.15f, cy + R * .0f, cx + R * 1.15f, cy + R * .34f), Soft(A(Black, .62f), 4));
        c.DrawOval(new SKRect(cx - R * .78f, cy + R * .52f, cx + R * .78f, cy + R * 1.12f), Soft(A(tc, .85f), 6, true));
        c.DrawOval(new SKRect(cx - R * .5f, cy + R * .72f, cx + R * .5f, cy + R * 1.02f), Soft(A(Mix(tc, White, .6f), .7f), 3, true));
        c.Save(); c.RotateDegrees(-20 + 7 * MathF.Sin(Tm * 1.3f), cx, cy); c.DrawRoundRect(new SKRect(cx - R * .62f, cy - R * .74f, cx + R * .16f, cy - R * .40f), 6, 6, Soft(A(White, .92f), 2.2f)); c.DrawRoundRect(new SKRect(cx + R * .3f, cy - R * .66f, cx + R * .56f, cy - R * .44f), 3, 3, Soft(A(White, .5f), 2)); c.Restore();
        c.Restore();
        c.DrawCircle(cx, cy, R - .8f, StrS(LGc(0, cy - R, 0, cy + R, A(White, .55f), A(White, .02f), A(tc, .75f)), 1.4f));
        Ring(true);
        T(c, s.MainC, cx, 294, 23, Fonts.NumberBold, White);
    }

    // 12 — brass gyroscope with a glowing core
    static void Gyro(SKCanvas c, Side s, float cx)
    {
        var tc = s.Tc; float cy = 182, RA = 67, f = Math.Clamp((s.TempF - 20) / 80f, 0, 1);
        // stand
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
        float sB = MathF.Sin(Tm * 1.35f + cx * .02f), sC = MathF.Sin(Tm * 1.0f + 1 + cx * .01f), ryB = MathF.Max(1.5f, 57 * MathF.Abs(sB)), rxC = MathF.Max(1.5f, 57 * MathF.Abs(sC));
        Ring(57, ryB, -22, sB >= 0 ? 180 : 0, false, 5); Ring(rxC, 57, 18, sC >= 0 ? 90 : 270, false, 5);
        // axis
        c.DrawRect(new SKRect(cx - 1.7f, cy - RA, cx + 1.7f, cy + RA), FillS(LG(cx - 1.7f, 0, cx + 1.7f, 0, 0xFF7A5210, 0xFFFFF0B4, 0xFF7A5210)));
        // outer ring
        c.DrawCircle(cx, cy, RA, Str(C(0xFF2A1C04), 7.6f)); c.DrawCircle(cx, cy, RA, StrS(SW(cx, cy, -60, Gold), 6.2f));
        c.DrawCircle(cx, cy, RA + 2.6f, Str(A(White, .45f), .6f)); c.DrawCircle(cx, cy, RA - 2.6f, Str(A(C(0xFF3A2606), .6f), .6f));
        using (var tr = Arc(cx, cy, RA, RA, 135, 270)) c.DrawPath(tr, Str(C(0xFF1A1204), 2.4f, true));
        using (var ar = Arc(cx, cy, RA, RA, 135, 270 * f)) { c.DrawPath(ar, SoftStr(A(tc, .9f), 3.5f, 3)); c.DrawPath(ar, Str(Mix(tc, White, .35f), 1.7f, true)); }
        foreach (float a in new[] { 90f, 270f }) { var p = Pol(cx, cy, RA, a); c.DrawCircle(p, 5, FillS(RG(p.X - 1.5f, p.Y - 1.5f, 6, 0xFFFFF8D8, 0xFFC8962C, 0xFF5A3A0A))); c.DrawCircle(p, 5, Str(A(Black, .5f), .6f)); }
        // core
        float rc = 29;
        { float hb = MathF.Pow(.5f + .5f * MathF.Sin(Tm * (3 + 4 * Hot(s))), 3); c.DrawCircle(cx, cy, rc + 6 + 7 * hb, Soft(A(tc, .5f + .4f * hb), 9, true)); }
        c.DrawCircle(cx, cy, rc, FillS(RGP(cx - 8, cy - 10, rc * 1.5f, new uint[] { 0xFF5A606A, 0xFF191B20, 0xFF030304 }, new[] { 0f, .5f, 1f })));
        c.DrawCircle(cx, cy, rc, K(new SKPaint { Shader = RGc(cx, cy + 6, rc, A(tc, .75f), A(tc, .28f), A(tc, 0)), IsAntialias = true, BlendMode = SKBlendMode.Plus }));
        c.DrawCircle(cx, cy, rc, StrS(LGc(0, cy - rc, 0, cy + rc, A(White, .6f), A(White, .05f), A(tc, .8f)), 1.1f));
        Glare(c, cx, cy, rc, .22f);
        Ring(57, ryB, -22, sB >= 0 ? 0 : 180, true, 5); Ring(rxC, 57, 18, sC >= 0 ? 270 : 90, true, 5);
        // the value stays in front of the rings, so that it can be read at any moment
        TOut(c, s.Main, cx + 2.5f, cy + 8, 22.5f, Fonts.NumberBold, A(Black, .55f), 3); TGlow(c, s.Main, cx + 2.5f, cy + 8, 22.5f, Fonts.NumberBold, tc, 4, .8f); T(c, s.Main, cx + 2.5f, cy + 8, 22.5f, Fonts.NumberBold, White);
        LoadLine(c, s, cx, 302);
    }
}
