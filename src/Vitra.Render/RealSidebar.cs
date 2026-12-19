using System.Collections.Concurrent;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Glassworks full-height designs share sensor bindings and adapt their live instruments to each concept.</summary>
internal sealed partial class RealSidebar(SKCanvas canvas, Ink ink, VitraSettings settings, Readout live, Readout visual,
    float time, Design design)
{
    private static readonly ConcurrentDictionary<string, SKImage> Images = new();

    /// <summary>Drops every cached Glassworks picture and everything derived from it (see DesignMemory).</summary>
    internal static void ClearCaches()
    {
        Images.Clear();
        LiquidCache.Clear(); BrightCache.Clear(); BodyCache.Clear(); BodyInfos.Clear(); HullCache.Clear(); CropCache.Clear();
        InstrumentMasks.Clear(); HotImages.Clear(); CoverLines.Clear(); CoverPixels.Clear(); HardwareMasks.Clear();
    }
    private static readonly SKColorFilter ArtworkTone = CreateArtworkTone();

    private static SKColorFilter CreateArtworkTone()
    {
        // Apply the approved shadow and midtone curve to artwork only. The bright end
        // stays linear so the narrow highlights on polished metal retain their detail.
        (float At, float Value)[] points =
        [
            (0, 0), (.18f, .11f), (.44f, .32f), (.68f, .59f), (.86f, .82f), (.96f, .96f), (1, 1)
        ];
        var table = new byte[256];
        int segment = 0;
        for (int i = 0; i < table.Length; i++)
        {
            float input = i / 255f;
            if (input > points[segment + 1].At) segment++;
            var (left, low) = points[segment];
            var (right, high) = points[segment + 1];
            table[i] = (byte)MathF.Round(255 * (low + (high - low) * (input - left) / (right - left)));
        }
        return SKColorFilter.CreateTable(null, table, table, table);
    }
    private static readonly Dictionary<string, string> Resources = typeof(RealSidebar).Assembly.GetManifestResourceNames()
        .Where(name => name.StartsWith("real/",StringComparison.Ordinal) || name.StartsWith("concepts/",StringComparison.Ordinal))
        .ToDictionary(name => name.Replace('\\','/'),StringComparer.Ordinal);
    private static readonly SKColor Brass = new(221,164,83), Water = new(65,183,231), Heat = new(242,89,46);
    private static readonly SKColor Teal = new(57,221,209);
    private bool rack => design.IsRealRack();
    private int Variant => design.GlassworksVariant;
    private bool HardwareConcept => Variant >= Designs.FirstHardwareVariant;
    private int ConceptArtIndex => Variant > 0 ? Variant : design.Id == Designs.RealRack ? 6 : 1;
    private readonly Palette palette = new(settings);
    private bool Moving => settings.Animation && settings.FxHeroMotion;
    private bool Trails => Moving;
    private bool Full => settings.Fullscreen;
    private float Sweep => Unit(visual.DesignSweepAmount);

    public void Draw(float width, float height, float bodyTop)
    {
        float margin = Full ? Math.Clamp(width * .035f,10,64) : 8;
        float span = Full || settings.Horizontal ? width - 2 * margin : Math.Min(width - 2 * margin,620);
        var region = SKRect.Create((width-span)/2,bodyTop,span,height-bodyTop-8);
        if (region.Width < 100 || region.Height < 100) return;
        bool mounted = design.IsCoolantHardware();
        float gap = Full ? 14 : mounted && !settings.Horizontal ? 4 : 7;
        if (rack) Chassis(region);
        if (rack) region.Inflate(-4,-4);

        SKRect[] panels;
        if (Full && region.Width >= 930)
        {
            float firstHeight = (region.Height-gap) * .53f;
            var upper = SKRect.Create(region.Left,region.Top,region.Width,firstHeight);
            var lower = SKRect.Create(region.Left,upper.Bottom+gap,region.Width,region.Bottom-upper.Bottom-gap);
            panels = settings.FullscreenLayout == "left"
                ? [Column(upper,3,0,gap),Column(upper,3,2,gap),Column(upper,3,1,gap),Column(lower,2,0,gap),Column(lower,2,1,gap)]
                : [Column(upper,3,1,gap),Column(upper,3,0,gap),Column(upper,3,2,gap),Column(lower,2,0,gap),Column(lower,2,1,gap)];
        }
        else if (settings.Horizontal && region.Width >= 810)
        {
            panels = Enumerable.Range(0,5).Select(i => Column(region,5,i,gap)).ToArray();
        }
        else
        {
            float available = region.Height - gap * 4;
            float[] fractions = mounted ? [.284f,.157f,.232f,.119f,.208f]
                : Instrument ? InstrumentFractions(region.Width)
                : CoolantBank ? [.260f,.144f,.204f,.177f,.215f]
                : rack ? [.205f,.190f,.172f,.221f,.212f] : [.215f,.171f,.189f,.211f,.214f];
            panels = new SKRect[5];
            float top = region.Top;
            for (int i = 0; i < panels.Length; i++)
            {
                panels[i] = SKRect.Create(region.Left,top,region.Width,available * fractions[i]);
                top += panels[i].Height + gap;
            }
        }

        Processor(panels[0],gpu:false);
        Cores(panels[1]);
        Processor(panels[2],gpu:true);
        Storage(panels[3]);
        Network(panels[4]);
    }

    private static SKRect Column(SKRect row, int columns, int index, float gap)
    {
        float width = (row.Width - gap * (columns-1)) / columns;
        return SKRect.Create(row.Left + index * (width+gap),row.Top,width,row.Height);
    }

    private void Chassis(SKRect area)
    {
        using var paint = new SKPaint { IsAntialias = true };
        using var brush = SKShader.CreateLinearGradient(new SKPoint(area.Left,0),new SKPoint(area.Right,0),
            [new SKColor(55,47,39),new SKColor(20,19,19),new SKColor(41,33,29)],[0,.49f,1],SKShaderTileMode.Clamp);
        paint.Shader = brush;
        canvas.DrawRoundRect(area,12,12,paint);
        paint.Shader = null;
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = .8f;
        paint.Color = new SKColor(163,124,83,160);
        canvas.DrawRoundRect(area,12,12,paint);
    }

    private void Panel(SKRect area, string title, Tone tone, string summary = "", SKColor? summaryColor = null,
        string hardwareName = "")
    {
        ink.Owner = title == "NVMe · C:" ? "NVMe" : title;
        using var paint = new SKPaint { IsAntialias = true, Color = SKColors.Black.WithAlpha((byte)(255*palette.Opacity)) };
        canvas.DrawRoundRect(area,9,9,paint);
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = rack ? 1.12f : .8f;
        paint.Color = Variant switch
        {
            3 or 8 => new SKColor(174,133,83,205),
            4 or 9 => new SKColor(179,146,105,190),
            5 or 6 => new SKColor(136,149,157,185),
            7 => new SKColor(80,152,160,185),
            _ => rack ? new SKColor(162,121,78,185) : new SKColor(127,97,62,158)
        };
        canvas.DrawRoundRect(area,9,9,paint);
        if (settings.TextStrips)
        {
            paint.Color = new SKColor(104,84,56,148);
            canvas.DrawLine(area.Left+8,area.Top+25,area.Right-8,area.Top+25,paint);
        }
        float indent = area.Left+11;
        paint.Style = SKPaintStyle.Fill;
        paint.Color = WorkshopGold;
        canvas.Save();
        canvas.RotateDegrees(45, indent + 2, area.Top + 13);
        canvas.DrawRect(indent, area.Top + 11, 4, 4, paint);
        canvas.Restore();
        float baseline = area.Top + 19;
        float titleSize = area.Width >= 290 ? 16 : 13;
        // Coolant and Instruments read as large as the Glassworks sidebars (18 px processor values).
        float valueSize = area.Width >= 290 ? (CoolantBank || Instrument ? 18 : 15) : 12;
        float titleRight = indent + 10 + ink.Text(title, indent + 10, baseline, WorkshopSerif, titleSize,
            CaptionColour, maxWidth: area.Width * (summary.Length == 0 ? .82f : .39f));
        float summaryWidth = Math.Max(1, area.Right - titleRight - 21);
        if (title is "NVMe · C:" or "NETWORK")
            valueSize = Fit(summary, valueSize, summaryWidth, Fonts.LabelSemi);
        ink.Text(summary, area.Right - 11, baseline, Fonts.LabelSemi, valueSize,
            summaryColor ?? ReadingColour, Align.Right, maxWidth: summaryWidth);
        DrawHardwareName(hardwareName, titleRight + 12,
            area.Right - 21 - ProcessorReadingWidth(valueSize), baseline);
    }

    private void Processor(SKRect area, bool gpu)
    {
        var hero = gpu ? visual.Gpu : visual.Cpu;
        var loads = gpu ? live.GpuRows : live.CpuRows;
        var load = loads.FirstOrDefault(row => row.Key == (gpu ? "gpu.load" : "cpu.load"));
        float activity = ToFull(load?.Fill ?? 0);
        float heat = HeatLevel(hero?.Temp);
        string name = HardwareName(gpu);
        string values = hero?.Temp is double temp ? $"{temp:0} °C" : "—";
        values += $"    {ProcessorUsage(load)}";
        var tone = gpu ? Tone.Gpu : Tone.Cpu;
        Panel(area, gpu ? "GPU" : "CPU", tone, values,
            ProcessorReadingColour((gpu ? live.Gpu : live.Cpu)?.Temp, load), name);
        var well = new SKRect(area.Left+9,area.Top+28,area.Right-9,area.Bottom-8);
        if (well.Height < 14) return;
        if (Instrument)
        {
            DrawInstrument(well, gpu ? "gpu" : "cpu", activity, heat: heat);
            return;
        }
        if (CoolantBank)
        {
            DrawBankProcessor(well, gpu, activity, hero?.Temp);
            GlassEffects(well, gpu);
            return;
        }
        var art = Variant > 0 ? PaintConceptArt(gpu ? "gpu" : "cpu",well) : PaintArt(gpu ? "gpu" : "cpu",well);
        if (Variant == 15 && !gpu && !art.Region.IsEmpty)
        {
            var crop = ConceptCrop("cpu", Variant, art.Image);
            canvas.Save();
            canvas.ClipRect(art.Region);
            canvas.Translate(art.Region.Left, art.Region.Top);
            canvas.Scale(art.Region.Width / crop.Width, art.Region.Height / crop.Height);
            canvas.Translate(-crop.Left, -crop.Top);
            DrawCascadeWater(art.Image, activity);
            canvas.Restore();
        }
        if (Variant <= 0)
        {
            if (gpu && rack) Piston(art,activity,heat);
            else if (!gpu && !rack) Cylinders(art,activity,HeatLevel(hero?.Temp));
            else Pipework(art,gpu,activity,heat);
        }
        string part = gpu ? "gpu" : "cpu";
        if (Variant > 0) DrawWorkshopArtMotion(art, part, activity, heat);
        else Motif(art, part, activity, heat);
        LivingConcept(art, part, activity, 0, heat);
        GlassEffects(well, gpu);

    }

    /// <summary>Steam from 72 °C and sparks from 88 % load on a processor glass, kept inside it, like the other designs
    /// (no frost: Glassworks glass stays clear when cold).</summary>
    private void GlassEffects(SKRect area, bool gpu)
    {
        var rows = gpu ? live.GpuRows : live.CpuRows;
        double load = rows.FirstOrDefault(r => r.Key == (gpu ? "gpu.load" : "cpu.load"))?.Fill ?? 0;
        canvas.Save();
        canvas.ClipRect(area);
        Fx.Liquid(canvas, area, area.Top + area.Height * .45f, (gpu ? live.Gpu : live.Cpu)?.Temp, load, time, settings, gpu ? 71 : 37, frost: false);
        canvas.Restore();
    }

    private void Cores(SKRect area)
    {
        int count = live.Cores.Count;
        Panel(area,"CORES",Tone.Cpu,count == 0 ? "—" : $"{count}");
        if (count == 0 || area.Height < 49) return;
        float space = area.Width - 18, height = area.Height - 30;
        // Glassworks keeps every core in one row; socket widths shrink to fit the entire CPU.
        int perRow = count;
        int rows = (count + perRow - 1) / perRow;
        float stepY = height / rows;
        for (int i = 0; i < count; i++)
        {
            int line = i / perRow, slot = i % perRow, inRow = Math.Min(perRow,count-line*perRow);
            float cell = Math.Min(82f,space/inRow), x = area.MidX + (slot-(inRow-1)/2f)*cell;
            float y = area.Top + 27 + stepY * line;
            float labelSize = settings.Horizontal ? 11 : 10;
            bool indices = stepY >= 32 && Ink.Measure(count.ToString(), Fonts.LabelSemi, labelSize) <= cell - 1;
            bool percent = stepY >= 61 && Ink.Measure("100%", Fonts.LabelSemi, labelSize) <= cell - 1;
            float artHeight = stepY - (percent ? 27 : indices ? 15 : 3);
            if (artHeight >= 12)
            {
                float fill = Unit(visual.Cores[i] / 100);
                var well = SKRect.Create(x-cell*.46f,y,cell*.92f,artHeight);
                if (CoolantBank) DrawBankCore(well, ToFull(fill), i);
                else if (Instrument) DrawInstrumentCore(well, ToFull(fill), i);
                else
                {
                    var art = PaintArt("core", well);
                    float ripple = Moving ? MathF.Sin(time * 7 + i * .73f) * (.005f + .012f * fill) : 0;
                    float surface = .83f - fill * .61f + ripple;
                    FillVessel(art,.27f,.74f,.205f,rack ? .46f : .51f,.83f,surface,
                        Instrument ? Palette.Mix(InstrumentTint, Palette.Red, Sweep) : rack ? Water : Brass);
                }
            }
            if (indices) ink.Text($"{i+1}",x,y+stepY-(percent ? 16 : 3),Fonts.LabelSemi,labelSize,CaptionColour,Align.Center);
            if (percent)
            {
                string reading = $"{ToFull(live.Cores[i] / 100) * 100:0}%";
                ink.Text(reading, x, y + stepY - 3, Fonts.LabelSemi,
                    labelSize, ReadingColour, Align.Center);
            }
        }
    }

    private void Storage(SKRect area)
    {
        Panel(area, "NVMe · C:", Tone.Drive);
        float titleSize = area.Width >= 290 ? 16 : 13;
        float left = area.Left + 27 + Ink.Measure("NVMe · C:", WorkshopSerif, titleSize);
        DrawStorageReadings(left, area.Right - 11, area.Top + 19, area.Width >= 290 ? (CoolantBank || Instrument ? 15 : 13) : 11);
        var well = new SKRect(area.Left + 9, area.Top + 29, area.Right - 9, area.Bottom - 8);
        if (well.Height < 13) return;
        var motionDrive = visual.Drives.FirstOrDefault();
        float read = DriveLevel(motionDrive, false), write = DriveLevel(motionDrive, true);
        if (Instrument)
        {
            DrawInstrument(well, "drive", read, write);
            return;
        }
        if (CoolantBank)
        {
            DrawBankStorage(well, read, write);
            return;
        }
        var art = PaintConceptArt("drive", well);
        if (Variant > 0) DrawWorkshopArtMotion(art, "drive", read, outActivity: write);
        else DrawLegacyStorageMotion(art, read, write);
        LivingConcept(art, "drive", read, write, 0);
    }

    private void DrawStorageReadings(float left, float right, float baseline, float size)
    {
        ink.Owner = "NVMe";
        var drive = live.Drives.FirstOrDefault();
        // A narrow row (small text) packs its fixed fields a little tighter so both rates keep their units.
        bool tight = size < 13;
        float temperatureWidth = Ink.Measure(tight ? "99 °C" : "100 °C", Fonts.LabelSemi, size) + (tight ? 3 : 5);
        float temperatureLeft = right - temperatureWidth;
        float fieldWidth = (temperatureLeft - left) / 2;
        float labelWidth = Math.Max(Ink.Measure("R", Fonts.LabelSemi, size), Ink.Measure("W", Fonts.LabelSemi, size)) + (tight ? 3 : 4);
        float textWidth = fieldWidth - labelWidth - (tight ? 2 : 4);
        if (temperatureLeft < left) return;
        ink.Text(Temperature(drive?.Temp), temperatureLeft, baseline, Fonts.LabelSemi, size, DriveTemperatureColour(drive?.Temp));
        if (textWidth < 18) return;

        // Fit the field against the same value each frame so the text never changes size with its units.
        // Narrow sidebars may go a little smaller (never under the readable minimum) rather than cut a rate.
        float floor = ink.TextBoundsTransform is { } scaled ? Math.Max(11, 10.2f / Math.Max(.01f, scaled.ScaleX))
            : 11;
        float rateSize = Math.Max(Math.Min(floor, size), Fit("999.9MB/s", size, textWidth, Fonts.LabelSemi));
        Transfer("R", drive?.Read ?? "—", left, Teal);
        Transfer("W", drive?.Write ?? "—", left + fieldWidth, Brass);

        void Transfer(string label, string value, float x, SKColor tint)
        {
            if (Ink.Measure(value, Fonts.LabelSemi, rateSize) > textWidth)
                value = value.Replace(" ", "", StringComparison.Ordinal);
            ink.Text(label, x, baseline, Fonts.LabelSemi, size, tint);
            ink.Text(value, x + labelWidth, baseline, Fonts.LabelSemi, rateSize, ReadingColour, maxWidth: textWidth);
        }
    }

    private void Network(SKRect area)
    {
        Panel(area, "NETWORK", Tone.Down);
        float titleSize = area.Width >= 290 ? 16 : 13;
        float left = area.Left + 26 + Ink.Measure("NETWORK", WorkshopSerif, titleSize);
        DrawNetworkReadings(left, area.Right - 11, area.Top + 19, area.Width >= 290 ? (CoolantBank || Instrument ? 15 : 13) : 11);
        var well = new SKRect(area.Left + 9, area.Top + 29, area.Right - 9, area.Bottom - 8);
        if (well.Height < 13) return;
        var net = visual.Net;
        if (Instrument)
        {
            DrawInstrument(well, "network",
                NetworkLevel(net?.DownBytesPerSecond, net?.LinkBitsPerSecond, net?.DownFill ?? 0),
                NetworkLevel(net?.UpBytesPerSecond, net?.LinkBitsPerSecond, net?.UpFill ?? 0));
            return;
        }
        if (CoolantBank)
        {
            DrawBankNetwork(well, NetworkLevel(net?.DownBytesPerSecond, net?.LinkBitsPerSecond, net?.DownFill ?? 0),
                NetworkLevel(net?.UpBytesPerSecond, net?.LinkBitsPerSecond, net?.UpFill ?? 0));
            return;
        }
        var art = Variant > 0 ? PaintConceptArt("network", well) : PaintArt("network", well);
        if (!Trails) return;
        float down = NetworkLevel(net?.DownBytesPerSecond, net?.LinkBitsPerSecond, net?.DownFill ?? 0);
        float up = NetworkLevel(net?.UpBytesPerSecond, net?.LinkBitsPerSecond, net?.UpFill ?? 0);
        if (Variant > 0) DrawWorkshopArtMotion(art, "network", down, outActivity: up);
        else NetworkMotion(art, down, up);
        LivingConcept(art, "network", down, up, 0);
    }

    private void DrawNetworkReadings(float left, float right, float baseline, float size)
    {
        ink.Owner = "NETWORK";
        var net = live.Net;
        float field = (right - left) / 2;
        float labelWidth = Math.Max(Ink.Measure("↓", Fonts.LabelSemi, size), Ink.Measure("↑", Fonts.LabelSemi, size)) + 4;
        float textWidth = field - labelWidth - 4;
        if (textWidth < 12) return;

        // Fit against the widest compact reading once, so a narrow panel never cuts a rate and the size stays steady.
        float rateSize = Math.Max(11, Math.Min(size, Fit("999.9Mb/s", size, textWidth, Fonts.LabelSemi)));
        Direction("↓", net?.DownBytesPerSecond, net?.Down, left, Teal);
        Direction("↑", net?.UpBytesPerSecond, net?.Up, left + field, Brass);

        void Direction(string arrow, double? bytes, string? fallback, float x, SKColor tint)
        {
            string value = fallback ?? "—";
            if (bytes is double rate && double.IsFinite(rate))
            {
                double mbits = Math.Max(0, rate) / 125_000;
                double count = mbits >= 1000 ? mbits / 1000 : mbits;
                string number = count.ToString("0.#");
                value = $"{number} {(mbits >= 1000 ? "Gbit/s" : "Mbit/s")}";
                if (Ink.Measure(value, Fonts.LabelSemi, rateSize) > textWidth)
                    value = $"{number}{(mbits >= 1000 ? "Gb/s" : "Mb/s")}";
            }
            ink.Text(arrow, x, baseline, Fonts.LabelSemi, size, tint);
            ink.Text(value, x + labelWidth, baseline, Fonts.LabelSemi, rateSize, ReadingColour, maxWidth: textWidth);
        }
    }

    private SKColor DriveTemperatureColour(double? temperature) =>
        Palette.Warned(ReadingColour, palette.TempK(temperature));
    private record struct Artwork(SKImage Image, SKRect Region)
    {
        public SKPoint Point(float x,float y) => new(Region.Left+x*Region.Width,Region.Top+y*Region.Height);
        public SKRect Box(float x,float y,float right,float bottom) => new(Point(x,y).X,Point(x,y).Y,Point(right,bottom).X,Point(right,bottom).Y);
        public SKRect Source(float x,float y,float right,float bottom) => new(x*Image.Width,y*Image.Height,right*Image.Width,bottom*Image.Height);
    }

    private Artwork PaintArt(string part, SKRect well)
    {
        string path = "real/" + (rack ? "rack/" : "glass/") + part + ".png";
        var image = Images.GetOrAdd(path, LoadArtwork);
        float s = Math.Min(well.Width/image.Width,well.Height/image.Height);
        var rectangle = SKRect.Create(well.MidX-image.Width*s/2,well.MidY-image.Height*s/2,image.Width*s,image.Height*s);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, ColorFilter = BackdropToBlack };
        var art = new Artwork(image,rectangle);
        if (!rack && part == "network")
        {
            using var silhouette = new SKPath();
            silhouette.AddOval(art.Box(.016f,0,.984f,.886f));
            silhouette.AddRect(art.Box(0,.746f,1,1));
            canvas.Save();
            canvas.ClipPath(silhouette,antialias:true);
            canvas.DrawImage(image,rectangle,paint);
            canvas.Restore();
        }
        else if (part == "core") canvas.DrawImage(image,rectangle,paint);
        else
        {
            canvas.SaveLayer(rectangle,null);
            canvas.DrawImage(image,rectangle,paint);
            float feather = Math.Min(rectangle.Width, rectangle.Height) * .07f;
            var l = rectangle.Left; var t = rectangle.Top; var r = rectangle.Right; var b = rectangle.Bottom;
            Feather(canvas, new SKRect(l,t,l+feather,b),new SKPoint(l,t),new SKPoint(l+feather,t));
            Feather(canvas, new SKRect(r-feather,t,r,b),new SKPoint(r,t),new SKPoint(r-feather,t));
            Feather(canvas, new SKRect(l,t,r,t+feather),new SKPoint(l,t),new SKPoint(l,t+feather));
            Feather(canvas, new SKRect(l,b-feather,r,b),new SKPoint(l,b),new SKPoint(l,b-feather));
            canvas.Restore();
        }
        return art;
    }

    private Artwork PaintConceptArt(string part, SKRect well)
    {
        var image = ConceptImage(ConceptArtIndex);
        var source = ConceptCrop(part, ConceptArtIndex, image);
        if (source.Width <= 0 || source.Height <= 0) return PaintArt(part,well);
        float scale = Math.Min(well.Width / source.Width,well.Height / source.Height);
        var rectangle = SKRect.Create(well.MidX-source.Width*scale/2,well.MidY-source.Height*scale/2,source.Width*scale,source.Height*scale);
        // Same as Coolant: the crop's own dark backdrop becomes black and its edge fades out,
        // so the hardware sits on the black tile instead of in a pasted-in rectangle.
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, ColorFilter = BackdropToBlack };
        using (new SKAutoCanvasRestore(canvas))
        {
            canvas.SaveLayer(rectangle, null);
            canvas.DrawImage(image,source,rectangle,paint);
            if (Variant == 11 && part == "cpu") RepairCapillaryCrop(image, source, rectangle);
            FeatherEdges(rectangle, Math.Min(rectangle.Width, rectangle.Height) * .07f);
        }
        return new Artwork(image,rectangle);
    }

    private SKImage ConceptImage(int index)
    {
        var entry = Designs.All.First(d => d.GlassworksVariant == index);
        string suffix = index == 10 ? "unified-chassis" : entry.Id["glassworks-".Length..];
        string key = $"concepts/{index:D2}-{suffix}.png";
        return Images.GetOrAdd(key, LoadArtwork);
    }

    private static SKImage LoadArtwork(string key)
    {
        using var stream = typeof(RealSidebar).Assembly.GetManifestResourceStream(Resources[key])
            ?? throw new InvalidDataException(key);
        using var source = SKImage.FromEncodedData(stream) ?? throw new InvalidDataException(key);
        using var surface = SKSurface.Create(new SKImageInfo(source.Width, source.Height));
        using var paint = new SKPaint { ColorFilter = ArtworkTone, BlendMode = SKBlendMode.Src };
        surface.Canvas.DrawImage(source, 0, 0, paint);
        if (key.StartsWith("concepts/", StringComparison.Ordinal) && int.TryParse(key.AsSpan(9, 2), out int variant))
            CleanConceptArtwork(surface, variant);
        return surface.Snapshot();
    }

    /// <summary>Source rectangles isolate only the hardware illustration from each accepted concept sheet.</summary>
    private static SKRect ConceptCrop(string part, int index, SKImage? image)
    {
        if (image != null && WidenedArtwork(index, part) is { } expanded)
        {
            var bounds = index <= ReferenceLayouts.Length
                ? B(ReferenceLayouts[index - 1].Left, 0, ReferenceLayouts[index - 1].Right, image.Height)
                : B(0, 0, image.Width, image.Height);
            return MapRect(expanded.Target, ReferenceCanvas, bounds);
        }
        if (index >= Designs.FirstHardwareVariant && image != null)
            return ToHardwareSource(HardwareLayouts[index - Designs.FirstHardwareVariant].Art(part), image);
        if (index > 10 && image != null)
        {
            var box = (index, part) switch
            {
                (11, "cpu") => CapillarySourceArtwork,
                (18, "drive") => B(18, 516, 272, 556),
                _ => WorkshopLayouts[index - 11].ArtFor(part)
            };
            return B(box.Left * image.Width / 380, box.Top * image.Height / 760,
                box.Right * image.Width / 380, box.Bottom * image.Height / 760);
        }
        // left, top, right, bottom as normalized coordinates; concept sheets use three aspect ratios.
        (float l,float t,float r,float b) = (index,part) switch
        {
            (1,"cpu") => (.10f,.085f,.90f,.275f), (1,"gpu") => (.06f,.50f,.94f,.575f), (1,"drive") => (.06f,.655f,.90f,.78f), (1,"network") => (.06f,.855f,.76f,.97f),
            (2,"cpu") => (.22f,.11f,.78f,.27f), (2,"gpu") => (.22f,.50f,.78f,.605f), (2,"drive") => (.22f,.68f,.70f,.80f), (2,"network") => (.21f,.875f,.79f,.955f),
            (3,"cpu") => (.03f,.105f,.97f,.29f), (3,"gpu") => (.03f,.535f,.97f,.61f), (3,"drive") => (.05f,.695f,.95f,.82f), (3,"network") => (.05f,.87f,.85f,.975f),
            (4,"cpu") => (.11f,.102f,.89f,.23f), (4,"gpu") => (.12f,.405f,.89f,.615f), (4,"drive") => (.075f,.71f,.82f,.82f), (4,"network") => (.085f,.865f,.76f,.975f),
            (5,"cpu") => (.25f,.08f,.76f,.255f), (5,"gpu") => (.18f,.43f,.84f,.55f), (5,"drive") => (.10f,.59f,.91f,.74f), (5,"network") => (.12f,.85f,.75f,.965f),
            (6,"cpu") => (.18f,.105f,.82f,.225f), (6,"gpu") => (.17f,.44f,.84f,.545f), (6,"drive") => (.17f,.610f,.69f,.672f), (6,"network") => (.15f,.81f,.84f,.95f),
            (7,"cpu") => (.10f,.115f,.90f,.24f), (7,"gpu") => (.09f,.46f,.91f,.58f), (7,"drive") => (.07f,.63f,.70f,.72f), (7,"network") => (.06f,.80f,.95f,.96f),
            (8,"cpu") => (.16f,.13f,.76f,.22f), (8,"gpu") => (.20f,.45f,.80f,.55f), (8,"drive") => (.175f,.622f,.762f,.707f), (8,"network") => (.20f,.84f,.78f,.925f),
            (9,"cpu") => (.225f,.11f,.765f,.275f), (9,"gpu") => (.21f,.51f,.78f,.605f), (9,"drive") => (.24f,.68f,.63f,.78f), (9,"network") => (.20f,.83f,.65f,.93f),
            (10,"cpu") => (.18f,.13f,.83f,.31f), (10,"gpu") => (.10f,.495f,.90f,.61f), (10,"drive") => (.18f,.64f,.78f,.755f), (10,"network") => (.16f,.84f,.78f,.94f),
            _ => (.1f,.1f,.9f,.9f)
        };
        float width = image?.Width ?? 1, height = image?.Height ?? 1;
        return new SKRect(l*width,t*height,r*width,b*height);
    }

    private static void Feather(SKCanvas canvas, SKRect rect, SKPoint edge, SKPoint inside)
    {
        using var shader = SKShader.CreateLinearGradient(edge,inside,[SKColors.Transparent,SKColors.White],[0f,1f],SKShaderTileMode.Clamp);
        using var mask = new SKPaint { BlendMode = SKBlendMode.DstIn, Shader = shader };
        canvas.DrawRect(rect,mask);
    }

    private string ProcessorUsage(Row? load) =>
        Sweep > 0 ? $"{ToFull(load?.Fill ?? 0) * 100:0}%" : load == null ? "—" : $"{load.Value}%";

    private SKColor ProcessorReadingColour(double? temperature, Row? load) =>
        Palette.Warned(ReadingColour, Math.Max(palette.TempK(temperature), palette.LoadK(ToFull(load?.Fill ?? 0))));

    private static float ProcessorReadingWidth(float size, bool clock = false) =>
        Ink.Measure(clock ? "100 °C    100%    10.00 GHz" : "100 °C    100%", Fonts.LabelSemi, size);

    private string HardwareName(bool gpu) =>
        settings.ShowHardwareNames ? (gpu ? live.GpuName : live.CpuName).Trim() : "";

    private void DrawHardwareName(string name, float left, float right, float baseline)
    {
        const float minimumSize = 11;
        float width = right - left;
        if (string.IsNullOrWhiteSpace(name) || width < 52) return;
        // A scaled (narrow) artwork draws the name larger in art units, so on screen it stays at the readable minimum.
        float scale = ink.TextBoundsTransform?.ScaleX ?? 1;
        float size = minimumSize / Math.Min(1, scale);
        bool narrow = scale < 1 || (!settings.Horizontal && !Full && settings.Width <= VitraSettings.MinSidebarWidth);
        if (Ink.Measure(name, Fonts.LabelSemi, size) > width)
        {
            if (name.StartsWith("AMD ", StringComparison.OrdinalIgnoreCase)) name = name[4..];
            if (name.StartsWith("NVIDIA ", StringComparison.OrdinalIgnoreCase)) name = name[7..];
            if (narrow && Ink.Measure(name, Fonts.LabelSemi, size) > width)
            {
                if (name.StartsWith("Intel ", StringComparison.OrdinalIgnoreCase)) name = name[6..];
                if (name.StartsWith("GeForce ", StringComparison.OrdinalIgnoreCase)) name = name[8..];
                if (name.StartsWith("Radeon ", StringComparison.OrdinalIgnoreCase)) name = name[7..];
                // Keep the model suffix visible when a long marketing name exhausts the header.
                while (Ink.Measure(name, Fonts.LabelSemi, size) > width)
                {
                    int firstSpace = name.IndexOf(' ');
                    if (firstSpace < 0) break;
                    name = name[(firstSpace + 1)..].TrimStart();
                }
            }
        }
        // Still too long: "RTX 4080" reads better than "GeForce RTX 4…".
        if (Ink.Measure(name, Fonts.LabelSemi, size) > width)
            foreach (string brand in new[] { "GeForce ", "Radeon " })
                if (name.StartsWith(brand, StringComparison.OrdinalIgnoreCase) && name.Length > brand.Length + 3)
                {
                    name = name[brand.Length..];
                    break;
                }
        ink.Text(name, left, baseline, Fonts.LabelSemi, size, CaptionColour, maxWidth: width);
    }
    private float HeatLevel(double? temp) => settings.TempGradient ? Math.Max(Sweep, Unit(((temp ?? 40) - 40) / 55)) : 0;
    // How much a drive or network part moves: by the transfer itself, not by its share of the link or of the fastest
    // transfer seen, so an everyday download or copy shows. 1 MB/s is a gentle stir, 10 MB/s clearly busy, 50 MB/s full.
    internal static double TransferMotion(double? bytes, double fallback) =>
        bytes is double b && double.IsFinite(b) && b >= 0 ? Math.Log10(1 + b / 262144) / Math.Log10(1 + 52428800 / 262144.0) : fallback;
    private float NetworkLevel(double? bytes,double? bits,double fallback) => ToFull(TransferMotion(bytes, fallback));
    private float DriveLevel(DriveRow? drive, bool write) =>
        ToFull(write ? TransferMotion(drive?.WriteBytes, drive?.WriteFill ?? 0) : TransferMotion(drive?.ReadBytes, drive?.ReadFill ?? 0));
    private float ToFull(double normal) => Unit(normal + (1-normal)*Sweep);
    private static float Unit(double value) => double.IsFinite(value) ? (float)Math.Clamp(value,0,1) : 0;
}
