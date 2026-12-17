using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private SKImage BankPlateImage(string part)
    {
        string folder = design.Id["glassworks-".Length..];
        bool mount = design.IsCoolantHardware() && part != "core";
        string key = $"real/{folder}/{part}.png";
        // the metal picked under Colours (Auto keeps the plates as they were made)
        string metal = settings.LabMetal is "brass" or "copper" or "black" ? settings.LabMetal : "";
        if (metal == "") return Images.GetOrAdd(key, mount ? LoadMountedBankPlate : LoadArtwork);
        return Images.GetOrAdd(key + "|" + metal, _ => Metalise(mount ? LoadMountedBankPlate(key) : LoadArtwork(key), metal));
    }

    /// <summary>The grey metal of a plate in brass, copper or black chrome. Coloured parts (coolant, copper, LEDs,
    /// lettering) keep their colour: only pixels with little colour are tinted, by how grey they are.</summary>
    private static SKImage Metalise(SKImage image, string metal)
    {
        using var bitmap = SKBitmap.FromImage(image);
        var pixels = bitmap.Pixels;
        (float r, float g, float b) gain = metal switch { "brass" => (1.18f, .78f, .42f), "copper" => (1.22f, .66f, .40f), _ => (.56f, .52f, .52f) };
        bool black = metal == "black";
        for (int i = 0; i < pixels.Length; i++)
        {
            var c = pixels[i];
            int max = Math.Max(c.Red, Math.Max(c.Green, c.Blue)), min = Math.Min(c.Red, Math.Min(c.Green, c.Blue));
            if (max < 12) continue;
            float grey = Math.Clamp(1 - (max - min) / (float)max / .28f, 0, 1);
            if (grey <= 0) continue;
            float lum = (c.Red + c.Green + c.Blue) / 3f, k = black ? .9f : 1.05f, shine = black ? Math.Max(lum - 200, 0) * 1.1f : 0;
            byte Tint(byte v, float g) => (byte)Math.Clamp(v * (1 - grey) + (lum * g * k + shine) * grey, 0, 255);
            pixels[i] = new SKColor(Tint(c.Red, gain.r), Tint(c.Green, gain.g), Tint(c.Blue, gain.b), c.Alpha);
        }
        bitmap.Pixels = pixels;
        image.Dispose();
        return SKImage.FromBitmap(bitmap);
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
