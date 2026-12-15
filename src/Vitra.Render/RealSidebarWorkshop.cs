using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    private sealed record WorkshopLayout(
        SKRect Clock, SKRect Cpu, SKRect Cores, SKRect Gpu, SKRect Drive, SKRect Network,
        SKRect CpuArt, SKRect GpuArt, SKRect DriveArt, SKRect NetworkArt, int FirstCore, int LastCore,
        int CoreTop, int CoreBottom, bool LeftValues = false)
    {
        public SKRect ArtFor(string part) => part switch
        {
            "cpu" => CpuArt,
            "gpu" => GpuArt,
            "drive" => DriveArt,
            _ => NetworkArt
        };
    }

    private static readonly WorkshopLayout[] WorkshopLayouts =
    [
        new(B(265,11,321,34), B(79,75,184,91), B(98,277,237,294), B(86,388,236,405),
            B(96,530,343,550), B(122,643,355,662), B(16,95,363,272), B(11,405,365,514),
            B(28,554,356,622), B(22,666,357,731), 40,340,299,369,true),
        new(B(258,12,309,36), B(225,56,355,76), B(237,226,357,245), B(224,367,357,386),
            B(224,486,357,505), B(227,608,357,627), B(13,83,367,214), B(15,390,363,467),
            B(21,514,357,588), B(12,632,365,733), 36,344,254,346),
        new(B(270,12,323,35), B(237,60,360,79), B(250,278,360,299), B(237,408,361,428),
            B(211,532,360,552), B(210,634,361,653), B(8,83,370,258), B(7,435,373,520),
            B(32,558,352,616), B(7,659,367,731), 31,347,305,382),
        new(B(261,13,315,35), B(119,63,253,80), B(120,212,264,233), B(118,351,298,372),
            B(118,512,287,533), B(132,634,303,653), B(8,85,371,196), B(8,378,372,496),
            B(20,539,363,614), B(9,658,371,733), 26,356,239,324,true),
        new(B(253,10,307,35), B(107,57,332,83), B(107,252,331,275), B(108,385,336,411),
            B(107,530,347,549), B(136,632,351,653), B(10,90,369,244), B(8,415,372,516),
            B(25,558,357,620), B(8,662,372,726), 33,347,287,359,true),
        new(B(258,11,309,34), B(227,56,349,75), B(232,237,349,255), B(229,364,350,382),
            B(181,498,351,518), B(207,614,350,635), B(19,83,361,224), B(15,389,365,487),
            B(20,527,355,604), B(17,643,364,721), 40,342,266,337),
        new(B(270,12,322,35), B(107,53,289,72), B(107,220,270,239), B(108,351,313,370),
            B(108,494,329,514), B(121,600,340,619), B(7,78,373,209), B(8,376,372,480),
            B(34,520,349,587), B(7,626,371,727), 32,347,245,326,true),
        new(B(263,11,316,34), B(216,52,365,70), B(273,237,367,252), B(179,354,364,372),
            B(160,493,365,513), B(220,607,366,628), B(13,75,369,228), B(13,377,370,480),
            B(18,516,272,589), B(20,630,370,736), 29,352,260,333),
        new(B(268,11,320,36), B(89,57,289,74), B(109,224,281,243), B(87,354,286,372),
            B(89,499,302,517), B(130,612,340,631), B(10,82,369,209), B(13,380,367,481),
            B(21,525,355,594), B(10,637,367,727), 34,346,253,328,true),
        new(B(262,11,314,34), B(108,54,260,73), B(267,252,356,271), B(202,376,357,397),
            B(186,520,357,539), B(207,613,359,633), B(16,77,360,240), B(14,400,361,509),
            B(27,544,355,603), B(16,639,358,730), 37,345,276,350)
    ];

    private void DrawWorkshop(WorkshopLayout layout, SKImage image, SKRect source)
    {
        WorkshopProcessor(false, Variant == 11 ? CapillaryReadout : layout.Cpu);
        WorkshopProcessor(true, layout.Gpu);
        int count = live.Cores.Count;
        string cores = count == 0 ? "—" : $"{count} cores · {ToFull(live.Cores.Average() / 100) * 100:0}%";
        float coreSize = Fit($"{count} cores · 100%", 16f, layout.Cores.Width - 4, Fonts.LabelSemi);
        // On a narrow sidebar the full summary would print below the readable minimum: show the core count only.
        float screenScale = ink.TextBoundsTransform?.ScaleX ?? 1;
        if (count > 0 && coreSize * screenScale < 10)
        {
            cores = count.ToString();
            coreSize = Math.Min(16f, Math.Max(coreSize, 10.5f / screenScale));
        }
        WorkshopValue("CORES", layout.Cores, cores, layout.LeftValues, coreSize);
        DrawCoreSockets(layout.FirstCore, layout.LastCore, layout.CoreTop, layout.CoreBottom,
            layout.CoreBottom, image, source, false, false);

        float driveLeft = WorkshopLabelStarts[Variant - 11].Drive + Ink.Measure("NVMe · C:", WorkshopSerif, 13) + 10;
        float driveRight = Math.Max(355, layout.Drive.Right);
        Cover(B(Math.Min(driveLeft, layout.Drive.Left), layout.Drive.Top, driveRight, layout.Drive.Bottom));
        DrawStorageReadings(driveLeft, driveRight - 2, layout.Drive.MidY + 5.1f, 15f);

        float networkLeft = WorkshopLabelStarts[Variant - 11].Net + Ink.Measure("NETWORK", WorkshopSerif, 13) + 10;
        float networkRight = Math.Max(355, layout.Network.Right);
        Cover(B(Math.Min(networkLeft, layout.Network.Left), layout.Network.Top, networkRight, layout.Network.Bottom));
        DrawNetworkReadings(networkLeft, networkRight - 2, layout.Network.MidY + 5f, 15f);


        if (Variant == 15)
        {
            canvas.Save();
            canvas.Scale(380f / image.Width, 760f / image.Height);
            DrawCascadeWater(image, ProcessorActivity(false));
            canvas.Restore();
        }

        void WorkshopProcessor(bool gpu, SKRect box)
        {
            string key = gpu ? "gpu" : "cpu";
            var hero = gpu ? live.Gpu : live.Cpu;
            var rows = gpu ? live.GpuRows : live.CpuRows;
            var load = rows.FirstOrDefault(r => r.Key == key + ".load");
            var clock = rows.FirstOrDefault(r => r.Key == key + ".clock");
            string temperature = Temperature(hero?.Temp);
            string usage = ProcessorUsage(load);
            const float size = 18;
            string reading = $"{temperature}   {usage}";
            string hardware = HardwareName(gpu);
            var starts = WorkshopLabelStarts[Variant - 11];
            float labelX = gpu ? starts.Gpu : Variant == 11 ? 27 : starts.Cpu;
            float nameX = labelX + 44;
            float right = Math.Max(box.Right, 352) - 3;
            float reserved = hardware.Length == 0 ? 0 : Math.Min(144, Ink.Measure(hardware, Fonts.LabelSemi, 11));
            bool showClock = clock != null && ProcessorReadingWidth(size, clock: true) <= right - nameX - reserved - 10;
            if (showClock)
                reading += $"   {clock!.Value} {clock.Unit}";
            float baseline = box.MidY + size * .33f;
            float valueLeft = right - ProcessorReadingWidth(size, showClock);
            var band = B(nameX - 3, box.MidY - 11, right + 3, box.MidY + 11);
            bool capillaryCpu = Variant == 11 && !gpu;
            if (!capillaryCpu)
            {
                Cover(box);
                Cover(band);
            }
            ink.Owner = key.ToUpperInvariant();
            DrawHardwareName(hardware, nameX, valueLeft - 10, baseline);
            ink.Text(reading, right, baseline, Fonts.LabelSemi, size,
                ProcessorReadingColour(hero?.Temp, load), Align.Right);
        }
    }

    private float ProcessorActivity(bool gpu)
    {
        var rows = gpu ? visual.GpuRows : visual.CpuRows;
        var load = rows.FirstOrDefault(row => row.Key == (gpu ? "gpu.load" : "cpu.load"));
        return ToFull(load?.Fill ?? 0);
    }

    private void WorkshopValue(string owner, SKRect box, string value, bool left, float size = 11, SKColor? color = null, bool erase = true)
    {
        ink.Owner = owner;
        if (erase) Cover(box);
        float fitted = Fit(value, size, box.Width - 4, Fonts.LabelSemi);
        ink.Text(value, left ? box.Left + 2 : box.Right - 2, box.MidY + size * .33f,
            Fonts.LabelSemi, fitted, color ?? ReadingColour, left ? Align.Left : Align.Right);
    }
}
