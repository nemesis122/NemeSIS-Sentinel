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
    private SKColor TempCol(Item? i) => i == null ? new SKColor(0x4D, 0xC8, 0xFF) : Palette.Warned(i.Temp != null ? Fx.TempColour(i.Temp) : LumenArt.Colours("")[Math.Min(i.Colour, 3)], K(i));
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

    // ---------------------------------------------------------------- Firefly Jars: more fireflies = more load
    private void Fireflies(List<Item> items)
    {
        var big = items.Where(i => i.Big).ToList(); if (big.Count == 0) big = items.Take(1).ToList();
        var xs = Centres(big.Count, 170);
        for (int k = 0; k < big.Count; k++)
        {
            var i = big[k]; float cx = xs[k], load = LoadOf(i); var jar = Box(cx - 60, 26, 120, 180);
            Fill(jar, 26, W(14));
            var fc = Mx(new SKColor(0xE8, 0xFF, 0x60), TempCol(i), .45);
            int n = 5 + (int)(26 * load);
            for (int f = 0; f < n; f++)
            {
                float x = cx + 44 * MathF.Sin(t * (.4f + Hs(f + k * 50) * .6f) + f * 2.1f), y = 116 + 72 * MathF.Sin(t * (.3f + Hs(f + 9) * .5f) + f * 1.3f);
                float blink = animate ? MathF.Max(0, MathF.Sin(t * (2 + 3 * Hs(f + 3)) + f * 7)) : .4f + .6f * Hs(f + 21);
                Glow(x, y, 15, 15, fc, .85 * blink); Oval(x, y, 1.8f, 1.8f, A(Lighter(fc, .5), .3 + .7 * blink));
            }
            Stroke(jar, 26, W(90), 2);
            Fill(Box(cx - 50, 12, 100, 18), 5, Hz(Box(cx - 50, 12, 100, 18), (new SKColor(90, 60, 20), 0), (new SKColor(240, 200, 110), .35f), (new SKColor(170, 120, 45), .7f), (new SKColor(80, 50, 15), 1)));
            Fill(Box(cx - 50, 44, 8, 146), 4, W(36));
        }
        var small = items.Where(i => !big.Contains(i)).ToList();
        for (int k = 0; k < big.Count; k++) { Text(big[k].Value, xs[k], 228, Fonts.Exo, 18, Palette.Warned(pal.Value, K(big[k])), maxW: 90); Text(big[k].Caption, xs[k], 243, Fonts.ExoSemi, 10.5f, TempCol(big[k]), maxW: 90); }
        if (small.Count > 0)
        {
            string line = string.Join("   ", small.Select(i => i.Caption + " " + i.Value));
            Text(line, 180, 258, Fonts.ExoSemi, 10.5f, pal.Label, maxW: 340);
        }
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
        var cpu = Cpu(items); float speed = .3f + 1.6f * LoadOf(cpu);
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
            float period = 2.4f - 1.6f * load, kk = animate ? (t % period) / period : .55f, y = 190 - kk * 160, gap = 9 + (196 - y) / 176 * 40;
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
    private void Waterfall(List<Item> items)
    {
        var r = Box(2, 2, 356, 206); Scene(r, new SKColor(0x06, 0x14, 0x10), new SKColor(0x02, 0x08, 0x10)); ClipTo(r);
        Fill(Box(r.Left, 30, 100, 180), 0, new SKColor(0x22, 0x26, 0x2A)); Fill(Box(r.Right - 100, 30, 100, 180), 0, new SKColor(0x22, 0x26, 0x2A));
        var cpu = Cpu(items); float load = LoadOf(cpu), w = 30 + 120 * load; var wc = Mx(new SKColor(0x60, 0xC8, 0xFF), TempCol(cpu), .3);
        var fall = Box(180 - w / 2, 30, w, 140);
        Fill(fall, 0, Hz(fall, (A(wc, .5), 0), (A(Lighter(wc, .6), .9), .5f), (A(wc, .5), 1)));
        for (int i = 0; i < 18; i++) { float x = fall.Left + Hs(i) * w, y = 30 + ((t * 160 + Hs(i + 5) * 140) % 140); Line(x, y, x, y + 16, W(110), 1.2f); }
        var pool = Box(r.Left, 166, r.Width, 44); Fill(pool, 0, V(pool, (Darker(wc, .3), 0), (new SKColor(0x04, 0x10, 0x20), 1)));
        using (var mist = new SKPaint { IsAntialias = true, Color = W((byte)(30 + 50 * load)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 12) })
            for (int i = 0; i < 9; i++) c.DrawCircle(180 + (i - 4) * 16 + 6 * MathF.Sin(t * 2 + i), 166 - 6 * MathF.Sin(t * 3 + i), 14 + 8 * load, mist);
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

    // ---------------------------------------------------------------- Spiral Galaxy: spins faster with load
    private void Galaxy(List<Item> items)
    {
        var r = Box(2, 2, 356, 206); Scene(r, new SKColor(2, 2, 8), new SKColor(4, 4, 12)); ClipTo(r);
        StarField(r, 41);
        var cpu = Cpu(items); float load = LoadOf(cpu), cx = 180, cy = 104, rot = t * (.1f + .6f * load);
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
        var gpu = Gpu(items) ?? Cpu(items); float load = LoadOf(gpu), period = 2.2f - 1.8f * load, since = animate ? t % period : .05f; bool flash = since < .18f;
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

    // ---------------------------------------------------------------- Liquid Orb: wobbles harder with load
    private void LiquidOrb(List<Item> items)
    {
        var cpu = Cpu(items); float load = LoadOf(cpu), cx = 180, cy = 104; var col = TempCol(cpu);
        Glow(cx, cy, 160, 140, col, .28);
        using var orb = new SKPath();
        for (int k = 0; k <= 96; k++)
        {
            float a = k / 96f * MathF.PI * 2, wob = (6 + 18 * load) * (MathF.Sin(a * 3 + t * 2) * .5f + MathF.Sin(a * 5 - t * 3) * .3f + MathF.Sin(a * 2 + t * 1.3f) * .2f);
            float rr = 82 + wob; var pt = new SKPoint(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr);
            if (k == 0) orb.MoveTo(pt); else orb.LineTo(pt);
        }
        orb.Close();
        Fill(orb, Rad(cx - 28, cy - 34, 130, 130, (Lighter(col, .6), 0), (col, .4f), (Darker(col, .6), 1)));
        Oval(cx - 28, cy - 40, 22, 12, W(90));
        if (cpu != null) { Text(cpu.Value, cx, cy + 12, Fonts.Exo, 36, Darker(col, .82)); }
        BottomRow(items.Where(i => i != cpu).ToList(), 236);
        if (cpu != null) Text(cpu.Caption, cx, cy + 30, Fonts.ExoSemi, 10.5f, Darker(col, .7));
    }

    // ---------------------------------------------------------------- Ocean Boat: waves grow with load
    private void Ocean(List<Item> items)
    {
        var r = Box(2, 2, 356, 206); Scene(r, new SKColor(0x10, 0x18, 0x40), new SKColor(0xFF, 0x8A, 0x50)); ClipTo(r);
        Oval(262, 118, 28, 28, new SKColor(0xFF, 0xD0, 0x80));
        var gpu = Gpu(items) ?? Cpu(items); float amp = 4 + 22 * LoadOf(gpu);
        for (int layer = 0; layer < 3; layer++)
        {
            float baseY = 132 + layer * 26; var col = Mx(new SKColor(0x20, 0x50, 0x90), new SKColor(0x06, 0x14, 0x30), layer / 2.0);
            using var w = new SKPath(); w.MoveTo(r.Left, r.Bottom);
            for (float x = r.Left; x <= r.Right; x += 4) w.LineTo(x, baseY + amp * (.6f - layer * .15f) * MathF.Sin(x * .03f + t * (1.2f + layer * .4f) + layer));
            w.LineTo(r.Right, r.Bottom); w.Close(); Fill(w, Back(col));
            if (layer == 0)
            {
                float bx = 130, by = baseY + amp * .6f * MathF.Sin(bx * .03f + t * 1.2f) - 4, tilt = MathF.Cos(bx * .03f + t * 1.2f) * amp * .6f;
                c.Save(); c.Translate(bx, by); c.RotateDegrees(tilt);
                Fill(Poly(P(-30, -6), P(30, -6), P(22, 6), P(-22, 6)), new SKColor(0x6A, 0x3A, 0x20));
                Fill(Poly(P(0, -8), P(0, -54), P(24, -12)), new SKColor(0xF4, 0xF0, 0xE6));
                c.Restore();
            }
        }
        c.Restore();
        BottomRow(items, 228);
    }
}
