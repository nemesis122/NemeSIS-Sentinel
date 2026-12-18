namespace Vitra.Core;

/// <summary>Colour roles. The renderer maps each to a colour (colourful or NemeSIS gold/blue).</summary>
public enum Tone { Cpu, Gpu, Load, Clock, Power, Hot, Vram, Fan, Ram, Drive, Drive2, Down, Up, Volt, Board, Igpu }

public sealed record Row(string Key, string Label, string Value, string Unit, double Fill, Tone Tone);
public sealed record Hero(string Key, string Label, string Name, double? Temp, double Fill, Tone Tone);
public sealed record FanRow(string Key, string Label, double Rpm, double Fill, double? Percent = null);
public sealed record DriveRow(string Key, string Letters, string Name, double? Temp, string Read, string Write, double Fill, Tone Tone)
{
    public double? UsedPercent { get; init; }
    public double ReadFill { get; init; }
    public double WriteFill { get; init; }
    /// <summary>The transfer itself, for designs whose motion follows it (bytes per second).</summary>
    public double? ReadBytes { get; init; }
    public double? WriteBytes { get; init; }
}
public sealed record NetRow(string Name, string? Down, double DownFill, string? Up, double UpFill, string? Link, string? Today)
{
    public double? DownBytesPerSecond { get; init; }
    public double? UpBytesPerSecond { get; init; }
    public double? LinkBitsPerSecond { get; init; }
}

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
    /// <summary>Cores holds one load per logical processor (thread), not per physical core.</summary>
    public bool CoresAreThreads { get; init; }
    public IReadOnlyList<Row> GpuRows { get; init; } = Array.Empty<Row>();
    public string? Gpu2Name { get; init; }
    public IReadOnlyList<Row> Gpu2Rows { get; init; } = Array.Empty<Row>();
    public string? IgpuName { get; init; }
    public IReadOnlyList<Row> IgpuRows { get; init; } = Array.Empty<Row>();
    /// <summary>The fans for the FANS panel; empty now that every fan sits in its own section (see AllFans).</summary>
    public IReadOnlyList<FanRow> Fans { get; init; } = Array.Empty<FanRow>();
    /// <summary>Every fan, CPU first and the graphics card last (heroes that show fan speeds read these).</summary>
    public IReadOnlyList<FanRow> AllFans { get; init; } = Array.Empty<FanRow>();
    public Row? Ram { get; init; }
    public string RamTotal { get; init; } = "";
    public double? RamAvailableGb { get; init; }
    public IReadOnlyList<DriveRow> Drives { get; init; } = Array.Empty<DriveRow>();
    public NetRow? Net { get; init; }
    public IReadOnlyList<Row> Board { get; init; } = Array.Empty<Row>();
    public IReadOnlyList<SensorSwitch> Found { get; init; } = Array.Empty<SensorSwitch>();
    public bool Limited { get; init; }
    public string Source { get; init; } = "LibreHardwareMonitor + OpenHardwareMonitor";
    public double DesignSweepAmount { get; init; }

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
        "gpu2" => false,
        "net.history" => false,
        _ when key.StartsWith("igpu.") => false,
        _ when key.StartsWith("board.") => false, // board temperatures: off until switched on (the board fans stay)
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
        if (b < 1024) return ("0", "B/s"); // a number like every other value, not a word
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

        // the full-sidebar designs that list every drive (not only C:)
        bool instrumentLab = Designs.Get(set.Design).IsInstrumentLab() || Designs.Get(set.Design).IsCrystal();
        // CPU
        CpuInfo? c = s.Cpu;
        Hero? cpuHero = null; var cpuRows = new List<Row>(); IReadOnlyList<double> cores = Array.Empty<double>();
        if (c != null)
        {
            if (On("cpu.temp", "CPU", "Temperature (CPU)", N(c.Temperature) + " °C", c.Temperature.HasValue))
                cpuHero = new Hero("cpu.temp", "CPU", set.ShowHardwareNames ? c.Name : "", c.Temperature, Pct(c.Temperature, 100), Tone.Cpu);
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
                gpuHero = new Hero("gpu.temp", "GPU", set.ShowHardwareNames ? main.Name : "", main.Temperature, Pct(main.Temperature, 100), Tone.Gpu);
            gpuRows.AddRange(GpuRows("gpu", "GPU", main, On));
            if (instrumentLab)
            {
                double? voltage = GpuCoreVoltage(s.HardwareSensors, main.Id);
                if (On("gpu.voltage", "GPU", "Voltage (core)", N(voltage, "0.000") + " V", voltage.HasValue))
                    gpuRows.Add(new Row("gpu.voltage", "Volt", N(voltage, "0.000"), "V", Pct(voltage, 1.6), Tone.Volt));
            }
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
        var fans = new List<FanRow>(); var boardFans = new List<Row>();
        // the board fan that cools the CPU (the one the CPU reading uses: a header named CPU, else the pump, else the
        // first board fan that turns, as Lumen guesses it) is called "CPU" unless the user named it; remembered, so
        // the name stays when that fan stands still
        if (s.Cpu?.FanRpm is double cpuRpm && cpuRpm > 0 && s.Fans.FirstOrDefault(f => Math.Abs(f.Rpm - cpuRpm) < .01) is { } cf && !set.KnownFans.Contains("cpufan:" + cf.Name))
        {
            set.KnownFans.RemoveAll(x => x.StartsWith("cpufan:")); set.KnownFans.Add("cpufan:" + cf.Name);
        }
        foreach (FanInfo f in s.Fans)
        {
            string key = "fan." + Key(f.Name);
            if (f.Rpm > 0 && !set.KnownFans.Contains("board:" + f.Name)) set.KnownFans.Add("board:" + f.Name);
            string label = set.KnownFans.Contains("cpufan:" + f.Name) && !f.Name.Contains("CPU", StringComparison.OrdinalIgnoreCase) ? "CPU" : Short(f.Name);
            // the CPU fan joins the CPU section (shown); every other board fan belongs to the board section and, like the
            // board temperatures, is off until switched on. Each is simply called "Fan" ("Fan 5" when there are several);
            // a name the user gave wins
            bool isCpu = label == "CPU" || f.Name.Contains("CPU", StringComparison.OrdinalIgnoreCase), pump = f.Name.Contains("Pump", StringComparison.OrdinalIgnoreCase);
            var fr = new FanRow(key, set.FanName(key, label), f.Rpm, Scale(key, f.Rpm, 1800), f.Percent);
            fans.Add(fr);
            if (isCpu) { if (On(key, "CPU", set.FanName(key, pump ? "Pump" : "Fan"), N(f.Rpm) + " rpm")) cpuRows.Add(new Row(key, set.FanName(key, pump ? "Pump" : "Fan"), N(f.Rpm), "rpm", fr.Fill, Tone.Fan)); }
            else if (On("board." + key, "Board", set.FanName(key, s.Fans.Count(x => x != f && !(x.Name.Contains("CPU", StringComparison.OrdinalIgnoreCase) || set.KnownFans.Contains("cpufan:" + x.Name))) == 0 && f.Name.StartsWith("Fan") ? "Fan" : Short(f.Name).Replace("#", "").Replace("  ", " ")), N(f.Rpm) + " rpm") || s.BoardTemps.Any(t => set.IsOn("board." + Key(t.Name))))
                boardFans.Add(new Row(key, set.FanName(key, Short(f.Name).Replace("#", "").Replace("  ", " ")), N(f.Rpm), "rpm", fr.Fill, Tone.Fan));
        }
        foreach (var (g, k, l) in new[] { (main, "fan.gpu", "GPU"), (second, "fan.gpu2", "GPU 2") })
        {
            if (g?.FanRpm is double rpm) // the graphics card fan is always listed, also when it stands still (as Lumen shows it)
            {
                if (rpm > 0 && !set.KnownFans.Contains(k)) set.KnownFans.Add(k);
                if (k == "fan.gpu2" && !set.IsOn("gpu2")) continue;
                if (On(k, k == "fan.gpu" ? "GPU" : "Second GPU", set.FanName(k, "Fan"), N(rpm) + " rpm"))
                {
                    var fr = new FanRow(k, set.FanName(k, l), rpm, Scale(k, rpm, 2000)); fans.Add(fr);
                    (k == "fan.gpu" ? gpuRows : gpu2Rows).Add(new Row(k, set.FanName(k, "Fan"), N(rpm), "rpm", fr.Fill, Tone.Fan));
                }
            }
        }

        // Memory
        Row? ram = null; string ramTotal = ""; double? ramAvailableGb = null;
        if (s.Memory is MemoryInfo m && On("ram", "Memory", "RAM", N(m.UsedGb, "0.0") + " / " + N(m.TotalGb, "0") + " GB"))
        {
            ram = new Row("ram", "RAM", N(m.UsedGb, "0.0"), "GB", Pct(m.Load), Tone.Ram);
            ramTotal = "/ " + N(m.TotalGb, "0") + " GB";
            ramAvailableGb = m.AvailableGb;
        }

        // Drives in system order (C: first).
        var drives = new List<DriveRow>();
        if (Designs.Get(set.Design).IsRealSidebar() && !instrumentLab)
        {
            const string systemDrive = "C:";
            const string driveKey = "drive.c";
            var disk = s.Disks.FirstOrDefault(d => DriveOrdering.HasLetter(d, 'C'));
            var volume = s.Volumes.FirstOrDefault(v => v.Name.TrimEnd('\\', '/').Equals(systemDrive, StringComparison.OrdinalIgnoreCase));
            if (disk != null || volume != null || s.SystemVolumeRates.HasValue)
            {
                // A physical disk with multiple mounted volumes cannot stand in for C: I/O.
                bool useDiskRates = disk != null && !DriveOrdering.HasOtherLetters(disk, 'C');
                double? read = s.SystemVolumeRates?.Read ?? (useDiskRates ? disk?.ReadBytesPerSecond : null);
                double? write = s.SystemVolumeRates?.Write ?? (useDiskRates ? disk?.WriteBytesPerSecond : null);
                double? used = volume?.TotalGb > 0 ? (1 - volume.FreeGb / volume.TotalGb) * 100 : useDiskRates ? disk?.UsedPercent : null;
                string name = disk?.Name ?? systemDrive;
                if (On(driveKey, "Drives", systemDrive, N(disk?.Temperature) + " °C"))
                    drives.Add(new DriveRow(driveKey, systemDrive, name, disk?.Temperature, RateText(read), RateText(write),
                        Pct(used), Tone.Drive)
                    {
                        UsedPercent = used,
                        ReadBytes = read, WriteBytes = write,
                        ReadFill = Scale(driveKey + ".read", read, 250 * 1024 * 1024),
                        WriteFill = Scale(driveKey + ".write", write, 180 * 1024 * 1024)
                    });
            }
        }
        else
        {
            int di = 0;
            foreach (DiskInfo d in DriveOrdering.Order(s.Disks))
            {
                string letters = string.IsNullOrWhiteSpace(d.Letters) ? d.Name : d.Letters.Split(',', ' ').First(x => x.Length > 0);
                string key = "drive." + Key(string.IsNullOrWhiteSpace(d.Letters) ? d.Id : d.Letters);
                if (On(key, "Drives", letters + "  " + d.Name, N(d.Temperature) + " °C"))
                    drives.Add(new DriveRow(key, letters, d.Name, d.Temperature, RateText(d.ReadBytesPerSecond), RateText(d.WriteBytesPerSecond),
                        Pct(d.UsedPercent), di++ % 2 == 0 ? Tone.Drive : Tone.Drive2)
                    {
                        UsedPercent = d.UsedPercent,
                        ReadBytes = d.ReadBytesPerSecond, WriteBytes = d.WriteBytesPerSecond,
                        ReadFill = Scale(key + ".read", d.ReadBytesPerSecond, 250 * 1024 * 1024),
                        WriteFill = Scale(key + ".write", d.WriteBytesPerSecond, 180 * 1024 * 1024)
                    });
            }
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
                net = new NetRow(n.Name, dl, Scale("net.dl", n.DownloadBytesPerSecond, 1_250_000), up, Scale("net.up", n.UploadBytesPerSecond, 250_000), link, today)
                {
                    DownBytesPerSecond = dl is null ? null : n.DownloadBytesPerSecond,
                    UpBytesPerSecond = up is null ? null : n.UploadBytesPerSecond,
                    LinkBitsPerSecond = n.LinkBitsPerSecond
                };
        }

        // Board temperatures (the board, chipset, VRM ... as the board names them): off until switched on.
        var board = new List<Row>();
        foreach (TempReading t in s.BoardTemps)
        {
            string key = "board." + Key(t.Name);
            if (On(key, "Board", t.Name, N(t.Celsius) + " °C"))
                board.Add(new Row(key, Short(t.Name), N(t.Celsius), "°C", Pct(t.Celsius), Tone.Board));
        }
        // a single board fan is simply "Fan" (unless the user named it)
        if (boardFans.Count == 1 && !set.FanNames.ContainsKey(boardFans[0].Key) && boardFans[0].Label.StartsWith("Fan")) boardFans[0] = boardFans[0] with { Label = "Fan" };
        board.AddRange(boardFans);

        return new Readout
        {
            Cpu = cpuHero, Gpu = gpuHero, CpuName = set.ShowHardwareNames ? c?.Name ?? "" : "", GpuName = set.ShowHardwareNames ? main?.Name ?? "" : "",
            CpuRows = cpuRows, Cores = cores, CoresAreThreads = c?.CoreLoadsAreThreads == true && cores.Count > 0, GpuRows = gpuRows,
            Gpu2Name = gpu2Rows.Count > 0 ? (set.ShowHardwareNames ? second!.Name : "") : null, Gpu2Rows = gpu2Rows,
            IgpuName = igpuRows.Count > 0 ? (set.ShowHardwareNames ? igpu!.Name : "") : null, IgpuRows = igpuRows,
            Fans = Array.Empty<FanRow>(), AllFans = fans, Ram = ram, RamTotal = ramTotal, RamAvailableGb = ramAvailableGb, Drives = drives, Net = net, Board = board,
            Found = found, Limited = s.Access == SensorAccess.Limited,
        };
    }

    private static double? GpuCoreVoltage(IEnumerable<SensorNode> nodes, string id)
    {
        foreach (var node in nodes)
        {
            if (node.IsGpu && string.Equals(node.Id, id, StringComparison.OrdinalIgnoreCase))
            {
                var voltage = node.All.FirstOrDefault(sensor =>
                    sensor.Type == "Voltage" && sensor.Value is > 0 &&
                    (sensor.Name.Equals("GPU Core", StringComparison.OrdinalIgnoreCase) ||
                     sensor.Name.Equals("GPU Core Voltage", StringComparison.OrdinalIgnoreCase) ||
                     sensor.Name.Equals("VDDC", StringComparison.OrdinalIgnoreCase)));
                return voltage?.Value;
            }
            if (GpuCoreVoltage(node.Sub, id) is double childVoltage) return childVoltage;
        }
        return null;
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

/// <summary>Smooth transitions: blends the bars, needles and liquid levels of two readouts so that they glide to
/// a new value instead of jumping once a second. Texts (the numbers) are always the newest ones.</summary>
public static class ReadoutBlend
{
    /// <summary>The way a new value arrives: quickly, a little past the target, then it settles (a damped spring).
    /// u = 0 … 1 over the blend time; 0 gives the old value, 1 the new one.</summary>
    public static double Spring(double u) => u <= 0 ? 0 : u >= 1 ? 1 : 1 - Math.Exp(-5 * u) * Math.Cos(7.5 * u) * (1 - u * u * u);
    private static double L(double a, double b, double k) => a + (b - a) * k;
    // fills stay between empty and full when a value springs past its target
    private static double F(double a, double b, double k) => Math.Clamp(a + (b - a) * k, 0, 1);
    private static double? L(double? a, double? b, double k) => a is double x && b is double y ? x + (y - x) * k : b;
    private static IReadOnlyList<Row> Rows(IReadOnlyList<Row> a, IReadOnlyList<Row> b, double k)
    {
        if (a.Count == 0) return b;
        var old = new Dictionary<string, Row>(); foreach (var r in a) old[r.Key] = r;
        var list = new List<Row>(b.Count);
        foreach (var r in b) list.Add(old.TryGetValue(r.Key, out var o) ? r with { Fill = F(o.Fill, r.Fill, k) } : r);
        return list;
    }
    private static Hero? H(Hero? a, Hero? b, double k) => a == null || b == null ? b : b with { Temp = L(a.Temp, b.Temp, k), Fill = F(a.Fill, b.Fill, k) };

    /// <summary>The sweep after a design change: every graphic goes to full scale and back. k = 0 shows the real
    /// values, k = 1 full scale (99 °C, every bar full). The texts stay the real values, only the big temperatures follow.</summary>
    public static Readout Sweep(Readout r, double k)
    {
        if (k <= 0) return r;
        k = Math.Min(1, k);
        IReadOnlyList<Row> R(IReadOnlyList<Row> rows) => rows.Select(x => x with { Fill = L(x.Fill, Math.Max(x.Fill, .99), k) }).ToList();
        Hero? Hh(Hero? h) => h == null ? null : h with { Temp = h.Temp is double t ? Math.Round(L(t, Math.Max(t, 99), k)) : null, Fill = L(h.Fill, Math.Max(h.Fill, .99), k) };
        return new Readout
        {
            Alarm = r.Alarm, NeedsAdmin = r.NeedsAdmin, NeedsDriver = r.NeedsDriver,
            Cpu = Hh(r.Cpu), Gpu = Hh(r.Gpu), CpuName = r.CpuName, GpuName = r.GpuName,
            CpuRows = R(r.CpuRows), Cores = r.Cores.Select(c => L(c, Math.Max(c, 99), k)).ToList(), CoresAreThreads = r.CoresAreThreads, GpuRows = R(r.GpuRows),
            Gpu2Name = r.Gpu2Name, Gpu2Rows = R(r.Gpu2Rows), IgpuName = r.IgpuName, IgpuRows = R(r.IgpuRows),
            Fans = r.Fans.Select(f => f with { Fill = L(f.Fill, Math.Max(f.Fill, .99), k) }).ToList(), AllFans = r.AllFans.Select(f => f with { Fill = L(f.Fill, Math.Max(f.Fill, .99), k) }).ToList(),
            Ram = r.Ram == null ? null : r.Ram with { Fill = L(r.Ram.Fill, Math.Max(r.Ram.Fill, .99), k) }, RamTotal = r.RamTotal, RamAvailableGb = r.RamAvailableGb,
            Drives = r.Drives.Select(d => d with { Fill = L(d.Fill, Math.Max(d.Fill, .99), k) }).ToList(),
            Net = r.Net == null ? null : r.Net with { DownFill = L(r.Net.DownFill, Math.Max(r.Net.DownFill, .99), k), UpFill = L(r.Net.UpFill, Math.Max(r.Net.UpFill, .99), k) },
            Board = R(r.Board), Found = r.Found, Limited = r.Limited, Source = r.Source, DesignSweepAmount = k,
        };
    }

    public static Readout Blend(Readout a, Readout b, double k)
    {
        if (k >= 1 || ReferenceEquals(a, b)) return b;
        var fans = b.Fans.Select(f => a.Fans.FirstOrDefault(x => x.Key == f.Key) is { } o ? f with { Rpm = L(o.Rpm, f.Rpm, k), Fill = F(o.Fill, f.Fill, k) } : f).ToList();
        var drives = b.Drives.Select(d => a.Drives.FirstOrDefault(x => x.Key == d.Key) is { } o ? d with
        {
            Temp = L(o.Temp, d.Temp, k), Fill = F(o.Fill, d.Fill, k),
            ReadFill = F(o.ReadFill, d.ReadFill, k), WriteFill = F(o.WriteFill, d.WriteFill, k)
        } : d).ToList();
        var cores = a.Cores.Count == b.Cores.Count ? b.Cores.Select((c, i) => L(a.Cores[i], c, k)).ToList() : b.Cores;
        var net = a.Net != null && b.Net != null ? b.Net with { DownFill = F(a.Net.DownFill, b.Net.DownFill, k), UpFill = F(a.Net.UpFill, b.Net.UpFill, k) } : b.Net;
        return new Readout
        {
            Alarm = b.Alarm, NeedsAdmin = b.NeedsAdmin, NeedsDriver = b.NeedsDriver,
            Cpu = H(a.Cpu, b.Cpu, k), Gpu = H(a.Gpu, b.Gpu, k), CpuName = b.CpuName, GpuName = b.GpuName,
            CpuRows = Rows(a.CpuRows, b.CpuRows, k), Cores = cores, CoresAreThreads = b.CoresAreThreads, GpuRows = Rows(a.GpuRows, b.GpuRows, k),
            Gpu2Name = b.Gpu2Name, Gpu2Rows = Rows(a.Gpu2Rows, b.Gpu2Rows, k), IgpuName = b.IgpuName, IgpuRows = Rows(a.IgpuRows, b.IgpuRows, k),
            Fans = fans, AllFans = b.AllFans.Select(f => a.AllFans.FirstOrDefault(x => x.Key == f.Key) is { } o ? f with { Rpm = L(o.Rpm, f.Rpm, k), Fill = F(o.Fill, f.Fill, k) } : f).ToList(), Ram = a.Ram != null && b.Ram != null ? b.Ram with { Fill = F(a.Ram.Fill, b.Ram.Fill, k) } : b.Ram, RamTotal = b.RamTotal,
            Drives = drives, Net = net, Board = Rows(a.Board, b.Board, k), Found = b.Found, Limited = b.Limited, Source = b.Source,
            RamAvailableGb = b.RamAvailableGb, DesignSweepAmount = b.DesignSweepAmount,
        };
    }
}
