namespace Vitra.Core;

/// <summary>Colour roles. The renderer maps each to a colour (colourful or NemeSIS gold/blue).</summary>
public enum Tone { Cpu, Gpu, Load, Clock, Power, Hot, Vram, Fan, Ram, Drive, Drive2, Down, Up, Volt, Board, Igpu }

public sealed record Row(string Key, string Label, string Value, string Unit, double Fill, Tone Tone);
public sealed record Hero(string Key, string Label, string Name, double? Temp, double Fill, Tone Tone);
public sealed record FanRow(string Key, string Label, double Rpm, double Fill);
public sealed record DriveRow(string Key, string Letters, string Name, double? Temp, string Read, string Write, double Fill, Tone Tone);
public sealed record NetRow(string Name, string? Down, double DownFill, string? Up, double UpFill, string? Link, string? Today);

/// <summary>A switch in the sensor settings: the section it belongs to and its live value.</summary>
public sealed record SensorSwitch(string Key, string Section, string Label, string Live);

/// <summary>Everything one design shows, already filtered by the user's switches and formatted.
/// Values are formatted here once, so every design shows exactly the same text for a value.</summary>
public sealed class Readout
{
    /// <summary>Set while the overheat alarm is on, e.g. "CPU 97 °C".</summary>
    public string? Alarm { get; set; }
    /// <summary>Set when Sentinel runs without administrator rights: the sidebar shows a button to restart as administrator.</summary>
    public bool NeedsAdmin { get; set; }
    /// <summary>The PawnIO driver is missing (CPU, board, fan and voltage sensors need it): the sidebar offers to install it.</summary>
    public bool NeedsDriver { get; set; }
    public Hero? Cpu { get; init; }
    public Hero? Gpu { get; init; }
    public string CpuName { get; init; } = "";
    public string GpuName { get; init; } = "";
    public IReadOnlyList<Row> CpuRows { get; init; } = Array.Empty<Row>();
    public IReadOnlyList<double> Cores { get; init; } = Array.Empty<double>();
    public IReadOnlyList<Row> GpuRows { get; init; } = Array.Empty<Row>();
    public string? Gpu2Name { get; init; }
    public IReadOnlyList<Row> Gpu2Rows { get; init; } = Array.Empty<Row>();
    public string? IgpuName { get; init; }
    public IReadOnlyList<Row> IgpuRows { get; init; } = Array.Empty<Row>();
    public IReadOnlyList<FanRow> Fans { get; init; } = Array.Empty<FanRow>();
    public Row? Ram { get; init; }
    public string RamTotal { get; init; } = "";
    public IReadOnlyList<DriveRow> Drives { get; init; } = Array.Empty<DriveRow>();
    public NetRow? Net { get; init; }
    public IReadOnlyList<Row> Board { get; init; } = Array.Empty<Row>();
    public IReadOnlyList<SensorSwitch> Found { get; init; } = Array.Empty<SensorSwitch>();
    public bool Limited { get; init; }
    public string Source { get; init; } = "LibreHardwareMonitor + OpenHardwareMonitor";

    public bool HasCpuPanel => CpuRows.Count > 0 || Cores.Count > 0;
    public bool HasGpuPanel => GpuRows.Count > 0;
    public bool HasFanPanel => Fans.Count > 0 || IgpuRows.Count > 0;
}

/// <summary>The fixed list of sensor switches. Keys never change, so a choice made once stays valid.</summary>
public static class SensorCatalog
{
    public static readonly string[] Sections = { "CPU", "GPU", "iGPU", "Second GPU", "Fans", "Memory", "Drives", "Network", "Board" };

    public static bool DefaultOn(string key) => key switch
    {
        "cpu.voltage" => false,
        "gpu2" => false,
        "net.history" => false,
        _ when key.StartsWith("igpu.") => false,
        _ when key.StartsWith("board.") => false,
        _ => true,
    };
}

/// <summary>Turns snapshots into readouts. Keeps the highest value seen for each sensor so that clock,
/// power, fan and network fills have a sensible scale on any hardware.</summary>
public sealed class ReadoutBuilder
{
    private readonly Dictionary<string, double> peak = new();
    private double todayDown, todayUp;
    private DateTime day = DateTime.Today, last = DateTime.MinValue;

    private double Scale(string key, double? value, double floor)
    {
        if (value is not double v || !double.IsFinite(v)) return 0;
        double p = Math.Max(floor, Math.Max(peak.GetValueOrDefault(key), v));
        peak[key] = p;
        return Math.Clamp(v / p, 0, 1);
    }

    private static double Pct(double? v, double max = 100) => v is double d && double.IsFinite(d) ? Math.Clamp(d / max, 0, 1) : 0;
    private static string N(double? v, string f = "0") => v is double d && double.IsFinite(d) ? d.ToString(f, System.Globalization.CultureInfo.InvariantCulture) : "—";

    public static string ClockText(double? mhz, out string unit)
    {
        if (mhz is double m && m >= 1000) { unit = "GHz"; return N(m / 1000, "0.00"); }
        unit = "MHz"; return N(mhz);
    }

    public static (string Value, string Unit) Rate(double? bps)
    {
        if (bps is not double b || !double.IsFinite(b)) return ("—", "");
        if (b < 1024) return ("idle", "");
        if (b < 1024 * 1024) return (N(b / 1024, b < 10 * 1024 ? "0.0" : "0"), "KB/s");
        if (b < 1024d * 1024 * 1024) return (N(b / 1024 / 1024, b < 100d * 1024 * 1024 ? "0.0" : "0"), "MB/s");
        return (N(b / 1024 / 1024 / 1024, "0.00"), "GB/s");
    }

    public static string RateText(double? bps) { var (v, u) = Rate(bps); return u.Length == 0 ? v : v + " " + u; }

    public Readout Build(Snapshot s, VitraSettings set)
    {
        var found = new List<SensorSwitch>();
        bool On(string key, string section, string label, string live, bool present = true)
        {
            if (!present) return false;
            found.Add(new SensorSwitch(key, section, label, live));
            return set.IsOn(key);
        }

        // Network totals for "today".
        DateTime now = s.Time;
        if (now.Date != day) { day = now.Date; todayDown = todayUp = 0; }
        if (last != DateTime.MinValue && s.Network != null)
        {
            double dt = Math.Clamp((now - last).TotalSeconds, 0, 10);
            todayDown += (s.Network.DownloadBytesPerSecond ?? 0) * dt;
            todayUp += (s.Network.UploadBytesPerSecond ?? 0) * dt;
        }
        last = now;

        // CPU
        CpuInfo? c = s.Cpu;
        Hero? cpuHero = null; var cpuRows = new List<Row>(); IReadOnlyList<double> cores = Array.Empty<double>();
        if (c != null)
        {
            if (On("cpu.temp", "CPU", "Temperature (CPU)", N(c.Temperature) + " °C", c.Temperature.HasValue))
                cpuHero = new Hero("cpu.temp", "CPU", c.Name, c.Temperature, Pct(c.Temperature, 100), Tone.Cpu);
            if (On("cpu.load", "CPU", "Load", N(c.Load) + " %", c.Load.HasValue))
                cpuRows.Add(new Row("cpu.load", "Load", N(c.Load), "%", Pct(c.Load), Tone.Load));
            if (On("cpu.clock", "CPU", "Clock (avg. cores)", ClockText(c.ClockMhz, out var cu) + " " + cu, c.ClockMhz.HasValue))
                cpuRows.Add(new Row("cpu.clock", "Clock", ClockText(c.ClockMhz, out var cu2), cu2, Scale("cpu.clock", c.ClockMhz, 4000), Tone.Clock));
            if (On("cpu.power", "CPU", "Power (package)", N(c.PowerW) + " W", c.PowerW.HasValue))
                cpuRows.Add(new Row("cpu.power", "Power", N(c.PowerW), "W", Scale("cpu.power", c.PowerW, 120), Tone.Power));
            if (On("cpu.voltage", "CPU", "Voltage (core)", N(c.Voltage, "0.000") + " V", c.Voltage.HasValue))
                cpuRows.Add(new Row("cpu.voltage", "Voltage", N(c.Voltage, "0.000"), "V", Pct(c.Voltage, 1.6), Tone.Volt));
            if (On("cpu.cores", "CPU", $"Cores ({c.CoreLoads.Count})", c.CoreLoads.Count + " ×", c.CoreLoads.Count > 0))
                cores = c.CoreLoads.Select(v => Math.Clamp(v, 0, 100)).ToArray();
        }

        // GPUs: the main GPU is the first discrete one; a second discrete GPU is off by default; the iGPU is shown.
        var discrete = s.Gpus.Where(g => !g.Integrated).ToList();
        GpuInfo? main = discrete.FirstOrDefault() ?? s.Gpus.FirstOrDefault();
        GpuInfo? second = discrete.Skip(1).FirstOrDefault();
        GpuInfo? igpu = s.Gpus.FirstOrDefault(g => g.Integrated && !ReferenceEquals(g, main));
        Hero? gpuHero = null; var gpuRows = new List<Row>();
        if (main != null)
        {
            if (On("gpu.temp", "GPU", "Temperature", N(main.Temperature) + " °C", main.Temperature.HasValue))
                gpuHero = new Hero("gpu.temp", "GPU", main.Name, main.Temperature, Pct(main.Temperature, 100), Tone.Gpu);
            gpuRows.AddRange(GpuRows("gpu", "GPU", main, On));
        }
        var gpu2Rows = new List<Row>();
        if (second != null && On("gpu2", "Second GPU", second.Name, N(second.Temperature) + " °C"))
        {
            if (second.Temperature.HasValue) gpu2Rows.Add(new Row("gpu2.temp", "Temp", N(second.Temperature), "°C", Pct(second.Temperature), Tone.Hot));
            gpu2Rows.AddRange(GpuRows("gpu2", null, second, (_, _, _, _, p) => p));
        }
        var igpuRows = new List<Row>();
        if (igpu != null)
        {
            if (On("igpu.temp", "iGPU", "Temperature", N(igpu.Temperature) + " °C", igpu.Temperature.HasValue))
                igpuRows.Add(new Row("igpu.temp", "Temp", N(igpu.Temperature), "°C", Pct(igpu.Temperature), Tone.Igpu));
            if (On("igpu.load", "iGPU", "Load", N(igpu.Load) + " %", igpu.Load.HasValue))
                igpuRows.Add(new Row("igpu.load", "Load", N(igpu.Load), "%", Pct(igpu.Load), Tone.Load));
            if (On("igpu.power", "iGPU", "Power", N(igpu.PowerW) + " W", igpu.PowerW.HasValue))
                igpuRows.Add(new Row("igpu.power", "Power", N(igpu.PowerW, "0.0"), "W", Scale("igpu.power", igpu.PowerW, 30), Tone.Power));
        }

        // Fans: every fan that exists (seen turning at least once) is listed, also at 0 rpm.
        var fans = new List<FanRow>();
        foreach (FanInfo f in s.Fans)
        {
            string key = "fan." + Key(f.Name);
            if (On(key, "Fans", f.Name, N(f.Rpm) + " rpm"))
                fans.Add(new FanRow(key, Short(f.Name), f.Rpm, Scale(key, f.Rpm, 1800)));
        }
        foreach (var (g, k, l) in new[] { (main, "fan.gpu", "GPU"), (second, "fan.gpu2", "GPU 2") })
        {
            if (g?.FanRpm is double rpm && (rpm > 0 || set.KnownFans.Contains(k)))
            {
                if (rpm > 0 && !set.KnownFans.Contains(k)) set.KnownFans.Add(k);
                if (k == "fan.gpu2" && !set.IsOn("gpu2")) continue;
                if (On(k, "Fans", l + " fan", N(rpm) + " rpm")) fans.Add(new FanRow(k, l, rpm, Scale(k, rpm, 2000)));
            }
        }

        // Memory
        Row? ram = null; string ramTotal = "";
        if (s.Memory is MemoryInfo m && On("ram", "Memory", "RAM", N(m.UsedGb, "0.0") + " / " + N(m.TotalGb, "0") + " GB"))
        {
            ram = new Row("ram", "RAM", N(m.UsedGb, "0.0"), "GB", Pct(m.Load), Tone.Ram);
            ramTotal = "/ " + N(m.TotalGb, "0") + " GB";
        }

        // Drives in system order (C: first).
        var drives = new List<DriveRow>();
        int di = 0;
        foreach (DiskInfo d in DriveOrdering.Order(s.Disks))
        {
            string letters = string.IsNullOrWhiteSpace(d.Letters) ? d.Name : d.Letters.Split(',', ' ').First(x => x.Length > 0);
            string key = "drive." + Key(string.IsNullOrWhiteSpace(d.Letters) ? d.Id : d.Letters);
            if (On(key, "Drives", letters + "  " + d.Name, N(d.Temperature) + " °C"))
                drives.Add(new DriveRow(key, letters, d.Name, d.Temperature, RateText(d.ReadBytesPerSecond), RateText(d.WriteBytesPerSecond),
                    Pct(d.UsedPercent), di++ % 2 == 0 ? Tone.Drive : Tone.Drive2));
        }

        // Network: DL and UP each have their own bar.
        NetRow? net = null;
        if (s.Network is NetworkInfo n)
        {
            string? dl = On("net.dl", "Network", "Download", RateText(n.DownloadBytesPerSecond)) ? RateText(n.DownloadBytesPerSecond) : null;
            string? up = On("net.up", "Network", "Upload", RateText(n.UploadBytesPerSecond)) ? RateText(n.UploadBytesPerSecond) : null;
            string? link = n.LinkBitsPerSecond is double lb && On("net.link", "Network", "Link speed", LinkText(lb)) ? LinkText(lb) : null;
            string? today = On("net.today", "Network", "Data today", Bytes(todayDown + todayUp)) ? $"Today ↓ {Bytes(todayDown)}  ↑ {Bytes(todayUp)}" : null;
            if (dl != null || up != null || link != null || today != null)
                net = new NetRow(n.Name, dl, Scale("net.dl", n.DownloadBytesPerSecond, 1_250_000), up, Scale("net.up", n.UploadBytesPerSecond, 250_000), link, today);
        }

        // Board temperatures: off unless switched on.
        var board = new List<Row>();
        foreach (TempReading t in s.BoardTemps)
        {
            string key = "board." + Key(t.Name);
            if (On(key, "Board", t.Name, N(t.Celsius) + " °C"))
                board.Add(new Row(key, Short(t.Name), N(t.Celsius), "°C", Pct(t.Celsius), Tone.Board));
        }

        return new Readout
        {
            Cpu = cpuHero, Gpu = gpuHero, CpuName = c?.Name ?? "", GpuName = main?.Name ?? "",
            CpuRows = cpuRows, Cores = cores, GpuRows = gpuRows,
            Gpu2Name = gpu2Rows.Count > 0 ? second!.Name : null, Gpu2Rows = gpu2Rows,
            IgpuName = igpuRows.Count > 0 ? igpu!.Name : null, IgpuRows = igpuRows,
            Fans = fans, Ram = ram, RamTotal = ramTotal, Drives = drives, Net = net, Board = board,
            Found = found, Limited = s.Access == SensorAccess.Limited,
        };
    }

    private IEnumerable<Row> GpuRows(string p, string? section, GpuInfo g, Func<string, string, string, string, bool, bool> on)
    {
        bool S(string k, string label, string live, bool present) => section == null ? present : on(p + "." + k, section, label, live, present);
        if (S("hotspot", "Hotspot", N(g.HotSpot) + " °C", g.HotSpot.HasValue)) yield return new Row(p + ".hotspot", "Hotspot", N(g.HotSpot), "°C", Pct(g.HotSpot, 110), Tone.Hot);
        if (S("memjunction", "Memory junction", N(g.MemoryJunction) + " °C", g.MemoryJunction.HasValue)) yield return new Row(p + ".memjunction", "Mem junction", N(g.MemoryJunction), "°C", Pct(g.MemoryJunction, 110), Tone.Hot);
        if (S("load", "Load", N(g.Load) + " %", g.Load.HasValue)) yield return new Row(p + ".load", "Load", N(g.Load), "%", Pct(g.Load), Tone.Load);
        if (S("clock", "Clock", N(g.ClockMhz) + " MHz", g.ClockMhz.HasValue)) yield return new Row(p + ".clock", "Clock", N(g.ClockMhz), "MHz", Scale(p + ".clock", g.ClockMhz, 1500), Tone.Clock);
        if (S("power", "Power", N(g.PowerW) + " W", g.PowerW.HasValue)) yield return new Row(p + ".power", "Power", N(g.PowerW), "W", Scale(p + ".power", g.PowerW, 150), Tone.Power);
        if (S("vram", "VRAM", N(g.MemoryUsedMb / 1024, "0.0") + " GB", g.MemoryUsedMb.HasValue))
            yield return new Row(p + ".vram", "VRAM", N(g.MemoryUsedMb / 1024, "0.0"), "GB", g.MemoryTotalMb is > 0 ? Pct(g.MemoryUsedMb, g.MemoryTotalMb.Value) : 0, Tone.Vram);
    }

    public static string Key(string s) => new string(s.ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '-').ToArray()).Trim('-');
    private static string Short(string name) => name.Length <= 9 ? name : name.Replace("Fan ", "").Replace("System", "Sys").Replace("Temperature", "Temp")[..Math.Min(9, name.Length)].Trim();
    private static string LinkText(double bps) => bps >= 1e9 ? N(bps / 1e9, bps % 1e9 == 0 ? "0" : "0.0") + " Gbit/s" : N(bps / 1e6) + " Mbit/s";
    private static string Bytes(double b) => b < 1024d * 1024 * 1024 ? N(b / 1024 / 1024, "0") + " MB" : N(b / 1024 / 1024 / 1024, "0.0") + " GB";
}
