using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>All values: the forty designs, each a layout plus a widget (see AllValues.cs).</summary>
public sealed partial class LumenHero
{
    private void AllValues(string id)
    {
        switch (id)
        {
            // ---- one or two rows of upright widgets
            case "v-rack": GridIn(GridVals(vH), 0, vH, WTube); break;
            case "v-flow": GridIn(GridVals(vH), 0, vH, WFlow); break;
            case "v-helix": GridIn(GridVals(vH), 0, vH, WHelix); break;
            case "v-hourglass": GridIn(GridVals(vH), 0, vH, WHourglass); break;
            case "v-fader": PlateBack(); GridIn(GridVals(vH - 8), 4, vH - 4, WFader); break;
            case "v-thermo": PlateBack(); GridIn(GridVals(vH - 8), 4, vH - 4, WThermo); break;
            case "v-eq": GridIn(GridVals(vH), 0, vH, WBlocks); break;
            case "v-cells": GridIn(GridVals(vH), 0, vH, WCell, (rc, row, xs) => { var bar = new SKRect(rc.Left + 2, rc.Top - 1, rc.Right - 2, rc.Top + 2); Fill(bar, 0, V(bar, (new SKColor(255, 200, 130), 0), (new SKColor(150, 80, 30), 1))); }); break;
            case "v-organ": GridIn(GridVals(vH), 0, vH, WPipe, (rc, row, xs) => { var bar = new SKRect(rc.Left + 2, rc.Bottom - 3, rc.Right - 2, rc.Bottom); Fill(bar, 1.5f, SteelV(bar)); }); break;
            case "v-skyline": GridIn(GridVals(vH), 0, vH, WTower, (rc, row, xs) => { var bar = new SKRect(rc.Left + 2, rc.Bottom - 1.5f, rc.Right - 2, rc.Bottom + 1); Fill(bar, 0, SteelV(bar)); }); break;
            case "v-shelf": GridIn(GridVals(vH), 0, vH, WGlassware, (rc, row, xs) => { var bar = new SKRect(rc.Left + 2, rc.Bottom - 2, rc.Right - 2, rc.Bottom + 1.5f); Fill(bar, 0, SteelV(bar)); }); break;
            case "v-drip": GridIn(GridVals(vH), 0, vH, WDrip, (rc, row, xs) => { var bar = new SKRect(rc.Left + 2, rc.Top - 1, rc.Right - 2, rc.Top + 2); Fill(bar, 0, SteelV(bar)); }); break;
            case "v-train": GridIn(GridVals(vH), 0, vH, WWagon, (rc, row, xs) =>
                {
                    var rail = new SKRect(rc.Left, rc.Bottom - 1.5f, rc.Right, rc.Bottom + 1); for (float sx = rc.Left + 3; sx < rc.Right - 4; sx += 9) Fill(new SKRect(sx, rc.Bottom + 1, sx + 4, rc.Bottom + 3.5f), 0, new SKColor(70, 58, 46));
                    Fill(rail, 0, SteelV(rail)); for (int k = 0; k + 1 < xs.Length; k++) Line(xs[k] + 20, rc.Bottom - 8, xs[k + 1] - 20, rc.Bottom - 8, new SKColor(150, 156, 164), 1.2f);
                }); break;
            case "v-abacus":
                PlateBack(); GridIn(GridVals(vH - 8), 4, vH - 4, WBeads, (rc, row, xs) => { foreach (float yy in new[] { rc.Top, rc.Bottom - 2 }) { var bar = new SKRect(rc.Left + 2, yy, rc.Right - 2, yy + 2.5f); Fill(bar, 0, SteelV(bar)); } }); break;
            case "v-buoy": GridIn(GridVals(vH), 0, vH, WBuoy, (rc, row, xs) =>
                {
                    Fill(rc, 6, V(rc, (new SKColor(40, 150, 200, 110), 0), (new SKColor(10, 40, 90, 190), 1)));
                    c.Save(); using (var clip = RR(rc, 6)) c.ClipPath(clip, antialias: true);
                    using (var air = new SKPath()) { air.MoveTo(rc.Left, rc.Top); for (float x = rc.Left; x <= rc.Right + 1; x += 3) air.LineTo(x, rc.Top + 6 + 1.6f * MathF.Sin(x * .09f + t * 2)); air.LineTo(rc.Right, rc.Top); air.Close(); Fill(air, new SKColor(6, 8, 12)); }
                    RisingBubbles(new SKRect(rc.Left + 4, rc.Top + 8, rc.Right - 4, rc.Bottom - 4), 14, 5); Fill(new SKRect(rc.Left, rc.Bottom - 4, rc.Right, rc.Bottom), 0, new SKColor(120, 100, 70, 160));
                    c.Restore(); Stroke(rc, 6, glassRim, .8f);
                }); break;
            case "v-wave": GridIn(GridVals(vH), 0, vH, (a, rc, sd) => { }, (rc, row, xs) =>
                {
                    Fill(rc, 6, new SKColor(6, 10, 16)); float Y(int i) => rc.Bottom - 6 - (rc.Height - 16) * Lva(row[i]); int n = row.Count;
                    c.Save(); using (var clip = RR(rc, 6)) c.ClipPath(clip, antialias: true);
                    using (var w = new SKPath())
                    {
                        w.MoveTo(rc.Left, rc.Bottom); w.LineTo(rc.Left, Y(0)); w.LineTo(xs[0], Y(0));
                        for (int i = 0; i + 1 < n; i++) { float mx = (xs[i] + xs[i + 1]) / 2; w.CubicTo(mx, Y(i), mx, Y(i + 1), xs[i + 1], Y(i + 1)); }
                        w.LineTo(rc.Right, Y(n - 1)); w.LineTo(rc.Right, rc.Bottom); w.Close();
                        Fill(w, n > 1 ? SKShader.CreateLinearGradient(new SKPoint(xs[0], 0), new SKPoint(xs[^1], 0), row.Select(a => a.Col).ToArray(), null, SKShaderTileMode.Clamp) : SKShader.CreateColor(row[0].Col));
                        Fill(w, V(rc, (new SKColor(0, 0, 0, 0), .2f), (new SKColor(0, 0, 0, 170), 1))); Stroke(w, W(220), 1.2f);
                    }
                    RisingBubbles(new SKRect(rc.Left + 4, rc.MidY, rc.Right - 4, rc.Bottom - 2), 10, 7);
                    for (int i = 0; i < n; i++) { Line(xs[i], Y(i), xs[i], rc.Bottom, W(40), .6f); Oval(xs[i], Y(i), 2.4f, 2.4f, SKColors.White); }
                    c.Restore(); Stroke(rc, 6, glassRim, .8f);
                }); break;
            case "v-boxer":
                {
                    int rowNo = -1;
                    GridIn(GridVals(vH), 0, vH, (a, rc, sd) => WPiston(a, rc, sd, rowNo == 1), (rc, row, xs) =>
                    { rowNo++; var bar = rowNo == 1 ? new SKRect(rc.Left + 2, rc.Top - 1, rc.Right - 2, rc.Top + 4) : new SKRect(rc.Left + 2, rc.Bottom - 4, rc.Right - 2, rc.Bottom + 1); Fill(bar, 2, SteelV(bar)); });
                    break;
                }

            // ---- two columns of lying widgets
            case "v-manifold": Cols(ColVals(false), WTubeH, false); break;
            case "v-syringe": Cols(ColVals(false), WSyringe, false); break;
            case "v-chip": { var sl = Box(2, 1, 356, vH - 2); Fill(sl, 7, Diag(sl, (new SKColor(190, 230, 255, 30), 0), (new SKColor(190, 230, 255, 8), .5f), (new SKColor(190, 230, 255, 24), 1))); Stroke(sl, 7, new SKColor(210, 235, 255, 110), .8f); Cols(ColVals(true), WChip, true, 40); break; }
            case "v-towers": Cols(ColVals(true), WTankH, true, 44); break;
            case "v-cascade": Cols(ColVals(true), WBasin, true, 42); break;

            // ---- processor and graphics card large, the rest small
            case "v-rings": BigSmall(BigVals(.48f), .48f, WRing, WRing); break;
            case "v-ports": PlateBack(); BigSmall(BigVals(.48f), .48f, WPort, WPort); break;
            case "v-gauges": BigSmall(BigVals(.48f), .48f, WGauge, WGauge); break;
            case "v-cryo": BigSmall(BigVals(.44f), .44f, WCapsule, WCapsule); break;
            case "v-bench": BigSmall(BigVals(.5f), .5f, WFlask, (a, rc, sd) => WTubeC(a, rc, sd, false), (rc, row, xs) => { var bar = new SKRect(rc.Left + 2, rc.Bottom - 3, rc.Right - 2, rc.Bottom); Fill(bar, 0, SteelV(bar)); }); break;
            case "v-station": BigSmall(BigVals(.42f), .42f, WBlock, (a, rc, sd) => { WTubeC(a, rc, sd, false); var ft = Box(rc.MidX - 4, rc.Top - 2, 8, 8); Fill(ft, 1.5f, SteelH(ft)); }, (rc, row, xs) =>
                { using var pipe = new SKPath(); pipe.MoveTo(xs[0], rc.Top); pipe.LineTo(xs[^1], rc.Top); Stroke(pipe, W(30), 7); StrokeSh(pipe, SKShader.CreateLinearGradient(new SKPoint(xs[0], 0), new SKPoint(xs[^1] + 1, 0), new[] { row[0].Col, row[^1].Col }, null, SKShaderTileMode.Clamp), 4.5f); if (animate) FlowDashes(pipe, 30, 1.1f); }); break;
            case "v-plant": BigSmall(BigVals(.46f), .46f, WTank, WInst, (rc, row, xs) => { Line(xs[0], rc.MidY, xs[^1], rc.MidY, new SKColor(90, 200, 255, 130), 1); if (bigPill) Line(xs[0], rc.MidY, xs[0], rc.Top - Ls - 6, new SKColor(90, 200, 255, 130), 1); }); break;
            case "v-board":
                {
                    var pcb = Box(2, 1, 356, vH - 2); Fill(pcb, 7, Diag(pcb, (Back(new SKColor(10, 26, 30)), 0), (Back(new SKColor(6, 12, 18)), 1)));
                    for (int q = 0; q < (int)(vH / 22); q++) { float y = 10 + q * 22; Line(6, y, 30 + q % 4 * 26, y, new SKColor(60, 200, 180, 55), .8f); Line(30 + q % 4 * 26, y, 46 + q % 4 * 26, y + 12, new SKColor(60, 200, 180, 55), .8f); Line(354, y + 6, 330 - q % 3 * 24, y + 6, new SKColor(60, 200, 180, 55), .8f); }
                    BigSmall(BigVals(.46f), .46f, WSocket, WPart); break;
                }
            case "v-digits": BigSmall(BigVals(.42f, false), .42f, (a, rc, sd) => WDigits(a, rc, sd, true), (a, rc, sd) => WDigits(a, rc, sd, false), texts: false); break;

            // ---- tiles
            case "v-tiles": foreach (var (cell, a) in Tiles(Vals(TileCap))) { var b = Deflate(cell, 2); using (var sh = RR(b, 6)) Vessel(sh, b, a, a.Prio + (int)b.Left, 4); Pill(a, b.MidX, b.MidY, b.Width - 6); } break;
            case "v-honey":
                foreach (var (cell, a) in Tiles(Vals(TileCap)))
                {
                    float R = Math.Min(cell.Width / 2 / .866f, cell.Height / 2 * 1.12f) - 1, x = cell.MidX, y = cell.MidY; using var hx = new SKPath();
                    for (int q = 0; q < 6; q++) { float an = MathF.PI / 6 + q * MathF.PI / 3; if (q == 0) hx.MoveTo(x + R * MathF.Cos(an), y + R * MathF.Sin(an)); else hx.LineTo(x + R * MathF.Cos(an), y + R * MathF.Sin(an)); }
                    hx.Close(); Vessel(hx, new SKRect(x - R, y - R, x + R, y + R), a, (int)x, 3); Pill(a, x, y, R * 1.6f);
                }
                break;
            case "v-distro": case "v-metro":
                {
                    var tiles = Tiles(Vals(TileCap), snake: true); if (tiles.Length == 0) break; bool metro = id == "v-metro";
                    if (!metro) { var pl = Box(2, 1, 356, vH - 2); Fill(pl, 9, Diag(pl, (W(30), 0), (W(9), .5f), (W(22), 1))); Stroke(pl, 9, A(glassRim, .5), 1); }
                    foreach (int side in new[] { 0, 1 })
                    {
                        var pts = tiles.Where(x => metro ? x.A.Side == side : side == 0).Select(x => new SKPoint(x.Cell.MidX, x.Cell.MidY)).ToList(); if (pts.Count < 2) continue;
                        using var ch = new SKPath(); ch.MoveTo(pts[0]); foreach (var pt in pts.Skip(1)) ch.LineTo(pt);
                        var c0 = metro ? (side == 0 ? coolPal[0] : warmPal[0]) : tiles[0].A.Col; var c1 = metro ? c0 : tiles[^1].A.Col;
                        Stroke(ch, new SKColor(0, 0, 0, 150), 11); StrokeSh(ch, SKShader.CreateLinearGradient(new SKPoint(0, pts[0].Y), new SKPoint(0, pts[^1].Y + 1), new[] { c0, c1 }, null, SKShaderTileMode.Clamp), 7);
                        if (animate) FlowDashes(ch, 30, 1.2f);
                    }
                    foreach (var (cell, a) in tiles)
                    {
                        float R = Math.Min(cell.Width, cell.Height) / 2 - 3, x = cell.MidX, y = cell.MidY; var box = new SKRect(x - R, y - R, x + R, y + R);
                        using (var sh = Ell(box)) Vessel(sh, box, a, (int)x, 3); Pill(a, x, y, R * 2 - 4);
                    }
                    break;
                }
            case "v-bubbles":
                foreach (var (cell, a) in Tiles(Vals(TileCap)))
                {
                    float R = (Math.Min(cell.Width, cell.Height) / 2 - 1) * (.76f + .24f * Lva(a)), x = cell.MidX, y = cell.MidY + (animate ? 1.5f * MathF.Sin(t * 1.2f + x * .05f) : 0);
                    Glow(x, y, R * 1.25f, R * 1.25f, a.Col, .28);
                    Oval(x, y, R, R, Rad(x - R * .3f, y - R * .3f, R * 1.4f, R * 1.4f, (A(SKColors.White, .55), 0), (A(a.Col, .68), .4f), (A(Darker(a.Col, .7), .8), 1)));
                    using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.4f, StrokeCap = SKStrokeCap.Round, Color = W(120) }) c.DrawArc(new SKRect(x - R * .8f, y - R * .8f, x + R * .8f, y + R * .8f), 205, 50, false, hl);
                    OvalLine(x, y, R, R, new SKColor(235, 245, 255, 170), .8f); Pill(a, x, cell.MidY, cell.Width - 6);
                }
                break;

            // ---- round designs
            case "v-radar":
                {
                    float cx = 180, cy = vH / 2, R = Math.Max(24, Math.Min(vH / 2 - Ls - Vs - 12, 180 - CellMin - 8));
                    var v = Vals(Math.Clamp((int)(2 * MathF.PI * (R + 24) / (CellMin + 8)), 4, 16)); int n = v.Count; if (n == 0) break;
                    if (n <= 10 && vH > 200) { vt = 1.3f; R = Math.Max(24, Math.Min(vH / 2 - Ls - Vs - 12, 180 - CellMin - 8)); }
                    Oval(cx, cy, R, R, Rad(cx, cy, R, R, (new SKColor(20, 30, 44, 200), 0), (new SKColor(6, 8, 12, 230), 1)));
                    for (int q = 1; q <= 4; q++) OvalLine(cx, cy, R * q / 4, R * q / 4, W(36), .6f);
                    using (var poly = new SKPath())
                    {
                        for (int i = 0; i < n; i++) { float an = -MathF.PI / 2 + i * MathF.PI * 2 / n, rr = R * Math.Max(.06f, Lva(v[i])); Line(cx, cy, cx + R * MathF.Cos(an), cy + R * MathF.Sin(an), W(36), .6f); if (i == 0) poly.MoveTo(cx + rr * MathF.Cos(an), cy + rr * MathF.Sin(an)); else poly.LineTo(cx + rr * MathF.Cos(an), cy + rr * MathF.Sin(an)); }
                        poly.Close(); PathGlow(poly, new SKColor(120, 160, 255), .35, 9);
                        var cols = v.Select(a => A(a.Col, .8)).Append(A(v[0].Col, .8)).ToArray();
                        Fill(poly, SKShader.CreateSweepGradient(new SKPoint(cx, cy), cols, null, SKShaderTileMode.Clamp, 0, 360, SKMatrix.CreateRotationDegrees(-90, cx, cy))); Stroke(poly, W(220), 1.1f);
                    }
                    OvalLine(cx, cy, R, R, glassRim, .9f);
                    for (int i = 0; i < n; i++)
                    {
                        float an = -MathF.PI / 2 + i * MathF.PI * 2 / n, rr = R * Math.Max(.06f, Lva(v[i])); Oval(cx + rr * MathF.Cos(an), cy + rr * MathF.Sin(an), 2.6f, 2.6f, v[i].Col);
                        float lx = cx + (R + CellMin / 2 + 5) * MathF.Cos(an), ly = cy + (R + (Ls + Vs) / 2 + 7) * MathF.Sin(an);
                        Text(v[i].Label, lx, ly - 2, Fonts.ExoSemi, Ls, v[i].Col, maxW: CellMin); Text(v[i].Value, lx, ly + Vs - 1, Fonts.Exo, Vs, VC(v[i]), maxW: CellMin);
                    }
                    break;
                }
            case "v-dial":
                {
                    float cx = 180, cy = vH / 2, R = Math.Min(vH / 2 - 9, 168), th = Math.Clamp(R * .14f, 8, 18), lr = R - th - CellMin / 2 - 4; bool centre = lr - CellMin / 2 >= 40;
                    if (lr < 52) { GridIn(GridVals(vH), 0, vH, (a, rc, sd) => WRingP(a, rc, sd, false)); break; }
                    var v = Vals(Math.Clamp((int)(2 * MathF.PI * lr / (CellMin + 5)), 3, 18) + (centre ? 2 : 0)); if (v.Count == 0) break;
                    if (v.Count <= 10 && lr > 70) { vt = 1.3f; lr = R - th - CellMin / 2 - 4; }
                    var bigs = centre ? v.Where(a => a.Big).ToList() : new List<AV>(); var rest = v.Where(a => !bigs.Contains(a)).ToList(); int n = Math.Max(1, rest.Count);
                    var ring = new SKRect(cx - R + th / 2, cy - R + th / 2, cx + R - th / 2, cy + R - th / 2);
                    for (int i = 0; i < rest.Count; i++)
                    {
                        var a = rest[i]; float a0 = -90 + i * 360f / n + 2, sweep = 360f / n - 4; if (n == 1) { a0 = -90; sweep = 359; }
                        using var seg = new SKPath(); seg.AddArc(ring, a0, sweep); using var body = Stroked(seg, th); PathGlow(body, a.Col, .2, 6); Fill(body, W(14));
                        using (var liq = new SKPath()) { liq.AddArc(ring, a0, Math.Max(.5f, sweep * Lva(a))); StrokeSh(liq, ASh(ring, i, P3(a)), th * .7f); }
                        Stroke(body, glassRim, .8f);
                        float am = (a0 + sweep / 2) * MathF.PI / 180, tx = cx + lr * MathF.Cos(am), ty = cy + lr * MathF.Sin(am);
                        Text(a.Label, tx, ty - 2, Fonts.ExoSemi, Ls, a.Col, maxW: CellMin); Text(a.Value, tx, ty + Vs - 1, Fonts.Exo, Vs, VC(a), maxW: CellMin);
                    }
                    if (bigs.Count > 0) Centre(bigs, cx, cy);
                    break;
                }
            case "v-carousel":
                {
                    float hC = Ls + Vs + 44, cx = 180, cy = vH / 2, rx = 180 - CellMin / 2 - 4, ry = vH / 2 - hC / 2 - 2;
                    if (ry < 70) { GridIn(GridVals(vH), 0, vH, WTube); break; }
                    var v = Vals(Math.Clamp((int)(2 * MathF.PI * ry / (hC + 2)), 3, 14) + 2); var bigs = v.Where(a => a.Big).ToList(); var rest = v.Where(a => !bigs.Contains(a)).ToList(); int n = rest.Count;
                    if (n <= 8) { vt = 1.3f; hC = Ls + Vs + 44; rx = 180 - CellMin / 2 - 4; ry = vH / 2 - hC / 2 - 2; }
                    float hubR = Math.Min(ry - hC / 2 - 6, 60);
                    Oval(cx, cy, hubR, hubR, Rad(cx, cy, hubR, hubR, (new SKColor(20, 30, 44), 0), (new SKColor(6, 8, 12), 1)));
                    using (var sw = SKShader.CreateSweepGradient(new SKPoint(cx, cy), new[] { coolPal[0], new SKColor(150, 90, 255), warmPal[0], coolPal[0] }, null, SKShaderTileMode.Clamp, 0, 360, SKMatrix.CreateRotationDegrees(animate ? t * 20 : 0, cx, cy)))
                    using (var hp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Shader = sw }) c.DrawCircle(cx, cy, hubR, hp);
                    if (bigs.Count > 0) Centre(bigs, cx, cy);
                    for (int i = 0; i < n; i++)
                    {
                        var a = rest[i]; float an = -MathF.PI / 2 + (i + .5f) * MathF.PI * 2 / n, x = cx + rx * MathF.Cos(an), y = cy + ry * MathF.Sin(an);
                        Line(cx + (hubR + 3) * MathF.Cos(an), cy + (hubR + 3) * MathF.Sin(an), cx + (hubR + 14) * MathF.Cos(an), cy + (hubR + 14) * MathF.Sin(an), W(40), .8f);
                        ATube(Box(x - 8, y - 17, 16, 34), Lva(a), P3(a), i, false);
                        Text(a.Label, x, y - 21, Fonts.ExoSemi, Ls, a.Col, maxW: CellMin); Text(a.Value, x, y + 19 + Vs, Fonts.Exo, Vs, VC(a), maxW: CellMin);
                    }
                    break;
                }
            case "v-orbit":
                {
                    float cy = vH / 2, ryo = vH / 2 - Ls - 22; if (ryo < 34) { GridIn(GridVals(vH), 0, vH, WTube); break; }
                    int nPer = Math.Clamp((int)(2 * MathF.PI * Math.Min(ryo, 90) / Math.Max(48, Vs * 2.9f)), 2, 9); var v = Vals(2 + 2 * nPer);
                    var bigs = v.Where(a => a.Big).ToList(); if (bigs.Count == 0) bigs = v.Take(1).ToList(); var rest = v.Where(a => !bigs.Contains(a)).ToList();
                    if (rest.Count <= 8 && ryo > 80) vt = 1.2f;
                    for (int si = 0; si < bigs.Count; si++)
                    {
                        float cx = bigs.Count == 1 ? 180 : 92 + si * 176, rxo = bigs.Count == 1 ? 150 : 68;
                        var moons = bigs.Count == 1 ? rest : rest.Where((a, i) => rest.All(z => z.Side == rest[0].Side) ? i % 2 == si : a.Side == bigs[si].Side).ToList();
                        if (moons.Count > nPer) moons = moons.Take(nPer).ToList();
                        OvalLine(cx, cy, rxo, ryo, A(bigs[si].Col, .3), .8f);
                        float sunR = Math.Min(Math.Min(rxo - 26, ryo - 26), 44); var box = new SKRect(cx - sunR, cy - sunR, cx + sunR, cy + sunR);
                        using (var sh = Ell(box)) { float sf = Vessel(sh, box, bigs[si], si, 6); BigFx(bigs[si], box, sf, si); }
                        Pill(bigs[si], cx, cy, sunR * 2 - 4, sunR >= 40);
                        for (int i = 0; i < moons.Count; i++)
                        {
                            var a = moons[i]; float an = -MathF.PI / 2 + (i + .5f) * MathF.PI * 2 / moons.Count + (animate ? .05f * MathF.Sin(t * .5f + i) : 0), x = cx + rxo * MathF.Cos(an), y = cy + ryo * MathF.Sin(an) + 5;
                            float mr = Math.Max(moons.Count <= 4 ? 19 : 15, Vs * 1.12f); var mb = new SKRect(x - mr, y - mr, x + mr, y + mr); using (var sh = Ell(mb)) Vessel(sh, mb, a, i + si * 10, 0);
                            Fill(Box(x - mr, y - Vs / 2 - 1, mr * 2, Vs + 2), 4, new SKColor(6, 8, 12, 150));
                            Text(a.Value, x, y + Vs * .36f, Fonts.Exo, Vs, VC(a), maxW: mr * 2 + 8); Text(a.Label, x, y - mr - 4, Fonts.ExoSemi, Ls, a.Col, maxW: CellMin);
                        }
                    }
                    break;
                }
        }
    }

    /// <summary>The value drawn as glass digits with the liquid inside them.</summary>
    private void WDigits(AV a, SKRect r, int seed, bool big)
    {
        float ls = big ? Math.Max(11, vu) : Ls; Text(a.Label, r.MidX, r.Top + ls + 1, Fonts.ExoSemi, ls, a.Col, maxW: r.Width);
        float availH = r.Height - ls - 9, availW = r.Width - 3; if (availH < 6) return;
        using var tp = new SKPaint { IsAntialias = true, Typeface = Fonts.NumberBold, TextSize = 100 }; float w100 = Math.Max(1, tp.MeasureText(a.Value));
        float size = Math.Min(Math.Min(availH / .74f, availW / w100 * 100), big ? 96 : 26); tp.TextSize = size;
        using var path = tp.GetTextPath(a.Value, r.MidX - tp.MeasureText(a.Value) / 2, r.Top + ls + 6 + (availH + size * .72f) / 2);
        var box = path.Bounds; float sf = Vessel(path, box, a, seed, big ? 6 : 0, A(Mx(a.Col, SKColors.White, .35), big ? .22 : .5)); if (big) BigFx(a, box, sf, seed);
    }
}
