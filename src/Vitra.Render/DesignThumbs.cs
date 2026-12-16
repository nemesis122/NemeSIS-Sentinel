using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>
/// The small previews on the Designs page. They are drawn once at build time for the standard settings
/// (tools/Vitra.Thumbs) and shipped with the app, so opening the settings no longer loads all 412 designs.
/// With other settings the preview is drawn live, exactly as before.
/// </summary>
public static class DesignThumbs
{
    public const int Width = 344;

    /// <summary>
    /// Settings that do not change any preview. The thumbnail tool checks this for every design
    /// (each setting on its own and all together); everything not listed here counts.
    /// </summary>
    public static readonly string[] Ignored =
    {
        nameof(VitraSettings.Design), nameof(VitraSettings.Edge), nameof(VitraSettings.Animation),
        nameof(VitraSettings.Favourites), nameof(VitraSettings.Screen), nameof(VitraSettings.SidebarWidth),
        nameof(VitraSettings.WideWidth), nameof(VitraSettings.BarHeight), nameof(VitraSettings.BarRows),
        nameof(VitraSettings.ReserveSpace), nameof(VitraSettings.HideInFullscreen), nameof(VitraSettings.Topmost),
        nameof(VitraSettings.AlwaysAdmin), nameof(VitraSettings.Alarm),
        nameof(VitraSettings.AlarmSeconds), nameof(VitraSettings.AlarmSound), nameof(VitraSettings.PhoneView),
        nameof(VitraSettings.PhonePort), nameof(VitraSettings.PhoneSmooth), nameof(VitraSettings.IntervalMs),
        nameof(VitraSettings.KnownFans), nameof(VitraSettings.FirstRunDone), nameof(VitraSettings.Migrated),
        nameof(VitraSettings.SoftDesignChange), nameof(VitraSettings.DesignSweep),
        // previews stand still: speed and moving effects do not show in them
        nameof(VitraSettings.AnimationTempo), nameof(VitraSettings.History), nameof(VitraSettings.Columns),
        nameof(VitraSettings.FxSlosh), nameof(VitraSettings.FxSteam), nameof(VitraSettings.FxFrost),
        nameof(VitraSettings.FxOrbits), nameof(VitraSettings.FxHeroMotion), nameof(VitraSettings.FxIdleLife), nameof(VitraSettings.SmartEffects),
        nameof(VitraSettings.SmartPhysics), nameof(VitraSettings.SmartPulse), nameof(VitraSettings.SmartInk),
        nameof(VitraSettings.SmartSplash), nameof(VitraSettings.SmartFreeze), nameof(VitraSettings.SmartBoilOver),
        nameof(VitraSettings.SmartShimmer), nameof(VitraSettings.SmartBubbles), nameof(VitraSettings.SmartBootFill),
        nameof(VitraSettings.PawnIoHint), nameof(VitraSettings.ShowStoppedFans), nameof(VitraSettings.WarnColours),
    };

    public static bool Tall(Design design) => design.IsRealSidebar();

    /// <summary>The settings a preview is drawn with: the person's own, shown on the right, standing still.</summary>
    public static VitraSettings Prepare(Design design, VitraSettings settings)
    {
        var set = settings.Copy();
        set.Design = design.Id; set.Edge = Edge.Right; set.Animation = false;
        // Glassworks designs change the full sidebar. Other cards show the header and hero.
        if (Tall(design)) { set.Fullscreen = false; set.Columns = 1; }
        return set;
    }

    /// <summary>Draws one preview, the same way the settings window always has.</summary>
    public static SKImage Render(Design design, VitraSettings settings, SKImage? logo)
    {
        var set = Prepare(design, settings);
        Readout r = new ReadoutBuilder().Build(Profiles.Get("amd-nvidia"), set);
        bool tall = Tall(design);
        using var surface = SKSurface.Create(new SKImageInfo(Width, tall ? 688 : 312));
        surface.Canvas.Scale(Width / 380f);
        lock (Scene.Gate) new Scene(surface.Canvas, r, set, 1.3f, logo).Draw(380, tall ? 760 : 1080, "21:47");
        return surface.Snapshot();
    }

    /// <summary>A short code for every setting that can change a preview; the shipped previews carry the one of the standard settings.</summary>
    public static string Fingerprint(VitraSettings settings)
    {
        var set = settings.Copy();
        var standard = new VitraSettings();
        foreach (string name in Ignored)
        {
            var p = typeof(VitraSettings).GetProperty(name)!;
            p.SetValue(set, p.GetValue(standard));
        }
        // a sensor switch saved with its default value is the same as no entry
        foreach (var (key, on) in set.Sensors.ToList())
            if (on == SensorCatalog.DefaultOn(key)) set.Sensors.Remove(key);
        // keys sorted, so the order in which sensors or fans were saved does not matter
        string json = Sorted(System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(set)))?.ToJsonString() ?? "";
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)))[..16];
    }

    private static System.Text.Json.Nodes.JsonNode? Sorted(System.Text.Json.Nodes.JsonNode? node) => node switch
    {
        System.Text.Json.Nodes.JsonObject o => new System.Text.Json.Nodes.JsonObject(o.OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => KeyValuePair.Create(p.Key, Sorted(p.Value?.DeepClone())))),
        System.Text.Json.Nodes.JsonArray a => new System.Text.Json.Nodes.JsonArray(a.Select(x => Sorted(x?.DeepClone())).ToArray()),
        _ => node?.DeepClone(),
    };

    /// <summary>A code for the exact pixels of a preview, so the tests notice a shipped preview that no longer matches its design.</summary>
    public static string PixelHash(SKImage image)
    {
        using var bitmap = SKBitmap.FromImage(image);
        return Convert.ToHexString(SHA256.HashData(bitmap.GetPixelSpan()))[..16];
    }
}

/// <summary>What is shipped with the previews: the code of the standard settings and the exact pixels of each preview.</summary>
public sealed class ShippedThumbs
{
    public string Fingerprint { get; set; } = "";
    public Dictionary<string, string> Pixels { get; set; } = new();
}
