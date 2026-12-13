using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>The animated NemeSIS originals (round 4): scenes that move with load and temperature.
/// Each draws its picture in the 360-wide space and lists every part as value + name along the bottom.</summary>
public sealed partial class LumenHero
{
    private static float Hs(int i) { uint x = (uint)i * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u; x = (x >> 22) ^ x; return (x & 0xFFFFFF) / (float)0x1000000; }
    private Item? Cpu(List<Item> items) => items.FirstOrDefault(i => i.Key == "cpu") ?? items.FirstOrDefault();
    private Item? Gpu(List<Item> items) => items.FirstOrDefault(i => i.Key == "gpu");
    private SKColor TempCol(Item? i) => i == null ? new SKColor(0x4D, 0xC8, 0xFF) : Palette.Warned(i.Temp != null && set.TempGradient ? Fx.TempColour(i.Temp) : LumenArt.Colours("")[Math.Min(i.Colour, 3)], K(i));
    private float LoadOf(Item? i) => i == null ? 0 : (float)LvOf(i, LoadFill(i));

    /// <summary>Value above name for every part, spread along a line at the bottom.</summary>
    private void BottomRow(List<Item> items, float valueY)
    {
        var xs = Centres(items.Count, 80);
        for (int k = 0; k < items.Count; k++)
        {
            var i = items[k];
            Text(i.Value, xs[k], valueY, Fonts.Exo, i.Big ? 17 : 15, Palette.Warned(pal.Value, K(i)), maxW: 72);
            Text(i.Caption, xs[k], valueY + 14, Fonts.ExoSemi, 10.5f, i.Big ? TempCol(i) : pal.Label, maxW: 72);
        }
    }
    private void Scene(SKRect r, SKColor top, SKColor bottom, float rad = 14) => Fill(r, rad, V(r, (Back(top), 0), (Back(bottom), 1)));
    private void StarField(SKRect r, int seed, int n = 60)
    {
        for (int i = 0; i < n; i++)
        {
            float tw = animate ? .5f + .5f * MathF.Sin(t * (1 + Hs(seed + i)) + i) : .8f;
            Oval(r.Left + Hs(seed + i) * r.Width, r.Top + Hs(seed + i + 500) * r.Height, .5f + Hs(seed + i + 900), .5f + Hs(seed + i + 900), W((byte)(40 + 150 * tw * Hs(seed + i + 7))));
        }
    }
    private void ClipTo(SKRect r, float rad = 14) { c.Save(); c.ClipRoundRect(new SKRoundRect(r, rad), antialias: true); }

    // ---------------------------------------------------------------- Aurora Ribbons: green = CPU, blue = GPU, violet = RAM
    private void Aurora(List<Item> items)
    {
        var r = Box(2, 2, 356, 206); Scene(r, new SKColor(0x02, 0x04, 0x10), new SKColor(0x06, 0x12, 0x24)); ClipTo(r);
        StarField(r, 31);
        var bands = new[] { (Cpu(items), new SKColor(0x3A, 0xFF, 0x9A)), (Gpu(items), new SKColor(0x4D, 0xC8, 0xFF)), (items.FirstOrDefault(i => i.Key == "ram"), new SKColor(0xB0, 0x5C, 0xFF)) };
        for (int b = 0; b < bands.Length; b++)
        {
            var (it, col0) = bands[b]; if (it == null) continue;
            var col = Palette.Warned(col0, K(it)); float inten = it.Key == "ram" ? (float)it.Fill : LoadOf(it);
            using var path = new SKPath(); var tops = new List<SKPoint>();
            for (float x = r.Left; x <= r.Right + 4; x += 6)
            {
                float y = 90 + b * 30 + 22 * MathF.Sin(x * .018f + t * (.6f + b * .2f)) + 10 * MathF.Sin(x * .045f - t * 1.1f);
                float h = (34 + 80 * inten) * (.6f + .4f * MathF.Sin(x * .07f + t * 2 + b));
                tops.Add(new SKPoint(x, y - h)); if (x == r.Left) path.MoveTo(x, y); else path.LineTo(x, y);
            }
            for (int k = tops.Count - 1; k >= 0; k--) path.LineTo(tops[k]);
            path.Close();
            using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 20), new SKPoint(0, 180), new[] { A(col, 0), A(col, .35 + .4 * inten), A(col, .05) }, new[] { 0, .7f, 1 }, SKShaderTileMode.Clamp) };
            c.DrawPath(path, p);
            using var streak = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, StrokeWidth = 1.2f, Color = A(col, .18 + .25 * inten) };
            for (int k = 0; k < tops.Count; k += 2) c.DrawLine(tops[k].X, tops[k].Y + 6, tops[k].X, tops[k].Y + 50 + 30 * inten, streak);
        }
        using (var hills = new SKPath()) { hills.MoveTo(r.Left, r.Bottom); hills.LineTo(r.Left, 186); hills.QuadTo(100, 166, 180, 186); hills.QuadTo(270, 170, r.Right, 190); hills.LineTo(r.Right, r.Bottom); hills.Close(); Fill(hills, new SKColor(0x02, 0x03, 0x06)); }
        c.Restore();
        BottomRow(items, 228);
    }

    // ---------------------------------------------------------------- Rain Window: raindrops run faster with load
    private void RainWindow(List<Item> items)
    {
        var r = Box(2, 2, 356, 206); Scene(r, new SKColor(0x0A, 0x10, 0x20), new SKColor(0x18, 0x10, 0x20)); ClipTo(r);
        for (int i = 0; i < 16; i++)
        {
            var bc = new[] { new SKColor(0xFF, 0xB0, 0x40), new SKColor(0xFF, 0x50, 0x90), new SKColor(0x40, 0xC8, 0xFF) }[i % 3];
            Glow(r.Left + Hs(i) * r.Width, 110 + Hs(i + 4) * 100, 14 + 16 * Hs(i + 8), 14 + 16 * Hs(i + 8), bc, .35);
        }
        var cpu = Cpu(items); const float speed = .8f; // steady: a pace from the load made the drops jump
        for (int i = 0; i < 26; i++)
        {
            float x = r.Left + 8 + Hs(i * 3) * (r.Width - 16), life = 3 + Hs(i) * 3, k = ((t * speed + Hs(i + 7) * life) % life) / life, y = r.Top + k * r.Height, rr = 2.5f + 4 * Hs(i + 11);
            Line(x, r.Top + k * r.Height * .6f, x + 1.5f * MathF.Sin(i), y, W(30), rr * .6f);
            Oval(x, y, rr * .8f, rr, Rad(x - rr * .3f, y - rr * .3f, rr * 1.2f, rr * 1.2f, (W(220), 0), (new SKColor(140, 170, 220, 120), 1)));
        }
        Fill(r, 0, W(10));
        c.Restore();
        if (cpu != null) Text(cpu.Value, 180, 120, Fonts.Exo, 54, Palette.Warned(new SKColor(0xF4, 0xF6, 0xFA), K(cpu)), glow: true);
        BottomRow(items, 228);
    }

    // ---------------------------------------------------------------- Jacob's Ladder: the arc climbs faster with load
    private void JacobsLadder(List<Item> items)
    {
        var big = items.Where(i => i.Big).ToList(); if (big.Count == 0) big = items.Take(1).ToList();
        var xs = Centres(big.Count, 170);
        for (int k = 0; k < big.Count; k++)
        {
            var i = big[k]; float cx = xs[k], load = LoadOf(i);
            var col = Mx(new SKColor(0xB0, 0x8C, 0xFF), new SKColor(0x4D, 0xE8, 0xFF), load); col = Palette.Warned(col, K(i));
            Line(cx - 8, 196, cx - 48, 20, new SKColor(0xB0, 0xB4, 0xBE), 3); Line(cx + 8, 196, cx + 48, 20, new SKColor(0xB0, 0xB4, 0xBE), 3);
            float period = 1.8f, kk = animate ? (t % period) / period : .55f, y = 190 - kk * 160, gap = 9 + (196 - y) / 176 * 40;
            int seed = animate ? (int)(t * 20) + k * 99 : k * 99;
            using var arc = new SKPath(); arc.MoveTo(cx - gap, y);
            for (int s2 = 1; s2 < 10; s2++) arc.LineTo(cx - gap + 2 * gap * s2 / 10f, y - 12 * MathF.Sin(s2 / 10f * MathF.PI) + (Hs(seed * 7 + s2) - .5f) * 8);
            arc.LineTo(cx + gap, y);
            Glow(cx, y, 70, 50, col, .35);
            using (var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 9, Color = A(col, .7), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5), BlendMode = SKBlendMode.Plus }) c.DrawPath(arc, g);
            Stroke(arc, SKColors.White, 2);
            var b = Box(cx - 40, 194, 80, 12); Fill(b, 4, V(b, (new SKColor(200, 205, 215), 0), (new SKColor(60, 64, 72), 1)));
            Text(i.Value, cx, 232, Fonts.Exo, 18, Palette.Warned(pal.Value, K(i)), maxW: 90);
            Text(i.Caption, cx, 247, Fonts.ExoSemi, 10.5f, col, maxW: 90);
        }
        var small = items.Where(i => !big.Contains(i)).ToList();
        if (small.Count > 0) Text(string.Join("   ", small.Select(i => i.Caption + " " + i.Value)), 180, 260, Fonts.ExoSemi, 10.5f, pal.Label, maxW: 340);
    }

    // ---------------------------------------------------------------- Waterfall: more water with more load
    // A gorge at dusk: rock walls with ledges and moss, a river spilling over the lip, a curtain of falling water with
    // streaks and foam, spray and mist where it lands, and a pool with ripples and the fall's reflection.
    private void Waterfall(List<Item> items)
    {
        var r = Box(2, 2, 356, 206); Scene(r, new SKColor(0x0B, 0x1E, 0x24), new SKColor(0x03, 0x0A, 0x10)); ClipTo(r);
        var cpu = Cpu(items); float load = LoadOf(cpu), cx = 180, lip = 46, pool = 170;
        var wc = Mx(new SKColor(0x8C, 0xD8, 0xF0), TempCol(cpu), .22); float w = 38 + 92 * load;
        // dusk glow behind the gorge and far hills
        Glow(cx, 40, 170, 70, new SKColor(0x4A, 0x9A, 0x9A), .25);
        using (var hills = new SKPath())
        {
            hills.MoveTo(r.Left, 70);
            for (int i = 0; i <= 24; i++) { float x = r.Left + r.Width * i / 24f; hills.LineTo(x, 58 + 10 * MathF.Sin(i * 1.3f) + 6 * Hs(i + 70)); }
            hills.LineTo(r.Right, pool); hills.LineTo(r.Left, pool); hills.Close();
            Fill(hills, new SKColor(0x0E, 0x22, 0x26));
        }
        // the two rock walls, jagged, lit a little from the fall
        foreach (int side in new[] { -1, 1 })
        {
            float inner = cx + side * (w / 2 + 6);
            using var rock = new SKPath();
            float outer = side < 0 ? r.Left : r.Right;
            rock.MoveTo(outer, 24 + 6 * Hs(side + 9));
            int n = 14;
            for (int i = 0; i <= n; i++)
            {
                float f = i / (float)n, y = 24 + (pool + 4 - 24) * f;
                float x = inner + side * (4 + 10 * Hs(i * 3 + side + 20) + 14 * MathF.Max(0, .35f - f) * 2);
                if (i == 0) rock.LineTo(inner + side * 18, 26); rock.LineTo(x, y);
            }
            rock.LineTo(outer, pool + 4); rock.Close();
            Fill(rock, Hz(new SKRect(MathF.Min(outer, inner), 0, MathF.Max(outer, inner), 1),
                side < 0 ? new[] { (new SKColor(0x15, 0x19, 0x1C), 0f), (new SKColor(0x2C, 0x33, 0x36), .8f), (new SKColor(0x3A, 0x44, 0x46), 1f) }
                         : new[] { (new SKColor(0x3A, 0x44, 0x46), 0f), (new SKColor(0x2C, 0x33, 0x36), .2f), (new SKColor(0x15, 0x19, 0x1C), 1f) }));
            c.Save(); c.ClipPath(rock, antialias: true);
            // boulders: irregular stones, lit from the top left, darker towards the back
            for (int k = 0; k < 34; k++)
            {
                float bx = (side < 0 ? r.Left : inner) + (side < 0 ? (inner - r.Left + 10) : (r.Right - inner + 10)) * Hs(k * 5 + side + 300) - (side < 0 ? 0 : 10);
                float by = 22 + (pool - 14) * Hs(k * 7 + side + 301), br = 9 + 15 * Hs(k + side * 3 + 302);
                using var stone = new SKPath();
                for (int q = 0; q < 8; q++)
                {
                    float an = q / 8f * MathF.PI * 2, rr = br * (.75f + .45f * Hs(k * 11 + q + side * 5 + 303));
                    var pt = new SKPoint(bx + MathF.Cos(an) * rr, by + MathF.Sin(an) * rr * .8f); if (q == 0) stone.MoveTo(pt); else stone.LineTo(pt);
                }
                stone.Close();
                float lit = .55f + .45f * Hs(k + 320);
                Fill(stone, Rad(bx - br * .4f, by - br * .45f, br * 1.6f, br * 1.4f, (Mx(new SKColor(0x58, 0x62, 0x64), new SKColor(0x30, 0x37, 0x3A), 1 - lit), 0), (new SKColor(0x1A, 0x1E, 0x21), 1)));
                using var ol = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(0x08, 0x0A, 0x0C, 160) }; c.DrawPath(stone, ol);
            }
            // spray keeps the rock beside the fall wet: a cool sheen near the water
            Fill(Box(side < 0 ? inner - 30 : inner, 40, 30, pool - 40), 0, Hz(Box(side < 0 ? inner - 30 : inner, 0, 30, 1), side < 0 ? new[] { (A(wc, 0), 0f), (A(wc, .18), 1f) } : new[] { (A(wc, .18), 0f), (A(wc, 0), 1f) }));
            // moss patches
            for (int k = 0; k < 7; k++) Glow(inner + side * (12 + 60 * Hs(k + 50)), 40 + 120 * Hs(k + side * 13 + 60), 16, 6, new SKColor(0x3A, 0x6A, 0x3A), .35);
            c.Restore();
            // trees on top
            for (int k = 0; k < 5; k++)
            {
                float tx = inner + side * (20 + k * 26 + 8 * Hs(k + 90)), th = 18 + 14 * Hs(k + 91), ty = 28 + 4 * Hs(k + 92);
                using var tree = new SKPath(); tree.MoveTo(tx, ty - th); tree.LineTo(tx + th * .32f, ty); tree.LineTo(tx - th * .32f, ty); tree.Close();
                Fill(tree, new SKColor(0x08, 0x14, 0x12));
            }
        }
        // the river on top, and the curtain of falling water, a little wider at the bottom
        float top = lip, bottom = pool + 2, wb = w * 1.12f;
        // the river comes over the lip: a dark band of water bending over a bright, rounded edge
        using (var river = new SKPath())
        {
            river.MoveTo(cx - w / 2 - 6, lip - 10); river.LineTo(cx + w / 2 + 6, lip - 10);
            river.QuadTo(cx + w / 2 + 3, lip + 2, cx + w / 2, lip + 4); river.LineTo(cx - w / 2, lip + 4); river.QuadTo(cx - w / 2 - 3, lip + 2, cx - w / 2 - 6, lip - 10); river.Close();
            Fill(river, V(Box(0, lip - 10, 1, 14), (A(Darker(wc, .45), .9), 0), (A(wc, .9), .6f), (A(Lighter(wc, .7), 1), 1)));
        }
        Line(cx - w / 2 - 2, lip + 1, cx + w / 2 + 2, lip + 1, new SKColor(245, 252, 255, 200), 1.6f);
        using (var curtain = new SKPath())
        {
            curtain.MoveTo(cx - w / 2, top); curtain.CubicTo(cx - w / 2 - 2, top + 30, cx - wb / 2, bottom - 40, cx - wb / 2, bottom);
            curtain.LineTo(cx + wb / 2, bottom); curtain.CubicTo(cx + wb / 2, bottom - 40, cx + w / 2 + 2, top + 30, cx + w / 2, top); curtain.Close();
            Fill(curtain, Hz(Box(cx - wb / 2, 0, wb, 1), (A(Darker(wc, .2), .55), 0), (A(wc, .8), .25f), (A(Lighter(wc, .45), .92), .5f), (A(wc, .8), .75f), (A(Darker(wc, .2), .55), 1)));
            c.Save(); c.ClipPath(curtain, antialias: true);
            // streaks: long and short lines falling at one steady pace, brighter in the middle
            using var sp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
            for (int i = 0; i < 70; i++)
            {
                float fx = Hs(i * 3 + 1), len = 10 + 26 * Hs(i + 7), sp0 = 90 + 40 * Hs(i + 11), y = top - len + ((t * sp0 + Hs(i + 5) * 200) % (bottom - top + len));
                float k = (y - top) / (bottom - top), half = (w + (wb - w) * k) / 2, x = cx - half + fx * half * 2;
                sp.StrokeWidth = .6f + 1.4f * Hs(i + 13); sp.Color = new SKColor(255, 255, 255, (byte)(60 + 120 * (1 - MathF.Abs(fx - .5f) * 1.6f)));
                c.DrawLine(x, y, x + .5f, y + len, sp);
            }
            c.Restore();
            // white foam along both edges
            using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, Color = new SKColor(240, 250, 255, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.2f) };
            c.DrawPath(curtain, edge);
        }
        // the pool: deep water, the fall's reflection, ripples spreading from where it lands
        var pr = Box(r.Left, pool, r.Width, r.Bottom - pool);
        Fill(pr, 0, V(pr, (Darker(wc, .45), 0), (new SKColor(0x03, 0x0C, 0x16), 1)));
        Fill(Box(cx - wb / 2, pool, wb, 30), 0, V(Box(0, pool, 1, 30), (A(Lighter(wc, .2), .35), 0), (A(wc, 0), 1)));
        using (var rp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .9f })
            for (int k = 0; k < 4; k++)
            {
                float q = (t * .35f + k / 4f) % 1f; rp.Color = new SKColor(220, 240, 255, (byte)(120 * (1 - q)));
                c.DrawOval(cx, pool + 6 + 10 * q, wb / 2 + 70 * q, 3 + 7 * q, rp);
            }
        using (var hl = new SKPaint { IsAntialias = true, Color = new SKColor(200, 230, 255, 40) })
            for (int k = 0; k < 10; k++) { float x = r.Left + 20 + 320 * Hs(k + 140), y = pool + 10 + 26 * Hs(k + 141); c.DrawRect(x, y, 14 + 20 * Hs(k + 142), 1, hl); }
        // foam where the water lands, spray drops and a rising mist
        using (var foam = new SKPaint { IsAntialias = true, Color = new SKColor(245, 250, 255, 200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) })
            for (int i = 0; i < 14; i++) c.DrawOval(cx + (Hs(i + 160) - .5f) * wb * 1.2f, pool + 2 + 2 * MathF.Sin(t * 3 + i), 6 + 6 * Hs(i + 161), 3 + 2 * Hs(i + 162), foam);
        using (var drop = new SKPaint { IsAntialias = true, Color = new SKColor(235, 245, 255, 200) })
            for (int i = 0; i < 26; i++)
            {
                float q = (t * .9f + Hs(i + 180)) % 1f, dir = (Hs(i + 181) - .5f) * 2;
                float x = cx + dir * wb * .4f + dir * 40 * q, y = pool - 34 * q * (1 - q) * 4 * (.5f + Hs(i + 182));
                drop.Color = new SKColor(235, 245, 255, (byte)(200 * (1 - q))); c.DrawCircle(x, y, .8f + Hs(i + 183), drop);
            }
        using (var mist = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 14) })
            for (int i = 0; i < 10; i++)
            {
                float q = (t * .12f + Hs(i + 200)) % 1f;
                mist.Color = new SKColor(230, 242, 250, (byte)((40 + 60 * load) * MathF.Sin(MathF.PI * q)));
                c.DrawCircle(cx + (Hs(i + 201) - .5f) * (wb + 80) + 10 * MathF.Sin(t * .6f + i), pool - 6 - 50 * q, 16 + 14 * load + 10 * q, mist);
            }
        c.Restore();
        BottomRow(items, 228);
    }

    // ---------------------------------------------------------------- Spectrum Ring: right half CPU, left half GPU
    private void SpectrumRing(List<Item> items)
    {
        var cpu = Cpu(items); var gpu = Gpu(items) ?? cpu; float cx = 180, cy = 104;
        float lc = LoadOf(cpu), lg = LoadOf(gpu);
        Glow(cx, cy, 150, 150, TempCol(cpu), .15 + .15 * lc);
        for (int k = 0; k < 48; k++)
        {
            bool right = k < 24; float load = right ? lc : lg;
            float a = k / 48f * MathF.PI * 2 - MathF.PI / 2, wob = animate ? MathF.Abs(MathF.Sin(t * (2 + k % 5) + k * .7f)) : .5f + .5f * Hs(k);
            float v = .15f + .85f * wob * load + .05f, r0 = 62, r1 = r0 + 36 * v;
            Line(cx + MathF.Cos(a) * r0, cy + MathF.Sin(a) * r0, cx + MathF.Cos(a) * r1, cy + MathF.Sin(a) * r1, TempCol(right ? cpu : gpu), 4.5f);
        }
        Oval(cx, cy, 57, 57, Rad(cx, cy, 57, 57, (new SKColor(0x18, 0x1A, 0x22), 0), (new SKColor(0x08, 0x08, 0x0C), 1)));
        if (cpu != null) { Text(cpu.Value, cx, cy + 8, Fonts.Exo, 30, Palette.Warned(new SKColor(0xF4, 0xF6, 0xFA), K(cpu))); Text(cpu.Caption, cx, cy + 26, Fonts.ExoSemi, 10.5f, pal.Label); }
        BottomRow(items.Where(i => i != cpu).ToList(), 238);
    }

    // ---------------------------------------------------------------- Spiral Galaxy: a calm, steady spin
    private void Galaxy(List<Item> items)
    {
        var r = Box(2, 2, 356, 206); Scene(r, new SKColor(2, 2, 8), new SKColor(4, 4, 12)); ClipTo(r);
        StarField(r, 41);
        var cpu = Cpu(items); float load = LoadOf(cpu), cx = 180, cy = 104, rot = t * .35f;
        Glow(cx, cy, 70, 50, new SKColor(0xFF, 0xE0, 0xB0), .7);
        var core = TempCol(cpu);
        using var dp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
        for (int i = 0; i < 520; i++)
        {
            float arm = i % 2 * MathF.PI, d = MathF.Pow(Hs(i), .7f), ang = arm + d * 5.5f + rot + (Hs(i + 3) - .5f) * .6f;
            float rr = d * 160, x = cx + MathF.Cos(ang) * rr, y = cy + MathF.Sin(ang) * rr * .5f;
            dp.Color = A(Mx(new SKColor(0xFF, 0xE8, 0xC0), d > .5f ? new SKColor(0x6A, 0x9C, 0xFF) : core, d), .25 + .6 * (1 - d));
            c.DrawCircle(x, y, .6f + 1.1f * Hs(i + 7), dp);
        }
        c.Restore();
        BottomRow(items, 228);
    }

    // ---------------------------------------------------------------- Storm Cloud: lightning strikes more often with load
    private void Storm(List<Item> items)
    {
        var r = Box(2, 2, 356, 206); Scene(r, new SKColor(0x08, 0x0A, 0x14), new SKColor(0x14, 0x16, 0x20)); ClipTo(r);
        var gpu = Gpu(items) ?? Cpu(items); float load = LoadOf(gpu), period = 1.6f, since = animate ? t % period : .05f; bool flash = since < .18f;
        if (flash) Fill(r, 0, new SKColor(200, 210, 255, (byte)(50 * (1 - since / .18f))));
        using (var cloud = new SKPaint { IsAntialias = true, Color = flash ? new SKColor(0x9A, 0xA0, 0xC0) : new SKColor(0x40, 0x44, 0x54), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10) })
            for (int i = 0; i < 12; i++) c.DrawCircle(40 + i * 25 + 5 * MathF.Sin(t + i), 56 + 16 * MathF.Sin(i * 1.7f), 32 + 12 * Hs(i), cloud);
        if (flash)
        {
            int seed = animate ? (int)(t / period) : 3; float x = 100 + Hs(seed) * 160, y = 80;
            using var bolt = new SKPath(); bolt.MoveTo(x, y);
            while (y < 200) { x += (Hs(seed * 13 + (int)y) - .5f) * 34; y += 18; bolt.LineTo(x, y); }
            using (var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 8, Color = new SKColor(0xB0, 0xC8, 0xFF, 180), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }) c.DrawPath(bolt, g);
            Stroke(bolt, SKColors.White, 2);
        }
        for (int i = 0; i < 40; i++) { float x = r.Left + Hs(i) * r.Width, y = 80 + ((t * 300 + Hs(i + 3) * 130) % 130); Line(x, y, x - 4, y + 11, new SKColor(160, 180, 220, 90), 1); }
        c.Restore();
        BottomRow(items, 228);
    }

    // ---------------------------------------------------------------- Liquid Orb: two orbs, CPU and GPU; each wobbles harder with its own load
    private void LiquidOrb(List<Item> items)
    {
        var cpu = Cpu(items); var gpu = Gpu(items);
        var orbs = new List<(Item? It, float Cx)>();
        if (cpu != null && gpu != null) { orbs.Add((cpu, 94)); orbs.Add((gpu, 266)); }
        else orbs.Add((cpu ?? gpu, 180));
        bool two = orbs.Count == 2; float R = two ? 60 : 82, cy = 104;
        foreach (var (it, cx) in orbs)
        {
            float load = LoadOf(it), ph = cx * .05f; var col = TempCol(it);
            Glow(cx, cy, R * 1.9f, R * 1.7f, col, .28);
            using var orb = new SKPath();
            for (int k = 0; k <= 96; k++)
            {
                float a = k / 96f * MathF.PI * 2, wob = (R / 82f) * (6 + 18 * load) * (MathF.Sin(a * 3 + t * 2 + ph) * .5f + MathF.Sin(a * 5 - t * 3 + ph) * .3f + MathF.Sin(a * 2 + t * 1.3f) * .2f);
                float rr = R + wob; var pt = new SKPoint(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr);
                if (k == 0) orb.MoveTo(pt); else orb.LineTo(pt);
            }
            orb.Close();
            Fill(orb, Rad(cx - R * .34f, cy - R * .41f, R * 1.58f, R * 1.58f, (Lighter(col, .6), 0), (col, .4f), (Darker(col, .6), 1)));
            // glossy 3D: darker rim, light coming back through the bottom, moving light inside, a sharp and a soft highlight
            c.Save(); c.ClipPath(orb, antialias: true);
            using (var rim = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx - R * .1f, cy - R * .15f), R * 1.25f, new[] { SKColors.Transparent, SKColors.Transparent, new SKColor(0, 0, 0, 130) }, new[] { 0, .62f, 1 }, SKShaderTileMode.Clamp) }) c.DrawRect(cx - R * 1.6f, cy - R * 1.6f, R * 3.2f, R * 3.2f, rim);
            using (var back = new SKPaint { IsAntialias = true, Color = Lighter(col, .55).WithAlpha(150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, R * .12f) }) c.DrawOval(new SKRect(cx - R * .55f, cy + R * .55f, cx + R * .55f, cy + R * 1.0f), back);
            using (var cau = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = Lighter(col, .7).WithAlpha(70), BlendMode = SKBlendMode.Screen })
                for (int q = 0; q < 8; q++) { float qx = cx + R * .6f * MathF.Sin(t * .7f + q * 1.9f), qy = cy + R * .2f + R * .35f * MathF.Cos(t * .5f + q * 2.3f), qr = R * (.12f + .06f * MathF.Sin(t + q)); using var ap = new SKPath(); ap.AddArc(new SKRect(qx - qr, qy - qr * .6f, qx + qr, qy + qr * .6f), (t * 60 + q * 45) % 360, 130); c.DrawPath(ap, cau); }
            c.Restore();
            using (var soft = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, R * .08f) }) c.DrawOval(new SKRect(cx - R * .62f, cy - R * .68f, cx - R * .08f, cy - R * .32f), soft);
            Oval(cx - R * .38f, cy - R * .52f, R * .12f, R * .07f, W(220));
            if (it != null) { Text(it.Value, cx, cy + (two ? 9 : 12), Fonts.Exo, two ? 28 : 36, Darker(col, .82)); Text(it.Caption, cx, cy + (two ? 24 : 30), Fonts.ExoSemi, 10.5f, Darker(col, .7)); }
        }
        BottomRow(items.Where(i => i != cpu && i != gpu).ToList(), 236);
    }

    // ---------------------------------------------------------------- Ocean Boat: waves grow with load
    private void Ocean(List<Item> items)
    {
        var r = Box(2, 2, 356, 206); Scene(r, new SKColor(0x10, 0x18, 0x40), new SKColor(0xFF, 0x8A, 0x50)); ClipTo(r);
        // stars in the dark part of the sky, a sun with a soft halo
        using (var st = new SKPaint { IsAntialias = true })
            for (int i = 0; i < 26; i++) { float sx = r.Left + (i * 137 % 349) + 4, sy = r.Top + 6 + (i * 53 % 60); st.Color = new SKColor(255, 255, 255, (byte)(60 + 110 * (.5f + .5f * MathF.Sin(t * 1.7f + i)))); c.DrawCircle(sx, sy, .7f, st); }
        Oval(262, 118, 70, 70, Rad(262, 118, 70, 70, (new SKColor(0xFF, 0xC0, 0x70, 110), 0), (new SKColor(0xFF, 0x90, 0x50, 0), 1)));
        Oval(262, 118, 28, 28, new SKColor(0xFF, 0xD0, 0x80));
        // drifting clouds lit from below
        using (var cl = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xB0, 0x80, 60), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) })
            for (int i = 0; i < 3; i++) { float x = r.Left - 60 + ((t * (4 + i) + i * 140) % (r.Width + 120)); c.DrawOval(new SKRect(x, 70 + i * 12, x + 80, 80 + i * 12), cl); }
        var gpu = Gpu(items) ?? Cpu(items); float amp = 4 + 22 * LoadOf(gpu);
        for (int layer = 0; layer < 3; layer++)
        {
            float baseY = 132 + layer * 26; var col = Mx(new SKColor(0x20, 0x50, 0x90), new SKColor(0x06, 0x14, 0x30), layer / 2.0);
            float Y(float x) => baseY + amp * (.6f - layer * .15f) * MathF.Sin(x * .03f + t * (1.2f + layer * .4f) + layer);
            using var w = new SKPath(); w.MoveTo(r.Left, r.Bottom);
            for (float x = r.Left; x <= r.Right; x += 4) w.LineTo(x, Y(x));
            w.LineTo(r.Right, r.Bottom); w.Close();
            // each wave: lighter at the crest, darker below
            Fill(w, V(new SKRect(r.Left, baseY - amp, r.Right, r.Bottom), (Back(Mx(col, new SKColor(0xFF, 0xA0, 0x70), .28)), 0), (Back(col), .25f), (Back(Mx(col, SKColors.Black, .4)), 1)));
            using (var crest = new SKPath()) { crest.MoveTo(r.Left, Y(r.Left)); for (float x = r.Left; x <= r.Right; x += 4) crest.LineTo(x, Y(x)); using var cp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(0xFF, 0xD8, 0xB0, (byte)(110 - layer * 30)) }; c.DrawPath(crest, cp); }
            // the sun's path on the water: short bright strokes that shimmer
            using (var glint = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xE0, 0xA0, (byte)(150 - layer * 40)) })
                for (int g2 = 0; g2 < 5; g2++) { float gy = baseY + 6 + g2 * 5, gw = (18 - g2 * 2) * (.6f + .4f * MathF.Sin(t * 3 + g2 + layer)); c.DrawRect(262 - gw / 2 + 3 * MathF.Sin(t * 2 + g2), gy, gw, 1.3f, glint); }
            if (layer == 0)
            {
                float bx = 130, by = Y(bx) - 4, tilt = MathF.Cos(bx * .03f + t * 1.2f) * amp * .6f;
                c.Save(); c.Translate(bx, by); c.RotateDegrees(tilt);
                using (var hull = Poly(P(-30, -6), P(30, -6), P(22, 6), P(-22, 6))) Fill(hull, V(new SKRect(-30, -6, 30, 6), (new SKColor(0x9A, 0x5A, 0x30), 0), (new SKColor(0x3A, 0x1A, 0x0C), 1)));
                using (var mast = new SKPaint { IsAntialias = true, StrokeWidth = 1.6f, Color = new SKColor(0x4A, 0x2A, 0x14) }) c.DrawLine(0, -6, 0, -56, mast);
                using (var sail = Poly(P(1, -8), P(1, -54), P(25, -12))) Fill(sail, Hz(new SKRect(1, -54, 25, -8), (new SKColor(0xFF, 0xF4, 0xE6), 0), (new SKColor(0xE0, 0xC8, 0xB0), 1)));
                using (var jib = Poly(P(-1, -12), P(-1, -46), P(-16, -12))) Fill(jib, Hz(new SKRect(-16, -46, -1, -12), (new SKColor(0xD0, 0xB8, 0xA0), 0), (new SKColor(0xFF, 0xF0, 0xE0), 1)));
                using (var lamp = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0xD0, 0x70), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 2.5f) }) c.DrawCircle(-24, -8, 1.8f, lamp);
                c.Restore();
                // foam at the bow
                using (var foam = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 120), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.5f) })
                    for (int f2 = 0; f2 < 5; f2++) c.DrawCircle(bx + 26 + f2 * 4 + 2 * MathF.Sin(t * 4 + f2), by + 6 - f2 * .5f, 1.6f, foam);
            }
        }
        c.Restore();
        BottomRow(items, 228);
    }
}
