using SkiaSharp;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private static readonly SKColor WorkshopIvory = new(235, 225, 206);
    private SKColor ReadingColour => palette.Value == Palette.DefaultValue ? WorkshopIvory : palette.Value;
    private SKColor CaptionColour => palette.Label == Palette.DefaultLabel ? WorkshopIvory : palette.Label;
    private static readonly SKColor WorkshopGold = new(193, 154, 99);
    private static readonly SKTypeface WorkshopSerif =
        SKTypeface.FromFamilyName("Georgia") ?? SKTypeface.Default;
    private static readonly (int Cpu, int Cores, int Gpu, int Drive, int Net)[] WorkshopLabelStarts =
    [
        (34,32,31,32,31), (34,42,35,36,34), (27,26,26,25,25), (40,40,41,39,38),
        (37,37,38,38,38), (46,43,44,46,46), (38,37,38,38,37), (27,27,28,28,28),
        (29,30,29,28,28), (38,35,38,38,38)
    ];

    private float ReferenceLabelLeft(string title) =>
        Variant switch { 8 => 68, 10 => title == "CPU" ? 64 : 40, _ => 14 };

    private void RestyleReference(ReferenceLayout layout)
    {
        HeaderLabel("CPU", layout.CpuY);
        HeaderLabel("CORES", layout.CountY);
        HeaderLabel("GPU", layout.GpuY);
        HeaderLabel("NVMe · C:", layout.DriveY);
        HeaderLabel("NETWORK", layout.NetworkY);

        void HeaderLabel(string title, int baseline)
        {
            float left = ReferenceLabelLeft(title);
            float top = Variant == 2 && title == "NETWORK" ? baseline - 19 : baseline - 13;
            var box = B(left, top, left + 105, baseline + 4);
            Cover(box);
            ink.Owner = title;
            using var mark = new SKPaint { Color = WorkshopGold, IsAntialias = true };
            using var diamond = new SKPath();
            float x = left + 8, y = baseline - 5;
            diamond.MoveTo(x, y - 2.8f);
            diamond.LineTo(x + 2.8f, y);
            diamond.LineTo(x, y + 2.8f);
            diamond.LineTo(x - 2.8f, y);
            diamond.Close();
            canvas.DrawPath(diamond, mark);
            ink.Text(title, left + 16, baseline, WorkshopSerif, 13, CaptionColour);
        }
    }

    private void RestyleWorkshop(WorkshopLayout layout)
    {
        // The text is re-lettered separately from the image so different screen shapes
        // cannot squeeze it along with the metal plates.
        var starts = WorkshopLabelStarts[Variant - 11];
        if (Variant != 11) Label("CPU", layout.Cpu, starts.Cpu, 45);
        Label("CORES", layout.Cores, starts.Cores, 66);
        Label("GPU", layout.Gpu, starts.Gpu, 45);
        Label("NVMe · C:", layout.Drive, starts.Drive, 96);
        Label("NETWORK", layout.Network, starts.Net, 88);

        void Label(string label, SKRect values, float x, float width)
        {
            float maxRight = Math.Min(values.Left - 3, x + width);
            var field = B(x - 5, values.MidY - 9, maxRight, values.MidY + 9);
            float size = Math.Min(13, 13 * Math.Max(8, field.Width - 6) / Ink.Measure(label, WorkshopSerif, 13));
            Cover(field);
            ink.Owner = label;
            ink.Text(label, x, values.MidY + 4.3f, WorkshopSerif, size, CaptionColour);
        }
    }
}
