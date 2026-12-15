using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    // Share of a plate's height kept free below it for its reflection on the black floor.
    private const float BankReflection = .26f;

    private SKImage BankPlateImage(string part)
    {
        string folder = design.Id["glassworks-".Length..];
        bool mount = design.IsCoolantHardware() && part != "core";
        return Images.GetOrAdd($"real/{folder}/{part}.png", mount ? LoadMountedBankPlate : LoadArtwork);
    }

    /// <summary>Panel heights for the vertical Coolant sidebar, fitted to each plate's own shape so the
    /// flat NVMe and network plates get flat panels and the tall CPU/GPU plates get the room.</summary>
    private float[] CoolantFractions(float width, float available)
    {
        bool rail = design.IsCoolantHardware();
        float well = width - 18 + (rail ? 6 : 0);
        const float chrome = 28 + 8 + 6; // header, bottom inset, breathing room
        string[] parts = ["cpu", "", "gpu", "drive", "network"];
        var need = new float[5];
        for (int i = 0; i < 5; i++)
        {
            if (i == 1) continue;
            var image = BankPlateImage(parts[i]);
            float art = well * image.Height / image.Width;
            need[i] = chrome + art * (1 + (rail ? .12f : BankReflection));
        }
        // Core tubes are as tall as their width allows (16 in a row); more height would stay empty.
        var core = BankPlateImage("core");
        float cell = Math.Min(82f, (width - 18) / Math.Max(1, live.Cores.Count)) * .92f;
        need[1] = Math.Max(available * .11f, 30 + 15 + 4 + cell * core.Height / core.Width);
        float total = need.Sum();
        if (total > available)
        {
            // Not enough height: every plate shrinks by the same factor, the cores keep their row.
            float scale = (available - need[1]) / (total - need[1]);
            for (int i = 0; i < 5; i++) if (i != 1) need[i] *= scale;
        }
        else
        {
            // Spare height goes to the four plates, where it becomes reflection and breathing room.
            float spare = available - total;
            for (int i = 0; i < 5; i++) if (i != 1) need[i] += spare / 4;
        }
        return need.Select(n => n / available).ToArray();
    }

    /// <summary>A faint mirror image of the plate on the black floor below it.</summary>
    private void BankReflectionOf(SKImage image, SKRect target, SKRect well)
    {
        float height = Math.Min(target.Height * BankReflection, well.Bottom - target.Bottom);
        if (height < 4) return;
        var floor = B(target.Left, target.Bottom, target.Right, target.Bottom + height);
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(floor);
        canvas.SaveLayer(floor, null);
        using (new SKAutoCanvasRestore(canvas))
        {
            canvas.Scale(1, -1, 0, target.Bottom);
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium, ColorFilter = BackdropToBlack };
            canvas.DrawImage(image, target, paint);
        }
        using var fade = new SKPaint { BlendMode = SKBlendMode.DstIn };
        fade.Shader = SKShader.CreateLinearGradient(new SKPoint(0, floor.Top), new SKPoint(0, floor.Bottom),
            [SKColors.Black.WithAlpha(74), SKColors.Black.WithAlpha(0)], [0f, 1f], SKShaderTileMode.Clamp);
        canvas.DrawRect(floor, fade);
        FeatherEdges(floor, Math.Min(floor.Width * .07f, 14));
    }

    /// <summary>Light vapour rising from the processor plates; it thickens with heat and load.</summary>
    private void BankMist(SKRect plate, SKRect well, float heat, float load)
    {
        if (!Moving || plate.Width < 40) return;
        float amount = Math.Clamp(.18f + .45f * load + .9f * heat, 0, 1);
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(B(well.Left, well.Top, well.Right, plate.Bottom));
        var warm = Palette.Mix(new SKColor(196, 226, 236), BankHot, heat);
        for (int i = 0; i < 7; i++)
        {
            float phase = Fraction(Phase.Of($"{design.Id}:mist:{i}", time, .05f + .06f * amount) + i * .37f);
            float x = plate.Left + plate.Width * (.12f + .76f * Fraction(i * .618f + .11f));
            x += MathF.Sin((phase + i) * 6.283f) * plate.Width * .03f;
            float y = plate.Top + plate.Height * (.55f - .75f * phase);
            float radius = plate.Width * (.07f + .09f * phase);
            byte alpha = (byte)(46 * amount * MathF.Sin(MathF.PI * phase));
            if (alpha < 2) continue;
            using var shader = SKShader.CreateRadialGradient(new SKPoint(x, y), radius,
                [warm.WithAlpha(alpha), warm.WithAlpha(0)], [0f, 1f], SKShaderTileMode.Clamp);
            using var paint = new SKPaint { Shader = shader, BlendMode = SKBlendMode.Screen };
            canvas.DrawCircle(x, y, radius, paint);
        }
    }
}
