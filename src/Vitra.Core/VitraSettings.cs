using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vitra.Core;

/// <summary>Everything the user can set. Saved as sentinel-settings.json next to the exe (portable) or,
/// when that folder is not writable, in %AppData%\NemeSIS Sentinel.</summary>
public sealed class VitraSettings
{
    public const int MinSidebarWidth = 300, MaxSidebarWidth = 560, MinBarHeight = 160, MaxBarHeight = 300;

    public string Design { get; set; } = Designs.All[0].Id;
    public List<string> Favourites { get; set; } = new() { "glass-cylinders", "vortex-tubes", "glitter-tubes" };
    [JsonConverter(typeof(JsonStringEnumConverter))] public Edge Edge { get; set; } = Edge.Right;
    public int Screen { get; set; }
    public int SidebarWidth { get; set; } = 380;
    public int BarHeight { get; set; } = 220;
    public int BarRows { get; set; } = 1;
    public bool ReserveSpace { get; set; }
    public bool HideInFullscreen { get; set; } = true;
    public bool Topmost { get; set; }
    public int Opacity { get; set; } = 100;
    public bool Animation { get; set; } = true;
    /// <summary>Lower part: "auto" (what the design brings), "glass", "rgb" (RGB hardware), "3d" (real 3D) or "standard" (flat bars).</summary>
    public string LowerPart { get; set; } = "auto";
    public string LowerFor(Design d) => LowerPart is "glass" or "rgb" or "3d" or "standard" ? LowerPart : d.Lower;
    public bool Colourful { get; set; } = true;
    public string ValueColour { get; set; } = "#EEF3F8";
    public string LabelColour { get; set; } = "#9FB0C2";
    public bool History { get; set; }
    [JsonConverter(typeof(JsonStringEnumConverter))] public SensorSource SensorSource { get; set; } = SensorSource.Auto;
    public int IntervalMs { get; set; } = 1000;
    /// <summary>Switches the user has set. A key not in here uses its default; defaults are written once, on the first start.</summary>
    public Dictionary<string, bool> Sensors { get; set; } = new();
    /// <summary>Fans that have been seen turning at least once: they stay listed even at 0 rpm.</summary>
    public List<string> KnownFans { get; set; } = new();
    public bool FirstRunDone { get; set; }

    [JsonIgnore] public bool Horizontal => Edge is Edge.Top or Edge.Bottom;

    public bool IsOn(string key) => Sensors.TryGetValue(key, out bool on) ? on : SensorCatalog.DefaultOn(key);

    /// <summary>Writes the default of every sensor found so far, but only on the very first start. Later
    /// starts and design changes never overwrite what the user chose.</summary>
    public void SeedDefaults(IEnumerable<string> foundKeys)
    {
        if (FirstRunDone) return;
        foreach (string k in foundKeys) Sensors.TryAdd(k, SensorCatalog.DefaultOn(k));
        FirstRunDone = true;
    }

    public void Clamp()
    {
        SidebarWidth = Math.Clamp(SidebarWidth, MinSidebarWidth, MaxSidebarWidth);
        BarHeight = Math.Clamp(BarHeight, MinBarHeight, MaxBarHeight);
        BarRows = Math.Clamp(BarRows, 1, 3);
        Opacity = Math.Clamp(Opacity, 40, 100);
        IntervalMs = Math.Clamp(IntervalMs, 250, 5000);
        Screen = Math.Max(0, Screen);
        if (Designs.All.All(d => d.Id != Design)) Design = Designs.All[0].Id;
        if (LowerPart is not ("auto" or "glass" or "rgb" or "standard")) LowerPart = "auto";
        Favourites = Favourites.Where(f => Designs.All.Any(d => d.Id == f)).Distinct().ToList();
    }

    public void ResetPosition() { var d = new VitraSettings(); Edge = d.Edge; Screen = d.Screen; SidebarWidth = d.SidebarWidth; BarHeight = d.BarHeight; BarRows = d.BarRows; ReserveSpace = d.ReserveSpace; HideInFullscreen = d.HideInFullscreen; Topmost = d.Topmost; Opacity = d.Opacity; }
    public void ResetColours() { var d = new VitraSettings(); Colourful = d.Colourful; ValueColour = d.ValueColour; LabelColour = d.LabelColour; LowerPart = d.LowerPart; }
    public void ResetSensors() { Sensors.Clear(); FirstRunDone = false; }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static VitraSettings Load(string path)
    {
        VitraSettings s;
        try { s = File.Exists(path) ? JsonSerializer.Deserialize<VitraSettings>(File.ReadAllText(path), Json) ?? new() : new(); }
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
