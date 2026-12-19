using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vitra.Core;

/// <summary>Everything the user can set. Saved as sentinel-settings.json next to the exe (portable) or,
/// when that folder is not writable, in %AppData%\NemeSIS Sentinel.</summary>
public sealed class VitraSettings
{
    public const int MinSidebarWidth = 300, MaxSidebarWidth = 560, MinBarHeight = 160, MaxBarHeight = 300, MinWideWidth = 680, MaxWideWidth = 1000;

    public string Design { get; set; } = Designs.All[0].Id;
    public List<string> Favourites { get; set; } = new() { "glass-cylinders", "vortex-tubes", "glitter-tubes" };
    [JsonConverter(typeof(JsonStringEnumConverter))] public Edge Edge { get; set; } = Edge.Right;
    public int Screen { get; set; }
    public int SidebarWidth { get; set; } = 380;
    /// <summary>1 = classic sidebar, 2 = wide sidebar with CPU on the left and GPU on the right.</summary>
    public int Columns { get; set; } = 1;
    public int WideWidth { get; set; } = 760;
    /// <summary>Width of the sidebar as drawn: the wide width when two columns are on.</summary>
    [JsonIgnore] public int Width => Columns == 2 ? WideWidth : SidebarWidth;
    public int BarHeight { get; set; } = 220;
    public int BarRows { get; set; } = 1;
    /// <summary>Full screen dashboard: Sentinel fills the whole monitor (the hero in the middle, values left and right).</summary>
    public bool Fullscreen { get; set; }
    /// <summary>Full screen layout: "middle" (hero in the middle, values left and right) or "left" (hero left, values right).</summary>
    public string FullscreenLayout { get; set; } = "middle";
    public bool ReserveSpace { get; set; }
    public bool HideInFullscreen { get; set; } = true;
    public bool Topmost { get; set; }
    /// <summary>Asks for administrator rights once; afterwards Sentinel starts as administrator without a prompt
    /// (all CPU and board sensors need it).</summary>
    public bool AlwaysAdmin { get; set; } = true;
    public int Opacity { get; set; } = 100;
    public bool Animation { get; set; } = true;
    /// <summary>Pace of every motion: "fast" (full speed), "normal" (half speed, the default), "slow" (calm) or "slowest".</summary>
    public string AnimationTempo { get; set; } = "slow";
    public double TempoFactor => AnimationTempo switch { "fast" => 1, "slow" => .3, "slowest" => .15, _ => .5 };
    /// <summary>Lower part: "auto" (what the design brings), "glass", "rgb" (RGB hardware), "3d" (real 3D) or "standard" (flat bars).</summary>
    public string LowerPart { get; set; } = "auto";
    public string LowerFor(Design d) => LowerPart is "glass" or "rgb" or "3d" or "standard" ? LowerPart : d.Lower;
    public bool Colourful { get; set; } = true;
    /// <summary>Metal of the shared parts (core tubes, RAM, NVMe, network) in the Instrument Lab designs:
    /// "auto" gives every design its own (chrome, brass, copper, black chrome in turn), or one for all.
    /// The Glassworks Coolant plates take a picked metal too; with "auto" they stay as they were made.</summary>
    public string LabMetal { get; set; } = "auto";
    /// <summary>Glass of the NemeSIS Crystal designs 01-21: "clear", "smoke", "black" (black chrome, the standard) or "blacksmoke".
    /// Classic Tank Dark and Chrome keep the look their names give them.</summary>
    public string CrystalGlass { get; set; } = "black";
    public string ValueColour { get; set; } = "#EEF3F8";
    public string LabelColour { get; set; } = "#9FB0C2";
    public bool History { get; set; }
    /// <summary>Colours turn red, gliding, from these limits on (temperatures in °C, load in %).</summary>
    public bool WarnColours { get; set; } = true;
    public int WarnTemp { get; set; } = 85;
    public int WarnLoad { get; set; } = 95;
    /// <summary>Overheat alarm: CPU or GPU at or above AlarmTemp for AlarmSeconds.</summary>
    public bool Alarm { get; set; } = true;
    public int AlarmTemp { get; set; } = 95;
    public int AlarmSeconds { get; set; } = 10;
    public bool AlarmSound { get; set; } = true;
    /// <summary>Live liquid effects: slosh when a value jumps, steam when hot, frost when cool, sparks at full load;
    /// optional colour by temperature (cold blue → hot red).</summary>
    public bool FxSlosh { get; set; } = true;
    public bool FxSteam { get; set; } = true;
    public bool FxFrost { get; set; } = true;
    public bool FxSparks { get; set; } = true;
    /// <summary>Luxury 3D designs: the parts float and sway in 3D; comets run on orbit rings.</summary>
    public bool Fx3DMotion { get; set; } = true;
    public bool FxOrbits { get; set; } = true;
    /// <summary>Classic designs: the liquid glows softly and lights the floor under the glass.</summary>
    public bool FxGlow { get; set; } = true;
    /// <summary>Each big hero moves its own way: waves, boiling, vortex, flowing coolant, spilling fog, frost.</summary>
    public bool FxHeroMotion { get; set; } = true;
    /// <summary>Idle life: the stillest designs hover gently, with a sheen, a breathing glow and glints.</summary>
    public bool FxIdleLife { get; set; } = true;
    /// <summary>Smart effects: short effects on events (a jump, a load spike, a big temperature change, cold,
    /// overheating, start-up, downloads) and quiet ones that follow the values. Master switch plus one per effect.</summary>
    public bool SmartEffects { get; set; } = true;
    public bool SmartPhysics { get; set; } = true;
    public bool SmartPulse { get; set; } = true;
    /// <summary>The ink effect was removed; kept only so older settings files still load.</summary>
    public bool SmartInk { get; set; }
    /// <summary>Splash: a value jump throws a crown of liquid and droplets up out of the glass.</summary>
    public bool SmartSplash { get; set; } = true;
    public bool SmartFreeze { get; set; } = true;
    public bool SmartBoilOver { get; set; } = true;
    public bool SmartBootFill { get; set; } = true;
    public bool SmartShimmer { get; set; } = true;
    public bool SmartBubbles { get; set; } = true;
    /// <summary>Show the "install PawnIO" button in the sidebar while the driver is missing.</summary>
    public bool PawnIoHint { get; set; } = true;
    public bool TempGradient { get; set; } = true;
    /// <summary>Essentials: the lower part of the sidebar shows only the key values, large.</summary>
    public bool Essentials { get; set; }
    /// <summary>A new design fades in over the old one instead of jumping.</summary>
    public bool SoftDesignChange { get; set; } = true;
    /// <summary>After a design change every graphic sweeps to full scale and back, like a dashboard self-test.</summary>
    public bool DesignSweep { get; set; } = true;
    /// <summary>Phone view: the sidebar as a page for a phone's browser in the own network. Off until switched on.</summary>
    public bool PhoneView { get; set; }
    public int PhonePort { get; set; } = 8765;
    /// <summary>Phone view motion: 0 saving (1 picture a second), 1 normal (12 a second), 2 smooth (30 a second).</summary>
    public int PhoneSmooth { get; set; } = 2;
    /// <summary>Background colour behind the panels: "dark" (Sentinel) or one of the Lumen colours, see <see cref="Backgrounds"/>.</summary>
    public string Background { get; set; } = "black"; // Black (OLED)
    /// <summary>Live background behind the panels: "off" or one of <see cref="LiveBackgrounds"/>.</summary>
    public string LiveBackground { get; set; } = "off";

    /// <summary>Background colours: key, name, surface (top) and card tint (bottom of the gradient).</summary>
    public static readonly (string Key, string Name, string Surface, string Card)[] Backgrounds =
    {
        ("dark", "Dark", "#04060A", "#04060A"),
        ("graphite", "Graphite", "#0B0E14", "#171C25"), ("black", "Black (OLED)", "#000000", "#0E0F12"), ("midnight", "Midnight blue", "#060E26", "#10203F"),
        ("ocean", "Deep sea", "#031A22", "#0B2A35"), ("forest", "Forest", "#06180E", "#10261A"), ("aubergine", "Aubergine", "#170A24", "#251536"),
        ("wine", "Burgundy", "#1C070D", "#2E111A"), ("mocha", "Mocha", "#1A120A", "#2A1F14"), ("slate", "Slate", "#151A21", "#202833"),
        ("retro", "Retro LCD", "#0A0906", "#15110A"), ("neon", "Neon", "#05040A", "#0C0A16"), ("nord", "Nord", "#0C1420", "#172434"),
        ("emerald", "Emerald", "#071B16", "#102B23"), ("copper", "Copper", "#1D130F", "#302019"), ("plum", "Plum", "#1B1223", "#2C1C39"),
    };
    /// <summary>Live backgrounds ("off" first).</summary>
    public static readonly (string Key, string Name)[] LiveBackgrounds =
    {
        ("off", "Off"), ("ocean", "Ocean"), ("aurora", "Aurora"), ("stars", "Stars"), ("rain", "Rain"), ("lava", "Lava"),
        ("particles", "Particles"), ("matrix", "Matrix"), ("clouds", "Clouds"), ("sunset", "Sunset"),
    };
    [JsonConverter(typeof(JsonStringEnumConverter))] public SensorSource SensorSource { get; set; } = SensorSource.Auto;
    public int IntervalMs { get; set; } = 2000;
    /// <summary>Switches the user has set. A key not in here uses its default; defaults are written once, on the first start.</summary>
    public Dictionary<string, bool> Sensors { get; set; } = new();
    /// <summary>Own names for fans, by sensor key (e.g. "fan.fan-2" → "CPU cooler"). Empty or missing: the sensor's name.</summary>
    public Dictionary<string, string> FanNames { get; set; } = new();
    /// <summary>List every fan header of the board and the graphics card fan, also those standing still (0 rpm).</summary>
    public bool ShowStoppedFans { get; set; }
    /// <summary>Show the CPU and graphics card names (under the big graphic, in the headings).</summary>
    public bool ShowHardwareNames { get; set; } = true;
    /// <summary>Real 3D, Luxury 3D and Mechanics: labels and values in their own strips above and below the model, never over it.</summary>
    public bool TextStrips { get; set; } = true;
    public string FanName(string key, string fallback) => FanNames.TryGetValue(key, out var n) && !string.IsNullOrWhiteSpace(n) ? n.Trim() : fallback;
    /// <summary>Fans that have been seen turning at least once: they stay listed even at 0 rpm.</summary>
    public List<string> KnownFans { get; set; } = new();
    public bool FirstRunDone { get; set; }

    [JsonIgnore] public bool Horizontal => !Fullscreen && Edge is Edge.Top or Edge.Bottom;

    public bool IsOn(string key) => Sensors.TryGetValue(key, out bool on) ? on : SensorCatalog.DefaultOn(key);

    /// <summary>Writes the default of every sensor found so far, but only on the very first start. Later
    /// starts and design changes never overwrite what the user chose.</summary>
    public void SeedDefaults(IEnumerable<string> foundKeys)
    {
        if (FirstRunDone) return;
        foreach (string k in foundKeys) Sensors.TryAdd(k, SensorCatalog.DefaultOn(k));
        FirstRunDone = true;
    }

    /// <summary>One-time updates of older settings files (1: CPU voltage shown by default; 2: Black (OLED) background).</summary>
    public int Migrated { get; set; }

    public void Clamp()
    {
        if (Migrated < 1)
        {
            foreach (string k in Sensors.Where(kv => !kv.Value && (kv.Key == "cpu.voltage" || kv.Key.StartsWith("board."))).Select(kv => kv.Key).ToList()) Sensors.Remove(k);
            Migrated = 1;
        }
        if (Migrated < 2)
        {
            if (Background == "dark") Background = "black"; // the old default becomes the new one: Black (OLED)
            Migrated = 2;
        }
        SidebarWidth = Math.Clamp(SidebarWidth, MinSidebarWidth, MaxSidebarWidth);
        Columns = Math.Clamp(Columns, 1, 2);
        WideWidth = Math.Clamp(WideWidth, MinWideWidth, MaxWideWidth);
        WarnTemp = Math.Clamp(WarnTemp, 50, 110);
        WarnLoad = Math.Clamp(WarnLoad, 50, 100);
        AlarmTemp = Math.Clamp(AlarmTemp, 60, 115);
        AlarmSeconds = Math.Clamp(AlarmSeconds, 1, 300);
        BarHeight = Math.Clamp(BarHeight, MinBarHeight, MaxBarHeight);
        BarRows = Math.Clamp(BarRows, 1, 3);
        Opacity = Math.Clamp(Opacity, 0, 100);
        if (!Backgrounds.Any(b => b.Key == Background)) Background = "black";
        if (!LiveBackgrounds.Any(b => b.Key == LiveBackground)) LiveBackground = "off";
        IntervalMs = Math.Clamp(IntervalMs, 250, 5000);
        if (AnimationTempo is not ("fast" or "normal" or "slow" or "slowest")) AnimationTempo = "normal"; // also the "calm" of test build 4: that was half speed
        Screen = Math.Max(0, Screen);
        if (Designs.All.All(d => d.Id != Design)) Design = Designs.All[0].Id;
        if (LowerPart is not ("auto" or "glass" or "rgb" or "3d" or "standard")) LowerPart = "auto";
        Favourites = Favourites.Where(f => Designs.All.Any(d => d.Id == f)).Distinct().ToList();
    }

    public void ResetPosition() { var d = new VitraSettings(); Edge = d.Edge; Screen = d.Screen; SidebarWidth = d.SidebarWidth; Columns = d.Columns; WideWidth = d.WideWidth; BarHeight = d.BarHeight; BarRows = d.BarRows; ReserveSpace = d.ReserveSpace; Fullscreen = d.Fullscreen; FullscreenLayout = d.FullscreenLayout; HideInFullscreen = d.HideInFullscreen; Topmost = d.Topmost; Opacity = d.Opacity; AlwaysAdmin = d.AlwaysAdmin; Essentials = d.Essentials; PhoneView = d.PhoneView; PhonePort = d.PhonePort; PhoneSmooth = d.PhoneSmooth; }
    public void ResetColours() { var d = new VitraSettings(); Colourful = d.Colourful; LabMetal = d.LabMetal; CrystalGlass = d.CrystalGlass; ValueColour = d.ValueColour; LabelColour = d.LabelColour; LowerPart = d.LowerPart; TempGradient = d.TempGradient; Background = d.Background; LiveBackground = d.LiveBackground; WarnColours = d.WarnColours; WarnTemp = d.WarnTemp; WarnLoad = d.WarnLoad; }
    public void ResetSensors() { Sensors.Clear(); FirstRunDone = false; }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static VitraSettings Load(string path)
    {
        VitraSettings s;
        try
        {
            string source = path;
            if (!File.Exists(source) && Path.GetFileName(path) == "sentinel-settings.json")
                source = Path.Combine(Path.GetDirectoryName(path) ?? "", "sentinel-stacked-dies-settings.json");
            s = File.Exists(source) ? JsonSerializer.Deserialize<VitraSettings>(File.ReadAllText(source), Json) ?? new() : new();
        }
        catch { s = new(); }
        s.Clamp();
        return s;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
        File.Move(tmp, path, true);
    }

    public VitraSettings Copy() => JsonSerializer.Deserialize<VitraSettings>(JsonSerializer.Serialize(this, Json), Json)!;

    public static string DefaultPath(string exeFolder)
    {
        string portable = Path.Combine(exeFolder, "sentinel-settings.json");
        try
        {
            string probe = Path.Combine(exeFolder, ".vitra-write-test");
            File.WriteAllText(probe, ""); File.Delete(probe);
            return portable;
        }
        catch { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NemeSIS Sentinel", "sentinel-settings.json"); }
    }
}
