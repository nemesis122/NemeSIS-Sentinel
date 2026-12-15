using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    // Coordinates are measured on the approved artwork in the same space as ReferenceCanvas.
    private sealed record HardwareLayout(int Cpu, int Cores, int Gpu, int Drive, int Net,
        int SocketX, int SocketTop, int SocketBottom)
    {
        public SKRect Art(string part) => part switch
        {
            "cpu" => B(17, Cpu + 18, 363, Cores - 8),
            "gpu" => B(17, Gpu + 17, 363, Drive - 8),
            "drive" => B(17, Drive + 17, 363, Net - 8),
            "network" => B(17, Net + 17, 363, 748),
            _ => throw new ArgumentOutOfRangeException(nameof(part))
        };
    }

    private static readonly HardwareLayout[] HardwareLayouts =
    [
        new(49, 280, 390, 535, 647, 41, 298, 373), // Direct Die
        new(50, 280, 389, 533, 647, 41, 299, 372), // Socket Latch
        new(50, 249, 356, 508, 623, 41, 266, 337), // Chiplet Array
        new(50, 278, 389, 537, 636, 44, 297, 370), // Ceramic Package
        new(49, 280, 391, 545, 655, 45, 298, 373), // Heatpipe Bridge
        new(49, 279, 391, 539, 652, 41, 297, 375), // Dual Fan Card
        new(49, 263, 367, 510, 622, 42, 280, 350), // Stacked Dies
        new(50, 280, 391, 553, 650, 41, 297, 373), // VRAM Halo
        new(49, 260, 379, 537, 648, 43, 279, 357), // Reference Blower
        new(45, 253, 354, 508, 617, 41, 270, 338), // Quad Manifold
        new(49, 280, 391, 545, 646, 42, 298, 375), // Copper Grid
        new(49, 271, 376, 534, 648, 40, 290, 360), // NVMe Heatsink
        new(50, 280, 391, 535, 647, 43, 298, 374), // Open PCB
        new(50, 280, 391, 535, 647, 41, 298, 375), // Fiber Cages
        new(50, 281, 391, 535, 647, 41, 299, 375), // Micro Fin
        new(49, 271, 379, 529, 629, 39, 291, 360), // PCIe Fingers
        new(49, 267, 369, 530, 635, 41, 284, 359), // Twin Vapor Pipes
        new(50, 256, 366, 530, 644, 41, 273, 351), // Cold Plate Cutaway
        new(50, 266, 376, 526, 636, 43, 284, 354), // Edge Jet
        new(50, 267, 370, 525, 623, 41, 284, 352)  // Copper Bus
    ];

    private HardwareLayout ComponentLayout => HardwareLayouts[Variant - Designs.FirstHardwareVariant];

    private static SKRect ToHardwareSource(SKRect logical, SKImage image) =>
        MapRect(logical, ReferenceCanvas, B(0, 0, image.Width, image.Height));

    private void DrawHardwareReference(float width, float height, float bodyTop)
    {
        var layout = ComponentLayout;
        var image = ConceptImage(Variant);
        float scaleX = Math.Min(width, height * .61f) / ReferenceCanvas.Width;
        const float sourceTop = 40;
        float scaleY = (height - bodyTop) / (ReferenceCanvas.Height - sourceTop);
        float left = (width - ReferenceCanvas.Width * scaleX) / 2, originY = bodyTop - sourceTop * scaleY;
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.Translate(left, originY);
        canvas.Scale(scaleX, scaleY);
        using var outline = new SKRoundRect(B(0, sourceTop, 380, 760), 10, 10);
        canvas.ClipRoundRect(outline, antialias: true);
        using var paint = new SKPaint
        {
            Color = SKColors.White.WithAlpha((byte)(255 * palette.Opacity)),
            FilterQuality = SKFilterQuality.Medium,
            IsAntialias = true
        };
        canvas.DrawImage(image, ReferenceCanvas, paint);
        coverArt = image;
        coverSource = ToHardwareSource(ReferenceCanvas, image);

        ink.GlyphHeightScale = scaleX / scaleY;
        ink.TextBoundsTransform = new SKMatrix { ScaleX = scaleX, ScaleY = scaleY, TransX = left, TransY = originY, Persp2 = 1 };
        try
        {
            ProcessorHeader(false, layout.Cpu);
            HardwareHeader("CORES", layout.Cores, live.Cores.Count == 0 ? "—"
                : $"{live.Cores.Count} cores · {ToFull(live.Cores.Average() / 100) * 100:0}%");
            DrawCoreSockets(40, 340, layout.SocketTop, layout.SocketBottom, layout.SocketBottom,
                image, ToHardwareSource(ReferenceCanvas, image), false, false, layout.SocketX);
            ProcessorHeader(true, layout.Gpu);
            HardwareHeader("NVMe · C:", layout.Drive, "");
            DrawStorageReadings(48 + Ink.Measure("NVMe · C:", WorkshopSerif, 16), 357, layout.Drive + 11, 15);
            HardwareHeader("NETWORK", layout.Net, "");
            DrawNetworkReadings(48 + Ink.Measure("NETWORK", WorkshopSerif, 16), 357, layout.Net + 11, 15);

            HardwareEffects("cpu", layout.Art("cpu"));
            HardwareEffects("gpu", layout.Art("gpu"));
            HardwareEffects("drive", layout.Art("drive"));
            HardwareEffects("network", layout.Art("network"));
            LivingHardware(image, layout.Art("cpu"), layout.Art("gpu"), layout.Art("drive"), layout.Art("network"));
        }
        finally
        {
            ink.GlyphHeightScale = 1;
            ink.TextBoundsTransform = null;
        }
    }

    private void ProcessorHeader(bool gpu, int y)
    {
        string key = gpu ? "gpu" : "cpu";
        var hero = gpu ? visual.Gpu : visual.Cpu;
        var rows = gpu ? live.GpuRows : live.CpuRows;
        var load = rows.FirstOrDefault(row => row.Key == key + ".load");
        string values = $"{Temperature(hero?.Temp)}    {ProcessorUsage(load)}";
        HardwareHeader(gpu ? "GPU" : "CPU", y, values, HardwareName(gpu),
            ProcessorReadingColour(hero?.Temp, load));
    }

    private void HardwareHeader(string title, int top, string value, string hardware = "", SKColor? valueColor = null)
    {
        const float left = 27, right = 357, size = 16;
        float baseline = top + 11;
        Cover(B(21, top - 6, 363, top + 17));
        ink.Owner = title == "NVMe · C:" ? "NVMe" : title;
        float nameStart = left + ink.Text(title, left, baseline, WorkshopSerif, size, CaptionColour) + 11;

        float fitted = Fit(value, size, right - nameStart, Fonts.LabelSemi);
        ink.Text(value, right, baseline, Fonts.LabelSemi, fitted, valueColor ?? ReadingColour, Align.Right);
        DrawHardwareName(hardware, nameStart, right - ProcessorReadingWidth(size) - 11, baseline);
    }
}
