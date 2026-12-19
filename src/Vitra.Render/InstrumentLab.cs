using System.Text.Json;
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

    /// <summary>NemeSIS Sovereign designs come as variant 100 + set number: every part is the set's own picture (never another metal),
    /// and where the water runs is read from the set's geom.json.</summary>
    internal const int SovereignBase = 100;
    private bool IsSovereign => variant >= SovereignBase;
    private string SetKey(string part) => $"s{variant - SovereignBase:00}-{part}";
    private static readonly Dictionary<string, JsonElement?> Geoms = new(StringComparer.Ordinal);
    private JsonElement? Geom
    {
        get
        {
            string key = SetKey("geom.json");
            lock (Geoms)
            {
                if (Geoms.TryGetValue(key, out var found)) return found;
                using var stream = typeof(InstrumentLab).Assembly.GetManifestResourceStream($"sovereign/{key}");
                return Geoms[key] = stream == null ? null : JsonDocument.Parse(stream).RootElement.Clone();
            }
        }
    }
    private static SKRect GeomBox(JsonElement e) { var b = e.GetProperty("box"); return R(b[0].GetSingle(), b[1].GetSingle(), b[2].GetSingle(), b[3].GetSingle()); }
    private static SKPath GeomPath(JsonElement e)
    {
        var path = new SKPath(); bool first = true;
        foreach (var q in e.GetProperty("path").EnumerateArray())
        {
            var point = new SKPoint(q[0].GetSingle(), q[1].GetSingle());
            if (first) path.MoveTo(point); else path.LineTo(point);
            first = false;
        }
        return path;
    }
    private float GeomThickness(string part, int index, float fallback) =>
        Geom is { } g && g.TryGetProperty(part, out var list) && list.GetArrayLength() > index && list[index].TryGetProperty("thickness", out var t) ? t.GetSingle() : fallback;

    /// <summary>The set's glass reflections, drawn over the water so it sits inside the glass.</summary>
    private void Glass(string key, SKRect at)
    {
        int dot = key.LastIndexOf('.');
        if (dot > 0 && LoadArt(key[..dot] + "-glass.png") is { } glass) DrawImage(glass, at);
    }

    private float Clock => settings.Animation ? time : 0;

    // hot and cold where there is no or little temperature: busy traffic warms the water, quiet stays ice blue
    private static float Warm(double motion) => Math.Clamp(((float)motion - .45f) / .5f, 0, 1);
    private float RamWarm => !settings.TempGradient || visual.Ram is not { } rv ? 0 : Math.Clamp(((float)rv.Fill - .75f) / .2f, 0, 1);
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
        // CPU, GPU and network show their picture across the whole panel, so they get more of the height
        var weights = new[] { 24f, Math.Min(20, 10.5f + Math.Max(0, live.Cores.Count - 16) * .2f), 27f, 9.5f, 18.5f, 15.5f };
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
        // picture on top only where the panel is tall enough; wide, short panels (fullscreen, many sensors) keep picture left, values right
        bool onTop = LoadArt(Metal(DeviceKey(gpu))) is not null && b.Height >= b.Width * .3f;
        if (onTop && LoadArt(Metal(DeviceKey(gpu))) is { } pic)
        {
            // the picture spans the whole panel, the values sit in rows below it
            float artH = Math.Min((b.Width - 14) * pic.Height / pic.Width, (b.Height - 27) * .5f);
            picture = new SKRect(b.Left + 7, b.Top + 25, b.Right - 7, b.Top + 25 + artH);
        }
        // the heat glow, steam and sparks stay inside this panel
        canvas.Save();
        canvas.ClipRect(new SKRect(b.Left + 1, b.Top + 1, b.Right - 1, b.Bottom - 1));
        DeviceArt(picture, gpu);
        canvas.Restore();

        float detailsLeft = onTop ? b.Left + 10 : b.Left + leftWidth + 9;
        float detailsWidth = Math.Max(1, b.Right - detailsLeft - 9);
        float detailsTop = onTop ? picture.Bottom - 22 : b.Top;
        var load = rows.FirstOrDefault(r => r.Key == prefix + "load");
        string tempText = Temp(hero?.Temp);
        string loadText = sweep && load != null
            ? $"{Math.Round((gpu ? GpuLoad : CpuLoad) * 100):0}%"
            : Value(load, "—");
        // temperature and load share one size, the largest at which both fit (load can reach 100%)
        float highSize = onTop ? 24 : Math.Clamp(b.Height * .13f, 15, 30);
        highSize = Math.Min(highSize, .94f * highSize * detailsWidth * .58f / Math.Max(1, Ink.Measure(tempText, Fonts.NumberBold, highSize)));
        highSize = Math.Max(13, Math.Min(highSize, .94f * highSize * detailsWidth * .40f / Math.Max(1, Ink.Measure("100%", Fonts.NumberBold, highSize))));
        float highY = detailsTop + 30 + highSize;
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
        int columns = onTop ? (detailsWidth >= 330 ? 4 : 3) : detailsWidth >= 230 ? 3 : 2;
        int lines = (visible.Length + columns - 1) / columns;
        float top = lineY + 6, room = b.Bottom - 8 - top;
        float rowHeight = Math.Min(onTop ? 40 : 48, room / lines);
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
            var inside = IsSovereign && Geom is { } g && g.TryGetProperty("core", out var c)
                ? Project(glass, R(c[0].GetSingle(), c[1].GetSingle(), c[2].GetSingle(), c[3].GetSingle()))
                : new SKRect(glass.Left + glass.Width * .18f, glass.Top + glass.Height * .17f, glass.Right - glass.Width * .18f, glass.Top + glass.Height * .84f);
            float level = inside.Bottom - inside.Height * fill;
            using (var restore = new SKAutoCanvasRestore(canvas))
            {
                canvas.ClipRect(new SKRect(inside.Left, level, inside.Right, inside.Bottom), SKClipOperation.Intersect, true);
                DrawImage(tubeCold, glass);
                float mix = settings.TempGradient ? Heat(visual.Cpu?.Temp) : 0;   // colour by temperature off: the tubes stay cool-coloured
                if (mix > 0) DrawImage(tubeHot, glass, (byte)(mix * 255));
                if (settings.Animation) RealBubbles(inside, level, fill, i + 7, IsSovereign ? 4 : 3);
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
            using var tube = IsSovereign && Geom is { } g ? GeomPath(g.GetProperty("ram")[0]) : new SKPath();
            if (!IsSovereign) { tube.MoveTo(.09f, .27f); tube.LineTo(.91f, .27f); }
            float fill = visual.Ram is { } rv ? Fraction(rv.Fill) : .3f;
            ChannelFlow(art, tube, art.Height * (IsSovereign ? GeomThickness("ram", 0, .1f) * .9f : .09f), IsSovereign ? RichShade(Math.Max(.08f + .25f * fill, RamWarm)) : Blend(Down, Hot, RamWarm), .3f + 1.4f * fill, 3, IsSovereign ? 0 : RamWarm * .85f, IsSovereign ? fill : null);
            if (IsSovereign) Glass(Metal("ram.webp"), art);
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
            using var u = IsSovereign && Geom is { } g ? GeomPath(g.GetProperty("nvme")[0]) : new SKPath();
            if (!IsSovereign) { u.MoveTo(.80f, .26f); u.LineTo(.42f, .26f); u.CubicTo(.33f, .26f, .33f, .59f, .42f, .59f); u.LineTo(.80f, .59f); }
            // read and write rate or temperature, whichever is hotter
            float dh = Math.Max(Fraction(((live.Drives.FirstOrDefault()?.Temp ?? 40) - 40) / 25),
                Warm(Math.Max(RealSidebar.TransferMotion(driveVisual.ReadBytes, driveVisual.ReadFill), RealSidebar.TransferMotion(driveVisual.WriteBytes, driveVisual.WriteFill))));
            if (!settings.TempGradient) dh = 0;
            ChannelFlow(art, u, art.Height * (IsSovereign ? GeomThickness("nvme", 0, .1f) * .9f : .08f), IsSovereign ? RichShade(dh) : Blend(Down, Hot, dh), .3f + 2f * Fraction(Math.Max(RealSidebar.TransferMotion(driveVisual.ReadBytes, driveVisual.ReadFill), RealSidebar.TransferMotion(driveVisual.WriteBytes, driveVisual.WriteFill))), 5, IsSovereign ? 0 : dh * .85f, IsSovereign ? .12f + .88f * Fraction(Math.Max(RealSidebar.TransferMotion(driveVisual.ReadBytes, driveVisual.ReadFill), RealSidebar.TransferMotion(driveVisual.WriteBytes, driveVisual.WriteFill))) : null);
            if (IsSovereign) Glass(Metal("nvme.webp"), art);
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
        var artBounds = new SKRect(b.Left + 8, b.Top + 27, split, b.Bottom - 7);
        bool onTop = LoadArt(Metal("network.webp")) is not null;
        if (onTop && LoadArt(Metal("network.webp")) is { } pic)
            artBounds = new SKRect(b.Left + 8, b.Top + 25, b.Right - 8, b.Top + 25 + Math.Min((b.Width - 16) * pic.Height / pic.Width, (b.Height - 27) * .6f));
        var art = ArtBox("network.webp", artBounds);
        if (settings.Animation && visual.Net is { } n)
        {
            float down = Fraction(RealSidebar.TransferMotion(n.DownBytesPerSecond, n.DownFill)), up = Fraction(RealSidebar.TransferMotion(n.UpBytesPerSecond, n.UpFill));
            if (IsSovereign)
            {
                // the two glass tubes: download runs right, upload back left
                var tubes = Geom is { } g ? g.GetProperty("network") : default;
                using var downTube = tubes.ValueKind == JsonValueKind.Array ? GeomPath(tubes[0]) : new SKPath();
                using var upTube = tubes.ValueKind == JsonValueKind.Array && tubes.GetArrayLength() > 1 ? GeomPath(tubes[1]) : new SKPath();
                ChannelFlow(art, downTube, art.Height * GeomThickness("network", 0, .08f) * .85f, RichShade(.1f + .9f * (settings.TempGradient ? Warm(down) : 0)), .3f + 1.6f * down, 8, 0, .1f + .9f * down);
                ChannelFlow(art, upTube, art.Height * GeomThickness("network", 1, .08f) * .85f, RichShade(.2f + .8f * (settings.TempGradient ? Warm(up) : 0)), .3f + 1.6f * up, 9, 0, .1f + .9f * up);
                Glass(Metal("network.webp"), art);
            }
            else
            {
                // the water in the picture warms with the traffic
                float wd = settings.TempGradient ? Warm(down) : 0, wu = settings.TempGradient ? Warm(up) : 0;
                Recolour(art, .34f, Blend(Down, Hot, wd), wd);
                Recolour(art, .70f, Blend(Up, Hot, wu), wu);
                Flow(art, .34f, Blend(Down, Hot, wd), down, false);
                Flow(art, .70f, Blend(Up, Hot, wu), up, true);
            }
        }
        if (onTop)
        {
            // three values side by side under the picture
            float top3 = artBounds.Bottom + 4, cw = (b.Width - 20) / 3, sz = Math.Clamp((b.Bottom - top3) * .34f, 13, 20);
            (string C, string? V, SKColor T)[] cells = { ("↓ Download", net?.Down, Down), ("↑ Upload", net?.Up, Up),
                ("Today", net?.Today is { Length: > 0 } td ? (td.StartsWith("Today ") ? td[6..] : td) : "—", Light) };
            for (int i = 0; i < 3; i++)
            {
                float x = b.Left + 10 + i * cw, yy = top3 + (b.Bottom - 6 - top3 - 13 - sz) / 2;
                Label(cells[i].C, x, yy + 11, 11, Muted, cw - 6);
                Label(cells[i].V ?? "—", x, yy + 14 + sz, sz, cells[i].T, cw - 6);
            }
            return true;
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

    private string DeviceKey(bool gpu) => IsSovereign ? (gpu ? "gpu.webp" : "cpu.webp") : !gpu ? $"cpu-{variant:00}.webp"
        : gpu && variant >= GpuStyles.Length ? $"gpu-{variant:00}.webp" : $"gpu-{GpuStyles[variant]}.webp";

    private void DeviceArt(SKRect b, bool gpu)
    {
        bool dedicatedGpu = gpu && variant >= GpuStyles.Length;
        string key = IsSovereign ? (gpu ? "gpu.webp" : "cpu.webp") : !gpu ? $"cpu-{variant:00}.webp"
            : dedicatedGpu ? $"gpu-{variant:00}.webp" : $"gpu-{GpuStyles[variant]}.webp";
        var fitted = ArtBox(key, b);
        float load = gpu ? GpuLoad : CpuLoad;
        float heat = Heat(gpu ? visual.Gpu?.Temp : visual.Cpu?.Temp);
        var chambers = IsSovereign
            ? Geom is { } geom ? geom.GetProperty(gpu ? "gpu" : "cpu").EnumerateArray().Select(GeomBox).ToArray() : Array.Empty<SKRect>()
            : !gpu ? CpuChambers[variant] : dedicatedGpu ? DedicatedGpuChambers[variant - GpuStyles.Length] : GpuChambers[GpuStyles[variant]];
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
            var ports = IsSovereign && Geom is { } pg ? pg.GetProperty(gpu ? "gpu" : "cpu") : default;
            SKPoint? Port(int i, string name) => ports.ValueKind == JsonValueKind.Array && ports.GetArrayLength() > i && ports[i].TryGetProperty(name, out var q)
                ? Project(fitted, new SKPoint(q[0].GetSingle(), q[1].GetSingle())) : null;
            for (int i = 0; i < chambers.Length; i++)
                Lake(Project(fitted, chambers[i]), heat, load, i + variant * 13, temp, $"lab{variant}{(gpu ? 'g' : 'c')}{i}", Port(i, "inlet"), Port(i, "outlet"),
                    LoadArt(Metal(key)) is { } behindArt ? p => canvas.DrawImage(behindArt, fitted, p) : null);
        }
        if (IsSovereign) Glass(Metal(key), fitted);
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


    // Sovereign coolant: ice blue, turquoise, orange, ember red
    private static SKColor RichShade(float heat) => heat < .3f ? Blend(new SKColor(52, 150, 255), new SKColor(24, 205, 205), heat / .3f)
        : heat < .45f ? Blend(new SKColor(24, 205, 205), new SKColor(235, 210, 150), (heat - .3f) / .15f)
        : heat < .65f ? Blend(new SKColor(235, 210, 150), new SKColor(255, 120, 34), (heat - .45f) / .2f)
        : Blend(new SKColor(255, 120, 34), new SKColor(232, 32, 24), (heat - .65f) / .35f);

    private void Lake(SKRect r, float heat, float load, int seed, double? temp, string key, SKPoint? inlet = null, SKPoint? outlet = null, Action<SKPaint>? behind = null)
    {
        bool rich = IsSovereign;
        if (r.Width < 4 || r.Height < 4) return;
        float rawHeat = heat;
        if (!settings.TempGradient) heat = 0;   // colour by temperature off: the coolant keeps its colour
        float t = Clock + seed * .68f;
        // the same water as the other glass designs: it fills up at start, sloshes and splashes when the value jumps,
        // pulses on a load spike, boils over when hot, freezes when cold
        double target = (rich ? .12 + .82 * load : .16 + .69 * load) * SmartFx.BootFactor(settings, seed);
        var (fill, velocity) = Fx.Level(key, target, Clock, settings.FxSlosh && settings.Animation);
        var state = SmartFx.Track(key, Clock, fill, temp, load, settings);
        var kind = SmartFx.Active(state, Clock, settings);
        float level = r.Bottom - r.Height * (float)Math.Clamp(fill, 0, 1.02);
        float tilt = (float)Math.Clamp(velocity * .12, -.08, .08) * r.Height;
        // real water: calmer waves, and it climbs the glass at both walls (the meniscus)
        float Surf(float f) => level + (f - .5f) * tilt
            + (settings.Animation ? MathF.Sin(f * 8 - t * 3) * r.Height * (.018f + .07f * load) * (.3f + 1.9f * rawHeat) * .6f
                + MathF.Sin(f * 19 + t * 5.3f) * r.Height * .03f * rawHeat * rawHeat * .6f : 0)
            - r.Height * .045f * (MathF.Exp(-f / .03f) + MathF.Exp(-(1 - f) / .03f));
        var shade = Blend(new SKColor(26, 140, 151), new SKColor(197, 53, 43), heat);
        if (!settings.Colourful) shade = Blend(key.Contains('g') ? new SKColor(40, 110, 220) : new SKColor(214, 160, 60), new SKColor(197, 53, 43), heat);
        else if (rich) shade = RichShade(heat);
        var glass = new SmartFx.Glass(r, level, new[] { (r.Left + 1, r.Right - 1) },
            Math.Clamp(Math.Min(r.Width, r.Height) / 80f, .35f, 1f), Blend(Down, Hot, heat));   // small chambers: small splashes
        using (var restore = new SKAutoCanvasRestore(canvas))
        {
            using var cavity = new SKPath();
            cavity.AddRoundRect(r, Math.Min(5, r.Width * .09f), Math.Min(5, r.Height * .12f));
            canvas.ClipPath(cavity, SKClipOperation.Intersect, true);
            using var crest = new SKPath();
            for (int i = 0; i <= 64; i++)
            {
                float f = i / 64f;
                float x = r.Left + r.Width * f;
                if (i == 0) crest.MoveTo(x, Surf(f)); else crest.LineTo(x, Surf(f));
            }
            using var liquid = new SKPath(crest);
            liquid.LineTo(r.Right, r.Bottom);
            liquid.LineTo(r.Left, r.Bottom);
            liquid.Close();
            if (behind != null && settings.Animation)
            {
                // light bends through the water: the chamber floor behind it wavers with the surface
                canvas.Save();
                canvas.ClipPath(liquid, SKClipOperation.Intersect, true);
                using var noise = SKShader.CreatePerlinNoiseFractalNoise(.045f, .06f, 2, seed)
                    .WithLocalMatrix(SKMatrix.CreateTranslation(-Clock * 9, -Clock * 4));
                using var noisePaint = new SKPaint { Shader = noise };
                using var noiseFilter = SKImageFilter.CreatePaint(noisePaint);
                using var bend = SKImageFilter.CreateDisplacementMapEffect(SKColorChannel.R, SKColorChannel.G, 5 + 4 * load, noiseFilter, null);
                using var bp = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, ColorFilter = BlackLevel, ImageFilter = bend };
                behind(bp);
                canvas.Restore();
            }
            // clear at the top, deeper and darker towards the floor; the hotter, the stronger the colour so hot and cold read at a glance
            float strong = rich ? .25f + .75f * heat : .2f + .6f * heat;
            using var gradient = SKShader.CreateLinearGradient(new SKPoint(r.Left, level), new SKPoint(r.Left, r.Bottom),
                new[] { shade.WithAlpha((byte)(85 + 70 * strong)), shade.WithAlpha((byte)(150 + 60 * strong)), Blend(shade, SKColors.Black, .5f - .2f * strong).WithAlpha(215) },
                new[] { 0f, .45f, 1f }, SKShaderTileMode.Clamp);
            using (var fillPaint = new SKPaint { IsAntialias = true, Shader = gradient }) canvas.DrawPath(liquid, fillPaint);
            {
                // just under the surface the light reflects back down: a soft silver band
                using var under = new SKPath(crest);
                under.Offset(0, 2.5f);
                using var sheen = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3.5f, Color = SKColors.White.WithAlpha(55),
                    MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.6f) };
                canvas.DrawPath(under, sheen);
            }
            using var shine = new SKPaint { IsAntialias = true, Color = SKColors.White.WithAlpha(210), Style = SKPaintStyle.Stroke, StrokeWidth = .6f };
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
                RealBubbles(r, level, load, seed, rich ? Math.Clamp((int)(r.Width / 7 * count * (.5f + load)), 5, 45) : Math.Clamp((int)(r.Width / 9 * count * (.5f + load)), 3, 30));
                if (rich) Stream(r, level, Surf, shade, load, seed, inlet, outlet, velocity);
                else if (load >= .02f)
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
                float rad = (.7f + .5f * (i % 3)) * .6f;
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

    private void ChannelFlow(SKRect art, SKPath unit, float width, SKColor tint, float speed, int seed, float recolour = 0, float? filled = null)
    {
        using var whole = new SKPath();
        unit.Transform(SKMatrix.CreateScaleTranslation(art.Width, art.Height, art.Left, art.Top), whole);
        var path = whole;
        using var part = new SKPath();
        if (filled is float target)
        {
            // Sovereign tubes fill like a glass from the inlet: the water front follows the value with a little lag and a wave
            float f = (float)Fx.Level($"tube{seed}{variant}", Math.Clamp(target, 0, 1), Clock, settings.Animation).Item1;
            using var m = new SKPathMeasure(whole, false);
            float wave = settings.Animation ? MathF.Sin(Clock * 4 + seed) * width * .35f : 0;
            float end = Math.Clamp(m.Length * f + wave, 0, m.Length);
            if (end < 1) return;
            m.GetSegment(0, end, part, true);
            path = part;
            if (m.GetPositionAndTangent(end, out var front, out var dir))
            {
                // the meniscus: a bright curved front
                using var lip = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(1, width * .12f), StrokeCap = SKStrokeCap.Round, Color = SKColors.White.WithAlpha(190) };
                var n = new SKPoint(-dir.Y, dir.X);
                using var arc = new SKPath();
                arc.MoveTo(front.X + n.X * width * .42f, front.Y + n.Y * width * .42f);
                arc.QuadTo(front.X + dir.X * width * .35f, front.Y + dir.Y * width * .35f, front.X - n.X * width * .42f, front.Y - n.Y * width * .42f);
                canvas.DrawPath(arc, lip);
            }
        }
        if (recolour > 0)
        {
            // the water in the picture takes the colour of the temperature, keeping its light and shade
            using var hue = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width * 1.15f, StrokeCap = SKStrokeCap.Round,
                Color = tint.WithAlpha((byte)(255 * recolour)), BlendMode = SKBlendMode.Color };
            canvas.DrawPath(path, hue);
        }
        using var body = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width, StrokeCap = SKStrokeCap.Round, Color = tint.WithAlpha((byte)(IsSovereign ? 150 : 70)), BlendMode = SKBlendMode.Screen };
        canvas.DrawPath(path, body);
        if (!settings.Animation) return;
        if (IsSovereign) TubeLife(path, width, speed, seed);
        using var streak = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width * .55f, StrokeCap = SKStrokeCap.Round, BlendMode = SKBlendMode.Plus,
            MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, width * .25f) };
        float len = new SKPathMeasure(path).Length;
        streak.Color = tint.WithAlpha(150);
        streak.PathEffect = SKPathEffect.CreateDash(new[] { len * .05f, len * .07f }, -(Clock * speed * len * .25f + seed * 13) % len);
        canvas.DrawPath(path, streak);
    }

    /// <summary>Real bubbles: small, a bright rim and a clear middle, growing a little as they rise and wobbling.</summary>
    private void RealBubbles(SKRect r, float level, float load, int seed, int count)
    {
        using var paint = new SKPaint { IsAntialias = true };
        for (int i = 0; i < count; i++)
        {
            float speed = .18f + .55f * load + .04f * (i % 5);
            float progress = Frac(Clock * speed + (i + seed) * .618f);
            float x = r.Left + r.Width * (.06f + .88f * Frac((i + seed) * .3819f)) + MathF.Sin(Clock * 5 + i * 1.3f) * 1.4f * progress;
            float y = r.Bottom - 2 - progress * (r.Bottom - 2 - level);
            float rad = (.45f + .3f * (i % 4)) * (.75f + .5f * progress) * (.8f + .5f * load);
            Bubble(paint, x, y, rad, MathF.Sin(MathF.Min(1, progress * 1.15f) * MathF.PI));
        }
    }

    private void Bubble(SKPaint paint, float x, float y, float rad, float a)
    {
        using var rim = SKShader.CreateRadialGradient(new SKPoint(x, y), rad,
            new[] { SKColors.White.WithAlpha(0), SKColors.White.WithAlpha((byte)(40 * a)), SKColors.White.WithAlpha((byte)(200 * a)) }, new[] { 0f, .6f, 1f }, SKShaderTileMode.Clamp);
        paint.Shader = rim;
        canvas.DrawCircle(x, y, rad, paint);
        paint.Shader = null;
        paint.Color = SKColors.White.WithAlpha((byte)(230 * a));
        canvas.DrawCircle(x - rad * .35f, y - rad * .35f, Math.Max(.35f, rad * .22f), paint);
    }

    /// <summary>Sovereign tubes: bubbles ride the current through the glass, faster under load.</summary>
    private void TubeLife(SKPath path, float width, float speed, int seed)
    {
        using var measure = new SKPathMeasure(path, false);
        float len = measure.Length;
        if (len < 4 || width < 2) return;
        int count = Math.Clamp((int)(len / (width * 1.3f)), 4, 44);
        using var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(.6f, width * .05f) };
        using var core = new SKPaint { IsAntialias = true };
        for (int i = 0; i < count; i++)
        {
            float d = Frac(Clock * speed * .22f * (.8f + .4f * Frac(i * .53f)) + (i + seed) * .618f) * len;
            if (!measure.GetPositionAndTangent(d, out var at, out var tangent)) continue;
            float side = (Frac(i * .37f + seed * .11f) - .5f) * width * .55f + MathF.Sin(Clock * 5 + i) * width * .05f;
            var p = new SKPoint(at.X - tangent.Y * side, at.Y + tangent.X * side);
            float radius = width * (.07f + .06f * (i % 3));
            float fadeEnds = Math.Min(1, Math.Min(d, len - d) / (width * 2));
            Bubble(core, p.X, p.Y, radius, fadeEnds);
        }
    }

    /// <summary>Sovereign: coolant pours in at the real inlet and falls to the surface; at the outlet it swirls away.</summary>
    private void Stream(SKRect r, float level, Func<float, float> surf, SKColor shade, float load, int seed, SKPoint? inlet, SKPoint? outlet, double velocity)
    {
        float t = Clock + seed * .41f;
        float pour = Math.Clamp(.15f + load + (float)Math.Max(0, velocity) * 3, 0, 1.4f);
        if (inlet is { } a)
        {
            do {
            bool fromLeft = a.X < r.MidX;
            bool fromTop = a.Y <= r.Top + r.Height * .08f && a.X > r.Left + 2 && a.X < r.Right - 2;   // the inlet sits in the lid: it pours straight down
            float x0 = fromTop ? a.X : fromLeft ? r.Left + 1 : r.Right - 1;
            float y0 = fromTop ? r.Top : Math.Clamp(a.Y, r.Top + 3, r.Bottom - 3);
            float reach = fromTop ? r.Width * .02f * MathF.Sin(t * 2) : r.Width * (.10f + .22f * pour);
            float x1 = x0 + (fromLeft ? reach : -reach);
            float f1 = (x1 - r.Left) / r.Width;
            float y1 = surf(Math.Clamp(f1, 0, 1));
            using var jet = new SKPath();
            jet.MoveTo(x0, y0);
            if (y1 > y0 + 2)
                jet.CubicTo(x0 + (x1 - x0) * .55f, y0, x1, y0 + (y1 - y0) * .25f, x1, y1);
            else jet.LineTo(x1, y0);     // inlet below the surface: a current under water
            if (y1 <= y0 + 2) break;     // under water the inflow shows only as the moving bubbles
            float width = (1.2f + 4.2f * pour) * .7f;
            using var body = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = width, Color = shade.WithAlpha(120) };
            canvas.DrawPath(jet, body);
            body.StrokeWidth = Math.Max(.6f, width * .3f);
            body.Color = SKColors.White.WithAlpha(120);
            canvas.DrawPath(jet, body);
            Pulse(jet, SKColors.White, Math.Min(1, pour), !fromLeft);
            if (y1 > y0 + 2)
            {
                // the splash where it hits the surface: rings and a little spray
                using var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .9f };
                for (int k = 0; k < 3; k++)
                {
                    float phase = Frac(t * (1.2f + pour) + k / 3f);
                    float rx = (2 + width * 2.2f) * (.3f + phase), ry = rx * .28f;
                    ring.Color = SKColors.White.WithAlpha((byte)(170 * (1 - phase)));
                    canvas.DrawOval(new SKRect(x1 - rx, y1 - ry, x1 + rx, y1 + ry), ring);
                }
                using var spray = new SKPaint { IsAntialias = true };
                for (int k = 0; k < (int)(4 + 8 * pour); k++)
                {
                    float phase = Frac(t * 1.9f + k * .37f);
                    float sx = x1 + (Frac(k * .618f) - .5f) * width * 5 * phase;
                    float sy = y1 - MathF.Sin(phase * MathF.PI) * (3 + 7 * pour);
                    spray.Color = SKColors.White.WithAlpha((byte)(180 * (1 - phase)));
                    canvas.DrawCircle(sx, sy, .5f + .5f * Frac(k * .3f), spray);
                }
                // a cloud of fine bubbles driven under the surface
                for (int k = 0; k < (int)(6 + 14 * pour); k++)
                {
                    float phase = Frac(t * .8f + k * .29f);
                    float bx = x1 + (Frac(k * .73f) - .5f) * width * 6;
                    float by = y1 + phase * Math.Min(r.Bottom - y1, 6 + 22 * pour);
                    spray.Color = SKColors.White.WithAlpha((byte)(150 * (1 - phase)));
                    canvas.DrawCircle(bx, by, .45f + .4f * Frac(k * .5f), spray);
                }
            }
                    } while (false);
        }
        if (outlet is { } o)
        {
            bool toLeft = o.X < r.MidX;
            float ox = toLeft ? r.Left + 4 : r.Right - 4;
            float oy = Math.Clamp(o.Y, r.Top + 4, r.Bottom - 4);
            float drain = Math.Clamp(.2f + load + (float)Math.Max(0, -velocity) * 4, 0, 1.4f);
            if (oy > level + 2)
            {
                // under water: a swirl pulling into the outlet
                using var swirl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = .9f };
                for (int k = 0; k < 4; k++)
                {
                    float rad = 2.5f + k * (2 + 2.5f * drain);
                    float start = (t * (140 + 220 * drain) + k * 70) % 360;
                    swirl.Color = SKColors.White.WithAlpha((byte)(40 - k * 8));
                    using var arc = new SKPath();
                    arc.AddArc(new SKRect(ox - rad + (toLeft ? rad : -rad), oy - rad * .6f, ox + rad + (toLeft ? rad : -rad), oy + rad * .6f), start, 200);
                    canvas.DrawPath(arc, swirl);
                }
            }
            else if (o.Y <= r.Top + r.Height * .08f)
            {
                // an outlet in the lid: the pump pulls a thin column up out of the water
                float cx = Math.Clamp(o.X, r.Left + 3, r.Right - 3);
                using var column = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = 1 + 2.5f * drain, Color = shade.WithAlpha(150) };
                canvas.DrawLine(cx, level, cx, r.Top, column);
                using var dot = new SKPaint { IsAntialias = true };
                for (int k = 0; k < 5; k++)
                {
                    float phase = Frac(t * (1 + drain) + k * .2f);
                    dot.Color = SKColors.White.WithAlpha((byte)(170 * (1 - phase)));
                    canvas.DrawCircle(cx, level - phase * (level - r.Top), .7f + .6f * drain, dot);
                }
            }
            else
            {
                // above the surface: the outlet only drips
                using var drip = new SKPaint { IsAntialias = true, Color = shade.WithAlpha(190) };
                float phase = Frac(t * (.9f + drain));
                canvas.DrawCircle(ox + (toLeft ? 2 : -2), oy + phase * Math.Max(2, level - oy), 1 + drain, drip);
            }
        }
    }

    private void Recolour(SKRect r, float y, SKColor tint, float amount)
    {
        if (amount < .02f) return;
        using var hue = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = r.Height * .2f, StrokeCap = SKStrokeCap.Round,
            Color = tint.WithAlpha((byte)(230 * amount)), BlendMode = SKBlendMode.Color };
        float mid = r.Top + r.Height * y;
        canvas.DrawLine(r.Left + r.Width * .18f, mid, r.Right - r.Width * .16f, mid, hue);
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
        if (IsSovereign) return SetKey(key);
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
        // a Sovereign set's parts are named s01-cpu.webp and so on
        bool set = key.Length > 4 && key[0] == 's' && char.IsDigit(key[1]) && char.IsDigit(key[2]) && key[3] == '-';
        using var stream = typeof(InstrumentLab).Assembly.GetManifestResourceStream($"{(set ? "sovereign" : "instrument-lab")}/{key}");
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
        ink.Text(value, x, y, Fonts.NumberBold, size, Tint(value, color), alignment, maxWidth: room);
    }

    // The colours under Colours: titles (gold) and captions follow the label colour, values the value colour, once they
    // are changed (the standard keeps the lab's own gold, sage and ivory); temperatures and loads glide to red from the
    // warning limits like every other design.
    private Palette Pal => pal ??= new Palette(settings);
    private Palette? pal;
    private SKColor Tint(string text, SKColor own)
    {
        if (own == Gold || own == Muted) return Pal.Label == Palette.DefaultLabel ? own : Pal.Label;
        if (own != Light) return own;
        var value = Pal.Value == Palette.DefaultValue ? own : Pal.Value;
        string t = text.Trim();
        bool temp = t.EndsWith("°C"), load = !temp && t.EndsWith('%');
        if ((temp || load) && double.TryParse(t[..^(temp ? 2 : 1)].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double n))
            return Palette.Warned(value, temp ? Pal.TempK(n) : Pal.LoadK(n / 100));
        return value;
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
