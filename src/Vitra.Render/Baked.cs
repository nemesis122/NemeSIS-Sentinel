using System.Text.Json;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

// The real-3D designs are rendered ahead of time (three.js, see tools/bake3d) into layers:
// a base picture, glass highlights, and the liquid of every value at 21 fill levels. The app puts them
// together every frame and draws everything that moves or depends on a value live on top.

public sealed class BakedManifest
{
    public string hero { get; set; } = "";
    public float w { get; set; } = 356;
    public float h { get; set; } = 300;
    public float scale { get; set; } = 2;
    public List<BSlot> slots { get; set; } = new();
    public List<BRotor> rotors { get; set; } = new();
    public List<BDigit> digits { get; set; } = new();
    public List<BBox> filaments { get; set; } = new();
    public List<BBar> bars { get; set; } = new();
    public List<BPlasma> plasma { get; set; } = new();
    public List<BLava> lava { get; set; } = new();
    public List<BBox> zones { get; set; } = new();
    public List<BText> texts { get; set; } = new();
    public List<BSlider> sliders { get; set; } = new();
    public List<BBall> balls { get; set; } = new();
    public List<BBox> pulses { get; set; } = new();
    public List<BHub> hubs { get; set; } = new();
    /// <summary>Moving parts of the path-traced designs (tools/bake-cycles), drawn in list order.</summary>
    public List<BPart> parts { get; set; } = new();
    /// <summary>Draw the picture this much smaller (0 = full size), shrunk towards the line artY, so the values at the
    /// bottom stand below it instead of on its base.</summary>
    public float artK { get; set; }
    public float artY { get; set; } = 40;
}
public class BBox { public string img { get; set; } = ""; public string slot { get; set; } = ""; public float x { get; set; } public float y { get; set; } public float w { get; set; } public float h { get; set; } }
public sealed class BSlot : BBox { public string key { get; set; } = ""; public int steps { get; set; } = 21; public string color { get; set; } = "#ffffff"; public bool nobub { get; set; } public float sweep { get; set; } public float px { get; set; } public float py { get; set; } }
public sealed class BRotor : BBox { public float cx { get; set; } public float cy { get; set; } }
public sealed class BDigit : BBox { public string chars { get; set; } = "0123456789-"; public string place { get; set; } = "ones"; }
public sealed class BBar : BBox { public int segments { get; set; } = 14; }
public sealed class BPlasma { public float cx { get; set; } public float cy { get; set; } public float r { get; set; } public string slot { get; set; } = ""; public string color { get; set; } = "#ffffff"; }
public sealed class BLava { public float cx { get; set; } public float y0 { get; set; } public float y1 { get; set; } public float r0 { get; set; } public float r1 { get; set; } public string wax { get; set; } = "#ffffff"; public string slot { get; set; } = ""; }
/// <summary>A round plate behind a value in the middle of a dial or fan, big enough for the value.</summary>
public sealed class BHub { public float cx { get; set; } public float cy { get; set; } public float r { get; set; } public string color { get; set; } = "#ffffff"; }
/// <summary>A moving part of a path-traced design. kind: spin (turns at speed °/s round cx,cy), turn (needle: a0 + sweep × value),
/// arc (shown inside a pie that ends at a0 and spans a1 + sweep × value degrees, radius r), sway (banks and pitches with the
/// load, clipped to an oval r × ry), flame (grows up with the value), seek (a drive arm hopping between tracks), blink (an LED
/// flickering with the load), screen (a live CRT picture in the box), over (glass and hubs in front of the moving parts).</summary>
public sealed class BPart : BBox { public string kind { get; set; } = "spin"; public float cx { get; set; } public float cy { get; set; } public float a0 { get; set; } public float a1 { get; set; } public float sweep { get; set; } public float speed { get; set; } = 80; public float r { get; set; } public float ry { get; set; } public string label { get; set; } = ""; }
public sealed class BSlider : BBox { public float dx { get; set; } public float dy { get; set; } public float phase { get; set; } }
public sealed class BBall : BBox { public int index { get; set; } public int count { get; set; } = 4; public bool still { get; set; } }
public sealed class BText { public string text { get; set; } = ""; public float x { get; set; } public float y { get; set; } public float size { get; set; } public string font { get; set; } = ""; public int weight { get; set; } public string anchor { get; set; } = "start"; public string fill { get; set; } = "#eef3f8"; public bool halo { get; set; } public bool glow { get; set; } }

public sealed class BakedParts
{
    public PTube tube { get; set; } = new(); public PVial vial { get; set; } = new(); public PFan fan { get; set; } = new(); public PRes res { get; set; } = new(); public float scale { get; set; } = 4;
    public sealed class PTube { public float w { get; set; } public float h { get; set; } public float x0 { get; set; } public float x1 { get; set; } public float cy { get; set; } public float r { get; set; } public float cap { get; set; } }
    public sealed class PVial { public float w { get; set; } public float h { get; set; } public float top { get; set; } public float bottom { get; set; } public float cx { get; set; } public float r { get; set; } }
    public sealed class PFan { public float w { get; set; } public float h { get; set; } public float cx { get; set; } public float cy { get; set; } public float r { get; set; } }
    public sealed class PRes { public float w { get; set; } public float h { get; set; } public float cx { get; set; } public float top { get; set; } public float bottom { get; set; } public float ri { get; set; } }
}

/// <summary>Loads baked layers from the embedded resources. Keeps only the last few designs decoded.</summary>
public static class Baked
{
    private static readonly Dictionary<string, string> names = typeof(Baked).Assembly.GetManifestResourceNames()
        .Where(n => n.StartsWith("baked")).ToDictionary(n => n.Replace('\\', '/'), n => n);
    private sealed class Set { public BakedManifest M = new(); public Dictionary<string, SKImage> Img = new(); }
    private static readonly LinkedList<(string Id, Set Set)> cache = new();
    private static readonly object gate = new();
    private static (BakedParts M, Dictionary<string, SKImage> Img)? parts;

    private static Stream? Open(string path) => names.TryGetValue("baked/" + path, out string? n) ? typeof(Baked).Assembly.GetManifestResourceStream(n) : null;
    private static SKImage? Image(string path)
    {
        using Stream? s = Open(path); if (s == null) return null;
        using var data = SKData.Create(s); using var bmp = SKBitmap.Decode(data);
        return bmp == null ? null : SKImage.FromBitmap(bmp);
    }

    /// <summary>True when the baked hero has a temperature liquid (not needles, crystals, vials or coils).</summary>
    public static bool HasLiquid(string hero) => Studio.HasWater(hero) || Hero(hero) is { } set && set.M.slots.Any(x => (x.key is "cpu.temp" or "gpu.temp") && !x.nobub && x.sweep == 0);
    public static bool Has(string hero) => Studio.IsStudio(hero) || VariantHero.Has(hero) || HardwareHero.Has(hero) || names.ContainsKey("baked/" + hero + "/manifest.json");
    public static bool HasParts => Parts() is { } p && p.Img.Count == 8;

    internal static (BakedManifest M, Dictionary<string, SKImage> Img)? Hero(string hero)
    {
        lock (gate)
        {
            for (var n = cache.First; n != null; n = n.Next)
                if (n.Value.Id == hero) { cache.Remove(n); cache.AddFirst(n); return (n.Value.Set.M, n.Value.Set.Img); }
            var set = new Set();
            if (Studio.IsStudio(hero))
                set.M = Studio.Manifest(hero);
            else if (VariantHero.Has(hero))
                set.M = VariantHero.Manifest(hero);
            else
            {
                using Stream? ms = Open(hero + "/manifest.json");
                if (ms == null) return null;
                set.M = JsonSerializer.Deserialize<BakedManifest>(ms) ?? new();
            }
            foreach (string key in names.Keys.Where(k => k.StartsWith("baked/" + hero + "/") && k.EndsWith(".webp")))
            {
                string file = key[("baked/" + hero + "/").Length..^5];
                var im = Image(hero + "/" + file + ".webp"); if (im != null) set.Img[file] = im;
            }
            cache.AddFirst((hero, set));
            while (cache.Count > 5) { foreach (var im in cache.Last!.Value.Set.Img.Values) im.Dispose(); cache.RemoveLast(); }
            return (set.M, set.Img);
        }
    }

    internal static (BakedParts M, Dictionary<string, SKImage> Img)? Parts()
    {
        lock (gate)
        {
            if (parts != null) return parts;
            using Stream? ms = Open("parts/manifest.json"); if (ms == null) return null;
            var m = JsonSerializer.Deserialize<BakedParts>(ms) ?? new();
            var img = new Dictionary<string, SKImage>();
            foreach (string f in new[] { "tube_glass", "tube_metal", "vial_glass", "fan_frame", "fan_ring", "fan_rotor", "res_glass", "res_metal" })
            { var im = Image("parts/" + f + ".webp"); if (im != null) img[f] = im; }
            parts = (m, img);
            return parts;
        }
    }
}

internal sealed class TextItem
{
    public string Text = ""; public float X, Y, Size, MaxW; public SKTypeface Tf = Fonts.Label; public Align Al; public SKColor Col; public bool Halo, Glow;
    public float Width => Math.Min(Ink.Measure(Text, Tf, Size), MaxW > 0 ? MaxW : float.MaxValue);
    public float Left => Al == Align.Left ? X : Al == Align.Center ? X - Width / 2 : X - Width;
    public float Right => Left + Width;
}

/// <summary>Draws a baked 3D hero into a rectangle with live values.</summary>
internal sealed class Hero3D
{
    private readonly SKCanvas c; private readonly Readout r; private readonly Palette pal; private readonly Ink ink; private readonly float t; private readonly bool animate; private readonly VitraSettings? cfg;
    public Hero3D(SKCanvas canvas, Readout readout, Palette palette, Ink ink, float time, bool animate, VitraSettings? settings = null) { c = canvas; r = readout; pal = palette; this.ink = ink; t = time; this.animate = animate; cfg = settings; }

    private double Fill(string key) => key switch
    {
        "cpu.temp" => r.Cpu?.Fill ?? 0,
        "gpu.temp" => r.Gpu?.Fill ?? 0,
        "cpu.load" => Row(r.CpuRows, "cpu.load")?.Fill ?? 0,
        "gpu.load" => r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"))?.Fill ?? 0,
        "cpu.power" => Row(r.CpuRows, "cpu.power")?.Fill ?? 0,
        "vram" => r.GpuRows.FirstOrDefault(x => x.Tone == Tone.Vram)?.Fill ?? 0,
        "ram" => r.Ram?.Fill ?? 0,
        "drive0" => r.Drives.FirstOrDefault()?.Temp is double d ? Math.Clamp(d / 100, 0, 1) : 0,
        _ => 0,
    };
    private static Row? Row(IReadOnlyList<Row> rows, string key) => rows.FirstOrDefault(x => x.Key == key);
    private static string T0(double? v) => v is double d && double.IsFinite(d) ? Math.Round(d).ToString("0") : "—";

    private string Live(string s)
    {
        string cpuN = string.IsNullOrWhiteSpace(r.CpuName) ? "CPU" : r.CpuName, gpuN = string.IsNullOrWhiteSpace(r.GpuName) ? "GPU" : r.GpuName;
        string pct(Row? row) => row == null ? "—" : row.Value + (row.Unit == "%" ? "%" : "");
        return s switch
        {
            "62°" => T0(r.Cpu?.Temp) + "°",
            "71°" => T0(r.Gpu?.Temp) + "°",
            "41°" => T0(r.Drives.FirstOrDefault()?.Temp) + "°",
            "46%" => r.Ram == null ? "—" : Math.Round(r.Ram.Fill * 100).ToString("0") + "%",
            "47%" => pct(Row(r.CpuRows, "cpu.load")),
            "88%" => pct(r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"))),
            "59%" => r.GpuRows.FirstOrDefault(x => x.Tone == Tone.Vram) is Row v ? Math.Round(v.Fill * 100).ToString("0") + "%" : "—",
            "118W" => Row(r.CpuRows, "cpu.power") is Row p ? p.Value + "W" : "—",
            "CPU · Load 47 %" => "CPU · Load " + (Row(r.CpuRows, "cpu.load")?.Value ?? "—") + " %",
            "GPU · Load 88 %" => "GPU · Load " + (r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"))?.Value ?? "—") + " %",
            "Load 47 %" => "Load " + (Row(r.CpuRows, "cpu.load")?.Value ?? "—") + " %",
            "Load 88 %" => "Load " + (r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"))?.Value ?? "—") + " %",
            "1240 rpm" => r.AllFans.Count > 0 ? Math.Round(r.AllFans[0].Rpm).ToString("0") + " rpm" : "— rpm",
            "1680 rpm" => r.AllFans.Count > 1 ? Math.Round(r.AllFans[^1].Rpm).ToString("0") + " rpm" : "— rpm",
            "Ryzen 9 7950X" => cfg?.ShowHardwareNames != false ? cpuN : "",
            "RTX 4080" => cfg?.ShowHardwareNames != false ? gpuN : "",
            _ when s.StartsWith("Ryzen 9 7950X · RTX 4080") => cfg?.ShowHardwareNames != false ? cpuN + " · " + gpuN : "",
            _ => s,
        };
    }

    private SKColor Colour(string hex) => hex.ToLowerInvariant() switch
    {
        "#ff6a2a" => pal.Heading(Tone.Cpu), "#2f7dff" => pal.Heading(Tone.Gpu), "#22e08f" => pal.Heading(Tone.Load), "#22d0bc" => pal.Heading(Tone.Ram),
        "#9a5cff" => pal.Heading(Tone.Power), "#c05cff" => pal.Heading(Tone.Vram), "#3fb0ff" => pal.Heading(Tone.Drive), "#eef3f8" => pal.Value,
        "#9fb0c2" => pal.Label, "#e8b44a" => Palette.Gold, _ => Palette.Parse(hex, pal.Value),
    };

    private static float Hue(SKColor col) { col.ToHsl(out float h, out _, out _); return h; }
    private static SKColorFilter? HueShift(SKColor from, SKColor to)
    {
        from.ToHsl(out float h0, out float s0, out _); to.ToHsl(out float h1, out float s1, out _);
        float d = h1 - h0; if (Math.Abs(d) < 4 && Math.Abs(s1 - s0) < 8) return null;
        double a = d * Math.PI / 180, cos = Math.Cos(a), sin = Math.Sin(a);
        float[] m = {
            (float)(.213 + cos * .787 - sin * .213), (float)(.715 - cos * .715 - sin * .715), (float)(.072 - cos * .072 + sin * .928), 0, 0,
            (float)(.213 - cos * .213 + sin * .143), (float)(.715 + cos * .285 + sin * .140), (float)(.072 - cos * .072 - sin * .283), 0, 0,
            (float)(.213 - cos * .213 - sin * .787), (float)(.715 - cos * .715 + sin * .715), (float)(.072 + cos * .928 + sin * .072), 0, 0,
            0, 0, 0, 1, 0 };
        return SKColorFilter.CreateColorMatrix(m);
    }

    /// <summary>How red a value should be (warning colours).</summary>
    private double WarnK(string key) => key switch
    {
        "cpu.temp" => pal.TempK(r.Cpu?.Temp), "gpu.temp" => pal.TempK(r.Gpu?.Temp),
        "cpu.load" or "gpu.load" => pal.LoadK(Fill(key)), _ => 0,
    };
    private static SKColorFilter? Combine(SKColorFilter? tint, double k)
    {
        var red = Palette.RedFilter(k); if (red == null) return tint; if (tint == null) return red;
        var both = SKColorFilter.CreateCompose(red, tint); red.Dispose(); return both;
    }

    private SKColor ToneOf(string key) => key switch
    {
        "cpu.temp" => pal.Of(Tone.Cpu), "gpu.temp" => pal.Of(Tone.Gpu), "cpu.load" or "gpu.load" => pal.Of(Tone.Load), "ram" => pal.Of(Tone.Ram),
        "vram" => pal.Of(Tone.Vram), "cpu.power" => pal.Of(Tone.Power), _ => pal.Of(Tone.Drive),
    };

    /// <summary>Draws the hero into b. Returns false when the design has no baked layers.</summary>
    public bool Draw(string hero, SKRect b, float minText)
    {
        var set0 = Baked.Hero(hero); if (set0 == null) return false;
        // smart heat shimmer: the whole hero goes through a layer whose filter bends the air above the hot glasses
        SKPaint? shimmer = null;
        if (cfg is { SmartEffects: true, SmartShimmer: true, Animation: true } && animate)
        {
            float k = (float)Math.Clamp((Math.Max(r.Cpu?.Temp ?? 0, r.Gpu?.Temp ?? 0) - 78) / 12, 0, 1);
            if (k > 0)
            {
                var m0 = set0.Value.M; float s0 = Math.Min(b.Width / m0.w, b.Height / m0.h), oy0 = b.MidY - m0.h * s0 / 2;
                var tops = m0.slots.Where(x => x.key is "cpu.temp" or "gpu.temp").Select(x => x.y + x.h * .12f).ToList();
                shimmer = SmartFx.ShimmerPaint(t, k, s0, oy0 + (tops.Count > 0 ? tops.Min() : m0.h * .45f) * s0);
            }
        }
        if (shimmer != null) c.SaveLayer(new SKRect(b.Left - 20, b.Top - 30, b.Right + 20, b.Bottom + 20), shimmer);
        try { return DrawCore(hero, b, minText); }
        finally { if (shimmer != null) { c.Restore(); shimmer.Dispose(); } }
    }

    /// <summary>Liquid-metal rings at the foot of real 3D pieces, in the picture's own coordinates, so they sit right at every size.</summary>
    static readonly Dictionary<string, (float X0, float X1, float Y, float Rx)> FootRings = new()
    {
        ["lava"] = (88.5f, 267.5f, 230.0f, 36.2f), ["edison"] = (87.5f, 266.4f, 254.5f, 31.9f), ["utube"] = (87.2f, 266.3f, 282.6f, 46.0f), ["condenser"] = (87.2f, 268.8f, 274.1f, 33.9f), ["drip"] = (87.2f, 268.8f, 277.7f, 38.7f), ["coolingtower"] = (75.1f, 278.4f, 288.6f, 72.6f), ["cycaged"] = (89.7f, 268.8f, 275.3f, 46.0f), ["cystacked"] = (87.2f, 268.8f, 272.9f, 41.1f), ["cyfloatgauge"] = (87.2f, 267.6f, 270.5f, 43.6f), ["still"] = (84.8f, 266.3f, 278.9f, 72.6f), ["vase"] = (87.5f, 266.4f, 265.2f, 51.1f),
    };
    private bool DrawCore(string hero, SKRect b, float minText)
    {
        var set = Baked.Hero(hero); if (set == null) return false;
        var (m, img) = set.Value;
        float s = Math.Min(b.Width / m.w, b.Height / m.h), ox = b.MidX - m.w * s / 2, oy = b.MidY - m.h * s / 2;
        var area = new SKRect(ox, oy, ox + m.w * s, oy + m.h * s);
        // the picture may be drawn a bit smaller (artK), so the values keep the room below it; the texts use the full size
        float sFull = s, oxFull = ox, oyFull = oy;
        if (m.artK > 0) { s = sFull * m.artK; ox = oxFull + m.w * (sFull - s) / 2; oy = oyFull + m.artY * (sFull - s); }
        var art = new SKRect(ox, oy, ox + m.w * s, oy + m.h * s); // where the picture itself goes
        bool vec = Redrawn.Has(m.hero);
        if (Studio.IsStudio(hero))
            Studio.Draw(c, hero, ox, oy, s, animate ? t : 0, animate, cfg ?? new VitraSettings(), pal, Fill, r.Cpu?.Temp, r.Gpu?.Temp);
        else if (VariantHero.Has(hero))
            new VariantHero(c, ink, pal, cfg, r, t, animate, Fill).Draw(hero, ox, oy, s);
        else if (vec) Redrawn.Draw(c, m.hero, ox, oy, s, r.Cpu?.Temp, r.Gpu?.Temp, Fill("cpu.load"), Fill("gpu.load"), animate ? t : 1.3f, animate, cfg);
        else
        {
        SKRect R(float x, float y, float w, float h) => new(ox + x * s, oy + y * s, ox + (x + w) * s, oy + (y + h) * s);
        // steam, fog and smoke fade out before they reach the CPU / GPU heading, so it stays readable
        void TopFade() { float y0 = oy + 34 * s, y1 = oy + 64 * s; using var fm = new SKPaint { BlendMode = SKBlendMode.DstIn, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y0), new SKPoint(0, y1), new[] { SKColors.Transparent, SKColors.White }, null, SKShaderTileMode.Clamp) }; c.DrawRect(area, fm); }
        float time = animate ? t : 1.3f;
        bool motion = cfg != null && cfg.FxHeroMotion && animate;
        minText /= Math.Max(.5f, ink.Scale);
        var fxs = cfg ?? new VitraSettings { FxSteam = false, FxFrost = false, FxSparks = false };
        void Extras()
        {
            if (cfg == null) return;
            // batteries: warning stripes when hot, frost when cold, a charging bolt at full load
            foreach (var g in m.balls.Where(b => b.still).GroupBy(b => b.slot))
            {
                var u = g.Select(b => R(b.x, b.y, b.w, b.h)).Aggregate((a, b) => SKRect.Union(a, b));
                var (h, co, l) = Side(g.First().x + g.First().w / 2);
                Fx.Stripes(c, u, h * .8, time); Fx.Frost(c, u, co, time, (int)u.Left); Fx.Bolt(c, u, l, time);
            }
            foreach (var b in m.balls.Where(b => !b.still))
            {
                var br = R(b.x, b.y, b.w, b.h); var (h, co, l) = Side(b.x + b.w / 2);
                Fx.HeatGlow(c, br, h, time, b.index); Fx.Glints(c, br, co, time, b.index * 3, new SKColor(170, 220, 255), 3); Fx.Glints(c, br, l, time, b.index * 5 + 1, new SKColor(255, 230, 160), 3);
            }
            // needles: blinking peak light when hot
            foreach (var sl in m.slots.Where(x => x.sweep > 0)) { var (h, _, _) = Side(sl.x + sl.w / 2); var nr = R(sl.x, sl.y, sl.w, sl.h); Fx.Blink(c, new SKPoint(nr.Right - 6 * s, nr.Bottom - 2 * s), 2.6f * s, h, time + sl.x); }
            // crystals, spirit level, condenser
            foreach (var sl in m.slots.Where(x => x.nobub && x.sweep == 0))
            {
                var nr = R(sl.x, sl.y, sl.w, sl.h); var (h, co, l) = Side(sl.x + sl.w / 2);
                if (hero == "crystals") { Fx.HeatGlow(c, nr, h, time, (int)sl.x); Fx.Glints(c, nr, co, time, (int)sl.x + 2, new SKColor(170, 225, 255), 16); Fx.Glints(c, nr, l, time, (int)sl.x, new SKColor(255, 245, 220), 12); }
                else if (hero == "condenser") { Fx.HeatGlow(c, nr, h * .8, time, (int)sl.x); Fx.Frost(c, nr, co, time, (int)sl.x); Fx.Steam(c, nr, nr.Top + 6, l, time, (int)sl.x); }
                else { Fx.Frost(c, nr, co, time, (int)sl.y); }
            }
            // immersion tank: steam over the tank when hot
            if (m.zones.Count > 0) { var zr = m.zones.Select(z => R(z.x, z.y, z.w, z.h)).Aggregate((a, b) => SKRect.Union(a, b)); var (h, co, l) = Side(m.w / 4); Fx.Steam(c, zr, zr.Top, h, time, 5); Fx.Glints(c, zr, co, time, 9, new SKColor(170, 220, 255), 8); Fx.Sparks(c, zr, zr.Bottom, l * .7, time, 4); }
            // lava lamps glow hotter
            foreach (var l in m.lava) { var lr = R(l.cx - l.r0, l.y1, l.r0 * 2, l.y0 - l.y1); var (h, _, ld) = Side(l.cx); Fx.HeatGlow(c, lr, h, time, (int)l.cx); Fx.Glints(c, lr, ld, time, (int)l.cx, new SKColor(255, 220, 160), 5); }
            // rack: hot air over the cabinet
            if (m.bars.Count > 0) { var br = m.bars.Select(b => R(b.x, b.y, b.w, b.h)).Aggregate((a, b) => SKRect.Union(a, b)); var (h, _, _) = Side(m.w / 2 - 1); Fx.Haze(c, br, h, time, 3); }
            // designs with nothing of their own to show: glow, ice glints and sparkle per side
            bool own = m.slots.Any(x => (x.key is "cpu.temp" or "gpu.temp") && !x.nobub && x.sweep == 0) || m.rotors.Count + m.digits.Count + m.plasma.Count + m.filaments.Count + m.bars.Count + m.balls.Count + m.pulses.Count + m.zones.Count + m.lava.Count + m.parts.Count > 0 || m.slots.Any(x => x.nobub || x.sweep > 0);
            if (!own)
                for (int k = 0; k < 2; k++)
                {
                    var hr = R(k * m.w / 2 + 20, 70, m.w / 2 - 40, m.h - 110); var (h, co, l) = Side(k * m.w / 2 + 10);
                    Fx.HeatGlow(c, hr, h, time, k); Fx.Haze(c, hr, h, time, k); Fx.Glints(c, hr, co, time, k * 7, new SKColor(170, 220, 255)); Fx.Glints(c, hr, l, time, k * 7 + 3, new SKColor(255, 230, 160), 12);
                }
        }
        (double Hot, double Cold, double Load) Side(float x) { bool gpu = x > m.w / 2; double? T = gpu ? r.Gpu?.Temp : r.Cpu?.Temp; return (Fx.HotK(T, fxs), Fx.ColdK(T, fxs), Fx.LoadK(Fill(gpu ? "gpu.load" : "cpu.load"), fxs)); }
        using var hq = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
        using var lumF = pal.Opacity < .995f ? Palette.LumCoverage() : null; // see-through sidebar: black of added pictures stays clear
        using var plus = new SKPaint { FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Plus, ColorFilter = lumF };

        // base picture, faded at the edges so it sits inside the panel
        if (img.TryGetValue("base", out var baseImg))
        {
            c.SaveLayer(art, null);
            if (pal.Opacity >= .995f) c.DrawImage(baseImg, art, hq);
            else
            {
                // see-through sidebar: the black of the baked picture fades with the opacity, light parts stay
                using var solid = new SKPaint { FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(255 * pal.Opacity)) };
                // brightness becomes coverage: black turns clear, lit glass and liquid stay
                using var light = new SKPaint { FilterQuality = SKFilterQuality.High, ColorFilter = lumF, Color = SKColors.White.WithAlpha((byte)(255 * (1 - pal.Opacity))) };
                c.DrawImage(baseImg, art, solid); c.DrawImage(baseImg, art, light);
            }
            float f = 12 * s;
            using var fade = new SKPaint { BlendMode = SKBlendMode.DstIn };
            void Edge(SKRect er, SKPoint p0, SKPoint p1) { fade.Shader = SKShader.CreateLinearGradient(p0, p1, new[] { SKColors.Transparent, SKColors.Black }, SKShaderTileMode.Clamp); c.DrawRect(er, fade); }
            Edge(new SKRect(art.Left, art.Top, art.Right, art.Top + f), new SKPoint(0, art.Top), new SKPoint(0, art.Top + f));
            Edge(new SKRect(art.Left, art.Bottom - f, art.Right, art.Bottom), new SKPoint(0, art.Bottom), new SKPoint(0, art.Bottom - f));
            Edge(new SKRect(art.Left, art.Top, art.Left + f, art.Bottom), new SKPoint(art.Left, 0), new SKPoint(art.Left + f, 0));
            Edge(new SKRect(art.Right - f, art.Top, art.Right, art.Bottom), new SKPoint(art.Right, 0), new SKPoint(art.Right - f, 0));
            c.Restore();
        }

        // lava blobs (behind the glass, inside the lamp)
        foreach (var l in m.lava)
        {
            double fill = Fill(l.slot); int n = 3 + (int)Math.Round(fill * 3);
            using var path = new SKPath(); path.MoveTo(ox + (l.cx - l.r0 + 2) * s, oy + l.y0 * s); path.LineTo(ox + (l.cx - l.r1 + 2) * s, oy + l.y1 * s); path.LineTo(ox + (l.cx + l.r1 - 2) * s, oy + l.y1 * s); path.LineTo(ox + (l.cx + l.r0 - 2) * s, oy + l.y0 * s); path.Close();
            c.Save(); c.ClipPath(path, antialias: true);
            SKColor wax = Palette.Parse(l.wax, SKColors.Orange);
            for (int i = 0; i < n; i++)
            {
                float sp = .07f + Glass.Rnd(i * 3 + (int)l.cx) * .06f, u = .5f - .5f * MathF.Cos((time * sp + Glass.Rnd(i * 7 + (int)l.cx)) * MathF.PI * 2);
                float y = l.y0 - 8 - u * (l.y0 - l.y1 - 22), rr = l.r0 + (l.r1 - l.r0) * (l.y0 - y) / Math.Max(1, l.y0 - l.y1), rad = Math.Min((6 + Glass.Rnd(i * 5) * 5), rr - 4);
                float x = l.cx + MathF.Sin(time * .3f + i * 2.1f) * (rr - rad - 3) * .8f, stretch = 1.1f + .4f * MathF.Sin(time + i);
                var cc = new SKPoint(ox + x * s, oy + y * s);
                using var p = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cc.X - rad * s * .3f, cc.Y - rad * s * .4f), rad * s * 1.3f, new[] { Glass.Shade(wax, .55f), wax, Glass.Shade(wax, -.35f) }, new[] { 0f, .5f, 1f }, SKShaderTileMode.Clamp) };
                c.DrawOval(cc, new SKSize(rad * s, rad * s * stretch), p);
            }
            c.Restore();
        }

        // tank bubbles (heat makes more)
        foreach (var z in m.zones)
        {
            double heat = Fill(z.slot); int n = 4 + (int)(heat * 16);
            using var p = new SKPaint { IsAntialias = true, Color = new SKColor(230, 255, 250, 150) };
            for (int i = 0; i < n; i++)
            {
                float u = (time * (.22f + Glass.Rnd(i + (int)z.x) * .25f) + Glass.Rnd(i * 3 + (int)z.x)) % 1f;
                float x = z.x + Glass.Rnd(i * 7 + (int)z.y) * z.w + MathF.Sin(time * 3 + i) * 1.2f, y = z.y + z.h - u * z.h;
                c.DrawCircle(ox + x * s, oy + y * s, (1 + 1.6f * Glass.Rnd(i * 11)) * (.6f + u * .7f) * s, p);
            }
        }

        // liquids at the live level
        var surfaces = new Dictionary<string, float>(); var colours = new Dictionary<string, SKColor>();
        foreach (var sl in m.slots)
        {
            if (!img.TryGetValue(sl.img, out var strip)) continue;
            double f = Math.Clamp(Fill(sl.key), 0, 1), vel = 0;
            if (cfg != null) (f, vel) = Fx.Level(hero + "/" + sl.key + "/" + sl.x, f, time, animate && cfg.FxSlosh);
            f = Math.Clamp(f, 0, 1);
            bool smart = cfg is { SmartEffects: true } && animate && sl.sweep == 0 && !sl.nobub;
            double fRaw = f; if (smart) f *= SmartFx.BootFactor(cfg!, (int)sl.x);
            float u = (float)f * (sl.steps - 1); int k0 = (int)Math.Floor(u), k1 = Math.Min(sl.steps - 1, k0 + 1); float frac = u - k0;
            float fh = strip.Height / (float)sl.steps;
            var dst = R(sl.x, sl.y, sl.w, sl.h);
            var (slHot, _, slLoad) = Side(sl.x + sl.w / 2);
            bool tempSlot = sl.key is "cpu.temp" or "gpu.temp";
            double slotLoad = sl.key == "cpu.temp" ? Fill("cpu.load") : sl.key == "gpu.temp" ? Fill("gpu.load") : slLoad;
            SmartState? st = smart ? SmartFx.Track(hero + "/" + sl.key + "/" + sl.x, time, fRaw, sl.key == "cpu.temp" ? r.Cpu?.Temp : sl.key == "gpu.temp" ? r.Gpu?.Temp : null, slotLoad, cfg!) : null;
            var kind = st != null ? SmartFx.Active(st, time, cfg!) : SmartFx.Kind.None;
            if (hero == "level" && slHot > 0) dst.Offset(MathF.Sin(time * 47 + sl.y) * (float)slHot * 2.2f * s, 0);
            SKColor baked = Palette.Parse(sl.color, SKColors.White);
            bool temp = sl.key is "cpu.temp" or "gpu.temp";
            double? tempC = sl.key == "cpu.temp" ? r.Cpu?.Temp : sl.key == "gpu.temp" ? r.Gpu?.Temp : null;
            using var tint = Combine(cfg?.TempGradient == true && temp ? HueShift(baked, Fx.TempColour(tempC)) : pal.Colourful ? null : HueShift(baked, ToneOf(sl.key)), WarnK(sl.key));
            // sloshing: the liquid leans a little while it moves
            float tilt = sl.sweep > 0 || sl.nobub || (cfg is { SmartEffects: true, SmartPhysics: true } && animate) ? 0 : (float)Math.Clamp(vel * 7, -5, 5);
            c.Save(); if (tilt != 0) c.RotateDegrees(tilt, dst.MidX, dst.Bottom);
            using var lp = new SKPaint { FilterQuality = SKFilterQuality.High, ColorFilter = tint };
            using var glow = new SKPaint { FilterQuality = SKFilterQuality.Low, BlendMode = SKBlendMode.Plus, ColorFilter = tint, ImageFilter = SKImageFilter.CreateBlur(7 * s, 7 * s), Color = new SKColor(255, 255, 255, 90) };
            void Frame(int k, byte alpha, SKPaint p) { var src = new SKRect(0, k * fh, strip.Width, (k + 1) * fh); p.Color = p.Color.WithAlpha(alpha); c.DrawImage(strip, src, dst, p); }
            if (sl.sweep > 0)
            {
                // needles: the nearest baked angle, turned the rest of the way live around the pivot
                float jit = MathF.Sin(time * 41 + sl.x) * (float)slHot * 1.6f + MathF.Sin(time * 63 + sl.y) * (float)slLoad * 1.2f;
                c.Save(); c.RotateDegrees(frac * sl.sweep / (sl.steps - 1) + jit, ox + sl.px * s, oy + sl.py * s); Frame(k0, 255, lp); c.Restore();
                c.Restore();
                continue;
            }
            Frame(k1 == k0 || frac < .5f ? k0 : k1, 90, glow);
            if (frac < .02f || k1 == k0) Frame(k0, 255, lp);
            else { Frame(k0, (byte)(255 * (1 - frac)), lp); Frame(k1, (byte)(255 * frac), lp); }
            if (motion && f > .03 && HeroMotion.Heroes.Contains(hero))
            {
                int kk = frac < .5f ? k0 : k1; var (sf, runs) = HeroMotion.SurfaceOf(strip, kk, sl.steps);
                if (sf < .97f) surfaces.TryAdd(sl.key, sl.y + sf * sl.h);
                if (HeroMotion.Colours.Contains(hero) && !colours.ContainsKey(sl.key)) colours[sl.key] = HeroMotion.Sample(strip, new SKRect(0, kk * fh, strip.Width, (kk + 1) * fh), lp.ColorFilter);
            }
            if (motion && f > .03 && HeroMotion.Waves.Contains(hero))
            {
                int kk = frac < .5f ? k0 : k1; var (sf, runs) = HeroMotion.SurfaceOf(strip, kk, sl.steps);
                if (sf < .97f) HeroMotion.WaveCap(c, strip, new SKRect(0, kk * fh, strip.Width, (kk + 1) * fh), dst, dst.Top + sf * dst.Height, runs, s, time, (float)slLoad, lp, (int)sl.x);
            }
            // bubbles inside the liquid
            if (f > .02 && !sl.nobub)
            {
                var srcK = new SKRect(0, (frac < .5f ? k0 : k1) * fh, strip.Width, ((frac < .5f ? k0 : k1) + 1) * fh);
                c.SaveLayer(dst, null);
                int n = Math.Clamp((int)(sl.w * sl.h / 700), 4, 18);
                var (bn, _) = cfg != null ? SmartFx.BubbleScale(slotLoad, cfg) : (1f, 1f); n = Math.Max(2, (int)(n * bn));
                float bt = st != null && cfg!.SmartBubbles ? st.Phase : time;
                using var bp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .9f * s, Color = new SKColor(255, 255, 255, 150) };
                using var bh = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 120) };
                for (int i = 0; i < n; i++)
                {
                    float uu = (bt * (.10f + Glass.Rnd(i + (int)sl.x) * .12f) + Glass.Rnd(i * 3 + (int)sl.y)) % 1f;
                    float x = sl.x + 4 + Glass.Rnd(i * 7 + (int)sl.x) * (sl.w - 8) + MathF.Sin(time * 2 + i) * 1.5f, y = sl.y + sl.h - 4 - uu * (sl.h - 8);
                    float rad = (1.2f + Glass.Rnd(i * 5) * 2.2f) * s;
                    c.DrawCircle(ox + x * s, oy + y * s, rad, bp); c.DrawCircle(ox + x * s - rad * .3f, oy + y * s - rad * .3f, rad * .3f, bh);
                }
                using var mask = new SKPaint { BlendMode = SKBlendMode.DstIn, FilterQuality = SKFilterQuality.High };
                c.DrawImage(strip, srcK, dst, mask);
                c.Restore();
            }
            if (st != null && f > .02)
            {
                // smart effects in this glass: inside the liquid (masked by the liquid frame), then over it
                int kk = frac < .5f ? k0 : k1; var frame = new SKRect(0, kk * fh, strip.Width, (kk + 1) * fh);
                var (sf, runs) = HeroMotion.SurfaceOf(strip, kk, sl.steps);
                if (sf < .97f && runs.Length > 0)
                {
                    var geo = new SmartFx.Glass(dst, dst.Top + sf * dst.Height, runs.Select(q => (dst.Left + dst.Width * q.Item1, dst.Left + dst.Width * q.Item2)).ToArray(), s, HeroMotion.Sample(strip, frame, lp.ColorFilter));
                    int seed = (int)sl.x + (int)sl.y * 7;
                    if (kind is SmartFx.Kind.Pulse or SmartFx.Kind.Freeze or SmartFx.Kind.Boil)
                    {
                        c.SaveLayer(dst, null);
                        SmartFx.Inside(c, geo, st, kind, time, slotLoad, null, cfg, seed);
                        using var mask = new SKPaint { BlendMode = SKBlendMode.DstIn, FilterQuality = SKFilterQuality.High };
                        c.DrawImage(strip, frame, dst, mask);
                        c.Restore();
                    }
                    SmartFx.Outside(c, geo, st, kind, time, cfg, seed);
                    if (SmartFx.Booting(cfg)) SmartFx.Pour(c, geo, time, cfg, seed);
                }
            }
            c.Restore();
            // steam, frost and sparks over the temperature liquids
            if (cfg != null && temp && !sl.nobub)
            {
                double load = sl.key == "cpu.temp" ? Fill("cpu.load") : Fill("gpu.load");
                c.Save(); c.ClipRect(area); c.SaveLayer(area, null);
                Fx.Liquid(c, dst, dst.Bottom - (float)f * dst.Height, tempC, load, time, cfg, sl.key == "gpu.temp" ? 7 : 3, frost: kind != SmartFx.Kind.Freeze, steam: kind != SmartFx.Kind.Boil);
                TopFade(); c.Restore(); c.Restore();
            }
        }

        // plasma bolts
        foreach (var pz in m.plasma)
        {
            var (pHot, pCold, pLoad) = Side(pz.cx);
            double fill = Fill(pz.slot); int n = Math.Max(3, (int)((5 + Math.Round(fill * 9)) * (1 - .6 * pCold))), seed = (int)(time * 14 * (1 + pHot));
            SKColor col = Palette.Mix(ToneOf(pz.slot), Palette.Red, pHot);
            using var glowP = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.6f * s, Color = col.WithAlpha(200), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.2f * s), StrokeJoin = SKStrokeJoin.Round };
            using var core = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .9f * s, Color = new SKColor(255, 255, 255, 220), BlendMode = SKBlendMode.Plus, StrokeJoin = SKStrokeJoin.Round };
            using var dot = new SKPaint { IsAntialias = true, Color = col.WithAlpha(170), BlendMode = SKBlendMode.Plus, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4 * s) };
            for (int i = 0; i < n; i++)
            {
                float th = Glass.Rnd((int)(i * 3.1f) + 11) * MathF.PI * 2 + MathF.Sin(time * .5f + i * 1.3f) * .9f;
                float ph = .35f + Glass.Rnd(i * 5 + 7) * 1.9f + MathF.Sin(time * .4f + i) * .25f;
                float dx = MathF.Sin(ph) * MathF.Cos(th), dy = -MathF.Cos(ph);
                float len = MathF.Sqrt(dx * dx + dy * dy); if (len < .05f) continue; dx /= len; dy /= len;
                float px = -dy, py = dx, reach = pz.r * (.14f + .82f * Math.Clamp(len, .3f, 1f));
                using var path = new SKPath();
                for (int k = 0; k <= 9; k++)
                {
                    float q = k / 9f, j = (k > 0 && k < 9) ? 4.5f * (1 + (float)pHot) * MathF.Sin(q * MathF.PI) * (Glass.Rnd(seed * 97 + i * 13 + k) - .5f) * 2 : 0;
                    float x = pz.cx + dx * (pz.r * .14f + (reach - pz.r * .14f) * q) + px * j, y = pz.cy + dy * (pz.r * .14f + (reach - pz.r * .14f) * q) + py * j;
                    if (k == 0) path.MoveTo(ox + x * s, oy + y * s); else path.LineTo(ox + x * s, oy + y * s);
                }
                c.DrawPath(path, glowP); c.DrawPath(path, core);
                c.DrawCircle(path.LastPoint, 3.5f * s, dot);
            }
            Fx.Crackle(c, new SKPoint(ox + pz.cx * s, oy + pz.cy * s), pz.r * s, Math.Max(pLoad, pHot * .7), time, (int)pz.cx, col);
        }

        // rack LED bars: lit up to the load
        foreach (var bar in m.bars)
        {
            if (!img.TryGetValue(bar.img, out var im)) continue;
            double f = Fill(bar.slot); float q = (float)Math.Round(f * bar.segments) / bar.segments;
            var dst = R(bar.x, bar.y, bar.w, bar.h);
            c.Save(); c.ClipRect(new SKRect(dst.Left, dst.Top, dst.Left + 6 * s + (dst.Width - 12 * s) * q, dst.Bottom));
            c.DrawImage(im, dst, plus); c.Restore();
            var (bHot, _, bLoad) = Side(bar.x + bar.w / 2);
            if (bLoad > 0) { using var fp = new SKPaint { BlendMode = SKBlendMode.Plus, ColorFilter = lumF, FilterQuality = SKFilterQuality.High, Color = SKColors.White.WithAlpha((byte)(120 * bLoad * (MathF.Sin(time * 23 + bar.y) > .2f ? 1 : 0))) }; c.Save(); c.ClipRect(new SKRect(dst.Left, dst.Top, dst.Left + 6 * s + (dst.Width - 12 * s) * q, dst.Bottom)); c.DrawImage(im, dst, fp); c.Restore(); }
            Fx.Blink(c, new SKPoint(dst.Right + 4 * s, dst.MidY), 2.2f * s, bHot, time + bar.y);
        }

        // Edison filaments: brightness follows the load
        foreach (var fl in m.filaments)
        {
            if (!img.TryGetValue(fl.img, out var im)) continue;
            var (fHot, fCold, fLoad) = Side(fl.x + fl.w / 2);
            double f = Math.Min(1, Fill(fl.slot) + .5 * fHot); float flick = .9f + .1f * MathF.Sin(time * 3 + fl.x) + .04f * MathF.Sin(time * 23 + fl.y);
            if (fLoad > 0) flick *= 1 - .5f * (float)fLoad * (Glass.Rnd((int)(time * 24) + (int)fl.x) > .6f ? 1 : 0);
            var bulb = R(fl.x - fl.w * .7f, fl.y - fl.h * .9f, fl.w * 2.4f, fl.h * 2.3f);
            if (fHot > 0) { Fx.HeatGlow(c, bulb, fHot * .8, time, (int)fl.x); Fx.Haze(c, bulb, fHot, time, (int)fl.x); }
            if (fCold > 0) Fx.Frost(c, bulb, fCold * .8, time, (int)fl.x, oval: true);
            using var p = new SKPaint { FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Plus, ColorFilter = lumF, Color = SKColors.White.WithAlpha((byte)Math.Clamp(255 * (.3 + .7 * f) * flick, 0, 255)) };
            c.DrawImage(im, R(fl.x, fl.y, fl.w, fl.h), p);
        }

        // nixie digits
        foreach (var d in m.digits)
        {
            if (!img.TryGetValue(d.img, out var im)) continue;
            double? temp = d.slot == "gpu.temp" ? r.Gpu?.Temp : r.Cpu?.Temp;
            int v = temp is double tv && double.IsFinite(tv) ? (int)Math.Clamp(Math.Round(tv), 0, 99) : -1;
            char ch = v < 0 ? '-' : d.place == "tens" ? (char)('0' + v / 10) : (char)('0' + v % 10);
            int k = Math.Max(0, d.chars.IndexOf(ch)); float fh = im.Height / (float)d.chars.Length;
            float flick = .93f + .07f * MathF.Sin(time * 37 + d.x) * MathF.Sin(time * 13 + d.y);
            var (dHot, dCold, dLoad) = Side(d.x + d.w / 2);
            if (dHot > 0 && Glass.Rnd((int)(time * 20) + (int)d.x) < .35 * dHot) flick *= .45f;
            float gx = dHot > 0 && Glass.Rnd((int)(time * 15) + (int)d.y) < .2 * dHot ? (Glass.Rnd((int)(time * 30)) - .5f) * 4 : 0;
            using var cold = dCold > 0 ? SKColorFilter.CreateColorMatrix(new float[] { 1 - .6f * (float)dCold, 0, 0, 0, 0, 0, 1 - .1f * (float)dCold, .3f * (float)dCold, 0, 0, 0, .2f * (float)dCold, 1 + .4f * (float)dCold, 0, 0, 0, 0, 0, 1, 0 }) : null;
            using var coldL = cold != null && lumF != null ? SKColorFilter.CreateCompose(lumF, cold) : null;
            using var p = new SKPaint { FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Plus, ColorFilter = coldL ?? cold ?? lumF, Color = SKColors.White.WithAlpha((byte)(255 * flick * (1 - .35 * dCold))) };
            var dbox = R(d.x + gx, d.y, d.w, d.h);
            c.DrawImage(im, new SKRect(0, k * fh, im.Width, (k + 1) * fh), dbox, p);
            if (d.place == "tens" && dLoad > 0) Fx.Sparks(c, new SKRect(dbox.Left, dbox.Top, dbox.Right + dbox.Width, dbox.Bottom), dbox.Bottom - dbox.Height * .15f, dLoad * .7, time, (int)d.x);
        }

        // pistons: up and down along their cylinder at one calm, steady pace
        foreach (var sd in m.sliders)
        {
            if (!img.TryGetValue(sd.img, out var im)) continue;
            float u = .5f + .5f * MathF.Sin(time * 3 + sd.phase);
            c.DrawImage(im, R(sd.x + sd.dx * u, sd.y + sd.dy * u, sd.w, sd.h), hq);
        }

        // floating balls: as many light up as the value says
        foreach (var bl in m.balls)
        {
            int lit = (int)Math.Round(Fill(bl.slot) * bl.count);
            if (!img.TryGetValue(bl.img + (bl.index < lit ? "on" : "off"), out var im)) continue;
            float bx = bl.still ? 0 : MathF.Sin(time * .7f + bl.index) * 4, by = bl.still ? 0 : -MathF.Sin(time * 1.3f + bl.index * 1.7f) * 3;
            using var red = Palette.RedFilter(bl.index < lit ? WarnK(bl.slot) : 0);
            using var bp = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true, ColorFilter = red };
            c.DrawImage(im, R(bl.x + bx, bl.y + by, bl.w, bl.h), bp);
        }

        // fan rotors
        foreach (var ro in m.rotors)
        {
            if (!img.TryGetValue(ro.img, out var im)) continue;
            // calm and steady: every rotor turns at the same slow pace, whatever the load (a pace that follows the
            // load made the blades jump each time the value changed)
            const float speed = 1.4f;
            var (rHot, rCold, rLoad) = Side(ro.cx);
            var cen = new SKPoint(ox + ro.cx * s, oy + ro.cy * s); var rr = R(ro.x, ro.y, ro.w, ro.h);
            c.Save(); c.Translate(cen.X, cen.Y); c.RotateDegrees(time * speed * 57.3f); c.Translate(-cen.X, -cen.Y);
            using var rp = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true, ColorFilter = Palette.RedFilter(rHot * .7) };
            c.DrawImage(im, rr, rp); c.Restore();
            var disc = new SKRect(cen.X - rr.Width * .42f, cen.Y - rr.Height * .42f, cen.X + rr.Width * .42f, cen.Y + rr.Height * .42f);
            if (rHot > 0) { Fx.HeatGlow(c, disc, rHot, time, (int)ro.cx); Fx.Haze(c, disc, rHot, time, (int)ro.cx); }
            if (rCold > 0) Fx.Frost(c, disc, rCold, time, (int)ro.cx, oval: true);
            if (m.hero == "flowmeter")
            {
                // depth for the flat flow wheel: a glass dome over it (dark edge, soft inner shadow, a window highlight)
                float rad = rr.Width * .5f;
                using (var dome = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cen.X - rad * .25f, cen.Y - rad * .3f), rad * 1.25f, new[] { new SKColor(255, 255, 255, 0), new SKColor(0, 0, 0, 30), new SKColor(0, 0, 0, 150) }, new[] { 0f, .55f, 1f }, SKShaderTileMode.Clamp) }) c.DrawCircle(cen, rad, dome);
                using (var hlF = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cen.X, cen.Y - rad * .85f), new SKPoint(cen.X, cen.Y - rad * .2f), new[] { new SKColor(255, 255, 255, 120), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) }) c.DrawOval(new SKRect(cen.X - rad * .62f, cen.Y - rad * .86f, cen.X + rad * .5f, cen.Y - rad * .2f), hlF);
                using (var dot = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.2f * s) }) c.DrawCircle(cen.X - rad * .45f, cen.Y - rad * .5f, 2.2f * s, dot);
            }
        }

        // moving parts of the path-traced designs (needles, wheels, mercury, horizon, flame, drive arm, LEDs, CRT picture)
        void Part(BPart p)
        {
            if (p.kind != "screen" && !img.TryGetValue(p.img, out _)) return;
            img.TryGetValue(p.img, out var im);
            int k = p.cx > m.w / 2 || (p.cx == 0 && p.x + p.w / 2 > m.w / 2) ? 1 : 0;
            float v = (float)Math.Clamp(Fill(p.slot), 0, 1), load = (float)Math.Clamp(Fill(k == 0 ? "cpu.load" : "gpu.load"), 0, 1);
            var dst = R(p.x, p.y, p.w, p.h); var cen = new SKPoint(ox + p.cx * s, oy + p.cy * s);
            void Turned(float deg, SKPaint? paint = null) { c.Save(); c.RotateDegrees(deg, cen.X, cen.Y); c.DrawImage(im!, dst, paint ?? hq); c.Restore(); }
            switch (p.kind)
            {
                case "spin": Turned(time * p.speed); break;
                case "turn":
                {
                    float jit = animate ? MathF.Sin(time * 23 + p.cx) * (.4f + 1.6f * load) : 0;
                    Turned(p.a0 + p.sweep * v + jit); break;
                }
                case "arc":
                {
                    float span = p.a1 + p.sweep * v;
                    using var pie = new SKPath(); var ov = new SKRect(cen.X - p.r * s, cen.Y - p.ry * s, cen.X + p.r * s, cen.Y + p.ry * s);
                    pie.MoveTo(cen); pie.ArcTo(ov, p.a0 - span, span, false); pie.Close();
                    c.Save(); c.ClipPath(pie, antialias: true); c.DrawImage(im!, dst, hq); c.Restore(); break;
                }
                case "sway":
                {
                    float bank = animate ? (8 + 28 * load) * MathF.Sin(time * .7f + k) : 0, pitch = animate ? (.03f + .1f * load) * MathF.Sin(time * .45f + 1 + k) * 60 * s : 0;
                    c.Save(); c.ClipPath(Oval(cen, p.r * s, p.ry * s), antialias: true);
                    c.Translate(0, pitch); Turned(bank); c.Restore(); break;
                }
                case "flame":
                {
                    float sc = .5f + .9f * v + (animate ? .08f * MathF.Sin(time * 13 + k) : 0);
                    var fr = new SKRect(dst.Left, dst.Bottom - dst.Height * sc, dst.Right, dst.Bottom);
                    using var fp = new SKPaint { FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Plus, ColorFilter = lumF };
                    c.DrawImage(im!, fr, fp); break;
                }
                case "seek":
                {
                    const float sp = 2.2f; float q = animate ? time * sp + k * 17 : 0, st0 = MathF.Floor(q), u = Math.Min(1, (q - st0) * 4);
                    float a = Glass.Rnd((int)st0 + k * 7919), b = Glass.Rnd((int)st0 - 1 + k * 7919), pos = b + (a - b) * (1 - (1 - u) * (1 - u));
                    // more load, wider seeks
                    Turned((pos - .5f) * (10 + 14 * load)); break;
                }
                case "blink":
                {
                    bool on = !animate || Glass.Rnd((int)(time * 12) + k * 101) < .3f + .6f * load;
                    if (!on) break;
                    using var lp = new SKPaint { FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Plus, ColorFilter = lumF };
                    c.DrawImage(im!, dst, lp); break;
                }
                case "screen": Screen(p, dst, k, v, load); break;
                default: c.DrawImage(im!, dst, hq); break;
            }
        }
        static SKPath Oval(SKPoint c0, float rx, float ry) { var o = new SKPath(); o.AddOval(new SKRect(c0.X - rx, c0.Y - ry, c0.X + rx, c0.Y + ry)); return o; }
        void Screen(BPart p, SKRect dst, int k, float v, float load)
        {
            // a small green-phosphor style CRT: label, temperature, load bar, scanlines and a rolling bar
            double? temp = k == 0 ? r.Cpu?.Temp : r.Gpu?.Temp;
            var col = k == 0 ? new SKColor(255, 214, 120) : new SKColor(110, 220, 255);
            var hot = Side(p.x + p.w / 2).Hot; if (hot > 0) col = Palette.Mix(col, new SKColor(255, 90, 60), hot);
            float w = dst.Width, h = dst.Height;
            using var clip = new SKPath(); clip.AddRoundRect(dst, 9 * s, 9 * s);
            c.Save(); c.ClipPath(clip, antialias: true);
            using (var bg = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(dst.MidX, dst.MidY), Math.Max(w, h) * .7f, new[] { new SKColor(10, 16, 12), new SKColor(2, 3, 3) }, SKShaderTileMode.Clamp) }) c.DrawRect(dst, bg);
            float flick = animate && Glass.Rnd((int)(time * 31) + k) < .03f ? .7f : 1;
            void Glowing(Action<SKPaint> draw)
            {
                using var g = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(150 * flick)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f * s), BlendMode = SKBlendMode.Plus };
                using var f = new SKPaint { IsAntialias = true, Color = col.WithAlpha((byte)(255 * flick)) };
                draw(g); draw(f);
            }
            string label = p.label.Length > 0 ? p.label : k == 0 ? "CPU" : "GPU", val = T0(temp) + "°";
            using var lf = new SKFont(Fonts.Orbitron, h * .1f); using var vf = new SKFont(Fonts.Orbitron, h * .3f);
            Glowing(pt => c.DrawText(label, dst.MidX - Ink.Measure(label, Fonts.Orbitron, h * .1f) / 2, dst.Top + h * .22f, lf, pt));
            Glowing(pt => c.DrawText(val, dst.MidX - Ink.Measure(val, Fonts.Orbitron, h * .3f) / 2, dst.Top + h * .63f, vf, pt));
            var box = new SKRect(dst.Left + w * .19f, dst.Top + h * .74f, dst.Right - w * .19f, dst.Top + h * .82f);
            Glowing(pt => { pt.Style = SKPaintStyle.Stroke; pt.StrokeWidth = 1.2f * s; c.DrawRect(box, pt); });
            float lv = animate ? load : .5f;
            Glowing(pt => c.DrawRect(new SKRect(box.Left + 1.5f * s, box.Top + 1.5f * s, box.Left + 1.5f * s + (box.Width - 3 * s) * (.05f + .95f * lv), box.Bottom - 1.5f * s), pt));
            using (var sl = new SKPaint { Color = new SKColor(0, 0, 0, 120), StrokeWidth = Math.Max(1, .7f * s) })
                for (float y = dst.Top; y < dst.Bottom; y += 1.6f * s) c.DrawLine(dst.Left, y, dst.Right, y, sl);
            if (animate) { float ry = dst.Top + (time * 30 * s) % (h + 16 * s) - 8 * s; using var rb = new SKPaint { Color = col.WithAlpha(22), BlendMode = SKBlendMode.Plus }; c.DrawRect(new SKRect(dst.Left, ry, dst.Right, ry + 5 * s), rb); }
            using (var vig = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(dst.MidX, dst.MidY), Math.Max(w, h) * .62f, new[] { SKColors.Transparent, SKColors.Transparent, new SKColor(0, 0, 0, 170) }, new[] { 0f, .7f, 1f }, SKShaderTileMode.Clamp) }) c.DrawRect(dst, vig);
            c.Restore();
        }
        foreach (var p in m.parts.Where(p => p.kind != "over")) Part(p);
        // heat and cold over the moving parts, once per side
        if (cfg != null)
            for (int k = 0; k < 2; k++)
            {
                var mine = m.parts.Where(p => p.kind is "spin" or "turn" or "arc" or "sway" && (p.cx > m.w / 2 ? 1 : 0) == k).ToList(); if (mine.Count == 0) continue;
                var u = mine.Select(p => R(p.x, p.y, p.w, p.h)).Aggregate(SKRect.Union);
                var (h, co, l) = Side(k == 0 ? m.w / 4 : m.w * .75f);
                Fx.HeatGlow(c, u, h * .7, time, k); Fx.Haze(c, u, h, time, k);
                if (co > 0) Fx.Frost(c, u, co, time, k, oval: true);
                if (mine.Any(p => p.kind == "spin" && p.speed >= 400)) Fx.Sparks(c, u, u.Bottom - u.Height * .2f, l * .7, time, k * 5 + 2);
            }

        // pulsing LED rings: a steady beat, stronger with the load
        foreach (var pu in m.pulses)
        {
            if (!img.TryGetValue(pu.img, out var im)) continue;
            float load = (float)Fill(pu.slot), beat = MathF.Pow(Math.Max(0, MathF.Sin(time * 5 + pu.x * .1f)), 6);
            var (uHot, _, uLoad) = Side(pu.x + pu.w / 2);
            using var redF = Palette.RedFilter(uHot); using var redL = redF != null && lumF != null ? SKColorFilter.CreateCompose(lumF, redF) : null;
            using var p = new SKPaint { FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Plus, ColorFilter = redL ?? redF ?? lumF, Color = SKColors.White.WithAlpha((byte)Math.Clamp(255 * (.4f + .6f * beat), 0, 255)) };
            var pr = R(pu.x, pu.y, pu.w, pu.h); c.DrawImage(im, pr, p);
            Fx.Shock(c, new SKPoint(pr.MidX, pr.MidY), pr.Width * .32f, uLoad, time, 5, Palette.Mix(ToneOf(pu.slot), Palette.Red, uHot));
        }

        foreach (var p in m.parts.Where(p => p.kind == "over")) Part(p);
        if (motion && HeroMotion.Heroes.Contains(hero)) { c.Save(); c.ClipRect(area); c.SaveLayer(area, null); new HeroMotion(c, ox, oy, s, time, Fill, r.Cpu?.Temp, r.Gpu?.Temp, surfaces, colours).Draw(hero); TopFade(); c.Restore(); c.Restore(); }
        c.Save(); c.ClipRect(area); Extras(); c.Restore();

        // glass highlights on top
        if (img.TryGetValue("glass", out var glass)) c.DrawImage(glass, art, plus);
        if (FootRings.TryGetValue(m.hero, out var fr)) { c.Save(); c.Translate(ox, oy); c.Scale(s); for (int i = 0; i < 2; i++) OrbitExtras.FloorRing(c, i == 0 ? fr.X0 : fr.X1, fr.Y, fr.Rx, i == 1, time, 1, "liquid"); c.Restore(); }

        // hub plates: a dark round plate with a coloured rim behind the value in the middle of a dial or fan
        foreach (var hb in m.hubs)
        {
            var cen = new SKPoint(ox + hb.cx * s, oy + hb.cy * s); float hbr = hb.r * s; var col = Colour(hb.color);
            using (var sh = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3 * s) }) c.DrawCircle(cen.X, cen.Y + 1.5f * s, hbr + 1.5f * s, sh);
            using (var fp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cen.X, cen.Y - hbr * .3f), hbr * 1.3f, new[] { new SKColor(0x26, 0x2B, 0x34), new SKColor(0x0B, 0x0D, 0x12) }, SKShaderTileMode.Clamp) }) c.DrawCircle(cen, hbr, fp);
            using (var gl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4 * s, Color = col.WithAlpha(70), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f * s), BlendMode = SKBlendMode.Plus }) c.DrawCircle(cen, hbr - 1 * s, gl);
            using (var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2 * s, Color = col }) c.DrawCircle(cen, hbr - 1 * s, rim);
        }

        // glass standing on a glossy floor: the liquid mirrored softly under the glass and a dark contact shadow
        if (m.hero is "ice" or "cydrum" or "cyetched" or "cyfluted" or "cynested")
            foreach (var sl in m.slots.Take(2))
            {
                bool gpuSide = sl.x + sl.w / 2 > m.w / 2; var lc = Fx.HeatColour(gpuSide ? r.Gpu?.Temp : r.Cpu?.Temp, cfg, gpuSide ? 1 : 0);
                float fx = ox + (sl.x + sl.w / 2) * s, fy = oy + (sl.y + sl.h + 10) * s;
                float rw = sl.w * .7f * s, rh = m.hero == "hexprism" ? 0 : Math.Min(26 * s, sl.h * .2f * s);
                if (rh > 0) using (var refl = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(0, fy - 4 * s), new SKPoint(0, fy - 4 * s + rh), new[] { lc.WithAlpha(95), lc.WithAlpha(0) }, null, SKShaderTileMode.Clamp), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4 * s) })
                    c.DrawRoundRect(new SKRect(fx - rw / 2, fy - 4 * s, fx + rw / 2, fy - 4 * s + rh), 6 * s, 6 * s, refl);
                using (var ct = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 170), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f * s) })
                    c.DrawOval(new SKRect(fx - sl.w * .5f * s, fy - 7 * s, fx + sl.w * .5f * s, fy - 3 * s), ct);
                // a liquid-metal floor ring under the real glass cylinders
                if (m.hero is "ice" or "cynested" or "cyetched" or "cyfluted")
                {
                    float ry0 = oy + (sl.y + sl.h + (m.hero == "ice" ? -2 : 4)) * s, rxw = sl.w * (m.hero switch { "ice" => .6f, "hexprism" => .5f, _ => .74f }) * s;
                    OrbitExtras.FloorRing(c, fx, ry0, rxw, gpuSide, time, s, "liquid");
                }
            }

        // the comet of Chrome Spheres round the real glass cylinders
        if (animate && cfg is not { FxOrbits: false } && m.hero is "ice" or "cynested" or "cyetched" or "cyfluted" or "cydrum")
            foreach (var sl in m.slots.Take(2))
            {
                bool gpuSide = sl.x + sl.w / 2 > m.w / 2; var lc = Fx.HeatColour(gpuSide ? r.Gpu?.Temp : r.Cpu?.Temp, cfg, gpuSide ? 1 : 0);
                float ccx = ox + (sl.x + sl.w / 2) * s, ccy = oy + (sl.y + sl.h * .55f) * s;
                c.Save(); c.Translate(ccx, ccy); c.Scale(s); c.Translate(-ccx, -ccy);
                Lux.Comet(c, ccx, ccy, sl.w * .82f, 22, gpuSide ? 1 : 0, lc, false, time); Lux.Comet(c, ccx, ccy, sl.w * .82f, 22, gpuSide ? 1 : 0, lc, true, time);
                c.Restore();
            }

        }

        // texts: sized for the hero, never below the readable minimum; texts in one row never collide
        s = sFull; ox = oxFull; oy = oyFull;
        var items = m.texts.Select(tx =>
        {
            string text = Live(tx.text);
            SKTypeface tf = tx.font.StartsWith("Space") ? Fonts.NumberBold : tx.weight >= 700 ? Fonts.LabelBold : Fonts.Label;
            float size = Math.Max(tx.size * s, tx.size >= 20 ? 14 : minText);
            Align al = tx.anchor == "middle" ? Align.Center : tx.anchor == "end" ? Align.Right : Align.Left;
            float maxW = tx.size < 20 ? (tx.anchor == "middle" ? Math.Min(170, m.w * .48f) : 300) * s : 0;
            if (tx.text.Contains('·')) maxW = (m.w - 20) * s;
            double wk = tx.halo ? 0 : tx.text switch { "62°" => WarnK("cpu.temp"), "71°" => WarnK("gpu.temp"), "47%" or "Load 47 %" or "CPU · Load 47 %" => WarnK("cpu.load"), "88%" or "Load 88 %" or "GPU · Load 88 %" => WarnK("gpu.load"), _ => 0 };
            return new TextItem { Text = text, X = ox + tx.x * s, Y = oy + tx.y * s, Tf = tf, Size = size, Al = al, Col = Palette.Warned(Colour(tx.fill), wk), Halo = tx.halo || (tx.size >= 20 && tx.text.Contains('°')) || (tx.size < 14 && tx.y > m.h * .85f), Glow = tx.glow, MaxW = maxW };
        }).ToList();
        for (int i = 0; i < items.Count; i++)
            for (int j = 0; j < items.Count; j++)
            {
                if (i == j) continue; var a = items[i]; var o = items[j];
                if (Math.Abs(a.Y - o.Y) > Math.Max(a.Size, o.Size) * .8f || a.X >= o.X) continue;
                // a is left of o: a may reach up to o's left edge
                if (a.Right > o.Left - 3)
                {
                    if (a.Al == Align.Center && o.Al == Align.Center) { float gap = o.X - a.X - 3; a.MaxW = a.MaxW > 0 ? Math.Min(a.MaxW, gap) : gap; o.MaxW = o.MaxW > 0 ? Math.Min(o.MaxW, gap) : gap; }
                    else if (a.Al == Align.Left) { float w = o.Left - 3 - a.X; a.MaxW = a.MaxW > 0 ? Math.Min(a.MaxW, w) : w; }
                    else { float w = Math.Max(10, a.Right - (o.Left - 3)); float nw = a.Width - w; a.MaxW = a.MaxW > 0 ? Math.Min(a.MaxW, nw) : nw; }
                }
            }
        // never wider than the hero itself (a long CPU name on a large hero); a short value that reaches past the
        // edge (a temperature placed close to the right side) slides back inside instead of being cut
        float hl = ox, hr = ox + m.w * s;
        foreach (var it in items)
        {
            float full = Ink.Measure(it.Text, it.Tf, it.Size);
            if (it.Text.Length <= 6 && full <= hr - hl - 4)
            {
                float l = it.Al == Align.Left ? it.X : it.Al == Align.Center ? it.X - full / 2 : it.X - full;
                if (l + full > hr - 2) it.X -= l + full - (hr - 2); else if (l < hl + 2) it.X += hl + 2 - l;
                continue;
            }
            float room = it.Al == Align.Center ? 2 * Math.Min(it.X - hl, hr - it.X) - 4 : it.Al == Align.Left ? hr - it.X - 2 : it.X - hl - 2;
            if (room > 0 && it.Width > room) it.MaxW = it.MaxW > 0 ? Math.Min(it.MaxW, room) : room;
        }
        // values side by side in one row (temperatures, percentages, centred under each column) share one size: the
        // biggest that every one of them still fits at, never bigger than the biggest the model gives
        foreach (var row in items.Where(i => i.Al == Align.Center && i.Text.Length <= 6 && i.Text.Any(char.IsDigit) && i.Size >= 16).GroupBy(i => MathF.Round(i.Y / (6 * s))).Where(g => g.Count() > 1))
        {
            var r = row.OrderBy(i => i.X).ToList(); float size = r.Max(i => i.Size);
            for (int q = 0; q < r.Count; q++)
            {
                float gap = float.MaxValue;
                if (q > 0) gap = Math.Min(gap, r[q].X - r[q - 1].X);
                if (q < r.Count - 1) gap = Math.Min(gap, r[q + 1].X - r[q].X);
                float room = Math.Min(gap - 6 * s, r[q].MaxW > 0 ? Math.Max(r[q].MaxW, Ink.Measure(r[q].Text, r[q].Tf, r[q].Size)) : float.MaxValue);
                size = Math.Min(size, r[q].Size * room / Math.Max(1, Ink.Measure(r[q].Text, r[q].Tf, r[q].Size)));
            }
            if (size < r.Min(i => i.Size) * .8f) continue; // too tight to share a size: each keeps its own fit, as before
            foreach (var i in r) { i.Size = size; i.MaxW = 0; }
        }
        // the hardware names on the floor line get a soft dark plate, so they read over glass and stands
        foreach (var it in items.Where(i => i.Size < 15 * Math.Max(s, .5f) && i.Y > oy + m.h * .85f * s && i.Text.Length > 6))
        {
            float w = Math.Min(Ink.Measure(it.Text, it.Tf, it.Size), it.MaxW > 0 ? it.MaxW : float.MaxValue), l = it.Al == Align.Center ? it.X - w / 2 : it.Al == Align.Left ? it.X : it.X - w;
            using var bp = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, it.Size * .35f) };
            c.DrawRoundRect(new SKRect(l - it.Size * .5f, it.Y - it.Size * .95f, l + w + it.Size * .5f, it.Y + it.Size * .35f), it.Size * .5f, it.Size * .5f, bp);
        }
        foreach (var it in items.Where(i => i.MaxW <= 0 || i.MaxW >= Ink.Measure(i.Text.Length > 2 ? i.Text[..2] + "…" : i.Text, i.Tf, i.Size))) ink.Text(it.Text, it.X, it.Y, it.Tf, it.Size, it.Col, it.Al, halo: it.Halo, maxWidth: Math.Max(it.MaxW, 0), glow: it.Glow);
        return true;
    }
}

/// <summary>The lower part of the real-3D designs: baked glass tubes, vials, fans and reservoirs with live liquid.</summary>
internal sealed class Parts3D
{
    private readonly SKCanvas c; private readonly float t;
    public Parts3D(SKCanvas canvas, float time) { c = canvas; t = time; }
    /// <summary>See-through sidebar: the black around the added glass pictures stays clear.</summary>
    public bool Clear { get; init; }

    private static void Slice3H(SKCanvas c, SKImage im, float sc, float leftSrc, float rightSrc, SKRect dst, float k, SKPaint p)
    {
        // horizontal three-slice: [0,leftSrc] and [rightSrc,w] keep their size (times k), the middle stretches
        float W = im.Width / sc;
        float lw = leftSrc * k, rw = (W - rightSrc) * k;
        if (lw + rw > dst.Width * .8f) { float f = dst.Width * .8f / (lw + rw); lw *= f; rw *= f; }
        c.DrawImage(im, new SKRect(0, 0, leftSrc * sc, im.Height), new SKRect(dst.Left, dst.Top, dst.Left + lw, dst.Bottom), p);
        c.DrawImage(im, new SKRect(leftSrc * sc, 0, rightSrc * sc, im.Height), new SKRect(dst.Left + lw, dst.Top, dst.Right - rw, dst.Bottom), p);
        c.DrawImage(im, new SKRect(rightSrc * sc, 0, im.Width, im.Height), new SKRect(dst.Right - rw, dst.Top, dst.Right, dst.Bottom), p);
    }
    private static void Slice3V(SKCanvas c, SKImage im, float sc, float topSrc, float botSrc, SKRect dst, float k, SKPaint p)
    {
        float H = im.Height / sc, th = topSrc * k, bh = (H - botSrc) * k;
        if (th + bh > dst.Height) { float f = dst.Height / (th + bh); th *= f; bh *= f; }
        c.DrawImage(im, new SKRect(0, 0, im.Width, topSrc * sc), new SKRect(dst.Left, dst.Top, dst.Right, dst.Top + th), p);
        c.DrawImage(im, new SKRect(0, topSrc * sc, im.Width, botSrc * sc), new SKRect(dst.Left, dst.Top + th, dst.Right, dst.Bottom - bh), p);
        c.DrawImage(im, new SKRect(0, botSrc * sc, im.Width, im.Height), new SKRect(dst.Left, dst.Bottom - bh, dst.Right, dst.Bottom), p);
    }

    private static SKPaint LiquidPaint(SKColor col, float a, float b, bool vertical) => new()
    {
        IsAntialias = true,
        Shader = SKShader.CreateLinearGradient(vertical ? new SKPoint(0, a) : new SKPoint(a, 0), vertical ? new SKPoint(0, b) : new SKPoint(b, 0),
            new[] { Glass.Shade(col, -.55f), Glass.Shade(col, -.1f), Glass.Shade(col, .32f), col, Glass.Shade(col, -.62f) }, new[] { 0f, .2f, .4f, .65f, 1f }, SKShaderTileMode.Clamp),
    };

    /// <summary>A lying glass tube from x to x+w, h high, with liquid filled from the left.</summary>
    public bool Tube(float x, float y, float w, float h, float pct, SKColor col, float flow)
    {
        var set = Baked.Parts(); if (set == null || !set.Value.Img.ContainsKey("tube_glass")) return false;
        var (m, img) = set.Value; var tb = m.tube;
        float rad = h / 2, k = rad / tb.r, cy = y + h / 2;
        var dst = new SKRect(x - tb.x0 * k, cy - tb.cy * k, x + w + (tb.w - tb.x1) * k, cy + (tb.h - tb.cy) * k);
        float lr = rad * .76f, lx = x + rad, len = Math.Max(0, (w - 2 * rad)) * Math.Clamp(pct, 0, 1);
        if (len > .5f)
        {
            var lrect = new SKRect(lx - lr * .4f, cy - lr, lx + len + lr * .4f, cy + lr);
            using (var glow = new SKPaint { IsAntialias = true, Color = col.WithAlpha(70), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4), BlendMode = SKBlendMode.Plus }) c.DrawRoundRect(lrect, lr, lr, glow);
            using (var lp = LiquidPaint(col, cy - lr, cy + lr, true)) c.DrawRoundRect(lrect, lr, lr, lp);
            using (var hl = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 70) }) c.DrawRoundRect(new SKRect(lrect.Left + lr, cy - lr * .55f, lrect.Right - lr, cy - lr * .3f), lr * .12f, lr * .12f, hl);
            if (flow > 0)
            {
                using var dp = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 120) };
                for (float dx = (t * flow * 1.6f) % 14; dx < len; dx += 14) c.DrawCircle(lx + dx, cy + MathF.Sin(dx * .3f + t) * lr * .3f, Math.Max(.8f, lr * .16f), dp);
            }
        }
        using var plus = new SKPaint { FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Plus, ColorFilter = Clear ? Palette.LumCoverage() : null };
        using var hq = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
        float capL = tb.x0 + tb.cap * 2.4f, capR = tb.x1 - tb.cap * 2.4f;
        Slice3H(c, img["tube_glass"], m.scale, capL, capR, dst, k, plus);
        Slice3H(c, img["tube_metal"], m.scale, capL, capR, dst, k, hq);
        return true;
    }

    /// <summary>A standing glass vial (CPU core), filled from the bottom.</summary>
    public bool Vial(float x, float y, float w, float h, float pct, SKColor col)
    {
        var set = Baked.Parts(); if (set == null || !set.Value.Img.ContainsKey("vial_glass")) return false;
        var (m, img) = set.Value; var v = m.vial;
        float cx = x + w / 2; w = Math.Min(w, 18); x = cx - w / 2;
        float k = (w / 2) / v.r;
        var dst = new SKRect(cx - v.cx * k, y - v.top * k, cx + (v.w - v.cx) * k, y + h + (v.h - v.bottom) * k);
        float lr = w / 2 * .7f, lh = Math.Max(0, (h - w * .3f)) * Math.Clamp(pct, 0, 1);
        if (lh > .5f)
        {
            var lrect = new SKRect(cx - lr, y + h - w * .15f - lh - lr * .2f, cx + lr, y + h - w * .15f);
            using var lp = LiquidPaint(col, cx - lr, cx + lr, false);
            c.DrawRoundRect(lrect, lr, Math.Min(lr, lrect.Height / 2), lp);
            using var top = new SKPaint { IsAntialias = true, Color = Glass.Shade(col, .45f) };
            c.DrawOval(new SKPoint(cx, lrect.Top + lr * .35f), new SKSize(lr * .9f, lr * .28f), top);
        }
        using var plus = new SKPaint { FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Plus, ColorFilter = Clear ? Palette.LumCoverage() : null };
        Slice3V(c, img["vial_glass"], m.scale, v.top + v.r, v.bottom - v.r, dst, k, plus);
        return true;
    }

    /// <summary>An RGB fan at (cx, cy) with radius r. The LED ring takes the colour, the rotor turns with the rpm.</summary>
    public bool Fan(float cx, float cy, float r, double rpm, SKColor col)
    {
        var set = Baked.Parts(); if (set == null || !set.Value.Img.ContainsKey("fan_frame")) return false;
        var (m, img) = set.Value; var f = m.fan;
        float k = r / f.r; var dst = new SKRect(cx - f.cx * k, cy - f.cy * k, cx + (f.w - f.cx) * k, cy + (f.h - f.cy) * k);
        using var hq = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true };
        c.DrawImage(img["fan_frame"], dst, hq);
        c.Save(); c.Translate(cx, cy); c.RotateDegrees(rpm > 0 ? (float)(t * 2.2 * 57.3) : 20); c.Translate(-cx, -cy); // one calm, steady pace (a pace from the rpm jumped with every reading); a stopped fan stands still
        c.DrawImage(img["fan_rotor"], dst, hq); c.Restore();
        using var ring = new SKPaint { FilterQuality = SKFilterQuality.High, BlendMode = SKBlendMode.Plus, ColorFilter = Clear ? SKColorFilter.CreateCompose(Palette.LumCoverage(), SKColorFilter.CreateBlendMode(col, SKBlendMode.Modulate)) : SKColorFilter.CreateBlendMode(col, SKBlendMode.Modulate) };
        c.DrawImage(img["fan_ring"], dst, ring);
        using var glow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.5f, Color = col.WithAlpha(rpm > 0 ? (byte)70 : (byte)25), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3), BlendMode = SKBlendMode.Plus };
        c.DrawCircle(cx, cy, r * .98f, glow);
        return true;
    }

    /// <summary>A small glass reservoir (drive), w wide, h high, filled from the bottom.</summary>
    public bool Reservoir(float x, float y, float w, float h, float pct, SKColor col)
    {
        // drawn live: a chrome base with a light ring, a clear glass, liquid that follows the round bottom, a chrome cap
        float cx = x + w / 2, R = w * .42f, ey = .28f, gt = y + 9, gb = y + h - 13;
        if (gb - gt < 16) return false;
        static SKShader Chrome(float x0, float x1, byte a = 255) => SKShader.CreateLinearGradient(new SKPoint(x0, 0), new SKPoint(x1, 0),
            new[] { new SKColor(0x2A, 0x2E, 0x36, a), new SKColor(0xD8, 0xDE, 0xE8, a), new SKColor(0x58, 0x5E, 0x6A, a), new SKColor(0x14, 0x16, 0x1A, a), new SKColor(0xA8, 0xB0, 0xBC, a), new SKColor(0x34, 0x38, 0x40, a) }, null, SKShaderTileMode.Clamp);
        void Disc(float yTop, float yBot, float rx, byte topA)
        {
            float ry = rx * ey;
            using var side = new SKPath(); side.AddOval(new SKRect(cx - rx, yBot - ry, cx + rx, yBot + ry)); side.AddRect(new SKRect(cx - rx, yTop, cx + rx, yBot));
            using (var sp = new SKPaint { IsAntialias = true, Shader = Chrome(cx - rx, cx + rx) }) c.DrawPath(side, sp);
            using (var tp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - rx, 0), new SKPoint(cx + rx, 0), new[] { new SKColor(0x50, 0x56, 0x62, topA), new SKColor(0x9A, 0xA2, 0xB0, topA), new SKColor(0x3A, 0x3E, 0x48, topA) }, null, SKShaderTileMode.Clamp) })
                c.DrawOval(new SKRect(cx - rx, yTop - ry, cx + rx, yTop + ry), tp);
            using var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = new SKColor(255, 255, 255, 70) };
            c.DrawOval(new SKRect(cx - rx, yTop - ry, cx + rx, yTop + ry), rim);
        }
        // shadow and base: two chrome discs
        using (var sh = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) })
            c.DrawOval(new SKRect(cx - R - 8, y + h - 4, cx + R + 8, y + h + 3), sh);
        Disc(y + h - 8, y + h - 3, R + 6, 255);
        Disc(gb - 1, y + h - 8, R + 3.5f, 255);
        // the light ring on the base, right round the foot of the glass
        using (var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = col.WithAlpha(200), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 1.6f), BlendMode = SKBlendMode.Plus })
            c.DrawOval(new SKRect(cx - R - 2, gb - 1 - (R + 2) * ey, cx + R + 2, gb - 1 + (R + 2) * ey), ring);
        // the back of the glass
        float ry = R * ey;
        using (var back = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 10) }) c.DrawRect(cx - R, gt, 2 * R, gb - gt, back);
        using (var bw = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f, Color = new SKColor(255, 255, 255, 45) })
            c.DrawArc(new SKRect(cx - R, gb - ry, cx + R, gb + ry), 180, 180, false, bw);
        // the liquid: follows the round bottom, darker in the depth, a bright surface with a meniscus
        float ri = R - 2, bot = gb - 1.5f, top = gt + 6, lvl = bot - (bot - top) * Math.Clamp(pct, 0, 1), rr = ri * ey;
        if (pct > .005f)
        {
            using var liq = new SKPath(); liq.AddRect(new SKRect(cx - ri, lvl, cx + ri, bot)); liq.AddOval(new SKRect(cx - ri, bot - rr, cx + ri, bot + rr));
            using (var lp = LiquidPaint(col, cx - ri, cx + ri, false)) c.DrawPath(liq, lp);
            c.Save(); c.ClipPath(liq, antialias: true);
            using (var dp = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(0, lvl), new SKPoint(0, bot + rr), new[] { new SKColor(255, 255, 255, 30), new SKColor(0, 0, 0, 0), new SKColor(0, 0, 0, 110) }, null, SKShaderTileMode.Clamp) })
                c.DrawRect(cx - ri, lvl, 2 * ri, bot + rr - lvl, dp);
            // caustics near the bottom
            using (var cp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .7f, Color = Glass.Shade(col, .8f).WithAlpha(80), BlendMode = SKBlendMode.Screen })
                for (int q = 0; q < 5; q++)
                {
                    float qx = cx + ri * (Glass.Rnd(q * 7 + (int)x) * 1.6f - .8f) + 1.5f * MathF.Sin(t * 1.3f + q), qy = bot - 2 - Math.Min(bot - lvl, 12) * Glass.Rnd(q * 3 + (int)x), qr = 2.2f + 1.2f * MathF.Sin(t * 1.6f + q);
                    c.DrawArc(new SKRect(qx - qr, qy - qr * .5f, qx + qr, qy + qr * .5f), (t * 40 + q * 70) % 360, 130, false, cp);
                }
            // small soft bubbles
            using (var bp = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 110) })
                for (int i = 0; i < 4; i++)
                {
                    float u = (t * (.18f + Glass.Rnd(i + (int)x) * .15f) + Glass.Rnd(i * 3 + (int)x)) % 1f, by = bot - 2 - u * (bot - lvl - 3);
                    if (by < lvl + 2) continue;
                    c.DrawCircle(cx + (Glass.Rnd(i * 7 + (int)x) - .5f) * ri * 1.3f + .8f * MathF.Sin(t * 3 + i), by, .7f + Glass.Rnd(i * 5) * .7f, bp);
                }
            c.Restore();
            // the surface: a slightly moving ellipse, lighter, with a bright rim at the front
            float tilt = .9f * MathF.Sin(t * 1.7f + x * .1f);
            using var surf = new SKPath(); surf.AddOval(new SKRect(cx - ri, lvl - rr, cx + ri, lvl + rr));
            c.Save(); c.Translate(cx, lvl); c.Skew(0, tilt / ri); c.Translate(-cx, -lvl);
            using (var sp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - ri, 0), new SKPoint(cx + ri, 0), new[] { Glass.Shade(col, .25f), Glass.Shade(col, .6f), Glass.Shade(col, .2f) }, null, SKShaderTileMode.Clamp) })
                c.DrawPath(surf, sp);
            using (var mp = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .9f, Color = new SKColor(255, 255, 255, 150) })
                c.DrawArc(new SKRect(cx - ri, lvl - rr, cx + ri, lvl + rr), 10, 160, false, mp);
            c.Restore();
        }
        // the front of the glass: soft reflections, edges, rims
        using (var hl = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(cx - R * .72f, 0), new SKPoint(cx - R * .38f, 0), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 95), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) })
            c.DrawRect(cx - R * .72f, gt + 2, R * .34f, gb - gt - 2, hl);
        using (var hr = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(cx + R * .5f, 0), new SKPoint(cx + R * .72f, 0), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 45), new SKColor(255, 255, 255, 0) }, null, SKShaderTileMode.Clamp) })
            c.DrawRect(cx + R * .5f, gt + 2, R * .22f, gb - gt - 2, hr);
        using (var ed = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 110) })
        {
            c.DrawLine(cx - R, gt, cx - R, gb, ed); ed.Color = new SKColor(255, 255, 255, 70); c.DrawLine(cx + R, gt, cx + R, gb, ed);
            ed.Color = new SKColor(255, 255, 255, 90); c.DrawArc(new SKRect(cx - R, gb - ry, cx + R, gb + ry), 0, 180, false, ed);
        }
        // the cap: a chrome disc as wide as the glass, a small fitting on top
        Disc(gt - 4, gt + 1.5f, R + 1.5f, 255);
        using (var fp = new SKPaint { IsAntialias = true, Shader = Chrome(cx - 3.5f, cx + 3.5f) }) c.DrawRect(cx - 3.5f, gt - 4 - (R + 1.5f) * ey * .2f - 3.5f, 7, 4, fp);
        using (var ft = new SKPaint { IsAntialias = true, Color = new SKColor(0xC8, 0xCE, 0xD8) }) c.DrawOval(new SKRect(cx - 3.5f, gt - 4 - (R + 1.5f) * ey * .2f - 5, cx + 3.5f, gt - 4 - (R + 1.5f) * ey * .2f - 2), ft);
        return true;
    }
}
