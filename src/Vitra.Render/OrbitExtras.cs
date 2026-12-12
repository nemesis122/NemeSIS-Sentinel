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
    };
    public static bool Has(string id) => Table.ContainsKey(id);

    public static void Draw(SKCanvas c, string id, SKRect b, Readout r, VitraSettings set, bool animate, float t, bool front)
    {
        if (!animate || !Table.TryGetValue(id, out var e)) return;
        // only in the sidebar size the positions were measured for
        float s = b.Width / 356f; if (s < .8f || s > 1.25f) return;
        c.Save(); c.Translate(b.Left, b.Top); c.Scale(s); c.Translate(-12, -60);
        var temps = new[] { r.Cpu?.Temp, r.Gpu?.Temp };
        int n = e.X1 < 0 ? 1 : 2;
        for (int i = 0; i < n; i++)
        {
            float x = i == 0 ? e.X0 : e.X1; var tc = Fx.TempColour(n == 1 ? (temps[0] ?? temps[1]) : temps[i]);
            if (front && e.Pad > 0) Lux.HoverPad(c, x, e.Pad, e.Y + 50, tc, t, set.FxSparks);
            if (e.Rx > 0 && set.FxOrbits) Lux.Comet(c, x, e.Y, e.Rx, e.Ry, i, tc, front, t);
        }
        c.Restore();
    }
}
