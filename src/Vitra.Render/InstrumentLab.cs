using System.Globalization;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed class InstrumentLab(SKCanvas canvas, Ink ink, Readout live, Readout visual, VitraSettings settings, int variant, float time)
{
    private static readonly SKColor Background = new(0, 0, 0);
    private static readonly SKColor Panel = new(0, 0, 0);
    private static readonly SKColor Edge = new(67, 72, 60);
    private static readonly SKColor Gold = new(209, 182, 136);
    private static readonly SKColor Light = new(242, 232, 212);
    private static readonly SKColor Muted = new(170, 192, 184);
    private static readonly SKColor Down = new(144, 219, 223);
    private static readonly SKColor Up = new(235, 182, 107);
    private static readonly SKColor Hot = new(229, 94, 79);
    private static readonly Dictionary<string, SKImage?> Art = new(StringComparer.Ordinal);
    internal static void ClearCache() { lock (Art) Art.Clear(); }
    private static readonly int[] GpuStyles = { 0, 2, 1, 3, 4, 5, 3, 4, 1, 5, 2 };

    // Regions are normalized to each artwork. Multiple chambers share the device's signal.
    private static readonly SKRect[][] CpuChambers =
    {
        new[] { R(.24f,.11f,.74f,.75f) },
        new[] { R(.23f,.46f,.67f,.42f) },
        new[] { R(.16f,.25f,.20f,.59f), R(.59f,.25f,.20f,.59f) },
        Array.Empty<SKRect>(),
        new[] { R(.25f,.60f,.65f,.32f) },
        Array.Empty<SKRect>(),
        new[] { R(.50f,.24f,.31f,.24f), R(.50f,.59f,.31f,.24f) },
        new[] { R(.15f,.48f,.68f,.31f) },
        new[] { R(.14f,.39f,.73f,.47f) },
        Array.Empty<SKRect>(),
        new[] { R(.31f,.51f,.40f,.30f) },
        new[] { R(.18f,.20f,.23f,.61f), R(.65f,.20f,.23f,.61f) },
        new[] { R(.16f,.29f,.67f,.55f) },
        new[] { R(.08f,.21f,.85f,.64f) },
        new[] { R(.18f,.17f,.21f,.20f), R(.15f,.62f,.74f,.23f) },
        new[] { R(.14f,.24f,.74f,.44f) },
        new[] { R(.32f,.11f,.36f,.17f), R(.49f,.43f,.38f,.15f), R(.31f,.74f,.46f,.16f) },
        new[] { R(.32f,.31f,.35f,.41f) },
        new[] { R(.23f,.23f,.53f,.56f) },
        new[] { R(.29f,.37f,.51f,.44f) },
        new[] { R(.14f,.43f,.72f,.43f) }
    };
    private static readonly SKRect[][] GpuChambers =
    {
        new[] { R(.39f,.18f,.49f,.56f) },
        new[] { R(.24f,.22f,.25f,.52f), R(.61f,.22f,.24f,.52f) },
        new[] { R(.16f,.20f,.73f,.52f) },
        new[] { R(.23f,.15f,.65f,.25f), R(.23f,.52f,.65f,.27f) },
        new[] { R(.38f,.30f,.34f,.36f) },
        new[] { R(.18f,.14f,.73f,.24f), R(.18f,.52f,.73f,.24f) }
    };
    private static readonly SKRect[][] DedicatedGpuChambers =
    {
        new[] { R(.23f,.37f,.27f,.37f), R(.53f,.37f,.26f,.37f) },
        new[] { R(.23f,.20f,.62f,.62f) },
        new[] { R(.16f,.25f,.69f,.55f) },
        new[] { R(.25f,.36f,.58f,.45f) },
        new[] { R(.22f,.41f,.60f,.35f) },
        new[] { R(.19f,.27f,.18f,.45f), R(.45f,.27f,.19f,.45f), R(.71f,.27f,.19f,.45f) },
        new[] { R(.41f,.22f,.43f,.19f), R(.41f,.59f,.43f,.19f) },
        new[] { R(.10f,.24f,.82f,.49f) },
        new[] { R(.20f,.26f,.08f,.19f), R(.78f,.26f,.08f,.19f), R(.20f,.48f,.66f,.24f) },
        new[] { R(.18f,.39f,.65f,.38f) }
    };

    private float Clock => settings.Animation ? time : 0;
    private float CpuLoad => Load(visual.CpuRows, "cpu.load");
    private float GpuLoad => Load(visual.GpuRows, "gpu.load");

    public void Draw(float width, float height)
    {
        using var bg = new SKPaint { Color = Background };
        canvas.DrawRect(0, 0, width, height, bg);
        float w = Math.Max(1, Math.Min(width - 22, 760));
        // the panels run down to the bottom edge: no empty strip below the network
        var bounds = SKRect.Create((width - w) / 2, 52, w, Math.Max(1, height - 60));
        if (settings.Horizontal || bounds.Height < 425)
        {
            DrawBar(SKRect.Create(12, bounds.Top, Math.Max(1, width - 24), bounds.Height));
            return;
        }

        var content = new Func<SKRect, bool>[]
        {
            b => Device(b, false),
            Cores,
            b => Device(b, true),
            Memory,
            Drives,
            Network
        };
        var weights = new[] { 20f, Math.Min(26, 13f + Math.Max(0, live.Cores.Count - 16) * .26f), 23f, 10f, 19f, 15f };
        float sum = weights.Sum();
        float y = bounds.Top;
        for (int i = 0; i < content.Length; i++)
        {
            float h = bounds.Height * weights[i] / sum;
            var block = SKRect.Create(bounds.Left, y, w, Math.Max(1, h - (i == content.Length - 1 ? 0 : 4)));
            Frame(block);
            content[i](block);
            y += h;
        }
    }

    private bool Device(SKRect b, bool gpu)
    {
        bool sweep = visual.DesignSweepAmount > 0;
        var hero = gpu ? (sweep ? visual.Gpu : live.Gpu) : (sweep ? visual.Cpu : live.Cpu);
        var rows = gpu ? live.GpuRows : live.CpuRows;
        string prefix = gpu ? "gpu." : "cpu.";
        string name = gpu ? live.GpuName : live.CpuName;
        ink.Owner = gpu ? "lab-gpu" : "lab-cpu";
        Label(gpu ? "GPU" : "CPU", b.Left + 10, b.Top + 19, 15, Gold, 44);
        Label(name, b.Left + 54, b.Top + 19, 12, Muted, b.Width - 64);

        // narrow sidebars give the values more room than the picture
        // the GPU pictures are wide and flat, so they get a little more width than the CPU
        float leftWidth = b.Width * (b.Width < 330 ? (gpu ? .48f : .44f) : (gpu ? .60f : .54f));
        var picture = new SKRect(b.Left + 7, b.Top + 27, b.Left + leftWidth, b.Bottom - 7);
        // the heat glow, steam and sparks stay inside this panel
        canvas.Save();
        canvas.ClipRect(new SKRect(b.Left + 1, b.Top + 1, b.Right - 1, b.Bottom - 1));
        DeviceArt(picture, gpu);
        canvas.Restore();

        float detailsLeft = b.Left + leftWidth + 9;
        float detailsWidth = Math.Max(1, b.Right - detailsLeft - 9);
        var load = rows.FirstOrDefault(r => r.Key == prefix + "load");
        string tempText = Temp(hero?.Temp);
        string loadText = sweep && load != null
            ? $"{Math.Round((gpu ? GpuLoad : CpuLoad) * 100):0}%"
            : Value(load, "—");
        // temperature and load share one size, the largest at which both fit (load can reach 100%)
        float highSize = Math.Clamp(b.Height * .13f, 15, 30);
        highSize = Math.Min(highSize, .94f * highSize * detailsWidth * .58f / Math.Max(1, Ink.Measure(tempText, Fonts.NumberBold, highSize)));
        highSize = Math.Max(13, Math.Min(highSize, .94f * highSize * detailsWidth * .40f / Math.Max(1, Ink.Measure("100%", Fonts.NumberBold, highSize))));
        float highY = b.Top + 30 + highSize;
        Label(tempText, detailsLeft, highY, highSize, Light, detailsWidth * .58f);
        Label(loadText, b.Right - 9, highY, highSize, Light, detailsWidth * .40f, Align.Right);
        if (b.Height < 100) return true;
        Label("Temperature", detailsLeft, highY + 15, 11, Muted, detailsWidth * .58f);
        Label("Load", b.Right - 9, highY + 15, 11, Muted, detailsWidth * .40f, Align.Right);
        float lineY = highY + 23;
        using (var line = new SKPaint { IsAntialias = true, Color = Edge, StrokeWidth = .75f })
            canvas.DrawLine(detailsLeft, lineY, b.Right - 9, lineY, line);

        Row? fan = gpu ? rows.FirstOrDefault(r => r.Key == "fan.gpu") :
            rows.FirstOrDefault(r => r.Tone == Tone.Fan);
        var metrics = new List<(string Label, Row? Value)>
        {
            ("Clock", rows.FirstOrDefault(r => r.Key == prefix + "clock")),
            ("Volt", rows.FirstOrDefault(r => r.Key == prefix + "voltage")),
            ("Fan", fan),
            ("Power", rows.FirstOrDefault(r => r.Key == prefix + "power"))
        };
        if (gpu)
        {
            metrics.Add(("Hotspot", rows.FirstOrDefault(r => r.Key == "gpu.hotspot")));
            metrics.Add(("Mem temp", rows.FirstOrDefault(r => r.Key == "gpu.memjunction")));
            metrics.Add(("VRAM", rows.FirstOrDefault(r => r.Key == "gpu.vram")));
        }
        var visible = metrics.Where(m => m.Value != null).ToArray();
        if (visible.Length == 0) return true;
        int columns = detailsWidth >= 230 ? 3 : 2;
        int lines = (visible.Length + columns - 1) / columns;
        float top = lineY + 6, room = b.Bottom - 8 - top;
        float rowHeight = Math.Min(48, room / lines);
        if (rowHeight < 25) { lines = Math.Max(1, (int)(room / 25)); rowHeight = room / lines; }
        float valueSize = Math.Clamp(rowHeight * .4f, 12, 17);
        float cell = detailsWidth / columns;
        for (int i = 0; i < visible.Length && i / columns < lines; i++)
        {
            float y = top + i / columns * rowHeight + (rowHeight - 12 - valueSize) / 2;
            float x = detailsLeft + i % columns * cell;
            Label(visible[i].Label, x, y + 11, 11, Muted, cell - 4);
            Label(Value(visible[i].Value, ""), x, y + 13 + valueSize, valueSize, Light, cell - 4);
        }
        return true;
    }

    private bool Cores(SKRect b)
    {
        ink.Owner = "lab-cores";
        var cores = live.Cores;
        var animated = visual.Cores;
        int count = cores.Count;
        float cellWidth = (b.Width - 20) / 16;
        bool showUnits = Ink.Measure("100%", Fonts.NumberBold, 11) <= cellWidth - 1;
        Label(showUnits ? "CORES" : "CORES (%)", b.Left + 10, b.Top + 19, 15, Gold, 100);
        Label(count == 0 ? "—" : $"{count} cores", b.Right - 10, b.Top + 19, 12, Muted, b.Width - 90, Align.Right);
        if (count == 0) return true;
        const int columns = 16;
        int lines = (count + columns - 1) / columns;
        float cellHeight = Math.Max(0, b.Height - 28) / lines;
        var tubeCold = LoadArt(Metal("core-cold.png"));
        var tubeHot = LoadArt(Metal("core-hot.png"));
        var tubeEmpty = LoadArt(Metal("core-dry.png"));
        if (tubeCold == null || tubeHot == null || tubeEmpty == null) return true;

        for (int i = 0; i < count; i++)
        {
            float x = b.Left + 10 + cellWidth * (i % columns + .5f);
            float y = b.Top + 26 + cellHeight * (i / columns);
            bool showValue = cellHeight >= 26 && cellWidth >= 15;
            float artHeight = Math.Max(1, cellHeight - (showValue ? 16 : 2));
            var glass = Fit(tubeEmpty, SKRect.Create(x - cellWidth * .46f, y, cellWidth * .92f, artHeight));
            DrawImage(tubeEmpty, glass);
            float fill = Fraction((i < animated.Count ? animated[i] : cores[i]) / 100);
            var inside = new SKRect(glass.Left + glass.Width * .18f, glass.Top + glass.Height * .17f,
                glass.Right - glass.Width * .18f, glass.Top + glass.Height * .84f);
            float level = inside.Bottom - inside.Height * fill;
            using (var restore = new SKAutoCanvasRestore(canvas))
            {
                canvas.ClipRect(new SKRect(inside.Left, level, inside.Right, inside.Bottom), SKClipOperation.Intersect, true);
                DrawImage(tubeCold, glass);
                float mix = settings.TempGradient ? Heat(visual.Cpu?.Temp) : 0;   // colour by temperature off: the tubes stay cool-coloured
                if (mix > 0) DrawImage(tubeHot, glass, (byte)(mix * 255));
                if (settings.Animation) Bubbles(inside, level, mix, fill, i + 7, 3);
            }
            if (showValue)
            {
                string percent = $"{Math.Round(cores[i]):0}{(showUnits ? "%" : "")}";
                Label(percent, x, y + cellHeight - 3, 11, Light, cellWidth - 1, Align.Center);
            }
        }
        return true;
    }

    private bool Memory(SKRect b)
    {
        ink.Owner = "lab-ram";
        Label("RAM", b.Left + 10, b.Top + 19, 15, Gold, 58);
        string ram = live.Ram is { } value ? $"{value.Value} {live.RamTotal} · {value.Fill * 100:0}%" : "—";
        Label(ram, b.Right - 10, b.Top + 19, 14, Light, b.Width - 80, Align.Right);
        var art = ArtBox("ram.webp", new(b.Left + 8, b.Top + 26, b.Right - 8, b.Bottom - 6));
        {
            using var tube = new SKPath(); tube.MoveTo(.09f, .27f); tube.LineTo(.91f, .27f);
            float fill = visual.Ram is { } rv ? Fraction(rv.Fill) : .3f;
            ChannelFlow(art, tube, art.Height * .09f, Down, .3f + 1.4f * fill, 3);
        }
        return true;
    }

    private bool Drives(SKRect b)
    {
        ink.Owner = "lab-nvme";
        Label("NVMe", b.Left + 10, b.Top + 19, 15, Gold, 62);
        int count = live.Drives.Count;
        float column = (b.Width - 21) / 2;
        bool narrow = column < 150;          // read and write each get their own line
        float card = narrow ? 70 : 58;
        // the drive cards take what they need, the picture fills the rest
        int fit = Math.Max(1, (int)((b.Height - 26 - 60) / (card + 5)));
        int cardRows = Math.Min(fit, Math.Max(1, (count + 1) / 2));
        float cardsTop = b.Bottom - 6 - cardRows * (card + 5) + 5;
        var art = ArtBox("nvme.webp", new(b.Left + 8, b.Top + 26, b.Right - 8, cardsTop - 6));
        var driveVisual = visual.Drives.FirstOrDefault();
        if (driveVisual != null)
        {
            using var u = new SKPath();
            u.MoveTo(.80f, .26f); u.LineTo(.42f, .26f); u.CubicTo(.33f, .26f, .33f, .59f, .42f, .59f); u.LineTo(.80f, .59f);
            float dh = Fraction(((live.Drives.FirstOrDefault()?.Temp ?? 40) - 30) / 40);
            if (!settings.TempGradient) dh = 0;
            ChannelFlow(art, u, art.Height * .08f, Blend(Down, Hot, dh), .3f + 2f * Fraction(Math.Max(RealSidebar.TransferMotion(driveVisual.ReadBytes, driveVisual.ReadFill), RealSidebar.TransferMotion(driveVisual.WriteBytes, driveVisual.WriteFill))), 5);
        }
        int capacity = cardRows * 2;
        if (count > capacity) Label($"+{count - capacity} more", b.Right - 10, b.Top + 19, 12, Muted, 80, Align.Right);
        foreach (var (drive, i) in live.Drives.Take(capacity).Select((d, index) => (d, index)))
        {
            var box = SKRect.Create(b.Left + 8 + (i % 2) * (column + 5), cardsTop + (i / 2) * (card + 5), column, card);
            using (var fill = new SKPaint { IsAntialias = true, Color = Background })
                canvas.DrawRoundRect(box, 4, 4, fill);
            using (var edge = new SKPaint { IsAntialias = true, Color = Edge, Style = SKPaintStyle.Stroke, StrokeWidth = .75f })
                canvas.DrawRoundRect(box, 4, 4, edge);
            float half = (box.Width - 16) / 2;
            Label(drive.Letters, box.Left + 8, box.Top + 16, 13, Light, half);
            Label(Temp(drive.Temp), box.Right - 8, box.Top + 16, 12, Muted, half, Align.Right);
            if (narrow)
            {
                Label($"R {drive.Read}", box.Left + 8, box.Top + 32, 12, Down, box.Width - 16);
                Label($"W {drive.Write}", box.Left + 8, box.Top + 47, 12, Up, box.Width - 16);
            }
            else
            {
                Label($"R {drive.Read}", box.Left + 8, box.Top + 33, 12, Down, half);
                Label($"W {drive.Write}", box.Right - 8, box.Top + 33, 12, Up, half, Align.Right);
            }
            if (drive.UsedPercent is double used)
            {
                float barY = box.Bottom - 15;
                var bar = SKRect.Create(box.Left + 8, barY, box.Width * .4f, 4);
                using var track = new SKPaint { IsAntialias = true, Color = Edge };
                canvas.DrawRoundRect(bar, 2, 2, track);
                track.Color = Gold;
                canvas.DrawRoundRect(SKRect.Create(bar.Left, bar.Top, bar.Width * Fraction(used / 100), bar.Height), 2, 2, track);
                Label($"{used:0}% used", box.Right - 8, barY + 7, 11, Muted, box.Width * .52f, Align.Right);
            }
        }
        return true;
    }

    private bool Network(SKRect b)
    {
        ink.Owner = "lab-network";
        Label("NETWORK", b.Left + 10, b.Top + 19, 15, Gold, 100);
        var net = live.Net;
        if (net?.Link is string link) Label($"Link {link}", b.Right - 10, b.Top + 19, 12, Muted, b.Width - 115, Align.Right);
        float split = b.Left + b.Width * .54f;
        var art = ArtBox("network.webp", new(b.Left + 8, b.Top + 27, split, b.Bottom - 7));
        if (settings.Animation && visual.Net is { } n)
        {
            Flow(art, .34f, Down, Fraction(RealSidebar.TransferMotion(n.DownBytesPerSecond, n.DownFill)), false);
            Flow(art, .70f, Up, Fraction(RealSidebar.TransferMotion(n.UpBytesPerSecond, n.UpFill)), true);
        }

        float left = split + 9, width = b.Right - left - 10;
        bool today = b.Height >= 110 && net?.Today is { Length: > 0 };
        int slots = today ? 3 : 2;
        float top = b.Top + 28, slot = (b.Bottom - 6 - top) / slots;
        float size = Math.Clamp(slot * .34f, 13, 22);
        void Rate(int i, string caption, string? value, SKColor tint)
        {
            float y = top + i * slot + (slot - 13 - size) / 2;
            Label(caption, left, y + 11, 11, Muted, width);
            Label(value ?? "—", left, y + 14 + size, size, tint, width);
        }
        Rate(0, "↓ Download", net?.Down, Down);
        Rate(1, "↑ Upload", net?.Up, Up);
        if (today) Rate(2, "Today", net!.Today!.StartsWith("Today ") ? net.Today[6..] : net.Today, Light);
        return true;
    }

    private void DrawBar(SKRect bounds)
    {
        if (bounds.Height < 36) return;
        var cpuLoad = live.CpuRows.FirstOrDefault(r => r.Key == "cpu.load");
        var gpuLoad = live.GpuRows.FirstOrDefault(r => r.Key == "gpu.load");
        bool sweep = visual.DesignSweepAmount > 0;
        string cpuLabel = sweep && cpuLoad != null ? $"{Math.Round(CpuLoad * 100):0}%" : Value(cpuLoad, "—");
        string gpuLabel = sweep && gpuLoad != null ? $"{Math.Round(GpuLoad * 100):0}%" : Value(gpuLoad, "—");
        Row? Find(IReadOnlyList<Row> rows, string key) => rows.FirstOrDefault(r => r.Key == key);
        var drive = live.Drives.FirstOrDefault();
        var net = live.Net;
        float cell = bounds.Width / 6;
        for (int i = 0; i < 6; i++)
        {
            var block = new SKRect(bounds.Left + cell * i, bounds.Top, bounds.Left + cell * (i + 1) - 5, bounds.Bottom);
            Frame(block);
            if (i == 1) { Cores(block); continue; }
            ink.Owner = "lab-bar";
            (string Title, string Art, (string Caption, string Value, SKColor Tint)[] Lines) section = i switch
            {
                0 => ("CPU", "cpu", new[] { ("Temperature", Temp((sweep ? visual.Cpu : live.Cpu)?.Temp), Light), ("Load", cpuLabel, Light),
                    ("Clock", Value(Find(live.CpuRows, "cpu.clock"), "—"), Light), ("Power", Value(Find(live.CpuRows, "cpu.power"), "—"), Light) }),
                2 => ("GPU", "gpu", new[] { ("Temperature", Temp((sweep ? visual.Gpu : live.Gpu)?.Temp), Light), ("Load", gpuLabel, Light),
                    ("Clock", Value(Find(live.GpuRows, "gpu.clock"), "—"), Light), ("Power", Value(Find(live.GpuRows, "gpu.power"), "—"), Light) }),
                3 => ("RAM", "ram.webp", new[] { ("Used", live.Ram is { } ram ? $"{ram.Value} {live.RamTotal}" : "—", Light),
                    ("Load", live.Ram is { } ramLoad ? $"{ramLoad.Fill * 100:0}%" : "—", Light) }),
                4 => ("NVMe", "nvme.webp", drive == null ? new[] { ("Drive", "—", Light) } : new[] { (drive.Letters, Temp(drive.Temp), Light),
                    ("Read", drive.Read, Down), ("Write", drive.Write, Up) }),
                _ => ("NETWORK", "network.webp", new[] { ("↓ Download", net?.Down ?? "—", Down), ("↑ Upload", net?.Up ?? "—", Up) })
            };
            Label(section.Title, block.Left + 8, block.Top + 18, 14, Gold, block.Width - 16);
            var body = new SKRect(block.Left + 6, block.Top + 25, block.Right - 6, block.Bottom - 6);
            float textLeft = body.Left + 2;
            if (body.Width >= 190 && body.Height >= 40)
            {
                var artBox = new SKRect(body.Left, body.Top, body.Left + body.Width * .5f, body.Bottom);
                if (section.Art is "cpu" or "gpu") DeviceArt(artBox, section.Art == "gpu");
                else ArtBox(section.Art, artBox);
                textLeft = artBox.Right + 8;
            }
            float room = body.Right - textLeft - 2;
            int lines = Math.Max(1, Math.Min(section.Lines.Length, (int)(body.Height / 27)));
            float slot = body.Height / lines;
            float size = Math.Clamp(slot * .42f, 12, 18);
            for (int k = 0; k < lines; k++)
            {
                var (caption, value, tint) = section.Lines[k];
                float y = body.Top + k * slot + (slot - 11 - size) / 2;
                Label(caption, textLeft, y + 10, 11, Muted, room);
                Label(value, textLeft, y + 12 + size, size, tint, room);
            }
        }
    }

    private void DeviceArt(SKRect b, bool gpu)
    {
        bool dedicatedGpu = gpu && variant >= GpuStyles.Length;
        string key = !gpu ? $"cpu-{variant:00}.webp"
            : dedicatedGpu ? $"gpu-{variant:00}.webp" : $"gpu-{GpuStyles[variant]}.webp";
        var fitted = ArtBox(key, b);
        float load = gpu ? GpuLoad : CpuLoad;
        float heat = Heat(gpu ? visual.Gpu?.Temp : visual.Cpu?.Temp);
        var chambers = !gpu ? CpuChambers[variant] : dedicatedGpu
            ? DedicatedGpuChambers[variant - GpuStyles.Length] : GpuChambers[GpuStyles[variant]];
        if (fitted.Width >= 110 && fitted.Height >= 43)
        {
            using var tag = new SKPaint { IsAntialias = true, Color = new SKColor(9, 20, 20, 235) };
            canvas.DrawRoundRect(SKRect.Create(fitted.Left + 3, fitted.Top + 2, 24, 15), 3, 3, tag);
            Label("IN", fitted.Left + 7, fitted.Top + 14, 11, Down, 20);
        }
        if (chambers.Length == 0 && !gpu && Channels(variant) is { } channel)
        {
            // serpentine, ring and helix blocks: the coolant runs through the channels and takes the temperature colour
            using (channel.Path)
                ChannelFlow(fitted, channel.Path, fitted.Height * channel.Width, Blend(Down, Hot, heat), .3f + 1.6f * load, variant, Math.Min(1, heat * 1.1f));
            return;
        }
        if (chambers.Length == 0)
        {
            if (settings.Animation)
            {
                Flow(fitted, .43f, Blend(Down, Hot, heat), load, false);
                Flow(fitted, .66f, Blend(Down, Hot, heat), load, true);
            }
            return;
        }
        using (var restore = new SKAutoCanvasRestore(canvas))
        {
            if (variant == 18)
            {
                using var divider = new SKPath();
                var a = gpu ? new SKPoint(.57f, .22f) : new SKPoint(.69f, .23f);
                var btm = gpu ? new SKPoint(.43f, .76f) : new SKPoint(.38f, .83f);
                divider.MoveTo(Project(fitted, a));
                divider.LineTo(Project(fitted, new SKPoint(a.X + .025f, a.Y)));
                divider.LineTo(Project(fitted, new SKPoint(btm.X + .025f, btm.Y)));
                divider.LineTo(Project(fitted, btm));
                divider.Close();
                canvas.ClipPath(divider, SKClipOperation.Difference, true);
            }
            double? temp = gpu ? visual.Gpu?.Temp : visual.Cpu?.Temp;
            for (int i = 0; i < chambers.Length; i++)
                Lake(Project(fitted, chambers[i]), heat, load, i + variant * 13, temp, $"lab{variant}{(gpu ? 'g' : 'c')}{i}");
        }
        if (gpu || !settings.Animation) return;
        var tint = Blend(Down, Hot, heat);
        switch (variant)
        {
            case 14:
                Cascade(fitted, new(.39f, .36f), new(.47f, .73f), tint, load);
                break;
            case 16:
                Cascade(fitted, new(.56f, .25f), new(.68f, .41f), tint, load);
                Cascade(fitted, new(.61f, .56f), new(.51f, .72f), tint, load);
                break;
            case 20:
                Cascade(fitted, new(.36f, .22f), new(.46f, .49f), tint, load);
                Cascade(fitted, new(.56f, .41f), new(.67f, .74f), tint, load);
                break;
        }
    }

    private void Cascade(SKRect art, SKPoint inlet, SKPoint outlet, SKColor tint, float load)
    {
        using var path = new SKPath();
        path.MoveTo(Project(art, inlet));
        path.CubicTo(Project(art, new SKPoint(outlet.X, inlet.Y)),
            Project(art, new SKPoint(outlet.X, (inlet.Y + outlet.Y) / 2)), Project(art, outlet));
        using var paint = new SKPaint
        {
            IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round,
            StrokeWidth = Math.Max(1, art.Width * (.009f + .016f * load)),
            Color = tint.WithAlpha((byte)(58 + 92 * load))
        };
        canvas.DrawPath(path, paint);
        Pulse(path, tint, .12f + .88f * load, false);
    }


    private void Lake(SKRect r, float heat, float load, int seed, double? temp, string key)
    {
        if (r.Width < 4 || r.Height < 4) return;
        float rawHeat = heat;
        if (!settings.TempGradient) heat = 0;   // colour by temperature off: the coolant keeps its colour
        float t = Clock + seed * .68f;
        // the same water as the other glass designs: it fills up at start, sloshes and splashes when the value jumps,
        // pulses on a load spike, boils over when hot, freezes when cold
        double target = (.16 + .69 * load) * SmartFx.BootFactor(settings, seed);
        var (fill, velocity) = Fx.Level(key, target, Clock, settings.FxSlosh && settings.Animation);
        var state = SmartFx.Track(key, Clock, fill, temp, load, settings);
        var kind = SmartFx.Active(state, Clock, settings);
        float level = r.Bottom - r.Height * (float)Math.Clamp(fill, 0, 1.02);
        float tilt = (float)Math.Clamp(velocity * .12, -.08, .08) * r.Height;
        float Surf(float f) => level + (f - .5f) * tilt
            + (settings.Animation ? MathF.Sin(f * 8 - t * 3) * r.Height * (.018f + .07f * load) * (.3f + 1.9f * rawHeat)
                + MathF.Sin(f * 19 + t * 5.3f) * r.Height * .03f * rawHeat * rawHeat : 0);
        var shade = Blend(new SKColor(26, 140, 151), new SKColor(197, 53, 43), heat);
        if (!settings.Colourful) shade = Blend(key.Contains('g') ? new SKColor(40, 110, 220) : new SKColor(214, 160, 60), new SKColor(197, 53, 43), heat);
        var glass = new SmartFx.Glass(r, level, new[] { (r.Left + 1, r.Right - 1) },
            Math.Clamp(Math.Min(r.Width, r.Height) / 80f, .35f, 1f), Blend(Down, Hot, heat));   // small chambers: small splashes
        using (var restore = new SKAutoCanvasRestore(canvas))
        {
            using var cavity = new SKPath();
            cavity.AddRoundRect(r, Math.Min(5, r.Width * .09f), Math.Min(5, r.Height * .12f));
            canvas.ClipPath(cavity, SKClipOperation.Intersect, true);
            using var crest = new SKPath();
            for (int i = 0; i <= 24; i++)
            {
                float f = i / 24f;
                float x = r.Left + r.Width * f;
                if (i == 0) crest.MoveTo(x, Surf(f)); else crest.LineTo(x, Surf(f));
            }
            using var liquid = new SKPath(crest);
            liquid.LineTo(r.Right, r.Bottom);
            liquid.LineTo(r.Left, r.Bottom);
            liquid.Close();
            using var gradient = SKShader.CreateLinearGradient(new SKPoint(r.Left, level), new SKPoint(r.Left, r.Bottom),
                new[] { shade.WithAlpha(133), shade.WithAlpha(201), shade.WithAlpha(125) }, null, SKShaderTileMode.Clamp);
            using (var fillPaint = new SKPaint { IsAntialias = true, Shader = gradient }) canvas.DrawPath(liquid, fillPaint);
            using var shine = new SKPaint { IsAntialias = true, Color = Blend(Down, Hot, heat).WithAlpha(173), Style = SKPaintStyle.Stroke, StrokeWidth = .8f };
            canvas.DrawPath(crest, shine);
            if (kind is SmartFx.Kind.Pulse or SmartFx.Kind.Freeze or SmartFx.Kind.Boil)
            {
                canvas.Save();
                canvas.ClipPath(liquid, SKClipOperation.Intersect, true);
                SmartFx.Inside(canvas, glass, state, kind, Clock, load, temp, settings, seed);
                canvas.Restore();
            }
            if (settings.Animation)
            {
                var (count, _) = SmartFx.BubbleScale(load, settings);
                Bubbles(r, level, heat, load, seed, Math.Clamp((int)(r.Width / 8 * count), 3, 26));
                if (load >= .02f)
                {
                    using var jet = new SKPath();
                    float start = r.Top + r.Height * .29f;
                    jet.MoveTo(r.Left + 1, start);
                    jet.CubicTo(r.Left + r.Width * .10f, start, r.Left + r.Width * .28f, start, r.Left + r.Width * .30f, Surf(.30f));
                    shine.Color = Blend(Down, Hot, heat).WithAlpha((byte)(46 + load * 140));
                    shine.StrokeWidth = .7f + load;
                    canvas.DrawPath(jet, shine);
                    Pulse(jet, Blend(Down, Hot, heat), load, false);
                }
            }
        }
        GlassWeather(r, level, rawHeat, seed);
        // over the glass: splashes, the pour at start, steam, frost and sparks
        SmartFx.Outside(canvas, glass, state, kind, Clock, settings, seed);
        if (SmartFx.Booting(settings)) SmartFx.Pour(canvas, glass, Clock, settings, seed);
        Fx.Liquid(canvas, r, level, temp, load, Clock, settings, seed, steam: kind != SmartFx.Kind.Boil);
    }

    private void GlassWeather(SKRect r, float level, float heat, int seed)
    {
        float t = Clock;
        // hot: the glass above the water steams up from the inside
        float fog = settings.FxSteam ? Math.Clamp((heat - .45f) / .4f, 0, 1) : 0;
        if (fog > 0 && level > r.Top + 2)
        {
            canvas.Save();
            canvas.ClipRect(new SKRect(r.Left, r.Top, r.Right, level + 2));
            using var mist = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(2, r.Height * .12f)) };
            for (int i = 0; i < 7; i++)
            {
                float x = r.Left + r.Width * Frac(i * .37f + t * (.03f + .01f * i) + seed * .1f);
                float y = r.Top + (level - r.Top) * (.35f + .4f * Frac(i * .61f));
                mist.Color = SKColors.White.WithAlpha((byte)(70 * fog));
                canvas.DrawOval(x, y, r.Width * .16f, (level - r.Top) * .45f, mist);
            }
            using var haze = new SKPaint { Color = SKColors.White.WithAlpha((byte)(40 * fog)) };
            canvas.DrawRect(new SKRect(r.Left, r.Top, r.Right, level), haze);
            canvas.Restore();
        }
        // cooler: drops of condensation run slowly down the outside of the glass
        float wet = settings.FxFrost ? Math.Clamp((.6f - heat) / .3f, 0, 1) : 0;
        if (wet > 0)
        {
            using var drop = new SKPaint { IsAntialias = true };
            using var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .5f, Color = SKColors.White.WithAlpha((byte)(150 * wet)) };
            int n = Math.Clamp((int)(r.Width / 6), 4, 22);
            for (int i = 0; i < n; i++)
            {
                float x = r.Left + r.Width * (.05f + .9f * Frac(i * .618f + seed * .13f));
                bool runs = i % 3 == 0;
                float y = r.Top + r.Height * (runs ? Frac(i * .29f + t * (.05f + .02f * (i % 4))) : Frac(i * .41f + .2f));
                float rad = .7f + .5f * (i % 3);
                using var shine = SKShader.CreateRadialGradient(new SKPoint(x - rad * .3f, y - rad * .3f), rad * 1.2f,
                    new[] { SKColors.White.WithAlpha((byte)(200 * wet)), SKColors.White.WithAlpha((byte)(30 * wet)) }, SKShaderTileMode.Clamp);
                drop.Shader = shine;
                canvas.DrawCircle(x, y, rad, drop);
                canvas.DrawCircle(x, y, rad, rim);
                if (runs)
                {
                    using var trail = new SKPaint { IsAntialias = true, StrokeWidth = rad * .7f, Color = SKColors.White.WithAlpha((byte)(45 * wet)) };
                    canvas.DrawLine(x, Math.Max(r.Top, y - r.Height * .18f), x, y - rad, trail);
                }
            }
        }
    }

    private static (SKPath Path, float Width)? Channels(int variant)
    {
        var path = new SKPath();
        switch (variant)
        {
            case 3:   // Triple Channel: a serpentine of four runs
                path.MoveTo(.30f, .30f); path.LineTo(.86f, .30f); path.ArcTo(new SKRect(.81f, .30f, .91f, .45f), 270, 180, false);
                path.LineTo(.36f, .45f); path.ArcTo(new SKRect(.31f, .45f, .41f, .60f), 270, -180, false);
                path.LineTo(.86f, .60f); path.ArcTo(new SKRect(.81f, .60f, .91f, .75f), 270, 180, false);
                path.LineTo(.30f, .75f);
                return (path, .075f);
            case 5:   // Ring Reactor: the ring of coolant around the CPU
                path.AddOval(new SKRect(.245f, .19f, .755f, .88f));
                return (path, .085f);
            case 9:   // Helix Condenser: seven turns of glass tube
                path.MoveTo(.27f, .82f);
                for (int k = 0; k < 7; k++)
                {
                    float x = .27f + k * .083f;
                    path.LineTo(x + .055f, .28f);
                    path.LineTo(x + .083f, .82f);
                }
                return (path, .05f);
        }
        path.Dispose();
        return null;
    }

    private void ChannelFlow(SKRect art, SKPath unit, float width, SKColor tint, float speed, int seed, float recolour = 0)
    {
        using var path = new SKPath();
        unit.Transform(SKMatrix.CreateScaleTranslation(art.Width, art.Height, art.Left, art.Top), path);
        if (recolour > 0)
        {
            // the water in the picture takes the colour of the temperature, keeping its light and shade
            using var hue = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width * 1.15f, StrokeCap = SKStrokeCap.Round,
                Color = tint.WithAlpha((byte)(255 * recolour)), BlendMode = SKBlendMode.Color };
            canvas.DrawPath(path, hue);
        }
        using var body = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width, StrokeCap = SKStrokeCap.Round, Color = tint.WithAlpha(70), BlendMode = SKBlendMode.Screen };
        canvas.DrawPath(path, body);
        if (!settings.Animation) return;
        using var streak = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width * .55f, StrokeCap = SKStrokeCap.Round, BlendMode = SKBlendMode.Plus,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, width * .25f) };
        float len = new SKPathMeasure(path).Length;
        streak.Color = tint.WithAlpha(150);
        streak.PathEffect = SKPathEffect.CreateDash(new[] { len * .05f, len * .07f }, -(Clock * speed * len * .25f + seed * 13) % len);
        canvas.DrawPath(path, streak);
    }

    private void Bubbles(SKRect r, float level, float heat, float load, int seed, int count)
    {
        using var bubble = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .63f };
        for (int i = 0; i < count; i++)
        {
            float progress = Frac(Clock * (.21f + .37f * load + .022f * (i % 4)) + (i + seed) * .618f);
            float x = r.Left + r.Width * (.10f + .8f * Frac((i + seed) * .3819f));
            float y = r.Bottom - progress * (r.Bottom - level);
            bubble.Color = Blend(Down, Hot, heat).WithAlpha((byte)(38 + MathF.Sin(progress * MathF.PI) * 106));
            canvas.DrawCircle(x, y, .55f + .24f * (i % 4), bubble);
        }
    }

    private void Flow(SKRect r, float y, SKColor tint, float load, bool reverse)
    {
        if (load < .009f || r.Width <= 6) return;
        using var path = new SKPath();
        float mid = r.Top + r.Height * y;
        path.MoveTo(r.Left + r.Width * .18f, mid);
        path.LineTo(r.Right - r.Width * .16f, mid);
        Pulse(path, tint, load, reverse);
    }

    private void Pulse(SKPath path, SKColor tint, float load, bool reverse)
    {
        using var measure = new SKPathMeasure(path, false);
        if (measure.Length < 2) return;
        using var segment = new SKPath();
        using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = 1.25f };
        float length = measure.Length;
        for (int i = 0; i < 3; i++)
        {
            float phase = Frac(Clock * (.19f + load * .66f) + i * .333f);
            if (reverse) phase = 1 - phase;
            float at = phase * length;
            segment.Reset();
            if (!measure.GetSegment(Math.Max(0, at - length * .07f), at, segment, true)) continue;
            paint.Color = tint.WithAlpha((byte)(88 + load * 124));
            canvas.DrawPath(segment, paint);
        }
    }

    public static readonly string[] Metals = { "chrome", "brass", "copper", "black" };

    /// <summary>The shared parts in the chosen metal: each design its own in turn, or the one picked under Colours.</summary>
    private string Metal(string key)
    {
        if (key.StartsWith("cpu-") || key.StartsWith("gpu-")) return key;
        string metal = Array.IndexOf(Metals, settings.LabMetal) >= 0 ? settings.LabMetal : Metals[variant % Metals.Length];
        if (metal == "chrome") return key;
        int dot = key.LastIndexOf('.');
        return key[..dot] + "-" + metal + key[dot..];
    }

    private SKRect ArtBox(string key, SKRect bounds)
    {
        var image = LoadArt(Metal(key));
        if (image == null || bounds.Width < 1 || bounds.Height < 1) return bounds;
        SKRect fitted = Fit(image, bounds);
        DrawImage(image, fitted);
        return fitted;
    }

    // pulls the dark grey around each picture down to black, so no picture shows as a box on the black panels
    private static readonly SKColorFilter BlackLevel = SKColorFilter.CreateColorMatrix(new float[]
    {
        1.12f, 0, 0, 0, -.075f,
        0, 1.12f, 0, 0, -.075f,
        0, 0, 1.12f, 0, -.075f,
        0, 0, 0, 1, 0
    });

    private void DrawImage(SKImage image, SKRect b, byte alpha = 255)
    {
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha(alpha), ColorFilter = BlackLevel };
        canvas.DrawImage(image, b, paint);
    }

    private static SKImage? LoadArt(string key)
    {
        if (Art.TryGetValue(key, out var result)) return result;
        using var stream = typeof(InstrumentLab).Assembly.GetManifestResourceStream($"instrument-lab/{key}");
        return Art[key] = stream != null ? SKImage.FromEncodedData(stream) : null;
    }

    private void Frame(SKRect rect)
    {
        using var fill = new SKPaint { IsAntialias = true, Color = Panel };
        canvas.DrawRoundRect(rect, 5, 5, fill);
        fill.Style = SKPaintStyle.Stroke;
        fill.StrokeWidth = .75f;
        fill.Color = Edge;
        canvas.DrawRoundRect(rect, 5, 5, fill);
    }

    private void Label(string value, float x, float y, float size, SKColor color, float room, Align alignment = Align.Left)
    {
        if (room < 12 || value.Length == 0) return;
        // shrink a value that is too wide for its room (down to the readable minimum) instead of cutting it
        float wide = Ink.Measure(value, Fonts.NumberBold, size);
        if (wide > room) size = Math.Max(11, size * .96f * room / wide);
        ink.Text(value, x, y, Fonts.NumberBold, size, color, alignment, maxWidth: room);
    }

    private static SKRect Fit(SKImage art, SKRect b)
    {
        float s = Math.Min(b.Width / art.Width, b.Height / art.Height);
        float w = art.Width * s, h = art.Height * s;
        return SKRect.Create(b.MidX - w / 2, b.MidY - h / 2, w, h);
    }

    private static SKPoint Project(SKRect b, SKPoint fraction) =>
        new(b.Left + b.Width * fraction.X, b.Top + b.Height * fraction.Y);

    private static SKRect Project(SKRect b, SKRect fraction) => new(
        b.Left + b.Width * fraction.Left, b.Top + b.Height * fraction.Top,
        b.Left + b.Width * fraction.Right, b.Top + b.Height * fraction.Bottom);

    private static SKRect R(float x, float y, float width, float height) => SKRect.Create(x, y, width, height);
    private static float Fraction(double x) => double.IsFinite(x) ? (float)Math.Clamp(x, 0, 1) : 0;
    private static float Frac(float x) => x - MathF.Floor(x);
    private static float Heat(double? temp) => Fraction(((temp ?? 46) - 46) / 44);
    private static float Load(IReadOnlyList<Row> rows, string key) => Fraction(rows.FirstOrDefault(r => r.Key == key)?.Fill ?? 0);
    private static string Temp(double? temp) => temp is double n ? $"{n.ToString("0", CultureInfo.InvariantCulture)} °C" : "—";
    private static string Value(Row? row, string empty)
    {
        if (row == null) return empty;
        if (row.Unit == "%") return row.Value + "%";
        if (row.Unit == "MHz" && double.TryParse(row.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double mhz) && mhz >= 1000)
            return (mhz / 1000).ToString("0.00", CultureInfo.InvariantCulture) + " GHz";
        return row.Value + (row.Unit == "" ? "" : " " + (row.Unit == "rpm" ? "RPM" : row.Unit));
    }
    private static SKColor Blend(SKColor a, SKColor b, float t) => new(
        (byte)(a.Red + (b.Red - a.Red) * t), (byte)(a.Green + (b.Green - a.Green) * t), (byte)(a.Blue + (b.Blue - a.Blue) * t));
}
