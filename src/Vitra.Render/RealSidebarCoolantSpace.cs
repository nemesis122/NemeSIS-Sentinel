using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private SKImage BankPlateImage(string part)
    {
        string folder = design.Id["glassworks-".Length..];
        bool mount = design.IsCoolantHardware() && part != "core";
        return Images.GetOrAdd($"real/{folder}/{part}.png", mount ? LoadMountedBankPlate : LoadArtwork);
    }

    /// <summary>Vapour rising from the processor plates; clearly visible, thicker and warmer with load and heat.</summary>
    private void BankMist(SKRect plate, SKRect well, float heat, float load)
    {
        if (!Moving || plate.Width < 40) return;
        float amount = Math.Clamp(.35f + .4f * load + .8f * heat, 0, 1);
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(well);
        var cold = new SKColor(205, 232, 240);
        var colour = Palette.Mix(cold, new SKColor(255, 150, 70), heat);
        for (int i = 0; i < 12; i++)
        {
            float phase = Fraction(Phase.Of($"{design.Id}:mist:{i}", time, .06f + .08f * amount) + i * .29f);
            float x = plate.Left + plate.Width * (.10f + .80f * Fraction(i * .618f + .07f));
            x += MathF.Sin((phase * 2 + i) * 3.1416f) * plate.Width * .045f;
            float y = plate.Top + plate.Height * (.45f - .65f * phase);
            float radius = plate.Width * (.06f + .11f * phase);
            byte alpha = (byte)(105 * amount * MathF.Sin(MathF.PI * phase));
            if (alpha < 3) continue;
            using var shader = SKShader.CreateRadialGradient(new SKPoint(x, y), radius,
                [colour.WithAlpha(alpha), colour.WithAlpha((byte)(alpha / 3)), colour.WithAlpha(0)], [0f, .5f, 1f], SKShaderTileMode.Clamp);
            using var paint = new SKPaint { Shader = shader, BlendMode = SKBlendMode.Screen };
            canvas.DrawCircle(x, y, radius, paint);
        }
    }
}
