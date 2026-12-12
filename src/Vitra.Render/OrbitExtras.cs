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
        ["snow-globe"] = (100, 278, 168, 84, 24, -1),
        ["3d-plasma-globes"] = (106, 273, 207, 80, 24, -1),
        ["3d-crystal-orbs"] = (105, 273, 230, 84, 25, -1),
        ["3d-round-flask"] = (105, 273, 250, 66, 20, -1),
        ["lumen-glass-spheres"] = (110, 265, 120, 62, 18, -1),
        ["orig-liquid-orb"] = (115, 270, 170, 84, 24, -1),
        ["ringed-planets"] = (100, 280, 198, 0, 0, 272),
        // a glowing floor ring (Pad < 0: ring at y = -Pad, Rx = ring width) for the glass classics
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
    public static bool Has(string id) => Table.ContainsKey(id) || (CylComet && CylTable.ContainsKey(id));

    public static void Draw(SKCanvas c, string id, SKRect b, Readout r, VitraSettings set, bool animate, float t, bool front)
    {
        if (CylComet && animate && set.FxOrbits && CylTable.TryGetValue(id, out var cy0))
        {
            float s0 = b.Width / 356f; c.Save(); c.Translate(b.Left, b.Top); c.Scale(s0); c.Translate(-12, -60);
            for (int i = 0; i < 2; i++) Lux.Comet(c, i == 0 ? cy0.X0 : cy0.X1, cy0.Y, cy0.Rx, cy0.Ry, i, Fx.TempColour(i == 0 ? r.Cpu?.Temp : r.Gpu?.Temp), front, t);
            c.Restore();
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
            if (e.Pad < 0) { if (front) FloorRing(c, x, -e.Pad, e.Rx, i == 1, t); continue; }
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
}
