using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed partial class RealSidebar
{
    // Coordinates are in a common 380 × 760 space, after removing the margin around each concept.
    private sealed record ReferenceLayout(
        int Left, int Right, int ClockRight, int ClockY,
        int CpuRight, int CpuY, int GpuRight, int GpuY, int DriveY,
        SKRect CpuName, SKRect GpuName,
        int CoreFirst, int CoreLast, int CoreTop, int CoreBottom, int CoreText, int CountY,
        int NetworkY);

    private static SKRect B(float left, float top, float right, float bottom) => new(left, top, right, bottom);

    private static readonly ReferenceLayout[] ReferenceLayouts =
    [
        new(0,887,337,27,359,62,359,358,494,B(134,209,247,224),B(128,451,253,468),
            37,345,263,301,327,251,644),
        new(242,1038,337,33,366,71,366,363,508,B(141,206,237,222),B(128,465,250,480),
            36,346,262,303,330,250,642),
        new(0,887,339,27,364,66,364,388,516,B(132,226,250,243),B(129,469,252,485),
            30,351,285,330,355,272,654),
        new(0,887,335,28,362,68,362,327,529,B(134,170,245,186),B(247,467,360,483),
            33,348,224,269,296,213,656),
        new(79,808,288,27,362,59,362,323,447,B(131,183,251,200),B(129,405,252,423),
            37,343,238,275,298,227,622),
        new(135,889,332,33,362,69,362,309,437,SKRect.Empty,SKRect.Empty,
            27,355,211,253,280,199,604),
        new(34,988,345,29,368,66,368,333,472,B(144,193,239,209),B(140,432,241,448),
            37,344,246,287,306,235,580),
        new(0,887,333,27,362,65,362,319,460,B(266,120,364,137),B(148,416,275,432),
            84,351,217,262,286,202,633),
        new(243,1037,345,31,367,73,367,370,508,B(264,131,364,149),B(134,461,250,479),
            34,348,256,308,336,243,616),
        new(0,887,329,31,315,88,339,368,488,SKRect.Empty,SKRect.Empty,
            50,332,278,314,337,267,608)
    ];

    /// <summary>Height of the art below the title bar, in the 380-wide art space: what DrawReference stretches to fill the body.</summary>
    internal static float ArtHeight(int variant)
    {
        if (variant >= Designs.FirstHardwareVariant) return ReferenceCanvas.Height - 40;
        var layout = variant <= ReferenceLayouts.Length ? ReferenceLayouts[variant - 1] : null;
        float sourceTop = layout == null
            ? Math.Max(40, WorkshopLayouts[variant - 11].Clock.Bottom + 3)
            : Math.Clamp(layout.ClockY + 10, 40, 44);
        float cut = variant switch { 6 => 62, 8 => 65, 18 => 41, _ => 0 };
        return 760 - cut - sourceTop;
    }

    /// <summary>The picture rows of the CPU, GPU, drive and network panels (below each title, above the next),
    /// in the art space after the cut, plus where that art starts.</summary>
    internal static (List<(float Top, float Bottom)> Bands, float SourceTop)? PanelBands(int variant)
    {
        if (variant < 1 || variant > ReferenceLayouts.Length) return null;
        var l = ReferenceLayouts[variant - 1];
        var (cutTop, cutBottom) = variant switch { 6 => (514, 576), 8 => (536, 601), _ => (760, 760) };
        float C(float v) => v >= cutBottom ? v - (cutBottom - cutTop) : Math.Min(v, cutTop);
        float end = C(760) - 10;
        var bands = new List<(float, float)> { (C(l.CpuY + 9), C(l.CountY - 22)), (C(l.GpuY + 9), C(l.DriveY - 22)), (C(l.DriveY + 9), C(l.NetworkY - 22)), (C(l.NetworkY + 9), end) };
        return (bands.Where(b => b.Item2 - b.Item1 > 20).ToList(), Math.Clamp(l.ClockY + 10, 40, 44));
    }

    public bool DrawReference(float width, float height, float bodyTop)
    {
        if (CoolantBank || Variant < 1 || settings.Horizontal || width <= 0 || height <= bodyTop) return false;
        if (HardwareConcept)
        {
            DrawHardwareReference(width, height, bodyTop);
            return true;
        }

        var layout = Variant <= ReferenceLayouts.Length ? ReferenceLayouts[Variant - 1] : null;
        var workshop = layout == null ? WorkshopLayouts[Variant - 11] : null;
        var image = ConceptImage(Variant);
        // Center the vertical design when used on a wide display, preserving the shared chassis.
        float displayWidth = Math.Min(width, height * .61f);
        float left = (width - displayWidth) / 2;
        var source = B(layout?.Left ?? 0, 0, layout?.Right ?? image.Width, image.Height);
        var (cutTop, cutBottom) = Variant switch
        {
            6 => (514, 576),
            8 => (536, 601),
            18 => (554, 595),
            _ => (760, 760)
        };
        int cutHeight = cutBottom - cutTop;
        // The source files contain their own title bars. Keep only the instrument artwork.
        float sourceTop = layout == null
            ? Math.Max(40, workshop!.Clock.Bottom + 3)
            : Math.Clamp(layout.ClockY + 10, 40, 44);
        float scaleX = displayWidth / 380, scaleY = (height - bodyTop) / (760 - cutHeight - sourceTop);
        float originY = bodyTop - sourceTop * scaleY;
        using var outer = new SKAutoCanvasRestore(canvas);
        canvas.Translate(left, originY);
        canvas.Scale(scaleX, scaleY);
        float trim = Variant switch { 2 or 7 => 2, 6 => 3.5f, _ => 0 };
        using var chassis = new SKRoundRect(B(0, sourceTop, 380, 760 - cutHeight - trim), 15, 15);
        canvas.ClipRoundRect(chassis, antialias: true);
        DrawSegment(sourceTop, cutTop, 0);
        if (cutHeight > 0) DrawSegment(cutBottom, 760, -cutHeight);
        ink.GlyphHeightScale = 1;
        ink.TextBoundsTransform = null;
        ink.TextBoundsClip = null;
        return true;

        void DrawSegment(float top, float bottom, float offset)
        {
            using var segment = new SKAutoCanvasRestore(canvas);
            canvas.Translate(0, offset);
            var clip = B(0, top, 380, bottom);
            canvas.ClipRect(clip);
            ink.GlyphHeightScale = scaleX / scaleY;
            ink.TextBoundsTransform = new SKMatrix
            {
                ScaleX = scaleX, ScaleY = scaleY, TransX = left, TransY = originY + offset * scaleY, Persp2 = 1
            };
            ink.TextBoundsClip = clip;
            using var paint = new SKPaint { FilterQuality = SKFilterQuality.Medium, Color = SKColors.White.WithAlpha((byte)(255 * palette.Opacity)) };
            canvas.DrawImage(image, source, B(0, 0, 380, 760), paint);
            if (Variant == 11) ReframeCapillary(image, source, paint);
            HeatOverlay(image, source, B(0, 0, 380, 760));
            coverArt = image;
            coverSource = source;
            coveredLabels.Clear();

            if (layout != null) RestyleReference(layout);
            else RestyleWorkshop(workshop!);

            if (layout != null)
            {
                ProcessorValues(false, layout.CpuRight, layout.CpuY);
                ProcessorValues(true, layout.GpuRight, layout.GpuY);
                DrawReferenceCores(layout, image, source);
                DrawReferenceDrives(layout);
                DrawReferenceNetwork(layout);
            }
            else
                DrawWorkshop(workshop!, image, source);
            DrawReferenceMotion();
            DrawReferenceMechanisms(image, source);
            LivingReference(image, source, B(0, 0, 380, 760));
            // steam and sparks on the CPU and GPU glass (11 Capillary Crown shows its processor reframed)
            GlassEffects(layout != null ? B(layout.Left + 14, layout.CpuY + 14, layout.Right - 14, layout.CountY - 26)
                : Variant == 11 ? CapillaryArtwork : Inset(workshop!.CpuArt), false);
            GlassEffects(layout != null ? B(layout.Left + 14, layout.GpuY + 14, layout.Right - 14, layout.DriveY - 26) : Inset(workshop!.GpuArt), true);
            static SKRect Inset(SKRect r) => SKRect.Inflate(r, -Math.Min(10, r.Width * .04f), -Math.Min(8, r.Height * .05f));
        }
    }

    private void ProcessorValues(bool gpu, int right, int baseline)
    {
        ink.Owner = gpu ? "GPU" : "CPU";
        var hero = gpu ? live.Gpu : live.Cpu;
        var rows = gpu ? live.GpuRows : live.CpuRows;
        var load = rows.FirstOrDefault(row => row.Key == (gpu ? "gpu.load" : "cpu.load"));
        string temperature = Temperature(hero?.Temp);
        string usage = ProcessorUsage(load);
        const float size = 18;
        string reading = $"{temperature}   {usage}";
        var valueBox = B(right - 138, baseline - 17, right + 2, baseline + 4);
        Replace(valueBox, reading, size, ProcessorReadingColour(hero?.Temp, load));
        float labelLeft = ReferenceLabelLeft(gpu ? "GPU" : "CPU");
        var nameBox = B(labelLeft + 59, valueBox.Top, valueBox.Left, valueBox.Bottom);
        Cover(nameBox);
        DrawHardwareName(HardwareName(gpu), nameBox.Left, nameBox.Right - 6, valueBox.MidY + size * .33f);
    }

    private void DrawReferenceCores(ReferenceLayout layout, SKImage image, SKRect source)
    {
        ink.Owner = "CORES";
        int count = live.Cores.Count;
        float countRight = Variant switch { 6 => 363, 10 => 344, _ => 365 };
        Replace(B(countRight - 36, layout.CountY - 16, countRight + 2, layout.CountY + 4),
            count == 0 ? "—" : count.ToString(), 16, ReadingColour);
        DrawCoreSockets(layout.CoreFirst, layout.CoreLast, layout.CoreTop, layout.CoreBottom,
            layout.CoreText, image, source, true, Variant != 7);
    }

    private void DrawCoreSockets(int first, int last, int top, int bottom, int textBaseline,
        SKImage image, SKRect source, bool labels, bool percentages, int? sourceSocketX = null)
    {
        int count = live.Cores.Count;
        bool drawSockets = count != 16 || sourceSocketX.HasValue;
        float originalStep = (last - first) / 15f;
        float left = first - originalStep / 2, right = last + originalStep / 2;
        if (drawSockets)
            Cover(B(left, top, right, labels ? textBaseline + 2 : bottom));
        else if (labels)
            Cover(B(left, bottom + 1, right, textBaseline + 3));
        if (count == 0) return;

        float step = (right - left) / count;
        float socketWidth = Math.Min(step * .87f, originalStep * .74f);
        float scaleX = ink.TextBoundsTransform?.ScaleX ?? 1;
        float scaleY = ink.TextBoundsTransform?.ScaleY ?? 1;
        // As large as the widest reading ("100") allows within one socket, at most 11.5, never below the old size.
        float labelSize = Math.Max(Math.Max(9, 10 / scaleX), Fit("100", 11.5f / scaleX, step - 1.5f, Fonts.LabelSemi));
        // The index row sits above the percentage row with room for the digits' real height:
        // on narrow sidebars the art is no longer stretched taller, so a fixed 10-unit gap is too tight.
        float rowGap = Math.Max(10, labelSize * .78f * ink.GlyphHeightScale + 1.5f);
        bool showIndices = labels && Ink.Measure(count.ToString(), Fonts.LabelSemi, labelSize) <= step - 1;
        bool showPercent = showIndices && percentages && scaleY >= scaleX &&
            Ink.Measure("100", Fonts.LabelSemi, labelSize) <= step - 1;
        string percentSign = Ink.Measure("100%", Fonts.LabelSemi, labelSize) <= step - 1 ? "%" : "";
        using var paint = new SKPaint { FilterQuality = SKFilterQuality.High };
        for (int i = 0; i < count; i++)
        {
            float x = count == 16 ? first + i * originalStep : left + (i + .5f) * step;
            if (drawSockets)
            {
                float sx = source.Left + source.Width * (sourceSocketX ?? first) / 380;
                float sw = source.Width * originalStep * .37f / 380;
                var socket = B(sx - sw, image.Height * top / 760f,
                    sx + sw, image.Height * bottom / 760f);
                canvas.DrawImage(image, socket, B(x - socketWidth / 2, top, x + socketWidth / 2, bottom), paint);
            }

            float fill = Unit(visual.Cores.ElementAtOrDefault(i) / 100);
            float glassTop = top + 8, glassBottom = bottom - 6;
            float glassWidth = labels ? Math.Min(socketWidth * .49f, 6.4f)
                : Math.Min(socketWidth * .68f, 9.2f);
            var glass = B(x - glassWidth / 2, glassTop, x + glassWidth / 2, glassBottom);
            using var shadow = new SKPaint { Color = new SKColor(11, 15, 19, 223) };
            canvas.DrawRect(glass, shadow);
            float level = glassBottom - Math.Max(1, (glassBottom - glassTop) * fill);
            var color = Variant is 15 or 18 or 20 ? Water : Palette.Mix(Water, Brass, fill * .75);
            color = Palette.Mix(color, Palette.Mix(Heat, Palette.Red, Sweep), CoolantHeat(visual.Cpu?.Temp));
            using var liquid = SKShader.CreateLinearGradient(new SKPoint(glass.Left, level),
                new SKPoint(glass.Right, glassBottom), [color.WithAlpha(220), color.WithAlpha(80), color],
                [0f, .48f, 1f], SKShaderTileMode.Clamp);
            using var fluid = new SKPaint { Shader = liquid, IsAntialias = true };
            canvas.DrawRect(B(glass.Left, level, glass.Right, glassBottom), fluid);
            fluid.Shader = null;
            fluid.Color = Palette.Mix(color, SKColors.White, .58).WithAlpha(165);
            canvas.DrawOval(x, level, glassWidth * .46f, .65f, fluid);
            if (Moving && settings.SmartEffects && settings.SmartBubbles && fill > .08f && step >= 9)
            {
                fluid.Color = color.WithAlpha(137);
                for (int bubble = 0; bubble < 3; bubble++)
                {
                    float phase = Fraction(time * (.43f + .46f * fill) + i * .371f + bubble * .618f);
                    float cx = x + MathF.Sin(phase * MathF.Tau + i + bubble) * glassWidth * .27f;
                    float cy = glassBottom - 1 - phase * Math.Max(0, glassBottom - level - 2);
                    canvas.DrawCircle(cx, cy, .44f + bubble * .16f, fluid);
                }
            }
            if (showIndices)
                ink.Text((i + 1).ToString(), x, textBaseline - (showPercent ? 1 + rowGap : 3),
                    Fonts.LabelSemi, labelSize, CaptionColour, Align.Center);
            if (showPercent)
                ink.Text($"{ToFull(live.Cores[i] / 100) * 100:0}{percentSign}", x, textBaseline - 1, Fonts.LabelSemi,
                    labelSize, ReadingColour, Align.Center);
        }
    }

    private void DrawReferenceDrives(ReferenceLayout layout)
    {
        float right = Variant == 10 ? 340 : Variant == 7 ? 369 : 366;
        float left = ReferenceLabelLeft("NVMe · C:") + 25 + Ink.Measure("NVMe · C:", WorkshopSerif, 13);
        Cover(B(left, layout.DriveY - 16, right + 4, layout.DriveY + 4));
        DrawStorageReadings(left + 2, right, layout.DriveY + 1, 15f);
    }

    private void DrawReferenceNetwork(ReferenceLayout layout)
    {
        float left = ReferenceLabelLeft("NETWORK") + 99;
        float right = Variant == 10 ? 335 : 365;
        Cover(B(left, layout.NetworkY - 22, right + 7, layout.NetworkY + 5));
        DrawNetworkReadings(left + 2, right, layout.NetworkY, 15f);
    }

    private void Replace(SKRect box, string text, float size, SKColor color, Align align = Align.Right)
    {
        Cover(box);
        float x = align == Align.Center ? box.MidX : box.Right - 2;
        ink.Text(text, x, box.MidY + size * .33f, Fonts.NumberMedium, Fit(text, size, box.Width - 4),
            color, align, maxWidth: box.Width - 4);
    }

    private static float Fit(string text, float size, float width, SKTypeface? typeface = null) =>
        Math.Min(size, size * Math.Max(width - .5f, 1) / Math.Max(1, Ink.Measure(text, typeface ?? Fonts.NumberMedium, size)));

    // Plates that hide the lettering baked into the photograph; the living effects keep off them.
    private readonly List<SKRect> coveredLabels = [];

    private void Cover(SKRect box)
    {
        coveredLabels.Add(box);
        using var paint = new SKPaint { Color = new SKColor(12, 12, 12) };
        canvas.DrawRect(box, paint);
        RestoreCoveredLines(box);
    }

    private static string Temperature(double? value) => value is double t ? $"{t:0} °C" : "—";
}
