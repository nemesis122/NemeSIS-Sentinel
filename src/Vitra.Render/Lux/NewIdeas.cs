using SkiaSharp;
using static Vitra.Render.FrameKeep;

namespace Vitra.Render;

/// <summary>Round 6: twenty new design drafts (ids 100–119), drawn in the sidebar's 380-wide space over the hero panel
/// (8,60)-(372,326). CPU at x 100, GPU at x 280. Every draft shows the heading, the value and the hardware name.</summary>
/// <remarks>Built into the app as the Luxury 3D heroes "x-n-0" … "x-n-19"; the film tool draws the same objects.</remarks>
public static class NewIdeas
{
    public static readonly Dictionary<int, (string Title, string Sub)> Info = new()
    {
        [100] = ("OBSIDIAN FOUNTAIN", "water runs down polished obsidian – more with the load"),
        [101] = ("KINTSUGI MONOLITH", "molten gold flows through the cracks – hotter, brighter"),
        [102] = ("MERCURY VORTEX", "liquid metal spins in glass – the funnel deepens with the load"),
        [103] = ("CHROME RIBBON", "a liquid-chrome ribbon waves in a glass case"),
        [104] = ("WATER BELL", "a glass dome of water under a chrome nozzle"),
        [105] = ("CHROME TAP", "the tap pours with the load, the glass fills with the heat"),
        [106] = ("LIQUID TORUS", "a glass ring – the liquid circles faster with the load"),
        [107] = ("WAVE MACHINE", "two liquids rock in a glass box – waves grow with the load"),
        [108] = ("BELL JAR", "a liquid-metal drop floats under a glass dome"),
        [109] = ("INFINITY CUBE", "a brim-full glass cube overflows onto liquid metal"),
        [110] = ("SILICON IMMERSION", "the chip boils in a glass tank – more bubbles with the load"),
        [111] = ("LN2 DEWAR", "a silvered glass flask – the nitrogen fog pours over the rim"),
        [112] = ("MOLTEN GOLD", "a crucible pours glowing gold into the mould"),
        [113] = ("MERCURY DROP", "a liquid-metal drop bounces on a chrome plate"),
        [114] = ("BALL BEARING", "chrome balls roll round the races – faster with the load"),
        [115] = ("GLASS PYRAMID", "liquid in a glass pyramid, a beam of light from the tip"),
        [116] = ("DIAMOND VESSEL", "a brilliant-cut glass diamond filling with liquid"),
        [117] = ("GLASS SPIRE", "a twisted glass sculpture, liquid spiralling up"),
        [118] = ("COOLANT PUMP", "a real pump with a glass top – the impeller spins with the load"),
        [119] = ("CRYSTAL BALL", "coloured mist swirls in crystal on golden claws"),
    };

    // ---------------------------------------------------------------- small helpers
    static SKPaint F(SKColor c) => new() { IsAntialias = true, Color = c };
    static SKPaint FS(SKShader s) => new() { IsAntialias = true, Shader = s };
    static SKPaint S(SKColor c, float w) => new() { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, Color = c, StrokeCap = SKStrokeCap.Round };
    static SKPaint Soft(SKColor c, float blur) => new() { IsAntialias = true, Color = c, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, blur) };
    static SKPaint Glow(SKColor c, float blur) => new() { IsAntialias = true, Color = c, BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, blur) };
    static SKShader V(float y0, float y1, params SKColor[] c) => SKShader.CreateLinearGradient(new SKPoint(0, y0), new SKPoint(0, y1), c, null, SKShaderTileMode.Clamp);
    static SKShader Hz(float x0, float x1, params SKColor[] c) => SKShader.CreateLinearGradient(new SKPoint(x0, 0), new SKPoint(x1, 0), c, null, SKShaderTileMode.Clamp);
    static SKShader Rad(float x, float y, float r, params SKColor[] c) => SKShader.CreateRadialGradient(new SKPoint(x, y), r, c, null, SKShaderTileMode.Clamp);
    static SKColor A(SKColor c, float a) => c.WithAlpha((byte)Math.Clamp(255 * a, 0, 255));
    static SKColor Mix(SKColor a, SKColor b, float k) => new((byte)(a.Red + (b.Red - a.Red) * k), (byte)(a.Green + (b.Green - a.Green) * k), (byte)(a.Blue + (b.Blue - a.Blue) * k), (byte)(a.Alpha + (b.Alpha - a.Alpha) * k));
    static float H(int n) { uint x = (uint)n * 2654435761u; x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return (x & 0xFFFFFF) / 16777216f; }
    static float C01(float v) => Math.Clamp(v, 0, 1);
    static readonly SKColor White = SKColors.White, Black = SKColors.Black;
    static readonly SKColor[] ChromeCols = { new(0x30, 0x33, 0x3A), new(0xE8, 0xEC, 0xF2), new(0x5A, 0x60, 0x6A), new(0x16, 0x18, 0x1C), new(0xB8, 0xBE, 0xC8), new(0x3A, 0x3E, 0x46) };
    static readonly SKColor[] GoldCols = { new(0x5A, 0x3C, 0x10), new(0xFF, 0xE0, 0x8A), new(0xB0, 0x80, 0x2A), new(0x4A, 0x30, 0x0C), new(0xE8, 0xC0, 0x60), new(0x6A, 0x48, 0x14) };
    static SKShader Chrome(float x0, float x1) => Hz(x0, x1, ChromeCols);
    static SKShader Gold(float x0, float x1) => Hz(x0, x1, GoldCols);
    static SKColor TempCol(float tc) { tc = Math.Clamp(tc, 20, 100); var a = new[] { new SKColor(70, 160, 255), new SKColor(60, 220, 150), new SKColor(255, 190, 60), new SKColor(255, 70, 60) }; float f = (tc - 20) / 80 * 3; int i = Math.Min(2, (int)f); return Mix(a[i], a[i + 1], f - i); }

    /// <summary>Glass over a shape: a faint body, a bright left edge, a soft right edge and a thin rim.</summary>
    static void Glass(SKCanvas c, SKPath p, float strength = 1)
    {
        var b = p.Bounds;
        c.DrawPath(p, F(A(White, .05f * strength)));
        c.Save(); c.ClipPath(p, antialias: true);
        c.DrawRect(b.Left + b.Width * .1f, b.Top, b.Width * .1f, b.Height, FS(Hz(b.Left + b.Width * .1f, b.Left + b.Width * .2f, A(White, 0), A(White, .38f * strength), A(White, 0))));
        c.DrawRect(b.Right - b.Width * .16f, b.Top, b.Width * .08f, b.Height, FS(Hz(b.Right - b.Width * .16f, b.Right - b.Width * .08f, A(White, 0), A(White, .16f * strength), A(White, 0))));
        c.Restore();
        c.DrawPath(p, S(A(White, .55f * strength), 1.3f));
    }
    static void Liquid(SKCanvas c, SKPath vessel, float level, SKColor col, float T, int seed, float bubbles = 1)
    {
        var b = vessel.Bounds;
        c.Save(); c.ClipPath(vessel, antialias: true);
        using var surf = new SKPath(); surf.MoveTo(b.Left - 2, level);
        for (float x = b.Left - 2; x <= b.Right + 2; x += 4) surf.LineTo(x, level + bubbles * (1.6f * MathF.Sin(x * .09f + T * 3.1f + seed) + 1.1f * MathF.Sin(x * .21f - T * 2.3f)));
        surf.LineTo(b.Right + 2, b.Bottom + 2); surf.LineTo(b.Left - 2, b.Bottom + 2); surf.Close();
        c.DrawPath(surf, FS(V(level, b.Bottom, Mix(col, White, .25f), col, Mix(col, Black, .45f))));
        c.DrawRect(b.Left, level - 2, b.Width, 4, Soft(A(Mix(col, White, .6f), .7f), 2));
        for (int i = 0; i < 14 * bubbles; i++)
        {
            float ph = (T * (.25f + .3f * H(i + seed)) + H(i * 7 + seed)) % 1, x = b.Left + 6 + (b.Width - 12) * H(i * 3 + seed) + 2 * MathF.Sin(T * 3 + i), y = b.Bottom - 4 - (b.Bottom - level) * ph;
            if (y < level + 2) continue;
            c.DrawCircle(x, y, 1 + 1.6f * H(i + 11), S(A(White, .55f), .8f));
        }
        c.Restore();
    }
    static void Shadow(SKCanvas c, float cx, float y, float rx) => c.DrawOval(new SKRect(cx - rx, y - 5, cx + rx, y + 5), Soft(A(Black, .7f), 5));
    static void Obsidian(SKCanvas c, SKRect r, SKColor col, float T)
    {
        c.DrawRect(r, FS(V(r.Top, r.Bottom, new SKColor(0x26, 0x28, 0x30), new SKColor(0x08, 0x09, 0x0C), new SKColor(0x02, 0x02, 0x03))));
        // side face for depth
        using (var side = new SKPath()) { side.MoveTo(r.Right, r.Top); side.LineTo(r.Right + 12, r.Top - 8); side.LineTo(r.Right + 12, r.Bottom - 8); side.LineTo(r.Right, r.Bottom); side.Close(); c.DrawPath(side, FS(V(r.Top, r.Bottom, new SKColor(0x1A, 0x1B, 0x22), new SKColor(0x04, 0x04, 0x06)))); }
        using (var top = new SKPath()) { top.MoveTo(r.Left, r.Top); top.LineTo(r.Left + 12, r.Top - 8); top.LineTo(r.Right + 12, r.Top - 8); top.LineTo(r.Right, r.Top); top.Close(); c.DrawPath(top, FS(Hz(r.Left, r.Right + 12, new SKColor(0x3A, 0x3D, 0x48), new SKColor(0x70, 0x76, 0x84), new SKColor(0x2A, 0x2C, 0x34)))); }
        // a slow reflection sweeping over the polished face
        float sw = (T * .18f) % 1.6f - .3f;
        c.Save(); c.ClipRect(r);
        using (var refl = new SKPath()) { float x = r.Left + r.Width * sw; refl.MoveTo(x, r.Top); refl.LineTo(x + 22, r.Top); refl.LineTo(x - 18, r.Bottom); refl.LineTo(x - 40, r.Bottom); refl.Close(); c.DrawPath(refl, F(A(White, .07f))); }
        c.DrawRect(r.Left, r.Bottom - 30, r.Width, 30, FS(V(r.Bottom - 30, r.Bottom, A(col, 0), A(col, .18f))));
        c.Restore();
        c.DrawLine(r.Left, r.Top, r.Left, r.Bottom, S(A(White, .35f), 1));
    }
    static bool inApp;
    static void Value(SKCanvas c, float cx, string val, string name, float y = 302)
    {
        if (inApp)
        {   // in the sidebar: through the Luxury 3D text, so it never gets too small and the layout check sees it
            Lux.Text(c, val, cx + 1.5f, y + 2, 27, Fonts.Exo, A(Black, .8f), 0, K(new SKPaint { IsAntialias = true, Color = A(Black, .8f), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }), false);
            Lux.Text(c, val, cx, y, 27, Fonts.Exo, White);
            Lux.Text(c, name, cx, y + 16, 11, Fonts.Label, new SKColor(0xB4, 0xBC, 0xC8));
            return;
        }
        c.DrawText(val, cx + 1.5f, y + 2, K(new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 27, TextAlign = SKTextAlign.Center, Color = A(Black, .8f), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }));
        c.DrawText(val, cx, y, K(new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = 27, TextAlign = SKTextAlign.Center, Color = White }));
        if (!string.IsNullOrEmpty(name)) c.DrawText(name, cx, y + 16, K(new SKPaint { IsAntialias = true, Typeface = Fonts.Label, TextSize = 11, TextAlign = SKTextAlign.Center, Color = new SKColor(0xB4, 0xBC, 0xC8) }));
    }

    public static void Draw(SKCanvas c, int id, float T, double ct, double gt, double cl, double gl)
    {
        CometOn = true; inApp = false;
        var panel = new SKRect(8, 60, 372, 326);
        c.Save(); c.ClipRoundRect(new SKRoundRect(panel, 14), antialias: true);
        for (int k = 0; k < 2; k++)
        {
            float tc = (float)(k == 0 ? ct : gt);
            c.DrawCircle((k == 0 ? 100 : 280) - 70, 80, 4, F(k == 0 ? new SKColor(0xFF, 0xB0, 0x3A) : new SKColor(0x3A, 0xE0, 0x8A)));
            c.DrawText(k == 0 ? "CPU" : "GPU", (k == 0 ? 100 : 280) - 60, 85, K(new SKPaint { IsAntialias = true, Typeface = Fonts.LabelSemi, TextSize = 13, Color = k == 0 ? new SKColor(0xFF, 0x8A, 0x3A) : new SKColor(0x5A, 0xA8, 0xFF) }));
            Side(c, id, k == 0 ? 100 : 280, k, T, (float)(k == 0 ? cl : gl), tc, TempCol(tc), $"{Math.Round(tc)}°", k == 0 ? "AMD Ryzen 9 7950X" : "NVIDIA GeForce RTX 4080");
        }
        c.Restore();
    }
    /// <summary>In the sidebar, through the Luxury 3D frame: idx 0–19, the parts as the app measures them.</summary>
    internal static void DrawSides(SKCanvas c, int idx, Lux.Side[] sd, float T)
    {
        CometOn = Lux.Orbits; // the orbits switch
        inApp = true;
        for (int i = 0; i < sd.Length; i++)
        {
            var s = sd[i]; float cx = 101.5f + 177 * i;
            c.DrawCircle(cx - 70, 80, 4, F(s.Accent));
            Lux.Text(c, s.Label, cx - 60, 85, 13, Fonts.LabelSemi, s.Accent, -1);
            Side(c, 100 + idx, cx, i, T, s.HasLoad ? s.Load / 100f : .3f, s.HasTemp ? s.TempF : 20 + .8f * s.TempF, s.Tc, s.Main, s.Name);
        }
    }
    /// <summary>The comet of Chrome Spheres round the new designs it suits: centre y, width, height of the orbit.</summary>
    internal static bool CometOn = true;
    static readonly Dictionary<int, (float Y, float Rx, float Ry)> Comets = new()
    {
        [100] = (184, 58, 16), [101] = (182, 54, 16), [102] = (190, 58, 16), [104] = (212, 68, 18), [106] = (178, 82, 22), [108] = (192, 62, 18),
        [109] = (212, 64, 18), [110] = (192, 72, 20), [111] = (196, 56, 16), [114] = (178, 82, 22), [115] = (204, 66, 18), [116] = (176, 74, 20),
        [117] = (190, 46, 14), [119] = (176, 72, 20),
    };
    static void Side(SKCanvas c, int id, float cx, int k, float T, float L, float tc, SKColor col, string val, string name)
    {
        float fill = C01((tc - 20) / 80);
        c.DrawCircle(cx, 222, 90, FS(Rad(cx, 222, 90, A(col, .13f), A(col, 0))));
        c.Save(); c.Translate(0, -9);
        bool comet = CometOn && Comets.ContainsKey(id); var co = comet ? Comets[id] : default;
        if (comet) Lux.Comet(c, cx, co.Y, co.Rx, co.Ry, k, col, false, T);
        switch (id)
        {
            case 100: ObsidianFountain(c, cx, T, L, col, k); break;
            case 101: Kintsugi(c, cx, T, L, tc, col, k); break;
            case 102: MercuryVortex(c, cx, T, L, fill, col, k); break;
            case 103: ChromeRibbon(c, cx, T, L, col, k); break;
            case 104: WaterBell(c, cx, T, L, col, k); break;
            case 105: ChromeTap(c, cx, T, L, fill, col, k); break;
            case 106: Torus(c, cx, T, L, fill, col, k); break;
            case 107: WaveMachine(c, cx, T, L, col, k); break;
            case 108: BellJar(c, cx, T, L, col, k); break;
            case 109: InfinityCube(c, cx, T, L, col, k); break;
            case 110: Immersion(c, cx, T, L, col, k); break;
            case 111: Dewar(c, cx, T, L, col, k); break;
            case 112: MoltenGold(c, cx, T, L, fill, tc, k); break;
            case 113: MercuryDrop(c, cx, T, L, col, k); break;
            case 114: Bearing(c, cx, T, L, col, k); break;
            case 115: Pyramid(c, cx, T, L, fill, col, k); break;
            case 116: Diamond(c, cx, T, L, fill, col, k); break;
            case 117: Spire(c, cx, T, L, fill, col, k); break;
            case 118: Pump(c, cx, T, L, col, k); break;
            case 119: CrystalBall(c, cx, T, L, col, k); break;
        }
        if (comet) Lux.Comet(c, cx, co.Y, co.Rx, co.Ry, k, col, true, T);
        c.Restore();
        Value(c, cx, val, name);
    }

    // ---------------------------------------------------------------- the twenty objects
    static void ObsidianFountain(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        OrbitExtras.FloorPlate(c, cx, 272, 64, T);
        var r = new SKRect(cx - 40, 108, cx + 34, 266); Shadow(c, cx, 268, 46);
        Obsidian(c, r, col, T);
        // the water sheet: clear, tinted by the light, streaks running down at a steady pace
        float w = 26 + 40 * L, x0 = cx - 3 - w / 2;
        var sheet = new SKRect(x0, r.Top + 2, x0 + w, r.Bottom);
        c.DrawRect(sheet, FS(V(sheet.Top, sheet.Bottom, A(Mix(col, White, .5f), .25f), A(col, .38f))));
        c.Save(); c.ClipRect(sheet);
        for (int i = 0; i < 22; i++)
        {
            float sx = sheet.Left + sheet.Width * H(i * 5 + k), ph = (T * (.9f + .5f * H(i)) + H(i * 9)) % 1, y = sheet.Top + (sheet.Height + 40) * ph - 30;
            c.DrawLine(sx, y, sx, y + 16 + 18 * H(i + 3), S(A(White, .55f), 1));
        }
        c.Restore();
        c.DrawLine(sheet.Left, sheet.Top, sheet.Right, sheet.Top, S(A(White, .85f), 2));
        // where it lands: foam and rings on the plate
        for (int q = 0; q < 3; q++) { float ph = (T * .7f + q / 3f) % 1; c.DrawOval(new SKRect(cx - 3 - w / 2 - 20 * ph, 268 - 3 - 3 * ph, cx - 3 + w / 2 + 20 * ph, 268 + 3 + 3 * ph), S(A(Mix(col, White, .6f), .6f * (1 - ph)), 1.2f)); }
        c.DrawOval(new SKRect(sheet.Left - 4, 262, sheet.Right + 4, 270), Glow(A(Mix(col, White, .5f), .55f), 4));
    }
    static void Kintsugi(SKCanvas c, float cx, float T, float L, float tc, SKColor col, int k)
    {
        OrbitExtras.FloorPlate(c, cx, 272, 58, T);
        var r = new SKRect(cx - 34, 100, cx + 30, 266); Shadow(c, cx, 268, 42);
        Obsidian(c, r, new SKColor(255, 170, 60), T);
        var gold = Mix(new SKColor(0xFF, 0xC8, 0x50), new SKColor(0xFF, 0x70, 0x30), C01((tc - 50) / 40));
        c.Save(); c.ClipRect(r);
        for (int crk = 0; crk < 3; crk++)
        {
            using var p = new SKPath(); float x = r.Left + 10 + crk * 20 + 6 * H(crk + k * 3), y = r.Top - 2; p.MoveTo(x, y);
            var pts = new List<SKPoint> { new(x, y) };
            for (int s = 0; s < 9; s++) { x += (H(s * 7 + crk * 13 + k) - .5f) * 22; x = Math.Clamp(x, r.Left + 4, r.Right - 4); y += 18 + 6 * H(s + crk); p.LineTo(x, y); pts.Add(new(x, y)); }
            c.DrawPath(p, K(new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, Color = A(gold, .35f + .35f * L), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }));
            c.DrawPath(p, K(new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, Shader = V(r.Top, r.Bottom, new SKColor(0xFF, 0xF0, 0xB0), gold, Mix(gold, Black, .3f)) }));
            // drops of bright gold flowing down the crack
            for (int d = 0; d < 2; d++)
            {
                float ph = (T * (.25f + .35f * L) + d * .5f + crk * .17f) % 1; int si = Math.Min(pts.Count - 2, (int)(ph * (pts.Count - 1))); float f = ph * (pts.Count - 1) - si;
                var pt = new SKPoint(pts[si].X + (pts[si + 1].X - pts[si].X) * f, pts[si].Y + (pts[si + 1].Y - pts[si].Y) * f);
                c.DrawCircle(pt, 5, Glow(A(new SKColor(255, 240, 180), .8f), 3)); c.DrawCircle(pt, 1.8f, F(White));
            }
        }
        c.Restore();
    }
    static void MercuryVortex(SKCanvas c, float cx, float T, float L, float fill, SKColor col, int k)
    {
        OrbitExtras.FloorRing(c, cx, 272, 50, k == 1, T);
        var g = new SKRect(cx - 42, 112, cx + 42, 266);
        using var p = new SKPath(); p.AddRoundRect(g, 8, 8);
        float lvl = g.Bottom - 20 - (g.Height - 46) * (.35f + .6f * fill), depth = 10 + 40 * L;
        c.Save(); c.ClipPath(p, antialias: true);
        float sh = (T * 40) % 84;
        c.DrawRect(g.Left, lvl, g.Width, g.Bottom - lvl, FS(SKShader.CreateLinearGradient(new SKPoint(g.Left - sh, 0), new SKPoint(g.Left - sh + 84, 0), ChromeCols, null, SKShaderTileMode.Mirror)));
        // the funnel: a dark cone cut into the surface, chrome spiral lines turning into it
        using (var fun = new SKPath()) { fun.MoveTo(g.Left, lvl); fun.CubicTo(cx - 20, lvl, cx - 6, lvl + depth * .4f, cx, lvl + depth); fun.CubicTo(cx + 6, lvl + depth * .4f, cx + 20, lvl, g.Right, lvl); fun.LineTo(g.Right, lvl - 12); fun.LineTo(g.Left, lvl - 12); fun.Close(); c.DrawPath(fun, F(new SKColor(0x0C, 0x0D, 0x11))); }
        for (int s = 0; s < 5; s++)
        {
            float a0 = T * (2 + 6 * L) + s * 1.256f; using var sp = new SKPath();
            for (int q = 0; q <= 20; q++) { float u = q / 20f, rr = (1 - u) * 40, a = a0 + u * 5; float x = cx + MathF.Cos(a) * rr, y = lvl + MathF.Sin(a) * rr * .18f + depth * u * u; if (q == 0) sp.MoveTo(x, y); else sp.LineTo(x, y); }
            c.DrawPath(sp, S(A(Mix(col, White, .7f), .55f), 1.2f));
        }
        c.DrawOval(new SKRect(g.Left, lvl - 5, g.Right, lvl + 5), S(A(White, .6f), 1));
        c.Restore();
        Glass(c, p);
        c.DrawRoundRect(new SKRect(g.Left - 4, g.Top - 8, g.Right + 4, g.Top + 2), 3, 3, FS(Chrome(g.Left - 4, g.Right + 4)));
        c.DrawRoundRect(new SKRect(g.Left - 4, g.Bottom - 4, g.Right + 4, g.Bottom + 6), 3, 3, FS(Chrome(g.Left - 4, g.Right + 4)));
    }
    static void ChromeRibbon(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        var g = new SKRect(cx - 58, 104, cx + 58, 258);
        c.DrawRoundRect(new SKRect(g.Left - 6, g.Bottom, g.Right + 6, g.Bottom + 12), 4, 4, FS(Chrome(g.Left - 6, g.Right + 6)));
        c.DrawRect(g.Left - 6, g.Bottom + 10, g.Width + 12, 3, F(A(col, .7f)));
        using var p = new SKPath(); p.AddRoundRect(g, 12, 12);
        c.Save(); c.ClipPath(p, antialias: true);
        c.DrawRect(g, FS(V(g.Top, g.Bottom, A(col, .05f), A(col, .16f))));
        float amp = 10 + 26 * L, mid = (g.Top + g.Bottom) / 2;
        for (int band = 0; band < 2; band++)
        {
            int n = 40; float off = band * 2.1f;
            for (int i = 0; i < n; i++)
            {
                float u0 = i / (float)n, u1 = (i + 1f) / n, x0 = g.Left + 4 + (g.Width - 8) * u0, x1 = g.Left + 4 + (g.Width - 8) * u1;
                float y0 = mid + amp * MathF.Sin(u0 * 6 - T * 1.6f + off) + band * 22 - 11, y1 = mid + amp * MathF.Sin(u1 * 6 - T * 1.6f + off) + band * 22 - 11;
                float tw0 = 11 * MathF.Cos(u0 * 4 + T * 1.1f + off), tw1 = 11 * MathF.Cos(u1 * 4 + T * 1.1f + off);
                using var q = new SKPath(); q.MoveTo(x0, y0 - tw0); q.LineTo(x1, y1 - tw1); q.LineTo(x1, y1 + tw1); q.LineTo(x0, y0 + tw0); q.Close();
                float shade = .5f + .5f * MathF.Sin(u0 * 9 - T * 2 + off + tw0 * .1f);
                var cc = Mix(Mix(new SKColor(0x22, 0x25, 0x2C), new SKColor(0xF0, 0xF3, 0xF8), shade), col, .15f + .1f * band);
                c.DrawPath(q, F(cc)); c.DrawPath(q, S(cc, .8f));
            }
        }
        c.Restore();
        Glass(c, p, .8f);
    }
    static void WaterBell(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        OrbitExtras.FloorPlate(c, cx, 270, 66, T);
        float top = 132, rad = 44 + 16 * L, foot = 266;
        c.DrawRect(cx - 4, top, 8, foot - top, FS(Chrome(cx - 4, cx + 4)));
        using var bell = new SKPath(); bell.MoveTo(cx, top - 2); bell.CubicTo(cx + rad * .9f, top - 6, cx + rad, foot - 60, cx + rad * .95f, foot - 4); bell.LineTo(cx - rad * .95f, foot - 4); bell.CubicTo(cx - rad, foot - 60, cx - rad * .9f, top - 6, cx, top - 2); bell.Close();
        c.DrawPath(bell, FS(V(top, foot, A(Mix(col, White, .6f), .32f), A(col, .22f), A(col, .4f))));
        c.Save(); c.ClipPath(bell, antialias: true);
        for (int i = 0; i < 26; i++)
        {
            float a = (i / 26f - .5f) * 2, ph = (T * (.8f + .4f * H(i)) + H(i * 3)) % 1;
            float x0 = cx + a * 6, x1 = cx + a * rad * .95f, y = top + (foot - top) * ph;
            float xa = x0 + (x1 - x0) * MathF.Sqrt(ph);
            c.DrawCircle(xa, y, 1.4f, F(A(White, .65f * (1 - ph * .5f))));
        }
        c.Restore();
        c.DrawPath(bell, S(A(White, .6f), 1.2f));
        c.DrawOval(new SKRect(cx - 9, top - 7, cx + 9, top + 2), FS(Chrome(cx - 9, cx + 9)));
        for (int d = 0; d < 10; d++) { float ph = (T * 1.3f + H(d)) % 1, side = d % 2 == 0 ? 1 : -1, x = cx + side * (rad * .95f + 14 * ph), y = foot - 6 - 10 * MathF.Sin(ph * MathF.PI); c.DrawCircle(x, y, 1.5f, F(A(Mix(col, White, .7f), 1 - ph))); }
    }
    static void ChromeTap(SKCanvas c, float cx, float T, float L, float fill, SKColor col, int k)
    {
        OrbitExtras.FloorRing(c, cx - 6, 272, 42, k == 1, T);
        var g = new SKRect(cx - 40, 170, cx + 28, 270);
        using var glass = new SKPath(); glass.MoveTo(g.Left, g.Top); glass.LineTo(g.Right, g.Top); glass.LineTo(g.Right - 4, g.Bottom); glass.LineTo(g.Left + 4, g.Bottom); glass.Close();
        float lvl = g.Bottom - 8 - (g.Height - 22) * (.25f + .7f * fill);
        Liquid(c, glass, lvl, col, T, k * 7, .6f + L);
        // the tap: a chrome column on the right, a curved spout over the glass
        c.DrawRoundRect(new SKRect(cx + 38, 120, cx + 52, 272), 4, 4, FS(Chrome(cx + 38, cx + 52)));
        using (var spout = new SKPath()) { spout.MoveTo(cx + 45, 128); spout.CubicTo(cx + 45, 96, cx - 8, 96, cx - 8, 128); c.DrawPath(spout, K(new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 10, StrokeCap = SKStrokeCap.Round, Shader = V(96, 130, new SKColor(0xF0, 0xF3, 0xF8), new SKColor(0x50, 0x55, 0x60), new SKColor(0xC0, 0xC6, 0xD0)) })); }
        c.DrawRoundRect(new SKRect(cx + 34, 112, cx + 56, 120), 2, 2, FS(Chrome(cx + 34, cx + 56)));
        // the stream: width with the load, a steady fall of light down it
        float sw = 1.5f + 4.5f * L;
        c.DrawRect(cx - 8 - sw / 2, 132, sw, lvl - 132, FS(Hz(cx - 8 - sw / 2, cx - 8 + sw / 2, A(col, .55f), A(Mix(col, White, .7f), .9f), A(col, .55f))));
        for (int i = 0; i < 4; i++) { float ph = (T * 2.2f + i / 4f) % 1; c.DrawCircle(cx - 8, 132 + (lvl - 132) * ph, sw * .45f, F(A(White, .8f))); }
        for (int q = 0; q < 2; q++) { float ph = (T * 1.4f + q * .5f) % 1; c.DrawOval(new SKRect(cx - 8 - 6 - 18 * ph, lvl - 2 - ph * 2, cx - 8 + 6 + 18 * ph, lvl + 2 + ph * 2), S(A(White, .5f * (1 - ph)), 1)); }
        Glass(c, glass);
    }
    static void Torus(SKCanvas c, float cx, float T, float L, float fill, SKColor col, int k)
    {
        OrbitExtras.FloorPlate(c, cx, 272, 46, T);
        float cy = 178, ro = 66, ri = 36;
        c.DrawRoundRect(new SKRect(cx - 7, cy + ro - 6, cx + 7, 268), 3, 3, FS(Chrome(cx - 7, cx + 7)));
        using var ring = new SKPath(); ring.FillType = SKPathFillType.EvenOdd; ring.AddCircle(cx, cy, ro); ring.AddCircle(cx, cy, ri);
        float lvl = cy + ro - (2 * ro) * (.2f + .55f * fill);
        c.Save(); c.ClipPath(ring, antialias: true);
        c.DrawRect(cx - ro, lvl, 2 * ro, cy + ro - lvl, FS(Rad(cx, cy, ro, Mix(col, Black, .35f), col, Mix(col, White, .25f))));
        c.DrawRect(cx - ro, lvl - 1.5f, 2 * ro, 3, Soft(A(Mix(col, White, .6f), .8f), 1.5f));
        // light travelling round inside the liquid, faster with the load
        for (int i = 0; i < 9; i++)
        {
            float a = T * (.6f + 2.4f * L) + i * .7f, rr = (ro + ri) / 2 + 9 * MathF.Sin(i * 2.1f);
            var pt = new SKPoint(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a) * rr); if (pt.Y < lvl + 2) continue;
            c.DrawCircle(pt, 2.4f, Glow(A(White, .7f), 2));
        }
        c.Restore();
        c.DrawPath(ring, F(A(White, .04f)));
        c.DrawCircle(cx, cy, ro, S(A(White, .55f), 1.3f)); c.DrawCircle(cx, cy, ri, S(A(White, .45f), 1.1f));
        c.DrawArc(new SKRect(cx - ro + 6, cy - ro + 6, cx + ro - 6, cy + ro - 6), 200, 70, false, S(A(White, .55f), 3));
        c.DrawArc(new SKRect(cx - ri - 6, cy - ri - 6, cx + ri + 6, cy + ri + 6), 20, 60, false, S(A(White, .3f), 2));
    }
    static void WaveMachine(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        OrbitExtras.FloorRing(c, cx, 270, 52, k == 1, T);
        c.DrawRoundRect(new SKRect(cx - 6, 214, cx + 6, 268), 3, 3, FS(Chrome(cx - 6, cx + 6)));
        float tilt = (3 + 8 * L) * MathF.Sin(T * 1.3f + k);
        c.Save(); c.RotateDegrees(tilt, cx, 214);
        var g = new SKRect(cx - 64, 150, cx + 64, 208);
        using var p = new SKPath(); p.AddRoundRect(g, 6, 6);
        c.Save(); c.ClipPath(p, antialias: true);
        c.DrawRect(g, FS(V(g.Top, g.Bottom, A(Mix(col, White, .7f), .12f), A(Mix(col, White, .5f), .22f))));
        using (var w = new SKPath())
        {
            float mid = (g.Top + g.Bottom) / 2 + 4;
            w.MoveTo(g.Left - 2, g.Bottom + 2);
            for (float x = g.Left - 2; x <= g.Right + 2; x += 3) w.LineTo(x, mid - tilt * (x - cx) * .02f + (4 + 9 * L) * MathF.Sin((x - g.Left) * .07f - T * 2.4f));
            w.LineTo(g.Right + 2, g.Bottom + 2); w.Close();
            c.DrawPath(w, FS(V(g.Top, g.Bottom, Mix(col, White, .2f), Mix(col, Black, .35f))));
            c.DrawPath(w, S(A(White, .7f), 1.4f));
        }
        c.Restore();
        Glass(c, p);
        c.DrawRoundRect(new SKRect(g.Left - 3, g.Top - 3, g.Left + 5, g.Bottom + 3), 2, 2, FS(Chrome(g.Left - 3, g.Left + 5)));
        c.DrawRoundRect(new SKRect(g.Right - 5, g.Top - 3, g.Right + 3, g.Bottom + 3), 2, 2, FS(Chrome(g.Right - 5, g.Right + 3)));
        c.Restore();
    }
    static void BellJar(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        c.DrawOval(new SKRect(cx - 58, 256, cx + 58, 276), FS(V(256, 276, new SKColor(0x6A, 0x40, 0x22), new SKColor(0x2A, 0x16, 0x0A))));
        c.DrawOval(new SKRect(cx - 58, 252, cx + 58, 268), FS(Gold(cx - 58, cx + 58)));
        using var jar = new SKPath(); jar.MoveTo(cx - 46, 262); jar.LineTo(cx - 46, 150); jar.CubicTo(cx - 46, 108, cx + 46, 108, cx + 46, 150); jar.LineTo(cx + 46, 262); jar.Close();
        // the floating drop: a living blob of liquid metal
        float by = 190 + 8 * MathF.Sin(T * 1.4f + k), br = 27 + 7 * L;
        c.DrawOval(new SKRect(cx - br, 255, cx + br, 262), Soft(A(Black, .6f), 3));
        c.DrawOval(new SKRect(cx - br * .8f, 254, cx + br * .8f, 260), Glow(A(col, .45f), 4));
        using (var blob = new SKPath())
        {
            for (int i = 0; i <= 36; i++) { float a = i / 36f * MathF.Tau, rr = br * (1 + (.06f + .08f * L) * MathF.Sin(a * 3 + T * 2.2f) + .05f * MathF.Sin(a * 5 - T * 3)); float x = cx + MathF.Cos(a) * rr, y = by + MathF.Sin(a) * rr * .92f; if (i == 0) blob.MoveTo(x, y); else blob.LineTo(x, y); }
            blob.Close();
            c.DrawPath(blob, FS(SKShader.CreateLinearGradient(new SKPoint(cx - br, by - br), new SKPoint(cx + br, by + br), new[] { new SKColor(0xF4, 0xF6, 0xFA), new SKColor(0x50, 0x55, 0x60), new SKColor(0x14, 0x16, 0x1A), Mix(col, White, .3f) }, new[] { 0, .4f, .7f, 1 }, SKShaderTileMode.Clamp)));
            c.DrawCircle(cx - br * .35f, by - br * .4f, br * .22f, Soft(A(White, .9f), 2));
        }
        c.DrawCircle(cx, by, br + 10, FS(Rad(cx, by, br + 10, A(col, .25f), A(col, 0))));
        Glass(c, jar, 1.1f);
        c.DrawCircle(cx, 112, 7, FS(Gold(cx - 7, cx + 7)));
    }
    static void InfinityCube(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        OrbitExtras.FloorPlate(c, cx, 270, 68, T);
        var f = new SKRect(cx - 44, 166, cx + 36, 254); float dx = 16, dy = -12;
        for (int q = 0; q < 3; q++) { float ph = (T * .6f + q / 3f) % 1; c.DrawOval(new SKRect(cx - 50 - 16 * ph, 262 - 3 * ph, cx + 46 + 16 * ph, 272 + 3 * ph), S(A(Mix(col, White, .5f), .55f * (1 - ph)), 1.1f)); }
        using var front = new SKPath(); front.AddRect(f);
        using var side = new SKPath(); side.MoveTo(f.Right, f.Top); side.LineTo(f.Right + dx, f.Top + dy); side.LineTo(f.Right + dx, f.Bottom + dy); side.LineTo(f.Right, f.Bottom); side.Close();
        using var top = new SKPath(); top.MoveTo(f.Left, f.Top); top.LineTo(f.Left + dx, f.Top + dy); top.LineTo(f.Right + dx, f.Top + dy); top.LineTo(f.Right, f.Top); top.Close();
        c.DrawPath(front, FS(V(f.Top, f.Bottom, A(Mix(col, White, .15f), .55f), A(Mix(col, Black, .35f), .8f))));
        c.DrawRect(f.Left + 6, f.Top, 6, f.Height, F(A(White, .25f)));
        c.DrawPath(side, FS(V(f.Top, f.Bottom, A(Mix(col, Black, .3f), .5f), A(Mix(col, Black, .6f), .75f))));
        c.DrawPath(top, FS(Hz(f.Left, f.Right + dx, A(Mix(col, White, .5f), .9f), A(Mix(col, White, .2f), .8f))));
        // the overflow: sheets running down the faces, more with the load
        int n = 4 + (int)(10 * L);
        for (int i = 0; i < n; i++)
        {
            float x = f.Left + 4 + (f.Width - 8) * H(i * 7 + k), ph = (T * (.7f + .4f * H(i)) + H(i * 3)) % 1, y = f.Top + (f.Height + 20) * ph;
            c.DrawLine(x, Math.Max(f.Top, y - 18), x, Math.Min(f.Bottom + 8, y), S(A(White, .55f), 1.2f));
        }
        c.DrawRect(f.Left, f.Top - 1, f.Width, 3, Glow(A(White, .6f), 1.5f));
        c.DrawPath(front, S(A(White, .55f), 1.2f)); c.DrawPath(side, S(A(White, .35f), 1)); c.DrawPath(top, S(A(White, .6f), 1));
    }
    static void Immersion(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        OrbitExtras.FloorRing(c, cx, 272, 60, k == 1, T);
        var g = new SKRect(cx - 60, 112, cx + 60, 266); using var p = new SKPath(); p.AddRoundRect(g, 8, 8);
        c.Save(); c.ClipPath(p, antialias: true);
        c.DrawRect(g.Left, 128, g.Width, g.Bottom - 128, FS(V(128, g.Bottom, A(new SKColor(120, 220, 255), .22f), A(new SKColor(40, 120, 200), .35f))));
        // the chip on a riser: green substrate, a silicon die with an iridescent sheen, lit by its heat
        var sub = new SKRect(cx - 34, 206, cx + 34, 222);
        c.DrawRect(cx - 4, 222, 8, g.Bottom - 222, FS(Chrome(cx - 4, cx + 4)));
        c.DrawRoundRect(sub, 2, 2, FS(V(sub.Top, sub.Bottom, new SKColor(0x1E, 0x6A, 0x3A), new SKColor(0x0A, 0x30, 0x18))));
        for (int pin = 0; pin < 12; pin++) c.DrawRect(sub.Left + 3 + pin * 5.5f, sub.Bottom - 2, 2, 2, F(new SKColor(0xE8, 0xC0, 0x60)));
        var die = new SKRect(cx - 20, 192, cx + 20, 208);
        c.DrawRect(die, FS(SKShader.CreateLinearGradient(new SKPoint(die.Left + (T * 20) % 40 - 20, die.Top), new SKPoint(die.Right + (T * 20) % 40 - 20, die.Bottom), new[] { new SKColor(0x40, 0x60, 0xFF), new SKColor(0xC0, 0x60, 0xFF), new SKColor(0x40, 0xFF, 0xC0), new SKColor(0xFF, 0xC0, 0x40) }, null, SKShaderTileMode.Mirror)));
        c.DrawRect(die, S(A(White, .5f), .8f));
        c.DrawRect(die.Left - 4, die.Top - 6, die.Width + 8, 10, Glow(A(col, .25f + .4f * L), 6));
        // boiling: bubbles leave the die and rise, many more with the load
        int n = 10 + (int)(40 * L);
        for (int i = 0; i < n; i++)
        {
            float ph = (T * (.5f + .6f * H(i)) + H(i * 9 + k)) % 1, x = die.Left + die.Width * H(i * 5) + 6 * MathF.Sin(T * 4 + i) * ph, y = die.Top - (die.Top - 132) * ph;
            c.DrawCircle(x, y, 1 + 2.2f * H(i + 3) * (.5f + ph), S(A(White, .7f), .9f));
        }
        c.DrawRect(g.Left, 126, g.Width, 4, Soft(A(White, .5f), 2));
        c.Restore();
        Glass(c, p);
        c.DrawRoundRect(new SKRect(g.Left - 3, g.Top - 6, g.Right + 3, g.Top + 2), 3, 3, FS(Chrome(g.Left - 3, g.Right + 3)));
    }
    static void Dewar(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        c.DrawRoundRect(new SKRect(cx - 44, 256, cx + 44, 270), 4, 4, FS(Chrome(cx - 44, cx + 44)));
        var b = new SKRect(cx - 38, 128, cx + 38, 258);
        using var body = new SKPath(); body.AddRoundRect(b, 14, 14);
        // silvered double wall: a mirror with soft vertical bands, a frosted rim
        c.DrawPath(body, FS(Hz(b.Left, b.Right, new SKColor(0x2A, 0x2E, 0x36), new SKColor(0xDC, 0xE2, 0xEA), new SKColor(0x6A, 0x70, 0x7C), new SKColor(0x1A, 0x1C, 0x22), new SKColor(0xA8, 0xB0, 0xBC), new SKColor(0x30, 0x34, 0x3C))));
        c.DrawPath(body, FS(V(b.Top, b.Bottom, A(col, 0), A(col, .18f))));
        c.DrawOval(new SKRect(b.Left + 2, b.Top - 6, b.Right - 2, b.Top + 8), F(new SKColor(0x0A, 0x0C, 0x10)));
        c.DrawOval(new SKRect(b.Left + 2, b.Top - 6, b.Right - 2, b.Top + 8), S(new SKColor(0xE8, 0xF4, 0xFF), 2.5f));
        for (int fr = 0; fr < 16; fr++) c.DrawCircle(b.Left + 4 + (b.Width - 8) * H(fr * 3 + k), b.Top + 4 + 10 * H(fr), 1.4f, F(A(White, .85f)));
        // the fog: pours over the rim and rolls down the flask, more with the load
        int n = 6 + (int)(14 * L);
        for (int i = 0; i < n; i++)
        {
            float ph = (T * (.18f + .12f * H(i)) + H(i * 5 + k)) % 1, side = H(i * 11) < .5f ? -1 : 1;
            float x = cx + side * (30 + 18 * ph) + 6 * MathF.Sin(T + i), y = b.Top - 4 + 150 * ph * ph, r = 8 + 16 * ph;
            c.DrawCircle(x, Math.Min(y, 262), r, Soft(A(new SKColor(0xE8, 0xF2, 0xFF), .32f * (1 - ph * .7f)), 6 + 4 * ph));
        }
        for (int i = 0; i < 5; i++) { float ph = (T * .3f + i / 5f) % 1; c.DrawCircle(cx - 18 + i * 9, b.Top - 6 - 26 * ph, 8 + 6 * ph, Soft(A(White, .3f * (1 - ph)), 6)); }
    }
    static void MoltenGold(SKCanvas c, float cx, float T, float L, float fill, float tc, int k)
    {
        var gold = new SKColor(0xFF, 0xC0, 0x40); var hot = Mix(gold, new SKColor(0xFF, 0x60, 0x20), C01((tc - 55) / 40));
        // the mould: a cast-iron ingot mould, filling with the heat
        var m = new SKRect(cx - 48, 232, cx + 48, 262);
        c.DrawOval(new SKRect(cx - 60, 258, cx + 60, 272), Soft(A(Black, .7f), 5));
        using (var mould = new SKPath()) { mould.MoveTo(m.Left, m.Top); mould.LineTo(m.Right, m.Top); mould.LineTo(m.Right - 8, m.Bottom); mould.LineTo(m.Left + 8, m.Bottom); mould.Close(); c.DrawPath(mould, FS(V(m.Top, m.Bottom, new SKColor(0x4A, 0x4C, 0x52), new SKColor(0x16, 0x17, 0x1A)))); }
        var cav = new SKRect(m.Left + 8, m.Top + 3, m.Right - 8, m.Top + 3 + 18 * (.3f + .7f * fill));
        c.DrawRect(new SKRect(m.Left + 8, m.Top + 3, m.Right - 8, m.Top + 21), F(new SKColor(0x08, 0x08, 0x0A)));
        c.DrawRect(cav.Left, m.Top + 21 - cav.Height, cav.Width, cav.Height, FS(V(m.Top, m.Top + 21, Mix(hot, White, .5f), hot, Mix(hot, Black, .3f))));
        c.DrawRect(cav.Left - 6, m.Top - 4, cav.Width + 12, 12, Glow(A(hot, .45f), 8));
        // the crucible tilting over the mould and the stream of gold
        float tilt = -28 - 10 * L;
        c.Save(); c.RotateDegrees(tilt, cx + 12, 150);
        using (var cr = new SKPath()) { cr.MoveTo(cx - 20, 108); cr.LineTo(cx + 44, 108); cr.CubicTo(cx + 42, 150, cx + 36, 182, cx + 12, 184); cr.CubicTo(cx - 12, 182, cx - 18, 150, cx - 20, 108); cr.Close(); c.DrawPath(cr, FS(Hz(cx - 20, cx + 44, new SKColor(0x3A, 0x2A, 0x22), new SKColor(0x9A, 0x6A, 0x4A), new SKColor(0x5A, 0x3A, 0x28), new SKColor(0x22, 0x16, 0x10)))); c.DrawPath(cr, FS(V(150, 184, A(hot, 0), A(hot, .35f)))); c.DrawPath(cr, S(A(White, .25f), 1)); }
        c.DrawOval(new SKRect(cx - 22, 102, cx + 46, 116), FS(V(102, 116, new SKColor(0x6A, 0x4A, 0x34), new SKColor(0x2A, 0x1A, 0x10))));
        c.DrawOval(new SKRect(cx - 16, 104, cx + 40, 114), F(hot)); c.DrawOval(new SKRect(cx - 16, 104, cx + 40, 114), Glow(A(Mix(hot, White, .4f), .8f), 6));
        c.Restore();
        float sx = cx - 16, sw = 3 + 5 * L;
        c.DrawRect(sx - sw / 2, 128, sw, m.Top - 126, FS(Hz(sx - sw / 2, sx + sw / 2, hot, Mix(hot, White, .7f), hot)));
        c.DrawRect(sx - sw - 3, 128, sw * 2 + 6, m.Top - 126, Glow(A(hot, .4f), 6));
        for (int s = 0; s < 10; s++) { float ph = (T * 1.6f + H(s)) % 1, a = -MathF.PI / 2 + (H(s * 7) - .5f) * 2.2f; float x = sx + MathF.Cos(a) * 40 * ph, y = m.Top - 4 + MathF.Sin(a) * 34 * ph + 40 * ph * ph; c.DrawCircle(x, y, 1.3f, F(A(new SKColor(255, 230, 160), 1 - ph))); }
    }
    static void MercuryDrop(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        OrbitExtras.FloorPlate(c, cx, 262, 70, T);
        float period = 1.1f - .35f * L, ph = (T / period + k * .37f) % 1, h = (60 + 70 * L) * 4 * ph * (1 - ph);
        float floorY = 256, r = 21, squash = ph < .08f || ph > .92f ? .7f : 1;
        float y = floorY - r * squash - h;
        // rings from the last landing
        float since = ph * period; for (int q = 0; q < 3; q++) { float u = C01((since - q * .12f) / .9f); if (u <= 0 || u >= 1) continue; c.DrawOval(new SKRect(cx - 10 - 55 * u, floorY + 2 - 4 * u, cx + 10 + 55 * u, floorY + 6 + 4 * u), S(A(Mix(col, White, .6f), .55f * (1 - u)), 1.4f)); }
        float shR = r * (1 - h / 260); c.DrawOval(new SKRect(cx - shR, floorY + 1, cx + shR, floorY + 7), Soft(A(Black, .7f), 3));
        var o = new SKRect(cx - r / squash, y - r * squash, cx + r / squash, y + r * squash);
        c.DrawOval(o, FS(SKShader.CreateLinearGradient(new SKPoint(o.Left, o.Top), new SKPoint(o.Right, o.Bottom), new[] { new SKColor(0xF8, 0xFA, 0xFC), new SKColor(0x60, 0x66, 0x70), new SKColor(0x14, 0x16, 0x1A), Mix(col, White, .4f) }, new[] { 0, .45f, .75f, 1 }, SKShaderTileMode.Clamp)));
        c.DrawCircle(o.MidX - r * .35f, o.MidY - r * .4f * squash, 3.5f, Soft(A(White, .95f), 1.5f));
        // its reflection in the plate
        c.Save(); c.ClipRect(new SKRect(cx - 80, floorY + 2, cx + 80, floorY + 12)); c.DrawOval(new SKRect(o.Left, floorY + 2 + (floorY - o.Bottom), o.Right, floorY + 2 + (floorY - o.Bottom) + o.Height), F(A(new SKColor(0xC8, 0xCE, 0xD8), .35f))); c.Restore();
    }
    static void Bearing(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        OrbitExtras.FloorPlate(c, cx, 272, 46, T);
        float cy = 178, ro = 64, rb = 50, ri = 36;
        c.DrawRoundRect(new SKRect(cx - 8, cy + ro - 4, cx + 8, 268), 3, 3, FS(Chrome(cx - 8, cx + 8)));
        // outer race
        c.DrawCircle(cx, cy, ro, FS(SKShader.CreateSweepGradient(new SKPoint(cx, cy), new[] { new SKColor(0xE8, 0xEC, 0xF2), new SKColor(0x40, 0x44, 0x4C), new SKColor(0xC0, 0xC6, 0xD0), new SKColor(0x22, 0x25, 0x2C), new SKColor(0xE8, 0xEC, 0xF2) }, null)));
        c.DrawCircle(cx, cy, ro - 7, F(new SKColor(0x0C, 0x0D, 0x10)));
        c.DrawCircle(cx, cy, rb, S(A(col, .35f), 14));
        // the balls: chrome, rolling round with the load
        float a0 = T * (.4f + 3.2f * L);
        for (int i = 0; i < 10; i++)
        {
            float a = a0 + i * MathF.Tau / 10; var p = new SKPoint(cx + MathF.Cos(a) * rb, cy + MathF.Sin(a) * rb);
            c.DrawCircle(p, 8, FS(Rad(p.X - 3, p.Y - 3, 10, new SKColor(0xFF, 0xFF, 0xFF), new SKColor(0x9A, 0xA0, 0xAA), new SKColor(0x20, 0x22, 0x28))));
            c.DrawCircle(p.X + 2, p.Y + 3, 3, F(A(col, .35f)));
        }
        // inner race and hub
        c.DrawCircle(cx, cy, ri, FS(SKShader.CreateSweepGradient(new SKPoint(cx, cy), new[] { new SKColor(0x30, 0x33, 0x3A), new SKColor(0xE0, 0xE4, 0xEA), new SKColor(0x30, 0x33, 0x3A), new SKColor(0xA0, 0xA6, 0xB0), new SKColor(0x30, 0x33, 0x3A) }, null, SKMatrix.CreateRotationDegrees(-a0 * 57.3f * .4f, cx, cy))));
        c.DrawCircle(cx, cy, 18, F(new SKColor(0x0A, 0x0B, 0x0E)));
        c.DrawCircle(cx, cy, 18, S(A(col, .8f), 2)); c.DrawCircle(cx, cy, 22, Glow(A(col, .25f + .4f * L), 6));
        c.DrawArc(new SKRect(cx - ro + 2, cy - ro + 2, cx + ro - 2, cy + ro - 2), 200, 60, false, S(A(White, .8f), 1.6f));
    }
    static void Pyramid(SKCanvas c, float cx, float T, float L, float fill, SKColor col, int k)
    {
        OrbitExtras.FloorPlate(c, cx, 272, 64, T);
        var apex = new SKPoint(cx, 108); float bl = cx - 56, br = cx + 40, bb = 266, back = cx + 58, backY = 252;
        using var front = new SKPath(); front.MoveTo(apex); front.LineTo(br, bb); front.LineTo(bl, bb); front.Close();
        using var side = new SKPath(); side.MoveTo(apex); side.LineTo(back, backY); side.LineTo(br, bb); side.Close();
        float lvl = bb - (bb - apex.Y - 20) * (.25f + .6f * fill);
        foreach (var (pp, dark) in new[] { (front, 0f), (side, .35f) })
        {
            c.Save(); c.ClipPath(pp, antialias: true);
            c.DrawRect(bl - 4, lvl, back - bl + 8, bb - lvl + 4, FS(V(lvl, bb, Mix(Mix(col, White, .2f), Black, dark), Mix(col, Black, .45f + dark * .3f))));
            c.DrawRect(bl - 4, lvl - 1.5f, back - bl + 8, 3, Soft(A(Mix(col, White, .6f), .9f), 1.5f));
            c.Restore();
        }
        Glass(c, front, 1.1f); c.DrawPath(side, F(A(White, .04f))); c.DrawPath(side, S(A(White, .4f), 1.1f));
        // the beam from the tip: brighter with the load
        float bw = 4 + 10 * L;
        using (var beam = new SKPath()) { beam.MoveTo(apex.X - 2, apex.Y); beam.LineTo(apex.X - bw, 62); beam.LineTo(apex.X + bw, 62); beam.LineTo(apex.X + 2, apex.Y); beam.Close(); c.DrawPath(beam, FS(V(62, apex.Y, A(col, 0), A(Mix(col, White, .4f), .35f + .4f * L)))); }
        c.DrawCircle(apex, 5 + 3 * L, Glow(A(Mix(col, White, .6f), .9f), 4));
    }
    static void Diamond(SKCanvas c, float cx, float T, float L, float fill, SKColor col, int k)
    {
        OrbitExtras.FloorRing(c, cx, 272, 34, k == 1, T);
        // the chrome tripod that holds it point-down
        c.DrawLine(cx, 248, cx - 24, 270, S(new SKColor(0xB0, 0xB6, 0xC0), 3)); c.DrawLine(cx, 248, cx + 24, 270, S(new SKColor(0x80, 0x86, 0x90), 3)); c.DrawLine(cx, 248, cx, 272, S(new SKColor(0xD0, 0xD6, 0xE0), 3));
        float top = 128, girdle = 160, tip = 250, w = 64, tw = 34;
        using var d = new SKPath(); d.MoveTo(cx - tw, top); d.LineTo(cx + tw, top); d.LineTo(cx + w, girdle); d.LineTo(cx, tip); d.LineTo(cx - w, girdle); d.Close();
        float lvl = tip - (tip - top - 8) * (.2f + .7f * fill);
        c.Save(); c.ClipPath(d, antialias: true);
        c.DrawRect(cx - w, lvl, 2 * w, tip - lvl, FS(V(lvl, tip, Mix(col, White, .25f), Mix(col, Black, .4f))));
        c.DrawRect(cx - w, lvl - 1.5f, 2 * w, 3, Soft(A(Mix(col, White, .6f), .9f), 1.5f));
        c.Restore();
        c.DrawPath(d, F(A(White, .06f)));
        var fac = S(A(White, .42f), .9f);
        c.DrawLine(cx - w, girdle, cx + w, girdle, fac);
        foreach (float f in new[] { -.66f, -.33f, 0, .33f, .66f }) { c.DrawLine(cx + f * w, girdle, cx, tip, fac); c.DrawLine(cx + f * tw, top, cx + f * w * 1.1f, girdle, fac); }
        c.DrawPath(d, S(A(White, .7f), 1.3f));
        // sparkles flashing on the facets
        for (int s = 0; s < 4; s++) { float ph = (T * .8f + s * .25f + k * .1f) % 1, a = MathF.Sin(ph * MathF.PI); var p = new SKPoint(cx + (H(s * 7 + (int)(T * .8f)) - .5f) * w * 1.4f, top + (girdle - top + 30) * H(s * 3 + (int)(T * .8f))); c.DrawLine(p.X - 7 * a, p.Y, p.X + 7 * a, p.Y, S(A(White, a), 1.2f)); c.DrawLine(p.X, p.Y - 7 * a, p.X, p.Y + 7 * a, S(A(White, a), 1.2f)); }
    }
    static void Spire(SKCanvas c, float cx, float T, float L, float fill, SKColor col, int k)
    {
        Obsidian(c, new SKRect(cx - 30, 252, cx + 24, 270), col, T);
        float top = 96, bot = 252;
        using var sp = new SKPath(); var left = new List<SKPoint>(); var right = new List<SKPoint>();
        for (int i = 0; i <= 24; i++) { float u = i / 24f, y = top + (bot - top) * u, w = 4 + 26 * MathF.Pow(u, .8f), sway = 6 * MathF.Sin(u * 7 + 1); left.Add(new(cx + sway - w, y)); right.Add(new(cx + sway + w, y)); }
        sp.MoveTo(left[0]); foreach (var p in left) sp.LineTo(p); for (int i = right.Count - 1; i >= 0; i--) sp.LineTo(right[i]); sp.Close();
        float lvl = bot - (bot - top - 20) * (.3f + .6f * fill);
        c.Save(); c.ClipPath(sp, antialias: true);
        c.DrawRect(cx - 40, lvl, 80, bot - lvl, FS(V(lvl, bot, Mix(col, White, .2f), Mix(col, Black, .4f))));
        c.DrawRect(cx - 40, lvl - 1.5f, 80, 3, Soft(A(Mix(col, White, .6f), .9f), 1.5f));
        // a glowing thread spiralling up through the glass, faster with the load
        using (var th = new SKPath()) { for (int i = 0; i <= 60; i++) { float u = i / 60f, y = bot - (bot - top) * u, w = (4 + 26 * MathF.Pow(1 - u, .8f)) * .7f, x = cx + 6 * MathF.Sin((1 - u) * 7 + 1) + w * MathF.Sin(u * 14 - T * (1.5f + 3 * L)); if (i == 0) th.MoveTo(x, y); else th.LineTo(x, y); } c.DrawPath(th, S(A(Mix(col, White, .5f), .8f), 1.6f)); c.DrawPath(th, K(new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5, Color = A(col, .4f), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) })); }
        c.Restore();
        Glass(c, sp, 1.1f);
    }
    static void Pump(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        OrbitExtras.FloorRing(c, cx, 272, 54, k == 1, T);
        // pump housing: black anodised body with a chrome ring and an RGB band
        var body = new SKRect(cx - 46, 214, cx + 46, 266);
        c.DrawRoundRect(body, 8, 8, FS(Hz(body.Left, body.Right, new SKColor(0x10, 0x11, 0x14), new SKColor(0x3A, 0x3C, 0x44), new SKColor(0x08, 0x08, 0x0A))));
        c.DrawRect(body.Left, 238, body.Width, 3, F(col)); c.DrawRect(body.Left - 4, 234, body.Width + 8, 10, Glow(A(col, .5f), 5));
        c.DrawRoundRect(new SKRect(body.Left - 3, 208, body.Right + 3, 218), 3, 3, FS(Chrome(body.Left - 3, body.Right + 3)));
        // fittings left and right
        foreach (int s in new[] { -1, 1 }) { c.DrawRoundRect(new SKRect(s < 0 ? body.Left - 18 : body.Right, 246, s < 0 ? body.Left : body.Right + 18, 258), 3, 3, FS(V(246, 258, new SKColor(0xE8, 0xEC, 0xF2), new SKColor(0x40, 0x44, 0x4C)))); }
        // the glass reservoir on top with coolant swirling, the impeller visible through the acrylic top
        var res = new SKRect(cx - 38, 112, cx + 38, 208); using var rp = new SKPath(); rp.AddRoundRect(res, 6, 6);
        Liquid(c, rp, 128, col, T, k * 5, .5f + L);
        c.Save(); c.ClipPath(rp, antialias: true);
        float a0 = T * (2 + 14 * L);
        for (int b = 0; b < 6; b++) { float a = a0 + b * MathF.Tau / 6; c.DrawLine(cx, 190, cx + MathF.Cos(a) * 26, 190 + MathF.Sin(a) * 7, S(A(White, .6f), 3)); }
        c.DrawOval(new SKRect(cx - 8, 187, cx + 8, 193), FS(Chrome(cx - 8, cx + 8)));
        c.Restore();
        Glass(c, rp);
        c.DrawRoundRect(new SKRect(res.Left - 3, res.Top - 6, res.Right + 3, res.Top + 2), 3, 3, FS(Chrome(res.Left - 3, res.Right + 3)));
    }
    static void CrystalBall(SKCanvas c, float cx, float T, float L, SKColor col, int k)
    {
        OrbitExtras.FloorPlate(c, cx, 272, 50, T);
        // the golden stand: a turned foot and three claws
        using (var ft = new SKPath()) { ft.MoveTo(cx - 34, 266); ft.LineTo(cx + 34, 266); ft.LineTo(cx + 20, 250); ft.QuadTo(cx, 240, cx - 20, 250); ft.Close(); c.DrawPath(ft, FS(Gold(cx - 34, cx + 34))); }
        float cy = 176, r = 54;
        c.DrawCircle(cx, cy, r, FS(Rad(cx - 14, cy - 18, r * 1.3f, A(Mix(col, White, .4f), .22f), A(col, .12f), new SKColor(0x06, 0x07, 0x0A, 230))));
        c.Save(); using (var cl = new SKPath()) { cl.AddCircle(cx, cy, r - 1); c.ClipPath(cl, antialias: true); }
        for (int i = 0; i < 7; i++)
        {
            float a = T * (.35f + .9f * L) * (i % 2 == 0 ? 1 : -1) + i * .9f, rr = 12 + 26 * H(i * 3 + k);
            var p = new SKPoint(cx + MathF.Cos(a) * rr, cy + MathF.Sin(a * 1.3f) * rr * .7f);
            c.DrawCircle(p, 16 + 10 * H(i), K(new SKPaint { IsAntialias = true, Color = A(i % 3 == 0 ? Mix(col, White, .5f) : col, .45f), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 9) }));
        }
        c.Restore();
        c.DrawCircle(cx, cy, r, S(A(White, .45f), 1.2f));
        c.DrawArc(new SKRect(cx - r + 7, cy - r + 7, cx + r - 7, cy + r - 7), 200, 60, false, S(A(White, .7f), 3));
        c.DrawCircle(cx - 20, cy - 24, 6, Soft(A(White, .7f), 3));
        // the claws, over the ball
        foreach (float s in new[] { -1f, 0f, 1f })
        {
            using var cw = new SKPath(); float bx = cx + s * 22; cw.MoveTo(bx - 5, 250); cw.QuadTo(bx + s * 18 - 4, 236, bx + s * 30, cy + 30 - (s == 0 ? 8 : 0)); cw.LineTo(bx + s * 30 + 4, cy + 34 - (s == 0 ? 8 : 0)); cw.QuadTo(bx + s * 18 + 6, 240, bx + 5, 250); cw.Close();
            if (s == 0) { cw.Reset(); cw.MoveTo(cx - 5, 250); cw.LineTo(cx - 3, cy + r - 4); cw.LineTo(cx + 3, cy + r - 4); cw.LineTo(cx + 5, 250); cw.Close(); }
            c.DrawPath(cw, FS(Gold(cx - 40, cx + 40)));
        }
    }
}
