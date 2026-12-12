using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Glass tech: twelve heroes of glass, liquid and machinery (water-cooling parts, lab and industrial glass).
/// Drawn like the Lumen classics in a 360-wide space.</summary>
public sealed partial class LumenHero
{
    private float tdy;
    /// <summary>Moves the whole drawing (and its texts) down, to centre a scene that leaves its last row empty.</summary>
    private void Shift(float dy) { tdy = dy; c.Translate(0, dy); }
    /// <summary>A plain liquid: bright at the surface, the colour below, dark at the bottom.</summary>
    private static SKShader LiqV(float top, float bottom, SKColor col) =>
        V(new SKRect(0, top, 1, Math.Max(top + 1, bottom)), (Mx(col, SKColors.White, .85), 0), (col, .3f), (Darker(col, .62), 1));
    private static SKShader LiqR(float cx, float cy, float rad, SKColor col) =>
        Rad(cx - rad * .25f, cy - rad * .25f, rad * 1.3f, rad * 1.3f, (Mx(col, SKColors.White, .8), 0), (col, .38f), (Darker(col, .68), 1));
    private static readonly SKColor steelDark = new(30, 32, 36);
    private void Pipe(SKPath p, SKShader liquid, float glass, float speed)
    {
        using (var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = glass * 1.3f, Shader = liquid, Color = W(90), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, glass * .6f) }) c.DrawPath(p, g);
        Stroke(p, W(30), glass);
        using (var lq = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = glass * .66f, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round, Shader = liquid }) c.DrawPath(p, lq);
        if (animate) FlowDashes(p, speed);
        using var rim = Stroked(p, glass); Stroke(rim, A(glassRim, .5), .6f);
    }
    private void Fitting(float x, float y, bool vertical)
    {
        var fr = vertical ? Box(x - 9, y - 5, 18, 10) : Box(x - 5, y - 9, 10, 18);
        Fill(fr, 2, vertical ? Hz(fr, (steelDark, 0), (new SKColor(150, 156, 164), .5f), (new SKColor(40, 42, 46), 1)) : V(fr, (steelDark, 0), (new SKColor(150, 156, 164), .5f), (new SKColor(40, 42, 46), 1)));
    }
    private void ValueCaption(Item i, float x, float valueY, float capY, float maxW, float big = 20, float small = 17.5f)
    {
        Text(i.Value, x, valueY, Fonts.Exo, i.Big ? big : small, Palette.Warned(pal.Value, K(i)), maxW: maxW);
        Text(i.Caption, x, capY, Fonts.ExoSemi, 10.5f, Col(i), maxW: maxW);
    }

    /// <summary>Places round windows: up to three in one row with the value below, more in two rows with the value beside each.</summary>
    private (float X, float Cy, float R, float TextX, bool Side, float Cw)[] RoundCells(int n, float maxR, float singleCy)
    {
        var list = new List<(float, float, float, float, bool, float)>();
        if (n <= 3)
        {
            var xs = Centres(n, 150); float cw = Math.Min(LumenArt.Width / n, 150), R = Math.Min(cw / 2 - 12, maxR);
            for (int k = 0; k < n; k++) list.Add((xs[k], singleCy, R, xs[k], false, cw));
            return list.ToArray();
        }
        int n1 = (n + 1) / 2; float cw2 = (LumenArt.Width - 26) / n1, R2 = Math.Min(28, cw2 * .25f);
        for (int k = 0; k < n; k++)
        {
            int row = k < n1 ? 0 : 1, col = row == 0 ? k : k - n1, cnt = row == 0 ? n1 : n - n1; float left = 4 + (LumenArt.Width - 26 - cnt * cw2) / 2 + col * cw2;
            list.Add((left + R2 + 8, row == 0 ? 54 : 150, R2, left + R2 * 2 + 12 + (cw2 - R2 * 2 - 14) / 2, true, cw2));
        }
        return list.ToArray();
    }
    /// <summary>The pipe behind round windows: straight for one row, a U-turn on the right for two rows.</summary>
    private SKPath CellPipe(int n)
    {
        var p = new SKPath();
        if (n <= 3) { p.MoveTo(6, 78); p.LineTo(354, 78); }
        else { p.MoveTo(6, 54); p.LineTo(334, 54); p.ArcTo(16, 16, 0, SKPathArcSize.Small, SKPathDirection.Clockwise, 350, 70); p.LineTo(350, 134); p.ArcTo(16, 16, 0, SKPathArcSize.Small, SKPathDirection.Clockwise, 334, 150); p.LineTo(6, 150); }
        return p;
    }
    private void CellText(Item i, (float X, float Cy, float R, float TextX, bool Side, float Cw) cell, SKColor col, float valueY, float capY)
    {
        if (cell.Side)
        {
            float w = cell.Cw - cell.R * 2 - 14;
            Text(i.Caption, cell.TextX, cell.Cy - 17, Fonts.ExoSemi, 10.5f, col, maxW: w);
            Text(i.Value, cell.TextX, cell.Cy + 29, Fonts.Exo, i.Big ? 17 : 15, Palette.Warned(pal.Value, K(i)), maxW: w);
        }
        else
        {
            Text(i.Value, cell.X, valueY, Fonts.Exo, i.Big ? 20 : 17, Palette.Warned(pal.Value, K(i)), maxW: cell.Cw - 8);
            Text(i.Caption, cell.X, capY, Fonts.ExoSemi, 10.5f, col, maxW: cell.Cw - 8);
        }
    }

    // ---------------------------------------------------------------- Hardline Loop: reservoir, two blocks, glass hardline
    private void GtHardline(List<Item> items)
    {
        var a = items[0]; Item? b = items.Count > 1 ? items[1] : null; var rest = items.Skip(2).ToList();
        if (rest.Count == 0) Shift(16);
        var ca = Col(a); var cb = b != null ? Col(b) : Mx(ca, new SKColor(255, 80, 200), .7);
        SKShader Loop() => SKShader.CreateLinearGradient(new SKPoint(290, 10), new SKPoint(60, 200), new[] { ca, Mx(ca, cb, .5), cb }, null, SKShaderTileMode.Clamp);
        var blockA = Box(34, 44, 86, 76); var blockB = Box(40, 152, 214, 44); var res = Box(262, 34, 36, 112);
        using (var l1 = new SKPath()) { l1.MoveTo(280, 34); l1.LineTo(280, 24); l1.ArcTo(12, 12, 0, SKPathArcSize.Small, SKPathDirection.CounterClockwise, 268, 12); l1.LineTo(89, 12); l1.ArcTo(12, 12, 0, SKPathArcSize.Small, SKPathDirection.CounterClockwise, 77, 24); l1.LineTo(77, 44); using var sh = Loop(); Pipe(l1, sh, 12, 30); }
        using (var l2 = new SKPath()) { l2.MoveTo(77, 120); l2.LineTo(77, 152); using var sh = Loop(); Pipe(l2, sh, 12, 30); }
        using (var l3 = new SKPath()) { l3.MoveTo(254, 174); l3.LineTo(268, 174); l3.ArcTo(12, 12, 0, SKPathArcSize.Small, SKPathDirection.CounterClockwise, 280, 162); l3.LineTo(280, 146); using var sh = Loop(); Pipe(l3, sh, 12, 30); }
        SteelCap(Box(257, 28, 46, 8)); ATube(res, .78, new[] { ca, Mx(ca, cb, .5), cb }, 9); SteelCap(Box(257, 142, 46, 8));
        void Block(SKRect br, Item? it, SKColor col)
        {
            SoftGlow(br, 7, col, .28, 12);
            Fill(br, 7, Diag(br, (new SKColor(70, 74, 82), 0), (new SKColor(24, 26, 30), 1)));
            var win = Deflate(br, 6);
            Fill(win, 4, Diag(win, (A(col, .6), 0), (A(col, .2), 1)));
            for (float fx = win.Left + 5; fx < win.Right - 3; fx += 4) Line(fx, win.Top + 4, fx, win.Bottom - 4, W(55), .7f);
            Stroke(win, 4, A(glassRim, .5), .7f);
            foreach (var (sx, sy) in new[] { (br.Left + 3.5f, br.Top + 3.5f), (br.Right - 3.5f, br.Top + 3.5f), (br.Left + 3.5f, br.Bottom - 3.5f), (br.Right - 3.5f, br.Bottom - 3.5f) }) Oval(sx, sy, 1.5f, 1.5f, new SKColor(190, 196, 204));
            if (it == null) return;
            Fill(Box(br.MidX - 30, br.MidY - 14, 60, 28), 5, new SKColor(6, 8, 12, 205));
            Text(it.Value, br.MidX, br.MidY + 7, Fonts.Exo, it.Big ? 20 : 17.5f, Palette.Warned(pal.Value, K(it)), maxW: 56);
            Effects(it, br, br.Top + 4, it.Colour * 3 + 1);
        }
        Block(blockA, a, ca); Block(blockB, b, cb);
        Text(a.Caption, 37, 39, Fonts.ExoSemi, 10.5f, ca, Align.Left, maxW: 32);
        if (b != null) Text(b.Caption, 43, 147, Fonts.ExoSemi, 10.5f, cb, Align.Left, maxW: 28);
        Fitting(77, 44, true); Fitting(77, 120, true); Fitting(77, 152, true); Fitting(254, 174, false); Fitting(280, 34, true);
        if (rest.Count > 0) BottomRow(rest, 224);
    }

    // ---------------------------------------------------------------- Pump Reservoirs: pastel coolant, a return jet, the pump below
    private void GtPumpRes(List<Item> items) => Row(items, 46, 174, 8, 204, 220, true, (a, i, k, lv) =>
    {
        var col = Col(i); int seed = k * 3 + 1; float x = a.MidX, f = (float)Math.Clamp(lv, 0, 1);
        var tank = Box(a.Left, a.Top + 12, a.Width, 118); float top = tank.Bottom - 3 - (tank.Height - 8) * f;
        SoftGlow(tank, 5, col, .24, 12); Fill(tank, 5, W(15));
        c.Save(); using (var clip = RR(Deflate(tank, 2), 3.5f)) c.ClipPath(clip, antialias: true);
        using (var w = new SKPath())
        {
            w.MoveTo(tank.Left, tank.Bottom);
            for (float xx = tank.Left; xx <= tank.Right + 1; xx += 2) w.LineTo(xx, top + 2 * MathF.Sin(xx * .22f + t * 4) * MathF.Exp(-MathF.Abs(xx - x) / 14) + .8f * MathF.Sin(xx * .12f + t * 1.5f + seed));
            w.LineTo(tank.Right, tank.Bottom); w.Close();
            Fill(w, V(new SKRect(0, top, 1, tank.Bottom), (new SKColor(250, 252, 255), 0), (Mx(col, SKColors.White, .25), .35f), (Darker(col, .5), 1)));
        }
        Line(x, tank.Top + 12, x, top + 1, W(150), 1.8f);
        RisingBubbles(new SKRect(x - 10, top + 2, x + 10, Math.Min(tank.Bottom - 2, top + 52)), 8, seed, 2.4f);
        Fill(tank, 0, ShadeH(tank));
        c.Restore();
        Line(x, tank.Top + 2, x, tank.Top + 13, W(46), 4);
        Fill(Box(tank.Left + 3.5f, tank.Top + 8, 1.8f, tank.Height - 16), 1, W(110)); Stroke(tank, 5, glassRim, .8f);
        var cap = Box(a.Left - 3, a.Top + 2, a.Width + 6, 12); var basis = Box(a.Left - 5, tank.Bottom - 1, a.Width + 10, 44);
        Fill(cap, 3, Hz(cap, (new SKColor(14, 15, 18), 0), (new SKColor(74, 78, 86), .5f), (new SKColor(14, 15, 18), 1)));
        Fill(Box(x - 5, a.Top - 4, 10, 8), 1.5f, Hz(Box(x - 5, 0, 10, 1), (new SKColor(14, 15, 18), 0), (new SKColor(90, 94, 102), .5f), (new SKColor(14, 15, 18), 1)));
        Fill(basis, 5, Hz(basis, (new SKColor(14, 15, 18), 0), (new SKColor(70, 74, 82), .5f), (new SKColor(14, 15, 18), 1)));
        float hue = animate ? t * .6f + k : k;
        Fill(Box(basis.Left + 2, basis.Top + 1.5f, basis.Width - 4, 2.2f), 1, Hz(basis, (col, 0), (Mx(col, SKColors.White, .5 + .5 * Math.Sin(hue)), .5f), (Mx(col, new SKColor(150, 90, 255), .6), 1)));
        float cyi = basis.Top + 25, ia = t * (2.5f + 6 * (float)LoadFill(i));
        // the pump impeller behind a glass window: curved vanes that spin with the load, a chrome hub, the coolant glow
        using (var win = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x, cyi), 14, new[] { Mx(col, SKColors.Black, .55), new SKColor(8, 9, 12) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(x, cyi, 13.5f, win);
        using (var vane = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, StrokeCap = SKStrokeCap.Round, Color = Mx(col, new SKColor(220, 226, 234), .55) })
            for (int bl = 0; bl < 7; bl++)
            {
                float a0 = ia + bl * MathF.Tau / 7; using var vp = new SKPath();
                vp.MoveTo(x + 3.5f * MathF.Cos(a0), cyi + 3.5f * MathF.Sin(a0)); vp.QuadTo(x + 9 * MathF.Cos(a0 + .25f), cyi + 9 * MathF.Sin(a0 + .25f), x + 11.5f * MathF.Cos(a0 + .75f), cyi + 11.5f * MathF.Sin(a0 + .75f)); c.DrawPath(vp, vane);
            }
        using (var hub = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x - 1.2f, cyi - 1.2f), 4.5f, new[] { new SKColor(250, 252, 255), new SKColor(120, 126, 136), new SKColor(30, 32, 38) }, null, SKShaderTileMode.Clamp) }) c.DrawCircle(x, cyi, 3.6f, hub);
        OvalLine(x, cyi, 13.5f, 13.5f, new SKColor(200, 206, 214), 1.4f);
        using (var gl2 = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = col.WithAlpha(110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }) c.DrawCircle(x, cyi, 14.5f, gl2);
        return top;
    });

    // ---------------------------------------------------------------- Syringe Pumps: glass barrels, the plunger stands at the value
    private void GtSyringe(List<Item> items)
    {
        int n = items.Count; float rowH = Math.Min(56, 236f / n), y0 = 125 - rowH * n / 2;
        for (int k = 0; k < n; k++)
        {
            var i = items[k]; var col = Col(i); float y = y0 + k * rowH, th = Math.Clamp(rowH - 24, 14, 26), f = (float)Math.Clamp(Lv(i), 0, 1);
            Text(i.Caption, 28, y + 13, Fonts.ExoSemi, 10.5f, col, Align.Left, maxW: 130);
            Text(i.Value, 332, y + 14, Fonts.Exo, i.Big ? 17 : 15, Palette.Warned(pal.Value, K(i)), Align.Right, maxW: 110);
            var br = Box(62, y + rowH - th - 3, 196, th); float sx = br.Left + 3 + (br.Width - 12) * f;
            var st = Box(0, br.Top, 1, th);
            SoftGlow(new SKRect(br.Left, br.Top, sx, br.Bottom), 3, col, .24, 8);
            Fill(br, 3.5f, W(18));
            c.Save(); using (var clip = RR(Deflate(br, 1.8f), 2.4f)) c.ClipPath(clip, antialias: true);
            Fill(new SKRect(br.Left, br.Top, sx, br.Bottom), 0, LiqV(br.Top, br.Bottom, col));
            for (int q = 0; q < 7; q++)
            {
                float u = (Hs(k * 29 + q) + t * .06f) % 1f, bx = br.Left + 4 + u * Math.Max(1, sx - br.Left - 8), rr = .8f + 1.1f * Hs(k * 5 + q + 3);
                OvalLine(bx, br.Top + 4 + Hs(k * 3 + q + 60) * (th - 8), rr, rr, W(150), .7f);
            }
            Fill(new SKRect(sx + 6, br.MidY - 3, 292, br.MidY + 3), 0, V(st, (new SKColor(70, 74, 80), 0), (new SKColor(228, 234, 240), .5f), (new SKColor(80, 84, 90), 1)));
            Fill(new SKRect(sx - 1, br.Top + 1.5f, sx + 7, br.Bottom - 1.5f), 2, new SKColor(26, 28, 32));
            c.Restore();
            for (int q = 1; q < 20; q++) { float gx = br.Left + br.Width * q / 20f; Line(gx, br.Top + 1.5f, gx, br.Top + (q % 5 == 0 ? 7 : 4.5f), W(120), .6f); }
            Fill(Box(br.Left + 7, br.Top + 2.6f, br.Width - 14, 1.4f), 1, W(90)); Stroke(br, 3.5f, glassRim, .8f);
            var rodR = Box(258, br.MidY - 3, 36, 6); Fill(rodR, 0, V(st, (new SKColor(70, 74, 80), 0), (new SKColor(228, 234, 240), .5f), (new SKColor(80, 84, 90), 1)));
            var thumb = Box(292, br.Top - 3, 7, th + 6); Fill(thumb, 2, V(thumb, (new SKColor(70, 74, 80), 0), (new SKColor(228, 234, 240), .5f), (new SKColor(80, 84, 90), 1)));
            var flange = Box(256, br.Top - 4, 5, th + 8); Fill(flange, 1.5f, V(flange, (new SKColor(70, 74, 80), 0), (new SKColor(228, 234, 240), .5f), (new SKColor(80, 84, 90), 1)));
            Fill(Box(48, br.MidY - 2.5f, 14, 5), 0, V(st, (new SKColor(70, 74, 80), 0), (new SKColor(228, 234, 240), .5f), (new SKColor(80, 84, 90), 1)));
            Line(28, br.MidY, 49, br.MidY, new SKColor(200, 206, 214), 1.2f);
        }
    }

    // ---------------------------------------------------------------- Sight Glass: bolted round windows into a steel pipe
    private void GtSight(List<Item> items)
    {
        int n = items.Count; var cells = RoundCells(n, 56, 78); float R = cells[0].R, ring = Math.Max(5, R * .2f);
        using (var pipe = CellPipe(n))
        {
            float pw = R * .84f;
            using (var body = Stroked(pipe, pw, SKStrokeCap.Butt))
            {
                Fill(body, new SKColor(96, 102, 110));
                using var hi = Stroked(pipe, pw * .34f, SKStrokeCap.Butt); c.Save(); c.Translate(0, -pw * .16f); Fill(hi, new SKColor(170, 176, 184, 170)); c.Restore();
                using var lo = Stroked(pipe, pw * .3f, SKStrokeCap.Butt); c.Save(); c.Translate(0, pw * .33f); Fill(lo, new SKColor(30, 33, 38, 170)); c.Restore();
            }
        }
        foreach (float cy0 in cells.Select(x => x.Cy).Distinct())
            foreach (float fx in n <= 3 ? new[] { 10f, 350f } : new[] { 10f }) { var fr = Box(fx - 5, cy0 - R * .6f, 10, R * 1.2f); Fill(fr, 2, V(fr, (new SKColor(40, 44, 50), 0), (new SKColor(170, 176, 184), .3f), (new SKColor(90, 96, 104), .6f), (new SKColor(30, 33, 38), 1))); }
        for (int k = 0; k < n; k++)
        {
            var i = items[k]; var col = Col(i); var cell = cells[k]; float x = cell.X, cy = cell.Cy, f = (float)Math.Clamp(Lv(i), 0, 1); int seed = k * 3 + 1;
            using (var sw = SKShader.CreateSweepGradient(new SKPoint(x, cy), new[] { new SKColor(70, 76, 84), new SKColor(215, 220, 228), new SKColor(80, 86, 94), new SKColor(190, 196, 204), new SKColor(70, 76, 84) }, null))
            using (var rp = new SKPaint { IsAntialias = true, Shader = sw }) c.DrawCircle(x, cy, R + ring, rp);
            int nb = R > 40 ? 10 : 8; float br = Math.Max(1.6f, ring * .32f);
            for (int q = 0; q < nb; q++)
            {
                float an = q * MathF.PI * 2 / nb + .3f, bx = x + (R + ring * .5f) * MathF.Cos(an), by = cy + (R + ring * .5f) * MathF.Sin(an);
                Oval(bx, by, br, br, V(new SKRect(0, by - br, 1, by + br), (new SKColor(235, 238, 244), 0), (new SKColor(90, 96, 104), 1))); Line(bx - br * .6f, by, bx + br * .6f, by, steelDark, .7f);
            }
            Oval(x, cy, R, R, new SKColor(4, 8, 12));
            float top = cy + R - 2 * R * f;
            c.Save(); using (var clip = new SKPath()) { clip.AddCircle(x, cy, R - 1.5f); c.ClipPath(clip, antialias: true); }
            if (f > 0)
            {
                Wave(x - R, x + R, top, cy + R, LiqV(top, cy + R, col), Math.Min(2.2f, R * .05f), seed);
                RisingBubbles(new SKRect(x - R * .8f, top + 2, x + R * .8f, cy + R - 2), R > 40 ? 12 : 6, seed);
            }
            Oval(x, cy, R, R, Rad(x, cy, R, R, (new SKColor(0, 0, 0, 0), 0), (new SKColor(0, 0, 0, 0), .7f), (new SKColor(0, 0, 0, 170), 1)));
            c.Restore();
            using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1.5f, R * .05f), StrokeCap = SKStrokeCap.Round, Color = W(80) }) c.DrawArc(new SKRect(x - R * .85f, cy - R * .85f, x + R * .85f, cy + R * .85f), 205, 50, false, hl);
            for (int q = 0; q <= 4; q++) { float my = cy + R - 2 * R * q / 4f, hw = MathF.Sqrt(Math.Max(0, R * R - (my - cy) * (my - cy))); if (hw > R * .3f) Line(x + hw - R * .2f, my, x + hw - R * .06f, my, W(150), .7f); }
            Effects(i, new SKRect(x - R, cy - R, x + R, cy + R), top, seed);
            if (!cell.Side) { float pw = Math.Min(cell.Cw - 8, 88); var plate = Box(x - pw / 2, 152, pw, 52); Fill(plate, 5, V(plate, (Back(new SKColor(64, 68, 76)), 0), (Back(new SKColor(26, 28, 32)), 1))); }
            CellText(i, cell, col, 176, 194);
        }
    }

    // ---------------------------------------------------------------- Cryo Capsules: frosted glass, cold fog at the base
    private void GtCryo(List<Item> items) => Row(items, 48, 150, 22, 208, 224, true, (a, i, k, lv) =>
    {
        var col = Col(i); int seed = k * 3 + 1; float x = a.MidX, rad = a.Width / 2, f = (float)Math.Clamp(lv, 0, 1), top = a.Bottom - 4 - (a.Height - 10) * f;
        SoftGlow(a, rad, col, .3, 14); Fill(a, rad, new SKColor(200, 230, 255, 22));
        c.Save(); using (var clip = RR(Deflate(a, 2.4f), rad - 2.4f)) c.ClipPath(clip, antialias: true);
        if (f > 0)
        {
            Wave(a.Left, a.Right, top, a.Bottom, V(new SKRect(0, top, 1, a.Bottom), (new SKColor(240, 250, 255), 0), (Mx(col, SKColors.White, .2), .3f), (Darker(col, .6), 1)), 1.2f, seed);
            RisingBubbles(new SKRect(a.Left + 6, top + 2, a.Right - 6, a.Bottom - 4), 6, seed, .5f);
        }
        for (int q = 0; q < 110; q++)
        {   // frost needles growing in from the glass wall
            float y = a.Top + 3 + Hs(seed * 41 + q) * (a.Height - 6), dEnd = Math.Min(y - a.Top, a.Bottom - y);
            float wall = dEnd < rad ? rad - MathF.Sqrt(Math.Max(0, rad * rad - (rad - dEnd) * (rad - dEnd))) : 0;
            float inset = wall + 1.5f + MathF.Pow(Hs(seed * 43 + q + 7), 3) * 7, fx = Hs(seed * 47 + q) < .5f ? a.Left + inset : a.Right - inset;
            float len = 1 + 2 * Hs(seed * 53 + q), an = Hs(seed * 59 + q) * MathF.PI;
            Line(fx - len * MathF.Cos(an), y - len * MathF.Sin(an), fx + len * MathF.Cos(an), y + len * MathF.Sin(an), new SKColor(235, 248, 255, 150), .55f);
        }
        Fill(a, 0, ShadeH(a));
        c.Restore();
        Fill(Box(a.Left + 5, a.Top + rad * .9f, 2, a.Height - rad * 1.8f), 1, W(110)); Stroke(a, rad, new SKColor(220, 240, 255, 170), .9f);
        var topCap = Box(x - 19, a.Top - 10, 38, 14); var basis = Box(a.Left - 5, a.Bottom - 5, a.Width + 10, 17);
        Fill(topCap, 4, SteelH(topCap)); Fill(Box(x - 3, a.Top - 16, 6, 7), 0, SteelH(Box(x - 3, 0, 6, 1))); Fill(basis, 4, SteelH(basis));
        int lit = 1 + (int)Math.Round(f * 4);
        for (int q = 0; q < 5; q++) Fill(Box(x - 15.5f + q * 6.6f, basis.Top + 6.5f, 4.6f, 2.2f), 1, q < lit ? col : new SKColor(40, 50, 60));
        using (var fog = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) })
            for (int q = 0; q < 7; q++)
            {
                float u = animate ? (t * (.18f + .02f * q) + q * .37f) % 1f : (q * .37f) % 1f;
                fog.Color = new SKColor(220, 240, 255, (byte)(80 * MathF.Sin(MathF.PI * u)));
                c.DrawOval(x + (q - 3) * 6 + 5 * MathF.Sin(t + q), basis.Bottom + 2 + 12 * u, 11 + 8 * u, 3.5f + 2 * u, fog);
            }
        return top;
    });

    // ---------------------------------------------------------------- Ferrofluid: a magnetic liquid grows spikes
    private void GtFerro(List<Item> items) => Row(items, 62, 116, 12, 198, 214, true, (a, i, k, lv) =>
    {
        var col = Col(i); int seed = k * 3 + 1; float x = a.MidX, f = (float)Math.Clamp(lv, 0, 1), load = (float)Math.Clamp(LoadFill(i), 0, 1);
        var frame = new SKRect(a.Left - 2.5f, a.Top - 2.5f, a.Right + 2.5f, a.Bottom + 2.5f);
        Fill(frame, 9, Diag(frame, (new SKColor(96, 102, 110), 0), (new SKColor(30, 32, 36), .5f), (new SKColor(112, 118, 126), 1)));
        // dark glass, lit from below by the load colour, so the black spikes shine like real ferrofluid
        Fill(a, 7, Rad(x, a.Bottom - 14, a.Height * 1.1f, a.Height * 1.1f, (Mx(col, SKColors.Black, .2), 0), (Mx(col, SKColors.Black, .72), .45f), (new SKColor(6, 7, 10), 1)));
        c.Save(); using (var clip = RR(Deflate(a, 1.5f), 6)) c.ClipPath(clip, antialias: true);
        using (var ff = new SKPath())
        {
            float baseY = a.Bottom - 16, half = a.Width * .36f; int ns = 9; float sw = half * 2 / ns;
            ff.MoveTo(a.Left, a.Bottom); ff.LineTo(a.Left, baseY + 8); ff.QuadTo(x - half - 6, baseY + 7, x - half, baseY + 2);
            for (int q = 0; q < ns; q++)
            {
                float sx0 = x - half + q * sw, u = (q + .5f) / ns, env = MathF.Sin(MathF.PI * u);
                float h = (6 + (a.Height - 34) * f) * MathF.Pow(env, 1.4f) * (animate ? 1 - .12f * load + .12f * load * MathF.Sin(t * 5 + q * 2.3f + seed) : 1);
                float by0 = baseY + 2 - 8 * env;
                ff.QuadTo(sx0 + sw * .38f, by0, sx0 + sw * .5f, by0 - h); ff.QuadTo(sx0 + sw * .62f, by0, sx0 + sw, baseY + 2 - 8 * MathF.Sin(MathF.PI * (q + 1f) / ns));
            }
            ff.QuadTo(x + half + 6, baseY + 7, a.Right, baseY + 8); ff.LineTo(a.Right, a.Bottom); ff.Close();
            Fill(ff, Hz(new SKRect(x - half, 0, x + half, 1), (new SKColor(2, 2, 4), 0), (new SKColor(40, 42, 50), .25f), (new SKColor(4, 4, 6), .5f), (new SKColor(32, 34, 42), .75f), (new SKColor(2, 2, 4), 1)));
            Stroke(ff, A(Mx(col, SKColors.White, .75), .85), .9f);
        }
        c.Restore();
        Fill(Box(a.Left + 4, a.Top + 8, 1.8f, a.Height - 20), 1, W(90)); Stroke(a, 7, A(Mx(col, SKColors.White, .8), .7), .9f);
        var coil = Box(x - 22, a.Bottom + 7, 44, 22); Fill(coil, 3, new SKColor(50, 54, 60));
        for (float wx = coil.Left + 4; wx <= coil.Right - 3; wx += 4) Line(wx, coil.Top + 2.5f, wx, coil.Bottom - 2.5f, new SKColor(214, 132, 66), 2.2f);
        Glow(x, a.Bottom + 5, 26, 4, new SKColor(255, 190, 110), .25 + .5 * load);
        return a.Top;
    });

    // ---------------------------------------------------------------- Distro Plate: milled acrylic, two round chambers
    private void GtDistro(List<Item> items)
    {
        var main = items.Take(2).ToList(); var rest = items.Skip(2).ToList();
        if (rest.Count == 0) Shift(16);
        var plate = Box(6, 4, 348, 194);
        Fill(plate, 10, Diag(plate, (W(34), 0), (W(10), .5f), (W(26), 1))); Stroke(plate, 10, A(glassRim, .5), 1);
        var ca = Col(main[0]); var cb = main.Count > 1 ? Col(main[1]) : Mx(ca, new SKColor(255, 80, 200), .7);
        SKShader Sh() => SKShader.CreateLinearGradient(new SKPoint(30, 10), new SKPoint(330, 190), new[] { ca, Mx(ca, cb, .5), cb }, null, SKShaderTileMode.Clamp);
        var ch = new List<SKPath>(); (float X, float Y, float R)[] cham;
        if (main.Count > 1)
        {
            cham = new[] { (104f, 62f, 44f), (252f, 138f, 44f) };
            var p1 = new SKPath(); p1.MoveTo(36, 4); p1.LineTo(36, 50); p1.ArcTo(12, 12, 0, SKPathArcSize.Small, SKPathDirection.CounterClockwise, 48, 62); p1.LineTo(104, 62); ch.Add(p1);
            var p2 = new SKPath(); p2.MoveTo(104, 62); p2.LineTo(312, 62); p2.ArcTo(14, 14, 0, SKPathArcSize.Small, SKPathDirection.Clockwise, 326, 76); p2.LineTo(326, 124); p2.ArcTo(14, 14, 0, SKPathArcSize.Small, SKPathDirection.Clockwise, 312, 138); p2.LineTo(252, 138); ch.Add(p2);
            var p3 = new SKPath(); p3.MoveTo(252, 138); p3.LineTo(70, 138); p3.ArcTo(12, 12, 0, SKPathArcSize.Small, SKPathDirection.CounterClockwise, 58, 150); p3.LineTo(58, 198); ch.Add(p3);
        }
        else
        {
            cham = new[] { (180f, 100f, 56f) };
            var p1 = new SKPath(); p1.MoveTo(36, 4); p1.LineTo(36, 88); p1.ArcTo(12, 12, 0, SKPathArcSize.Small, SKPathDirection.CounterClockwise, 48, 100); p1.LineTo(180, 100); ch.Add(p1);
            var p2 = new SKPath(); p2.MoveTo(180, 100); p2.LineTo(312, 100); p2.ArcTo(12, 12, 0, SKPathArcSize.Small, SKPathDirection.Clockwise, 324, 112); p2.LineTo(324, 198); ch.Add(p2);
        }
        c.Save(); using (var pc = RR(plate, 10)) c.ClipPath(pc, antialias: true);
        foreach (var p0 in ch)
        {
            using (var sh = Sh()) using (var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 18, Shader = sh, Color = W(80), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) }) c.DrawPath(p0, g);
            Stroke(p0, new SKColor(0, 0, 0, 150), 15); StrokeSh(p0, Sh(), 11);
            if (animate) FlowDashes(p0, 32);
            p0.Dispose();
        }
        c.Restore();
        for (int k = 0; k < main.Count; k++)
        {
            var i = main[k]; var col = k == 0 ? ca : cb; var (x, y, R) = cham[k];
            Oval(x, y, R + 3, R + 3, new SKColor(0, 0, 0, 170)); Oval(x, y, R, R, LiqR(x, y, R, col));
            float spin = animate ? t * (40 + 110 * (float)LoadFill(i)) : 40;
            using (var sw = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, StrokeCap = SKStrokeCap.Round, Color = W(110) })
                for (int q = 0; q < 4; q++) c.DrawArc(new SKRect(x - R + 5 + q * 4, y - R + 5 + q * 4, x + R - 5 - q * 4, y + R - 5 - q * 4), spin + q * 70, 60, false, sw);
            OvalLine(x, y, R + 3, R + 3, glassRim, .9f);
            Oval(x, y, R * .6f, R * .6f, new SKColor(6, 8, 12, 212));
            Text(i.Value, x, y + 3, Fonts.Exo, i.Big ? 19 : 17, Palette.Warned(pal.Value, K(i)), maxW: R * 1.1f);
            Text(i.Caption, x, y + 17, Fonts.ExoSemi, 10.5f, col, maxW: R);
            Effects(i, new SKRect(x - R, y - R, x + R, y + R), y - R * .5f, k * 3 + 1);
        }
        foreach (var (sx, sy) in new[] { (16f, 14f), (344f, 14f), (16f, 188f), (344f, 188f), (180f, 14f), (180f, 188f) }) Oval(sx, sy, 3.2f, 3.2f, V(new SKRect(0, sy - 3, 1, sy + 3), (new SKColor(225, 230, 236), 0), (new SKColor(80, 86, 94), 1)));
        if (rest.Count > 0) BottomRow(rest, 224);
    }

    // ---------------------------------------------------------------- Microfluidic Chip: droplets travel into glass chambers
    private void GtChip(List<Item> items)
    {
        int n = items.Count; float rowH = Math.Min(58, 232f / n), y0 = 125 - rowH * n / 2;
        var slide = Box(6, y0 - 4, 348, rowH * n + 8);
        Fill(slide, 7, Diag(slide, (new SKColor(190, 230, 255, 30), 0), (new SKColor(190, 230, 255, 8), .5f), (new SKColor(190, 230, 255, 24), 1))); Stroke(slide, 7, new SKColor(210, 235, 255, 110), .8f);
        for (int k = 0; k < n; k++)
        {
            var i = items[k]; var col = Col(i); float y = y0 + (k + .5f) * rowH + 3, hgt = Math.Clamp(rowH - 16, 20, 40), f = (float)Math.Clamp(Lv(i), 0, 1), ampS = Math.Min(10, rowH * .2f);
            var chm = Box(200, y - hgt / 2, 142, hgt);
            using (var path = new SKPath())
            {
                path.MoveTo(34, y);
                for (float x = 34; x <= 150; x += 1.5f) path.LineTo(x, y + (x > 58 && x < 142 ? ampS * MathF.Sin((x - 58) * .3f) : 0));
                path.LineTo(200, y);
                Stroke(path, W(26), 4.5f); Stroke(path, A(col, .45), 2.5f);
                float ph = animate ? -t * (18 + 34 * f) % 32f : 0;
                using var fx1 = SKPathEffect.CreateDash(new[] { 7f, 25f }, ph);
                using (var dg = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 7, StrokeCap = SKStrokeCap.Round, Color = A(col, .35), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3), PathEffect = fx1 }) c.DrawPath(path, dg);
                using (var dp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3.5f, StrokeCap = SKStrokeCap.Round, Color = col, PathEffect = fx1 }) c.DrawPath(path, dp);
            }
            Oval(34, y, 7, 7, Rad(31, y - 3, 10, 10, (SKColors.White, 0), (col, .5f), (Darker(col, .7), 1))); OvalLine(34, y, 9, 9, new SKColor(230, 240, 250, 170), .8f);
            SoftGlow(chm, 9, col, .2, 8); Fill(chm, 9, new SKColor(0, 0, 0, 150));
            c.Save(); using (var clip = RR(Deflate(chm, 2), 7)) c.ClipPath(clip, antialias: true);
            float fxe = chm.Left + 2 + (chm.Width - 4) * f;
            if (f > 0)
                using (var w = new SKPath())
                {
                    w.MoveTo(chm.Left, chm.Top);
                    for (float yy = chm.Top; yy <= chm.Bottom + 1; yy += 2) w.LineTo(fxe + 1.6f * MathF.Sin(yy * .2f + t * 2 + k), yy);
                    w.LineTo(chm.Left, chm.Bottom); w.Close(); Fill(w, LiqV(chm.Top, chm.Bottom, col));
                }
            c.Restore(); Stroke(chm, 9, new SKColor(225, 238, 250, 160), .8f);
            Fill(Box(chm.MidX - 27, y - 11, 54, 22), 8, new SKColor(6, 8, 12, 170));
            Text(i.Value, chm.MidX, y + 6, Fonts.Exo, i.Big ? 17 : 15, Palette.Warned(pal.Value, K(i)), maxW: 50);
            Text(i.Caption, 48, y - ampS - 4, Fonts.ExoSemi, 10.5f, col, Align.Left, maxW: 110);
        }
    }

    // ---------------------------------------------------------------- Glass Engine: pistons on an overhead crankshaft press the liquid
    private void GtEngine(List<Item> items)
    {
        var xs = Centres(items.Count); var bar = Box(xs[0] - 34, 6, xs[^1] - xs[0] + 68, 8);
        Fill(bar, 3, SteelV(bar));
        Row(items, 44, 144, 26, 202, 218, true, (a, i, k, lv) =>
        {
            var col = Col(i); int seed = k * 3 + 1; float x = a.MidX, f = (float)Math.Clamp(lv, 0, 1), load = (float)Math.Clamp(LoadFill(i), 0, 1);
            float ang = Phase.Of($"gtA{k}", t, 2.5f + 8 * load) + k * 1.7f, ph = 17, surface = a.Bottom - 3 - (a.Height - ph - 12) * f + (animate ? 2.6f * MathF.Sin(ang) : 0), py = surface - ph;
            SoftGlow(a, 4, col, .22, 10); Fill(a, 4, W(15));
            c.Save(); using (var clip = RR(Deflate(a, 1.8f), 3)) c.ClipPath(clip, antialias: true);
            float heat = animate ? .5f + .5f * MathF.Sin(ang) : .5f;
            Fill(new SKRect(a.Left, surface, a.Right, a.Bottom), 0, V(new SKRect(0, surface, 1, a.Bottom), (Mx(col, SKColors.White, .45 + .4 * heat), 0), (col, .35f), (Darker(col, .55), 1)));
            RisingBubbles(new SKRect(a.Left + 5, surface + 2, a.Right - 5, a.Bottom - 3), 6, seed, 1.5f);
            Fill(a, 0, ShadeH(a));
            var pr = new SKRect(a.Left + 2, py, a.Right - 2, surface);
            Fill(pr, 2, SteelH(pr)); Line(pr.Left, py + 5, pr.Right, py + 5, new SKColor(20, 22, 26), 1.2f); Line(pr.Left, py + 9, pr.Right, py + 9, new SKColor(20, 22, 26), 1.2f);
            c.Restore();
            float pinX = x + 5 * MathF.Cos(ang), pinY = 10;
            using (var rod = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5, StrokeCap = SKStrokeCap.Round, Shader = SteelH(Box(x - 6, 0, 12, 1)) }) { c.DrawLine(x, py + 3, pinX, pinY, rod); rod.Shader?.Dispose(); }
            Oval(pinX, pinY, 3.6f, 3.6f, new SKColor(230, 234, 240));
            Fill(Box(a.Left + 3.5f, a.Top + 8, 1.8f, a.Height - 16), 1, W(100)); Stroke(a, 4, glassRim, .8f);
            var head = Box(a.Left - 3, a.Top - 4, a.Width + 6, 8); Fill(head, 2, SteelH(head)); var foot = Box(a.Left - 3, a.Bottom - 2, a.Width + 6, 8); Fill(foot, 2, SteelH(foot));
            return surface;
        });
    }

    // ---------------------------------------------------------------- Flow Wheels: paddle wheels in the coolant stream
    private void GtFlowWheel(List<Item> items)
    {
        int n = items.Count; var cells = RoundCells(n, 58, 78); float R = cells[0].R;
        var first = Col(items[0]); var last = Col(items[^1]);
        using (var pipe = CellPipe(n))
        {
            float gw = Math.Max(8, R * .34f);
            using var sh = SKShader.CreateLinearGradient(new SKPoint(6, 40), new SKPoint(354, 160), new[] { first, last }, null, SKShaderTileMode.Clamp);
            Stroke(pipe, W(28), gw);
            using (var lq = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = gw * .68f, StrokeJoin = SKStrokeJoin.Round, Shader = sh }) c.DrawPath(pipe, lq);
            if (animate) FlowDashes(pipe, 36);
            using var rim = Stroked(pipe, gw, SKStrokeCap.Butt); Stroke(rim, A(glassRim, .5), .6f);
        }
        for (int k = 0; k < n; k++)
        {
            var i = items[k]; var col = Col(i); var cell = cells[k]; float x = cell.X, cy = cell.Cy, load = (float)Math.Clamp(LoadFill(i), 0, 1); int seed = k * 3 + 1;
            using (var sw = SKShader.CreateSweepGradient(new SKPoint(x, cy), new[] { new SKColor(70, 76, 84), new SKColor(215, 220, 228), new SKColor(80, 86, 94), new SKColor(190, 196, 204), new SKColor(70, 76, 84) }, null))
            using (var rp = new SKPaint { IsAntialias = true, Shader = sw }) c.DrawCircle(x, cy, R + Math.Max(3, R * .11f), rp);
            Oval(x, cy, R, R, LiqR(x, cy, R, col));
            c.Save(); c.RotateDegrees(animate ? Phase.Of($"gtR{k}", t, 30 + 320 * load) + k * 25 : 20 + k * 25, x, cy);
            for (int bl = 0; bl < 6; bl++)
            {
                c.Save(); c.RotateDegrees(bl * 60, x, cy);
                using var bp = new SKPath(); bp.MoveTo(x, cy - R * .12f); bp.QuadTo(x + R * .33f, cy - R * .33f, x + R * .13f, cy - R * .87f); bp.LineTo(x - R * .05f, cy - R * .82f); bp.QuadTo(x + R * .05f, cy - R * .42f, x - R * .07f, cy - R * .12f); bp.Close();
                Fill(bp, new SKColor(248, 250, 253, 225)); c.Restore();
            }
            c.Restore();
            Oval(x, cy, R * .3f, R * .3f, Rad(x - R * .07f, cy - R * .07f, R * .38f, R * .38f, (new SKColor(240, 244, 250), 0), (new SKColor(60, 64, 72), 1)));
            using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1.5f, R * .05f), StrokeCap = SKStrokeCap.Round, Color = W(90) }) c.DrawArc(new SKRect(x - R * .86f, cy - R * .86f, x + R * .86f, cy + R * .86f), 205, 50, false, hl);
            OvalLine(x, cy, R, R, glassRim, .8f);
            Effects(i, new SKRect(x - R, cy - R, x + R, cy + R), cy - R * .6f, seed);
            CellText(i, cell, col, 172, 190);
        }
    }

    // ---------------------------------------------------------------- Distillation Column: eight bubbling trays, warm below, cool above
    private void GtColumn(List<Item> items)
    {
        var col0 = Box(26, 16, 104, 204); var cores = r.Cores; int n = items.Count;
        SoftGlow(col0, 14, new SKColor(120, 160, 255), .16, 14); Fill(col0, 14, W(14));
        c.Save(); using (var clip = RR(Deflate(col0, 2), 12)) c.ClipPath(clip, antialias: true);
        for (int k = 0; k < 8; k++)
        {
            double ld;
            if (cores.Count > 0) { int from = k * cores.Count / 8, to = Math.Max(from + 1, (k + 1) * cores.Count / 8); double sum = 0; for (int q = from; q < to && q < cores.Count; q++) sum += cores[q]; ld = Math.Clamp(sum / (to - from) / 100, 0, 1); if (from >= cores.Count) ld = 0; }
            else ld = Math.Clamp(items[k % n].Fill, 0, 1);
            float yb = col0.Bottom - 7 - k * 24.4f, h = 3 + 15 * (float)ld;
            var colr = Mx(new SKColor(255, 110, 60), new SKColor(60, 220, 255), k / 7.0);
            using (var w = new SKPath())
            {
                w.MoveTo(col0.Left, yb);
                for (float x = col0.Left; x <= col0.Right + 1; x += 2) w.LineTo(x, yb - h + 1.2f * (float)ld * MathF.Sin(x * .22f + t * 5 + k));
                w.LineTo(col0.Right, yb); w.Close(); Fill(w, LiqV(yb - h, yb, colr));
            }
            RisingBubbles(new SKRect(col0.Left + 6, yb - h - 6, col0.Right - 6, yb - 1), 5, k + 11, 1 + 2 * (float)ld);
            var tray = Box(col0.Left, yb, col0.Width, 3); Fill(tray, 0, SteelV(tray));
            for (float hx = col0.Left + 9; hx < col0.Right - 5; hx += 11) Fill(Box(hx, yb + 1, 4, 1.4f), 0, new SKColor(10, 12, 16));
        }
        Fill(col0, 0, ShadeH(col0));
        c.Restore();
        Fill(Box(col0.Left + 5, col0.Top + 16, 2.2f, col0.Height - 32), 1, W(100)); Stroke(col0, 14, glassRim, .9f);
        SteelCap(Box(col0.Left + 10, col0.Top - 9, col0.Width - 20, 11)); SteelCap(Box(col0.Left + 6, col0.Bottom - 2, col0.Width - 12, 12));
        float rowH = Math.Min(46, 208f / n), y0 = 118 - rowH * n / 2;
        for (int k = 0; k < n; k++)
        {
            var i = items[k]; var col = Col(i); float y = y0 + k * rowH, f = (float)Math.Clamp(Lv(i), 0, 1);
            Text(i.Caption, 158, y + 15, Fonts.ExoSemi, 10.5f, col, Align.Left, maxW: 80);
            Text(i.Value, 338, y + 17, Fonts.Exo, i.Big ? 20 : 16, Palette.Warned(pal.Value, K(i)), Align.Right, maxW: 96);
            var barR = Box(158, y + rowH - 12, 180, 5); Fill(barR, 2.5f, W(20));
            if (f > 0) { var fr = Box(158, barR.Top, Math.Max(5, 180 * f), 5); Fill(fr, 2.5f, Hz(fr, (Darker(col, .25), 0), (Mx(col, SKColors.White, .3), 1))); }
            Stroke(barR, 2.5f, A(glassRim, .35), .6f);
        }
    }

    // ---------------------------------------------------------------- Power Cells: glass cells charge up with the value
    private void GtCells(List<Item> items) => Row(items, 40, 146, 28, 206, 222, true, (a, i, k, lv) =>
    {
        var col = Col(i); int seed = k * 3 + 1; float x = a.MidX, f = (float)Math.Clamp(lv, 0, 1), top = a.Bottom - 3 - (a.Height - 6) * f;
        SoftGlow(a, 7, col, .26, 11); Fill(a, 7, W(15));
        c.Save(); using (var clip = RR(Deflate(a, 1.8f), 5.5f)) c.ClipPath(clip, antialias: true);
        if (f > 0) { Wave(a.Left, a.Right, top, a.Bottom, LiqV(top, a.Bottom, col), 1.1f, seed); RisingBubbles(new SKRect(x - 6, top + 2, x + 6, a.Bottom - 3), 7, seed, 1.4f); }
        Fill(a, 0, ShadeH(a));
        c.Restore();
        var rod = Box(x - 1.8f, a.Top - 8, 3.6f, a.Height + 6); Fill(rod, 0, SteelH(rod));
        for (int q = 1; q < 5; q++)
        {
            float ry = a.Bottom - a.Height * q / 5f; bool on = ry > top;
            if (on) { using var g = new SKPaint { IsAntialias = true, Color = A(col, .5), StrokeWidth = 4.5f, Style = SKPaintStyle.Stroke, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f) }; c.DrawLine(a.Left - 1, ry, a.Right + 1, ry, g); }
            Line(a.Left - 1.5f, ry, a.Right + 1.5f, ry, on ? Mx(col, SKColors.White, .25) : new SKColor(90, 96, 104), 1.8f);
        }
        Fill(Box(a.Left + 3.5f, a.Top + 8, 1.8f, a.Height - 16), 1, W(100)); Stroke(a, 7, glassRim, .8f);
        var capT = Box(a.Left - 3, a.Top - 9, a.Width + 6, 12); var capB = Box(a.Left - 3, a.Bottom - 3, a.Width + 6, 12);
        Fill(capT, 3, SteelH(capT)); Fill(capB, 3, SteelH(capB));
        var cu = Box(x - 7, a.Top - 19, 14, 11); Fill(cu, 2, Hz(cu, (new SKColor(120, 60, 20), 0), (new SKColor(255, 200, 130), .5f), (new SKColor(130, 66, 24), 1)));
        Line(x - 3, cu.MidY, x + 3, cu.MidY, new SKColor(60, 30, 10), 1.2f); Line(x, cu.MidY - 3, x, cu.MidY + 3, new SKColor(60, 30, 10), 1.2f);
        return top;
    });
}
