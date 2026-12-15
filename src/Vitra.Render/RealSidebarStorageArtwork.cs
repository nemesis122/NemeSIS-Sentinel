using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    // Old readouts are printed into these concept sheets. Each patch uses a nearby
    // strip of the same panel, retaining the original shading and the surrounding frame.
    private static void CleanConceptArtwork(SKSurface surface, int variant)
    {
        var (field, cleanX) = variant switch
        {
            1 => (B(223, 590, 360, 620), 364),
            2 => (B(313, 517, 368, 603), 311),
            3 => (B(21, 601, 360, 624), 17),
            4 => (B(287, 534, 362, 618), 364),
            5 => (B(28, 550, 352, 598), 22),
            6 => (B(300, 452, 365, 515), 296),
            7 => (B(268, 482, 360, 544), 364),
            8 => (B(291, 470, 365, 599), 368),
            9 => (B(272, 517, 366, 579), 268),
            10 => (B(281, 496, 339, 571), 341),
            18 => (B(279, 517, 351, 551), 352),
            _ => (SKRect.Empty, 0)
        };
        if (field.IsEmpty) return;

        using var artwork = surface.Snapshot();
        var bounds = variant <= ReferenceLayouts.Length
            ? B(ReferenceLayouts[variant - 1].Left, 0, ReferenceLayouts[variant - 1].Right, artwork.Height)
            : B(0, 0, artwork.Width, artwork.Height);
        var canvas = surface.Canvas;
        using var state = new SKAutoCanvasRestore(canvas);
        canvas.Translate(bounds.Left, bounds.Top);
        canvas.Scale(bounds.Width / ReferenceCanvas.Width, bounds.Height / ReferenceCanvas.Height);

        PatchArtwork(canvas, artwork, bounds, field, cleanX);
        if (variant <= ReferenceLayouts.Length)
        {
            var layout = ReferenceLayouts[variant - 1];
            if (!layout.CpuName.IsEmpty)
                PatchArtwork(canvas, artwork, bounds, layout.CpuName, layout.CpuName.Right + 6,
                    cleanY: variant == 8 ? 140 : null);
            if (!layout.GpuName.IsEmpty)
                PatchArtwork(canvas, artwork, bounds, layout.GpuName, layout.GpuName.Right + 6);
        }

        (SKRect Field, float CleanX)[] network = variant switch
        {
            1 => [(B(294, 651, 359, 727), 365)],
            2 => [(B(21, 699, 114, 733), 120), (B(279, 699, 367, 733), 273)],
            3 => [(B(90, 683, 162, 716), 162), (B(215, 683, 294, 716), 293)],
            4 => [(B(289, 668, 361, 731), 363)],
            5 => [(B(288, 641, 359, 720), 365), (B(134, 666, 183, 688), 187)],
            7 => [(B(202, 629, 242, 643), 243), (B(201, 700, 242, 715), 243)],
            8 => [(B(114, 725, 348, 739), 356)],
            9 => [(B(289, 629, 367, 690), 284)],
            10 => [(B(262, 632, 312, 660), 311), (B(262, 669, 312, 698), 311)],
            18 => [(B(268, 647, 316, 667), 317), (B(267, 696, 316, 716), 317)],
            _ => []
        };
        foreach (var (region, x) in network)
            PatchArtwork(canvas, artwork, bounds, region, x);

        var drive = WidenedArtwork(variant, "drive");
        var fiber = WidenedArtwork(variant, "network");
        if (drive != null || fiber != null)
        {
            using var clean = surface.Snapshot();
            if (drive is { } storage) WidenArtwork(canvas, clean, bounds, storage);
            if (fiber is { } ports) WidenArtwork(canvas, clean, bounds, ports);
        }
        if (variant == 9) MirrorTurbineInlet(canvas, surface, bounds);
    }

    // CPU Turbine: the inlet pipes, mirrored, become the outlet, so the turbine fills the panel.
    private static void MirrorTurbineInlet(SKCanvas canvas, SKSurface surface, SKRect bounds)
    {
        var inlet = B(24, 84, 117, 204);
        const float axis = 186.5f;
        using var artwork = surface.Snapshot();
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium };
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.Scale(-1, 1, axis, 0);
        canvas.DrawImage(artwork, MapRect(inlet, ReferenceCanvas, bounds), inlet, paint);
    }

    private readonly record struct WidenedPanel(SKRect Art, float LeftCap, float RightCap, float NewRight)
    {
        public SKRect Target => B(Art.Left, Art.Top, NewRight, Art.Bottom);

        public SKPoint Map(SKPoint point)
        {
            float extra = NewRight - Art.Right;
            float fraction = Unit((point.X - LeftCap) / (RightCap - LeftCap));
            return new SKPoint(point.X + fraction * extra, point.Y);
        }
    }

    // Extend the middle of the plate while preserving its rigid connectors and end pieces.
    private static WidenedPanel? WidenedArtwork(int variant, string part) => (variant, part) switch
    {
        (1, "network") => new(B(19, 648, 284, 736), 78, 204, 363),
        (2, "drive") => new(B(16, 515, 309, 608), 122, 245, 362),
        (4, "drive") => new(B(18, 535, 279, 621), 116, 212, 360),
        (4, "network") => new(B(18, 665, 283, 739), 78, 220, 362),
        (7, "drive") => new(B(18, 480, 266, 551), 83, 194, 358),
        (8, "drive") => new(B(78, 469, 286, 534), 151, 235, 356),
        (9, "drive") => new(B(24, 515, 267, 583), 110, 210, 360),
        (9, "network") => new(B(10, 625, 282, 704), 113, 205, 363),
        (10, "drive") => new(B(43, 493, 277, 580), 107, 220, 338),
        (10, "network") => new(B(45, 622, 258, 704), 111, 209, 314),
        (18, "drive") => new(B(17, 516, 273, 552), 93, 204, 349),
        _ => null
    };

    private static void WidenArtwork(SKCanvas canvas, SKImage image, SKRect bounds, WidenedPanel panel)
    {
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium };
        float middleRight = panel.Map(new SKPoint(panel.RightCap, 0)).X;
        DrawSlice(panel.LeftCap, panel.RightCap, panel.LeftCap, middleRight);
        DrawSlice(panel.RightCap, panel.Art.Right, middleRight, panel.NewRight);

        void DrawSlice(float x0, float x1, float l, float r)
        {
            var source = MapRect(B(x0, panel.Art.Top, x1, panel.Art.Bottom), ReferenceCanvas, bounds);
            canvas.DrawImage(image, source, B(l, panel.Art.Top, r, panel.Art.Bottom), paint);
        }
    }

    private static void PatchArtwork(SKCanvas canvas, SKImage artwork, SKRect bounds, SKRect field, float cleanX, float? cleanY = null)
    {
        const float fade = 3;
        var patch = field;
        patch.Inflate(fade, fade);
        var strip = cleanY is float y ? B(patch.Left, y, patch.Right, y + 1)
            : B(cleanX, patch.Top, cleanX + 1, patch.Bottom);
        var clean = MapRect(strip, ReferenceCanvas, bounds);
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.Low };
        canvas.SaveLayer(patch, null);
        canvas.DrawImage(artwork, clean, patch, paint);
        Feather(canvas, B(patch.Left, patch.Top, field.Left, patch.Bottom),
            new SKPoint(patch.Left, 0), new SKPoint(field.Left, 0));
        Feather(canvas, B(field.Right, patch.Top, patch.Right, patch.Bottom),
            new SKPoint(patch.Right, 0), new SKPoint(field.Right, 0));
        Feather(canvas, B(patch.Left, patch.Top, patch.Right, field.Top),
            new SKPoint(0, patch.Top), new SKPoint(0, field.Top));
        Feather(canvas, B(patch.Left, field.Bottom, patch.Right, patch.Bottom),
            new SKPoint(0, patch.Bottom), new SKPoint(0, field.Bottom));
        canvas.Restore();
    }
}
