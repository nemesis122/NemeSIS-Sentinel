using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private bool EnhancedCoolant => design.Family == Designs.GlassworksCoolant;
    private static readonly HashSet<string> EnhancedLegacyIds = new(StringComparer.Ordinal)
    {
        "glassworks-bellows-foundry",
        "glassworks-chiplet-array",
        "glassworks-cold-plate-cutaway",
        "glassworks-copper-grid",
        "glassworks-crossflow-reactor",
        "glassworks-etched-labyrinth",
        "glassworks-gyroscope-loop",
        "glassworks-heatpipe-bridge",
        "glassworks-open-pcb",
        "glassworks-thermal-plate",
        "glassworks-twin-vapor-pipes",
        "glassworks-vram-halo",
    };
    private bool EnhancedLegacy => design.Family == Designs.Glassworks && EnhancedLegacyIds.Contains(design.Id);

    private void RefractCoolant(Artwork art, SKRect glass, float level, float wavePhase, float amplitude)
    {
        using var photo = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium };
        const int strips = 36;
        float step = glass.Width / strips;
        float sx = art.Image.Width / art.Region.Width;
        float sy = art.Image.Height / art.Region.Height;
        float top = (glass.Top - art.Region.Top) * sy;
        float bottom = (glass.Bottom - art.Region.Top) * sy;
        float line = (level - art.Region.Top) * sy;
        for (int i = 0; i < strips; i++)
        {
            float u = (i + .5f) / strips;
            float x = glass.Left + i * step, right = Math.Min(glass.Right, x + step + .2f);
            float sourceX = (x - art.Region.Left) * sx, sourceRight = (right - art.Region.Left) * sx;
            float wave = CoolantSurface(level, u, wavePhase, amplitude);
            wave = Math.Clamp(wave, glass.Top + 1, glass.Bottom - 1);
            canvas.DrawImage(art.Image, new SKRect(sourceX, top, sourceRight, line), new SKRect(x, glass.Top, right, wave), photo);
            canvas.DrawImage(art.Image, new SKRect(sourceX, line, sourceRight, bottom), new SKRect(x, wave, right, glass.Bottom), photo);
        }
    }

    private static float CoolantSurface(float level, float u, float phase, float amplitude) =>
        level + MathF.Sin(MathF.PI * u) * amplitude *
            (.74f * MathF.Sin(MathF.Tau * (1.12f * u - phase)) +
             .23f * MathF.Sin(MathF.Tau * (2.35f * u + phase * .73f)));

    private void DrawEnhancedLegacyRoute(SKPathMeasure route, string part, SKColor tint, bool reverse)
    {
        float length = route.Length;
        if (length < 10) return;
        float phase = Phase.Of($"ambient:{Variant}:{part}", time, part is "cpu" or "gpu" ? .52f : .37f);
        var light = Palette.Mix(tint, SKColors.White, .42);
        for (int i = 0; i < 4; i++)
        {
            float u = Fraction(phase + i * .25f);
            float progress = reverse ? 1-u : u;
            if (!route.GetPosition(length * progress, out var point)) continue;
            float envelope = Unit(Math.Min(u*10, (1-u)*10));
            Glint(point, light, i % 2 == 0 ? 4.2f : 3f, (.34f + .36f * (1-i/5f)) * envelope);
        }
    }

    private void HeatpipeHighlights(string part, SKRect art, float heat)
    {
        using var state = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(art, antialias: true);
        SKPoint At(float x, float y) => new(art.Left + x * art.Width, art.Top + y * art.Height);
        var tint = Liquid(heat, Water);
        if (part == "cpu")
        {
            Run(.34f,.23f,.67f,.23f,0,false);
            Run(.46f,.24f,.46f,.47f,1,true);
            Run(.54f,.24f,.54f,.47f,2,false);
        }
        if (part == "gpu")
        {
            Run(.37f,.17f,.67f,.17f,0,false);
            Run(.32f,.51f,.69f,.51f,1,true);
            Run(.36f,.79f,.66f,.79f,2,false);
        }
        if (part == "drive") Run(.23f,.51f,.82f,.51f,0,false);

        void Run(float x1, float y1, float x2, float y2, int index, bool reverse)
        {
            using var path = new SKPath();
            path.MoveTo(At(x1,y1));
            path.LineTo(At(x2,y2));
            using var measure = new SKPathMeasure(path, false);
            float phase = Phase.Of($"heatpipe:{part}:{index}", time, .55f + heat * .42f) + .28f * index;
            PulsePath(measure, phase, .44f + .4f * heat, tint, 2.0f, .86f, reverse);
            PulsePath(measure, phase + .5f, .37f + .4f * heat, tint, 1.75f, .69f, reverse);
        }
    }
}
