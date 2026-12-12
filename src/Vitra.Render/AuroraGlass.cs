using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Aurora Glass: technical glass tubes whose liquid is lit like the northern lights.
/// Nine heroes, drawn like the Lumen classics in a 360-wide space.</summary>
public sealed partial class LumenHero
{
    private static readonly SKColor[][] auroraPal =
    {
        new[] { new SKColor(40, 255, 170), new SKColor(30, 200, 255), new SKColor(150, 90, 255) },
        new[] { new SKColor(255, 140, 60), new SKColor(255, 70, 140), new SKColor(150, 90, 255) },
        new[] { new SKColor(30, 200, 255), new SKColor(77, 124, 255), new SKColor(208, 92, 255) },
        new[] { new SKColor(255, 210, 60), new SKColor(60, 255, 160), new SKColor(30, 200, 255) },
    };
    /// <summary>The three colours of a part's aurora; a hot part turns red.</summary>
    private SKColor[] ACols(Item i)
    {
        var p = auroraPal[Math.Clamp(i.Colour, 0, 3)];
        double k = K(i);
        return new[] { Palette.Warned(p[0], k), Palette.Warned(p[1], k), Palette.Warned(p[2], k) };
    }
    /// <summary>The aurora itself: three colours drifting upwards, soft bright curtains wandering sideways.</summary>
    private SKShader ASh(SKRect r, float seed, SKColor[] p)
    {
        float len = Math.Max(20, r.Height) * 2, sh = (t * .08f + seed * .37f) % 1f * len;
        using var a = SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Bottom + sh), new SKPoint(r.Left + r.Width * .3f, r.Bottom - len + sh), new[] { p[0], p[1], p[2], p[0] }, null, SKShaderTileMode.Repeat);
        float cwid = Math.Max(20, r.Width) * .9f, dx = (t * .05f + seed * .13f) % 1f * cwid;
        using var curtain = SKShader.CreateLinearGradient(new SKPoint(r.Left - dx, 0), new SKPoint(r.Left + cwid - dx, 0), new[] { W(0), W(70), W(0), W(50), W(0) }, null, SKShaderTileMode.Repeat);
        return SKShader.CreateCompose(a, curtain, SKBlendMode.Screen);
    }
    private static SKShader SteelH(SKRect r) => Hz(r, (new SKColor(60, 64, 70), 0), (new SKColor(206, 212, 220), .35f), (new SKColor(112, 118, 126), .6f), (new SKColor(50, 54, 60), 1));
    private static SKShader SteelV(SKRect r) => V(r, (new SKColor(60, 64, 70), 0), (new SKColor(206, 212, 220), .35f), (new SKColor(112, 118, 126), .6f), (new SKColor(50, 54, 60), 1));
    private static SKShader ShadeH(SKRect r) => Hz(r, (new SKColor(0, 0, 0, 120), 0), (new SKColor(0, 0, 0, 0), .25f), (new SKColor(0, 0, 0, 0), .7f), (new SKColor(0, 0, 0, 140), 1));
    private static readonly SKColor glassRim = new(222, 236, 246, 150);
    private void SteelCap(SKRect r, bool screws = true)
    {
        Fill(r, Math.Min(2, r.Height / 3), SteelH(r));
        if (screws && r.Width > 16) { Oval(r.Left + 4.5f, r.MidY, 1.4f, 1.4f, new SKColor(30, 32, 36)); Oval(r.Right - 4.5f, r.MidY, 1.4f, 1.4f, new SKColor(30, 32, 36)); }
    }
    private void SoftGlow(SKRect r, float rad, SKColor col, double a, float blur)
    {
        using var g = new SKPaint { IsAntialias = true, Color = A(col, a), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(1, blur)) };
        c.DrawRoundRect(r, rad, rad, g);
    }
    private static SKPath Stroked(SKPath centre, float wide, SKStrokeCap cap = SKStrokeCap.Round)
    {
        using var sp = new SKPaint { Style = SKPaintStyle.Stroke, StrokeWidth = wide, StrokeCap = cap, StrokeJoin = SKStrokeJoin.Round };
        var o = new SKPath(); sp.GetFillPath(centre, o); return o;
    }
    private void StrokeSh(SKPath p, SKShader sh, float w, SKStrokeCap cap = SKStrokeCap.Round)
    {
        using (sh) using (var pt = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, StrokeCap = cap, StrokeJoin = SKStrokeJoin.Round, Shader = sh }) c.DrawPath(p, pt);
    }
    /// <summary>White plugs of flow travelling along a pipe.</summary>
    private void FlowDashes(SKPath p, float speed, float w = 1.4f, byte alpha = 170)
    {
        using var fx = SKPathEffect.CreateDash(new[] { 5f, 17f }, -t * speed % 22f);
        using var pt = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, StrokeCap = SKStrokeCap.Round, Color = W(alpha), PathEffect = fx };
        c.DrawPath(p, pt);
    }
    private void RisingBubbles(SKRect area, int n, int seed, float speed = 1)
    {
        if (area.Height < 6 || area.Width < 4) return;
        for (int k = 0; k < n; k++)
        {
            float u = (Hs(seed * 17 + k) + t * speed * (.09f + .08f * Hs(seed * 31 + k + 5))) % 1f;
            float x = area.Left + Hs(seed * 13 + k + 9) * area.Width + MathF.Sin(t * 2 + k) * .8f, y = area.Bottom - u * area.Height, rr = .8f + 1.3f * Hs(seed * 7 + k + 2);
            OvalLine(x, y, rr, rr, W(150), .7f);
        }
    }
    /// <summary>A waving liquid surface closed down to bottom; draws with sh inside the current clip.</summary>
    private void Wave(float left, float right, float top, float bottom, SKShader sh, float amp, float seed)
    {
        amp *= waveK;
        using var path = new SKPath(); path.MoveTo(left, bottom);
        for (float x = left; x <= right + 1; x += 2) path.LineTo(x, top + amp * MathF.Sin(x * .12f + t * 1.6f + seed) + amp * .6f * MathF.Sin(x * .26f - t * 1.1f));
        path.LineTo(right, bottom); path.Close();
        Fill(path, sh);
    }

    /// <summary>A vertical lab tube: glass, liquid up to level, bubbles, scale marks. Returns the y of the surface.</summary>
    private float ATube(SKRect a, double level, SKColor[] p, int seed, bool scale = true, SKShader? liquidSh = null)
    {
        float rad = a.Width / 2, f = (float)Math.Clamp(level, 0, 1), top = a.Bottom - 3 - (a.Height - 6) * f;
        SoftGlow(a, rad, p[0], .2, rad * .8f);
        Fill(a, rad, Hz(a, (W(24), 0), (W(6), .5f), (W(18), 1)));
        c.Save(); using (var clip = RR(Deflate(a, 2.2f), rad - 2.2f)) c.ClipPath(clip, antialias: true);
        if (f > 0)
        {
            Wave(a.Left, a.Right, top, a.Bottom, liquidSh ?? ASh(a, seed, p), Math.Min(1.5f, a.Width * .04f), seed);
            Fill(a, 0, ShadeH(a));
            RisingBubbles(new SKRect(a.Left + 3, top + 2, a.Right - 3, a.Bottom - 3), a.Width > 16 ? 7 : 3, seed);
        }
        else liquidSh?.Dispose();
        c.Restore();
        if (scale && a.Width >= 20)
            for (int i = 1; i < 20; i++) { float y = a.Bottom - 4 - (a.Height - 8) * i / 20f; Line(a.Right - 3 - (i % 5 == 0 ? 7 : 3.5f), y, a.Right - 3, y, W(90), .6f); }
        if (a.Width >= 12) Fill(Box(a.Left + 3.2f, a.Top + rad * .8f, Math.Min(2, a.Width * .07f), a.Height - rad * 1.6f), 1, W(120));
        Stroke(a, rad, glassRim, .8f);
        return top;
    }
    /// <summary>A lying tube: the liquid fills from the left.</summary>
    private void ATubeH(SKRect a, double level, SKColor[] p, int seed)
    {
        float rad = a.Height / 2, f = (float)Math.Clamp(level, 0, 1), edge = a.Left + 3 + (a.Width - 6) * f;
        SoftGlow(new SKRect(a.Left, a.Top, Math.Max(a.Left + a.Height, edge), a.Bottom), rad, p[0], .22, rad * .8f);
        Fill(a, rad, V(a, (W(24), 0), (W(6), .5f), (W(18), 1)));
        c.Save(); using (var clip = RR(Deflate(a, 2.2f), rad - 2.2f)) c.ClipPath(clip, antialias: true);
        if (f > 0)
        {
            using (var path = new SKPath())
            {
                path.MoveTo(a.Left, a.Top);
                for (float y = a.Top; y <= a.Bottom + 1; y += 2) path.LineTo(edge + 1.2f * MathF.Sin(y * .3f + t * 1.8f + seed), y);
                path.LineTo(a.Left, a.Bottom); path.Close();
                Fill(path, ASh(a, seed, p));
            }
            Fill(a, 0, V(a, (new SKColor(0, 0, 0, 110), 0), (new SKColor(0, 0, 0, 0), .3f), (new SKColor(0, 0, 0, 0), .7f), (new SKColor(0, 0, 0, 130), 1)));
            for (int k = 0; k < 8; k++)
            {
                float u = (Hs(seed * 19 + k) + t * (.05f + .05f * Hs(seed * 23 + k))) % 1f, x = a.Left + 4 + u * Math.Max(1, edge - a.Left - 8), rr = .8f + 1.2f * Hs(seed * 5 + k);
                OvalLine(x, a.Top + 4 + Hs(seed * 3 + k + 40) * (a.Height - 8), rr, rr, W(150), .7f);
            }
        }
        c.Restore();
        for (int i = 1; i < 20; i++) { float x = a.Left + 4 + (a.Width - 8) * i / 20f; Line(x, a.Top + 2, x, a.Top + (i % 5 == 0 ? 7 : 4.5f), W(90), .6f); }
        Fill(Box(a.Left + rad * .8f, a.Top + 2.8f, a.Width - rad * 1.6f, 1.5f), 1, W(110));
        Stroke(a, rad, glassRim, .8f);
    }

    // ---------------------------------------------------------------- Aurora Tubes: lab tubes with scale and steel caps
    private void AgTubes(List<Item> items) => Row(items, 40, 150, 18, 200, 216, true, (rr, i, k, lv) =>
    {
        SteelCap(Box(rr.Left - 5, rr.Top - 7, rr.Width + 10, 9));
        float sf = ATube(rr, lv, ACols(i), k * 3 + 1);
        SteelCap(Box(rr.Left - 5, rr.Bottom - 2, rr.Width + 10, 9));
        return sf;
    });

    // ---------------------------------------------------------------- Aurora Manifold: lying tubes on a rail
    private void AgManifold(List<Item> items)
    {
        int n = items.Count; float rowH = Math.Min(56, 236f / n), y0 = 125 - rowH * n / 2;
        var railL = Box(12, y0 + 2, 8, rowH * n - 2); var railR = Box(340, y0 + 2, 8, rowH * n - 2);
        Fill(railL, 3, V(railL, (new SKColor(120, 126, 134), 0), (new SKColor(40, 44, 50), 1))); Fill(railR, 3, V(railR, (new SKColor(120, 126, 134), 0), (new SKColor(40, 44, 50), 1)));
        for (int k = 0; k < n; k++)
        {
            var i = items[k]; float y = y0 + k * rowH, th = Math.Clamp(rowH - 24, 14, 26);
            Text(i.Caption, 28, y + 13, Fonts.ExoSemi, 10.5f, Col(i), Align.Left, maxW: 130);
            Text(i.Value, 332, y + 14, Fonts.Exo, i.Big ? 17 : 15, Palette.Warned(pal.Value, K(i)), Align.Right, maxW: 110);
            var tube = Box(24, y + rowH - th - 3, 312, th);
            ATubeH(tube, Lv(i), ACols(i), k * 3 + 1);
            SteelCap(Box(18, tube.Top - 2, 9, th + 4), false); SteelCap(Box(333, tube.Top - 2, 9, th + 4), false);
        }
    }

    // ---------------------------------------------------------------- Aurora Coil: two reservoirs joined by a glass coil
    private void AgCoil(List<Item> items)
    {
        var a = items[0]; Item? b = items.Count > 1 ? items[1] : null; var rest = items.Skip(2).ToList();
        var ra = Box(42, 20, 56, 150); var rb = Box(262, 20, 56, 150);
        var pa = ACols(a); var pb = b != null ? ACols(b) : pa;
        using (var coil = new SKPath())
        {
            coil.MoveTo(98, 150);
            for (int k = 1; k <= 120; k++) { float q = k / 120f; coil.LineTo(98 + 164 * q, 150 - 100 * q + 26 * MathF.Sin(q * MathF.PI * 6)); }
            Stroke(coil, W(26), 11);
            StrokeSh(coil, ASh(Box(98, 20, 164, 150), 3, new[] { pa[0], pa[2], pb[0] }), 6);
            using (var rim = Stroked(coil, 11)) Stroke(rim, A(glassRim, .5), .7f);
            using var meas = new SKPathMeasure(coil); float L = meas.Length, speed = 14 + 50 * LoadOf(a);
            float coilPh = Phase.Of("coil" + a.Key, t, speed); for (int k = 0; k < 14; k++) { meas.GetPosition((coilPh + k * L / 14) % L, out var pt); Oval(pt.X, pt.Y, 1.6f, 1.6f, new SKColor(235, 255, 250, 230)); }
        }
        SteelCap(Box(36, 12, 68, 9)); float sa = ATube(ra, Lv(a), pa, 1); SteelCap(Box(36, 168, 68, 9)); Effects(a, ra, sa, 1);
        Text(a.Value, 70, 200, Fonts.Exo, a.Big ? 20 : 17.5f, Palette.Warned(pal.Value, K(a)), maxW: 70); Text(a.Caption, 70, 216, Fonts.ExoSemi, 10.5f, Col(a), maxW: 70);
        if (b != null)
        {
            SteelCap(Box(256, 12, 68, 9)); float sb = ATube(rb, Lv(b), pb, 4); SteelCap(Box(256, 168, 68, 9)); Effects(b, rb, sb, 4);
            Text(b.Value, 290, 200, Fonts.Exo, b.Big ? 20 : 17.5f, Palette.Warned(pal.Value, K(b)), maxW: 70); Text(b.Caption, 290, 216, Fonts.ExoSemi, 10.5f, Col(b), maxW: 70);
        }
        else { var plug = Box(256, 30, 16, 40); Fill(plug, 4, SteelH(plug)); }
        for (int k = 0; k < rest.Count; k++)
        {
            float x = 180 + (k - (rest.Count - 1) / 2f) * 46; var i = rest[k];
            Text(i.Value, x, 200, Fonts.Exo, 15, Palette.Warned(pal.Value, K(i)), maxW: 44); Text(i.Caption, x, 216, Fonts.ExoSemi, 10.5f, Col(i), maxW: 44);
        }
    }

    // ---------------------------------------------------------------- Aurora Bank: a rack of thin tubes, one per core
    private void AgBank(List<Item> items)
    {
        var plate = Box(8, 6, 344, 184);
        Fill(plate, 8, V(plate, (Back(new SKColor(30, 33, 38)), 0), (Back(new SKColor(14, 15, 18)), 1))); Stroke(plate, 8, W(22), 1);
        var cores = r.Cores; var cpu = Cpu(items) ?? items[0];
        int n = cores.Count > 0 ? Math.Min(cores.Count, 32) : items.Count;
        float cw = Math.Min(328f / n, 44), tw = Math.Clamp(cw - 3, 5, 24), x0 = 180 - cw * n / 2;
        var cool = ACols(cpu); var warm = new[] { auroraPal[1][0], auroraPal[1][1], auroraPal[1][2] };
        for (int k = 0; k < n; k++)
        {
            double lvl; SKColor[] p;
            if (cores.Count > 0)
            {
                int from = k * cores.Count / n, to = Math.Max(from + 1, (k + 1) * cores.Count / n); double sum = 0;
                for (int q = from; q < to; q++) sum += cores[q];
                lvl = Math.Clamp(sum / (to - from) / 100, 0, 1); p = lvl > .85 ? warm : cool;
            }
            else { lvl = Lv(items[k]); p = ACols(items[k]); }
            ATube(Box(x0 + cw * k + (cw - tw) / 2, 16, tw, 164), Math.Max(.03, lvl), p, k + 1, scale: false);
        }
        BottomRow(items, 212);
    }

    // ---------------------------------------------------------------- Aurora U-Tube: a manometer, two parts push one liquid
    private void AgUTube(List<Item> items)
    {
        var a = items[0]; Item? b = items.Count > 1 ? items[1] : null; var rest = items.Skip(2).ToList();
        if (rest.Count == 0) Shift(14);
        float la = (float)Lv(a), lb = b != null ? (float)Lv(b) : (float)LvOf(a, LoadFill(a));
        var pa = ACols(a); var pb = b != null ? ACols(b) : new[] { auroraPal[1][0], auroraPal[1][1], auroraPal[1][2] };
        const float xl = 118, xr = 242, top = 26, bend = 122, rad = 62;
        using var u = new SKPath(); u.MoveTo(xl, top); u.LineTo(xl, bend); u.ArcTo(new SKRect(xl, bend - rad, xr, bend + rad), 180, -180, false); u.LineTo(xr, top);
        using var body = Stroked(u, 40, SKStrokeCap.Butt); using var inner = Stroked(u, 34, SKStrokeCap.Butt);
        using (var g = new SKPaint { IsAntialias = true, Color = A(pa[0], .2), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 12) }) c.DrawPath(body, g);
        Fill(body, W(14));
        float ya = bend - (bend - top - 8) * Math.Clamp(la, 0, 1), yb = bend - (bend - top - 8) * Math.Clamp(lb, 0, 1);
        c.Save(); c.ClipPath(inner, antialias: true);
        var area = Box(xl - 20, top, xr - xl + 40, bend + rad + 20 - top);
        Wave(xl - 20, xl + 20, ya, bend + 1, ASh(area, 1, new[] { pa[0], pa[1], pb[1] }), 1.2f, 1);
        Wave(xr - 20, xr + 20, yb, bend + 1, ASh(area, 1, new[] { pa[0], pa[1], pb[1] }), 1.2f, 4);
        Fill(Box(xl - 20, bend, xr - xl + 40, rad + 22), 0, ASh(area, 1, new[] { pa[0], pa[1], pb[1] }));
        RisingBubbles(new SKRect(xl - 14, ya + 2, xl + 14, bend), 6, 1); RisingBubbles(new SKRect(xr - 14, yb + 2, xr + 14, bend), 6, 2);
        c.Restore();
        Stroke(body, glassRim, .8f);
        Fill(Box(xl - 15.5f, top + 6, 2, bend - top - 6), 1, W(110)); Fill(Box(xr - 15.5f, top + 6, 2, bend - top - 6), 1, W(110));
        for (int k = 0; k <= 16; k++) { float y = top + 8 + (bend - top - 8) * k / 16f; bool big = k % 4 == 0; Line(180 - (big ? 14 : 8), y, 180 + (big ? 14 : 8), y, W(110), .7f); }
        SteelCap(Box(xl - 25, top - 8, 50, 9)); SteelCap(Box(xr - 25, top - 8, 50, 9));
        Effects(a, Box(xl - 20, top, 40, bend - top), ya, 1);
        Text(a.Value, 52, 84, Fonts.Exo, a.Big ? 20 : 17.5f, Palette.Warned(pal.Value, K(a)), maxW: 76); Text(a.Caption, 52, 100, Fonts.ExoSemi, 10.5f, Col(a), maxW: 76);
        if (b != null)
        {
            Effects(b, Box(xr - 20, top, 40, bend - top), yb, 4);
            Text(b.Value, 308, 84, Fonts.Exo, b.Big ? 20 : 17.5f, Palette.Warned(pal.Value, K(b)), maxW: 76); Text(b.Caption, 308, 100, Fonts.ExoSemi, 10.5f, Col(b), maxW: 76);
        }
        else { Text(Pct(LoadFill(a)), 308, 84, Fonts.Exo, 17.5f, pal.Value, maxW: 76); Text("LOAD", 308, 100, Fonts.ExoSemi, 10.5f, pb[0], maxW: 76); }
        if (rest.Count > 0) BottomRow(rest, 232);
    }

    // ---------------------------------------------------------------- Aurora Flowmeter: tapered glass, a steel float rides on the value
    private void AgFlow(List<Item> items) => Row(items, 42, 150, 18, 200, 216, true, (a, i, k, lv) =>
    {
        var p = ACols(i); int seed = k * 3 + 1; float bw = a.Width * .58f, f = (float)Math.Clamp(lv, 0, 1);
        using var tp = new SKPath(); tp.MoveTo(a.MidX - bw / 2, a.Bottom); tp.LineTo(a.Left, a.Top); tp.LineTo(a.Right, a.Top); tp.LineTo(a.MidX + bw / 2, a.Bottom); tp.Close();
        using (var g = new SKPaint { IsAntialias = true, Color = A(p[0], .2), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10) }) c.DrawPath(tp, g);
        Fill(tp, W(14));
        c.Save(); c.ClipPath(tp, antialias: true);
        Fill(a, 0, ASh(a, seed, p)); Fill(a, 0, ShadeH(a));
        RisingBubbles(new SKRect(a.MidX - bw / 2, a.Top + 3, a.MidX + bw / 2, a.Bottom - 3), 10, seed, 1.6f);
        c.Restore(); Stroke(tp, glassRim, .8f);
        float HalfAt(float y) => bw / 2 + (a.Width - bw) / 2 * (a.Bottom - y) / a.Height;
        float fy = a.Bottom - 16 - (a.Height - 30) * f + (animate ? 1.6f * MathF.Sin(t * 3 + seed) : 0), hw = HalfAt(fy) - 3.5f;
        using (var fl = new SKPath())
        {
            fl.MoveTo(a.MidX - hw, fy - 4); fl.LineTo(a.MidX + hw, fy - 4); fl.LineTo(a.MidX, fy + 11); fl.Close();
            var fr = new SKRect(a.MidX - hw, fy - 7, a.MidX + hw, fy + 11);
            Fill(fl, Hz(fr, (new SKColor(70, 74, 80), 0), (new SKColor(232, 238, 244), .5f), (new SKColor(90, 94, 100), 1)));
            Fill(new SKRect(a.MidX - hw, fy - 7, a.MidX + hw, fy - 4), .8f, Hz(fr, (new SKColor(90, 94, 100), 0), (new SKColor(245, 248, 252), .5f), (new SKColor(110, 114, 120), 1)));
        }
        for (int n = 0; n <= 10; n++) { float y = a.Bottom - 16 - (a.Height - 30) * n / 10f, ex = a.MidX + HalfAt(y); Line(ex + 2, y, ex + (n % 5 == 0 ? 8 : 5), y, W(120), .6f); }
        SteelCap(Box(a.Left - 5, a.Top - 7, a.Width + 10, 8)); SteelCap(Box(a.MidX - bw / 2 - 5, a.Bottom - 1, bw + 10, 8));
        return fy - 7;
    });

    // ---------------------------------------------------------------- Aurora Rings: the liquid runs around a glass ring
    private void AgRings(List<Item> items)
    {
        int n = items.Count, n1 = n > 3 ? (n + 1) / 2 : n;
        for (int row = 0; row < (n > 3 ? 2 : 1); row++)
        {
            int cnt = row == 0 ? n1 : n - n1; var xs = Centres(cnt, 170);
            float cw = Math.Min(LumenArt.Width / cnt, 170), R = Math.Min(cw / 2 - 15, n > 3 ? 36 : 68), th = Math.Max(9, R * .3f), cy = n > 3 ? (row == 0 ? 58 : 164) : 108;
            for (int k = 0; k < cnt; k++)
            {
                var i = items[row * n1 + k]; float x = xs[k], f = (float)Math.Clamp(Lv(i), 0, 1); var p = ACols(i); int seed = (row * n1 + k) * 3 + 1;
                var ring = new SKRect(x - R, cy - R, x + R, cy + R);
                using (var full = new SKPath())
                {
                    full.AddOval(ring); using var body = Stroked(full, th);
                    using (var g = new SKPaint { IsAntialias = true, Color = A(p[0], .2), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, th * .6f) }) c.DrawPath(body, g);
                    Fill(body, W(14));
                    if (f > .005f)
                    {
                        using var arc = new SKPath(); arc.AddArc(ring, 135, 270 * f);
                        StrokeSh(arc, ASh(ring, seed, p), th * .72f);
                        using var meas = new SKPathMeasure(arc); float L = meas.Length;
                        if (L > 12) for (int q = 0; q < 7; q++) { meas.GetPosition((t * 18 + q * L / 7) % L, out var pt); OvalLine(pt.X, pt.Y, .8f + q % 3 * .5f, .8f + q % 3 * .5f, W(170), .7f); }
                    }
                    Stroke(body, glassRim, .8f);
                }
                for (int q = 0; q <= 27; q++)
                {
                    float an = (135 + q * 10) * MathF.PI / 180, r1 = R + th / 2 + 2.5f, r2 = r1 + (q % 9 == 0 ? 6 : 3);
                    Line(x + r1 * MathF.Cos(an), cy + r1 * MathF.Sin(an), x + r2 * MathF.Cos(an), cy + r2 * MathF.Sin(an), W(110), .7f);
                }
                SteelCap(Box(x - R * .32f, cy + R - 4.5f, R * .64f, 9), R > 44);
                Text(i.Caption, x, cy - (R > 44 ? 14 : 9), Fonts.ExoSemi, 10.5f, Col(i), maxW: R * 1.25f);
                Text(i.Value, x, cy + (R > 44 ? 12 : 9), Fonts.Exo, R > 44 ? (i.Big ? 22 : 19) : (i.Big ? 16 : 14.5f), Palette.Warned(pal.Value, K(i)), maxW: R * 1.45f);
            }
        }
    }

    // ---------------------------------------------------------------- Aurora Helix: two glass spirals, the liquid climbs with the value
    private void AgHelix(List<Item> items) => Row(items, 50, 150, 18, 200, 216, true, (a, i, k, lv) =>
    {
        var p = ACols(i); int seed = k * 3 + 1; float cx = a.MidX, amp = a.Width / 2 - 6, top = a.Top + 6, bot = a.Bottom - 6, f = (float)Math.Clamp(lv, 0, 1), lvlY = bot - (bot - top) * f;
        Line(cx, top - 2, cx, bot + 2, W(30), 1.2f);
        using (var g = new SKPaint { IsAntialias = true, Color = A(p[0], .16), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10) }) c.DrawRect(new SKRect(a.Left + 4, lvlY, a.Right - 4, bot), g);
        using var sh = ASh(a, seed, p);
        using var wet = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, Shader = sh };
        using var dry = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
        const float pitch = .056f, step = 2;
        for (int pass = 0; pass < 2; pass++)
            for (int strand = 0; strand < 2; strand++)
                for (float y = bot; y > top; y -= step)
                {
                    float ph = y * pitch + strand * MathF.PI - t * .6f + seed, z = MathF.Cos(ph);
                    if ((z < 0) != (pass == 0)) continue;
                    float x0 = cx + amp * MathF.Sin(ph), x1 = cx + amp * MathF.Sin(ph - pitch * step), w = 9 + 3 * z;
                    if (y > lvlY) { wet.StrokeWidth = w; wet.Color = SKColors.White.WithAlpha((byte)(pass == 0 ? 120 : 255)); c.DrawLine(x0, y, x1, y - step, wet); }
                    else { dry.StrokeWidth = w; dry.Color = W((byte)(pass == 0 ? 14 : 30)); c.DrawLine(x0, y, x1, y - step, dry); }
                }
        SteelCap(Box(a.Left - 4, a.Top - 6, a.Width + 8, 9)); SteelCap(Box(a.Left - 4, a.Bottom - 3, a.Width + 8, 9));
        return lvlY;
    });

    // ---------------------------------------------------------------- Aurora Thermo: lab thermometers on an engraved steel scale
    private void AgThermo(List<Item> items) => Row(items, 48, 162, 8, 196, 212, true, (a, i, k, lv) =>
    {
        var p = ACols(i); int seed = k * 3 + 1; float x = a.MidX, top = a.Top + 16, bot = a.Bottom - 36, by = a.Bottom - 17, f = (float)Math.Clamp(lv, 0, 1), ly = bot - (bot - top) * f;
        Fill(a, 6, Hz(a, (Back(new SKColor(40, 44, 50)), 0), (Back(new SKColor(84, 90, 98)), .5f), (Back(new SKColor(34, 37, 42)), 1)));
        for (int n = 0; n <= 20; n++)
        {
            float y = bot - (bot - top) * n / 20f; bool major = n % 5 == 0;
            Line(x + 7, y, x + (major ? 16 : 12), y, new SKColor(230, 236, 242, 170), .7f); Line(x - 7, y, x - (major ? 16 : 12), y, new SKColor(230, 236, 242, 170), .7f);
        }
        using var th = new SKPath(); th.AddRoundRect(Box(x - 4.5f, top - 9, 9, bot - top + 14), 4.5f, 4.5f); th.AddCircle(x, by, 11);
        using (var g = new SKPaint { IsAntialias = true, Color = A(p[0], .28), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 7) }) c.DrawPath(th, g);
        Fill(th, W(18));
        c.Save(); c.ClipPath(th, antialias: true);
        var area = new SKRect(x - 12, top - 10, x + 12, a.Bottom);
        Fill(new SKRect(x - 2.6f, ly, x + 2.6f, by), 0, ASh(area, seed, p)); Oval(x, by, 8.6f, 8.6f, ASh(area, seed, p));
        c.Restore(); Stroke(th, glassRim, .8f);
        Fill(Box(x - 3, top - 4, 1.1f, bot - top), .5f, W(120)); Oval(x - 4, by - 4, 2.2f, 2.2f, W(120));
        return ly;
    });
}
