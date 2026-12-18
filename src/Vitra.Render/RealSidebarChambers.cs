using SkiaSharp;

namespace Vitra.Render;

/// <summary>The glass water chambers that replaced the turning fans in Glassworks Instruments: the round window fills with
/// real-looking water like Sovereign, its level following the load or traffic, its colour going from ice blue to ember red,
/// with an inflow from the top fitting and natural bubbles. The photo's glass reflections and fittings stay on top.</summary>
internal sealed partial class RealSidebar
{
    /// <summary>A hash of a name that is the same on every start (string.GetHashCode changes from run to run).</summary>
    private static int Stable(string s) { unchecked { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; } }

    private float instrumentHeat;

    private static SKColor ChamberShade(float heat)
    {
        static SKColor Mix(SKColor a, SKColor b, float t) => Palette.Mix(a, b, Math.Clamp(t, 0, 1));
        return heat < .3f ? Mix(new(52, 150, 255), new(24, 205, 205), heat / .3f)
            : heat < .45f ? Mix(new(24, 205, 205), new(236, 178, 66), (heat - .3f) / .15f)
            : heat < .65f ? Mix(new(236, 178, 66), new(255, 120, 34), (heat - .45f) / .2f)
            : Mix(new(255, 120, 34), new(232, 32, 24), (heat - .65f) / .35f);
    }

    // lifts only the bright parts of the photo: glass highlights, rim light, the metal fittings
    private static readonly SKColorFilter ChamberHighlights = SKColorFilter.CreateColorMatrix(
    [
        1.35f, 0, 0, 0, -62,
        0, 1.35f, 0, 0, -62,
        0, 0, 1.35f, 0, -62,
        0, 0, 0, 1, 0,
    ]);

    /// <summary>The chambers of one part, after its own motion and living effects so nothing paints over the water.
    /// Network: the left chamber follows the download, the right one the upload.</summary>
    private void DrawInstrumentChambers(Artwork art, string part, float load, float? outgoing)
    {
        if (!InstrumentMotion.TryGetValue(InstrumentTheme, out var parts)) return;
        int slot = 0;
        foreach (var moving in parts)
        {
            if (moving.Part != part || moving.Kind != Motion.Chamber) continue;
            var bounds = moving.Bounds(art);
            if (bounds.Width < 6 || bounds.Height < 6) { slot++; continue; }
            bool upload = outgoing.HasValue && moving.X > .5f;
            float activity = outgoing is float transfer && upload ? transfer : load;
            if (part == "drive" && outgoing is float write) activity = Math.Max(load, write);
            DrawInstrumentChamber(art, bounds, $"{design.Id}:{part}:chamber{slot++}", activity, part);
        }
    }

    private void DrawInstrumentChamber(Artwork art, SKRect box, string key, float load, string part)
    {
        float r = Math.Max(box.Width, box.Height) / 2 * 1.17f;
        if (r < 5) return;
        var c = new SKPoint(box.MidX, box.MidY);
        var glass = new SKRect(c.X - r, c.Y - r, c.X + r, c.Y + r);
        float rawHeat = part switch
        {
            "cpu" or "gpu" => instrumentHeat,
            "drive" => DriveWarm(),
            _ => NetWarm(),
        };
        float heat = settings.TempGradient ? rawHeat : 0;
        double? temp = part switch
        {
            "cpu" => visual.Cpu?.Temp,
            "gpu" => visual.Gpu?.Temp,
            "drive" => visual.Drives.FirstOrDefault()?.Temp,
            _ => null,
        };
        var shade = ChamberShade(heat);
        load = Math.Clamp(load, 0, 1);
        int seed = (Stable(key) & 0x3ff) + 7;

        // the same water as Sovereign: fills up at start, sloshes and splashes when the value jumps, pulses on a load
        // spike, boils over when hot, freezes when cold
        double target = (.12 + .82 * load) * SmartFx.BootFactor(settings, seed);
        var (fillLevel, velocity) = Fx.Level(key, target, time, settings.FxSlosh && settings.Animation);
        var state = SmartFx.Track(key, time, fillLevel, temp, load, settings);
        var kind = SmartFx.Active(state, time, settings);
        float level = glass.Bottom - glass.Height * (float)Math.Clamp(fillLevel, 0, 1.02);
        float tilt = (float)Math.Clamp(velocity * .12, -.08, .08) * glass.Height;
        float dy = level - c.Y;
        float half = MathF.Sqrt(Math.Max(0, r * r - dy * dy));
        float t = time + seed * .68f;
        // calm waves, and the water climbs the glass where it meets the round wall (the meniscus)
        float Surf(float f)
        {
            float x = glass.Left + f * glass.Width;
            float edge = half > 1 ? Math.Abs(x - c.X) / half : 1;
            float meniscus = edge < 1 ? glass.Height * .045f * MathF.Exp(-(1 - edge) / .06f) : 0;
            return level + (f - .5f) * tilt
                + (settings.Animation ? MathF.Sin(f * 8 - t * 3) * glass.Height * (.018f + .07f * load) * (.3f + 1.9f * rawHeat) * .6f
                    + MathF.Sin(f * 19 + t * 5.3f) * glass.Height * .03f * rawHeat * rawHeat * .6f : 0)
                - meniscus;
        }
        var fx = new SmartFx.Glass(glass, level, new[] { (c.X - half + 1, c.X + half - 1) },
            Math.Clamp(r * 2 / 80f, .35f, 1f), shade);

        using (new SKAutoCanvasRestore(canvas))
        {
            using var window = new SKPath();
            window.AddCircle(c.X, c.Y, r);
            canvas.ClipPath(window, antialias: true);
            using var crest = new SKPath();
            for (int i = 0; i <= 64; i++)
            {
                float f = i / 64f;
                float x = glass.Left + glass.Width * f;
                if (i == 0) crest.MoveTo(x, Surf(f)); else crest.LineTo(x, Surf(f));
            }
            using var liquid = new SKPath(crest);
            liquid.LineTo(glass.Right, glass.Bottom + 2);
            liquid.LineTo(glass.Left, glass.Bottom + 2);
            liquid.Close();
            if (settings.Animation)
            {
                // light bends through the water: the chamber behind it wavers with the surface
                canvas.Save();
                canvas.ClipPath(liquid, SKClipOperation.Intersect, true);
                using var noise = SKShader.CreatePerlinNoiseFractalNoise(.045f, .06f, 2, seed)
                    .WithLocalMatrix(SKMatrix.CreateTranslation(-time * 9, -time * 4));
                using var noisePaint = new SKPaint { Shader = noise };
                using var noiseFilter = SKImageFilter.CreatePaint(noisePaint);
                using var bend = SKImageFilter.CreateDisplacementMapEffect(SKColorChannel.R, SKColorChannel.G, 5 + 4 * load, noiseFilter, null);
                using var bp = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, ColorFilter = BackdropToBlack, ImageFilter = bend };
                canvas.DrawImage(art.Image, art.Region, bp);
                canvas.Restore();
            }
            // clear at the top, deeper and darker towards the floor; the hotter, the stronger the colour
            float strong = .25f + .75f * heat;
            using (var gradient = SKShader.CreateLinearGradient(new SKPoint(glass.Left, level), new SKPoint(glass.Left, glass.Bottom),
                       new[] { shade.WithAlpha((byte)(85 + 70 * strong)), shade.WithAlpha((byte)(150 + 60 * strong)),
                           Palette.Mix(shade, SKColors.Black, .5f - .2f * strong).WithAlpha(215) },
                       new[] { 0f, .45f, 1f }, SKShaderTileMode.Clamp))
            using (var fillPaint = new SKPaint { IsAntialias = true, Shader = gradient })
                canvas.DrawPath(liquid, fillPaint);
            // a round glass: the water darkens towards the wall, so it reads as a deep, curved volume
            using (var depth = SKShader.CreateRadialGradient(new SKPoint(c.X - r * .12f, c.Y - r * .1f), r * 1.05f,
                       new[] { SKColors.Transparent, SKColors.Transparent, new SKColor(0, 0, 0, 120) }, new[] { 0f, .55f, 1f }, SKShaderTileMode.Clamp))
            using (var depthPaint = new SKPaint { IsAntialias = true, Shader = depth })
            {
                canvas.Save();
                canvas.ClipPath(liquid, SKClipOperation.Intersect, true);
                canvas.DrawRect(glass, depthPaint);
                canvas.Restore();
            }
            {
                // just under the surface the light reflects back down: a soft silver band
                using var under = new SKPath(crest);
                under.Offset(0, 2.5f);
                using var sheen = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3.5f, Color = SKColors.White.WithAlpha(55),
                    MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.6f) };
                canvas.DrawPath(under, sheen);
            }
            using (var shine = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(210), Style = SKPaintStyle.Stroke, StrokeWidth = .6f })
                canvas.DrawPath(crest, shine);
            if (kind is SmartFx.Kind.Pulse or SmartFx.Kind.Freeze or SmartFx.Kind.Boil)
            {
                canvas.Save();
                canvas.ClipPath(liquid, SKClipOperation.Intersect, true);
                SmartFx.Inside(canvas, fx, state, kind, time, load, temp, settings, seed);
                canvas.Restore();
            }
            if (settings.Animation)
            {
                canvas.Save();
                canvas.ClipPath(liquid, SKClipOperation.Intersect, true);
                ChamberBubbles(glass, c, r, level, load, shade, key);
                canvas.Restore();
                ChamberInflow(glass, c, r, level, load, shade, key);
            }
            // the photo's own glass: reflections, rim light and the inlet/outlet fittings stay in front of the water
            using (var highlights = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High,
                       ColorFilter = ChamberHighlights, BlendMode = SKBlendMode.Screen })
                canvas.DrawImage(art.Image, art.Region, highlights);
        }
        // over the glass: splashes, the pour at start, steam, frost and sparks
        SmartFx.Outside(canvas, fx, state, kind, time, settings, seed);
        if (SmartFx.Booting(settings)) SmartFx.Pour(canvas, fx, time, settings, seed);
        // steam and sparks rise above the water; nothing of them may show outside the round window below the surface
        using (new SKAutoCanvasRestore(canvas))
        {
            using var room = new SKPath();
            room.AddCircle(c.X, c.Y, r);
            room.AddRect(new SKRect(glass.Left - r, glass.Top - r * 4, glass.Right + r, Math.Min(level, c.Y)));
            canvas.ClipPath(room, antialias: true);
            Fx.Liquid(canvas, glass, level, temp, load, time, settings, seed, steam: kind != SmartFx.Kind.Boil);
        }
    }

    // a thin stream from the top fitting into the water, stronger with more load, with rings where it lands
    private void ChamberInflow(SKRect glass, SKPoint c, float r, float level, float load, SKColor shade, string key)
    {
        if (!settings.FxSlosh || load < .06f) return;
        float top = glass.Top + r * .26f;
        if (level - top < r * .12f) return;
        float width = Math.Max(.8f, r * (.025f + .04f * load));
        float wobble = MathF.Sin(time * 7.3f + key.Length) * width * .35f;
        using var stream = SKShader.CreateLinearGradient(new(0, top), new(0, level),
            [Palette.Mix(shade, SKColors.White, .55).WithAlpha((byte)(90 + 90 * load)), shade.WithAlpha((byte)(60 + 80 * load))],
            (float[]?)null, SKShaderTileMode.Clamp);
        using var paint = new SKPaint { IsAntialias = true, Shader = stream, BlendMode = SKBlendMode.Screen };
        using var path = new SKPath();
        path.MoveTo(c.X - width / 2, top);
        path.CubicTo(c.X - width / 2 + wobble, top + (level - top) * .5f, c.X - width * .35f, level, c.X - width * .3f, level);
        path.LineTo(c.X + width * .3f, level);
        path.CubicTo(c.X + width * .35f, level, c.X + width / 2 + wobble, top + (level - top) * .5f, c.X + width / 2, top);
        path.Close();
        canvas.DrawPath(path, paint);
        // rings spreading from the landing point
        using var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f, BlendMode = SKBlendMode.Screen };
        for (int i = 0; i < 2; i++)
        {
            float p = Phase.Of(key + ":ring" + i, time, .9f + .6f * load) + i * .5f;
            p -= MathF.Floor(p);
            ring.Color = Palette.Mix(shade, SKColors.White, .6).WithAlpha((byte)((1 - p) * 150 * (.4f + .6f * load)));
            float w = width * 1.5f + p * r * .55f;
            canvas.DrawOval(new SKRect(c.X - w, level - w * .16f, c.X + w, level + w * .16f), ring);
        }
    }

    // natural bubbles: different sizes, rising faster the bigger they are, wobbling a little, gone at the surface
    private void ChamberBubbles(SKRect glass, SKPoint c, float r, float level, float load, SKColor shade, string key)
    {
        if (!settings.SmartEffects || !settings.SmartBubbles) return;
        var (scale, _) = SmartFx.BubbleScale(load, settings);
        int count = Math.Clamp((int)(r * 2 / 7 * scale * (.5f + load)), 5, 45);
        float bottom = glass.Bottom - r * .08f;
        if (bottom - level < 4) return;
        using var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .6f };
        using var fill = new SKPaint { IsAntialias = true };
        using var glint = new SKPaint { IsAntialias = true };
        var light = Palette.Mix(shade, SKColors.White, .75);
        int seed = Stable(key) & 0xffff;
        for (int i = 0; i < count; i++)
        {
            float h1 = Fraction(MathF.Sin((seed + i) * 12.9898f) * 43758.55f);
            float h2 = Fraction(MathF.Sin((seed + i) * 78.233f) * 12345.67f);
            float size = Math.Min(r * .07f, .7f + h2 * h2 * (1.4f + 1.6f * load) * Math.Max(1, r / 30));
            float speed = .22f + size * .07f + .3f * load;
            float u = Fraction(time * speed * 40 / Math.Max(20, bottom - level) + h1);
            float y = bottom - u * (bottom - level);
            float x = c.X + (h1 - .5f) * r * 1.4f + MathF.Sin(time * (2 + h2 * 2) + i) * size * 1.2f;
            if ((x - c.X) * (x - c.X) + (y - c.Y) * (y - c.Y) > r * r * .86f) continue;
            float fade = Math.Clamp(u * 8, 0, 1) * Math.Clamp((1 - u) * 14, 0, 1);
            rim.Color = light.WithAlpha((byte)(170 * fade));
            fill.Color = shade.WithAlpha((byte)(35 * fade));
            glint.Color = SKColors.White.WithAlpha((byte)(200 * fade));
            canvas.DrawCircle(x, y, size, fill);
            canvas.DrawCircle(x, y, size, rim);
            canvas.DrawCircle(x - size * .35f, y - size * .38f, Math.Max(.35f, size * .28f), glint);
        }
    }

}
