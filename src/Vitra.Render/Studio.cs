using SkiaSharp;
using Vitra.Core;
using static System.MathF;

namespace Vitra.Render;

internal static class Studio
{

    // Immutable, lazily decoded Cycles frames. No shared mutable playback cursor
    // between CPU/GPU, the desktop window and the phone renderer.
    private const int Count = 48;
    private static readonly ReloadablePicture[] Frames = Enumerable.Range(0,15 * Count)
        .Select(index => new ReloadablePicture(() =>
        {
            var name = $"mechanics/{index / Count}-{index % Count}.webp";
            using var stream = typeof(Studio).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidDataException(name);
            using var data = SKData.Create(stream);
            return SKImage.FromEncodedData(data) ?? throw new InvalidDataException(name);
        })).ToArray();

    public static bool IsStudio(string hero) => hero.StartsWith("studio", StringComparison.Ordinal)
        && int.TryParse(hero.AsSpan(6), out int id) && id >= 0 && id < Radius.Length;

    // Only the instruments and their live readouts. No liquid slots or auxiliary layers.
    public static BakedManifest Manifest(string hero) => new()
    {
        hero = hero, h = 258,
        texts = new()
        {
            new() { text = "CPU", x = 88, y = 24, size = 13, weight = 700, anchor = "middle", fill = "#ff6a2a" },
            new() { text = "GPU", x = 268, y = 24, size = 13, weight = 700, anchor = "middle", fill = "#2f7dff" },
            new() { text = "62°", x = 88, y = 247, size = 24, weight = 700, anchor = "middle", font = "Space Grotesk", halo = true },
            new() { text = "71°", x = 268, y = 247, size = 24, weight = 700, anchor = "middle", font = "Space Grotesk", halo = true }
        }
    };

    // Fit the visible geometry, allowing for the transparent margins of each Cycles camera.
    static readonly float[] Radius = { 96, 99, 93, 104, 98, 98, 94, 96, 96, 103, 101, 99, 97, 90, 96, 93, 96, 98, 99, 96, 97, 97, 93, 93, 97, 96, 94,
        96, 96 };   // 27, 28: wide scenes (SceneFrames), the radius is not used

    public static bool HasWater(string hero) => hero is "studio10" or "studio11" or "studio15" or "studio17" or "studio21" or "studio24";

    // Coverage rendered from the moving water mesh. Chrome, glass and scale remain untouched.
    static readonly ReloadablePicture[] Masks = Enumerable.Range(0, 2 * Count)
        .Select(i => new ReloadablePicture(() =>
        {
            var name = $"water/{10+i/Count}_{1+i%Count:0000}.png";
            using var stream = typeof(Studio).Assembly.GetManifestResourceStream(name) ?? throw new InvalidDataException(name);
            using var data = SKData.Create(stream);
            return SKImage.FromEncodedData(data) ?? throw new InvalidDataException(name);
        })).ToArray();

    static readonly Lazy<SKColorFilter>[] Lights = Enumerable.Range(0,111)
        .Select(i => new Lazy<SKColorFilter>(() => Light(Fx.TempColour(30 + i * .5)))).ToArray();

    static SKColorFilter Light(SKColor tone)
    {
        byte[] Channel(byte target)
        {
            var table = new byte[256];
            for (int i = 0; i < 256; i++)
            {
                float x = i / 255f;
                float amount = .84f * 4 * x * (1 - x);
                table[i] = (byte)Round(i + (target - i) * amount);
            }
            return table;
        }
        // The two water renders contain blue pigment. Neutralise it first so
        // orange and red remain distinct even through the glass.
        var table = SKColorFilter.CreateTable(null, Channel(tone.Red), Channel(tone.Green), Channel(tone.Blue));

        using var grey = SKColorFilter.CreateColorMatrix(new float[] {
            .32f,.55f,.13f,0,0, .22f,.65f,.13f,0,0, .22f,.55f,.23f,0,0, 0,0,0,1,0 });
        using (table) return SKColorFilter.CreateCompose(table, grey);
    }

    // Keep the original full-load speed. Raise the floor for driven
    // mechanisms and flowing liquids while leaving pendulums and dials calmer.
    private static float PlaybackRate(int id, float load)
    {
        const float FullScale = .99f;
        float idle = id switch
        {
            9 or 12 or 13 or 23 or 24 => .52f, // pendulums, dials and hydrometer
            10 or 11 or 17 or 18 or 21 => .78f, // liquid motion
            _ => .88f
        };
        float original = .28f + load * 1.34f;
        float headroom = 1 - Min(load / FullScale, 1);
        float rate = original + (idle - .28f) * headroom;
        return id == InstrumentFrames.FirstId ? 2 * rate : rate;
    }

    /// <summary>Draws a loop picture and fades in the next one by the fraction of the way to it, so a loop with
    /// few pictures still moves smoothly. Both go through one layer, so transparent edges blend exactly.</summary>
    internal static void DrawBlend(SKCanvas c, SKImage a, SKImage b, float k, SKRect box, SKPaint paint)
    {
        k = Math.Clamp(k, 0, 1);
        if (k < .02f || ReferenceEquals(a, b)) { c.DrawImage(a, box, paint); return; }
        if (k > .98f) { c.DrawImage(b, box, paint); return; }
        c.SaveLayer(box, null);
        using var first = new SKPaint { FilterQuality = paint.FilterQuality, IsAntialias = paint.IsAntialias, Color = SKColors.White.WithAlpha((byte)Math.Round(255 * (1 - k))) };
        using var second = new SKPaint { FilterQuality = paint.FilterQuality, IsAntialias = paint.IsAntialias, Color = SKColors.White.WithAlpha((byte)Math.Round(255 * k)), BlendMode = SKBlendMode.Plus };
        c.DrawImage(a, box, first);
        c.DrawImage(b, box, second);
        c.Restore();
    }

    /// <summary>Two loop pictures of two load levels, mixed by loop fraction k and level fraction w.</summary>
    internal static void DrawBlend(SKCanvas c, SKRect box, SKPaint paint, (SKImage a0, SKImage a1, SKImage b0, SKImage b1) im, float k, float w)
    {
        w = Math.Clamp(w, 0, 1);
        if (w < .02f) { DrawBlend(c, im.a0, im.a1, k, box, paint); return; }
        if (w > .98f) { DrawBlend(c, im.b0, im.b1, k, box, paint); return; }
        k = Math.Clamp(k, 0, 1);
        c.SaveLayer(box, null);
        var parts = new[] { (im.a0, (1 - k) * (1 - w)), (im.a1, k * (1 - w)), (im.b0, (1 - k) * w), (im.b1, k * w) };
        foreach (var (image, weight) in parts)
        {
            if (weight < .004f) continue;
            using var part = new SKPaint { FilterQuality = paint.FilterQuality, IsAntialias = paint.IsAntialias, BlendMode = SKBlendMode.Plus,
                Color = SKColors.White.WithAlpha((byte)Math.Round(255 * weight)) };
            c.DrawImage(image, box, part);
        }
        c.Restore();
    }

    public static void Draw(SKCanvas c, string hero, float ox, float oy, float scale, float t, bool animate,
        VitraSettings settings, Palette palette, Func<string,double> fill, double? cpu, double? gpu)
    {
        int id = int.Parse(hero.AsSpan(6));
        if (SceneFrames.Has(id))
        {
            // the arcs and the melt change with the temperature only when "Colour by temperature" is on
            SceneFrames.Draw(c, hero, id, ox, oy, scale, t, animate && settings.FxHeroMotion, fill, settings.TempGradient ? cpu : null, settings.TempGradient ? gpu : null);
            return;
        }

        bool newModel = id >= InstrumentFrames.FirstId;
        bool landscape = id == InstrumentFrames.WaterfallId;
        bool motion = animate && settings.FxHeroMotion;
        using var p = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium };
        float radius = Radius[id];
        var bounds = new SKRect(-radius,-radius,radius,radius);
        c.Save(); c.Translate(ox, oy); c.Scale(scale);
        c.ClipRect(new SKRect(0,29,356,222));
        if (landscape)
        {
            // One wide 3D scene across the card. The fall follows the busier of CPU and GPU,
            // so the sweep on design change opens it fully and lets it narrow again.
            float load = (float)Math.Clamp(Math.Max(fill("cpu.load"), fill("gpu.load")),0,1);
            float phase = motion ? Phase.Of(hero,t,PlaybackRate(id, load)) : 0;
            // Blend between neighbouring loop pictures and between neighbouring load levels,
            // so the water flows and the fall widens smoothly instead of in steps.
            const int phases = 16;
            float along = phases * (phase - Floor(phase));
            int f0 = (int)along % phases, f1 = (f0 + 1) % phases;
            float lv = InstrumentFrames.LevelAt(id, motion ? load : 0);
            int l0 = (int)Floor(lv), l1 = Math.Min(l0 + 1, 6);
            var box = new SKRect(2,30,354,222);
            c.ClipRoundRect(new SKRoundRect(box,8,8), antialias: true);
            DrawBlend(c, box, p, (InstrumentFrames.Image(id, l0 * phases + f0), InstrumentFrames.Image(id, l0 * phases + f1), InstrumentFrames.Image(id, l1 * phases + f0), InstrumentFrames.Image(id, l1 * phases + f1)),
                along - Floor(along), lv - l0);
            c.Restore();
            return;
        }
        for (int side=0; side<2; side++)
        {
            var temp = side==0 ? cpu : gpu;
            float load = (float)Math.Clamp(fill(side==0 ? "cpu.load" : "gpu.load"),0,1);
            float rate = PlaybackRate(id, load);
            float phase = motion ? Phase.Of(hero+side,t,rate) : 0;
            int frame = (int)(Count * (phase - Floor(phase))) % Count;
            var tone = Fx.HeatColour(temp, settings, side);
            c.Save(); c.Translate(88+180*side,126);
            if (!landscape && animate && settings.Fx3DMotion)
                c.Translate(0, 1.45f * Sin(t*1.6f+side));
            bool orbit = !landscape && animate && settings.FxOrbits;
            if (orbit) Lux.Comet(c,0,7,82,27,side,tone,false,t);

            if (newModel) frame = InstrumentFrames.FrameIndex(id, phase, motion ? load : 0);
            var image = newModel ? InstrumentFrames.Image(id, frame) : Frames[id * Count + frame].Value;
            c.DrawImage(image, bounds, p);
            if (HasWater(hero) && temp is double value && double.IsFinite(value))
            {
                int step = (int)Math.Round((Math.Clamp(value, 30, 85) - 30) * 2);
                var tint = settings.TempGradient ? Lights[step].Value : null;
                using var warning = Palette.RedFilter(palette.TempK(temp));
                using var combined = warning != null && tint != null ? SKColorFilter.CreateCompose(warning, tint) : null;
                if (warning != null || tint != null)
                {
                    var mask = newModel ? InstrumentFrames.Mask(id, frame) : Masks[(id - 10) * Count + frame].Value;
                    c.SaveLayer(bounds, null);
                    c.DrawImage(mask, bounds, p);
                    using var liquid = new SKPaint { FilterQuality = SKFilterQuality.Medium,
                        BlendMode = SKBlendMode.SrcIn, ColorFilter = combined ?? warning ?? tint };
                    c.DrawImage(image, bounds, liquid);
                    c.Restore();
                }
            }
            if(orbit) Lux.Comet(c,0,7,82,27,side,tone,true,t);
            if (animate && !landscape)
            {
                double cold = Fx.ColdK(temp,settings), hot = Fx.HotK(temp,settings);
                double sparks = Fx.LoadK(load,settings);
                if (cold > 0)
                {
                    // Limit frost to the actual model silhouette, including moving parts.
                    c.SaveLayer(bounds, null);
                    Fx.Frost(c,bounds,cold,t,side,oval:true);
                    using var clip = new SKPaint { BlendMode = SKBlendMode.DstIn };
                    c.DrawImage(image,bounds,clip);
                    c.Restore();
                }
                if (hot > 0)
                {
                    c.SaveLayer(bounds,null);
                    Fx.Steam(c,bounds,-56,hot,t,side);
                    using var fade = SKShader.CreateLinearGradient(new SKPoint(0,-88), new SKPoint(0,-60),
                        new[] { SKColors.Transparent, SKColors.White }, SKShaderTileMode.Clamp);
                    using var edge = new SKPaint { Shader = fade, BlendMode = SKBlendMode.DstIn };
                    c.DrawPaint(edge);
                    c.Restore();
                }
                if (sparks > 0) Fx.SparkParticles(c,new SKRect(-57,-55,57,55),40,sparks,t,side);
            }
            c.Restore();
        }
        c.Restore();
    }
}
