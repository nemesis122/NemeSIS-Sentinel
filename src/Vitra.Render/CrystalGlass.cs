using System.Globalization;
using System.Text.Json;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>NemeSIS Crystal: ten sidebars of clear glass vessels in silver aluminium on pure black, drawn live.
/// One data model and one set of parts (glass, liquid, scale, metal mount, value) for all ten; the designs only
/// choose the vessel shapes and where the values sit. Ice-blue liquid, levels from the real readings.</summary>
internal sealed class CrystalGlass(SKCanvas canvas, Ink ink, Readout live, Readout visual, VitraSettings settings, int variant, float time)
{
    /// <summary>A hash of a name that is the same on every start (string.GetHashCode changes from run to run).</summary>
    private static int Stable(string s) { unchecked { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; } }

    private enum Shape { Tank, Knurl, Standing, Slab, Round, Octagon, Capsule, Pill, Flat, Core }
    private enum Fill { Up, Right }

    // Arctic Cyan: deep, middle and lit liquid, the surface line and the light reflected in it
    private static readonly SKColor DeepLiquid = new(0x00, 0x23, 0x2D);
    private static readonly SKColor MidLiquid = new(0x00, 0x56, 0x6B);
    private static readonly SKColor LitLiquid = new(0x00, 0x9D, 0xB5);
    private static readonly SKColor Surface = new(0x52, 0xED, 0xFF);
    private static readonly SKColor Reflection = new(0xC9, 0xFA, 0xFF);
    private static readonly SKColor White = new(0xF5, 0xF7, 0xFA);
    // The colours under Colours: values and labels follow them once they are changed (the standard keeps Crystal's own
    // white and grey), and temperature and load glide to red from the warning limits like every other design.
    private Palette Pal => pal ??= new Palette(settings);
    private Palette? pal;
    private SKColor ValueOf(SKColor own) => Pal.Value == Palette.DefaultValue ? own : Pal.Value.WithAlpha(own.Alpha);
    private SKColor LabelOf(SKColor own) => Pal.Label == Palette.DefaultLabel ? own : Pal.Label.WithAlpha(own.Alpha);
    /// <summary>The value colour, reddened for a temperature ("62 °C") or load ("98 %") at or above its warning limit.</summary>
    private SKColor Warm(string text)
    {
        var own = ValueOf(White);
        int cut = text.LastIndexOf(' ');
        if (cut <= 0 || !double.TryParse(text[..cut], NumberStyles.Float, CultureInfo.InvariantCulture, out double n)) return own;
        return text[(cut + 1)..] switch { "°C" => Palette.Warned(own, Pal.TempK(n)), "%" => Palette.Warned(own, Pal.LoadK(n / 100)), _ => own };
    }
    private static readonly SKColor Muted = new(0xEC, 0xEF, 0xF2);
    private static readonly SKColor RuleColor = new(132, 136, 140);
    private static readonly SKColor Caption = new(178, 184, 190);
    private static readonly SKColor Accent = new(0x52, 0xED, 0xFF);
    private static readonly SKColor Ice = LitLiquid;
    private static readonly SKColor Deep = DeepLiquid;
    private static readonly SKColor Waterline = Surface;

    private bool Animate => settings.Animation;

    // ---------------------------------------------------------------- the ten designs

    /// <summary>The vessel each design uses for the processors, the memory, the drives and the network.</summary>
    private (Shape Processor, Shape Ram, Shape Drive, Shape Net) Shapes => variant switch
    {
        1 => (Shape.Tank, Shape.Tank, Shape.Tank, Shape.Tank),
        2 => (Shape.Knurl, Shape.Knurl, Shape.Knurl, Shape.Tank),
        3 => (Shape.Standing, Shape.Tank, Shape.Tank, Shape.Tank),
        4 => (Shape.Slab, Shape.Slab, Shape.Slab, Shape.Slab),
        5 => (Shape.Round, Shape.Pill, Shape.Round, Shape.Pill),
        6 => (Shape.Standing, Shape.Tank, Shape.Tank, Shape.Tank),
        7 => (Shape.Octagon, Shape.Octagon, Shape.Octagon, Shape.Octagon),
        8 => (Shape.Capsule, Shape.Capsule, Shape.Capsule, Shape.Capsule),
        9 => (Shape.Standing, Shape.Tank, Shape.Knurl, Shape.Tank),
        10 => (Shape.Flat, Shape.Tank, Shape.Knurl, Shape.Tank),
        // 11 and up: one large photographed glass per module, laid out like 01
        _ => (Shape.Tank, Shape.Tank, Shape.Tank, Shape.Tank),
    };

    public static string Name(int set) => set switch
    {
        1 => "Classic Tank", 2 => "Knurled Cylinder", 3 => "Laboratory", 4 => "Pure Glass", 5 => "Porthole",
        6 => "Dual Cylinder", 7 => "Octagon", 8 => "Capsule", 9 => "Twin Tube", 10 => "Flat Glass", 11 => "Hexagon", 12 => "Sphere", 13 => "Lab Flask", 14 => "Prism", 15 => "Spiral Coil", 16 => "Hourglass", 17 => "Dumbbell", 18 => "Cube", 19 => "Diamond", 20 => "U-Tube", 21 => "Crystal Edge", _ => "Crystal",
    };

    /// <summary>Draws the whole sidebar below the header. False where it does not fit (a bar at the top or bottom of
    /// the screen, or a very low window): the caller then draws the compact bar.</summary>
    public bool Draw(float width, float height)
    {
        if (width < 200) return false;
        if (settings.Horizontal || height < 425) return DrawBar(width, height);
        using (var black = new SKPaint { Color = SKColors.Black }) canvas.DrawRect(0, 0, width, height, black);
        float w = Math.Max(1, Math.Min(width - 20, 760));
        var bounds = SKRect.Create((width - w) / 2, 52, w, Math.Max(1, height - 58));
        Rule(bounds.Left, bounds.Right, bounds.Top - 1);

        int coreRows = CoreRows(live.Cores.Count, w);
        int driveRows = Math.Max(1, (Math.Max(1, live.Drives.Count) + DrivesPerRow(w) - 1) / DrivesPerRow(w));
        var parts = new List<(float Weight, Action<SKRect> Draw)>();
        bool twin = variant == 6;
        float more = variant is >= 11 and < 21 ? 2.5f : 0;
        if (twin)
            parts.Add((30, Twin));
        else
            parts.Add((19 + more, b => Processor(b, false)));
        parts.Add((10 + 6.5f * coreRows, Cores));
        if (!twin) parts.Add((18.5f + more, b => Processor(b, true)));
        parts.Add((11.5f, Memory));
        parts.Add((7 + 6.5f * Math.Min(driveRows, 3) + (variant == 21 ? 2 : 0), Drives));
        parts.Add((variant == 21 ? 16 : 11.5f, Network));
        float sum = parts.Sum(p => p.Weight), y = bounds.Top;
        foreach (var (weight, draw) in parts)
        {
            float h = bounds.Height * weight / sum;
            var block = SKRect.Create(bounds.Left, y, w, h);
            using (new SKAutoCanvasRestore(canvas))
            {
                canvas.ClipRect(block);
                draw(block);
            }
            if (y + h < bounds.Bottom - 2) Rule(bounds.Left, bounds.Right, y + h);
            y += h;
        }
        return true;
    }

    /// <summary>Along the top or bottom of the screen (or in a very low window): the six modules side by side,
    /// each its own glass with the values beside it.</summary>
    private bool DrawBar(float width, float height)
    {
        var bounds = new SKRect(12, 52, width - 12, height - 8);
        if (bounds.Height < 40 || bounds.Width < 400) return false;
        using (var black = new SKPaint { Color = SKColors.Black }) canvas.DrawRect(0, 0, width, height, black);
        var cells = new Action<SKRect>[] { b => BarDevice(b, false), BarCores, b => BarDevice(b, true), BarMemory, BarDrives, BarNetwork };
        float[] weights = { 1.15f, 1.05f, 1.15f, .95f, 1f, 1f };
        float sum = weights.Sum(), x = bounds.Left, gap = 10;
        float usable = bounds.Width - gap * (cells.Length - 1);
        for (int i = 0; i < cells.Length; i++)
        {
            float w = usable * weights[i] / sum;
            var cell = new SKRect(x, bounds.Top, x + w, bounds.Bottom);
            using (new SKAutoCanvasRestore(canvas)) { canvas.ClipRect(cell); cells[i](cell); }
            if (i < cells.Length - 1)
                using (var line = new SKPaint { Color = RuleColor, StrokeWidth = 1 }) canvas.DrawLine(cell.Right + gap / 2, cell.Top + 4, cell.Right + gap / 2, cell.Bottom - 4, line);
            x += w + gap;
        }
        return true;
    }

    private void BarDevice(SKRect b, bool gpu)
    {
        ink.Owner = gpu ? "crystal-gpu" : "crystal-cpu";
        var p = Device(gpu);
        Text(gpu ? "GPU" : "CPU", b.Left + 2, b.Top + 15, 14, LabelOf(White), 40, Align.Left, Fonts.LabelBold);
        var vessel = new SKRect(b.Left, b.Top + 22, b.Left + b.Width * .42f, b.Bottom - 2);
        Vessel(Shapes.Processor, vessel, p.Load, gpu ? "gpu" : "cpu", scale: false, part: "cpu");
        var v = new SKRect(vessel.Right + 8, b.Top + 22, b.Right - 2, b.Bottom - 2);
        float size = Math.Clamp(v.Height * .26f, 13, 22);
        Text(p.Temp, v.Left, v.Top + size, size, Warm(p.Temp), v.Width / 2 - 2, Align.Left, Fonts.LabelSemi);
        Text(p.LoadText, v.Right, v.Top + size, size, Warm(p.LoadText), v.Width / 2 - 2, Align.Right, Fonts.LabelSemi);
        if (v.Height >= size + 30)
        {
            Text(p.Clock, v.Left, v.Top + size + 20, 12, ValueOf(Muted), v.Width / 2 - 2, Align.Left, Fonts.Label);
            Text(p.Power, v.Right, v.Top + size + 20, 12, ValueOf(Muted), v.Width / 2 - 2, Align.Right, Fonts.Label);
        }
    }

    private void BarCores(SKRect b)
    {
        ink.Owner = "crystal-cores";
        int count = live.Cores.Count;
        Text("CORES", b.Left + 2, b.Top + 15, 14, LabelOf(White), 60, Align.Left, Fonts.LabelBold);
        string kind = live.CoresAreThreads ? "threads" : "cores";
        Text(count == 0 ? "—" : $"{count} {kind}", b.Right - 2, b.Top + 15, 12, ValueOf(Muted), b.Width - 70, Align.Right, Fonts.Label);
        if (count == 0) return;
        int perRow = Math.Max(1, (int)(b.Width / 11));
        int rows = (count + perRow - 1) / perRow;
        perRow = (count + rows - 1) / rows;
        float cell = b.Width / perRow, rowH = (b.Height - 24) / rows;
        bool numbers = cell >= 18 && rowH >= 40;
        for (int i = 0; i < count; i++)
        {
            float cx = b.Left + cell * (i % perRow + .5f), top = b.Top + 22 + (i / perRow) * rowH;
            float tubeH = rowH - (numbers ? 16 : 3);
            float fill = i < visual.Cores.Count ? (float)visual.Cores[i] / 100 : (float)live.Cores[i] / 100;
            Vessel(Shape.Core, SKRect.Create(cx - Math.Min(cell * .7f, 14) / 2, top, Math.Min(cell * .7f, 14), tubeH), Math.Clamp(fill, 0, 1), $"core{i}", scale: false);
            if (numbers) Text($"{Math.Round(live.Cores[i]):0}", cx, top + rowH - 2, 11, ValueOf(White), cell, Align.Center, Fonts.Label);
        }
    }

    private void BarMemory(SKRect b)
    {
        ink.Owner = "crystal-ram";
        Text("RAM", b.Left + 2, b.Top + 15, 14, LabelOf(White), 50, Align.Left, Fonts.LabelBold);
        float? fill = visual.Ram is { } rv ? (float)rv.Fill : null;
        string value = live.Ram is { } ram ? $"{ram.Value} {live.RamTotal}".Trim() : "—";
        string percent = live.Ram is { } r2 ? $"{r2.Fill * 100:0} %" : "";
        Text(percent, b.Right - 2, b.Top + 15, 14, ValueOf(White), b.Width - 50, Align.Right, Fonts.LabelSemi);
        float textH = 18;
        Vessel(Shapes.Ram, new SKRect(b.Left, b.Top + 22, b.Right, b.Bottom - textH), fill, "ram", scale: false, part: "ram");
        Text(value, b.MidX, b.Bottom - 3, 13, ValueOf(White), b.Width - 4, Align.Center, Fonts.Label);
    }

    private void BarDrives(SKRect b)
    {
        ink.Owner = "crystal-nvme";
        Text("NVMe", b.Left + 2, b.Top + 15, 14, LabelOf(White), 50, Align.Left, Fonts.LabelBold);
        var drives = live.Drives;
        if (drives.Count == 0) { Text("—", b.Right - 2, b.Top + 15, 14, ValueOf(Muted), 40, Align.Right, Fonts.LabelSemi); return; }
        int shown = Math.Min(2, drives.Count);
        if (drives.Count > shown) Text($"+{drives.Count - shown}", b.Right - 2, b.Top + 15, 12, ValueOf(Muted), 40, Align.Right, Fonts.Label);
        float col = b.Width / shown;
        for (int i = 0; i < shown; i++)
        {
            var d = drives[i];
            var cell = SKRect.Create(b.Left + i * col, b.Top + 22, col, b.Height - 22);
            float? fill = d.UsedPercent is double u ? (float)(u / 100) : null;
            Vessel(Shapes.Drive, new SKRect(cell.Left + 3, cell.Top, cell.Right - 3, cell.Bottom - 18), fill, $"drive{i}", scale: false, part: "nvme");
            string temp = d.Temp is double t ? $"{t.ToString("0", CultureInfo.InvariantCulture)} °C" : "—";
            string used = d.UsedPercent is double uu ? $"{uu:0} %" : "—";
            Text($"{d.Letters} {temp} {used}", cell.MidX, cell.Bottom - 3, 12, ValueOf(White), cell.Width - 4, Align.Center, Fonts.Label);
        }
    }

    private void BarNetwork(SKRect b)
    {
        ink.Owner = "crystal-network";
        Text("NETWORK", b.Left + 2, b.Top + 15, 14, LabelOf(White), 80, Align.Left, Fonts.LabelBold);
        var net = live.Net;
        if (net?.Link is { Length: > 0 } link) Text(link, b.Right - 2, b.Top + 15, 12, ValueOf(Muted), b.Width - 90, Align.Right, Fonts.Label);
        double? linkBits = net?.LinkBitsPerSecond is double lb && lb > 0 ? lb : null;
        float? Level(double? bytes) => bytes is double v && linkBits is double l ? (float)Math.Clamp(v * 8 / l, 0, 1) : null;
        var vn = visual.Net ?? net;
        var area = new SKRect(b.Left, b.Top + 24, b.Right, b.Bottom - 2);
        float half = area.Height / 2;
        float tubesW = area.Width * .5f;
        string down = "↓ " + (net?.Down ?? "—"), up = "↑ " + (net?.Up ?? "—");
        Vessel(Shapes.Net, SKRect.Create(area.Left, area.Top + 2, tubesW, half - 4), Level(vn?.DownBytesPerSecond) ?? 0, "down", scale: false, dir: Fill.Right, part: "network");
        Vessel(Shapes.Net, SKRect.Create(area.Left, area.Top + half + 2, tubesW, half - 4), Level(vn?.UpBytesPerSecond) ?? 0, "up", scale: false, dir: Fill.Right, part: "network");
        float size = Math.Clamp(half * .45f, 12, 16);
        Text(down, area.Right, area.Top + half / 2 + size * .38f, size, ValueOf(White), area.Width - tubesW - 6, Align.Right, Fonts.LabelSemi);
        Text(up, area.Right, area.Top + half * 1.5f + size * .38f, size, ValueOf(White), area.Width - tubesW - 6, Align.Right, Fonts.LabelSemi);
    }

    // ---------------------------------------------------------------- sections

    private void Processor(SKRect b, bool gpu)
    {
        if (variant == 21) { EdgeProcessor(b, gpu); return; }
        ink.Owner = gpu ? "crystal-gpu" : "crystal-cpu";
        var p = Device(gpu);
        float headY = b.Top + 22;
        Title(gpu ? "GPU" : "CPU", p.Name, b.Left + 10, headY, b.Width - 20, variant == 7);
        var area = new SKRect(b.Left + 8, b.Top + 30, b.Right - 8, b.Bottom - 8);
        if (variant == 7) area.Top = b.Top + 12;
        string key = gpu ? "gpu" : "cpu";
        switch (variant)
        {
            case 2:
            {
                // values on top, a wide knurled tube across the panel below
                float tube = Math.Min(area.Height * .58f, area.Width / Aspect("cpu", 4.4f));
                var vessel = new SKRect(area.Left, area.Bottom - tube, area.Right, area.Bottom);
                TwoValues(p, new SKRect(area.Left, area.Top, area.Right, vessel.Top - 4), true);
                Vessel(Shape.Knurl, vessel, p.Load, key, scale: false, part: "cpu");
                break;
            }
            case 4:
            {
                // one wide glass, the values inside it
                Vessel(Shape.Slab, area, p.Load, key, scale: false, part: "cpu");
                var inside = InnerOf("cpu", area) ?? SKRect.Inflate(area, -14, -8);
                TwoValues(p, SKRect.Inflate(inside, -6, -4), true, halo: true);
                break;
            }
            case 8:
            {
                // capsule across the panel, "62 °C | 47 %" above it, clock and power below
                float line = Math.Clamp(area.Height * .17f, 15, 20);
                var top = new SKRect(area.Left, area.Top, area.Right, area.Top + line + 4);
                var bottom = new SKRect(area.Left, area.Bottom - line, area.Right, area.Bottom);
                var vessel = new SKRect(area.Left, top.Bottom + 2, area.Right, bottom.Top - 2);
                InlinePair(p.Temp, p.LoadText, top.MidX, top.Bottom - 4, line, top.Width);
                Vessel(Shape.Capsule, vessel, p.Load, key, scale: true, part: "cpu");
                InlinePair(p.Clock, p.Power, bottom.MidX, bottom.Bottom - 3, line * .82f, bottom.Width);
                break;
            }
            case 9:
            {
                // two standing tubes: temperature and load, the values stacked on the right
                float tubes = area.Width * .5f;
                float capH = 16;
                var left = new SKRect(area.Left, area.Top, area.Left + tubes, area.Bottom - capH);
                float tw = Math.Min(left.Width * .4f, left.Height * .42f);
                var t1 = SKRect.Create(left.Left + left.Width * .27f - tw / 2, left.Top, tw, left.Height);
                var t2 = SKRect.Create(left.Left + left.Width * .73f - tw / 2, left.Top, tw, left.Height);
                Vessel(Shape.Standing, t1, p.TempFill, key + "t", scale: true, part: "cpu");
                Vessel(Shape.Standing, t2, p.Load, key + "l", scale: true, part: "cpu");
                Text("Temp", t1.MidX, area.Bottom - 2, 12, LabelOf(Muted), t1.Width + 20, Align.Center, Fonts.Label);
                Text("Load", t2.MidX, area.Bottom - 2, 12, LabelOf(Muted), t2.Width + 20, Align.Center, Fonts.Label);
                StackedValues(p, new SKRect(left.Right + 8, area.Top, area.Right, area.Bottom));
                break;
            }
            case 10:
            {
                // big values on top, two flat glass scales (temperature, load), clock and power below
                float big = Math.Clamp(area.Height * .2f, 18, 34);
                float valuesH = big + 18;
                float infoH = 20;
                var scales = new SKRect(area.Left + 6, area.Top + valuesH + 4, area.Right - 6, area.Bottom - infoH - 4);
                float each = Math.Min(scales.Height / 2 - 3, scales.Width / Aspect("cpu", 7.7f));
                TwoValues(p, new SKRect(area.Left, area.Top, area.Right, area.Top + valuesH), false, onlyBig: true);
                Vessel(Shape.Flat, SKRect.Create(scales.Left, scales.MidY - each - 3, scales.Width, each), p.TempFill, key + "t", scale: true, part: "cpu");
                Vessel(Shape.Flat, SKRect.Create(scales.Left, scales.MidY + 3, scales.Width, each), p.Load, key + "l", scale: true, part: "cpu");
                InlinePair(p.Clock, p.Power, area.MidX, area.Bottom - 3, 15, area.Width);
                break;
            }
            case >= 11 when ShownAspect("cpu", 1) > 2.1f:
            {
                // a wide glass: the values on top, the glass across the whole panel below them
                float tube = Math.Min(area.Height * .6f, area.Width / ShownAspect("cpu", 3));
                bool below = variant == 17;
                var vessel = below ? new SKRect(area.Left, area.Top, area.Right, area.Top + tube) : new SKRect(area.Left, area.Bottom - tube, area.Right, area.Bottom);
                TwoValues(p, below ? new SKRect(area.Left, vessel.Bottom + 4, area.Right, area.Bottom) : new SKRect(area.Left, area.Top, area.Right, vessel.Top - 4), true);
                Vessel(Shape.Tank, vessel, p.Load, key, scale: true, part: "cpu");
                break;
            }
            case 12 or 14 or 19:
            {
                // the glass in the middle, temperature and clock on its left, load and power on its right;
                // Prism: the values beside its tip, Diamond: beside its point, Sphere: in the middle
                float asp = ShownAspect("cpu", 1.1f);
                float vw = Math.Min(area.Width * .5f, area.Height * asp), vh = vw / asp;
                var vessel = SKRect.Create(area.MidX - vw / 2, area.MidY - vh / 2, vw, vh);
                Vessel(Shapes.Processor, vessel, p.Load, key, scale: false, part: "cpu");
                float side = (area.Width - vw) / 2 - 6;
                float anchor = variant switch { 14 => .12f, 19 => .88f, _ => .5f };
                Flank(p.Temp, "Temp", p.Clock, new SKRect(area.Left, area.Top, area.Left + side, area.Bottom), anchor);
                Flank(p.LoadText, "Load", p.Power, new SKRect(area.Right - side, area.Top, area.Right, area.Bottom), anchor);
                break;
            }
            default:
            {
                // a vessel on one side, the values on the other (Octagon: vessel right, values left)
                bool right = variant is 7 or 13 or 20;
                bool stacked = variant is 18 or 20;
                var shape = Shapes.Processor;
                float share = shape == Shape.Standing ? .36f : .55f;
                float vw = Math.Min(area.Width * share, area.Height * (variant >= 11 ? ShownAspect("cpu", 1.1f) : Aspect("cpu", shape == Shape.Standing ? .6f : 1.1f)));
                var vessel = right ? new SKRect(area.Right - vw, area.Top, area.Right, area.Bottom) : new SKRect(area.Left, area.Top, area.Left + vw, area.Bottom);
                if (shape == Shape.Round)
                {
                    float d = Math.Min(vessel.Width, vessel.Height);
                    vessel = SKRect.Create(vessel.MidX - d / 2, vessel.MidY - d / 2, d, d);
                }
                Vessel(shape, vessel, p.Load, key, scale: true, part: "cpu");
                var values = right ? new SKRect(area.Left + 2, area.Top + (variant == 7 ? 26 : 0), vessel.Left - 8, area.Bottom)
                    : new SKRect(vessel.Right + 10, area.Top, area.Right, area.Bottom);
                if (variant == 7)
                {
                    // the name sits under the title, on its own line
                    Text(p.Name, b.Left + 10, b.Top + 44, 12, ValueOf(Muted), values.Width, Align.Left, Fonts.Label);
                    values.Top = b.Top + 48;
                }
                if (stacked) StackedValues(p, values);
                else SideValues(p, values, splitInfo: shape == Shape.Standing || variant is 7 or 16);
                break;
            }
        }
    }

    /// <summary>06 Twin View: CPU and GPU side by side, a standing tube each, the values under it.</summary>
    private void Twin(SKRect b)
    {
        float half = b.Width / 2;
        for (int i = 0; i < 2; i++)
        {
            bool gpu = i == 1;
            ink.Owner = gpu ? "crystal-gpu" : "crystal-cpu";
            var p = Device(gpu);
            var col = SKRect.Create(b.Left + i * half, b.Top, half, b.Height);
            Title(gpu ? "GPU" : "CPU", p.Name, col.Left + 10, b.Top + 22, col.Width - 18, false, small: true);
            float valuesH = Math.Clamp(col.Height * .25f, 60, 74);
            var tubeArea = new SKRect(col.Left + 8, b.Top + 30, col.Right - 8, b.Bottom - valuesH);
            float tw = Math.Min(tubeArea.Width * .8f, tubeArea.Height * Aspect("cpu", .55f));
            Vessel(Shape.Standing, SKRect.Create(tubeArea.MidX - tw / 2, tubeArea.Top, tw, tubeArea.Height), p.Load, gpu ? "gpu" : "cpu", scale: true, part: "cpu");
            var values = new SKRect(col.Left + 6, tubeArea.Bottom + 4, col.Right - 6, b.Bottom - 4);
            TwoValues(p, values, true, compact: true);
        }
        using var line = new SKPaint { Color = RuleColor, StrokeWidth = 1 };
        canvas.DrawLine(b.MidX, b.Top + 10, b.MidX, b.Bottom - 10, line);
    }

    private void Cores(SKRect b)
    {
        ink.Owner = "crystal-cores";
        var cores = live.Cores;
        int count = cores.Count;
        Text("CORES", b.Left + 10, b.Top + 22, 19, LabelOf(White), 100, Align.Left, Fonts.LabelBold);
        string kind = live.CoresAreThreads ? (count == 1 ? "thread" : "threads") : (count == 1 ? "core" : "cores");
        Text(count == 0 ? "—" : $"{count} {kind}", b.Right - 10, b.Top + 22, 13.5f, ValueOf(White), b.Width - 110, Align.Right, Fonts.Label);
        if (count == 0) return;
        int rows = CoreRows(count, b.Width);
        int perRow = (count + rows - 1) / rows;
        float cell = (b.Width - 16) / perRow;
        float rowH = (b.Height - 34) / rows;
        bool numbers = cell >= 15 && rowH >= 34;
        float size = Math.Min(12, Math.Max(10, cell * .52f));
        for (int i = 0; i < count; i++)
        {
            int row = i / perRow, column = i % perRow;
            float cx = b.Left + 8 + cell * (column + .5f);
            float top = b.Top + 32 + row * rowH;
            float tubeH = rowH - (numbers ? size + 7 : 4);
            float tw = Math.Min(cell * .82f, 20);
            float fill = i < visual.Cores.Count ? (float)visual.Cores[i] / 100 : (float)cores[i] / 100;
            Vessel(Shape.Core, SKRect.Create(cx - tw / 2, top, tw, tubeH), Math.Clamp(fill, 0, 1), $"core{i}", scale: false);
            if (numbers)
                Text($"{Math.Round(cores[i]):0}", cx, top + rowH - 3, size, ValueOf(White), cell + 2, Align.Center, Fonts.Label);
        }
    }

    private void Memory(SKRect b)
    {
        if (variant == 21) { EdgeMemory(b); return; }
        ink.Owner = "crystal-ram";
        Text("RAM", b.Left + 10, b.Top + 22, 19, LabelOf(White), 60, Align.Left, Fonts.LabelBold);
        string value = live.Ram is { } ram ? $"{ram.Value} {live.RamTotal}".Trim() : "—";
        string percent = live.Ram is { } r2 ? $"{r2.Fill * 100:0} %" : "";
        float? fill = visual.Ram is { } rv ? (float)rv.Fill : null;
        var area = new SKRect(b.Left + 8, b.Top + 32, b.Right - 8, b.Bottom - 8);
        if (variant == 4)
        {
            Vessel(Shape.Slab, area, fill, "ram", scale: false, part: "ram");
            var inside = InnerOf("ram", area) ?? area;
            InlinePair(value, percent, inside.MidX, inside.MidY + 7, Math.Min(20, inside.Height * .45f), inside.Width - 16, halo: true);
            return;
        }
        float pw = Ink.Measure(percent, Fonts.LabelSemi, 15);
        if (percent.Length > 0) Text(percent, b.Right - 10, b.Top + 22, 15, ValueOf(White), pw + 4, Align.Right, Fonts.LabelSemi);
        Text(value, b.Right - 22 - pw, b.Top + 22, 15, ValueOf(White), b.Width - 90 - pw, Align.Right, Fonts.LabelSemi);
        Vessel(Shapes.Ram, area, fill, "ram", scale: true, part: "ram");
    }

    private void Drives(SKRect b)
    {
        if (variant == 21) { EdgeDrives(b); return; }
        ink.Owner = "crystal-nvme";
        Text("NVMe", b.Left + 10, b.Top + 22, 19, LabelOf(White), 70, Align.Left, Fonts.LabelBold);
        var drives = live.Drives;
        if (drives.Count == 0)
        {
            Text("—", b.Right - 10, b.Top + 22, 15, ValueOf(Muted), 40, Align.Right, Fonts.LabelSemi);
            return;
        }
        int perRow = DrivesPerRow(b.Width);
        int rows = Math.Min(3, (drives.Count + perRow - 1) / perRow);
        int shown = Math.Min(drives.Count, rows * perRow);
        if (shown < drives.Count) Text($"+{drives.Count - shown} more", b.Right - 10, b.Top + 22, 12, ValueOf(Muted), 90, Align.Right, Fonts.Label);
        bool labelsInHeader = variant is 2 or 9 or 10 && drives.Count <= 2 && shown == drives.Count;
        bool labelsInside = variant == 4;
        float cellW = (b.Width - 16) / perRow;
        float rowH = (b.Height - 32) / rows;
        var shape = Shapes.Drive;
        for (int i = 0; i < shown; i++)
        {
            var d = drives[i];
            var cell = SKRect.Create(b.Left + 8 + (i % perRow) * cellW, b.Top + 30 + (i / perRow) * rowH, cellW, rowH);
            string temp = d.Temp is double t ? $"{t.ToString("0", CultureInfo.InvariantCulture)} °C" : "—";
            string used = d.UsedPercent is double u ? $"{u:0} %" : "—";
            float? fill = d.UsedPercent is double uf ? (float)(uf / 100) : null;
            float labelH = labelsInHeader || labelsInside ? 0 : 19;
            var vesselBox = new SKRect(cell.Left + 4, cell.Top + 2, cell.Right - 4, cell.Bottom - labelH - 4);
            if (shape == Shape.Round)
            {
                float dd = Math.Min(vesselBox.Width, vesselBox.Height);
                vesselBox = SKRect.Create(vesselBox.MidX - dd / 2, vesselBox.Top, dd, dd);
            }
            Vessel(shape, vesselBox, fill, $"drive{i}", scale: !labelsInside && vesselBox.Height >= 40, part: "nvme");
            string line = $"{d.Letters}  {temp}  |  {used}";
            if (labelsInside)
                Text($"{d.Letters}  {temp}   {used}", vesselBox.MidX, vesselBox.MidY + 7, 15, ValueOf(White), vesselBox.Width - 20, Align.Center, Fonts.LabelSemi, halo: true);
            else if (labelsInHeader)
            {
                // "C:  41 °C  58 %" in the header row, over its drive
                float x = cell.Left + (i == 0 ? Math.Max(60, cell.Width * .3f) : cell.Width * .15f);
                Text($"{d.Letters}  {temp}  {used}", i == 0 ? b.Left + 10 + Math.Max(70, cellW * .32f) : cell.Left + 10, b.Top + 22, 13, ValueOf(White),
                    i == 0 ? cellW - Math.Max(70, cellW * .32f) - 6 : cellW - 14, Align.Left, Fonts.Label);
                _ = x;
            }
            else
                Text(line, cell.MidX, cell.Bottom - 4, 14.5f, ValueOf(White), cell.Width - 6, Align.Center, Fonts.Label);
        }
    }

    private void Network(SKRect b)
    {
        if (variant == 21) { EdgeNetwork(b); return; }
        ink.Owner = "crystal-network";
        Text("NETWORK", b.Left + 10, b.Top + 22, 19, LabelOf(White), 120, Align.Left, Fonts.LabelBold);
        var net = live.Net;
        if (net?.Link is { Length: > 0 } link) Text(link, b.Right - 10, b.Top + 22, 15, ValueOf(White), b.Width - 130, Align.Right, Fonts.LabelSemi);
        double? linkBits = net?.LinkBitsPerSecond is double lb && lb > 0 ? lb : null;
        // the level: the transfer as a share of the link speed, both in bits per second; no link speed, no level
        float? Level(double? bytes) => bytes is double v && linkBits is double l ? (float)Math.Clamp(v * 8 / l, 0, 1) : null;
        var vn = visual.Net ?? net;
        float? down = Level(vn?.DownBytesPerSecond), up = Level(vn?.UpBytesPerSecond);
        string downText = "↓ " + (net?.Down ?? "—"), upText = "↑ " + (net?.Up ?? "—");
        var area = new SKRect(b.Left + 8, b.Top + 32, b.Right - 8, b.Bottom - 6);
        float tubeH = Math.Min(34, (area.Height - 6) / 2);
        if (variant == 4)
        {
            tubeH = Math.Min((area.Height - 6) / 2, area.Width / Aspect("network", 7.7f));
            var top = SKRect.Create(area.Left, area.Top, area.Width, tubeH);
            var bottom = SKRect.Create(area.Left, area.Top + tubeH + 6, area.Width, tubeH);
            Vessel(Shape.Slab, top, down ?? 0, "down", scale: false, dir: Fill.Right, part: "network");
            Vessel(Shape.Slab, bottom, up ?? 0, "up", scale: false, dir: Fill.Right, part: "network");
            Text(downText, top.MidX, top.MidY + 6, 15, ValueOf(White), top.Width - 16, Align.Center, Fonts.LabelSemi, halo: true);
            Text(upText, bottom.MidX, bottom.MidY + 6, 15, ValueOf(White), bottom.Width - 16, Align.Center, Fonts.LabelSemi, halo: true);
            return;
        }
        float textW = Math.Max(Ink.Measure(downText, Fonts.LabelSemi, 15), Ink.Measure(upText, Fonts.LabelSemi, 15));
        textW = Math.Clamp(textW + 8, area.Width * .3f, area.Width * .42f);
        var tubes = new SKRect(area.Left, area.Top, area.Right - textW, area.Bottom);
        float gap = Math.Max(4, (tubes.Height - tubeH * 2) / 3);
        var t1 = SKRect.Create(tubes.Left, tubes.Top + gap, tubes.Width, tubeH);
        var t2 = SKRect.Create(tubes.Left, t1.Bottom + gap, tubes.Width, tubeH);
        Vessel(Shapes.Net, t1, down ?? 0, "down", scale: false, dir: Fill.Right, part: "network");
        Vessel(Shapes.Net, t2, up ?? 0, "up", scale: false, dir: Fill.Right, part: "network");
        Text(downText, area.Right - 2, t1.MidY + 5.5f, 15, ValueOf(White), textW - 6, Align.Right, Fonts.LabelSemi);
        Text(upText, area.Right - 2, t2.MidY + 5.5f, 15, ValueOf(White), textW - 6, Align.Right, Fonts.LabelSemi);
    }

    // ---------------------------------------------------------------- 21 Crystal Edge

    /// <summary>21: the emerald-cut glass on the left, temperature, load, clock and power in a 2 × 2 grid with captions.</summary>
    private void EdgeProcessor(SKRect b, bool gpu)
    {
        ink.Owner = gpu ? "crystal-gpu" : "crystal-cpu";
        var p = Device(gpu);
        Title(gpu ? "GPU" : "CPU", p.Name, b.Left + 10, b.Top + 22, b.Width - 20, false);
        var area = new SKRect(b.Left + 8, b.Top + 32, b.Right - 8, b.Bottom - 8);
        string part = gpu ? "gpu" : "cpu";
        float asp = ShownAspect(part, 1.66f);
        float vw = Math.Min(area.Width * .56f, area.Height * asp), vh = vw / asp;
        var vessel = SKRect.Create(area.Left, area.MidY - vh / 2, vw, vh);
        Vessel(Shape.Tank, vessel, p.Load, gpu ? "gpu" : "cpu", scale: false, part: part);
        var v = new SKRect(vessel.Right + 10, area.Top, area.Right, area.Bottom);
        float colW = v.Width / 2;
        float big = Math.Clamp(v.Height * .18f, 17, 26), small = Math.Clamp(big * .74f, 14, 19);
        float y1 = v.Top + v.Height * .34f, y2 = v.Top + v.Height * .78f;
        Cell(p.Temp, "Temp", v.Left + colW * .5f, y1, big, colW - 14);
        Cell(p.LoadText, "Load", v.Left + colW * 1.5f, y1, big, colW - 14);
        using (var line = new SKPaint { Color = RuleColor, StrokeWidth = 1, IsAntialias = true })
            canvas.DrawLine(v.Left + 4, v.Top + v.Height * .52f, v.Right - 2, v.Top + v.Height * .52f, line);
        Cell(p.Clock, "Clock", v.Left + colW * .5f, y2, small, colW - 14);
        Cell(p.Power, "Power", v.Left + colW * 1.5f, y2, small, colW - 14);
    }

    /// <summary>A reading with its caption under it, centred on x.</summary>
    private void Cell(string value, string caption, float x, float y, float size, float room)
    {
        Reading(value, x, y, size, room, Align.Center);
        Text(caption, x, y + 16, 12.5f, LabelOf(Caption), room, Align.Center, Fonts.Label);
    }

    private void EdgeMemory(SKRect b)
    {
        ink.Owner = "crystal-ram";
        Text("RAM", b.Left + 10, b.Top + 22, 19, LabelOf(White), 60, Align.Left, Fonts.LabelBold);
        string value = live.Ram is { } ram ? $"{ram.Value} {live.RamTotal}".Trim() : "—";
        string percent = live.Ram is { } r2 ? $"{r2.Fill * 100:0} %" : "";
        float? fill = visual.Ram is { } rv ? (float)rv.Fill : null;
        float pw = Ink.Measure(percent, Fonts.LabelBold, 17);
        if (percent.Length > 0)
        {
            Text(percent, b.Right - 10, b.Top + 22, 17, ValueOf(White), pw + 4, Align.Right, Fonts.LabelBold);
            using var line = new SKPaint { Color = RuleColor, StrokeWidth = 1, IsAntialias = true };
            canvas.DrawLine(b.Right - 22 - pw, b.Top + 9, b.Right - 22 - pw, b.Top + 24, line);
        }
        Text(value, b.Right - 34 - pw, b.Top + 22, 15, ValueOf(Caption), b.Width - 100 - pw, Align.Right, Fonts.Label);
        Vessel(Shape.Tank, new SKRect(b.Left + 8, b.Top + 32, b.Right - 8, b.Bottom - 8), fill, "ram", scale: false, part: "ram");
    }

    private void EdgeDrives(SKRect b)
    {
        ink.Owner = "crystal-nvme";
        Text("NVMe", b.Left + 10, b.Top + 22, 19, LabelOf(White), 70, Align.Left, Fonts.LabelBold);
        var drives = live.Drives;
        if (drives.Count == 0) { Text("—", b.Right - 10, b.Top + 22, 15, ValueOf(Muted), 40, Align.Right, Fonts.LabelSemi); return; }
        int perRow = DrivesPerRow(b.Width);
        int rows = Math.Min(3, (drives.Count + perRow - 1) / perRow);
        int shown = Math.Min(drives.Count, rows * perRow);
        if (shown < drives.Count) Text($"+{drives.Count - shown} more", b.Right - 10, b.Top + 22, 12, ValueOf(Muted), 90, Align.Right, Fonts.Label);
        float cellW = (b.Width - 16) / perRow, rowH = (b.Height - 32) / rows;
        using var sep = new SKPaint { Color = RuleColor, StrokeWidth = 1, IsAntialias = true };
        for (int i = 0; i < shown; i++)
        {
            var d = drives[i];
            var cell = SKRect.Create(b.Left + 8 + (i % perRow) * cellW, b.Top + 30 + (i / perRow) * rowH, cellW, rowH);
            float? fill = d.UsedPercent is double uf ? (float)(uf / 100) : null;
            Vessel(Shape.Tank, new SKRect(cell.Left + 4, cell.Top + 2, cell.Right - 4, cell.Bottom - 23), fill, $"drive{i}", scale: false, part: i % 2 == 0 ? "nvme" : "nvme-b");
            string temp = d.Temp is double t ? $"{t.ToString("0", CultureInfo.InvariantCulture)} °C" : "—";
            string used = d.UsedPercent is double u ? $"{u:0} %" : "—";
            float y = cell.Bottom - 4, lw = Ink.Measure(d.Letters, Fonts.LabelBold, 15);
            Text(d.Letters, cell.Left + 8, y, 15, Accent, lw + 2, Align.Left, Fonts.LabelBold);
            Text(temp, cell.Left + cell.Width * .42f, y, 15, ValueOf(White), cell.Width * .4f, Align.Center, Fonts.Label);
            Text(used, cell.Right - 8, y, 15, ValueOf(White), cell.Width * .3f, Align.Right, Fonts.LabelBold);
            if (i % perRow > 0) canvas.DrawLine(cell.Left, y - 14, cell.Left, y + 1, sep);
        }
    }

    /// <summary>21: "↓ Download" and its value above a fibre pipe, the same for upload; a light pulse runs through each pipe,
    /// faster and brighter with more traffic, the other way for upload; no reading, no pulse.</summary>
    private void EdgeNetwork(SKRect b)
    {
        ink.Owner = "crystal-network";
        Text("NETWORK", b.Left + 10, b.Top + 22, 19, LabelOf(White), 120, Align.Left, Fonts.LabelBold);
        var net = live.Net;
        if (net?.Link is { Length: > 0 } link) Text(link, b.Right - 10, b.Top + 22, 15, ValueOf(Caption), b.Width - 130, Align.Right, Fonts.Label);
        double? linkBits = net?.LinkBitsPerSecond is double lb && lb > 0 ? lb : null;
        float? Level(double? bytes) => bytes is double v && linkBits is double l ? (float)Math.Clamp(v * 8 / l, 0, 1) : null;
        var vn = visual.Net ?? net;
        var area = new SKRect(b.Left + 8, b.Top + 30, b.Right - 8, b.Bottom - 4);
        float rowH = area.Height / 2;
        for (int i = 0; i < 2; i++)
        {
            bool up = i == 1;
            var row = SKRect.Create(area.Left, area.Top + i * rowH, area.Width, rowH);
            float labelY = row.Top + 17;
            Text(up ? "↑" : "↓", row.Left + 2, labelY, 15, Accent, 14, Align.Left, Fonts.LabelBold);
            Text(up ? "Upload" : "Download", row.Left + 22, labelY, 15, LabelOf(White), row.Width * .45f, Align.Left, Fonts.Label);
            Text((up ? net?.Up : net?.Down) ?? "—", row.Right - 2, labelY, 17, ValueOf(White), row.Width * .5f, Align.Right, Fonts.LabelBold);
            string part = up ? "network-up" : "network";
            float? level = Level(up ? vn?.UpBytesPerSecond : vn?.DownBytesPerSecond);
            var pipe = new SKRect(row.Left, labelY + 5, row.Right, row.Bottom - 2);
            Vessel(Shape.Tank, pipe, level ?? 0, up ? "up" : "down", scale: false, dir: Fill.Right, part: part);
            if (level is float lv && Part(part) is { } art) Pulse(art, part, pipe, lv);
        }
    }

    private void Pulse(SKImage art, string part, SKRect pipe, float level)
    {
        if (PartJson(part) is not { } j || !j.TryGetProperty("travel", out var t) || t.GetArrayLength() != 4) return;
        int dir = j.TryGetProperty("direction", out var d) ? d.GetInt32() : 1;
        var (shown, img) = Place(art, part, pipe);
        float x0 = img.Left + t[0].GetSingle() * img.Width, y0 = img.Top + t[1].GetSingle() * img.Height;
        float x1 = img.Left + t[2].GetSingle() * img.Width, y1 = img.Top + t[3].GetSingle() * img.Height;
        float speed = .25f + level * 1.1f;
        float k = settings.Animation ? (time * speed) % 1f : .5f;
        if (dir < 0) k = 1 - k;
        float x = x0 + (x1 - x0) * k, y = y0 + (y1 - y0) * k;
        float rx = Math.Max(10, shown.Width * .07f), ry = Math.Max(3, shown.Height * .18f);
        byte a = (byte)(110 + 140 * Math.Clamp(level * 3, 0, 1));
        using var save = new SKAutoCanvasRestore(canvas);
        canvas.ClipRect(shown);
        canvas.Translate(x, y);
        canvas.Scale(rx / ry, 1);
        using var glow = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
        glow.Shader = SKShader.CreateRadialGradient(new SKPoint(0, 0), ry * 1.6f,
            new[] { SKColors.White.WithAlpha(a), Accent.WithAlpha((byte)(a * .7f)), Accent.WithAlpha(0) }, new[] { 0f, .35f, 1f }, SKShaderTileMode.Clamp);
        canvas.DrawCircle(0, 0, ry * 1.6f, glow);
    }

    // ---------------------------------------------------------------- values

    private sealed record Proc(string Name, string Temp, string LoadText, string Clock, string Power, float? Load, float? TempFill);

    private Proc Device(bool gpu)
    {
        var rows = gpu ? live.GpuRows : live.CpuRows;
        var hero = gpu ? live.Gpu : live.Cpu;
        string prefix = gpu ? "gpu." : "cpu.";
        var load = rows.FirstOrDefault(r => r.Key == prefix + "load");
        var visualRows = gpu ? visual.GpuRows : visual.CpuRows;
        var visualLoad = visualRows.FirstOrDefault(r => r.Key == prefix + "load") ?? load;
        var visualHero = gpu ? visual.Gpu : visual.Cpu;
        string name = gpu ? live.GpuName : live.CpuName;
        return new Proc(
            string.IsNullOrWhiteSpace(name) ? "—" : name,
            hero?.Temp is double t ? $"{t.ToString("0", CultureInfo.InvariantCulture)} °C" : "—",
            load != null ? $"{load.Value} %" : "—",
            Clock(rows.FirstOrDefault(r => r.Key == prefix + "clock")),
            Power(rows.FirstOrDefault(r => r.Key == prefix + "power")),
            visualLoad != null ? (float)Math.Clamp(visualLoad.Fill, 0, 1) : null,
            // the picture stays on its 0 to 100 °C scale; the number shows the real reading
            (visualHero ?? hero)?.Temp is double vt ? (float)Math.Clamp(vt / 100, 0, 1) : null);
    }

    private static string Clock(Row? row)
    {
        if (row == null) return "—";
        if (row.Unit == "MHz" && double.TryParse(row.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double mhz) && mhz >= 1000)
            return (mhz / 1000).ToString("0.00", CultureInfo.InvariantCulture) + " GHz";
        return $"{row.Value} {row.Unit}".Trim();
    }

    private static string Power(Row? row) => row == null ? "—" : $"{row.Value} {row.Unit}".Trim();

    /// <summary>Temperature and load as two big values with captions, clock and power on a line below.</summary>
    private void TwoValues(Proc p, SKRect r, bool withInfo, bool halo = false, bool onlyBig = false, bool compact = false)
    {
        float infoH = withInfo && !onlyBig ? Math.Clamp(r.Height * .24f, 15, 22) : 0;
        float capH = 16;
        float big = Math.Clamp((r.Height - infoH - capH) * .8f, 16, compact ? 26 : 36);
        float colW = r.Width / 2;
        float baseY = r.Top + (r.Height - infoH - capH - big) / 2 + big;
        Reading(p.Temp, r.Left + colW * .5f, baseY, big, colW - 8, Align.Center, halo);
        Reading(p.LoadText, r.Left + colW * 1.5f, baseY, big, colW - 8, Align.Center, halo);
        Text("Temp", r.Left + colW * .5f, baseY + capH, 12.5f, LabelOf(White), colW - 8, Align.Center, Fonts.Label, halo);
        Text("Load", r.Left + colW * 1.5f, baseY + capH, 12.5f, LabelOf(White), colW - 8, Align.Center, Fonts.Label, halo);
        if (infoH > 0)
            InlinePair(p.Clock, p.Power, r.MidX, r.Bottom - 3, Math.Min(16, infoH * .82f), r.Width, halo);
    }

    /// <summary>Values beside a vessel: temperature and load side by side, a rule, then clock and power.</summary>
    private void SideValues(Proc p, SKRect r, bool splitInfo)
    {
        float colW = r.Width / 2;
        float big = Math.Clamp(r.Height * .22f, 18, 32);
        big = Math.Min(big, big * (colW - 4) / Math.Max(1, Ink.Measure("100 %", Fonts.LabelSemi, big) * .9f));
        big = Math.Max(15, big);
        float y = r.Top + Math.Max(big + 4, r.Height * .3f);
        Reading(p.Temp, r.Left, y, big, colW - 4, Align.Left);
        Reading(p.LoadText, r.Left + colW + 2, y, big, colW - 4, Align.Left);
        Text("Temp", r.Left + 2, y + 17, 12.5f, LabelOf(White), colW - 6, Align.Left, Fonts.Label);
        Text("Load", r.Left + colW + 4, y + 17, 12.5f, LabelOf(White), colW - 6, Align.Left, Fonts.Label);
        float ruleY = y + 28;
        using (var line = new SKPaint { Color = RuleColor, StrokeWidth = 1, IsAntialias = true })
            canvas.DrawLine(r.Left, ruleY, r.Right - 2, ruleY, line);
        float info = Math.Clamp(r.Height * .13f, 13, 17);
        if (splitInfo && r.Bottom - ruleY > info * 2 + 14)
        {
            float step = Math.Min(info + 12, (r.Bottom - ruleY) / 2);
            Text(p.Clock, r.Left + r.Width / 2, ruleY + step, info, ValueOf(White), r.Width - 4, Align.Center, Fonts.Label);
            Text(p.Power, r.Left + r.Width / 2, ruleY + step * 2 - 2, info, ValueOf(White), r.Width - 4, Align.Center, Fonts.Label);
        }
        else
            InlinePair(p.Clock, p.Power, r.Left + r.Width / 2, Math.Min(r.Bottom - 6, ruleY + 12 + info + 4), info, r.Width - 2);
    }

    /// <summary>One side of a glass: a big reading, its caption, a short rule, then a small line (clock or power).</summary>
    private void Flank(string reading, string caption, string info, SKRect r, float anchor)
    {
        float big = Math.Clamp(r.Height * .2f, 18, 30);
        float block = big + 46;
        float top = r.Top + Math.Max(0, r.Height - block) * anchor;
        float x = r.MidX, y = top + big;
        Reading(reading, x, y, big, r.Width - 2, Align.Center);
        Text(caption, x, y + 16, 12.5f, LabelOf(White), r.Width - 2, Align.Center, Fonts.Label);
        using (var line = new SKPaint { Color = RuleColor, StrokeWidth = 1, IsAntialias = true })
            canvas.DrawLine(x - r.Width * .3f, y + 25, x + r.Width * .3f, y + 25, line);
        Text(info, x, y + 43, 14, ValueOf(White), r.Width - 2, Align.Center, Fonts.Label);
    }

    /// <summary>09: temperature, a rule, load, a rule, clock and power: stacked on the right.</summary>
    private void StackedValues(Proc p, SKRect r)
    {
        float big = Math.Clamp(r.Height * .19f, 15, 36);
        float step = (r.Height - 20) / 2;
        float x = r.MidX;
        using var line = new SKPaint { Color = RuleColor, StrokeWidth = 1, IsAntialias = true };
        Reading(p.Temp, x, r.Top + big + 4, big, r.Width - 4, Align.Center);
        Text("Temp", x, r.Top + big + 20, 13, LabelOf(White), r.Width - 4, Align.Center, Fonts.Label);
        canvas.DrawLine(r.Left + 10, r.Top + step - 2, r.Right - 10, r.Top + step - 2, line);
        Reading(p.LoadText, x, r.Top + step + big + 2, big, r.Width - 4, Align.Center);
        Text("Load", x, r.Top + step + big + 18, 13, LabelOf(White), r.Width - 4, Align.Center, Fonts.Label);
        canvas.DrawLine(r.Left, r.Bottom - 26, r.Right, r.Bottom - 26, line);
        InlinePair(p.Clock, p.Power, x, r.Bottom - 6, 14, r.Width);
    }

    /// <summary>A reading with its unit a little smaller: "62" large, "°C" beside it.</summary>
    private void Reading(string text, float x, float y, float size, float room, Align align, bool halo = false)
    {
        int cut = text.LastIndexOf(' ');
        string unit = cut > 0 ? text[(cut + 1)..] : "";
        var col = Warm(text);
        if (unit is not ("°C" or "%" or "W" or "GHz" or "MHz")) { Text(text, x, y, size, col, room, align, Fonts.LabelSemi, halo); return; }
        string number = text[..cut];
        float us = size * .86f;
        float wn = Ink.Measure(number, Fonts.LabelSemi, size), gap = size * .12f, wu = Ink.Measure(unit, Fonts.LabelSemi, us);
        float total = wn + gap + wu;
        if (total > room && room > 8) { float k = room / total; size = Math.Max(10, size * k); us = Math.Max(10, us * k); wn = Ink.Measure(number, Fonts.LabelSemi, size); gap = size * .12f; wu = Ink.Measure(unit, Fonts.LabelSemi, us); total = wn + gap + wu; }
        float left = align switch { Align.Center => x - total / 2, Align.Right => x - total, _ => x };
        Text(number, left, y, size, col, wn + 1, Align.Left, Fonts.LabelSemi, halo);
        Text(unit, left + wn + gap, y, us, col, wu + 1, Align.Left, Fonts.LabelSemi, halo);
    }

    /// <summary>"a  |  b" centred on x.</summary>
    private void InlinePair(string a, string c, float x, float y, float size, float room, bool halo = false)
    {
        size = Math.Max(10, size);
        const string bar = "  |  ";
        float wa = Ink.Measure(a, Fonts.Label, size), wb = Ink.Measure(bar, Fonts.Label, size), wc = Ink.Measure(c, Fonts.Label, size);
        float total = wa + wb + wc;
        if (total > room) { size = Math.Max(10, size * room / total); wa = Ink.Measure(a, Fonts.Label, size); wb = Ink.Measure(bar, Fonts.Label, size); wc = Ink.Measure(c, Fonts.Label, size); total = wa + wb + wc; }
        float left = x - total / 2;
        Text(a, left, y, size, Warm(a), wa + 1, Align.Left, Fonts.Label, halo);
        using (var line = new SKPaint { Color = ValueOf(White).WithAlpha(210), StrokeWidth = 1.2f, IsAntialias = true })
            canvas.DrawLine(left + wa + wb / 2, y - size * .78f, left + wa + wb / 2, y + size * .12f, line);
        Text(c, left + wa + wb, y, size, Warm(c), wc + 1, Align.Left, Fonts.Label, halo);
    }

    private void Title(string label, string name, float x, float y, float room, bool nameBelow, bool small = false)
    {
        float size = small ? 16 : 19;
        float lw = Ink.Measure(label, Fonts.LabelBold, size);
        Text(label, x, y, size, LabelOf(White), lw + 2, Align.Left, Fonts.LabelBold);
        if (nameBelow) return;
        using (var line = new SKPaint { Color = LabelOf(White).WithAlpha(210), StrokeWidth = 1.2f, IsAntialias = true })
            canvas.DrawLine(x + lw + 9, y - size * .72f, x + lw + 9, y + 1, line);
        Text(name, x + lw + 18, y - 1, small ? 11 : 13, ValueOf(White), room - lw - 18, Align.Left, Fonts.Label);
    }

    private void Text(string text, float x, float y, float size, SKColor color, float room, Align align, SKTypeface font, bool halo = false)
    {
        if (room < 8 || string.IsNullOrEmpty(text)) return;
        float wide = Ink.Measure(text, font, size);
        if (wide > room) size = Math.Max(10, size * .97f * room / wide);
        ink.Text(text, x, y, font, size, color, align, halo, maxWidth: room);
    }

    private void Rule(float left, float right, float y)
    {
        using var line = new SKPaint { Color = RuleColor, StrokeWidth = 1 };
        canvas.DrawLine(left, y, right, y, line);
        if (variant != 21) return;
        // 21 Crystal Edge: a short cyan accent where each rule starts
        line.Color = Accent; line.StrokeWidth = 2;
        canvas.DrawLine(left, y, left + 24, y, line);
    }

    private static int CoreRows(int count, float width)
    {
        if (count <= 0) return 1;
        int fit = Math.Max(8, (int)((width - 16) / 20));
        return Math.Max(1, (count + fit - 1) / fit);
    }

    private static int DrivesPerRow(float width) => width >= 600 ? 3 : 2;

    // ---------------------------------------------------------------- the parts: glass, liquid, scale, metal

    /// <summary>One vessel: its metal mount, the glass, the liquid at its level (null: no reading, the glass stays
    /// empty and dim), the scale and the fixed reflections on top.</summary>
    private void Vessel(Shape shape, SKRect r, float? level, string key, bool scale, Fill dir = Fill.Up, string? part = null)
    {
        if (r.Width < 6 || r.Height < 6) return;
        part ??= shape == Shape.Core ? "core" : null;
        if (part != null && Part(part) is { } art && PartGeom(part) is { } geom)
        {
            ArtVessel(art, geom.Inner, geom.Shape, geom.Cuts, r, level, key, scale, dir, part, geom.Spans);
            return;
        }
        if (shape is Shape.Round) { float d = Math.Min(r.Width, r.Height); r = SKRect.Create(r.MidX - d / 2, r.MidY - d / 2, d, d); }
        using var glass = new SKPath();
        using var inner = new SKPath();
        SKRect innerBox;
        switch (shape)
        {
            case Shape.Tank:
            {
                float cap = Math.Clamp(Math.Min(r.Height * .2f, r.Width * .12f), 9, 26);
                var body = new SKRect(r.Left + cap * .7f, r.Top + r.Height * .07f, r.Right - cap * .7f, r.Bottom - r.Height * .07f);
                GlassBack(body, Math.Min(7, body.Height * .16f));
                glass.AddRoundRect(body, Math.Min(7, body.Height * .16f), Math.Min(7, body.Height * .16f));
                innerBox = SKRect.Inflate(body, -Math.Max(2, cap * .25f), -Math.Max(2, body.Height * .07f));
                inner.AddRoundRect(innerBox, 4, 4);
                Liquid(inner, innerBox, level, key, dir);
                GlassFront(glass, body, horizontal: true);
                if (scale) Scale(innerBox, Math.Max(innerBox.Left + 4, innerBox.Left + cap * .2f));
                EndBlock(SKRect.Create(r.Left, r.Top, cap, r.Height));
                EndBlock(SKRect.Create(r.Right - cap, r.Top, cap, r.Height));
                break;
            }
            case Shape.Knurl:
            {
                float ring = Math.Clamp(r.Height * .2f, 6, 22);
                var body = new SKRect(r.Left + ring * .8f, r.Top + r.Height * .14f, r.Right - ring * .8f, r.Bottom - r.Height * .14f);
                GlassBack(body, body.Height / 2.4f);
                glass.AddRoundRect(body, body.Height * .18f, body.Height * .18f);
                innerBox = SKRect.Inflate(body, -2, -body.Height * .1f);
                inner.AddRoundRect(innerBox, innerBox.Height * .2f, innerBox.Height * .2f);
                Liquid(inner, innerBox, level, key, dir);
                GlassFront(glass, body, horizontal: true);
                if (scale) Scale(innerBox, innerBox.Left + 6);
                KnurlRing(SKRect.Create(r.Left, r.Top, ring, r.Height), vertical: false);
                KnurlRing(SKRect.Create(r.Right - ring, r.Top, ring, r.Height), vertical: false);
                break;
            }
            case Shape.Standing:
            case Shape.Core:
            {
                bool core = shape == Shape.Core;
                float cap = core ? Math.Clamp(r.Width * .42f, 3, 7) : Math.Clamp(r.Width * .2f, 8, 24);
                var body = new SKRect(r.Left + r.Width * (core ? .1f : .08f), r.Top + cap * .8f, r.Right - r.Width * (core ? .1f : .08f), r.Bottom - cap * .8f);
                GlassBack(body, Math.Min(body.Width * .18f, 6));
                glass.AddRoundRect(body, Math.Min(body.Width * .18f, 6), Math.Min(body.Width * .18f, 6));
                innerBox = SKRect.Inflate(body, -Math.Max(1.2f, body.Width * .08f), -Math.Max(1, cap * .15f));
                inner.AddRect(innerBox);
                Liquid(inner, innerBox, level, key, dir, sparse: core);
                GlassFront(glass, body, horizontal: false);
                if (scale && !core) Scale(innerBox, innerBox.Left + 3);
                if (core)
                {
                    MetalCap(SKRect.Create(r.Left, r.Top, r.Width, cap));
                    MetalCap(SKRect.Create(r.Left, r.Bottom - cap, r.Width, cap));
                }
                else
                {
                    KnurlRing(SKRect.Create(r.Left - r.Width * .04f, r.Top, r.Width * 1.08f, cap), vertical: true);
                    KnurlRing(SKRect.Create(r.Left - r.Width * .04f, r.Bottom - cap, r.Width * 1.08f, cap), vertical: true);
                }
                break;
            }
            case Shape.Slab:
            {
                float radius = Math.Min(r.Height * .24f, 22);
                GlassBack(r, radius);
                glass.AddRoundRect(r, radius, radius);
                innerBox = SKRect.Inflate(r, -5, -5);
                inner.AddRoundRect(innerBox, radius - 4, radius - 4);
                Liquid(inner, innerBox, level, key, dir);
                GlassFront(glass, r, horizontal: true);
                // a thin bright aluminium rim
                using var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.4f, Shader = MetalShader(r, vertical: true) };
                canvas.DrawRoundRect(SKRect.Inflate(r, -1.2f, -1.2f), radius, radius, rim);
                break;
            }
            case Shape.Round:
            {
                float ringW = Math.Max(4, r.Width * .1f);
                var face = SKRect.Inflate(r, -ringW, -ringW);
                GlassBack(face, face.Width / 2);
                glass.AddOval(face);
                innerBox = SKRect.Inflate(face, -2, -2);
                inner.AddOval(innerBox);
                Liquid(inner, innerBox, level, key, dir);
                GlassFront(glass, face, horizontal: true, round: true);
                if (scale) Scale(SKRect.Inflate(innerBox, -innerBox.Width * .14f, -innerBox.Height * .14f), innerBox.Left + innerBox.Width * .2f);
                MetalRing(r, ringW, round: true);
                break;
            }
            case Shape.Octagon:
            {
                float ringW = Math.Clamp(Math.Min(r.Width, r.Height) * .09f, 4, 12);
                using var outer = Octagon(r, Math.Min(r.Width, r.Height) * .2f);
                var face = SKRect.Inflate(r, -ringW, -ringW);
                using (var back = Octagon(face, Math.Min(face.Width, face.Height) * .18f)) { GlassBackPath(back, face); glass.AddPath(back); }
                innerBox = SKRect.Inflate(face, -2, -2);
                using (var ip = Octagon(innerBox, Math.Min(innerBox.Width, innerBox.Height) * .17f)) inner.AddPath(ip);
                Liquid(inner, innerBox, level, key, dir);
                GlassFront(glass, face, horizontal: true);
                if (scale) Scale(SKRect.Inflate(innerBox, 0, -innerBox.Height * .1f), innerBox.Left + innerBox.Width * .08f);
                MetalFrame(outer, glass, r);
                break;
            }
            case Shape.Capsule:
            case Shape.Pill:
            {
                bool bands = shape == Shape.Capsule;
                var body = bands ? new SKRect(r.Left, r.Top + r.Height * .1f, r.Right, r.Bottom - r.Height * .1f) : SKRect.Inflate(r, -Math.Max(3, r.Height * .07f), -Math.Max(3, r.Height * .07f));
                float radius = body.Height / 2;
                GlassBack(body, radius);
                glass.AddRoundRect(body, radius, radius);
                innerBox = SKRect.Inflate(body, -Math.Max(2, radius * .12f), -Math.Max(2, radius * .12f));
                inner.AddRoundRect(innerBox, innerBox.Height / 2, innerBox.Height / 2);
                Liquid(inner, innerBox, level, key, dir);
                GlassFront(glass, body, horizontal: true);
                if (scale) Scale(SKRect.Inflate(innerBox, 0, -innerBox.Height * .05f), innerBox.Left + (bands ? Math.Max(radius * 1.05f, r.Width * .12f) + Math.Clamp(r.Height * .2f, 6, 22) * .5f + 4 : radius * .9f));
                if (bands)
                {
                    float bw = Math.Clamp(r.Height * .2f, 6, 22);
                    float at = Math.Max(radius * 1.05f, r.Width * .12f);
                    KnurlRing(SKRect.Create(r.Left + at - bw / 2, r.Top, bw, r.Height), vertical: false);
                    KnurlRing(SKRect.Create(r.Right - at - bw / 2, r.Top, bw, r.Height), vertical: false);
                }
                else
                {
                    using var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = Math.Max(3, r.Height * .1f), Shader = MetalShader(r, vertical: true) };
                    canvas.DrawRoundRect(SKRect.Inflate(body, -rim.StrokeWidth * .2f, -rim.StrokeWidth * .2f), radius, radius, rim);
                    using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = new SKColor(20, 22, 24, 200) };
                    canvas.DrawRoundRect(body, radius, radius, edge);
                    Screws(new[] { new SKPoint(body.Left + radius * .55f, body.MidY), new SKPoint(body.Right - radius * .55f, body.MidY) }, Math.Max(1.6f, r.Height * .045f));
                }
                break;
            }
            case Shape.Flat:
            {
                float radius = r.Height / 2;
                GlassBack(r, radius);
                glass.AddRoundRect(r, radius, radius);
                // the liquid runs along the lower part of the glass, the scale numbers sit above it
                innerBox = new SKRect(r.Left + radius * .55f, r.Top + r.Height * .62f, r.Right - radius * .55f, r.Bottom - r.Height * .2f);
                inner.AddRoundRect(innerBox, innerBox.Height / 2, innerBox.Height / 2);
                Liquid(inner, innerBox, level, key, Fill.Right, thin: true);
                GlassFront(glass, r, horizontal: true);
                FlatScale(r, innerBox);
                using var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Shader = MetalShader(r, vertical: true) };
                canvas.DrawRoundRect(SKRect.Inflate(r, -.8f, -.8f), radius, radius, rim);
                break;
            }
        }
    }

    /// <summary>The glass from behind: almost black, a faint cold tint and darker towards the walls.</summary>
    private void GlassBack(SKRect body, float radius)
    {
        using var path = new SKPath();
        path.AddRoundRect(body, radius, radius);
        GlassBackPath(path, body);
    }

    private void GlassBackPath(SKPath path, SKRect body)
    {
        using var paint = new SKPaint { IsAntialias = true };
        paint.Shader = SKShader.CreateLinearGradient(new(0, body.Top), new(0, body.Bottom),
            new[] { new SKColor(34, 44, 50, 255), new SKColor(5, 9, 12, 255), new SKColor(3, 6, 9, 255), new SKColor(20, 28, 34, 255) },
            new[] { 0f, .12f, .85f, 1f }, SKShaderTileMode.Clamp);
        canvas.DrawPath(path, paint);
    }

    /// <summary>The liquid inside the inner contour: ice blue, deeper and darker towards the bottom, a bright
    /// waterline, a gentle surface and a few small bubbles. Its level follows the reading, eased between updates.</summary>
    private static float Frac(float x) => x - MathF.Floor(x);

    /// <summary>Inside the coolant: light ripples drifting through it and bubbles rising to the surface, more of both when busy.</summary>
    private void LiveWater(SKRect water, string k, float load, float heat)
    {
        if (water.Height < 6 || water.Width < 6) return;
        int seed = k.Sum(c => c);
        // light ripples: soft bright bands drifting slowly sideways
        using (var band = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Screen, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(2, water.Width * .035f)) })
        {
            var tint = Palette.Mix(Reflection, new SKColor(255, 210, 150), Math.Clamp((heat - .2f) / .5f, 0, 1));
            for (int i = 0; i < 3; i++)
            {
                float u = Frac(time * (.05f + .02f * i) + i * .37f + seed * .013f);
                float x = water.Left - water.Width * .2f + u * water.Width * 1.4f, wdt = water.Width * (.08f + .04f * i);
                band.Color = tint.WithAlpha((byte)(26 + 18 * load));
                using var path = new SKPath();
                path.MoveTo(x, water.Top); path.LineTo(x + wdt, water.Top); path.LineTo(x + wdt - water.Height * .35f, water.Bottom); path.LineTo(x - water.Height * .35f, water.Bottom); path.Close();
                canvas.DrawPath(path, band);
            }
        }
        // rising bubbles: they start at the bottom, wobble, grow a little and vanish at the surface
        int n = (int)Math.Clamp(water.Width * water.Height / 700f * (.35f + load), 3, 34);
        using var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f };
        using var dot = new SKPaint { IsAntialias = true };
        for (int i = 0; i < n; i++)
        {
            float r1 = Frac(MathF.Sin(i * 12.9898f + seed) * 43758.55f), r2 = Frac(MathF.Sin(i * 78.233f + seed) * 12345.67f);
            float speed = (.12f + .22f * r2) * (.6f + load);
            float u = Frac(time * speed + r1);
            float x = water.Left + water.Width * (.06f + .88f * r1) + MathF.Sin(time * 3 + i) * 1.6f * u;
            float yb = water.Bottom - 2 - (water.Height - 4) * u;
            float rad = Math.Clamp(water.Width * .006f, .7f, 1.6f) * (1 + .8f * r2) * (.7f + .5f * u);
            byte a = (byte)(190 * MathF.Min(1, MathF.Min(u * 6, (1 - u) * 5)));
            ring.Color = SKColors.White.WithAlpha(a);
            canvas.DrawCircle(x, yb, rad, ring);
            dot.Color = SKColors.White.WithAlpha((byte)(a * .8f));
            canvas.DrawCircle(x - rad * .35f, yb - rad * .35f, rad * .3f, dot);
        }
    }

    private void Liquid(SKPath inner, SKRect box, float? level, string key, Fill dir, bool sparse = false, bool thin = false, SKImage? full = null, SKRect fullRect = default,
        SKImage? amber = null, SKImage? ruby = null, float heat = 0)
    {
        if (level is not float target) return;
        string k = $"crystal{variant}:{key}";
        var (eased, velocity) = Fx.Level(k, Math.Clamp(target, 0, 1), time, Animate, 42, 8.5);
        float f = (float)Math.Clamp(eased, 0, 1);
        if (f <= .001f) return;
        using var restore = new SKAutoCanvasRestore(canvas);
        canvas.ClipPath(inner, antialias: true);
        using var paint = new SKPaint { IsAntialias = true };
        if (dir == Fill.Right)
        {
            // a horizontal column: fills from the left, its front edge rounded like a meniscus
            float right = box.Left + box.Width * f;
            if (full != null)
            {
                // Astra's filled glass, shown from the left up to the level, with a soft bright front edge
                using (new SKAutoCanvasRestore(canvas))
                {
                    canvas.ClipRect(new SKRect(box.Left - 2, box.Top - 2, right, box.Bottom + 2), antialias: true);
                    DrawCoolant(full, amber, ruby, heat, fullRect);
                    if (Animate && right - box.Left > 8)
                    {
                        // the coolant flows: a soft light runs along the column
                        float u = Frac(time * (.25f + f * .5f) + key.Length * .17f);
                        float x = box.Left + (right - box.Left) * u;
                        using var flow = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Screen, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(2, box.Height * .4f)),
                            Color = Reflection.WithAlpha((byte)(70 + 60 * f)) };
                        canvas.DrawOval(x, box.MidY, Math.Max(6, box.Height * 1.4f), box.Height * .35f, flow);
                    }
                }
                using var edgeGlow = new SKPaint { IsAntialias = true, Color = Surface.WithAlpha(150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2f) };
                canvas.DrawRect(SKRect.Create(right - 1.5f, box.Top, 2, box.Height), edgeGlow);
                return;
            }
            var col = new SKRect(box.Left, box.Top + (thin ? 0 : box.Height * .18f), right, box.Bottom);
            paint.Shader = SKShader.CreateLinearGradient(new(0, col.Top), new(0, col.Bottom),
                new[] { Palette.Mix(LitLiquid, Surface, .35).WithAlpha(240), LitLiquid.WithAlpha(235), MidLiquid.WithAlpha(240) }, new[] { 0f, .5f, 1f }, SKShaderTileMode.Clamp);
            canvas.DrawRoundRect(col, Math.Min(col.Height / 2, 6), Math.Min(col.Height / 2, 6), paint);
            paint.Shader = null;
            using var top = new SKPaint { IsAntialias = true, Color = Waterline.WithAlpha(230), StrokeWidth = thin ? 1.2f : 1.1f, Style = SKPaintStyle.Stroke };
            canvas.DrawLine(col.Left + 2, col.Top + .8f, Math.Max(col.Left + 2, col.Right - 3), col.Top + .8f, top);
            using var glow = new SKPaint { IsAntialias = true, Color = Ice.WithAlpha(110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.2f) };
            canvas.DrawCircle(col.Right - 1.5f, col.MidY, Math.Min(col.Height * .5f, 4), glow);
            if (!thin) Sparkles(col, k, sparse ? 2 : (int)Math.Clamp(col.Width / 22, 2, 8));
            Glitter(col, k, (int)Math.Clamp(col.Width * col.Height / 30, 3, 140));
            return;
        }
        float y = box.Bottom - box.Height * f;
        // living water: always a visible wave, livelier the fuller (busier) the glass, and a real slosh while the level moves
        float amp = Animate && settings.FxSlosh ? Math.Min(Math.Min(box.Height * Math.Min(.075f, .016f + f * .02f + (float)Math.Abs(velocity) * .09f), 9f), box.Width * .045f) : 0;
        float phase = Animate ? time * (2.1f + f * 1.4f) + key.Length : 0;
        using var surface = new SKPath();
        const int steps = 40;
        for (int i = 0; i <= steps; i++)
        {
            float u = i / (float)steps;
            float x = box.Left + u * box.Width;
            float wall = Math.Min(x - box.Left, box.Right - x);
            float meniscus = Math.Min(2.4f, box.Height * .04f) * MathF.Exp(-wall / 3.2f);
            float yy = y + amp * MathF.Sin(u * 7.5f + phase) * .55f + amp * MathF.Sin(u * 15f - phase * 1.4f) * .25f + amp * MathF.Sin(u * 3.1f - phase * .6f) * .3f - meniscus;
            if (i == 0) surface.MoveTo(x, yy); else surface.LineTo(x, yy);
        }
        using var body = new SKPath(surface);
        body.LineTo(box.Right, box.Bottom + 1);
        body.LineTo(box.Left, box.Bottom + 1);
        body.Close();
        if (full != null)
        {
            // Astra's filled glass below the moving surface: exactly the coolant of the reference pictures
            using (new SKAutoCanvasRestore(canvas))
            {
                canvas.ClipPath(body, antialias: true);
                DrawCoolant(full, amber, ruby, heat, fullRect);
                // bubbles and light ripples in the larger glasses; the thin core vials keep only their calm wave
                if (Animate && !sparse && box.Width >= 24) LiveWater(new SKRect(box.Left, y - amp, box.Right, box.Bottom), k, f, heat);
            }
            float lw = Math.Clamp((heat - .2f) / .3f, 0, 1), lh = Math.Clamp((heat - .6f) / .3f, 0, 1);
            var line = Palette.Mix(Palette.Mix(Surface, new SKColor(255, 196, 92), lw), new SKColor(255, 86, 72), lh);
            if (amber == null) line = Surface;
            using (var glowFull = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = line.WithAlpha(200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.6f) })
                canvas.DrawPath(surface, glowFull);
            using (var lineFull = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = box.Height > 40 ? 1.3f : 1f, Color = line.WithAlpha(235) })
                canvas.DrawPath(surface, lineFull);
            Sparkles(new SKRect(box.Left, y + 2, box.Right, box.Bottom), k, sparse ? 2 : (int)Math.Clamp(box.Width * (box.Bottom - y) / 900, 2, 12));
            return;
        }
        paint.Shader = SKShader.CreateLinearGradient(new(0, y), new(0, box.Bottom),
            new[] { Palette.Mix(LitLiquid, Surface, .42).WithAlpha(235), Palette.Mix(LitLiquid, Surface, .12).WithAlpha(222), Palette.Mix(LitLiquid, MidLiquid, .45).WithAlpha(228), DeepLiquid.WithAlpha(235) },
            new[] { 0f, .3f, .72f, 1f }, SKShaderTileMode.Clamp);
        canvas.DrawPath(body, paint);
        // light bent through the bottom of the glass: soft moving caustics near the floor
        if (box.Bottom - y > 10)
        {
            using var noise = SKShader.CreatePerlinNoiseFractalNoise(.06f, .18f, 2, key.Length, new SKPointI(0, 0))
                .WithLocalMatrix(SKMatrix.CreateTranslation(Animate ? -time * 6 : 0, 0));
            using var caustic = new SKPaint { IsAntialias = true, Shader = SKShader.CreateCompose(noise,
                SKShader.CreateLinearGradient(new(0, box.Bottom - Math.Min(24, (box.Bottom - y) * .45f)), new(0, box.Bottom), new[] { SKColors.Transparent, Reflection.WithAlpha(70) }, null, SKShaderTileMode.Clamp), SKBlendMode.DstIn),
                BlendMode = SKBlendMode.Screen };
            canvas.DrawPath(body, caustic);
        }
        // light caught just under the surface
        paint.Shader = SKShader.CreateLinearGradient(new(0, y), new(0, y + Math.Min(18, (box.Bottom - y) * .5f)),
            new[] { Surface.WithAlpha(120), SKColors.Transparent }, null, SKShaderTileMode.Clamp);
        paint.BlendMode = SKBlendMode.Screen;
        canvas.DrawPath(body, paint);
        paint.BlendMode = SKBlendMode.SrcOver;
        // depth at the sides: the round glass bends the light away at its walls
        paint.Shader = SKShader.CreateLinearGradient(new(box.Left, 0), new(box.Right, 0),
            new[] { new SKColor(0, 8, 12, 150), SKColors.Transparent, SKColors.Transparent, new SKColor(0, 8, 12, 150) }, new[] { 0f, .2f, .8f, 1f }, SKShaderTileMode.Clamp);
        canvas.DrawPath(body, paint);
        paint.Shader = null;
        // the bright waterline with a soft glow just under it
        using (var glow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = Surface.WithAlpha(235), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3f) })
            canvas.DrawPath(surface, glow);
        using (var line = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = box.Height > 40 ? 1.3f : 1f, Color = Surface.WithAlpha(230) })
            canvas.DrawPath(surface, line);
        Sparkles(new SKRect(box.Left, y + 2, box.Right, box.Bottom), k, sparse ? 3 : (int)Math.Clamp(box.Width * (box.Bottom - y) / 500, 3, 22));
        Glitter(new SKRect(box.Left + 1, y + 2, box.Right - 1, box.Bottom - 1), k, sparse ? 7 : (int)Math.Clamp(box.Width * (box.Bottom - y) / 38, 10, 320));
    }

    /// <summary>The coolant picture: ice blue, with amber and then ruby faded in over it as the part warms up.</summary>
    private void DrawCoolant(SKImage full, SKImage? amber, SKImage? ruby, float heat, SKRect rect)
    {
        canvas.DrawImage(full, rect, ArtPaint);
        static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
        float warm = Smooth(.2f, .5f, heat), hot = Smooth(.6f, .9f, heat);
        if (amber != null && warm > 0)
            using (var p = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * warm)) })
                canvas.DrawImage(amber, rect, p);
        if (ruby != null && hot > 0)
            using (var p = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * hot)) })
                canvas.DrawImage(ruby, rect, p);
    }

    /// <summary>Few small bubbles, rising slowly (still when motion is off).</summary>
    private void Sparkles(SKRect area, string key, int count)
    {
        // the bubbles switch is for moving bubbles; a still picture (preview, motion off) always looks the same
        if (area.Height < 3 || area.Width < 3 || (Animate && !settings.SmartBubbles)) return;
        int seed = Stable(key) & 0x7fff;
        using var dot = new SKPaint { IsAntialias = true };
        for (int i = 0; i < count; i++)
        {
            float h1 = Hash(seed + i * 3), h2 = Hash(seed + i * 7 + 1), h3 = Hash(seed + i * 11 + 2);
            float rise = Animate ? (time * (.05f + .06f * h3) + h2) % 1f : h2;
            float x = area.Left + 2 + h1 * (area.Width - 4) + (Animate ? MathF.Sin(time * 1.7f + i) * .6f : 0);
            float y = area.Bottom - 1 - rise * (area.Height - 2);
            float rad = .55f + h3 * 1.05f;
            float fade = Math.Clamp(rise * 6, 0, 1) * Math.Clamp((1 - rise) * 6, 0, 1);
            dot.Color = Reflection.WithAlpha((byte)((60 + 140 * h3) * fade));
            canvas.DrawCircle(x, y, rad, dot);
        }
    }

    /// <summary>Fine specks of light in the coolant that twinkle slowly, like the reflections in lit liquid.</summary>
    private void Glitter(SKRect area, string key, int count)
    {
        if (area.Height < 2 || area.Width < 2) return;
        int seed = (Stable(key) & 0x7fff) + 911;
        using var dot = new SKPaint { IsAntialias = true };
        for (int i = 0; i < count; i++)
        {
            float h1 = Hash(seed + i * 5), h2 = Hash(seed + i * 9 + 3), h3 = Hash(seed + i * 13 + 7);
            float twinkle = Animate ? .55f + .45f * MathF.Sin(time * (1.2f + h3 * 2.4f) + i * 1.7f) : .8f;
            float drift = Animate ? (time * (.008f + .012f * h3)) % 1f : 0;
            float x = area.Left + h1 * area.Width, y = area.Top + ((h2 - drift) % 1f + 1) % 1f * area.Height;
            dot.Color = Reflection.WithAlpha((byte)Math.Min(255, 110 + 145 * h3 * twinkle));
            float rad = .35f + .6f * h3 * h3;
            canvas.DrawCircle(x, y, rad, dot);
            if (h3 > .8f)
            {
                // the brightest specks glow a little
                dot.Color = Surface.WithAlpha((byte)(70 * twinkle));
                canvas.DrawCircle(x, y, rad * 2.6f, dot);
            }
        }
    }

    private static float Hash(int n) { float s = MathF.Sin(n * 12.9898f) * 43758.5453f; return s - MathF.Floor(s); }

    /// <summary>The glass from the front: a fine bright edge, a highlight along the top, a softer one below it and a
    /// thin light line along the bottom: fixed, so they read as glass in front of the moving liquid.</summary>
    private void GlassFront(SKPath glass, SKRect body, bool horizontal, bool round = false)
    {
        using var restore = new SKAutoCanvasRestore(canvas);
        using var paint = new SKPaint { IsAntialias = true };
        canvas.Save();
        canvas.ClipPath(glass, antialias: true);
        if (horizontal)
        {
            // the curved front catches the light along the top and, fainter, along the bottom
            paint.Shader = SKShader.CreateLinearGradient(new(0, body.Top), new(0, body.Bottom),
                new[] { new SKColor(255, 255, 255, 85), new SKColor(255, 255, 255, 22), SKColors.Transparent, SKColors.Transparent, new SKColor(255, 255, 255, 18), new SKColor(255, 255, 255, 60) },
                new[] { 0f, .09f, .26f, .8f, .93f, 1f }, SKShaderTileMode.Clamp);
            canvas.DrawRect(body, paint);
            // the long soft specular streak just under the top edge, fading out at both ends
            float sy = body.Top + body.Height * (round ? .15f : .11f);
            float sh = Math.Clamp(body.Height * .05f, 1.2f, 3.2f);
            paint.Shader = SKShader.CreateLinearGradient(new(body.Left, 0), new(body.Right, 0),
                new[] { SKColors.Transparent, new SKColor(255, 255, 255, 140), new SKColor(255, 255, 255, 210), new SKColor(255, 255, 255, 150), SKColors.Transparent },
                new[] { .03f, .14f, .42f, .8f, .97f }, SKShaderTileMode.Clamp);
            paint.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(.6f, sh * .45f));
            if (round)
                canvas.DrawOval(SKRect.Create(body.MidX - body.Width * .3f, sy - sh, body.Width * .6f, sh * 2.2f), paint);
            else
                canvas.DrawRoundRect(SKRect.Create(body.Left + body.Height * .15f, sy - sh / 2, body.Width - body.Height * .3f, sh), sh / 2, sh / 2, paint);
            // a faint window reflection on the left, slanted
            if (body.Height >= 30 && !round)
            {
                paint.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f);
                paint.Shader = null;
                paint.Color = new SKColor(255, 255, 255, 26);
                using var slant = new SKPath();
                float x0 = body.Left + Math.Min(body.Width * .1f, 30);
                slant.MoveTo(x0, body.Top + 3); slant.LineTo(x0 + body.Height * .2f, body.Top + 3);
                slant.LineTo(x0 + body.Height * .05f, body.Bottom - 3); slant.LineTo(x0 - body.Height * .15f, body.Bottom - 3); slant.Close();
                canvas.DrawPath(slant, paint);
            }
            paint.MaskFilter = null;
        }
        else
        {
            paint.Shader = SKShader.CreateLinearGradient(new(body.Left, 0), new(body.Right, 0),
                new[] { new SKColor(255, 255, 255, 70), new SKColor(255, 255, 255, 16), SKColors.Transparent, new SKColor(255, 255, 255, 12), new SKColor(255, 255, 255, 55) },
                new[] { 0f, .12f, .4f, .82f, 1f }, SKShaderTileMode.Clamp);
            canvas.DrawRect(body, paint);
            float sx = body.Left + body.Width * .22f;
            float sw = Math.Clamp(body.Width * .09f, .8f, 3f);
            paint.Shader = SKShader.CreateLinearGradient(new(0, body.Top), new(0, body.Bottom),
                new[] { SKColors.Transparent, new SKColor(255, 255, 255, 190), new SKColor(255, 255, 255, 120), SKColors.Transparent },
                new[] { 0f, .1f, .82f, 1f }, SKShaderTileMode.Clamp);
            paint.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(.4f, sw * .4f));
            canvas.DrawRect(SKRect.Create(sx, body.Top, sw, body.Height), paint);
            paint.MaskFilter = null;
        }
        canvas.Restore();
        // the glass wall: a bright outer edge and, a little inside, the inner surface
        using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.1f, Color = new SKColor(230, 244, 250, 140) };
        canvas.DrawPath(glass, edge);
        if (body.Width > 14 && body.Height > 14)
        {
            float k = Math.Min(2.6f, Math.Min(body.Width, body.Height) * .05f);
            using var innerWall = new SKPath();
            glass.Transform(SKMatrix.CreateScale((body.Width - 2 * k) / body.Width, (body.Height - 2 * k) / body.Height, body.MidX, body.MidY), innerWall);
            edge.Color = new SKColor(220, 238, 246, 42);
            edge.StrokeWidth = .8f;
            canvas.DrawPath(innerWall, edge);
        }
    }

    /// <summary>Ticks at 0, 25, 50, 75 and 100 along the left of the liquid, with the numbers where there is room.</summary>
    private void Scale(SKRect box, float x)
    {
        if (box.Height < 22) return;
        box = SKRect.Inflate(box, 0, -Math.Min(6, box.Height * .06f));
        using var tick = new SKPaint { IsAntialias = true, Color = new SKColor(225, 232, 236, 200), StrokeWidth = 1 };
        bool numbers = box.Height >= 34 && box.Width >= 40;
        float size = 10;
        for (int i = 0; i <= 20; i++)
        {
            float y = box.Bottom - 2 - (box.Height - 4) * i / 20f;
            bool major = i % 5 == 0;
            if (!major && box.Height < 50) continue;
            tick.StrokeWidth = major ? 1.1f : .7f;
            canvas.DrawLine(x, y, x + (major ? 6 : 3.5f), y, tick);
            if (major && numbers && (i % 10 == 0 || box.Height >= 66))
                ink.Text((i * 5).ToString(CultureInfo.InvariantCulture), x + 9, y + size * .36f, Fonts.Label, size, new SKColor(228, 234, 238), Align.Left);
        }
        tick.StrokeWidth = .9f;
        canvas.DrawLine(x, box.Top + 2, x, box.Bottom - 2, tick);
    }

    /// <summary>The flat glass of 10: numbers 0 to 100 above the liquid, ticks along it.</summary>
    private void FlatScale(SKRect r, SKRect liquid)
    {
        using var tick = new SKPaint { IsAntialias = true, Color = new SKColor(225, 232, 236, 200), StrokeWidth = 1 };
        bool numbers = r.Height >= 15 && liquid.Width >= 120;
        for (int i = 0; i <= 20; i++)
        {
            float x = liquid.Left + 2 + (liquid.Width - 4) * i / 20f;
            bool major = i % 5 == 0;
            canvas.DrawLine(x, liquid.Top - (major ? 5 : 2.5f), x, liquid.Top - 1, tick);
            if (major && numbers)
                ink.Text((i * 5).ToString(CultureInfo.InvariantCulture), x, Math.Max(r.Top + 9, liquid.Top - 6.5f), Fonts.Label, 10, new SKColor(232, 238, 240), Align.Center);
        }
    }

    // ---------------------------------------------------------------- the photographed parts

    private static readonly Dictionary<string, SKImage?> Parts = new(StringComparer.Ordinal);
    private static readonly List<SKImage> Retired = new();

    /// <summary>Frees the pictures put aside at the previous design switch and puts these aside in their place:
    /// decoded pictures hold their pixels outside .NET, so letting them go alone would let memory pile up.</summary>
    private static void Retire(IEnumerable<SKImage?> images)
    {
        lock (Retired)
        {
            foreach (var old in Retired) old.Dispose();
            Retired.Clear();
            Retired.AddRange(images.OfType<SKImage>());
        }
    }
    private static int keptVariant = -1;
    private static readonly Dictionary<int, JsonElement?> Geoms = new();
    /// <summary>Glass choice under Colours: "clear", "smoke" (tinted glass you can see), "black" (black chrome, the standard) or "blacksmoke".</summary>
    private bool BlackChrome => settings.CrystalGlass is "black" or "blacksmoke";
    private bool SmokeGlass => settings.CrystalGlass is "smoke" or "blacksmoke";
    private static readonly SKPaint BlackPaint = new() { IsAntialias = true, FilterQuality = SKFilterQuality.High, ColorFilter = SKColorFilter.CreateColorMatrix(new float[] {
        .15f, .295f, .055f, 0, -.06f,
        .15f, .295f, .055f, 0, -.06f,
        .16f, .31f, .065f, 0, -.05f,
        0, 0, 0, 1, 0 }) };
    private static readonly SKPaint GlintPaint = new() { IsAntialias = true, FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Screen,
        ColorFilter = SKColorFilter.CreateColorMatrix(new float[] { 1.6f, 0, 0, 0, -1.05f, 0, 1.6f, 0, 0, -1.05f, 0, 0, 1.6f, 0, -1.02f, 0, 0, 0, 1, 0 }) };
    private static readonly SKPaint ArtPaint = new() { IsAntialias = true, FilterQuality = SKFilterQuality.High };
    // lifts only the bright parts of the glass: its reflections and edges stay in front of the liquid
    private static readonly SKColorFilter Highlights = SKColorFilter.CreateColorMatrix(new float[]
    {
        1.25f, 0, 0, 0, -48,
        0, 1.25f, 0, 0, -48,
        0, 0, 1.25f, 0, -48,
        0, 0, 0, 1, 0,
    });

    /// <summary>The empty glass of a part (cpu, ram, nvme, network; the core tube is shared by all ten).</summary>
    private SKImage? Part(string part)
    {
        string name = $"crystal/{variant:00}-{part}.webp";
        // the core tube is shared from 01 unless the design brings its own
        if (part.StartsWith("core") && typeof(CrystalGlass).Assembly.GetManifestResourceInfo(name) == null) name = $"crystal/01-{part}.webp";
        lock (Parts)
        {
            // decoded once and kept as pixels (an encoded picture would be decoded again on every frame once Skia's cache
            // is full); only the current design's pictures are kept, so switching designs does not pile up memory
            // (the old pictures are freed one design switch later, never while a view may still be drawing with them)
            if (keptVariant != variant)
            {
                Retire(Parts.Values);
                Parts.Clear();
                keptVariant = variant;
            }
            if (Parts.TryGetValue(name, out var cached)) return cached;
            using var stream = typeof(CrystalGlass).Assembly.GetManifestResourceStream(name);
            SKImage? image = null;
            if (stream != null)
            {
                using var bitmap = SKBitmap.Decode(stream);
                image = bitmap == null ? null : SKImage.FromBitmap(bitmap);
            }
            Parts[name] = image;
            return image;
        }
    }

    /// <summary>How warm a vessel's coolant shows (0 ice blue, .5 amber, 1 ruby), from the readings behind it:
    /// temperature for processors, cores and drives, use for the memory, the share of the link for the network.</summary>
    private float HeatFor(string key)
    {
        if (!settings.TempGradient) return 0;
        static float Ramp(double? v, double cold, double hot) => v is double x ? (float)Math.Clamp((x - cold) / (hot - cold), 0, 1) : 0;
        if (key.StartsWith("cpu") || key.StartsWith("core")) return Ramp((visual.Cpu ?? live.Cpu)?.Temp, 55, 95);
        if (key.StartsWith("gpu")) return Ramp((visual.Gpu ?? live.Gpu)?.Temp, 55, 95);
        if (key.StartsWith("drive") && int.TryParse(key[5..], out int i) && i < live.Drives.Count) return Ramp(live.Drives[i].Temp, 35, 65);
        if (key == "ram") return Ramp((visual.Ram ?? live.Ram)?.Fill, .6, .95);
        if (key is "down" or "up" && (visual.Net ?? live.Net) is { } n && n.LinkBitsPerSecond is double l && l > 0)
            return Ramp((key == "down" ? n.DownBytesPerSecond : n.UpBytesPerSecond) * 8 / l, .3, .9);
        return 0;
    }

    /// <summary>The same part completely filled with coolant (Astra's picture), or null where there is none yet.</summary>
    private SKImage? FullPart(string part) => Part(part == "core" ? "core-full" : part + "-full");

    /// <summary>The filled part in a warmer coolant colour ("amber", "ruby"), where Astra delivered it.</summary>
    private SKImage? Coloured(string part, string colour) => Part($"{part}-{colour}") ?? Tinted(part, colour);

    private static readonly Dictionary<string, SKImage> Tints = new(StringComparer.Ordinal);
    private static readonly List<SKImage> RetiredTints = new();
    private static void RetireTints(IEnumerable<SKImage> images)
    {
        foreach (var old in RetiredTints) old.Dispose();
        RetiredTints.Clear();
        RetiredTints.AddRange(images);
    }

    /// <summary>For the designs that have only the ice-blue filled picture so far (02-10): the same coolant recoloured to
    /// amber or ruby by its brightness, so every design warms up the same way until its own pictures come.</summary>
    private SKImage? Tinted(string part, string colour)
    {
        if (FullPart(part) is not { } ice) return null;
        string key = $"{variant}:{part}:{colour}";
        lock (Tints)
        {
            if (Tints.Count > 0 && !Tints.Keys.First().StartsWith($"{variant}:")) { RetireTints(Tints.Values); Tints.Clear(); }   // only the current design's
            if (Tints.TryGetValue(key, out var done)) return done;
            var (r, g, b, gain) = colour == "ruby" ? (1f, .15f, .11f, 1.9f) : (1f, .6f, .16f, 1.75f);
            float[] Row(float c) => new[] { .15f * c * gain, .55f * c * gain, .3f * c * gain, 0, 0 };
            var matrix = Row(r).Concat(Row(g)).Concat(Row(b)).Concat(new float[] { 0, 0, 0, 1, 0 }).ToArray();
            using var surface = SKSurface.Create(new SKImageInfo(ice.Width, ice.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
            using (var paint = new SKPaint { ColorFilter = SKColorFilter.CreateColorMatrix(matrix) })
                surface.Canvas.DrawImage(ice, 0, 0, paint);
            var made = surface.Snapshot();
            Tints[key] = made;
            return made;
        }
    }

    private static readonly Dictionary<string, SKImage?> Waters = new(StringComparer.Ordinal);

    /// <summary>Design 01's filled coolant, cut to the inside of one of its glasses: the water for the designs whose
    /// own filled pictures have not come yet. The glass of 01 whose inside is closest in shape is used.</summary>
    private static SKImage? BorrowedWater(SKRect inner)
    {
        float aspect = inner.Width / Math.Max(1, inner.Height);
        string best = "cpu"; float score = float.MaxValue;
        foreach (var p in new[] { "cpu", "ram", "nvme", "network", "core" })
        {
            float a = p switch { "cpu" => 1.12f, "ram" => 5.86f, "nvme" => 2.16f, "network" => 20f, _ => .093f };
            float d = MathF.Abs(MathF.Log(aspect / a));
            if (d < score) { score = d; best = p; }
        }
        lock (Waters)
        {
            if (Waters.TryGetValue(best, out var cached)) return cached;
            SKImage? water = null;
            using var stream = typeof(CrystalGlass).Assembly.GetManifestResourceStream($"crystal/01-{best}-full.webp");
            using var gs = typeof(CrystalGlass).Assembly.GetManifestResourceStream("crystal/01-geom.json");
            if (stream != null && gs != null)
            {
                using var data = SKData.Create(stream);
                using var image = SKImage.FromEncodedData(data);
                var i = JsonDocument.Parse(gs).RootElement.GetProperty(best).GetProperty("inner");
                // a little inside the glass, so none of 01's walls come along
                var box = SKRectI.Round(SKRect.Create((i[0].GetSingle() + i[2].GetSingle() * .03f) * image.Width, (i[1].GetSingle() + i[3].GetSingle() * .03f) * image.Height,
                    i[2].GetSingle() * .94f * image.Width, i[3].GetSingle() * .94f * image.Height));
                water = image?.Subset(box)?.ToRasterImage();
            }
            Waters[best] = water;
            return water;
        }
    }

    /// <summary>Where the liquid goes inside a part (fractions of its picture) and the shape of that space.</summary>
    private (SKRect Inner, string Shape, (float From, float To)[] Cuts, float[][] Spans)? PartGeom(string part)
    {
        int set = part == "core" && GeomOf(variant) is { } own && !own.TryGetProperty("core", out _) ? 1 : variant;
        JsonElement? geom;
        lock (Geoms)
        {
            if (!Geoms.TryGetValue(set, out geom))
            {
                using var stream = typeof(CrystalGlass).Assembly.GetManifestResourceStream($"crystal/{set:00}-geom.json");
                geom = stream == null ? null : JsonDocument.Parse(stream).RootElement.Clone();
                Geoms[set] = geom;
            }
        }
        if (geom is not { } g || !g.TryGetProperty(part, out var p) || !p.TryGetProperty("inner", out var i) || i.GetArrayLength() < 4) return null;
        var box = SKRect.Create(i[0].GetSingle(), i[1].GetSingle(), i[2].GetSingle(), i[3].GetSingle());
        // metal bands across the glass (the Capsule's knurled rings): no liquid in front of them
        var cuts = p.TryGetProperty("cut", out var c) && c.ValueKind == JsonValueKind.Array
            ? c.EnumerateArray().Where(x => x.GetArrayLength() == 2).Select(x => (x[0].GetSingle(), x[1].GetSingle())).ToArray()
            : Array.Empty<(float, float)>();
        var spans = p.TryGetProperty("spans", out var sp) && sp.ValueKind == JsonValueKind.Array
            ? sp.EnumerateArray().Where(x => x.GetArrayLength() >= 4 && x.GetArrayLength() % 2 == 0).Select(x => x.EnumerateArray().Select(v => v.GetSingle()).ToArray()).ToArray()
            : Array.Empty<float[]>();
        return (box, p.TryGetProperty("shape", out var sh) ? sh.GetString() ?? "rect" : "rect", cuts, spans);
    }

    private static readonly Dictionary<string, SKPath> SpanPaths = new(StringComparer.Ordinal);

    /// <summary>The row-by-row mask in picture fractions, built once per part.</summary>
    /// <summary>The exact inside of a glass in picture fractions, with its metal bands already cut out: built once,
    /// because cutting the bands out of hundreds of rows on every frame is slow.</summary>
    private SKPath SpanPath(string part, float[][] spans, (float From, float To)[] cuts)
    {
        string key = $"{variant}:{part}";
        lock (SpanPaths)
        {
            if (SpanPaths.TryGetValue(key, out var cached)) return cached;
            var unit = new SKPath();
            foreach (var row in spans)
                for (int i = 2; i + 1 < row.Length; i += 2)
                    if (row[i + 1] > row[i]) unit.AddRect(new SKRect(row[i], row[0], row[i + 1], row[1] + .0005f));
            foreach (var (from, to) in cuts)
            {
                using var band = new SKPath();
                band.AddRect(new SKRect(from, -1, to, 2));
                var rest = unit.Op(band, SKPathOp.Difference);
                if (rest != null) { unit.Dispose(); unit = rest; }
            }
            SpanPaths[key] = unit;
            return unit;
        }
    }

    private static JsonElement? GeomOf(int set)
    {
        lock (Geoms)
        {
            if (!Geoms.TryGetValue(set, out var geom))
            {
                using var stream = typeof(CrystalGlass).Assembly.GetManifestResourceStream($"crystal/{set:00}-geom.json");
                geom = stream == null ? null : JsonDocument.Parse(stream).RootElement.Clone();
                Geoms[set] = geom;
            }
            return geom;
        }
    }

    private JsonElement? PartJson(string part)
    {
        int set = part == "core" && GeomOf(variant) is { } own && !own.TryGetProperty("core", out _) ? 1 : variant;
        return GeomOf(set) is { } g && g.TryGetProperty(part, out var p) ? p : null;
    }

    private static readonly Dictionary<string, SKRect> Bounds = new(StringComparer.Ordinal);   // by design and part, so no picture is held

    /// <summary>The part of a picture that holds the vessel (without its black margins), as fractions; null for all of it.
    /// From the json where given, else measured once from the picture (designs 11 and up).</summary>
    private SKRect? ArtCrop(string part)
    {
        if (PartJson(part) is { } p && p.TryGetProperty("art", out var a) && a.GetArrayLength() == 4)
            return SKRect.Create(a[0].GetSingle(), a[1].GetSingle(), a[2].GetSingle(), a[3].GetSingle());
        if (variant < 11 || Part(part) is not { } img) return null;
        lock (Bounds)
        {
            string at = $"{variant}:{part}";
            if (Bounds.TryGetValue(at, out var known)) return known;
            using var bmp = SKBitmap.FromImage(img);
            int w = bmp.Width, h = bmp.Height, left = w, top = h, right = -1, bottom = -1;
            for (int y = 0; y < h; y += 2)
                for (int x = 0; x < w; x += 2)
                {
                    var c = bmp.GetPixel(x, y);
                    if (c.Red + c.Green + c.Blue < 54) continue;
                    if (x < left) left = x; if (x > right) right = x; if (y < top) top = y; if (y > bottom) bottom = y;
                }
            var box = right < 0 ? SKRect.Create(0, 0, 1, 1)
                : new SKRect(Math.Max(0, left - 4) / (float)w, Math.Max(0, top - 4) / (float)h, Math.Min(w, right + 5) / (float)w, Math.Min(h, bottom + 5) / (float)h);
            Bounds[at] = box;
            return box;
        }
    }

    /// <summary>Width over height of the vessel itself (black margins cut away).</summary>
    private float ShownAspect(string part, float fallback)
    {
        if (Part(part) is not { } img) return fallback;
        return ArtCrop(part) is { } c ? img.Width * c.Width / (img.Height * c.Height) : img.Width / (float)img.Height;
    }

    /// <summary>The exact outline of the inside of the glass as a polygon (fractions of the picture), or null.</summary>
    private SKPoint[]? Polygon(string part) => PartJson(part) is { } p && p.TryGetProperty("polygon", out var a) && a.ValueKind == JsonValueKind.Array
        ? a.EnumerateArray().Where(x => x.GetArrayLength() == 2).Select(x => new SKPoint(x[0].GetSingle(), x[1].GetSingle())).ToArray() : null;

    /// <summary>Where a picture goes in r: the visible vessel (shown) and the whole picture around it (image).</summary>
    private (SKRect Shown, SKRect Image) Place(SKImage art, string part, SKRect r)
    {
        var crop = ArtCrop(part);
        if (crop is not { } c || c.Width <= 0 || c.Height <= 0) { var f = Fit(r, art.Width / (float)art.Height); return (f, f); }
        var shown = Fit(r, art.Width * c.Width / (art.Height * c.Height));
        return (shown, SKRect.Create(shown.Left - c.Left / c.Width * shown.Width, shown.Top - c.Top / c.Height * shown.Height, shown.Width / c.Width, shown.Height / c.Height));
    }

    /// <summary>The inside of a part's glass as drawn in r (where values sit inside the glass), or null.</summary>
    private SKRect? InnerOf(string part, SKRect r)
    {
        if (Part(part) is not { } art || PartGeom(part) is not { } g) return null;
        var fr = Fit(r, art.Width / (float)art.Height);
        return SKRect.Create(fr.Left + g.Inner.Left * fr.Width, fr.Top + g.Inner.Top * fr.Height, g.Inner.Width * fr.Width, g.Inner.Height * fr.Height);
    }

    /// <summary>Width over height of a part's picture.</summary>
    private float Aspect(string part, float fallback) => Part(part) is { } img ? img.Width / (float)img.Height : fallback;

    private static SKRect Fit(SKRect r, float aspect)
    {
        float w = Math.Min(r.Width, r.Height * aspect), h = w / aspect;
        return SKRect.Create(r.MidX - w / 2, r.MidY - h / 2, w, h);
    }

    /// <summary>A photographed part: the empty glass, the live liquid inside its inner contour, then the glass's own
    /// reflections and edges again on top, so the liquid sits behind the glass.</summary>
    private SKRect ArtVessel(SKImage art, SKRect inner01, string shape, (float From, float To)[] cuts, SKRect r, float? level, string key, bool scale, Fill dir, string part, float[][]? spans = null)
    {
        var (shown, fr) = Place(art, part, r);
        using (new SKAutoCanvasRestore(canvas))
        {
            canvas.ClipRect(shown);
            if (BlackChrome)
            {
                // black chrome: metal and glass walls dark grey-blue, then the brightest glints brought back so it reads polished
                canvas.DrawImage(art, fr, BlackPaint);
                canvas.DrawImage(art, fr, GlintPaint);
            }
            else canvas.DrawImage(art, fr, ArtPaint);
        }
        var inner = SKRect.Create(fr.Left + inner01.Left * fr.Width, fr.Top + inner01.Top * fr.Height, inner01.Width * fr.Width, inner01.Height * fr.Height);
        using var path = new SKPath();
        float m = Math.Min(inner.Width, inner.Height);
        switch (shape)
        {
            case "round": path.AddOval(inner); break;
            case "capsule": path.AddRoundRect(inner, m / 2, m / 2); break;
            case "octagon": using (var o = Octagon(inner, m * .2f)) path.AddPath(o); break;
            default: path.AddRoundRect(inner, m * .06f, m * .06f); break;
        }
        if (spans is { Length: > 2 })
        {
            // the exact inside of the glass, row by row: [y0, y1, x0, x1, (x0, x1) …] as fractions of the picture,
            // so shapes with two openings in one row (spheres, coils, a U-tube) fill correctly
            path.Reset();
            var toPicture = SKMatrix.CreateScaleTranslation(fr.Width, fr.Height, fr.Left, fr.Top);
            path.AddPath(SpanPath(part, spans, cuts), ref toPicture);
        }
        if (Polygon(part) is { Length: >= 3 } poly)
        {
            path.Reset();
            path.MoveTo(fr.Left + poly[0].X * fr.Width, fr.Top + poly[0].Y * fr.Height);
            foreach (var q in poly.Skip(1)) path.LineTo(fr.Left + q.X * fr.Width, fr.Top + q.Y * fr.Height);
            path.Close();
        }
        foreach (var (from, to) in spans is { Length: > 2 } ? Array.Empty<(float, float)>() : cuts)
        {
            using var band = new SKPath();
            band.AddRect(new SKRect(fr.Left + from * fr.Width, fr.Top, fr.Left + to * fr.Width, fr.Bottom));
            using var rest = path.Op(band, SKPathOp.Difference);
            if (rest != null) { path.Reset(); path.AddPath(rest); }
        }
        if (SmokeGlass)
        {
            // smoked glass you can see: a grey-bronze body with a soft sheen, darker towards the bottom and the walls
            var b = path.Bounds;
            using var smoke = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new(0, b.Top), new(0, b.Bottom),
                new[] { new SKColor(92, 88, 84, 190), new SKColor(48, 46, 46, 200), new SKColor(26, 25, 26, 210) }, new[] { 0f, .45f, 1f }, SKShaderTileMode.Clamp) };
            canvas.DrawPath(path, smoke);
            using var side = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new(b.Left, 0), new(b.Right, 0),
                new[] { new SKColor(0, 0, 0, 150), SKColors.Transparent, new SKColor(255, 250, 240, 26), SKColors.Transparent, new SKColor(0, 0, 0, 150) }, new[] { 0f, .22f, .4f, .62f, 1f }, SKShaderTileMode.Clamp) };
            canvas.DrawPath(path, side);
        }
        bool flat = variant == 10 && part == "cpu";
        if (flat)
        {
            // the flat glass scale: numbers along the top of the glass, the liquid a slim column below them
            var strip = new SKRect(inner.Left + inner.Height * .35f, inner.Top + inner.Height * .6f, inner.Right - inner.Height * .35f, inner.Bottom - inner.Height * .18f);
            using var stripPath = new SKPath();
            stripPath.AddRoundRect(strip, strip.Height / 2, strip.Height / 2);
            var own = FullPart(part);
            Liquid(stripPath, strip, level, key, Fill.Right, thin: true, full: own ?? BorrowedWater(strip), fullRect: own != null ? fr : strip,
                amber: own != null ? Coloured(part, "amber") : null, ruby: own != null ? Coloured(part, "ruby") : null, heat: HeatFor(key));
            FlatScale(inner, strip);
        }
        else
        {
            var own = FullPart(part);
            Liquid(path, inner, level, key, dir, sparse: part == "core", full: own ?? BorrowedWater(inner), fullRect: own != null ? fr : inner,
                amber: own != null ? Coloured(part, "amber") : null, ruby: own != null ? Coloured(part, "ruby") : null, heat: HeatFor(key));
        }
        using (new SKAutoCanvasRestore(canvas))
        {
            canvas.ClipPath(path, antialias: true);
            if (SmokeGlass)
                using (var front = new SKPaint { IsAntialias = true, Color = new SKColor(40, 34, 28, 70) })
                    canvas.DrawPath(path, front);
            using var lift = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, ColorFilter = Highlights, BlendMode = SKBlendMode.Screen };
            canvas.DrawImage(art, fr, lift);
            // the soft streak of light across the front of the glass, in front of the liquid
            if (part != "core" && inner.Height >= 14)
            {
                float sy = inner.Top + inner.Height * (shape == "round" ? .14f : .1f);
                float sh = Math.Clamp(inner.Height * .05f, 1.1f, 3f);
                using var streak = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, Math.Max(.6f, sh * .5f)) };
                streak.Shader = SKShader.CreateLinearGradient(new(inner.Left, 0), new(inner.Right, 0),
                    new[] { SKColors.Transparent, new SKColor(255, 255, 255, 90), new SKColor(255, 255, 255, 150), new SKColor(255, 255, 255, 90), SKColors.Transparent },
                    new[] { .04f, .16f, .45f, .8f, .96f }, SKShaderTileMode.Clamp);
                float inset = shape == "round" ? inner.Width * .22f : inner.Height * .12f;
                canvas.DrawRoundRect(SKRect.Create(inner.Left + inset, sy - sh / 2, inner.Width - inset * 2, sh), sh / 2, sh / 2, streak);
            }
        }
        // CPU and GPU: frost and condensation when cold, sparks when very busy (inside the glass), steam when hot
        if (part is "cpu" or "gpu" && dir == Fill.Up && level is float lv && !flat)
        {
            bool gpuKey = key.StartsWith("gpu");
            double? temp = (gpuKey ? (visual.Gpu ?? live.Gpu) : (visual.Cpu ?? live.Cpu))?.Temp;
            float surface = inner.Bottom - inner.Height * Math.Clamp(lv, 0, 1);
            int seed = key.Sum(c => c);
            using (new SKAutoCanvasRestore(canvas))
            {
                canvas.ClipPath(path, antialias: true);
                Fx.Liquid(canvas, inner, surface, temp, lv, time, settings, seed, frost: true, steam: false);
            }
            using (new SKAutoCanvasRestore(canvas))
            {
                canvas.ClipRect(shown);
                Fx.Liquid(canvas, inner, surface, temp, 0, time, settings, seed, frost: false, steam: true);
            }
        }
        // spheres, coils, U-tubes (several openings over much of the height): the numbers would cross the glass
        if (spans is { Length: > 2 })
        {
            float all = spans.Sum(row => row[1] - row[0]), split = spans.Where(row => row.Length > 4).Sum(row => row[1] - row[0]);
            if (all > 0 && split / all > .3f) scale = false;
        }
        if (variant == 16 && part == "cpu") scale = false;   // the hourglass waist: the numbers would sit on its narrow middle
        if (scale && !flat && part is not "core" and not "network")
        {
            var sb = shape == "round" ? SKRect.Inflate(inner, -inner.Width * .14f, -inner.Height * .14f) : shape == "octagon" ? SKRect.Inflate(inner, 0, -inner.Height * .1f) : inner;
            float sx = spans is { Length: > 2 } ? inner.Left + inner.Width * (part == "cpu" ? .26f : .12f)
                : cuts.Length > 0 ? fr.Left + cuts[0].To * fr.Width + 5
                : shape == "round" ? inner.Left + inner.Width * .2f : shape == "octagon" ? inner.Left + inner.Width * .06f : shape == "capsule" ? inner.Left + inner.Height * .25f : inner.Left + Math.Min(10, inner.Width * .05f);
            Scale(sb, sx);
        }
        return shown;
    }

    // ---------------------------------------------------------------- the metal

    /// <summary>Brushed aluminium: bright bands and dark reflections across the part.</summary>
    private static SKShader MetalShader(SKRect r, bool vertical) => SKShader.CreateLinearGradient(
        vertical ? new SKPoint(0, r.Top) : new SKPoint(r.Left, 0), vertical ? new SKPoint(0, r.Bottom) : new SKPoint(r.Right, 0),
        new[] { new SKColor(70, 72, 76), new SKColor(196, 199, 204), new SKColor(250, 251, 252), new SKColor(150, 153, 158), new SKColor(54, 56, 60), new SKColor(126, 129, 134), new SKColor(206, 209, 213), new SKColor(84, 86, 90) },
        new[] { 0f, .14f, .27f, .42f, .58f, .74f, .88f, 1f }, SKShaderTileMode.Clamp);

    /// <summary>The flat end blocks of a tank, two screws in each.</summary>
    private void EndBlock(SKRect r)
    {
        using var paint = new SKPaint { IsAntialias = true, Shader = MetalShader(r, vertical: false) };
        float radius = Math.Min(4, r.Width * .3f);
        canvas.DrawRoundRect(r, radius, radius, paint);
        paint.Shader = SKShader.CreateLinearGradient(new(0, r.Top), new(0, r.Bottom),
            new[] { new SKColor(255, 255, 255, 60), SKColors.Transparent, new SKColor(0, 0, 0, 90) }, new[] { 0f, .5f, 1f }, SKShaderTileMode.Clamp);
        canvas.DrawRoundRect(r, radius, radius, paint);
        using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = new SKColor(18, 19, 21) };
        canvas.DrawRoundRect(r, radius, radius, edge);
        using (var slot = new SKPaint { IsAntialias = true, Color = new SKColor(10, 11, 12, 160) })
        {
            canvas.DrawRect(SKRect.Create(r.Left + r.Width * .78f, r.Top + r.Height * .1f, r.Width * .1f, r.Height * .8f), slot);
            canvas.DrawRect(SKRect.Create(r.Left + r.Width * .12f, r.Top + r.Height * .1f, r.Width * .1f, r.Height * .8f), slot);
        }
        if (r.Height >= 30)
            Screws(new[] { new SKPoint(r.MidX, r.Top + r.Height * .2f), new SKPoint(r.MidX, r.Bottom - r.Height * .2f) }, Math.Clamp(r.Width * .2f, 1.4f, 3.4f));
    }

    /// <summary>A knurled aluminium ring: the metal bands plus fine grooves across it.</summary>
    private void KnurlRing(SKRect r, bool vertical)
    {
        using var paint = new SKPaint { IsAntialias = true, Shader = MetalShader(r, vertical: !vertical) };
        float radius = Math.Min(3, Math.Min(r.Width, r.Height) * .2f);
        canvas.DrawRoundRect(r, radius, radius, paint);
        using var groove = new SKPaint { IsAntialias = true, StrokeWidth = .9f, Color = new SKColor(20, 21, 23, 150) };
        using var ridge = new SKPaint { IsAntialias = true, StrokeWidth = .6f, Color = new SKColor(255, 255, 255, 70) };
        // the grooves: across the ring, close together
        float step = 2.6f;
        if (vertical)
            for (float x = r.Left + step; x < r.Right - 1; x += step) { canvas.DrawLine(x, r.Top + 1.5f, x, r.Bottom - 1.5f, groove); canvas.DrawLine(x + 1, r.Top + 1.5f, x + 1, r.Bottom - 1.5f, ridge); }
        else
            for (float y = r.Top + step; y < r.Bottom - 1; y += step) { canvas.DrawLine(r.Left + 1.5f, y, r.Right - 1.5f, y, groove); canvas.DrawLine(r.Left + 1.5f, y + 1, r.Right - 1.5f, y + 1, ridge); }
        // shading over the grooves: the ring is round
        paint.Shader = vertical
            ? SKShader.CreateLinearGradient(new(0, r.Top), new(0, r.Bottom), new[] { new SKColor(255, 255, 255, 50), SKColors.Transparent, new SKColor(0, 0, 0, 110) }, new[] { 0f, .45f, 1f }, SKShaderTileMode.Clamp)
            : SKShader.CreateLinearGradient(new(r.Left, 0), new(r.Right, 0), new[] { new SKColor(0, 0, 0, 90), SKColors.Transparent, new SKColor(255, 255, 255, 40), new SKColor(0, 0, 0, 100) }, new[] { 0f, .35f, .55f, 1f }, SKShaderTileMode.Clamp);
        canvas.DrawRoundRect(r, radius, radius, paint);
        using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = new SKColor(16, 17, 19) };
        canvas.DrawRoundRect(r, radius, radius, edge);
    }

    /// <summary>The small caps of a core tube.</summary>
    private void MetalCap(SKRect r)
    {
        using var paint = new SKPaint { IsAntialias = true, Shader = MetalShader(r, vertical: false) };
        canvas.DrawRoundRect(r, 1.5f, 1.5f, paint);
        using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .6f, Color = new SKColor(16, 17, 19) };
        canvas.DrawRoundRect(r, 1.5f, 1.5f, edge);
    }

    /// <summary>A screwed silver ring around a round window.</summary>
    private void MetalRing(SKRect r, float width, bool round)
    {
        using var ring = new SKPath { FillType = SKPathFillType.EvenOdd };
        ring.AddOval(r);
        ring.AddOval(SKRect.Inflate(r, -width, -width));
        using var paint = new SKPaint { IsAntialias = true };
        paint.Shader = SKShader.CreateSweepGradient(new(r.MidX, r.MidY),
            new[] { new SKColor(230, 232, 236), new SKColor(90, 92, 96), new SKColor(200, 203, 208), new SKColor(250, 251, 252), new SKColor(70, 72, 76), new SKColor(180, 183, 188), new SKColor(230, 232, 236) },
            new[] { 0f, .17f, .33f, .5f, .67f, .83f, 1f });
        canvas.DrawPath(ring, paint);
        paint.Shader = SKShader.CreateLinearGradient(new(0, r.Top), new(0, r.Bottom), new[] { new SKColor(255, 255, 255, 50), SKColors.Transparent, new SKColor(0, 0, 0, 80) }, new[] { 0f, .5f, 1f }, SKShaderTileMode.Clamp);
        canvas.DrawPath(ring, paint);
        using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .9f, Color = new SKColor(16, 17, 19) };
        canvas.DrawOval(r, edge);
        canvas.DrawOval(SKRect.Inflate(r, -width, -width), edge);
        float rr = r.Width / 2 - width / 2;
        var points = Enumerable.Range(0, 8).Select(i => new SKPoint(r.MidX + rr * MathF.Cos(i * MathF.Tau / 8 + MathF.PI / 8), r.MidY + rr * MathF.Sin(i * MathF.Tau / 8 + MathF.PI / 8))).ToArray();
        Screws(points, Math.Clamp(width * .22f, 1.3f, 3.2f));
    }

    /// <summary>The faceted silver frame of 07.</summary>
    private void MetalFrame(SKPath outer, SKPath face, SKRect r)
    {
        using var ring = new SKPath { FillType = SKPathFillType.EvenOdd };
        ring.AddPath(outer);
        ring.AddPath(face);
        using var paint = new SKPaint { IsAntialias = true, Shader = MetalShader(r, vertical: true) };
        canvas.DrawPath(ring, paint);
        paint.Shader = SKShader.CreateLinearGradient(new(r.Left, 0), new(r.Right, 0), new[] { new SKColor(0, 0, 0, 70), new SKColor(255, 255, 255, 40), SKColors.Transparent, new SKColor(0, 0, 0, 80) }, new[] { 0f, .3f, .6f, 1f }, SKShaderTileMode.Clamp);
        canvas.DrawPath(ring, paint);
        using var edge = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .9f, Color = new SKColor(16, 17, 19) };
        canvas.DrawPath(outer, edge);
        canvas.DrawPath(face, edge);
        float c = Math.Min(r.Width, r.Height) * .2f;
        float inset = Math.Clamp(Math.Min(r.Width, r.Height) * .045f, 2.5f, 6);
        Screws(new[] { new SKPoint(r.Left + c * .55f + inset * .3f, r.Top + c * .55f + inset * .3f), new SKPoint(r.Right - c * .55f - inset * .3f, r.Top + c * .55f + inset * .3f),
            new SKPoint(r.Left + c * .55f + inset * .3f, r.Bottom - c * .55f - inset * .3f), new SKPoint(r.Right - c * .55f - inset * .3f, r.Bottom - c * .55f - inset * .3f) },
            Math.Clamp(Math.Min(r.Width, r.Height) * .025f, 1.3f, 3));
    }

    private void Screws(IEnumerable<SKPoint> points, float radius)
    {
        using var head = new SKPaint { IsAntialias = true };
        using var slot = new SKPaint { IsAntialias = true, StrokeWidth = Math.Max(.6f, radius * .32f), Color = new SKColor(30, 31, 34) };
        foreach (var p in points)
        {
            head.Shader = SKShader.CreateRadialGradient(new(p.X - radius * .35f, p.Y - radius * .4f), radius * 1.4f,
                new[] { new SKColor(250, 251, 252), new SKColor(150, 153, 158), new SKColor(60, 62, 66) }, new[] { 0f, .55f, 1f }, SKShaderTileMode.Clamp);
            canvas.DrawCircle(p, radius, head);
            canvas.DrawLine(p.X - radius * .6f, p.Y - radius * .6f, p.X + radius * .6f, p.Y + radius * .6f, slot);
        }
    }

    private static SKPath Octagon(SKRect r, float cut)
    {
        var p = new SKPath();
        p.MoveTo(r.Left + cut, r.Top); p.LineTo(r.Right - cut, r.Top); p.LineTo(r.Right, r.Top + cut); p.LineTo(r.Right, r.Bottom - cut);
        p.LineTo(r.Right - cut, r.Bottom); p.LineTo(r.Left + cut, r.Bottom); p.LineTo(r.Left, r.Bottom - cut); p.LineTo(r.Left, r.Top + cut);
        p.Close();
        return p;
    }
}
