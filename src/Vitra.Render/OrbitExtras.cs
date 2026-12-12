using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>The comet of Chrome Spheres and the floating pad, added to round designs outside Luxury 3D. Positions are in
/// the sidebar's own 380-wide space (hero box 12…368 from y 60), measured on the designs themselves.</summary>
internal static class OrbitExtras
{
    // design id → (x of the CPU object, x of the GPU object or -1 for one object in the middle, y, ring width, ring height, pad y or -1)
    private static readonly Dictionary<string, (float X0, float X1, float Y, float Rx, float Ry, float Pad)> Table = new()
    {
        ["3d-plasma-globes"] = (106, 273, 207, 80, 24, -1),
        ["3d-crystal-orbs"] = (105, 273, 230, 84, 25, -1),
        ["3d-round-flask"] = (105, 273, 250, 66, 20, -1),
        ["lumen-glass-spheres"] = (110, 265, 120, 62, 18, -1),
        ["orig-liquid-orb"] = (115, 270, 170, 84, 24, -1),
        ["ringed-planets"] = (100, 280, 198, 0, 0, 272),
        // a glowing floor ring (Pad < 0: ring at y = -Pad, Rx = ring width) for the glass classics
        ["glass-cylinders"] = (100, 280, 0, 70, 0, -295),
        ["snow-globe"] = (101, 279, 168, 84, 24, -292),
        ["perfume-flacon"] = (101, 279, 0, 66, 0, -297),
        ["fiber-optic"] = (100, 279, 0, 42, 0, -226),
        ["bubble-column"] = (100, 279, 0, 46, 0, -298),
        ["orig-jacobs-ladder"] = (110, 270, 150, 66, 20, -262),
        ["aurora-u-tube"] = (190, -1, 0, 84, 0, -266),
        ["3d-edison-bulbs"] = (105, 273, 180, 72, 22, 0),
        ["3d-water-drop"] = (105, 273, 257, 72, 22, 0),
        ["3d-pump-display"] = (105, 273, 193, 84, 24, 0),
        ["geode"] = (99, 280, 197, 88, 24, 0),
        ["jellyfish"] = (100, 279, 163, 86, 24, 0),
        ["gas-bubbler"] = (101, 279, 0, 60, 0, -298),
        ["rainbow-layers"] = (102, 279, 0, 42, 0, -298),
        ["rotameter"] = (93, 270, 0, 36, 0, -291),
        ["spirit-level"] = (85, 262, 0, 38, 0, -299),
        ["vortex-tubes"] = (101, 279, 0, 48, 0, -293),
        ["jelly-tubes"] = (101, 279, 0, 48, 0, -293),
        ["glitter-tubes"] = (101, 279, 0, 48, 0, -293),
    };
    // the comet round the cylinder designs
    const bool CylComet = true;
    static readonly Dictionary<string, (float X0, float X1, float Y, float Rx, float Ry, float Pad)> CylTable = new()
    {
        ["glass-cylinders"] = (100, 280, 225, 84, 24, 0),
        ["vortex-tubes"] = (101, 279, 232, 60, 18, 0),
        ["jelly-tubes"] = (101, 279, 232, 60, 18, 0),
        ["glitter-tubes"] = (101, 279, 232, 60, 18, 0),
    };
    // a liquid-metal shelf under a whole row (x from, x to, y of the shelf)
    static readonly Dictionary<string, (float X0, float X1, float Y)> Shelves = new();
    // a liquid-metal ring at the foot of real 3D pieces (drawn over the picture): x CPU, x GPU, y, width
    static readonly Dictionary<string, (float X0, float X1, float Y, float Rx)> Rings = new()
    {
        ["3d-lava-lamps"] = (106, 274, 276, 34), ["3d-edison-bulbs"] = (105, 273, 299, 30), ["3d-u-tube"] = (115, 263, 298, 38),
        ["3d-coil-condenser"] = (115, 265, 291, 28), ["3d-drip-timer"] = (115, 265, 294, 32), ["3d-cooling-tower"] = (105, 273, 303, 60),
        ["3d-caged-cylinder"] = (117, 265, 292, 38), ["3d-stacked-cells"] = (115, 265, 290, 34), ["3d-float-gauge"] = (115, 264, 288, 36),
        ["3d-copper-still"] = (113, 263, 295, 60), ["3d-flower-vase"] = (105, 273, 309, 48),
    };
    public static bool Has(string id) => Table.ContainsKey(id) || (CylComet && CylTable.ContainsKey(id)) || Shelves.ContainsKey(id) || Rings.ContainsKey(id);

    public static void Draw(SKCanvas c, string id, SKRect b, Readout r, VitraSettings set, bool animate, float t, bool front)
    {
        if (CylComet && animate && set.FxOrbits && CylTable.TryGetValue(id, out var cy0))
        {
            float s0 = b.Width / 356f; c.Save(); c.Translate(b.Left, b.Top); c.Scale(s0); c.Translate(-12, -60);
            for (int i = 0; i < 2; i++) Lux.Comet(c, i == 0 ? cy0.X0 : cy0.X1, cy0.Y, cy0.Rx, cy0.Ry, i, Fx.TempColour(i == 0 ? r.Cpu?.Temp : r.Gpu?.Temp), front, t);
            c.Restore();
        }
        if (Shelves.TryGetValue(id, out var sh0) || Rings.TryGetValue(id, out _))
        {
            float s1 = b.Width / 356f;
            if (s1 >= .8f && s1 <= 1.25f)
            {
                c.Save(); c.Translate(b.Left, b.Top); c.Scale(s1); c.Translate(-12, -60);
                if (!front && Shelves.ContainsKey(id)) FloorShelf(c, sh0.X0, sh0.X1, sh0.Y, animate ? t : 0);
                if (front && Rings.TryGetValue(id, out var rg)) for (int i = 0; i < 2; i++) FloorRing(c, i == 0 ? rg.X0 : rg.X1, rg.Y, rg.Rx, i == 1, animate ? t : 0, 1, "liquid");
                c.Restore();
            }
        }
        if (!Table.TryGetValue(id, out var e) || (!animate && e.Pad >= 0)) return;
        // only in the sidebar size the positions were measured for
        float s = b.Width / 356f; if (s < .8f || s > 1.25f) return;
        c.Save(); c.Translate(b.Left, b.Top); c.Scale(s); c.Translate(-12, -60);
        var temps = new[] { r.Cpu?.Temp, r.Gpu?.Temp };
        int n = e.X1 < 0 ? 1 : 2;
        for (int i = 0; i < n; i++)
        {
            float x = i == 0 ? e.X0 : e.X1; var tc = Fx.TempColour(n == 1 ? (temps[0] ?? temps[1]) : temps[i]);
            if (front && e.Pad > 0) Lux.HoverPad(c, x, e.Pad, e.Y + 50, tc, t, set.FxSparks);
            if (e.Pad < 0) { if (!front) FloorPlate(c, x, -e.Pad, e.Ry > 0 ? (id == "orig-jacobs-ladder" ? 48 : 74) : e.Rx, t); if (e.Ry <= 0 || !animate) continue; }
            if (e.Rx > 0 && set.FxOrbits) Lux.Comet(c, x, e.Y, e.Rx, e.Ry, i, tc, front, t);
        }
        c.Restore();
    }

    /// <summary>The floor ring under the glass designs. Style (for the preview): "glow" orange / ice blue as on Glass
    /// Drum, "chrome", "liquid" (liquid metal, a bright highlight runs round it), "blue".</summary>
    internal static string? RingStyleOverride = Environment.GetEnvironmentVariable("VITRA_RINGSTYLE");
    internal static void FloorRing(SKCanvas c, float x, float y, float rx, bool gpu, float t = 0, float sc = 1, string style = "glow")
    {
        string RingStyle = RingStyleOverride ?? style;
        var r = new SKRect(x - rx, y - 6 * sc, x + rx, y + 6 * sc);
        if (RingStyle is "chrome" or "liquid")
        {
            var cols = new[] { new SKColor(0xF6, 0xF8, 0xFC), new SKColor(0x6A, 0x70, 0x7C), new SKColor(0x22, 0x25, 0x2C), new SKColor(0xC8, 0xCE, 0xD8), new SKColor(0x40, 0x44, 0x4C), new SKColor(0xF6, 0xF8, 0xFC) };
            float rot = RingStyle == "liquid" ? t * 70 : 0;
            using (var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6.5f * sc, Color = new SKColor(0, 0, 0, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2 * sc) }) c.DrawOval(new SKRect(r.Left, r.Top + 2 * sc, r.Right, r.Bottom + 2 * sc), sh);
            using (var m = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5f * sc, Shader = SKShader.CreateSweepGradient(new SKPoint(x, y), cols, null, SKMatrix.CreateRotationDegrees(rot, x, y)) }) c.DrawOval(r, m);
            using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f * sc, Color = new SKColor(255, 255, 255, 190) }) c.DrawArc(new SKRect(r.Left, r.Top - 1.4f * sc, r.Right, r.Bottom - 1.4f * sc), 200, 140, false, hl);
            if (RingStyle == "liquid")
            {
                // the liquid shine: a bright drop of light running round the ring
                float a = (t * 70 + 30) * MathF.PI / 180; var p = new SKPoint(x + MathF.Cos(a) * rx, y + MathF.Sin(a) * 6 * sc);
                using var gl = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 220), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f * sc) }; c.DrawCircle(p, 3.2f * sc, gl);
            }
            return;
        }
        var col = RingStyle == "blue" ? new SKColor(0x5A, 0xB8, 0xFF) : gpu ? new SKColor(0xA8, 0xD8, 0xFF) : new SKColor(0xFF, 0xB0, 0x5A);
        using (var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 5 * sc, Color = col.WithAlpha(120), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3 * sc) }) c.DrawOval(r, g);
        using (var l = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f * sc, Color = col }) c.DrawOval(r, l);
    }

    /// <summary>A liquid-metal floor plate under the glass: a polished disc, its reflections turning slowly, a bright
    /// rim and a drop of light running round the edge.</summary>
    internal static void FloorPlate(SKCanvas c, float x, float y, float rx, float t, float sc = 1)
    {
        float ry = 7 * sc, th = 4 * sc;
        var cols = new[] { new SKColor(0xF6, 0xF8, 0xFC), new SKColor(0x6A, 0x70, 0x7C), new SKColor(0x22, 0x25, 0x2C), new SKColor(0xC8, 0xCE, 0xD8), new SKColor(0x40, 0x44, 0x4C), new SKColor(0xF6, 0xF8, 0xFC) };
        using (var sh = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3 * sc) }) c.DrawOval(new SKRect(x - rx - 2, y - ry + th + 2, x + rx + 2, y + ry + th + 4), sh);
        // the edge of the plate (its thickness)
        using (var side = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(x - rx, 0), new SKPoint(x + rx, 0), new[] { new SKColor(0x30, 0x34, 0x3C), new SKColor(0xD8, 0xDE, 0xE8), new SKColor(0x50, 0x56, 0x60), new SKColor(0xB8, 0xC0, 0xCC), new SKColor(0x22, 0x26, 0x2E) }, null, SKShaderTileMode.Clamp) })
        { c.DrawRect(x - rx, y, rx * 2, th, side); c.DrawOval(new SKRect(x - rx, y - ry + th, x + rx, y + ry + th), side); }
        // the top: liquid metal, reflections turning slowly
        using (var top = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(x, y), cols, null, SKMatrix.CreateRotationDegrees(t * 40, x, y)) }) c.DrawOval(new SKRect(x - rx, y - ry, x + rx, y + ry), top);
        using (var soft = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), rx, new[] { new SKColor(0, 0, 0, 60), new SKColor(0, 0, 0, 0) }, null, SKShaderTileMode.Clamp, SKMatrix.CreateScale(1, ry / rx, x, y)) }) c.DrawOval(new SKRect(x - rx, y - ry, x + rx, y + ry), soft);
        using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.1f * sc, Color = new SKColor(255, 255, 255, 190) }) c.DrawArc(new SKRect(x - rx, y - ry, x + rx, y + ry), 190, 160, false, rim);
        float a = (t * 70 + 30) * MathF.PI / 180; var p = new SKPoint(x + MathF.Cos(a) * rx * .96f, y + MathF.Sin(a) * ry * .96f);
        using (var gl = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 220), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f * sc) }) c.DrawCircle(p, 3 * sc, gl);
    }

    /// <summary>A liquid-metal shelf under a row of glasses: a long polished slab, the shine sliding along it.</summary>
    internal static void FloorShelf(SKCanvas c, float x0, float x1, float y, float t)
    {
        float h = 7, th = 4; var top = new SKRect(x0, y - h / 2, x1, y + h / 2);
        using (var sh = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) }) c.DrawRoundRect(new SKRect(x0 - 2, y, x1 + 2, y + h / 2 + th + 3), 4, 4, sh);
        using (var side = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y), new SKPoint(0, y + h / 2 + th), new[] { new SKColor(0x9A, 0xA0, 0xAA), new SKColor(0x30, 0x34, 0x3C) }, null, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(x0, y, x1, y + h / 2 + th), 3.5f, 3.5f, side);
        float w = x1 - x0, off = (t * 40) % w;
        var cols = new[] { new SKColor(0x40, 0x44, 0x4C), new SKColor(0xF6, 0xF8, 0xFC), new SKColor(0x6A, 0x70, 0x7C), new SKColor(0x22, 0x25, 0x2C), new SKColor(0xC8, 0xCE, 0xD8), new SKColor(0x40, 0x44, 0x4C) };
        using (var tp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(x0 + off, 0), new SKPoint(x0 + off + w * .6f, 0), cols, null, SKShaderTileMode.Mirror) }) c.DrawRoundRect(top, 3.5f, 3.5f, tp);
        using (var rim = new SKPaint { IsAntialias = true, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 190) }) c.DrawLine(x0 + 4, y - h / 2 + .6f, x1 - 4, y - h / 2 + .6f, rim);
        float gx = x0 + 6 + (t * 55) % (w - 12);
        using (var gl = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 220), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f) }) c.DrawCircle(gx, y - h / 2 + 1, 2.8f, gl);
    }
}

/// <summary>The floor and orbit effects for the draft tools (film, previews), which live outside this assembly.</summary>
public static class DraftFx
{
    public static void FloorPlate(SKCanvas c, float x, float y, float rx, float t, float sc = 1) => OrbitExtras.FloorPlate(c, x, y, rx, t, sc);
    public static void FloorRing(SKCanvas c, float x, float y, float rx, bool gpu, float t = 0, float sc = 1, string style = "liquid") => OrbitExtras.FloorRing(c, x, y, rx, gpu, t, sc, style);
    public static void Comet(SKCanvas c, float x, float cy, float rx, float ry, int i, SKColor tc, bool front, float t) => Lux.Comet(c, x, cy, rx, ry, i, tc, front, t);
}
