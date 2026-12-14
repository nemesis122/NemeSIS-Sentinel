using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private static readonly (int X, int Width)[] CascadeNozzles =
        [(222, 108), (336, 57), (455, 100), (583, 52), (688, 84)];

    // Uses the same photographed water texture, nozzle positions, flow curves and particle
    // timings as the Cascade Gate preview. Coordinates are native to the 887 × 1774 plate.
    private void DrawCascadeWater(SKImage texture, float activity)
    {
        float flow = .30f + Unit(activity) * .70f;
        float phaseTime = Moving ? Phase.Of("glassworks-cascade", time, .82f + .51f * flow) : 0;
        var well = B(149, 270, 749, 462);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Medium };
        using (var gradient = SKShader.CreateLinearGradient(new SKPoint(149, 270), new SKPoint(149, 462),
            [new SKColor(15, 24, 28), new SKColor(7, 13, 17)], [0f, 1f], SKShaderTileMode.Clamp))
        {
            paint.Shader = gradient;
            canvas.DrawRect(well, paint);
            paint.Shader = null;
        }
        for (int x = 152; x < 747; x += 13)
        {
            paint.Color = new SKColor(14, 24, 28);
            canvas.DrawRect(x, 271, 7, 190, paint);
            paint.Color = new SKColor(53, 91, 105);
            canvas.DrawLine(x, 275, x, 454, paint);
        }

        canvas.Save();
        canvas.ClipRect(B(150, 254, 746, 474));
        for (int jet = 0; jet < CascadeNozzles.Length; jet++)
        {
            var (center, width) = CascadeNozzles[jet];
            float stagger = jet == 2 ? 0 : .11f + (jet % 2) * .13f;
            float amount = Unit((flow - stagger) / (1 - stagger));
            if (amount <= .015f) continue;

            paint.Color = SKColors.White.WithAlpha((byte)((.5f + amount * .5f) * 255));
            for (int y = 256; y < 466; y += 7)
            {
                float fall = (y - 256) / 210f;
                float phase = phaseTime * 7.5f - fall * 4.1f + jet * 1.7f;
                float wobble = MathF.Sin(phase) * (2 + fall * 4) + MathF.Sin(phase * 1.65f) * 2;
                float neck = .68f + .32f * MathF.Exp(-fall * 5) + .19f * fall;
                float w = Math.Max(2, width * neck * (.10f + amount * .99f));
                float scroll = Fraction(fall - phaseTime * .87f + jet * .07f) * 149;
                var strip = B(center - width / 2, 280 + scroll, center + width / 2, 288 + scroll);
                canvas.DrawImage(texture, strip, B(center + wobble - w / 2, y, center + wobble + w / 2, Math.Min(466, y + 8)), paint);
            }

            for (int k = 0; k < 31; k++)
            {
                float speed = .62f + (k % 9) * .049f;
                float fall = Fraction(phaseTime * speed + k * .6180339f + jet * .39f);
                float y = 266 + 196 * fall * fall;
                float x = center + MathF.Sin(k * 21.1f + jet) * width * amount * .43f
                    + MathF.Sin(fall * 22 + phaseTime * 8) * 4;
                paint.Color = new SKColor(209, 235, 241, (byte)(37 + 115 * Fraction(k * .37f + fall)));
                paint.StrokeWidth = .85f;
                canvas.DrawLine(x, y, x - 1.2f, y + 3 + fall * 11, paint);
            }

            int count = (int)(amount * 35) + 3;
            for (int k = 0; k < count; k++)
            {
                float age = Fraction(phaseTime * (1.7f + (k % 4) * .31f) + k * .43f + jet * .32f);
                float x = center + MathF.Sin(k * 28.7f) * (8 + age * (15 + amount * 23));
                float y = 461 - MathF.Sin(age * MathF.PI) * (5 + (k % 7) * amount * 3.6f) + age * 3;
                float r = 1 + (k % 4) * .56f;
                paint.Color = new SKColor(223, 246, 249, (byte)((1 - age) * (75 + 125 * amount)));
                canvas.DrawOval(x, y, r / 2, r * .71f, paint);
            }
        }
        canvas.Restore();

        DrawWaterline(B(157, 481, 744, 527), new SKColor(162, 217, 228), flow);
        if (!Moving || !settings.SmartEffects || !settings.SmartBubbles) return;
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = 1.25f;
        for (int k = 0; k < 88; k++)
        {
            float phase = Fraction(phaseTime * (.45f + k % 7 * .08f) + k * .61803f);
            float x = 150 + k * 143 % 593 + MathF.Sin(phase * MathF.Tau + k) * 5;
            float y = 533 - phase * (43 + k % 11);
            float r = 1.2f + k % 5 * .54f;
            paint.Color = new SKColor(130, 230, 239, (byte)((1 - phase) * (78 + flow * 62)));
            canvas.DrawCircle(x, y, r / 2, paint);
        }
    }

    private static float Fraction(float value) => value - MathF.Floor(value);
}
