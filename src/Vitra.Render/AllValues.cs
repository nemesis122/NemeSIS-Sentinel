using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>All values: heroes that show every reading (temperature, load, power, fans, memory, drives, network) on top.
/// They fill whatever box they get: the layout counts how many values fit legibly and leaves out the least important ones.</summary>
public sealed partial class LumenHero
{
    private sealed record AV(string Key, string Label, string Value, double Fill, SKColor Col, int Side, bool Big, double? Temp, double Load, int Prio);
    private float vu = 10.5f, vH = 300;
    private int vK, vCi;
    private readonly Dictionary<string, float> lvCache = new();
    private float vt = 1;   // texts grow when a design shows few values
    private float Ls => Math.Max(9.5f * vt, vu);
    /// <summary>Values on top are never smaller than the values in the panels below (18 there); vf is that size in this drawing's units.</summary>
    private float vf;
    /// <summary>The size of the values in the panels below; values on top are at least this large (0 = no floor).</summary>
    public static float ValueFloor = 18f;
    /// <summary>How large the values on top may grow when there is room (19 = about the size of the values in the panels below).
    /// With four values per side there is room, so they grow well beyond the panels.</summary>
    public static float ValueCap = 28f;
    private static float CapK => Math.Max(1, ValueCap / 19f);
    private float Vs => Math.Max(Math.Max(12.5f * vt, vu), vf);
    private float VsBig => Math.Max(Math.Max(20, vu), Vs * 1.15f);
    private float CellMin => Math.Max(2.7f * Ls, 2.6f * Vs) + 2;
    private int PerRow => Math.Max(1, (int)(352 / CellMin));
    private static readonly SKColor[] coolPal = { new(60, 230, 200), new(60, 200, 255), new(120, 150, 255), new(90, 255, 160), new(160, 120, 255), new(80, 220, 255), new(60, 255, 220), new(77, 124, 255), new(140, 235, 120), new(110, 190, 255) };
    private static readonly SKColor[] warmPal = { new(255, 120, 140), new(255, 150, 70), new(255, 90, 190), new(255, 190, 80), new(230, 110, 255), new(255, 130, 110), new(255, 100, 160), new(255, 210, 90), new(255, 110, 90), new(240, 140, 220) };

    private List<AV> GridVals(float h, bool texts = true) => Vals(GridCap(h, texts), GridRows(h, texts) == 2 ? PerRow : 0);
    private List<AV> BigVals(float frac, bool texts = true) { frac = Math.Min(frac, BigFrac); return Vals(BigCap(frac, texts), GridRows(vH * (1 - frac), texts) == 2 ? PerRow + 1 : 0); }
    private const float BigFrac = .4f;
    private List<AV> ColVals(bool inside) => Vals(ColsCap(inside), ColsCap(inside) / 2);
    /// <summary>How many values of the processor side and of the graphics side a hero shows at most.</summary>
    public static int MaxPerSide = 4;
    private float vz = 1;
    private List<AV> Vals(int max, int perSide = 0)
    {
        var list = new List<AV>(); var cnt = new int[2];
        void Add(string key, string label, string value, double fill, int side, bool big, double? temp, double load, int prio)
        {
            var pl = side == 0 ? coolPal : warmPal; var col = pl[cnt[side]++ % pl.Length];
            if (temp != null) col = Palette.Warned(col, pal.TempK(temp));
            list.Add(new AV(key, label, value, Math.Clamp(double.IsFinite(fill) ? fill : 0, 0, 1), col, side, big, temp, load, prio));
        }
        void Rows(IEnumerable<Row> rows, int side, double load)
        {
            foreach (var x in rows)
            {
                var (lab, prio) = x.Tone switch
                {
                    Tone.Load => ("LOAD", 1), Tone.Power => ("PWR", 2), Tone.Fan => (x.Label.StartsWith("Pump") ? "PUMP" : "FAN", 3), Tone.Vram => ("VRAM", 4),
                    Tone.Clock => ("CLK", 8), Tone.Volt => ("VOLT", 10), Tone.Hot => x.Label.StartsWith("Mem") ? ("MEM", 9) : ("HOT", 7),
                    _ => (x.Label.Length > 4 ? x.Label[..4].ToUpperInvariant() : x.Label.ToUpperInvariant(), 11),
                };
                string v = x.Value.Length > 4 && (x.Value.Contains('.') || x.Value.Contains(',')) ? x.Value[..4].TrimEnd('.', ',') : x.Value;
                v += x.Unit switch { "%" => "%", "°C" => "°", _ => "" };
                Add(x.Key, lab, v, x.Fill, side, false, null, load, prio);
            }
        }
        double cl = r.CpuRows.FirstOrDefault(x => x.Key == "cpu.load")?.Fill ?? 0, gl = r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"))?.Fill ?? 0;
        bool gpu = r.Gpu != null || r.GpuRows.Count > 0;
        if (r.Cpu is Hero hc) Add("cpu", "CPU", Deg(hc.Temp), hc.Fill, 0, true, hc.Temp, cl, 0);
        Rows(r.CpuRows, 0, cl);
        if (r.Ram is Row ram) Add("ram", "RAM", Math.Round(ram.Fill * 100).ToString("0") + "%", ram.Fill, 0, false, null, 0, 4);
        if (r.Gpu is Hero hg) Add("gpu", "GPU", Deg(hg.Temp), hg.Fill, 1, true, hg.Temp, gl, 0);
        Rows(r.GpuRows, 1, gl);
        if (r.Gpu2Rows.FirstOrDefault(x => x.Key == "gpu2.temp") is Row g2) Add("gpu2", "GPU2", g2.Value + "°", g2.Fill, 1, false, null, 0, 12);
        int di = 0;
        foreach (var d in r.Drives.Take(4))
        {
            string cap = string.IsNullOrWhiteSpace(d.Letters) ? "SSD" : d.Letters.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            Add("drive" + di, cap, d.Temp is double dt ? Deg(dt) : Math.Round(d.Fill * 100).ToString("0") + "%", d.Temp is double x ? x / 100 : d.Fill, gpu ? di % 2 : 0, false, d.Temp, 0, 5 + di / 2); di++;
        }
        if (r.Net is NetRow nr)
        {
            if (nr.Down != null) Add("net.dl", "DL", nr.Down.Split(' ')[0], nr.DownFill, 0, false, null, 0, 6);
            if (nr.Up != null) Add("net.up", "UP", nr.Up.Split(' ')[0], nr.UpFill, gpu ? 1 : 0, false, null, 0, 6);
        }
        // On top stand the four most important values of each side: temperature, load, power, fan (what is missing is replaced by the next one: memory, drive, network).
        bool two = list.Any(a => a.Side == 1); max = Math.Max(1, Math.Min(max, two ? MaxPerSide * 2 : MaxPerSide * 2)); perSide = perSide > 0 ? Math.Min(perSide, MaxPerSide) : MaxPerSide;
        while (list.Count > max) { int worst = list.Max(a => a.Prio); list.RemoveAt(list.FindLastIndex(a => a.Prio == worst)); }
        if (perSide > 0 && list.Any(a => a.Side == 1))
            foreach (int side in new[] { 0, 1 })
                while (list.Count(a => a.Side == side) > perSide) { int worst = list.Where(a => a.Side == side).Max(a => a.Prio); list.RemoveAt(list.FindLastIndex(a => a.Side == side && a.Prio == worst)); }
        return list.OrderBy(a => a.Side).ToList();
    }

    private float Lva(AV a)
    {
        if (lvCache.TryGetValue(a.Key, out float v)) return v;
        v = (float)Math.Clamp(Fx.Level("lumen/" + hero + "/" + a.Key, a.Fill, t, animate && set.FxSlosh).Fill, 0, 1);
        lvCache[a.Key] = v; return v;
    }
    private static SKColor[] P3(AV a) => new[] { a.Col, Lighter(a.Col, .3), Mx(a.Col, new SKColor(150, 90, 255), .55) };
    private SKColor VC(AV a) => Palette.Warned(pal.Value, a.Temp != null ? pal.TempK(a.Temp) : 0);
    private void BigFx(AV a, SKRect rect, float surface, int seed) { if (a.Big) Fx.Liquid(c, rect, surface, a.Temp, a.Load, t, set, seed, frost: true); }
    private static SKRect MidW(SKRect r, float w) { w = Math.Min(w, r.Width); return new SKRect(r.MidX - w / 2, r.Top, r.MidX + w / 2, r.Bottom); }
    private void PathGlow(SKPath p, SKColor col, double a, float blur)
    {
        using var g = new SKPaint { IsAntialias = true, Color = A(col, a), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(1, blur)) };
        c.DrawPath(p, g);
    }
    private void SteelRing(float x, float y, float R)
    {
        using var sw = SKShader.CreateSweepGradient(new SKPoint(x, y), new[] { new SKColor(70, 76, 84), new SKColor(215, 220, 228), new SKColor(80, 86, 94), new SKColor(190, 196, 204), new SKColor(70, 76, 84) }, null);
        using var rp = new SKPaint { IsAntialias = true, Shader = sw }; c.DrawCircle(x, y, R, rp);
    }
    private void PlateBack() { var pl = Box(2, 1, 356, vH - 2); Fill(pl, 8, V(pl, (Back(new SKColor(34, 37, 43)), 0), (Back(new SKColor(14, 15, 18)), 1))); Stroke(pl, 8, W(20), 1); }

    /// <summary>A vessel of any outline: dark glass, a waving liquid up to the value, bubbles. Returns the y of the surface.</summary>
    private float Vessel(SKPath shape, SKRect box, AV a, int seed, int bubbles = 6, SKColor? glass = null)
    {
        PathGlow(shape, a.Col, .22, Math.Clamp(box.Width * .12f, 3, 12)); Fill(shape, glass ?? new SKColor(4, 6, 10, 200));
        float f = Lva(a), top = box.Bottom - box.Height * f;
        c.Save(); c.ClipPath(shape, antialias: true);
        if (f > 0)
        {
            Wave(box.Left, box.Right, top, box.Bottom, LiqV(top, box.Bottom, a.Col), Math.Min(1.5f, box.Width * .03f), seed);
            if (bubbles > 0) RisingBubbles(new SKRect(box.Left + 3, top + 2, box.Right - 3, box.Bottom - 2), bubbles, seed);
        }
        Fill(box, 0, ShadeH(box));
        c.Restore(); Stroke(shape, glassRim, .8f);
        return top;
    }
    /// <summary>Name above value on a dark plate, for texts that sit on a liquid.</summary>
    private void Pill(AV a, float cx, float cy, float maxW, bool big = false)
    {
        float vs = big ? VsBig : Vs, ls = big ? Math.Max(10.5f, vu) : Ls, pw = Math.Min(Math.Max(maxW, 20), Math.Max(2.9f * ls, 2.7f * vs) + 8), ph = ls + vs + 8;
        Fill(Box(cx - pw / 2, cy - ph / 2, pw, ph), 5, new SKColor(6, 8, 12, 178));
        Text(a.Label, cx, cy - ph / 2 + ls + 2, Fonts.ExoSemi, ls, a.Col, maxW: pw - 4);
        Text(a.Value, cx, cy + ph / 2 - 4.5f, Fonts.Exo, vs, VC(a), maxW: pw - 4);
    }
    /// <summary>Name left, value right on a dark strip across a lying vessel.</summary>
    private void InLR(AV a, SKRect r)
    {
        float ph = Math.Min(r.Height - 2, Vs + 5); var p = new SKRect(r.Left + 4, r.MidY - ph / 2, r.Right - 4, r.MidY + ph / 2);
        Fill(p, 4, new SKColor(6, 8, 12, 168));
        float vw = Math.Min(Ink.Measure(a.Value, Fonts.Exo, Vs), p.Width - 10);
        float ll = Math.Max(vu, Math.Min(Ls, Math.Max(9.5f, Vs * .62f)));
        Text(a.Label, p.Left + 5, r.MidY + ll * .36f, Fonts.ExoSemi, ll, a.Col, Align.Left, maxW: Math.Max(8, p.Width - vw - 14));
        Text(a.Value, p.Right - 5, r.MidY + Vs * .36f, Fonts.Exo, Vs, VC(a), Align.Right, maxW: p.Width - 10);
    }

    // ---------------------------------------------------------------- layouts
    private List<List<AV>> SplitRows(List<AV> v, int rows, int per)
    {
        if (rows <= 1 || v.Count <= 3) return new() { v };
        int n0 = v.Count(a => a.Side == 0);
        if (n0 == 0 || n0 == v.Count || n0 > per || v.Count - n0 > per) n0 = (v.Count + 1) / 2;
        return new() { v.Take(n0).ToList(), v.Skip(n0).ToList() };
    }
    private int GridRows(float h, bool texts = true) => h >= 2 * ((texts ? Ls + Vs : 0) + 40) ? 2 : 1;
    private int GridCap(float h, bool texts = true) => GridRows(h, texts) * PerRow;
    /// <summary>One or two rows of cells: name above, the widget, value below.</summary>
    private void GridIn(List<AV> v, float y0, float y1, Action<AV, SKRect, int> widget, Action<SKRect, List<AV>, float[]>? back = null, float maxCell = 86, bool texts = true, int oneRow = 6)
    {
        if (v.Count == 0) return;
        int want = v.Count <= Math.Min(oneRow, PerRow) ? 1 : GridRows(y1 - y0, texts);
        // two rows only when the widgets keep a decent height; otherwise one row if everything fits into it
        if (want == 2 && v.Count <= PerRow && texts && (y1 - y0) / 2 - Ls - Math.Max(Vs, Math.Min(ValueCap, (y1 - y0) * .1f)) - 11 < 44) want = 1;
        var rows = SplitRows(v, want, PerRow); float rh = (y1 - y0) / rows.Count; int seed = 0;
        for (int ri = 0; ri < rows.Count; ri++)
        {
            var row = rows[ri]; float cw = Math.Min(352f / row.Count, maxCell), x0 = 180 - cw * row.Count / 2, ry = y0 + ri * rh;
            // with fewer values in a row the texts grow
            float ls = Math.Max(Ls, Math.Min((cw - 3) / 3f, 12.5f)), vs = Math.Max(Vs, Math.Min(Math.Min((cw - 3) / 2.7f, ValueCap), rh * .2f)); vz = Math.Clamp(Math.Min(cw / 38f, (rh - ls - vs) / 70f), 1, 2);
            float top = ry + (texts ? ls + 5 : 3), bot = ry + rh - (texts ? vs + 6 : 3);
            var xs = row.Select((_, k) => x0 + cw * (k + .5f)).ToArray();
            back?.Invoke(new SKRect(x0, top, x0 + cw * row.Count, bot), row, xs);
            for (int k = 0; k < row.Count; k++)
            {
                var a = row[k];
                widget(a, new SKRect(xs[k] - cw / 2 + 2, top, xs[k] + cw / 2 - 2, bot), seed++);
                if (!texts) continue;
                Text(a.Label, xs[k], ry + ls + 1, Fonts.ExoSemi, ls, a.Col, maxW: cw - 1);
                Text(a.Value, xs[k], ry + rh - 4, Fonts.Exo, vs, VC(a), maxW: cw - 1);
            }
        }
        vz = 1;
    }
    private int ColsCap(bool inside) => 2 * Math.Max(1, (int)((vH - 4) / (inside ? Vs + 12 : Vs + 18)));
    /// <summary>Two columns of lying widgets.</summary>
    private void Cols(List<AV> v, Action<AV, SKRect, int> widget, bool inside, float maxRow = 60)
    {
        if (v.Count == 0) return;
        var cols = SplitRows(v, 2, ColsCap(inside) / 2); if (cols.Count == 1 && v.Count > ColsCap(inside) / 2) cols = new() { v.Take((v.Count + 1) / 2).ToList(), v.Skip((v.Count + 1) / 2).ToList() };
        int nmax = cols.Max(x => x.Count); float rh = Math.Min((vH - 4) / nmax, maxRow * CapK), cwid = cols.Count == 1 ? 240 : 170, y00 = (vH - rh * nmax) / 2; int seed = 0;
        vt = Math.Clamp(rh / (inside ? 30f : 40f), 1, 1.4f * CapK);
        for (int ci = 0; ci < cols.Count; ci++)
            for (int k = 0; k < cols[ci].Count; k++)
            {
                var a = cols[ci][k]; float x0 = cols.Count == 1 ? 60 : 6 + ci * 178, y = y00 + k * rh; vK = k; vCi = ci;
                if (inside) { widget(a, new SKRect(x0, y + 2, x0 + cwid, y + rh - 2), seed++); continue; }
                Text(a.Label, x0 + 2, y + Vs, Fonts.ExoSemi, Ls, a.Col, Align.Left, maxW: cwid * .5f);
                Text(a.Value, x0 + cwid - 2, y + Vs + 1, Fonts.Exo, Vs, VC(a), Align.Right, maxW: cwid * .45f);
                widget(a, new SKRect(x0, y + Vs + 5, x0 + cwid, y + rh - 3), seed++);
            }
    }
    private int BigCap(float frac, bool texts = true) => 2 + GridCap(vH * (1 - frac), texts);
    /// <summary>The processor and the graphics card large on top, everything else in a grid below.</summary>
    private void BigSmall(List<AV> v, float frac, Action<AV, SKRect, int> big, Action<AV, SKRect, int> small, Action<SKRect, List<AV>, float[]>? back = null, float maxCell = 86, bool texts = true)
    {
        if (v.Count == 0) return;
        var bigs = v.Where(a => a.Big).ToList(); if (bigs.Count == 0) bigs = v.Take(1).ToList();
        frac = Math.Min(frac, BigFrac);
        // a low box (the bar at the top or bottom) has no room for large vessels: everything in one grid
        if (vH * frac < 84) { bigPill = false; GridIn(v, 0, vH, small, back, maxCell, texts, 8); bigPill = true; return; }
        var rest = v.Where(a => !bigs.Contains(a)).ToList(); float bh = rest.Count == 0 ? vH : vH * frac, bw = 352f / bigs.Count;
        for (int k = 0; k < bigs.Count; k++) big(bigs[k], new SKRect(4 + k * bw + 3, 3, 4 + (k + 1) * bw - 3, bh - 3), 90 + k);
        GridIn(rest, bh, vH, small, back, maxCell, texts, 8);
    }
    private int TileCols => Math.Max(1, (int)(352 / (CellMin + 10)));
    private int TileRows => Math.Max(1, (int)((vH - 4) / (Ls + Vs + 16)));
    private int TileCap => TileCols * TileRows;
    /// <summary>Tiles in rows; with snake, every second row runs backwards so neighbours in the list stay neighbours.</summary>
    private (SKRect Cell, AV A)[] Tiles(List<AV> v, bool snake = false, float maxW = 110, float maxH = 96)
    {
        int n = v.Count; if (n == 0) return Array.Empty<(SKRect, AV)>();
        int cols = Math.Clamp((int)Math.Round(Math.Sqrt(n * 352.0 / (vH - 4))), 1, TileCols); while (cols < TileCols && (n + cols - 1) / cols > TileRows) cols++;
        int s0 = v.Count(a => a.Side == 0); if (s0 * 2 == n && s0 <= TileCols && TileRows >= 2) cols = s0;   // one row per side
        int rows = (n + cols - 1) / cols; float tw = Math.Min(352f / cols, maxW), th = Math.Min((vH - 4) / rows, maxH), y0 = (vH - th * rows) / 2;
        vt = Math.Clamp(Math.Min(tw / 50f, th / 50f), 1, 1.45f * CapK);
        return v.Select((a, i) =>
        {
            int ri = i / cols, inRow = ri == rows - 1 ? n - ri * cols : cols, ci = i % cols; if (snake && ri % 2 == 1) ci = inRow - 1 - ci;
            float x0 = 180 - tw * inRow / 2 + ci * tw; return (new SKRect(x0, y0 + ri * th, x0 + tw, y0 + (ri + 1) * th), a);
        }).ToArray();
    }
    /// <summary>The large values stacked in the middle of a round design.</summary>
    private void Centre(List<AV> bigs, float cx, float cy)
    {
        float vs = VsBig, ls = Math.Max(10.5f, vu), each = ls + vs + 8, y = cy - each * bigs.Count / 2;
        foreach (var a in bigs) { Text(a.Label, cx, y + ls, Fonts.ExoSemi, ls, a.Col, maxW: 80); Text(a.Value, cx, y + ls + vs + 1, Fonts.Exo, vs, VC(a), maxW: 80); y += each; }
    }

    // ---------------------------------------------------------------- upright widgets
    private void WTube(AV a, SKRect r, int seed) => WTubeC(a, r, seed, true);
    private void WTubeC(AV a, SKRect r, int seed, bool caps)
    {
        var tr = MidW(new SKRect(r.Left, r.Top + 5, r.Right, r.Bottom - 5), Math.Clamp((r.Height - 10) * .4f, 9, 26 * Math.Min(vz, 1.5f)));
        if (caps) SteelCap(Box(tr.Left - 3, tr.Top - 5, tr.Width + 6, 6), false);
        float sf = ATube(tr, Lva(a), P3(a), seed, tr.Width >= 20);
        if (caps) SteelCap(Box(tr.Left - 3, tr.Bottom - 1, tr.Width + 6, 6), false);
        BigFx(a, tr, sf, seed);
    }
    private void WFlow(AV a, SKRect r, int seed)
    {
        var b = MidW(new SKRect(r.Left, r.Top + 5, r.Right, r.Bottom - 5), 30 * vz); var p = P3(a); float bw = b.Width * .58f, f = Lva(a);
        using var tp = new SKPath(); tp.MoveTo(b.MidX - bw / 2, b.Bottom); tp.LineTo(b.Left, b.Top); tp.LineTo(b.Right, b.Top); tp.LineTo(b.MidX + bw / 2, b.Bottom); tp.Close();
        PathGlow(tp, p[0], .2, 7); Fill(tp, W(14));
        c.Save(); c.ClipPath(tp, antialias: true); Fill(b, 0, ASh(b, seed, p)); Fill(b, 0, ShadeH(b));
        RisingBubbles(new SKRect(b.MidX - bw / 2, b.Top + 3, b.MidX + bw / 2, b.Bottom - 3), 6, seed, 1.6f); c.Restore(); Stroke(tp, glassRim, .8f);
        float fy = b.Bottom - 10 - (b.Height - 20) * f, hw = bw / 2 + (b.Width - bw) / 2 * (b.Bottom - fy) / b.Height - 3;
        using (var fl = new SKPath()) { fl.MoveTo(b.MidX - hw, fy - 3); fl.LineTo(b.MidX + hw, fy - 3); fl.LineTo(b.MidX, fy + 8); fl.Close(); Fill(fl, Hz(new SKRect(b.MidX - hw, 0, b.MidX + hw, 1), (new SKColor(70, 74, 80), 0), (new SKColor(232, 238, 244), .5f), (new SKColor(90, 94, 100), 1))); }
        SteelCap(Box(b.Left - 3, b.Top - 5, b.Width + 6, 6), false); SteelCap(Box(b.MidX - bw / 2 - 3, b.Bottom - 1, bw + 6, 6), false);
    }
    private void WCell(AV a, SKRect r, int seed)
    {
        var b = MidW(new SKRect(r.Left, r.Top + 10, r.Right, r.Bottom - 6), 28 * vz); float f = Lva(a), top = b.Bottom - 2 - (b.Height - 4) * f;
        SoftGlow(b, 5, a.Col, .26, 8); Fill(b, 5, W(15));
        c.Save(); using (var clip = RR(Deflate(b, 1.5f), 4)) c.ClipPath(clip, antialias: true);
        if (f > 0) { Wave(b.Left, b.Right, top, b.Bottom, LiqV(top, b.Bottom, a.Col), .9f, seed); RisingBubbles(new SKRect(b.MidX - 5, top + 2, b.MidX + 5, b.Bottom - 2), 5, seed, 1.4f); }
        Fill(b, 0, ShadeH(b)); c.Restore();
        var rod = Box(b.MidX - 1.3f, b.Top - 4, 2.6f, b.Height + 2); Fill(rod, 0, SteelH(rod));
        for (int q = 1; q < 5; q++) { float ry = b.Bottom - b.Height * q / 5f; Line(b.Left - 1, ry, b.Right + 1, ry, ry > top ? Mx(a.Col, SKColors.White, .25) : new SKColor(90, 96, 104), 1.4f); }
        Stroke(b, 5, glassRim, .8f);
        var ct = Box(b.Left - 2, b.Top - 5, b.Width + 4, 7); Fill(ct, 2, SteelH(ct)); var cb = Box(b.Left - 2, b.Bottom - 2, b.Width + 4, 7); Fill(cb, 2, SteelH(cb));
        Fill(Box(b.MidX - 4, b.Top - 9, 8, 5), 1.5f, new SKColor(214, 150, 90));
    }
    private void WHelix(AV a, SKRect r, int seed)
    {
        var b = MidW(new SKRect(r.Left, r.Top + 4, r.Right, r.Bottom - 4), 34 * vz); var p = P3(a); float cx = b.MidX, amp = b.Width / 2 - 5, top = b.Top + 4, bot = b.Bottom - 4, lvlY = bot - (bot - top) * Lva(a);
        Line(cx, top - 2, cx, bot + 2, W(30), 1);
        using var sh = ASh(b, seed, p);
        using var wet = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, Shader = sh };
        using var dry = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
        const float pitch = .09f, step = 2;
        for (int pass = 0; pass < 2; pass++)
            for (int strand = 0; strand < 2; strand++)
                for (float y = bot; y > top; y -= step)
                {
                    float ph = y * pitch + strand * MathF.PI - t * .6f + seed, z = MathF.Cos(ph);
                    if ((z < 0) != (pass == 0)) continue;
                    float x0 = cx + amp * MathF.Sin(ph), x1 = cx + amp * MathF.Sin(ph - pitch * step), w = 6 + 2 * z;
                    if (y > lvlY) { wet.StrokeWidth = w; wet.Color = SKColors.White.WithAlpha((byte)(pass == 0 ? 120 : 255)); c.DrawLine(x0, y, x1, y - step, wet); }
                    else { dry.StrokeWidth = w; dry.Color = W((byte)(pass == 0 ? 14 : 30)); c.DrawLine(x0, y, x1, y - step, dry); }
                }
        SteelCap(Box(b.Left - 2, b.Top - 4, b.Width + 4, 6), false); SteelCap(Box(b.Left - 2, b.Bottom - 2, b.Width + 4, 6), false);
    }
    private void WThermo(AV a, SKRect r, int seed)
    {
        float x = r.MidX, top = r.Top + 7, bot = r.Bottom - 20, by = r.Bottom - 9, f = Lva(a), ly = bot - (bot - top) * f; var p = P3(a);
        for (int n = 0; n <= 10; n++) { float y = bot - (bot - top) * n / 10f; Line(x + 5, y, x + (n % 5 == 0 ? 11 : 8), y, W(120), .6f); }
        using var th = new SKPath(); th.AddRoundRect(Box(x - 3.5f, top - 5, 7, bot - top + 10), 3.5f, 3.5f); th.AddCircle(x, by, 8);
        PathGlow(th, p[0], .28, 5); Fill(th, W(18));
        c.Save(); c.ClipPath(th, antialias: true); var area = new SKRect(x - 9, top - 6, x + 9, r.Bottom);
        Fill(new SKRect(x - 2, ly, x + 2, by), 0, ASh(area, seed, p)); Oval(x, by, 6.2f, 6.2f, ASh(area, seed, p));
        c.Restore(); Stroke(th, glassRim, .8f);
    }
    private void WCapsule(AV a, SKRect r, int seed)
    {
        var b = MidW(new SKRect(r.Left, r.Top + 7, r.Right, r.Bottom - 7), a.Big && bigPill ? Math.Min(r.Width - 10, 124) : 28 * vz);
        float sf; using (var sh = RR(b, a.Big && bigPill ? Math.Min(b.Width, b.Height) * .28f : b.Width / 2)) sf = Vessel(sh, b, a, seed, a.Big ? 8 : 4);
        var top = Box(b.MidX - b.Width * .3f, b.Top - 6, b.Width * .6f, 8); Fill(top, 3, SteelH(top)); var bs = Box(b.Left - 3, b.Bottom - 3, b.Width + 6, 8); Fill(bs, 3, SteelH(bs));
        if (a.Big && bigPill) { Pill(a, b.MidX, b.MidY, b.Width - 8, true); BigFx(a, b, sf, seed); }
    }
    private void WHourglass(AV a, SKRect r, int seed)
    {
        var b = MidW(new SKRect(r.Left, r.Top + 5, r.Right, r.Bottom - 5), 30 * vz); float x = b.MidX, hw = b.Width / 2, mid = b.MidY, fv = Lva(a), nk = Math.Min(14, b.Height * .16f);
        using var hg = new SKPath(); hg.MoveTo(x - hw, b.Top); hg.LineTo(x + hw, b.Top); hg.QuadTo(x + hw, mid - nk, x + 2.5f, mid); hg.QuadTo(x + hw, mid + nk, x + hw, b.Bottom);
        hg.LineTo(x - hw, b.Bottom); hg.QuadTo(x - hw, mid + nk, x - 2.5f, mid); hg.QuadTo(x - hw, mid - nk, x - hw, b.Top); hg.Close();
        PathGlow(hg, a.Col, .2, 7); Fill(hg, W(14)); c.Save(); c.ClipPath(hg, antialias: true);
        float lt = b.Bottom - (b.Height / 2 - 5) * fv, ut = mid - 2 - (b.Height / 2 - 6) * (1 - fv);
        Fill(new SKRect(b.Left, lt, b.Right, b.Bottom), 0, LiqV(lt, b.Bottom, a.Col)); Fill(new SKRect(b.Left, ut, b.Right, mid), 0, LiqV(ut, mid, a.Col));
        if (fv < .99f) Line(x, mid, x, lt, a.Col, 1.2f);
        c.Restore(); Stroke(hg, glassRim, .8f);
        SteelCap(Box(b.Left - 3, b.Top - 4, b.Width + 6, 5), false); SteelCap(Box(b.Left - 3, b.Bottom - 1, b.Width + 6, 5), false);
    }
    private void WDrip(AV a, SKRect r, int seed)
    {
        float x = r.MidX, bagH = (r.Height - 6) * .56f; var bag = MidW(new SKRect(r.Left, r.Top + 5, r.Right, r.Top + 5 + bagH), 30 * vz);
        Line(x, r.Top, x, bag.Top, new SKColor(190, 196, 204), 1.2f);
        using (var sh = RR(bag, 7)) Vessel(sh, bag, a, seed, 4);
        float cy0 = bag.Bottom + 5, cy1 = r.Bottom - 6; Line(x, bag.Bottom, x, cy0, W(70), 2);
        var chm = new SKRect(x - 4.5f, cy0, x + 4.5f, cy1); Fill(chm, 4.5f, W(16)); Fill(new SKRect(x - 3.5f, cy1 - 7, x + 3.5f, cy1 - 1), 3, a.Col);
        float ph = animate ? (t * (.6f + 2.4f * (float)a.Fill) + seed * .37f) % 1f : .4f; Oval(x, cy0 + 3 + Math.Max(0, cy1 - cy0 - 12) * ph * ph, 1.6f, 2.3f, a.Col);
        Stroke(chm, 4.5f, glassRim, .7f); Line(x, cy1, x, r.Bottom, A(a.Col, .7), 2);
    }
    private void WGlassware(AV a, SKRect r, int seed)
    {
        float x = r.MidX, top = r.Top + 3, bot = r.Bottom - 2, hgt = bot - top, wd = Math.Min(r.Width - 2, 38 * vz); using var p0 = new SKPath();
        switch (seed % 7)
        {
            case 0: p0.MoveTo(x - 4.5f, top); p0.LineTo(x + 4.5f, top); p0.LineTo(x + 4.5f, top + hgt * .3f); p0.LineTo(x + wd / 2, bot); p0.LineTo(x - wd / 2, bot); p0.LineTo(x - 4.5f, top + hgt * .3f); p0.Close(); break;
            case 1: p0.AddCircle(x, bot - wd / 2, wd / 2); p0.AddRect(new SKRect(x - 4.5f, top + 8, x + 4.5f, Math.Max(top + 12, bot - wd + 4))); break;
            case 2: p0.AddRoundRect(new SKRect(x - wd / 2, top + hgt * .3f, x + wd / 2, bot), 4, 4); break;
            case 3: p0.AddRoundRect(new SKRect(x - 7, top, x + 7, bot), 3, 3); break;
            case 4: p0.AddRoundRect(new SKRect(x - wd * .42f, top + hgt * .38f, x + wd * .42f, bot), 6, 6); p0.AddRect(new SKRect(x - 4.5f, top + 5, x + 4.5f, top + hgt * .45f)); break;
            case 5: p0.AddRoundRect(new SKRect(x - 6, top + 8, x + 6, bot), 6, 6); break;
            default: p0.AddOval(new SKRect(x - wd / 2, bot - hgt * .55f, x + wd / 2, bot)); p0.AddRect(new SKRect(x - 4, top + 12, x + 4, bot - hgt * .5f)); break;
        }
        using var shape = p0.Simplify() ?? new SKPath(p0); Vessel(shape, shape.Bounds, a, seed, 4);
    }
    private void WPipe(AV a, SKRect r, int seed)
    {
        float k = .6f + .4f * MathF.Abs(MathF.Sin(seed * .5f + .7f)), hgt = (r.Height - 8) * k; var b = MidW(new SKRect(r.Left, r.Bottom - 8 - hgt, r.Right, r.Bottom - 8), 16 * vz);
        ATube(b, Lva(a), P3(a), seed, false);
        Fill(Box(b.MidX - 5, b.Bottom - Math.Min(16, hgt * .2f), 10, 3.2f), 1.2f, new SKColor(4, 6, 10, 230));
        using var foot = Poly(P(b.Left, b.Bottom - 2), P(b.Right, b.Bottom - 2), P(b.MidX + 3.5f, r.Bottom), P(b.MidX - 3.5f, r.Bottom)); Fill(foot, SteelH(b));
    }
    private void WTower(AV a, SKRect r, int seed)
    {
        float k = .55f + .45f * Hs(seed * 7 + 3), hgt = (r.Height - 10) * k; var b = MidW(new SKRect(r.Left, r.Bottom - hgt, r.Right, r.Bottom), 22 * vz);
        using (var sh = RR(b, 2)) Vessel(sh, b, a, seed, 0);
        for (float wy = b.Top + 5; wy < b.Bottom - 3; wy += 7) Fill(new SKRect(b.Left + 1, wy, b.Right - 1, wy + 1.4f), 0, new SKColor(0, 0, 0, 120));
        Fill(new SKRect(b.MidX - .7f, b.Top + 2, b.MidX + .7f, b.Bottom - 1), 0, new SKColor(0, 0, 0, 120));
        if (seed % 3 == 0) Line(b.MidX, b.Top, b.MidX, b.Top - 8, new SKColor(200, 206, 214), .8f);
    }
    private void WFader(AV a, SKRect r, int seed)
    {
        var tr = MidW(new SKRect(r.Left, r.Top + 4, r.Right, r.Bottom - 4), 7); float f = Lva(a); ATube(tr, f, P3(a), seed, false);
        for (int q = 0; q <= 10; q++) { float y = tr.Bottom - 3 - (tr.Height - 6) * q / 10f; Line(tr.Right + 3, y, tr.Right + (q % 5 == 0 ? 8 : 5.5f), y, W(70), .6f); }
        float ky = tr.Bottom - 3 - (tr.Height - 6) * f, kw = Math.Min(13, r.Width / 2 - 1); var kn = Box(r.MidX - kw, ky - 5, kw * 2, 10); Fill(kn, 2, SteelV(kn)); Line(kn.Left + 2, ky, kn.Right - 2, ky, a.Col, 1.4f);
    }
    private void WBlocks(AV a, SKRect r, int seed)
    {
        int nb = Math.Clamp((int)(r.Height / 11), 4, 10), lit = (int)MathF.Round(Lva(a) * nb); float bh = (r.Height - 2) / nb, bw = Math.Min(r.Width - 4, 26 * vz);
        for (int q = 0; q < nb; q++)
        {
            var br = new SKRect(r.MidX - bw / 2, r.Bottom - (q + 1) * bh + 1.2f, r.MidX + bw / 2, r.Bottom - q * bh - 1.2f); bool on = q < lit;
            if (on) { if (q == lit - 1) SoftGlow(br, 2.5f, a.Col, .5, 5); Fill(br, 2.5f, LiqV(br.Top - (q == lit - 1 ? 0 : 14), br.Bottom, a.Col)); } else Fill(br, 2.5f, W(12));
            Stroke(br, 2.5f, A(glassRim, on ? .6 : .25), .6f);
        }
    }
    private void WBeads(AV a, SKRect r, int seed)
    {
        int nb = Math.Clamp((int)(r.Height / 12), 4, 10), lit = (int)MathF.Round(Lva(a) * nb); float pitch = Math.Min(11.5f, (r.Height - 14) / nb), ry = pitch * .46f, rx = Math.Min(r.Width / 2 - 2, 13 * vz), x = r.MidX;
        var rod = Box(x - 1, r.Top + 1, 2, r.Height - 2); Fill(rod, 0, SteelH(rod));
        for (int q = 0; q < nb; q++)
        {
            bool on = q < lit; float y = on ? r.Bottom - 2 - ry - q * pitch : r.Top + 2 + ry + (nb - 1 - q) * pitch;
            if (on) Glow(x, y, rx + 3, ry + 3, a.Col, .45);
            Oval(x, y, rx, ry, on ? Rad(x - rx * .3f, y - ry * .3f, rx * 1.3f, ry * 1.3f, (SKColors.White, 0), (a.Col, .45f), (Darker(a.Col, .6), 1))
                : Rad(x - rx * .3f, y - ry * .3f, rx * 1.3f, ry * 1.3f, (W(70), 0), (new SKColor(120, 130, 140, 60), .5f), (new SKColor(40, 44, 50, 90), 1)));
            OvalLine(x, y, rx, ry, A(glassRim, on ? .6 : .3), .6f);
        }
    }
    private void WBuoy(AV a, SKRect r, int seed)
    {
        float f = Lva(a), x = r.MidX, by = r.Bottom - 12 - (r.Height - 30) * f + (animate ? 1.2f * MathF.Sin(t * 2 + seed) : 0);
        Line(x, r.Top + 7, x, r.Bottom - 5, W(50), .7f); Glow(x, by, 12, 12, a.Col, .5);
        Oval(x, by, 7.5f, 7.5f, Rad(x - 2.5f, by - 3, 11, 11, (SKColors.White, 0), (a.Col, .5f), (Darker(a.Col, .6), 1))); Line(x - 7, by, x + 7, by, W(200), 1.4f);
    }
    private void WWagon(AV a, SKRect r, int seed)
    {
        float wd = Math.Min(r.Width - 2, 44 * vz), th = Math.Clamp(r.Height - 16, 12, 56), bs = r.Bottom - 2; var tank = new SKRect(r.MidX - wd / 2, bs - 9 - th, r.MidX + wd / 2, bs - 9);
        using (var sh = RR(tank, Math.Min(th, wd) * .45f)) Vessel(sh, tank, a, seed, 3);
        var fr = new SKRect(tank.Left - 1, tank.Bottom, tank.Right + 1, tank.Bottom + 3); Fill(fr, 0, SteelV(fr));
        float wa = animate ? t * (1 + 5 * (float)a.Fill) : 0;
        foreach (float wx in new[] { tank.Left + 7, tank.Right - 7 }) { Oval(wx, bs - 3, 3.8f, 3.8f, new SKColor(180, 186, 194)); Line(wx, bs - 3, wx + 3.4f * MathF.Cos(wa), bs - 3 + 3.4f * MathF.Sin(wa), steelDark, 1); }
    }
    private void WPiston(AV a, SKRect r, int seed, bool flip)
    {
        var b = MidW(new SKRect(r.Left, r.Top + (flip ? 10 : 2), r.Right, r.Bottom - (flip ? 2 : 10)), 30 * vz); float f = Lva(a), ph = 9, ang = t * (2.5f + 8 * (float)a.Fill) + seed * 1.7f;
        float lvl = Math.Max(2, (b.Height - ph - 6) * f + (animate ? 1.6f * MathF.Sin(ang) : 0));
        SoftGlow(b, 3, a.Col, .22, 7); Fill(b, 3, W(15)); c.Save(); using (var clip = RR(Deflate(b, 1.3f), 2)) c.ClipPath(clip, antialias: true);
        SKRect liq = flip ? new SKRect(b.Left, b.Bottom - 2 - lvl, b.Right, b.Bottom) : new SKRect(b.Left, b.Top, b.Right, b.Top + 2 + lvl);
        Fill(liq, 0, LiqV(flip ? liq.Top : liq.Top - 20, liq.Bottom, a.Col)); Fill(b, 0, ShadeH(b));
        var pr = flip ? new SKRect(b.Left + 1.5f, liq.Top - ph, b.Right - 1.5f, liq.Top) : new SKRect(b.Left + 1.5f, liq.Bottom, b.Right - 1.5f, liq.Bottom + ph); Fill(pr, 1.5f, SteelH(pr));
        c.Restore();
        var rod = flip ? new SKRect(b.MidX - 2, r.Top, b.MidX + 2, pr.Top) : new SKRect(b.MidX - 2, pr.Bottom, b.MidX + 2, r.Bottom); Fill(rod, 0, SteelH(rod));
        Stroke(b, 3, glassRim, .8f);
    }

    // ---------------------------------------------------------------- round widgets
    private void WRing(AV a, SKRect r, int seed) => WRingP(a, r, seed, a.Big && bigPill);
    private bool bigPill = true;
    private void WRingP(AV a, SKRect r, int seed, bool pill)
    {
        float R = Math.Min(r.Width, r.Height) / 2 - 3, th = Math.Max(5, R * .26f); R -= th / 2; float x = r.MidX, y = r.MidY, f = Lva(a); var ring = new SKRect(x - R, y - R, x + R, y + R); var p = P3(a);
        using (var full = new SKPath())
        {
            full.AddOval(ring); using var body = Stroked(full, th); PathGlow(body, p[0], .2, th * .6f); Fill(body, W(14));
            if (f > .005f) { using var arc = new SKPath(); arc.AddArc(ring, 135, 270 * f); StrokeSh(arc, ASh(ring, seed, p), th * .72f); }
            Stroke(body, glassRim, .8f);
        }
        if (pill) Pill(a, x, y, (R - th / 2) * 2 - 4, true);
    }
    private void WPort(AV a, SKRect r, int seed)
    {
        float R = Math.Min(r.Width, r.Height) / 2 - 2, rw = Math.Max(2.5f, R * .17f), x = r.MidX, y = r.MidY; R -= rw; SteelRing(x, y, R + rw);
        if (R > 16) for (int q = 0; q < 8; q++) { float an = q * MathF.PI / 4 + .3f; Oval(x + (R + rw * .5f) * MathF.Cos(an), y + (R + rw * .5f) * MathF.Sin(an), rw * .26f, rw * .26f, steelDark); }
        var box = new SKRect(x - R, y - R, x + R, y + R); float sf; using (var sh = Ell(box)) sf = Vessel(sh, box, a, seed, a.Big ? 8 : 3);
        if (a.Big && bigPill) { Pill(a, x, y, R * 2 - 8, true); BigFx(a, box, sf, seed); }
    }
    private void WGauge(AV a, SKRect r, int seed)
    {
        float R = Math.Min(r.Width, r.Height) / 2 - 2, rw = Math.Max(2.5f, R * .13f), x = r.MidX, y = r.MidY; R -= rw; SteelRing(x, y, R + rw); Oval(x, y, R, R, new SKColor(8, 12, 18));
        c.Save(); using (var cl = Ell(new SKRect(x - R + 1, y - R + 1, x + R - 1, y + R - 1))) c.ClipPath(cl, antialias: true);
        Wave(x - R, x + R, y - R * .72f, y + R, SKShader.CreateColor(A(a.Col, .3)), 1, seed); c.Restore();
        for (int q = 0; q <= 18; q++)
        {
            if (!a.Big && q % 3 != 0) continue;
            float an = (135 + q * 15) * MathF.PI / 180, r1 = R * (q % 3 == 0 ? .76f : .86f); Line(x + r1 * MathF.Cos(an), y + r1 * MathF.Sin(an), x + R * .94f * MathF.Cos(an), y + R * .94f * MathF.Sin(an), W(150), a.Big ? 1 : .7f);
        }
        float na = (135 + 270 * Lva(a)) * MathF.PI / 180;
        Line(x - R * .15f * MathF.Cos(na), y - R * .15f * MathF.Sin(na), x + R * .76f * MathF.Cos(na), y + R * .76f * MathF.Sin(na), a.Col, a.Big ? 2.4f : 1.6f);
        Oval(x, y, Math.Max(1.6f, R * .1f), Math.Max(1.6f, R * .1f), new SKColor(200, 206, 214));
        if (a.Big && bigPill) { float ls = Math.Max(10.5f, vu), vs = Vs; Text(a.Label, x, y + R * .4f, Fonts.ExoSemi, ls, a.Col, maxW: R * 1.3f); Text(a.Value, x, y + R * .4f + vs + 1, Fonts.Exo, vs, VC(a), maxW: R * 1.1f); }
    }
    private void WFlask(AV a, SKRect r, int seed)
    {
        float x = r.MidX, R = Math.Min(r.Width / 2 - 6, (r.Height - 22) / 2), cy = r.Bottom - 4 - R; using var p0 = new SKPath(); p0.AddCircle(x, cy, R); p0.AddRect(new SKRect(x - R * .24f, r.Top + 6, x + R * .24f, cy - R + 6));
        using var shape = p0.Simplify() ?? new SKPath(p0); var box = new SKRect(x - R, cy - R, x + R, cy + R);
        float sf = Vessel(shape, box, a, seed, 8); SteelCap(Box(x - R * .34f, r.Top + 2, R * .68f, 5), false); Pill(a, x, cy, R * 2 - 8, true); BigFx(a, box, sf, seed);
    }
    private void WBlock(AV a, SKRect r, int seed)
    {
        var br = Deflate(r, 5); SoftGlow(br, 7, a.Col, .28, 12); Fill(br, 7, Diag(br, (new SKColor(70, 74, 82), 0), (new SKColor(24, 26, 30), 1)));
        var win = Deflate(br, 6); Fill(win, 4, Diag(win, (A(a.Col, .6), 0), (A(a.Col, .2), 1)));
        for (float fx = win.Left + 5; fx < win.Right - 3; fx += 4) Line(fx, win.Top + 4, fx, win.Bottom - 4, W(55), .7f);
        Stroke(win, 4, A(glassRim, .5), .7f);
        foreach (var (sx, sy) in new[] { (br.Left + 3.5f, br.Top + 3.5f), (br.Right - 3.5f, br.Top + 3.5f), (br.Left + 3.5f, br.Bottom - 3.5f), (br.Right - 3.5f, br.Bottom - 3.5f) }) Oval(sx, sy, 1.5f, 1.5f, new SKColor(190, 196, 204));
        Pill(a, br.MidX, br.MidY, br.Width - 16, true);
    }
    private void WTank(AV a, SKRect r, int seed)
    {
        var b = Deflate(r, 5); float sf; using (var sh = RR(b, 10)) sf = Vessel(sh, b, a, seed, 8);
        Pill(a, b.MidX, b.MidY, b.Width - 8, true); BigFx(a, b, sf, seed);
    }
    private void WInst(AV a, SKRect r, int seed)
    {
        float R = Math.Min(r.Width, r.Height) / 2 - 2, x = r.MidX, y = r.MidY; Oval(x, y, R, R, new SKColor(6, 12, 20));
        if (a.Label is "FAN" or "PUMP") { float ia = animate ? t * (2 + 7 * (float)a.Fill) + seed : seed; for (int q = 0; q < 3; q++) Line(x, y, x + R * .78f * MathF.Cos(ia + q * 2.094f), y + R * .78f * MathF.Sin(ia + q * 2.094f), a.Col, 2); }
        else { c.Save(); using (var cl = Ell(new SKRect(x - R, y - R, x + R, y + R))) c.ClipPath(cl, antialias: true); Fill(new SKRect(x - R, y + R - 2 * R * Lva(a), x + R, y + R), 0, A(a.Col, .5)); c.Restore(); Line(x - R, y, x + R, y, A(a.Col, .5), .7f); }
        OvalLine(x, y, R, R, a.Col, 1.2f);
    }
    private void WSocket(AV a, SKRect r, int seed)
    {
        var b = Deflate(r, 9); Stroke(new SKRect(b.Left - 3.5f, b.Top - 3.5f, b.Right + 3.5f, b.Bottom + 3.5f), 7, new SKColor(150, 156, 164), 2.2f);
        float sf; using (var sh = RR(b, 5)) sf = Vessel(sh, b, a, seed, 8); Pill(a, b.MidX, b.MidY, b.Width - 8, true); BigFx(a, b, sf, seed);
    }
    private void WPart(AV a, SKRect r, int seed)
    {
        float f = Lva(a), x = r.MidX, y = r.MidY;
        if (a.Label is "FAN" or "PUMP")
        {
            float R = Math.Min(r.Width, r.Height) / 2 - 2, ia = animate ? t * (2 + 7 * (float)a.Fill) + seed : seed; Oval(x, y, R, R, new SKColor(6, 12, 20));
            for (int q = 0; q < 5; q++) Line(x, y, x + R * .8f * MathF.Cos(ia + q * 1.2566f), y + R * .8f * MathF.Sin(ia + q * 1.2566f), A(a.Col, .6), R * .26f);
            Oval(x, y, R * .3f, R * .3f, new SKColor(6, 8, 12)); OvalLine(x, y, R, R, a.Col, 1); return;
        }
        if (a.Label is "RAM" or "VRAM")
        {
            float sw = Math.Min(6, (r.Width - 6) / 3 - 2);
            for (int q = -1; q <= 1; q++)
            {
                var st = new SKRect(x + q * (sw + 2.5f) - sw / 2, r.Top + 2, x + q * (sw + 2.5f) + sw / 2, r.Bottom - 2); Fill(st, 1.5f, new SKColor(4, 6, 10, 200));
                if (f > 0) Fill(new SKRect(st.Left, st.Bottom - st.Height * f, st.Right, st.Bottom), 1.5f, LiqV(st.Bottom - st.Height * f, st.Bottom, a.Col));
                Stroke(st, 1.5f, A(glassRim, .6), .6f);
            }
            return;
        }
        bool m2 = a.Label.EndsWith(":"); float sz = Math.Min(Math.Min(r.Width, r.Height) - 6, 30), hw = Math.Min(r.Width / 2 - 2, 20);
        var chip = m2 ? new SKRect(x - hw, y - 7, x + hw, y + 7) : new SKRect(x - sz / 2, y - sz / 2, x + sz / 2, y + sz / 2);
        if (!m2) for (float px = chip.Left + 3; px < chip.Right - 2; px += 4) { Line(px, chip.Top - 2.5f, px, chip.Top, new SKColor(200, 180, 110), 1); Line(px, chip.Bottom, px, chip.Bottom + 2.5f, new SKColor(200, 180, 110), 1); }
        using var sh = RR(chip, 3); Vessel(sh, chip, a, seed, 0);
    }

    // ---------------------------------------------------------------- lying widgets
    private void WTubeH(AV a, SKRect r, int seed)
    {
        var b = new SKRect(r.Left + 5, r.Top, r.Right - 5, r.Bottom); if (b.Height > 20) b = new SKRect(b.Left, b.MidY - 10, b.Right, b.MidY + 10);
        ATubeH(b, Lva(a), P3(a), seed); SteelCap(Box(b.Left - 5, b.Top - 1.5f, 6, b.Height + 3), false); SteelCap(Box(b.Right - 1, b.Top - 1.5f, 6, b.Height + 3), false);
    }
    private void WSyringe(AV a, SKRect r, int seed)
    {
        float h = Math.Min(r.Height, 18), f = Lva(a); var br = new SKRect(r.Left + 14, r.MidY - h / 2, r.Right - 30, r.MidY + h / 2); float sx = br.Left + 3 + (br.Width - 10) * f; var st = Box(0, br.Top, 1, h);
        SoftGlow(new SKRect(br.Left, br.Top, sx, br.Bottom), 3, a.Col, .24, 6); Fill(br, 3, W(18));
        c.Save(); using (var clip = RR(Deflate(br, 1.4f), 2)) c.ClipPath(clip, antialias: true);
        Fill(new SKRect(br.Left, br.Top, sx, br.Bottom), 0, LiqV(br.Top, br.Bottom, a.Col));
        Fill(new SKRect(sx + 5, br.MidY - 2, r.Right, br.MidY + 2), 0, SteelV(st)); Fill(new SKRect(sx - 1, br.Top + 1, sx + 5, br.Bottom - 1), 1.5f, new SKColor(26, 28, 32));
        c.Restore(); Stroke(br, 3, glassRim, .8f);
        Fill(new SKRect(br.Right, br.MidY - 2, r.Right - 6, br.MidY + 2), 0, SteelV(st)); var thumb = new SKRect(r.Right - 7, br.Top - 2, r.Right - 2, br.Bottom + 2); Fill(thumb, 1.5f, SteelV(thumb));
        var fl = new SKRect(br.Right - 2, br.Top - 3, br.Right + 2, br.Bottom + 3); Fill(fl, 1, SteelV(fl));
        Fill(new SKRect(br.Left - 8, br.MidY - 1.8f, br.Left, br.MidY + 1.8f), 0, SteelV(st)); Line(r.Left, br.MidY, br.Left - 8, br.MidY, new SKColor(200, 206, 214), .9f);
    }
    private void WChip(AV a, SKRect r, int seed)
    {
        float y = r.MidY, x0 = r.Left + 6, cl = r.Left + r.Width * .26f, f = Lva(a), amp = Math.Min(5, r.Height * .22f); var chm = new SKRect(cl, r.Top + 1, r.Right - 2, r.Bottom - 1);
        using (var path = new SKPath())
        {
            path.MoveTo(x0, y); for (float x = x0; x <= cl - 8; x += 1.5f) path.LineTo(x, y + (x > x0 + 8 ? amp * MathF.Sin((x - x0 - 8) * .5f) : 0)); path.LineTo(cl, y);
            Stroke(path, A(a.Col, .45), 1.6f);
            if (animate) { using var fx1 = SKPathEffect.CreateDash(new[] { 5f, 16f }, -t * (12 + 24 * f) % 21f); using var dp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.6f, StrokeCap = SKStrokeCap.Round, Color = a.Col, PathEffect = fx1 }; c.DrawPath(path, dp); }
        }
        Oval(x0, y, 3.5f, 3.5f, a.Col);
        SoftGlow(chm, 6, a.Col, .2, 6); Fill(chm, 6, new SKColor(0, 0, 0, 150)); c.Save(); using (var clip = RR(Deflate(chm, 1.5f), 5)) c.ClipPath(clip, antialias: true);
        if (f > 0) Fill(new SKRect(chm.Left, chm.Top, chm.Left + chm.Width * f, chm.Bottom), 0, LiqV(chm.Top, chm.Bottom, a.Col));
        c.Restore(); Stroke(chm, 6, glassRim, .8f); InLR(a, chm);
    }
    private void WTankH(AV a, SKRect r, int seed) { var b = new SKRect(r.Left + 2, r.Top, r.Right - 2, r.Bottom); using (var sh = RR(b, 5)) Vessel(sh, b, a, seed, 3); InLR(a, b); }
    private void WBasin(AV a, SKRect r, int seed)
    {
        float inset = Math.Min(vK * 5, 40); var b = vCi == 0 ? new SKRect(r.Left + 2 + inset, r.Top, r.Right - 44 + inset, r.Bottom) : new SKRect(r.Left + 44 - inset, r.Top, r.Right - 2 - inset, r.Bottom);
        float fx = vCi == 0 ? b.Right - 5 : b.Left + 5; Line(fx, b.Bottom - 2, fx, b.Bottom + 6, A(a.Col, .75), 1.6f);
        using (var sh = RR(b, 6)) Vessel(sh, b, a, seed, 0); InLR(a, b);
    }
}
