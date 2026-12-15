using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private void DrawReferenceVesselBubbles(string part)
    {
        if (!Moving) return;
        bool cpu = part == "cpu";
        float activity = ProcessorActivity(!cpu);
        var cold = Liquid(HeatLevel(cpu ? visual.Cpu?.Temp : visual.Gpu?.Temp), Water);
        void Vessel(float l, float t, float r, float b, SKColor tint, int count)
        {
            var liquid = B(l, t, r, b);
            if (cpu && Variant is 1 or 2 or 5 or 7 or 10 or 13)
                DrawWaterline(liquid, tint, activity);
            VesselBubbles(liquid, tint, activity, count);
        }
        void Cool(float l, float t, float r, float b, int count) => Vessel(l, t, r, b, cold, count);
        void Warm(float l, float t, float r, float b, int count) => Vessel(l, t, r, b, Brass, count);
        switch (Variant, part)
        {
            case (1, "cpu"): Cool(68, 151, 130, 189, 15); Warm(252, 161, 311, 189, 14); break;
            case (2, "cpu"): Cool(36, 151, 74, 193, 16); Warm(306, 152, 343, 193, 14); break;
            case (5, "cpu"): Cool(137, 126, 176, 167, 15); Warm(204, 130, 244, 166, 14); break;
            case (5, "gpu"): Cool(88, 354, 147, 384, 12); break;
            case (6, "cpu"): Cool(150, 96, 210, 148, 16); break;
            case (7, "cpu"): Cool(57, 133, 106, 176, 15); Warm(279, 137, 326, 177, 14); break;
            case (8, "cpu"): Cool(129, 104, 174, 149, 14); break;
            case (10, "cpu"): Cool(78, 175, 141, 209, 15); Warm(242, 181, 300, 210, 14); break;
            case (11, "cpu"): Cool(163, 178, 220, 230, 28); break;
            case (12, "gpu"): Cool(195, 407, 331, 449, 19); break;
            case (13, "cpu"): Warm(65, 176, 122, 222, 16); Warm(163, 169, 215, 221, 15); Warm(267, 176, 318, 221, 16); break;
            case (13, "gpu"): Cool(96, 480, 286, 508, 22); break;
            case (16, "gpu"): Cool(81, 431, 121, 459, 11); Cool(259, 431, 291, 459, 10); break;
            case (20, "gpu"): Cool(42, 456, 109, 488, 15); Warm(253, 460, 327, 489, 15); break;
        }
    }

    private void VesselBubbles(SKRect liquid, SKColor tint, float activity, int count)
    {
        if (!Moving || !settings.SmartEffects || !settings.SmartBubbles || liquid.Width < 12 || liquid.Height < 7 ||
            canvas.QuickReject(liquid)) return;
        float maxRadius = Math.Min(liquid.Width * .078f, Math.Min(liquid.Height * .24f, 4.6f));
        bool boost = EnhancedCoolant || EnhancedLegacy || Instrument;
        if (boost)
        {
            count = (int)Math.Min(104, Math.Max(count + 4, count * 1.55f));
            maxRadius = Math.Min(5.8f, maxRadius * 1.19f);
        }
        var shine = Palette.Mix(tint, SKColors.White, .72);
        float progress = Phase.Of($"bubbles:{Variant}:{liquid.Left:0}:{liquid.Bottom:0}", time, .43f + .49f * activity + (boost ? .08f : 0));
        using var outline = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .64f };
        using var glint = new SKPaint { IsAntialias = true };
        using var clip = new SKRoundRect(liquid, Math.Min(7,liquid.Width*.12f), Math.Min(7,liquid.Height*.12f));
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRoundRect(clip, antialias: true);
        for (int i = 0; i < count; i++)
        {
            float seed = Fraction(.618034f * (i + 1) + liquid.Left * .0037f);
            float phase = Fraction(progress * (.73f + seed * .54f) + i * .3647f);
            float y = liquid.Bottom - (liquid.Height + maxRadius * 2) * phase + maxRadius;
            float drift = MathF.Sin(time * 2.3f + i * 1.49f + phase * 7) * maxRadius;
            float x = liquid.Left + maxRadius + seed * (liquid.Width - maxRadius * 2) + drift;
            float radius = maxRadius * (.40f + .55f * Fraction(seed * 11.9f));
            float edge = Unit(Math.Min(phase * 9, (1 - phase) * 8)) * Unit(1.06f + activity * .73f - i / (float)count);
            outline.Color = shine.WithAlpha((byte)(edge * 218));
            canvas.DrawCircle(x, y, radius, outline);
            glint.Color = SKColors.White.WithAlpha((byte)(edge * 164));
            canvas.DrawCircle(x - radius * .34f, y - radius * .43f, Math.Max(.34f, radius * .25f), glint);
        }
    }

    private void DrawWaterline(SKRect liquid, SKColor tint, float activity)
    {
        if (!Moving || !settings.FxSlosh || liquid.Width < 20 || canvas.QuickReject(liquid)) return;
        float phase = WaterPhase(liquid, activity);
        float height = WaveHeight(liquid, activity) * (EnhancedLegacy ? 1.29f : 1);
        using var wave = new SKPath();
        TraceWaterline(wave, liquid, phase, height);
        PaintWaterline(wave, tint, height);
    }

    private float WaterPhase(SKRect liquid, float activity) =>
        Phase.Of($"waterline:{Variant}:{liquid.Left:0}:{liquid.Bottom:0}", time, .49f + .49f * activity);

    private static float WaveHeight(SKRect liquid, float activity) =>
        Math.Min(9.0f, Math.Min(liquid.Width * .105f, liquid.Height * .18f)) * (.82f + .18f * activity);

    private static void TraceWaterline(SKPath wave, SKRect liquid, float phase, float height)
    {
        for (int i = 0; i <= 20; i++)
        {
            float x = i / 20f;
            float y = liquid.Top + height * (.76f * MathF.Sin(MathF.Tau * (x * 1.16f - phase)) +
                .19f * MathF.Sin(MathF.Tau * (x * 2.35f + phase * .82f)));
            if (i == 0) wave.MoveTo(liquid.Left, y);
            else wave.LineTo(liquid.Left + x * liquid.Width, y);
        }
    }

    private void PaintWaterline(SKPath wave, SKColor tint, float height)
    {
        Line(wave, Palette.Mix(tint, SKColors.White, .34), 2.1f + height * .42f, .36f, SKBlendMode.Screen);
        Line(wave, Palette.Mix(tint, SKColors.White, .77), 1.1f, .83f, SKBlendMode.Screen);
    }

    private void ChannelBubbles(SKPathMeasure measure, float phase, float activity, SKColor tint)
    {
        float length = measure.Length;
        if (length < 15) return;
        using var rim = new SKPaint { Style = SKPaintStyle.Stroke, IsAntialias = true, StrokeWidth = .59f };
        using var highlight = new SKPaint { IsAntialias = true };
        var shine = Palette.Mix(tint, SKColors.White, .68);
        for (int i = 0; i < 13; i++)
        {
            float u = Fraction(phase * (.76f + i % 3 * .1f) + i * .618f);
            if (!measure.GetPositionAndTangent(length * u, out var p, out var tangent)) continue;
            float offset = MathF.Sin(i * 2.4f + phase * 2 + u * 6) * 1.1f;
            p = new SKPoint(p.X - tangent.Y * offset, p.Y + tangent.X * offset);
            float visible = Unit(Math.Min(u * 10, (1 - u) * 10)) * Unit(1.02f + activity * .68f - i / 13f);
            float radius = .84f + (i % 4) * .24f;
            rim.Color = shine.WithAlpha((byte)(visible * 215));
            highlight.Color = SKColors.White.WithAlpha((byte)(visible * 164));
            canvas.DrawCircle(p, radius, rim);
            canvas.DrawCircle(p.X - radius * .32f, p.Y - radius * .4f, .29f, highlight);
        }
    }
}
