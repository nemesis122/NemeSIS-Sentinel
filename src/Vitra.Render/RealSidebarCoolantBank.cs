using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private bool CoolantBank => design.Id == Designs.CoolantBank || design.Family == Designs.GlassworksCoolant;

    // Pixel bounds inside the five cropped plates. Each window excludes the hardware rim
    // and is transformed together with its plate in both sidebar and horizontal layouts.
    private static readonly SKRect BankCpuCold = new(41, 141, 225, 357);
    private static readonly SKRect BankCpuWarm = new(426, 146, 609, 357);
    private static readonly SKRect BankCore = new(7, 29, 32, 148);
    private static readonly SKRect BankGpu = new(116, 40, 575, 184);
    private static readonly SKRect BankDrive = new(133, 34, 460, 127);
    private static readonly SKRect BankDownload = new(99, 43, 255, 143);
    private static readonly SKRect BankUpload = new(387, 43, 551, 143);
    private static readonly BankLayout OriginalBank = new([BankCpuCold, BankCpuWarm], [BankCore],
        [BankGpu], [BankDrive], [BankDownload, BankUpload]);
    private static readonly SKColor BankBlue = new(19, 182, 226);
    private static readonly SKColor BankAmber = new(243, 151, 24);
    private BankLayout BankParts => BankLayouts.GetValueOrDefault(design.Id, OriginalBank);

    private void DrawBankProcessor(SKRect well, bool gpu, float load, double? temperature)
    {
        var art = PaintBankPlate(gpu ? "gpu" : "cpu", well);
        float heat = HeatLevel(temperature);
        try { DrawBankProcessorTanks(art, gpu, load, heat); LivingPart(art, gpu ? "gpu" : "cpu", load, 0, heat); }
        finally { BankMist(art.Region, well, BankHeat(heat), load); }
    }

    private void DrawBankProcessorTanks(Artwork art, bool gpu, float load, float heat)
    {
        if (gpu)
        {
            var tanks = BankParts.Gpu;
            for (int i = 0; i < tanks.Length; i++)
            {
                var cold = i == 1 && design.Id is "glassworks-coolant-reservoir-rack" or "glassworks-coolant-manifold-grid"
                    ? BankAmber : BankBlue;
                BankVessel(art, tanks[i], .43f + .19f * load, load, BankTemperature(cold, heat), $"gpu-{i}",
                    referenceSurface: BankSurface("gpu", i), glow: BankHeat(heat));
            }
            return;
        }

        var cpuTanks = BankParts.Cpu;
        for (int i = 0; i < cpuTanks.Length; i++)
        {
            bool warm = cpuTanks.Length > 1 && i == cpuTanks.Length - 1;
            float fill = warm ? .31f + .32f * load : .48f + .17f * heat;
            BankVessel(art, cpuTanks[i], fill, load, BankTemperature(warm ? BankAmber : BankBlue, heat), $"cpu-{i}",
                referenceSurface: BankSurface("cpu", i), glow: BankHeat(heat));
        }
    }

    // Hot coolant glows orange, like the Glassworks sidebars, instead of sinking to dark red.
    private static readonly SKColor BankHot = new(255, 118, 34);

    private float BankHeat(float heat) => settings.TempGradient ? Math.Max(Sweep, Unit((heat - .55f) / .36f)) : 0;

    private SKColor BankTemperature(SKColor cold, float heat) => Palette.Mix(cold, BankHot, BankHeat(heat));

    private void DrawBankCore(SKRect well, float load, int index)
    {
        var art = PaintBankPlate("core", well);
        // the cores warm with the processor like its tanks (blue to glowing orange); the sweep still runs them to red
        var colour = Palette.Mix(BankTemperature(BankBlue, HeatLevel(visual.Cpu?.Temp)), Palette.Red, Sweep);
        BankVessel(art, BankParts.Core[0], .11f + .77f * load, load, colour, $"core-{index}");
    }

    private void DrawBankStorage(SKRect well, float read, float write)
    {
        var art = PaintBankPlate("drive", well);
        float activity = Math.Max(read, write);
        var tanks = BankParts.Drive;
        for (int i = 0; i < tanks.Length; i++)
            BankVessel(art, tanks[i], .38f + .20f * activity, activity, BankBlue, $"drive-{i}",
                tanks.Length == 1 || i == 0 ? read : 0, tanks.Length == 1 || i == 1 ? write : 0,
                referenceSurface: BankSurface("drive", i));
        LivingPart(art, "drive", read, write, 0);
    }

    private void DrawBankNetwork(SKRect well, float down, float up)
    {
        var art = PaintBankPlate("network", well);
        var network = BankParts.Network;
        BankVessel(art, network[0], .37f + .37f * down, down, BankBlue, "down",
            referenceSurface: BankSurface("network", 0));
        BankVessel(art, network[1], .29f + .37f * up, up, BankAmber, "up",
            referenceSurface: BankSurface("network", 1));
        LivingPart(art, "network", down, up, 0);
    }

    private Artwork PaintBankPlate(string part, SKRect well)
    {
        bool mount = design.IsCoolantHardware() && part != "core";
        var image = BankPlateImage(part);
        // The mounting rail reads as a plinth in the tall side panels; in the flat top/bottom
        // tiles it would fill half the tile with grey, so there the plate simply sits centred.
        bool rail = mount && !settings.Horizontal;
        var region = well;
        if (rail) region.Inflate(3, 0);
        // Two network plates carry a wide black margin around a narrow object: there the object,
        // not the whole picture, is fitted to the panel width (measured spans, nothing guessed).
        var (from, to) = (design.Id, part) switch
        {
            ("glassworks-coolant-twin-columns", "network") => (.149f, .848f),
            ("glassworks-coolant-pressure-station", "network") => (.127f, .871f),
            _ => (0f, 1f)
        };
        bool zoom = to - from < 1;
        float span = zoom ? Math.Min(1, to - from + .04f) : 1;
        float scale = Math.Min(region.Width / (image.Width * span), region.Height / image.Height);
        // Mounted plates (11-13) are wide: fitted to the width they left the lower half of a tall panel empty.
        // In the side bar they fill the height instead, up to 1.35x the width, with the sides cut softly.
        if (rail)
        {
            scale = Math.Max(scale, Math.Min(region.Height * .9f / image.Height, region.Width * 1.35f / image.Width));
            if (image.Width * scale > region.Width) zoom = true;
        }
        float top = region.Top + (region.Height - image.Height * scale) * (rail ? .30f : .5f);
        float centre = zoom ? (from + to) / 2 : .5f;
        var target = SKRect.Create(region.MidX - image.Width * scale * centre, top,
            image.Width * scale, image.Height * scale);
        if (zoom) { canvas.Save(); canvas.ClipRect(well); }
        if (rail) DrawBankMount(region, target);
        // The photos carry their own dark studio backdrop. Crush it to black and soften the
        // outer edge so the hardware sits on the black panel instead of in a pasted-in picture.
        // Mounted plates (11-13) already arrive feathered.
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, ColorFilter = BackdropToBlack };
        using (new SKAutoCanvasRestore(canvas))
        {
            canvas.SaveLayer(target, null);
            canvas.DrawImage(image, target, paint);
            if (!mount) FeatherEdges(zoom ? SKRect.Intersect(target, well) : target,
                Math.Min(target.Width, target.Height) * (zoom ? .03f : .07f));
        }
        if (zoom) canvas.Restore();
        return new Artwork(image, target);
    }

    private static readonly SKColorFilter BackdropToBlack = SKColorFilter.CreateTable(BackdropTable());

    private static byte[] BackdropTable()
    {
        var table = new byte[256];
        for (int v = 0; v < 256; v++)
        {
            float t = Math.Clamp((v - 13) / 20f, 0, 1);
            table[v] = (byte)Math.Round(v * t * t * (3 - 2 * t));
        }
        return table;
    }

    private void FeatherEdges(SKRect box, float fade)
    {
        if (fade < 1) return;
        using var mask = new SKPaint { BlendMode = SKBlendMode.DstIn };
        var clear = SKColors.Transparent;
        var solid = SKColors.Black;
        mask.Shader = SKShader.CreateLinearGradient(new SKPoint(box.Left, 0), new SKPoint(box.Right, 0),
            [clear, solid, solid, clear], [0, fade / box.Width, 1 - fade / box.Width, 1], SKShaderTileMode.Clamp);
        canvas.DrawRect(box, mask);
        mask.Shader = SKShader.CreateLinearGradient(new SKPoint(0, box.Top), new SKPoint(0, box.Bottom),
            [clear, solid, solid, clear], [0, fade / box.Height, 1 - fade / box.Height, 1], SKShaderTileMode.Clamp);
        canvas.DrawRect(box, mask);
    }

    private static SKImage LoadMountedBankPlate(string key)
    {
        using var image = LoadArtwork(key);
        using var surface = SKSurface.Create(new SKImageInfo(image.Width, image.Height));
        var c = surface.Canvas;
        c.DrawImage(image, 0, 0);
        float right = image.Width, bottom = image.Height;
        float edge = Math.Min(right, bottom) * .075f;
        Feather(c, B(0, 0, edge, bottom), new(0, 0), new(edge, 0));
        Feather(c, B(right - edge, 0, right, bottom), new(right, 0), new(right - edge, 0));
        Feather(c, B(0, 0, right, edge), new(0, 0), new(0, edge));
        Feather(c, B(0, bottom - edge, right, bottom), new(0, bottom), new(0, bottom - edge));
        return surface.Snapshot();
    }

    private void DrawBankMount(SKRect well, SKRect art)
    {
        if (art.Height < 21 || art.Width < 70) return;
        float y = Math.Min(well.Bottom - 4, art.Bottom - Math.Max(1, art.Height * .053f));
        float left = well.Left - 3, right = well.Right + 3;
        using var paint = new SKPaint { IsAntialias = true };
        // Tie the lower cradle into both sides of the panel without filling in its black face.
        float foot = well.Bottom + 3;
        paint.Color = new SKColor(21, 18, 14);
        canvas.DrawRoundRect(B(left, y, left + 5, foot), 1.5f, 1.5f, paint);
        canvas.DrawRoundRect(B(right - 5, y, right, foot), 1.5f, 1.5f, paint);
        paint.Color = new SKColor(53, 42, 29);
        paint.StrokeWidth = .65f;
        canvas.DrawLine(left + 4, y + 2, left + 4, foot - 1, paint);
        canvas.DrawLine(right - 4, y + 2, right - 4, foot - 1, paint);

        using var metal = SKShader.CreateLinearGradient(new SKPoint(0, y - 3), new SKPoint(0, y + 5),
            [new SKColor(21, 18, 15), new SKColor(51, 40, 27), new SKColor(7, 7, 6)], [0f, .36f, 1f],
            SKShaderTileMode.Clamp);
        paint.Shader = metal;
        canvas.DrawRoundRect(B(left, y - 2, right, y + 4), 2, 2, paint);
        paint.Shader = null;
        foreach (float x in new[] { left + 3.5f, right - 3.5f })
        {
            paint.Color = new SKColor(100, 79, 53);
            canvas.DrawCircle(x, y + .4f, 1.28f, paint);
            paint.Color = new SKColor(14, 12, 10);
            canvas.DrawRect(x - .67f, y + .12f, 1.34f, .55f, paint);
        }
    }

    private void BankVessel(Artwork art, SKRect glass, float fill, float activity, SKColor tint, string key,
        float? read = null, float? write = null, float? referenceSurface = null, float glow = 0)
    {
        var window = art.Box(glass.Left / art.Image.Width, glass.Top / art.Image.Height,
            glass.Right / art.Image.Width, glass.Bottom / art.Image.Height);
        if (window.Width < 2 || window.Height < 3) return;
        if (referenceSurface is float surface)
        {
            AnimateBankPhotograph(art, window, surface, activity, tint, key, read, write, glow);
            return;
        }

        using var state = new SKAutoCanvasRestore(canvas);
        using var rounded = new SKRoundRect(window, Math.Min(3, window.Width * .16f), Math.Min(4, window.Height * .12f));
        canvas.ClipRoundRect(rounded, antialias: true);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High };

        // Stretch a bubble-free glass strip vertically, preserving the photo's horizontal
        // reflections while replacing the baked waterline and bubbles with live layers.
        var cleanGlass = new SKRect(glass.Left, glass.Top, glass.Right, glass.Top + 2);
        canvas.DrawImage(art.Image, cleanGlass, window, paint);
        float level = window.Bottom - window.Height * fill;
        var liquid = new SKRect(window.Left, level, window.Right, window.Bottom);
        float waveHeight = 0;
        if (Moving && settings.FxSlosh && window.Width >= 16)
            waveHeight = EnhancedCoolant
                ? Math.Min(7.5f, window.Height * (.085f + .090f * activity))
                : Math.Min(5, window.Height * (.035f + .075f * activity));
        float phase = waveHeight > 0 ? Phase.Of($"{design.Id}:wave:{key}", time, .34f + .58f * activity) : 0;
        using var waterline = new SKPath();
        TraceWaterline(waterline, liquid, phase, waveHeight);
        using (var waterState = new SKAutoCanvasRestore(canvas))
        {
            using var body = new SKPath(waterline);
            body.LineTo(window.Right, window.Bottom);
            body.LineTo(window.Left, window.Bottom);
            body.Close();
            canvas.ClipPath(body, antialias: true);
            using var water = SKShader.CreateLinearGradient(
                new SKPoint(0, level - waveHeight), new SKPoint(0, window.Bottom),
                [tint.WithAlpha(91), tint.WithAlpha(56), tint.WithAlpha(160)], [0, .52f, 1], SKShaderTileMode.Clamp);
            paint.Shader = water;
            canvas.DrawRect(window, paint);
            paint.Shader = null;

            if (read is float r && write is float w && Moving && settings.SmartEffects)
            {
                BankTransfer(liquid, r, BankBlue, "read", reverse: false);
                BankTransfer(liquid, w, BankAmber, "write", reverse: true);
            }
            VesselBubbles(liquid, tint, activity, window.Width > 30 ? 16 : 5);
        }

        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = Math.Clamp(window.Height * .030f, .7f, 1.7f);
        paint.Color = Palette.Mix(tint, SKColors.White, .52);
        canvas.DrawPath(waterline, paint);
    }

    private void AnimateBankPhotograph(Artwork art, SKRect glass, float surface, float activity, SKColor tint, string key,
        float? read, float? write, float glow = 0)
    {
        var liquid = new SKRect(glass.Left, glass.Top + glass.Height * surface, glass.Right, glass.Bottom);
        using var state = new SKAutoCanvasRestore(canvas);
        using var rounded = new SKRoundRect(glass, Math.Min(4, glass.Width * .10f), Math.Min(4, glass.Height * .10f));
        canvas.ClipRoundRect(rounded, antialias: true);

        if (EnhancedCoolant && Moving && settings.FxSlosh && glass.Width >= 16 && liquid.Height >= 6)
        {
            float phase = Phase.Of($"{design.Id}:bank-wave:{key}", time, .42f + .57f * activity);
            float amplitude = Math.Min(7.2f, Math.Min(glass.Height * .19f, liquid.Height * .43f)) * (.78f + .22f * activity);
            RefractCoolant(art, glass, liquid.Top, phase, amplitude);
        }
        // The reference plates contain beveled and tapered glass. Keep those photographed
        // edges visible and add motion inside the existing liquid instead of repainting the tank.
        if (glow > 0 && key is not ("drive" or "down" or "up"))
        {
            // Recolour the whole photographed liquid, top to bottom, so no cold band is left over.
            byte alpha = (byte)(235 * glow);
            using var heat = SKShader.CreateLinearGradient(new SKPoint(0, liquid.Top - 2), new SKPoint(0, liquid.Bottom),
                [BankHot.WithAlpha(alpha), BankHot.WithAlpha(alpha), new SKColor(255, 150, 60, alpha)],
                [0, .6f, 1], SKShaderTileMode.Clamp);
            using var color = new SKPaint { Shader = heat, BlendMode = SKBlendMode.Color };
            canvas.DrawRect(B(liquid.Left, liquid.Top - 3, liquid.Right, liquid.Bottom), color);
            // A soft overlay brings back the saturation the photo's pale highlights lose.
            using var warmth = new SKPaint { Color = BankHot.WithAlpha((byte)(120 * glow)), BlendMode = SKBlendMode.Overlay };
            canvas.DrawRect(liquid, warmth);
        }
        if (!Moving) return;
        if (settings.FxSlosh && glass.Width >= 16 && !EnhancedCoolant)
        {
            float height = Math.Min(3.7f, liquid.Height * (.09f + .13f * activity));
            using var wave = new SKPath();
            float phase = Phase.Of($"{design.Id}:wave:{key}", time, .34f + .58f * activity);
            TraceWaterline(wave, liquid, phase, height);
            PaintWaterline(wave, tint, height);
        }
        VesselBubbles(liquid, tint, activity, 12);
        if (read is float r && write is float w && settings.SmartEffects)
        {
            using var restore = new SKAutoCanvasRestore(canvas);
            canvas.ClipRect(liquid);
            BankTransfer(liquid, r, BankBlue, "read", reverse: false);
            BankTransfer(liquid, w, BankAmber, "write", reverse: true);
        }
    }

    private void BankTransfer(SKRect liquid, float activity, SKColor tint, string key, bool reverse)
    {
        float motion = Fraction(Phase.Of($"coolant-bank-drive:{key}", time, .22f + .76f * activity));
        float x = liquid.Left + (reverse ? 1 - motion : motion) * liquid.Width;
        float y = liquid.Top + liquid.Height * (reverse ? .71f : .42f);
        float radius = Math.Max(3, Math.Min(liquid.Width * .18f, liquid.Height * .82f));
        using var glow = SKShader.CreateRadialGradient(new SKPoint(x, y), radius,
            [tint.WithAlpha((byte)(36 + 134 * activity)), tint.WithAlpha(0)], [0f, 1f], SKShaderTileMode.Clamp);
        using var paint = new SKPaint { Shader = glow, BlendMode = SKBlendMode.Screen };
        canvas.DrawCircle(x, y, radius, paint);
    }
}
