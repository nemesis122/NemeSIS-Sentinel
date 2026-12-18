using System.Collections.Concurrent;
using SkiaSharp;

namespace Vitra.Render;

/// <summary>Extra life for the Glassworks Coolant and Instruments hardware pictures.
/// Data pulses and an activity LED on the NVMe plate, packets and port LEDs on the network card,
/// waves, bubbles and a passing glint on glass, heat shimmer over hot processors, warm NAND glow.
/// Every effect is masked by the picture itself, so nothing is drawn beside the hardware. All of it runs on the
/// scene clock, so it follows the animation tempo, and each part has the effect switch it belongs to.</summary>
internal sealed partial class RealSidebar
{
    private static readonly ConcurrentDictionary<SKImage, SKImage> LiquidCache = new();
    private static readonly ConcurrentDictionary<SKImage, SKImage> BrightCache = new();
    private static readonly ConcurrentDictionary<SKImage, SKImage> BodyCache = new();

    private sealed record BodyInfo(float LaneA, float LaneB, float LedU, float LedV);
    private static readonly ConcurrentDictionary<SKImage, BodyInfo> BodyInfos = new();

    /// <summary>Where the hardware is solid: the two best rows for travelling light, and a spot for an LED.</summary>
    private static BodyInfo MeasureBody(SKImage image)
    {
        using var bitmap = SKBitmap.FromImage(image);
        int w = bitmap.Width, h = bitmap.Height;
        var solid = new bool[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            var c = bitmap.GetPixel(x, y); c.ToHsv(out _, out _, out float v);
            solid[y * w + x] = c.Alpha > 200 && v > 22;
        }
        var cover = new float[h];
        for (int y = 0; y < h; y++) { int n = 0; for (int x = 0; x < w; x++) if (solid[y * w + x]) n++; cover[y] = n / (float)w; }
        int Best(float from, float to)
        {
            int best = (int)(from * h); float score = -1;
            for (int y = (int)(from * h); y < (int)(to * h); y++)
            {
                float sum = 0; int k = 0;
                for (int d = -3; d <= 3; d++) if (y + d >= 0 && y + d < h) { sum += cover[y + d]; k++; }
                if (sum / k > score) { score = sum / k; best = y; }
            }
            return best;
        }
        int a = Best(.2f, .5f), b = Best(.5f, .82f);
        // LED: first solid 9x9 block scanning from the top-left
        float ledU = .1f, ledV = .2f; bool found = false;
        int step = Math.Max(2, w / 120), r = Math.Max(4, w / 90);
        for (int y = h / 8; y < h * 6 / 10 && !found; y += step)
        for (int x = w / 25; x < w / 3 && !found; x += step)
        {
            bool ok = true;
            for (int dy = -r; dy <= r && ok; dy += 2) for (int dx = -r; dx <= r && ok; dx += 2)
            {
                int yy = y + dy, xx = x + dx;
                if (yy < 0 || xx < 0 || yy >= h || xx >= w || !solid[yy * w + xx]) ok = false;
            }
            if (ok) { ledU = x / (float)w; ledV = y / (float)h; found = true; }
        if (!found) ledU = -1;
        }
        return new BodyInfo(a / (float)h, b / (float)h, ledU, ledV);
    }

    private static readonly ConcurrentDictionary<SKImage, SKImage> HullCache = new();

    /// <summary>The outline of the hardware: each row filled from its first to its last solid pixel.</summary>
    private static SKImage HullMask(SKImage image)
    {
        using var bitmap = SKBitmap.FromImage(image);
        int w = bitmap.Width, h = bitmap.Height;
        var pixels = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            int first = -1, last = -1;
            for (int x = 0; x < w; x++)
            {
                var c = bitmap.GetPixel(x, y); c.ToHsv(out _, out _, out float v);
                if (c.Alpha > 200 && v > 22) { if (first < 0) first = x; last = x; }
            }
            if (first < 0) continue;
            int fade = Math.Max(2, w / 60);
            for (int x = first; x <= last; x++)
            {
                byte a = (byte)(255 * Math.Clamp(Math.Min(x - first, last - x) / (float)fade, 0, 1));
                int i = (y * w + x) * 4; pixels[i] = pixels[i + 1] = pixels[i + 2] = pixels[i + 3] = a;
            }
        }
        return SKImage.FromPixelCopy(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul), pixels, w * 4)!;
    }

    private static SKImage LivingMask(SKImage image, Func<SKColor, float> weight)
    {
        using var bitmap = SKBitmap.FromImage(image);
        int w = bitmap.Width, h = bitmap.Height;
        var pixels = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            byte a = (byte)Math.Clamp(weight(bitmap.GetPixel(x, y)) * 255, 0, 255);
            int i = (y * w + x) * 4;
            pixels[i] = pixels[i + 1] = pixels[i + 2] = pixels[i + 3] = a;
        }
        return SKImage.FromPixelCopy(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Premul), pixels, w * 4)
            ?? throw new InvalidOperationException("mask");
    }

    // coloured, lit liquid (cyan, blue, teal, orange, purple) — not grey metal or black
    private static SKImage LiquidMask(SKImage image) => LivingMask(image, c =>
    {
        if (c.Alpha < 120) return 0;
        c.ToHsv(out _, out float s, out float v);
        return Math.Clamp((s - 38) / 25, 0, 1) * Math.Clamp((v - 30) / 25, 0, 1);
    });

    // highlights: glass edges, chrome, gold
    private static SKImage BrightMask(SKImage image) => LivingMask(image, c =>
    {
        if (c.Alpha < 120) return 0;
        c.ToHsv(out _, out _, out float v);
        return Math.Clamp((v - 42) / 40, 0, 1);
    });

    // the hardware itself, without the black studio backdrop
    private static SKImage BodyMask(SKImage image) => LivingMask(image, c =>
    {
        if (c.Alpha < 60) return 0;
        c.ToHsv(out _, out float s, out float v);
        // the studio backdrop is near-black grey; hardware is brighter or coloured
        float lit = Math.Clamp((v - 22) / 12, 0, 1), coloured = Math.Clamp((s - 35) / 20, 0, 1) * Math.Clamp((v - 24) / 10, 0, 1);
        return Math.Max(lit, coloured) * c.Alpha / 255f;
    });

    private void Masked(SKRect region, SKImage mask, SKBlendMode blend, Action draw)
    {
        using var layer = new SKPaint { BlendMode = blend };
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.SaveLayer(region, layer);
        draw();
        using var cut = new SKPaint { BlendMode = SKBlendMode.DstIn, FilterQuality = SKFilterQuality.Medium };
        canvas.DrawImage(mask, region, cut);
    }

    private static float LivingFraction(float value) => value - MathF.Floor(value);

    private static readonly ConcurrentDictionary<(SKImage, SKRectI), SKImage> CropCache = new();
    private static SKImage LivingCrop(SKImage image, SKRect source)
    {
        var box = SKRectI.Round(source);
        box.Intersect(new SKRectI(0, 0, image.Width, image.Height));
        return CropCache.GetOrAdd((image, box), key => key.Item1.Subset(key.Item2) ?? key.Item1);
    }

    /// <summary>Liquid colour follows temperature: the design's own colour when cool, glowing orange when hot.</summary>
    private void LivingTint(Artwork art, float hot)
    {
        if (!settings.TempGradient || hot < .02f) return;
        var mask = LiquidCache.GetOrAdd(art.Image, LiquidMask);
        float t = hot * hot * (3 - 2 * hot);
        var colour = Palette.Mix(new SKColor(255, 170, 60), new SKColor(255, 96, 28), t);
        Masked(art.Region, mask, SKBlendMode.Color, () =>
        {
            using var paint = new SKPaint { Color = colour.WithAlpha((byte)(235 * t)) };
            canvas.DrawRect(art.Region, paint);
        });
        // hot liquid also glows a little
        Masked(art.Region, mask, SKBlendMode.Screen, () =>
        {
            using var paint = new SKPaint { Color = new SKColor(255, 110, 30, (byte)(60 * t)) };
            canvas.DrawRect(art.Region, paint);
        });
    }

    private float DriveHeat() => settings.TempGradient ? Math.Max(Sweep * .9f, Unit(((live.Drives.FirstOrDefault()?.Temp ?? 35) - 38) / 32)) : 0;

    // hot and cold where temperature says little: busy reading or writing warms the drive water (the hotter of rate and
    // temperature wins), busy traffic warms the network water; quiet stays ice blue
    private static float Busy(double motion) => Unit(((float)motion - .3f) / .5f);
    private static readonly ConcurrentDictionary<SKImage, SKImage> ColdCache = new();

    // the cyan and blue pixels of a part: coolant, lit glass, LEDs
    private static SKImage ColdMask(SKImage image) => LivingMask(image, c =>
    {
        if (c.Alpha < 120) return 0;
        int cold = Math.Max(c.Green, c.Blue) - c.Red;
        return c.Blue < 60 ? 0 : Math.Clamp((cold - 24) / 60f, 0, 1);
    });

    /// <summary>Drive and network: the blue and cyan parts turn orange-red, as strong as they are warm. The colour is laid over what
    /// is already drawn (blend mode Color), so a fan that turns keeps turning instead of showing a still copy of itself.</summary>
    private void WarmPart(Artwork art, float warm)
    {
        if (!settings.TempGradient || warm < .02f) return;
        var mask = ColdCache.GetOrAdd(art.Image, ColdMask);
        float t = warm * warm * (3 - 2 * warm);
        Masked(art.Region, mask, SKBlendMode.Color, () =>
        {
            using var paint = new SKPaint { Color = new SKColor(255, 104, 30, (byte)(240 * t * palette.Opacity)) };
            canvas.DrawRect(art.Region, paint);
        });
    }
    private float DriveWarm()
    {
        if (!settings.TempGradient) return 0;
        var d = visual.Drives.FirstOrDefault();
        float rate = d == null ? 0 : Busy(Math.Max(TransferMotion(d.ReadBytes, d.ReadFill), TransferMotion(d.WriteBytes, d.WriteFill)));
        return Math.Max(Math.Max(Sweep * .9f, Unit(((d?.Temp ?? 35) - 40) / 25)), rate);
    }
    private float NetWarm()
    {
        if (!settings.TempGradient || visual.Net is not { } n) return 0;
        return Math.Max(Sweep * .9f, Busy(Math.Max(TransferMotion(n.DownBytesPerSecond, n.DownFill), TransferMotion(n.UpBytesPerSecond, n.UpFill))));
    }

    /// <summary>Glassworks hardware pictures (23 onwards): each part gets the same life as Coolant and Instruments.</summary>
    private void LivingHardware(SKImage image, SKRect cpu, SKRect gpu, SKRect drive, SKRect network)
    {
        if (!Moving) return;
        float sx = image.Width / 380f, sy = image.Height / 760f;
        Artwork Part(SKRect box) => new(LivingCrop(image, new SKRect(box.Left * sx, box.Top * sy, box.Right * sx, box.Bottom * sy)), box);
        var d = visual.Drives.FirstOrDefault();
        var net = visual.Net;
        LivingPart(Part(cpu), "cpu", ProcessorActivity(false), 0, HeatLevel(visual.Cpu?.Temp));
        LivingPart(Part(gpu), "gpu", ProcessorActivity(true), 0, HeatLevel(visual.Gpu?.Temp));
        LivingPart(Part(drive), "drive", DriveLevel(d, false), DriveLevel(d, true), 0);
        LivingPart(Part(network), "network", NetworkLevel(net?.DownBytesPerSecond, net?.LinkBitsPerSecond, net?.DownFill ?? 0),
            NetworkLevel(net?.UpBytesPerSecond, net?.LinkBitsPerSecond, net?.UpFill ?? 0), 0);
    }

    /// <summary>The whole-sidebar Glassworks pictures: liquid life, colour by temperature and glint, band by band.</summary>
    private void LivingReference(SKImage image, SKRect source, SKRect target)
    {
        if (!Moving) return;
        var art = new Artwork(LivingCrop(image, source), target);
        var drive = visual.Drives.FirstOrDefault();
        var net = visual.Net;
        float h = target.Height;
        (float From, float To, string Part, float Load, float Heat)[] bands =
        [
            (0, .40f, "cpu", ProcessorActivity(false), HeatLevel(visual.Cpu?.Temp)),
            (.40f, .64f, "gpu", ProcessorActivity(true), HeatLevel(visual.Gpu?.Temp)),
            (.64f, .80f, "drive", Math.Max(DriveLevel(drive, false), DriveLevel(drive, true)), DriveWarm()),
            (.80f, 1, "network", NetworkLevel(net?.DownBytesPerSecond, net?.LinkBitsPerSecond, net?.DownFill ?? 0), NetWarm())
        ];
        // The photograph still holds its own lettering under the label plates: tint and glow must not reveal it.
        using var labels = new SKAutoCanvasRestore(canvas);
        foreach (var plate in coveredLabels)
            canvas.ClipRect(plate, SKClipOperation.Difference);
        foreach (var band in bands)
        {
            using var restore = new SKAutoCanvasRestore(canvas);
            canvas.ClipRect(new SKRect(target.Left, target.Top + h * band.From, target.Right, target.Top + h * band.To));
            if (band.Part is "drive" or "network") WarmPart(art, band.Heat);
            LivingTint(art, band.Heat);
            LivingLiquid(art, $"{design.Id}:{band.Part}:ref", band.Load);
        }
        if (settings.FxGlow) LivingGlint(art, $"{design.Id}:ref", .7f);
    }

    /// <summary>Glassworks parts drawn from a crop of the whole picture (horizontal bars, Glass and Metal, Mechanics Rack).</summary>
    private void LivingConcept(Artwork art, string part, float load, float other, float heat)
    {
        if (art.Region.IsEmpty) return;
        if (Variant > 0)
        {
            var source = ConceptCrop(part, ConceptArtIndex, art.Image);
            if (source.Width <= 0 || source.Height <= 0) return;
            art = new Artwork(LivingCrop(art.Image, source), art.Region);
        }
        LivingPart(art, part, load, other, heat);
    }

    /// <summary>Called after each part's own drawing and motion.</summary>
    private void LivingPart(Artwork art, string part, float load, float other, float heat)
    {
        if (!Moving || art.Region.Width < 30 || art.Region.Height < 12) return;
        string key = $"{design.Id}:{part}:living";
        switch (part)
        {
            case "cpu" or "gpu":
                LivingTint(art, heat);
                if (!CoolantBank) LivingLiquid(art, key, load);
                if (settings.SmartShimmer) LivingShimmer(art, Math.Max(Sweep, Unit((heat - .55f) / .4f)));
                if (settings.FxGlow) LivingGlint(art, key, .8f);
                break;
            case "drive":
                if (settings.TempGradient) LivingNand(art, key);
                WarmPart(art, DriveWarm());
                LivingTint(art, DriveWarm());
                if (!CoolantBank) LivingLiquid(art, key, Math.Max(load, other));
                LivingData(art, key, load, other);
                var drv = BodyInfos.GetOrAdd(art.Image, MeasureBody);
                if (drv.LedU >= 0) LivingLed(art, key, Math.Max(load, other), art.Point(drv.LedU, drv.LedV), new SKColor(80, 220, 255), false);
                if (settings.FxGlow) LivingGlint(art, key, .6f);
                break;
            case "network":
                WarmPart(art, NetWarm());
                LivingTint(art, NetWarm());
                if (!CoolantBank) LivingLiquid(art, key, Math.Max(load, other));
                LivingPackets(art, key, load, other);
                var net = BodyInfos.GetOrAdd(art.Image, MeasureBody);
                float gap = Math.Max(.03f, 9f / Math.Max(1, art.Region.Width));
                if (net.LedU >= 0) LivingLed(art, key + ":link", .25f, art.Point(net.LedU, net.LedV), new SKColor(70, 235, 120), true);
                if (net.LedU >= 0) LivingLed(art, key + ":act", Math.Max(load, other), art.Point(net.LedU + gap, net.LedV), new SKColor(255, 170, 50), false);
                if (settings.FxGlow) LivingGlint(art, key, .6f);
                break;
        }
    }

    private void LivingLiquid(Artwork art, string key, float load)
    {
        var mask = LiquidCache.GetOrAdd(art.Image, LiquidMask);
        var r = art.Region;
        float amount = .35f + .65f * load;
        bool waves = settings.FxSlosh, bubbles = settings.SmartBubbles;
        if (!waves && !bubbles) return;
        Masked(r, mask, SKBlendMode.Screen, () =>
        {
            // moving caustic lines on the liquid
            using var line = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1, r.Height * .012f),
                Color = new SKColor(255, 255, 255, (byte)(46 * amount)) };
            using var path = new SKPath();
            float speed = .25f + .9f * load;
            for (int k = 0; k < (waves ? 6 : 0); k++)
            {
                float phase = Phase.Of($"{key}:wave{k}", time, speed) + k * .9f;
                float y0 = r.Top + r.Height * (.12f + .15f * k);
                path.Reset();
                for (int i = 0; i <= 24; i++)
                {
                    float x = r.Left + r.Width * i / 24f;
                    float y = y0 + MathF.Sin(i * .55f + phase * 6.28f) * r.Height * (.012f + .02f * load);
                    if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
                }
                canvas.DrawPath(path, line);
            }
            // rising bubbles: more with load, never faster
            int count = bubbles ? 14 + (int)(22 * load) : 0;
            using var bubble = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.8f, r.Height * .006f) };
            using var shine = new SKPaint { IsAntialias = true };
            for (int i = 0; i < count; i++)
            {
                float phase = LivingFraction(Phase.Of($"{key}:bubble{i}", time, .32f) + i * .377f);
                float x = r.Left + r.Width * LivingFraction(i * .618f + .07f) + MathF.Sin((phase * 3 + i) * 6.28f) * r.Width * .008f;
                float y = r.Bottom - phase * r.Height;
                float radius = Math.Max(1.4f, Math.Min(r.Width, r.Height) * (.010f + .013f * LivingFraction(i * .41f)));
                byte a = (byte)(170 * MathF.Sin(MathF.PI * phase));
                bubble.Color = new SKColor(225, 245, 255, a);
                canvas.DrawCircle(x, y, radius, bubble);
                shine.Color = new SKColor(255, 255, 255, (byte)(a * .8f));
                canvas.DrawCircle(x - radius * .35f, y - radius * .35f, radius * .28f, shine);
            }
        });
    }

    private void LivingGlint(Artwork art, string key, float strength)
    {
        var r = art.Region;
        float phase = LivingFraction(Phase.Of($"{key}:glint", time, 1 / 5.5f) + (design.Id.Length * .13f));
        if (phase > .3f) return;
        float u = phase / .3f, band = r.Width * .12f;
        float x = r.Left - r.Width * .2f + u * r.Width * 1.4f;
        var mask = BrightCache.GetOrAdd(art.Image, BrightMask);
        Masked(r, mask, SKBlendMode.Plus, () =>
        {
            byte a = (byte)(150 * strength * MathF.Sin(MathF.PI * u));
            using var shader = SKShader.CreateLinearGradient(new SKPoint(x - band, r.Bottom), new SKPoint(x + band, r.Top - r.Height * .3f),
                [SKColors.Transparent, new SKColor(255, 250, 235, a), SKColors.Transparent], [0, .5f, 1], SKShaderTileMode.Clamp);
            using var paint = new SKPaint { Shader = shader };
            canvas.DrawRect(r, paint);
        });
    }

    private void LivingShimmer(Artwork art, float heat)
    {
        if (heat < .05f) return;
        var r = art.Region;
        var band = new SKRect(r.Left + r.Width * .04f, r.Top, r.Right - r.Width * .04f, r.Top + r.Height * .62f);
        using var noise = SKShader.CreatePerlinNoiseFractalNoise(.035f, .09f, 2, 7);
        using var moved = noise.WithLocalMatrix(SKMatrix.CreateTranslation(0, time * 55));
        using var source = new SKPaint { Shader = moved };
        using var map = SKImageFilter.CreatePaint(source);
        using var shift = SKImageFilter.CreateDisplacementMapEffect(SKColorChannel.R, SKColorChannel.G, 7 * heat, map);
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(band);
        using var layer = new SKPaint { ImageFilter = shift };
        canvas.SaveLayer(band, layer);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, ColorFilter = BackdropToBlack };
        canvas.DrawImage(art.Image, r, paint);
        canvas.Restore();
        // warm haze over the top
        using var haze = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, band.Top), new SKPoint(0, band.Bottom),
            [new SKColor(255, 120, 40, (byte)(40 * heat)), SKColors.Transparent], [0, 1], SKShaderTileMode.Clamp), BlendMode = SKBlendMode.Screen };
        // soft on every side, so no hard box shows over the photograph
        canvas.SaveLayer(band, null);
        canvas.DrawRect(band, haze);
        FeatherEdges(band, Math.Min(band.Width, band.Height) * .35f);
        canvas.Restore();
    }

    private void LivingNand(Artwork art, string key)
    {
        var drive = live.Drives.FirstOrDefault();
        float warm = Math.Max(Sweep * .85f, Unit(((drive?.Temp ?? 0) - 48) / 22));
        if (warm < .03f) return;
        float pulse = .8f + .2f * MathF.Sin(time * 2.4f);
        var mask = BodyCache.GetOrAdd(art.Image, BodyMask);
        Masked(art.Region, mask, SKBlendMode.Overlay, () =>
        {
            using var paint = new SKPaint { Color = new SKColor(255, 118, 34, (byte)(170 * warm * pulse)) };
            canvas.DrawRect(art.Region, paint);
        });
    }

    private void LivingData(Artwork art, string key, float read, float write)
    {
        var r = art.Region;
        var mask = HullCache.GetOrAdd(art.Image, HullMask);
        Masked(r, mask, SKBlendMode.Plus, () =>
        {
            var info = BodyInfos.GetOrAdd(art.Image, MeasureBody);
            Lane(read, info.LaneA, new SKColor(70, 210, 255), false, "read");
            Lane(write, info.LaneB, new SKColor(255, 160, 60), true, "write");
        });

        void Lane(float rate, float at, SKColor colour, bool reverse, string name)
        {
            if (rate < .01f) return;
            int count = 1 + (int)(4 * rate);
            float speed = .35f + 1.6f * rate, y = r.Top + r.Height * at, length = r.Width * .16f, thick = Math.Max(2, r.Height * .07f);
            for (int i = 0; i < count; i++)
            {
                float p = LivingFraction(Phase.Of($"{key}:{name}", time, speed) + i / (float)count);
                float head = reverse ? r.Right - p * (r.Width + length) : r.Left - length + p * (r.Width + length);
                float tail = reverse ? head + length : head - length;
                byte a = (byte)(210 * (.45f + .55f * rate));
                using var shader = SKShader.CreateLinearGradient(new SKPoint(tail, y), new SKPoint(head, y),
                    [colour.WithAlpha(0), colour.WithAlpha(a), SKColors.White.WithAlpha(a)], [0, .85f, 1], SKShaderTileMode.Clamp);
                using var paint = new SKPaint { Shader = shader, IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, thick * .35f) };
                canvas.DrawRoundRect(new SKRect(Math.Min(head, tail), y - thick / 2, Math.Max(head, tail), y + thick / 2), thick / 2, thick / 2, paint);
            }
        }
    }

    private void LivingPackets(Artwork art, string key, float down, float up)
    {
        var r = art.Region;
        var mask = HullCache.GetOrAdd(art.Image, HullMask);
        Masked(r, mask, SKBlendMode.Plus, () =>
        {
            var info = BodyInfos.GetOrAdd(art.Image, MeasureBody);
            Lane(down, info.LaneA, new SKColor(80, 220, 255), false, "down");
            Lane(up, info.LaneB, new SKColor(255, 175, 60), true, "up");
        });

        void Lane(float rate, float at, SKColor colour, bool reverse, string name)
        {
            int count = 2 + (int)(10 * rate);
            float speed = .25f + 1.2f * rate, y = r.Top + r.Height * at, radius = Math.Max(1.6f, r.Height * .03f);
            using var glow = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, radius * 1.2f) };
            using var core = new SKPaint { IsAntialias = true };
            for (int i = 0; i < count; i++)
            {
                float p = LivingFraction(Phase.Of($"{key}:{name}", time, speed) + i / (float)count + (i % 3) * .021f);
                float x = reverse ? r.Right - p * r.Width : r.Left + p * r.Width;
                float wobble = MathF.Sin((p * 5 + i) * 6.28f) * r.Height * .008f;
                byte a = (byte)(230 * MathF.Min(1, MathF.Sin(MathF.PI * p) * 3) * (.4f + .6f * rate));
                glow.Color = colour.WithAlpha(a);
                canvas.DrawCircle(x, y + wobble, radius * 2.2f, glow);
                core.Color = SKColors.White.WithAlpha(a);
                canvas.DrawCircle(x, y + wobble, radius * .7f, core);
            }
        }
    }

    private void LivingLed(Artwork art, string key, float activity, SKPoint at, SKColor colour, bool steady)
    {
        float size = Math.Clamp(art.Region.Height * .035f, 1.8f, 3.6f);
        if (!canvas.LocalClipBounds.Contains(at.X - size * 2, at.Y - size * 2) || !canvas.LocalClipBounds.Contains(at.X + size * 2, at.Y + size * 2)) return;
        float flicker = LivingFraction(Phase.Of($"{key}:led", time, 2 + 8 * activity));
        bool on = steady ? true : activity > .02f && flicker < .5f;
        float level = steady ? .75f + .25f * MathF.Sin(time * 1.3f) : on ? 1 : .12f;
        using var bezel = new SKPaint { IsAntialias = true, Color = new SKColor(16, 18, 22) };
        canvas.DrawCircle(at, size * 1.45f, bezel);
        using var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f, Color = new SKColor(90, 92, 98) };
        canvas.DrawCircle(at, size * 1.45f, ring);
        using var glow = new SKPaint { IsAntialias = true, Color = colour.WithAlpha((byte)(150 * level)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * 1.6f), BlendMode = SKBlendMode.Screen };
        canvas.DrawCircle(at, size * 1.8f, glow);
        using var lamp = new SKPaint { IsAntialias = true, Color = Palette.Mix(new SKColor(30, 34, 38), colour, level) };
        canvas.DrawCircle(at, size, lamp);
        using var dot = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(200 * level)) };
        canvas.DrawCircle(at.X - size * .3f, at.Y - size * .3f, size * .3f, dot);
    }
}
