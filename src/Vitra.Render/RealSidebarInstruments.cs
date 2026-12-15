using System.Collections.Concurrent;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private bool Instrument => design.IsGlassworksInstrument();
    private string InstrumentTheme => design.Id["glassworks-instrument-".Length..];
    private static readonly ConcurrentDictionary<SKImage, SKImage> InstrumentMasks = new();
    private static readonly SKColor InstrumentBlue = new(83, 208, 255);
    private static readonly SKColor InstrumentGold = new(255, 169, 65);

    private SKColor InstrumentTint => InstrumentTheme switch
    {
        "arc-relay" or "fiber-matrix" or "diffraction-lab" or "capacitor-pulse"
            or "fiber-polarity" or "shutter-drive" or "diffusion-gauge" or "magnetic-headstage" => new(199, 143, 255),
        "ceramic-weave" or "cathode-lab" or "pressure-bridge" or "dual-reservoir-spine"
            or "liquid-busbar" or "polar-duplex" or "duplex-chiller" or "capillary-bridge" or "meniscus-lens" => new(72, 228, 205),
        "thermal-forge" or "gravimeter" or "thermal-vane" or "rack-manometer"
            or "flow-meter-rack" or "damped-rotor" or "optical-gimbal" => InstrumentGold,
        _ => InstrumentBlue
    };

    private SKImage InstrumentImage(string part) =>
        Images.GetOrAdd($"real/instrument-{InstrumentTheme}/{part}.png", LoadArtwork);

    // Allocate more height only where the physical instrument needs it, leaving the text rows fixed.
    private float[] InstrumentFractions(float width)
    {
        float[] weights = [InstrumentWeight("cpu"), 92, InstrumentWeight("gpu"),
            InstrumentWeight("drive"), InstrumentWeight("network")];
        float total = weights.Sum();
        return weights.Select(weight => weight / total).ToArray();

        float InstrumentWeight(string part)
        {
            var image = InstrumentImage(part);
            return 37 + Math.Clamp((width - 18) * image.Height / image.Width, 58, 244);
        }
    }

    private void DrawInstrument(SKRect well, string part, float load, float? other = null, float heat = 0)
    {
        var image = InstrumentImage(part);
        float scale = Math.Min(well.Width / image.Width, well.Height / image.Height);
        var frame = SKRect.Create(well.MidX - image.Width * scale / 2, well.MidY - image.Height * scale / 2,
            image.Width * scale, image.Height * scale);
        var art = new Artwork(image, frame);
        // Same finish as Glassworks Coolant: studio backdrop crushed to black, outer edge softened.
        using (var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, ColorFilter = BackdropToBlack })
        using (new SKAutoCanvasRestore(canvas))
        {
            canvas.SaveLayer(frame, null);
            canvas.DrawImage(image, frame, paint);
            FeatherEdges(frame, Math.Min(frame.Width, frame.Height) * .06f);
        }
        if (art.Region.Width < 12 || art.Region.Height < 8) return;
        try { AnimateInstrument(art, part, load, other, heat); LivingPart(art, part, load, other ?? 0, heat); }
        finally { if (part is "cpu" or "gpu") BankMist(art.Region, well, BankHeat(heat), load); }
    }

    private void AnimateInstrument(Artwork art, string part, float load, float? other, float heat)
    {
        if (part == "drive" && InstrumentTheme == "cathode-lab") DrawCathodeScreen(art);
        string theme = InstrumentTheme;
        string key = $"{design.Id}:{part}";
        float thermal = part is "cpu" or "gpu" ? Math.Max(Sweep, Unit((heat - .45f) / .55f)) : 0;
        var tint = Palette.Mix(InstrumentTint, BankHot, thermal * .92f);
        if (thermal > 0 && settings.TempGradient)
            InstrumentHeat(art, tint, thermal);
        if (!Moving) return;

        if (part == "cpu")
        {
            if (theme is "capillary-bridge" or "meniscus-lens")
            {
                bool bridge = theme == "capillary-bridge";
                InstrumentLiquid(art, bridge ? art.Box(.14f,.39f,.87f,.84f) : art.Box(.135f,.23f,.868f,.80f),
                    bridge ? .29f : .47f, key, tint, load);
            }
            else if (theme is "dual-reservoir-spine" or "server-flow-cell")
            {
                InstrumentLiquid(art, art.Box(.15f,.31f,.37f,.71f), .45f, key + ":left", tint, load);
                InstrumentLiquid(art, art.Box(.66f,.31f,.85f,.71f), .53f, key + ":right",
                    Palette.Mix(InstrumentGold, BankHot, thermal), load);
            }
            else if (theme == "damped-rotor")
                SpinInstrument(art, art.Box(.335f,.14f,.665f,.88f), key, load);
            else if (theme is "gravimeter" or "optical-gimbal" or "rack-manometer" or "diffusion-gauge")
                MoveInstrument(art, theme == "optical-gimbal" ? art.Box(.458f,.235f,.560f,.747f)
                    : art.Box(.46f,.23f,.54f,.70f), key, load, rotate: true);
            else if (theme is "shutter-drive" or "pneumatic-rack" or "pressure-bridge" or "arc-relay" or "thermal-vane")
                MoveInstrument(art, art.Box(.35f,.28f,.65f,.69f), key, load, rotate: false);
        }
        if (part == "gpu" && theme == "flow-meter-rack")
            SpinInstrument(art, art.Box(.12f,.20f,.33f,.78f), key, load);

        if (other is float outgoing)
        {
            InstrumentPulse(art, key + ":in", part == "network" ? tint : InstrumentBlue, load, false, true);
            InstrumentPulse(art, key + ":out", InstrumentGold, outgoing, true, true);
        }
        else
            InstrumentPulse(art, key, tint, load, false, false);
    }

    private void InstrumentLiquid(Artwork art, SKRect glass, float surface, string key, SKColor tint, float load)
    {
        float phase = Phase.Of(key + ":level", time, .20f + .38f * load);
        float baseline = glass.Top + glass.Height * surface;
        using var restore = new SKAutoCanvasRestore(canvas);
        using var rounded = new SKRoundRect(glass, 3, 3);
        canvas.ClipRoundRect(rounded, antialias: true);
        if (settings.FxSlosh)
        {
            // Bow the photographed waterline instead of drawing a second line in front of it.
            // The inner glass is sampled in thin strips with fixed top and bottom edges.
            float amplitude = Math.Min(4, glass.Height * (.05f + .04f * load));
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium };
            const int strips = 28;
            float dx = glass.Width / strips;
            float sx = art.Image.Width / art.Region.Width;
            float sy = art.Image.Height / art.Region.Height;
            float syTop = (glass.Top - art.Region.Top) * sy;
            float syLevel = (baseline - art.Region.Top) * sy;
            float syBottom = (glass.Bottom - art.Region.Top) * sy;
            for (int i = 0; i < strips; i++)
            {
                float x = glass.Left + i * dx;
                float edge = (i + .5f) / strips;
                float wave = MathF.Sin(MathF.Tau * (edge * 1.1f - phase)) * MathF.Sin(MathF.PI * edge);
                float y = baseline + amplitude * wave;
                float sourceX = (x - art.Region.Left) * sx;
                float right = x + dx;
                float sourceRight = (right - art.Region.Left) * sx;
                canvas.DrawImage(art.Image, new SKRect(sourceX, syTop, sourceRight, syLevel),
                    new SKRect(x, glass.Top, right, y), paint);
                canvas.DrawImage(art.Image, new SKRect(sourceX, syLevel, sourceRight, syBottom),
                    new SKRect(x, y, right, glass.Bottom), paint);
            }
        }
        VesselBubbles(new SKRect(glass.Left, baseline + 2, glass.Right, glass.Bottom), tint, load, 12);
    }

    private void MoveInstrument(Artwork art, SKRect part, string key, float load, bool rotate)
    {
        float phase = Phase.Of(key + ":mechanism", time, .32f + .67f * load);
        float swing = MathF.Sin(MathF.Tau * phase);
        using var restore = new SKAutoCanvasRestore(canvas);
        using var outline = new SKRoundRect(part, 2, 2);
        canvas.ClipRoundRect(outline, antialias: true);
        if (rotate) canvas.RotateDegrees(swing * (3 + 8 * load), part.MidX, part.MidY);
        else canvas.Translate(part.Width * (.025f + .05f * load) * swing, 0);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium };
        canvas.DrawImage(art.Image, art.Region, paint);
    }

    private void SpinInstrument(Artwork art, SKRect part, string key, float load)
    {
        float radius = Math.Min(part.Width, part.Height) * .49f;
        if (radius < 3) return;
        using var restore = new SKAutoCanvasRestore(canvas);
        using var clip = new SKPath();
        clip.AddCircle(part.MidX, part.MidY, radius);
        canvas.ClipPath(clip, antialias: true);
        float angle = Fraction(Phase.Of(key + ":rotor", time, .18f + 1.16f * load)) * 360;
        canvas.RotateDegrees(angle, part.MidX, part.MidY);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium };
        canvas.DrawImage(art.Image, art.Region, paint);
    }

    private void InstrumentHeat(Artwork art, SKColor tint, float heat)
    {
        using var blend = new SKPaint { BlendMode = SKBlendMode.Color };
        using var mask = new SKPaint { BlendMode = SKBlendMode.DstIn, FilterQuality = SKFilterQuality.Low };
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.SaveLayer(art.Region, blend);
        using var tone = new SKPaint { Color = tint.WithAlpha((byte)(182 * heat)) };
        canvas.DrawRect(art.Region, tone);
        canvas.DrawImage(InstrumentMasks.GetOrAdd(art.Image, CreateInstrumentMask), art.Region, mask);
    }

    private void InstrumentPulse(Artwork art, string key, SKColor tint, float load, bool reverse, bool paired)
    {
        float phase = Fraction(Phase.Of(key + ":pulse", time, .21f + .84f * load));
        float width = art.Region.Width;
        float x = art.Region.Left + (reverse ? 1 - phase : phase) * width;
        float radius = Math.Min(.22f * width, Math.Max(.12f * width, art.Region.Height * .72f));
        var lane = paired
            ? reverse ? art.Box(0,.49f,1,1) : art.Box(0,0,1,.54f)
            : art.Region;
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(lane, antialias: true);
        using var composite = new SKPaint { BlendMode = SKBlendMode.Screen };
        using var mask = new SKPaint { BlendMode = SKBlendMode.DstIn, FilterQuality = SKFilterQuality.Low };
        canvas.SaveLayer(lane, composite);
        using var shader = SKShader.CreateLinearGradient(new(x - radius, 0), new(x + radius, 0),
            [tint.WithAlpha(0), tint.WithAlpha((byte)(115 + 110 * load)), tint.WithAlpha(0)],
            [0, .5f, 1], SKShaderTileMode.Clamp);
        using var glow = new SKPaint { Shader = shader };
        canvas.DrawRect(lane, glow);
        canvas.DrawImage(InstrumentMasks.GetOrAdd(art.Image, CreateInstrumentMask), art.Region, mask);
    }

    private static SKImage CreateInstrumentMask(SKImage image)
    {
        using var source = SKBitmap.FromImage(image);
        using var bitmap = new SKBitmap(image.Width, image.Height);
        var pixels = source.Pixels;
        for (int i = 0; i < pixels.Length; i++)
        {
            var color = pixels[i];
            int hi = Math.Max(color.Red, Math.Max(color.Green, color.Blue));
            int lo = Math.Min(color.Red, Math.Min(color.Green, color.Blue));
            // Bright, coloured glass and illuminated traces react. Near-black and neutral metal stay still.
            float alpha = Unit((hi - 26) / 112f) * Unit((hi - lo - 15) / 90f);
            pixels[i] = SKColors.White.WithAlpha((byte)(255 * alpha));
        }
        bitmap.Pixels = pixels;
        return SKImage.FromBitmap(bitmap);
    }
}
