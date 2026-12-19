using System.Collections.Concurrent;
using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private static readonly ConcurrentDictionary<int, SKImage> HotImages = new();

    /// <summary>How hot the coolant looks: cyan up to 70 °C (normal gaming heat stays cool), fully orange-red from 90 °C (and during the full-load sweep).</summary>
    private float CoolantHeat(double? temp) =>
        settings.TempGradient ? Math.Max(Sweep, Unit(((temp ?? 40) - 70) / 20)) : 0;

    /// <summary>The coolant itself changes colour with temperature: a copy of the art in which every cyan
    /// or blue pixel is turned orange-red is laid over each instrument, as strong as that part is hot.</summary>
    private void HeatOverlay(SKImage image, SKRect source, SKRect target)
    {
        if (HardwareConcept || Variant < 1) return;
        var drive = visual.Drives.FirstOrDefault();
        var hot = HotImages.GetOrAdd(Variant, _ => CreateHotImage(image));
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium };
        foreach (var (part, heat) in new[] { ("cpu", CoolantHeat(visual.Cpu?.Temp)), ("gpu", CoolantHeat(visual.Gpu?.Temp)), ("drive", DriveWarm()), ("network", NetWarm()) })
        {
            if (heat <= .01f) continue;
            var crop = ConceptCrop(part, Variant, image);
            if (crop.Width <= 0 || crop.Height <= 0) continue;
            crop = SKRect.Intersect(crop, source);
            if (crop.IsEmpty) continue;
            paint.Color = SKColors.White.WithAlpha((byte)(255 * heat * palette.Opacity));
            // 11 Capillary Crown shows its processor picture reframed (moved down, without the label painted into it):
            // the hot picture has to sit exactly there, not where it was in the original art
            if (Variant == 11 && part == "cpu")
            {
                // drawn whole in a layer, label patch included, then faded in by the heat
                canvas.SaveLayer(paint);
                using (var whole = new SKPaint { FilterQuality = SKFilterQuality.Medium })
                    canvas.DrawImage(hot, MapRect(CapillarySourceArtwork, ReferenceCanvas, source), CapillaryArtwork, whole);
                using (new SKAutoCanvasRestore(canvas))
                {
                    TransformCapillaryArtwork();
                    RemoveCapillaryLabel(hot, source);
                }
                canvas.Restore();
            }
            else
                canvas.DrawImage(hot, crop, MapRect(crop, source, target), paint);
        }
    }

    private static SKImage CreateHotImage(SKImage image)
    {
        var info = new SKImageInfo(image.Width, image.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using var bitmap = new SKBitmap(info);
        image.ReadPixels(info, bitmap.GetPixels(), bitmap.RowBytes, 0, 0);
        var span = bitmap.GetPixelSpan();
        var px = span.ToArray();
        for (int i = 0; i < px.Length; i += 4)
        {
            int r = px[i], g = px[i + 1], b = px[i + 2];
            int cold = Math.Max(g, b) - r;               // cyan and blue coolant stand out by having little red
            if (cold <= 24 || b < 60) continue;
            float k = Math.Clamp((cold - 24) / 60f, 0, 1);
            int bright = Math.Max(g, b);
            int nr = bright, ng = (int)(bright * .42f + r * .2f), nb = (int)(r * .55f);
            px[i] = (byte)(r + (nr - r) * k);
            px[i + 1] = (byte)(g + (ng - g) * k);
            px[i + 2] = (byte)(b + (nb - b) * k);
        }
        using var hotBitmap = new SKBitmap(info);
        System.Runtime.InteropServices.Marshal.Copy(px, 0, hotBitmap.GetPixels(), px.Length);
        return SKImage.FromBitmap(hotBitmap);
    }
}
