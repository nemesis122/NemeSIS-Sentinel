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
            var content = ContentBox(part, image);
            return 37 + Math.Clamp((width - 18) * content.Height / content.Width, 58, 244);
        }
    }

    private static readonly ConcurrentDictionary<string, SKRect> InstrumentContent = new();
    // the well of the instrument being drawn: the zoomed picture may reach past it, its texts may not
    private SKRect instrumentWell;
    /// <summary>The part of the picture that holds the instrument (its black studio backdrop left out).</summary>
    private SKRect ContentBox(string part, SKImage image) => InstrumentContent.GetOrAdd($"{InstrumentTheme}/{part}", _ =>
    {
        using var bmp = SKBitmap.FromImage(image);
        int w = bmp.Width, h = bmp.Height; var px = bmp.Pixels;
        int top = -1, bottom = -1, left = w, right = -1;
        for (int y = 0; y < h; y++)
        {
            int lit = 0, l = -1, r = -1;
            for (int x = 0; x < w; x++) { var c = px[y * w + x]; if (c.Red + c.Green + c.Blue > 110) { lit++; if (l < 0) l = x; r = x; } }
            if (lit > w * .02f) { if (top < 0) top = y; bottom = y + 1; left = Math.Min(left, l); right = Math.Max(right, r + 1); }
        }
        if (top < 0) return SKRect.Create(0, 0, w, h);
        float pad = Math.Max(w, h) * .02f;
        return new SKRect(Math.Max(0, left - pad), Math.Max(0, top - pad), Math.Min(w, right + pad), Math.Min(h, bottom + pad));
    });

    /// <summary>The instrument fills its well: cut to its own size, then zoomed up to 30 % (sides cropped) to fill the height.
    /// The artwork keeps the whole picture's frame, so the moving parts stay where they belong.</summary>
    private void DrawInstrument(SKRect well, string part, float load, float? other = null, float heat = 0)
    {
        var image = InstrumentImage(part);
        var src = ContentBox(part, image);
        float scale = Math.Min(well.Width / src.Width, well.Height / src.Height);
        float zoom = Math.Min(1.3f, well.Height / (src.Height * scale));
        scale *= Math.Max(1, zoom);
        float cx = well.MidX, cy = well.MidY;
        var frame = SKRect.Create(cx - (src.MidX) * scale, cy - (src.MidY) * scale, image.Width * scale, image.Height * scale);
        var art = new Artwork(image, frame);
        instrumentWell = well;
        var shown = SKRect.Intersect(frame, well);
        // Same finish as Glassworks Coolant: studio backdrop crushed to black, outer edge softened.
        using (var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, ColorFilter = BackdropToBlack })
        using (new SKAutoCanvasRestore(canvas))
        {
            canvas.ClipRect(well);
            canvas.SaveLayer(shown, null);
            canvas.DrawImage(image, frame, paint);
            FeatherEdges(shown, Math.Min(shown.Width, shown.Height) * .06f);
        }
        if (art.Region.Width < 12 || art.Region.Height < 8) return;
        using (new SKAutoCanvasRestore(canvas))
        {
            canvas.ClipRect(well);
            try { AnimateInstrument(art, part, load, other, heat); LivingPart(art, part, load, other ?? 0, heat); DrawInstrumentChambers(art, part, load, other); }
            finally { if (part is "cpu" or "gpu") BankMist(art.Region, well, BankHeat(heat), load); }
        }
    }

    private void AnimateInstrument(Artwork art, string part, float load, float? other, float heat)
    {
        if (part == "drive" && InstrumentTheme == "cathode-lab") DrawCathodeScreen(art);
        string key = $"{design.Id}:{part}";
        instrumentHeat = heat;
        bool processor = part is "cpu" or "gpu";
        float thermal = processor && settings.TempGradient ? Math.Max(Sweep, Unit((heat - .45f) / .55f)) : 0;
        var tint = Palette.Mix(InstrumentTint, BankHot, thermal * .92f);

        if (Moving)
            DrawInstrumentParts(art, part, key, load, other, tint, thermal);
        if (thermal > 0)
            InstrumentHeat(art, tint, thermal);
        if (!Moving) return;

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
        float phase = Phase.Of(key + ":level", time, .36f + .40f * load);
        float baseline = glass.Top + glass.Height * surface;
        using var restore = new SKAutoCanvasRestore(canvas);
        using var rounded = new SKRoundRect(glass, 3, 3);
        canvas.ClipRoundRect(rounded, antialias: true);
        if (settings.FxSlosh)
        {
            float amplitude = Math.Min(8, glass.Height * (.095f + .085f * load));
            RefractCoolant(art, glass, baseline, phase, amplitude);
        }
        VesselBubbles(new SKRect(glass.Left, baseline + 2, glass.Right, glass.Bottom), tint, load, 16);
    }

    // bright metal against the dark studio wall: coverage rises with brightness
    private static readonly SKColorFilter PartErase = SKColorFilter.CreateColorMatrix(new float[]
        { 0, 0, 0, 0, .025f, 0, 0, 0, 0, .025f, 0, 0, 0, 0, .03f, 1.1f, 2.1f, .4f, 0, -.32f });
    private static readonly SKColorFilter PartLift = SKColorFilter.CreateColorMatrix(new float[]
        { 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 1.1f, 2.1f, .4f, 0, -.32f });

    private void MoveInstrument(Artwork art, SKRect part, string key, float load, bool rotate, MovingPart? moving = null)
    {
        float phase = Phase.Of(key + ":mechanism", time, .39f + .54f * load);
        float swing = MathF.Sin(MathF.Tau * phase);
        using var restore = new SKAutoCanvasRestore(canvas);
        var hub = moving is { PX: >= 0 } m ? art.Box(m.PX, m.PY, m.PX, m.PY).Location : new SKPoint(part.MidX, part.MidY);
        float angle = swing * (9 + 13 * load) * (moving is { Cut: true } ? .55f : 1);
        if (rotate && moving is { Cut: true })
        {
            // the part at rest is covered with the dark backdrop, then drawn again turned about its hub
            canvas.ClipRect(SKRect.Inflate(part, part.Width * .35f, part.Height * .35f));
            using (new SKAutoCanvasRestore(canvas))
            {
                canvas.ClipRect(part);
                using var erase = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium, ColorFilter = PartErase };
                canvas.DrawImage(art.Image, art.Region, erase);
            }
            canvas.RotateDegrees(angle, hub.X, hub.Y);
            canvas.ClipRect(part, antialias: true);
            using var lift = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium, ColorFilter = PartLift };
            canvas.DrawImage(art.Image, art.Region, lift);
            return;
        }
        if (moving is { Reach: > 0 } r)
        {
            using var reach = new SKPath();
            reach.AddCircle(hub.X, hub.Y, r.Reach * art.Region.Height);
            canvas.ClipPath(reach, antialias: true);
        }
        else
        {
            using var outline = new SKRoundRect(part, 2, 2);
            canvas.ClipRoundRect(outline, antialias: true);
        }
        if (rotate) canvas.RotateDegrees(angle, hub.X, hub.Y);
        else canvas.Translate(Math.Min(part.Width * .15f, 5 + 8 * load) * swing, 0);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium };
        canvas.DrawImage(art.Image, art.Region, paint);
    }

    private void SpinInstrument(Artwork art, SKRect part, string key, float load, bool reverse)
    {
        float radius = Math.Min(part.Width, part.Height) * .48f;
        if (radius < 3) return;
        var pivot = new SKPoint(part.MidX, part.MidY);
        var bounds = SKRect.Create(pivot.X - radius, pivot.Y - radius, radius * 2, radius * 2);
        float angle = Fraction(Phase.Of(key + ":rotor", time, .28f + 1.04f * load)) * 360;
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(bounds);
        canvas.SaveLayer(bounds, null);
        using (var spin = new SKAutoCanvasRestore(canvas))
        {
            canvas.RotateDegrees(reverse ? -angle : angle, pivot.X, pivot.Y);
            using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High };
            canvas.DrawImage(art.Image, art.Region, paint);
        }
        using var feather = SKShader.CreateRadialGradient(pivot, radius,
            [SKColors.White, SKColors.White, SKColors.Transparent], [0, .88f, 1], SKShaderTileMode.Clamp);
        using var alpha = new SKPaint { Shader = feather, IsAntialias = true, BlendMode = SKBlendMode.DstIn };
        canvas.DrawRect(bounds, alpha);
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

    private void InstrumentPulse(Artwork art, string key, SKColor tint, float load, bool reverse, bool paired, SKRect? window = null)
    {
        float phase = Fraction(Phase.Of(key + ":pulse", time, .38f + .71f * load));
        float width = art.Region.Width;
        float x = art.Region.Left + (reverse ? 1 - phase : phase) * width;
        float radius = Math.Min(.22f * width, Math.Max(.12f * width, art.Region.Height * .72f));
        var lane = window ?? (paired
            ? reverse ? art.Box(0,.51f,1,1) : art.Box(0,0,1,.49f)
            : art.Region);
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(lane, antialias: true);
        using var composite = new SKPaint { BlendMode = SKBlendMode.Screen };
        using var mask = new SKPaint { BlendMode = SKBlendMode.DstIn, FilterQuality = SKFilterQuality.Low };
        canvas.SaveLayer(lane, composite);
        using var shader = SKShader.CreateLinearGradient(new(x - radius, 0), new(x + radius, 0),
            [tint.WithAlpha(0), tint.WithAlpha((byte)(151 + 98 * load)), tint.WithAlpha(0)],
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
