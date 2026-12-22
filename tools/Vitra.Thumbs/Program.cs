using System.Reflection;
using System.Text.Json;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// Writes the shipped design previews (src/Vitra.App/Assets/Thumbs) and checks them.
//   Vitra.Thumbs write   : draws every preview with the standard settings and writes it with the manifest
//   Vitra.Thumbs check   : the shipped previews still match their designs, and every setting listed as
//                          ignored really changes no preview (each on its own and all together);
//                          the website gallery (docs/) lists every design with its current preview
//   Vitra.Thumbs site    : writes the website gallery: docs/designs.json and docs/thumbs/*.webp
string root = FindRoot();
string folder = Path.Combine(root, "src", "Vitra.App", "Assets", "Thumbs");
using SKImage logo = SKImage.FromEncodedData(Path.Combine(root, "src", "Vitra.App", "Assets", "nemesis-256.png"));
string mode = args.FirstOrDefault() ?? "check";

Dictionary<string, string> Hashes(VitraSettings settings, Dictionary<string, SKImage>? keep = null)
{
    var result = new Dictionary<string, string>();
    foreach (var d in Designs.All)
    {
        var image = DesignThumbs.Render(d, settings, logo);
        result[d.Id] = DesignThumbs.PixelHash(image);
        if (keep != null) keep[d.Id] = image; else image.Dispose();
    }
    return result;
}

var standard = new VitraSettings();
if (mode == "write")
{
    Directory.CreateDirectory(folder);
    foreach (var f in Directory.GetFiles(folder)) File.Delete(f);
    var images = new Dictionary<string, SKImage>();
    var hashes = Hashes(standard, images);
    long bytes = 0;
    foreach (var (id, image) in images)
    {
        using var data = image.Encode(SKEncodedImageFormat.Webp, 96);
        File.WriteAllBytes(Path.Combine(folder, id + ".webp"), data.ToArray());
        bytes += data.Size; image.Dispose();
    }
    var manifest = new ShippedThumbs { Fingerprint = DesignThumbs.Fingerprint(standard), Pixels = hashes };
    File.WriteAllText(Path.Combine(folder, "manifest.json"), JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"wrote {images.Count} previews, {bytes / 1048576.0:F1} MB, fingerprint {manifest.Fingerprint}");
    return 0;
}

string siteDir = Path.Combine(root, "docs");
// the website opens with NemeSIS Crystal, its newest design first; the other groups follow in the order of the settings
string SiteJson() => JsonSerializer.Serialize(Designs.All.Where(d => d.IsCrystal()).Reverse()
    .Concat(Designs.GroupOrder.Where(g => g != Designs.Crystal).SelectMany(g => Designs.All.Where(d => d.Group() == g)))
    .Select(d => new { id = d.Id, name = d.Name, group = d.Group() }), new JsonSerializerOptions { WriteIndented = true }) + "\n";
if (mode == "site")
{
    string thumbs = Path.Combine(siteDir, "thumbs");
    Directory.CreateDirectory(thumbs);
    foreach (var f in Directory.GetFiles(thumbs)) File.Delete(f);
    foreach (var d in Designs.All) File.Copy(Path.Combine(folder, d.Id + ".webp"), Path.Combine(thumbs, d.Id + ".webp"));
    File.WriteAllText(Path.Combine(siteDir, "designs.json"), SiteJson());
    Console.WriteLine($"website gallery: {Designs.All.Count} designs in {Designs.GroupOrder.Length} groups");
    return 0;
}

if (mode == "probe")
{
    // which other settings change previews? (to decide what may be ignored)
    var baseline = Hashes(standard);
    foreach (string name in args.Skip(1))
    {
        var p = typeof(VitraSettings).GetProperty(name)!;
        foreach (object v in name == nameof(VitraSettings.AnimationTempo) ? new object[] { "slowest", "normal", "fast" } : new[] { Other(p, p.GetValue(standard)) })
        {
            var one = new VitraSettings(); p.SetValue(one, v);
            int changed = Hashes(one).Count(x => x.Value != baseline[x.Key]);
            Console.WriteLine($"{name} = {JsonSerializer.Serialize(v)}: {changed} previews change");
        }
    }
    return 0;
}

int problems = 0;
var shipped = JsonSerializer.Deserialize<ShippedThumbs>(File.ReadAllText(Path.Combine(folder, "manifest.json")))!;
var now = Hashes(standard);
if (shipped.Fingerprint != DesignThumbs.Fingerprint(standard)) { Console.WriteLine("standard settings changed: run 'write'"); problems++; }
foreach (var (id, hash) in now)
{
    if (!shipped.Pixels.TryGetValue(id, out var old)) { Console.WriteLine($"missing preview: {id}"); problems++; }
    else if (old != hash) { Console.WriteLine($"outdated preview: {id}"); problems++; }
    if (!File.Exists(Path.Combine(folder, id + ".webp"))) { Console.WriteLine($"missing file: {id}.webp"); problems++; }
}
foreach (var id in shipped.Pixels.Keys.Except(now.Keys)) { Console.WriteLine($"preview of a removed design: {id}"); problems++; }
// the shipped picture looks like the live one (webp is lossy; the error must stay invisible)
double worst = 99; string worstId = "";
foreach (var d in Designs.All)
{
    string file = Path.Combine(folder, d.Id + ".webp");
    if (!File.Exists(file)) continue;
    using var live = DesignThumbs.Render(d, standard, logo);
    using var a = SKBitmap.FromImage(live);
    using var b = SKBitmap.Decode(file);
    if (b == null || b.Width != a.Width || b.Height != a.Height) { Console.WriteLine($"wrong size: {d.Id}"); problems++; continue; }
    var pa = a.GetPixelSpan(); var pb = b.Copy(a.ColorType)!.GetPixelSpan();
    double se = 0; for (int i = 0; i < pa.Length; i++) { if (i % 4 == 3) continue; double e = pa[i] - pb[i]; se += e * e; }
    double psnr = 10 * Math.Log10(255.0 * 255 / Math.Max(1e-9, se / (pa.Length * .75)));
    if (psnr < worst) { worst = psnr; worstId = d.Id; }
    if (psnr < 30) { Console.WriteLine($"shipped picture too far from live ({psnr:F1} dB): {d.Id}"); problems++; }
}
Console.WriteLine($"shipped vs live: worst {worst:F1} dB ({worstId})");
// drawn twice the same?
var again = Hashes(standard);
foreach (var (id, hash) in now) if (again[id] != hash) { Console.WriteLine($"not repeatable: {id}"); problems++; }

// every ignored setting, changed on its own and all at once, must leave every preview alone
var all = new VitraSettings();
foreach (string name in DesignThumbs.Ignored)
{
    var p = typeof(VitraSettings).GetProperty(name)!;
    p.SetValue(all, Others(p, p.GetValue(all)).First());
    foreach (object other in Others(p, p.GetValue(standard)))
    {
        var one = new VitraSettings();
        p.SetValue(one, other);
        if (DesignThumbs.Fingerprint(one) != shipped.Fingerprint) { Console.WriteLine($"{name}: changes the fingerprint"); problems++; }
        var h = Hashes(one);
        var changed = h.Where(x => x.Value != now[x.Key]).Select(x => x.Key).ToList();
        Console.WriteLine($"{name} = {JsonSerializer.Serialize(other)}: {(changed.Count == 0 ? "no preview changes" : $"{changed.Count} previews change, e.g. {changed[0]}")}");
        problems += changed.Count;
    }
}
var hAll = Hashes(all);
int allChanged = hAll.Count(x => x.Value != now[x.Key]);
Console.WriteLine($"all ignored settings together: {(allChanged == 0 ? "no preview changes" : $"{allChanged} previews change")}");
problems += allChanged;
// sensor switches saved with their default value
var seeded = new VitraSettings();
foreach (var k in new[] { "cpu.temp", "cpu.load", "gpu.temp", "gpu.load", "ram", "net.dl", "net.up", "drive.c", "igpu.load", "board.board" }) seeded.Sensors[k] = SensorCatalog.DefaultOn(k);
if (DesignThumbs.Fingerprint(seeded) != shipped.Fingerprint) { Console.WriteLine("default sensor switches change the fingerprint"); problems++; }
int seededChanged = Hashes(seeded).Count(x => x.Value != now[x.Key]);
Console.WriteLine($"default sensor switches written out: {(seededChanged == 0 ? "no preview changes" : $"{seededChanged} previews change")}");
problems += seededChanged;
// a setting that counts must change the fingerprint
var colour = new VitraSettings { Colourful = !standard.Colourful };
if (DesignThumbs.Fingerprint(colour) == shipped.Fingerprint) { Console.WriteLine("Colourful does not change the fingerprint"); problems++; }
// the website gallery shows every design with its current preview
string siteList = Path.Combine(siteDir, "designs.json");
if (File.Exists(siteList))
{
    int stale = File.ReadAllText(siteList) == SiteJson() ? 0 : 1;
    foreach (var d in Designs.All)
    {
        string web = Path.Combine(siteDir, "thumbs", d.Id + ".webp");
        if (!File.Exists(web) || !File.ReadAllBytes(web).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(folder, d.Id + ".webp")))) stale++;
    }
    int extra = Directory.GetFiles(Path.Combine(siteDir, "thumbs")).Count(f => Designs.All.All(d => d.Id + ".webp" != Path.GetFileName(f)));
    Console.WriteLine($"website gallery: {(stale + extra == 0 ? "up to date" : $"{stale + extra} out of date: run 'site'")}");
    problems += stale + extra;
}
Console.WriteLine($"Thumbs: {Designs.All.Count} designs, {problems} problems");
return problems == 0 ? 0 : 1;

// every value a setting can sensibly take for the check: both directions for numbers, every speed
static IEnumerable<object> Others(PropertyInfo p, object? value) => value switch
{
    int i => new object[] { i + 7, Math.Max(0, i - 40), 1 },
    string when p.Name == nameof(VitraSettings.AnimationTempo) => new object[] { "slowest", "slow", "normal", "fast" }.Where(x => !Equals(x, value)),
    _ => new[] { Other(p, value) },
};

static object Other(PropertyInfo p, object? value) => value switch
{
    bool b => !b,
    int i => i + 7,
    string s when p.Name == nameof(VitraSettings.Design) => Designs.All[5].Id,
    string s => s + "x",
    Edge e => e == Edge.Left ? Edge.Top : Edge.Left,
    List<string> l => l.Append(Designs.All[3].Id).ToList(),
    _ => throw new InvalidOperationException($"no other value for {p.Name}"),
};

static string FindRoot()
{
    var dir = new DirectoryInfo(AppContext.BaseDirectory);
    while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md"))) dir = dir.Parent;
    return dir?.FullName ?? throw new DirectoryNotFoundException("project root");
}
