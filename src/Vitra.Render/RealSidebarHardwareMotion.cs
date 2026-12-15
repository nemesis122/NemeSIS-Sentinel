using System.Collections.Concurrent;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    // The coolant mask clips these moving reflections to the glass channels.
    private void DrawMaskedCurrents(SKRect art, SKColor tint, float activity, string part)
    {
        float phase = Phase.Of($"glassworks-current:{Variant}:{part}", time, .50f + .62f * activity);
        var light = Palette.Mix(tint, SKColors.White, .66);
        using var bands = new SKPath();
        float margin = 16;
        for (int band = 0; band < 4; band++)
        {
            float offset = Fraction(phase + band / 4f);
            float center = art.Left + offset * (art.Width + margin * 2) - margin;
            for (int row = 0; row <= 20; row++)
            {
                float v = row / 20f;
                float x = center + MathF.Sin(MathF.Tau * (v * 1.24f - phase * .64f + band * .17f)) *
                    Math.Min(13, art.Width * .053f) * (.82f + .18f * activity);
                float y = art.Top + v * art.Height;
                if (row == 0) bands.MoveTo(x, y);
                else bands.LineTo(x, y);
            }
        }
        Line(bands, light, EnhancedLegacy ? 6f : 4.5f, (EnhancedLegacy ? .44f : .30f) + activity * .08f, SKBlendMode.SrcOver);
        Line(bands, light, EnhancedLegacy ? 1.65f : 1.2f, (EnhancedLegacy ? .83f : .72f) + activity * .12f, SKBlendMode.SrcOver);
    }

    private sealed record HardwareMask(SKImage Water, SKImage Traces, bool HasWater);
    private static readonly ConcurrentDictionary<(int Variant, string Part), HardwareMask> HardwareMasks = new();
    private static readonly SKColorFilter AmbientMaskGain = SKColorFilter.CreateColorMatrix(
        [1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 2.2f, 0]);

    private void HardwareEffects(string part, SKRect art)
    {
        if (art.Width < 15 || art.Height < 10) return;
        bool cpu = part == "cpu", processor = cpu || part == "gpu";
        float heat = processor ? HeatLevel(cpu ? visual.Cpu?.Temp : visual.Gpu?.Temp) : 0;
        if (!Moving && heat <= 0) return;

        var mask = HardwareMasks.GetOrAdd((Variant, part),
            key => CreateHardwareMask(ConceptImage(key.Variant), ComponentLayout.Art(key.Part)));
        if (Moving && EnhancedLegacy && design.Id == "glassworks-heatpipe-bridge" && part is "cpu" or "gpu" or "drive")
            HeatpipeHighlights(part, art, heat);
        if (processor)
        {
            var tint = Liquid(heat, Water);
            if (heat > 0 && mask.HasWater)
            {
                using var tintPaint = new SKPaint { BlendMode = SKBlendMode.Color };
                using var state = new SKAutoCanvasRestore(canvas);
                canvas.SaveLayer(art, tintPaint);
                tintPaint.BlendMode = SKBlendMode.SrcOver;
                tintPaint.Color = tint.WithAlpha((byte)(55 + heat * 182));
                canvas.DrawRect(art, tintPaint);
                ApplyHardwareMask(mask.Water, art);
            }

            if (!Moving) return;
            float activity = ProcessorActivity(!cpu);
            if (!cpu) DrawHardwareFans(art, activity);
            HardwarePulse(art, mask.Traces, part, tint, activity, false, 0, 1, idle: true);
            if (mask.HasWater)
            {
                using var state = new SKAutoCanvasRestore(canvas);
                canvas.SaveLayer(art, null);
                if (settings.FxSlosh) DrawMaskedCurrents(art, tint, activity, part);
                VesselBubbles(art, tint, activity, 68);
                ApplyHardwareMask(mask.Water, art);
            }
            return;
        }

        float inbound, outbound;
        if (part == "drive")
        {
            var disk = visual.Drives.FirstOrDefault();
            inbound = ToFull(disk?.ReadFill ?? 0);
            outbound = ToFull(disk?.WriteFill ?? 0);
        }
        else
        {
            var net = visual.Net;
            inbound = NetworkLevel(net?.DownBytesPerSecond, net?.LinkBitsPerSecond, net?.DownFill ?? 0);
            outbound = NetworkLevel(net?.UpBytesPerSecond, net?.LinkBitsPerSecond, net?.UpFill ?? 0);
        }
        if (settings.FxSlosh)
        {
            using var state = new SKAutoCanvasRestore(canvas);
            canvas.SaveLayer(art, null);
            var tint = mask.HasWater ? Water : Brass;
            float phase = time * (EnhancedLegacy ? .67f : .53f) + (part == "drive" ? .1f : .42f);
            var glimmer = Palette.Mix(tint, SKColors.White, .64);
            using var light = new SKPaint { Color = glimmer.WithAlpha((byte)(27 + 116 * Wave(phase))) };
            canvas.DrawRect(art, light);
            DrawMaskedCurrents(art, tint, Math.Max(inbound, outbound), part);
            ApplyHardwareMask(mask.Traces, art, AmbientMaskGain);
        }
        // a slow, faint pulse at rest, so an idle disk or link still looks alive
        HardwarePulse(art, mask.Traces, part + ":in", Teal, Math.Max(inbound, .07f), false, 0, .66f);
        HardwarePulse(art, mask.Traces, part + ":out", Brass, Math.Max(outbound, .04f), true, .34f, 1);
    }

    private static readonly (float X, float Y, float Radius)[][] ComponentFans =
    [
        [(296, 460, 44)], // Direct Die
        [(103, 459, 32), (298, 459, 32)], // Socket Latch
        [],
        [(294, 458, 41)], // Ceramic Package
        [],
        [(121.5f, 461.5f, 48.5f), (275, 462, 47.5f)], // Dual Fan Card
        [],
        [],
        [(298, 452, 42.5f)], // Reference Blower
        [],
        [],
        [(111, 448, 45)], // NVMe Heatsink
        [],
        [],
        [(309, 458, 37)], // Micro Fin
        [],
        [],
        [],
        [],
        [(310, 439, 44)] // Copper Bus
    ];

    private void DrawHardwareFans(SKRect art, float activity)
    {
        // These variants have circular, front-facing blades inside stationary rims.
        var fans = ComponentFans[Variant - Designs.FirstHardwareVariant];
        if (fans.Length == 0) return;

        using var restore = new SKAutoCanvasRestore(canvas);
        var sourceArt = ComponentLayout.Art("gpu");
        canvas.Translate(art.Left, art.Top);
        canvas.Scale(art.Width / sourceArt.Width, art.Height / sourceArt.Height);
        canvas.Translate(-sourceArt.Left, -sourceArt.Top);
        var image = ConceptImage(Variant);
        var source = ToHardwareSource(ReferenceCanvas, image);
        for (int i = 0; i < fans.Length; i++)
        {
            var (x, y, radius) = fans[i];
            TurnRotor(image, source, x, y, radius, activity, i == 0 ? "gpu-left" : "gpu-right", reverse: i == 1);
        }
    }

    private void HardwarePulse(SKRect art, SKImage mask, string key, SKColor tint, float activity,
        bool reverse, float from, float to, bool idle = false)
    {
        bool ambient = EnhancedLegacy && !idle && activity <= .0001f;
        if (!ambient && !idle && activity <= .0001f) return;

        using var state = new SKAutoCanvasRestore(canvas);
        using var glow = new SKPaint { BlendMode = SKBlendMode.Screen };
        canvas.SaveLayer(art, glow);
        glow.BlendMode = SKBlendMode.SrcOver;
        var lane = B(art.Left, art.Top + from * art.Height, art.Right, art.Top + to * art.Height);
        float speed = ambient ? .40f : idle ? .49f + .79f * activity : .32f + .96f * activity;
        float phase = Phase.Of($"glassworks-hardware:{Variant}:{key}", time, speed);
        float radius = art.Width * (.068f + activity * .063f);
        float signal = MathF.Sqrt(activity);
        float direction = reverse ? -1 : 1;
        for (int pulse = 0; pulse < 4; pulse++)
        {
            float weight = Unit((ambient ? 2.25f : idle ? 2.55f : .96f) + signal * (idle ? 1.25f : 3.2f) - pulse);
            if (weight <= .01f) break;
            byte alpha = (byte)((ambient ? 119 : idle ? 122 + activity * 88 + (EnhancedLegacy ? 28 : 0) : 75 + signal * 165) * weight);
            float x = art.Left - radius + (art.Width + radius * 2) * Fraction(direction * phase + pulse * .25f);
            using var light = SKShader.CreateLinearGradient(
                new SKPoint(x - radius, 0), new SKPoint(x + radius, 0),
                [SKColors.Transparent, tint.WithAlpha((byte)(alpha * .44f)),
                    Palette.Mix(tint, SKColors.White, .41).WithAlpha(alpha), SKColors.Transparent],
                [0, .28f, .52f, 1], SKShaderTileMode.Clamp);
            glow.Shader = light;
            canvas.DrawRect(lane, glow);
        }
        glow.Shader = null;
        ApplyHardwareMask(mask, art);
    }

    private void ApplyHardwareMask(SKImage mask, SKRect art, SKColorFilter? filter = null)
    {
        using var paint = new SKPaint { BlendMode = SKBlendMode.DstIn, FilterQuality = SKFilterQuality.Medium, ColorFilter = filter };
        canvas.DrawImage(mask, art, paint);
    }

    private static HardwareMask CreateHardwareMask(SKImage image, SKRect part)
    {
        const int width = 300;
        int height = Math.Max(1, (int)MathF.Ceiling(width * part.Height / part.Width));
        using var sample = new SKBitmap(width, height);
        using (var sampler = new SKCanvas(sample))
        using (var filter = new SKPaint { FilterQuality = SKFilterQuality.High })
            sampler.DrawImage(image, ToHardwareSource(part, image), SKRect.Create(width, height), filter);

        var pixels = sample.Pixels;
        var water = new SKColor[pixels.Length];
        var traces = new SKColor[pixels.Length];
        int waterPixels = 0;
        for (int i = 0; i < pixels.Length; i++)
        {
            var p = pixels[i];
            float bright = Unit((Math.Max(p.Blue, p.Green) - 32) / 128f);
            float cyan = Unit((Math.Min(p.Blue, p.Green) - p.Red - 16) / 92f) *
                Unit((p.Blue - p.Green + 21) / 44f) * bright;
            float copper = Unit((p.Red - p.Blue - 38) / 135f) *
                Unit((p.Green - p.Blue - 13) / 86f) * Unit((p.Red - 65) / 137f);
            if (cyan > .14f) waterPixels++;
            water[i] = SKColors.White.WithAlpha((byte)(255 * cyan));
            traces[i] = SKColors.White.WithAlpha((byte)(255 * Math.Max(cyan, copper * .63f)));
        }
        return new HardwareMask(ImageFrom(water), ImageFrom(traces), waterPixels > Math.Max(18, pixels.Length / 500));

        SKImage ImageFrom(SKColor[] colors)
        {
            using var bitmap = new SKBitmap(width, height);
            bitmap.Pixels = colors;
            bitmap.SetImmutable();
            return SKImage.FromBitmap(bitmap);
        }
    }
}
