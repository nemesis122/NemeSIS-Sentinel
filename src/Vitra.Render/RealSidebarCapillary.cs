using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private static readonly SKRect CapillarySourceArtwork = B(8, 33, 372, 273);
    private static readonly SKRect CapillaryArtwork = B(13, 84, 367, 273);
    private static readonly SKRect CapillaryReadout = B(102, 46, 361, 65);
    private static readonly SKRect ReferenceCanvas = B(0, 0, 380, 760);

    private void ReframeCapillary(SKImage image, SKRect source, SKPaint imagePaint)
    {
        Cover(B(6, 33, 374, 273));
        canvas.DrawImage(image, MapRect(CapillarySourceArtwork, ReferenceCanvas, source), CapillaryArtwork, imagePaint);
        using (var restore = new SKAutoCanvasRestore(canvas))
        {
            TransformCapillaryArtwork();
            DrawCapillaryShoulders(image, source, imagePaint);
            RemoveCapillaryLabel(image, source);
        }
        var strip = B(13, 44, 367, 65.5f);
        using var bezel = new SKPaint { Color = new SKColor(19, 19, 18), IsAntialias = true };
        canvas.DrawRoundRect(strip, 5, 5, bezel);
        bezel.Style = SKPaintStyle.Stroke;
        bezel.StrokeWidth = .75f;
        bezel.Color = WorkshopGold.WithAlpha(188);
        canvas.DrawRoundRect(strip, 5, 5, bezel);
        canvas.DrawLine(22, 41, 358, 41, bezel);
        ink.Owner = "CPU";
        ink.Text("CPU", 27, 59, WorkshopSerif, 14, CaptionColour);

    }

    private void DrawCapillaryShoulders(SKImage image, SKRect source, SKPaint imagePaint)
    {
        DrawShoulder(B(8, 33, 103, 44));
        DrawShoulder(B(277, 33, 372, 44));
        void DrawShoulder(SKRect target)
        {
            var clean = B(target.Left, 45, target.Right, 56);
            canvas.DrawImage(image, MapRect(clean, ReferenceCanvas, source), target, imagePaint);
        }
    }

    private void TransformCapillaryArtwork()
    {
        canvas.Translate(CapillaryArtwork.Left, CapillaryArtwork.Top);
        canvas.Scale(CapillaryArtwork.Width / CapillarySourceArtwork.Width,
            CapillaryArtwork.Height / CapillarySourceArtwork.Height);
        canvas.Translate(-CapillarySourceArtwork.Left, -CapillarySourceArtwork.Top);
    }

    private void RemoveCapillaryLabel(SKImage image, SKRect bounds)
    {
        // The concept's plaque crosses both the arch and the coolant vessel. The opposite
        // side of this symmetry supplies the artwork revealed beneath the old plaque.
        using var restore = new SKAutoCanvasRestore(canvas);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
        using var label = new SKPath();
        label.MoveTo(18, 77);
        label.LineTo(23, 70);
        label.LineTo(75, 70);
        label.LineTo(79, 72);
        label.LineTo(182, 72);
        label.LineTo(184, 85);
        label.LineTo(175, 92);
        label.LineTo(75, 92);
        label.LineTo(72, 95);
        label.LineTo(23, 95);
        label.LineTo(18, 90);
        label.Close();
        canvas.ClipPath(label, antialias: true);
        canvas.Scale(-1, 1, 190.4f, 0);
        canvas.DrawImage(image, bounds, ReferenceCanvas, paint);
    }
}
