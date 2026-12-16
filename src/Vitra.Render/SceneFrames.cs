using SkiaSharp;

namespace Vitra.Render;

/// <summary>One wide path-traced scene across the card, shared by CPU and GPU: the left half follows the CPU,
/// the right half the GPU, joined by a soft seam in the middle (Tesla Coil, Molten Crucible).
/// Every picture was rendered with the same values on both sides, so either half of it fits its side.
/// Frames: scenes/&lt;id&gt;-&lt;temp&gt;-&lt;level&gt;-&lt;phase&gt;.webp, temp 0 = cool (about 40 °C) and 1 = hot (90 °C),
/// level 0 = idle ... levels-1 = full load, phase = one loop of the motion.</summary>
internal static class SceneFrames
{
    public const int Tesla = 27, Crucible = 28;
    private static readonly Dictionary<int, (int Phases, int Levels)> Geometry = new()
    {
        [Tesla] = (10, 7),      // the arcs: count and reach follow the load, colour the temperature
        [Crucible] = (12, 9),   // tilt and pour follow the load, the glow of the melt the temperature
    };

    private static readonly Dictionary<int, ReloadablePicture[]> Images = Geometry.ToDictionary(g => g.Key, g =>
        Enumerable.Range(0, 2 * g.Value.Levels * g.Value.Phases).Select(i => Open(g.Key, i, g.Value.Phases, g.Value.Levels)).ToArray());

    public static bool Has(int id) => Geometry.ContainsKey(id);
    public static int FrameCount(int id) => 2 * Geometry[id].Levels * Geometry[id].Phases;

    private static ReloadablePicture Open(int id, int index, int phases, int levels) => new(() =>
    {
        int p = index % phases, l = index / phases % levels, t = index / (phases * levels);
        string name = $"scenes/{id}-{t}-{l}-{p}.webp";
        using var stream = typeof(SceneFrames).Assembly.GetManifestResourceStream(name) ?? throw new InvalidDataException(name);
        using var data = SKData.Create(stream);
        return SKImage.FromEncodedData(data) ?? throw new InvalidDataException(name);
    });

    private static SKImage Frame(int id, int temp, int level, int phase)
    {
        var (phases, levels) = Geometry[id];
        return Images[id][(temp * levels + level) * phases + phase].Value;
    }

    /// <summary>For the checks: decodes every frame once.</summary>
    public static int Verify(int id) => Images[id].Count(x => x.Value.Width > 0);

    public static void Draw(SKCanvas c, string hero, int id, float ox, float oy, float scale, float time, bool motion,
        Func<string, double> fill, double? cpu, double? gpu)
    {
        var box = new SKRect(2, 30, 354, 222);
        c.Save(); c.Translate(ox, oy); c.Scale(scale);
        c.ClipRoundRect(new SKRoundRect(box, 8, 8), antialias: true);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium };
        Side(c, hero, id, 0, box, paint, time, motion, fill, cpu);
        // the GPU picture over the right half, fading in across the middle
        float mid = box.MidX, seam = 16;
        c.SaveLayer(box, null);
        Side(c, hero, id, 1, box, paint, time, motion, fill, gpu);
        using (var fade = SKShader.CreateLinearGradient(new SKPoint(mid - seam, 0), new SKPoint(mid + seam, 0),
            new[] { SKColors.Transparent, SKColors.White }, null, SKShaderTileMode.Clamp))
        using (var mask = new SKPaint { Shader = fade, BlendMode = SKBlendMode.DstIn })
            c.DrawRect(box, mask);
        c.Restore();
        c.Restore();
    }

    private static void Side(SKCanvas c, string hero, int id, int side, SKRect box, SKPaint paint, float time, bool motion,
        Func<string, double> fill, double? temp)
    {
        var (phases, levels) = Geometry[id];
        float load = (float)Math.Clamp(fill(side == 0 ? "cpu.load" : "gpu.load"), 0, 1);
        if (!float.IsFinite(load)) load = 0;
        float rate = id == Tesla ? 1f + .4f * load : .7f + .5f * load;
        float phase = motion ? Phase.Of(hero + side, time, rate) : 0;
        float along = phases * (phase - MathF.Floor(phase));
        int f0 = (int)along % phases, f1 = (f0 + 1) % phases;
        // lightning jumps from one picture to the next; the pouring metal flows, so its pictures blend
        float k = id == Tesla ? 0 : along - MathF.Floor(along);
        float lv = load * (levels - 1);
        int l0 = Math.Min((int)MathF.Floor(lv), levels - 1), l1 = Math.Min(l0 + 1, levels - 1);
        float w = lv - l0;
        // a tilting crucible would show twice in a half-and-half blend: hold each level and cross over quickly
        if (id == Crucible) { float x = Math.Clamp((w - .3f) / .4f, 0, 1); w = x * x * (3 - 2 * x); }
        // two sets of arcs half-and-half would look like faint double lightning: the nearest level, the arcs flicker anyway
        if (id == Tesla) w = w < .5f ? 0 : 1;
        float h = temp is double tc && double.IsFinite(tc) ? (float)Math.Clamp((tc - 40) / 50, 0, 1) : 0;
        var parts = new List<(SKImage Image, float Weight)>(8);
        for (int t = 0; t < 2; t++)
        for (int l = 0; l < 2; l++)
        for (int f = 0; f < 2; f++)
        {
            float weight = (t == 0 ? 1 - h : h) * (l == 0 ? 1 - w : w) * (f == 0 ? 1 - k : k);
            if (weight < .004f) continue;
            parts.Add((Frame(id, t, l == 0 ? l0 : l1, f == 0 ? f0 : f1), weight));
        }
        if (parts.Count == 1) { c.DrawImage(parts[0].Image, box, paint); return; }
        float sum = parts.Sum(p => p.Weight);
        c.SaveLayer(box, null);
        foreach (var (image, weight) in parts)
        {
            using var part = new SKPaint { FilterQuality = paint.FilterQuality, IsAntialias = true, BlendMode = SKBlendMode.Plus,
                Color = SKColors.White.WithAlpha((byte)Math.Round(255 * weight / sum)) };
            c.DrawImage(image, box, part);
        }
        c.Restore();
    }
}
