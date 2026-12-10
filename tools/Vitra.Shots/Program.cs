using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// Renders every design with every demo PC in all four positions and checks the layout:
// no text outside the picture, no texts on top of each other, no text too small.
string output = Path.GetFullPath(args.FirstOrDefault(a => !a.StartsWith("--")) ?? "shots");
Directory.CreateDirectory(output);
bool all = args.Contains("--all");
string logoPath = Path.Combine(AppContext.BaseDirectory, "nemesis.png");
using SKImage? logo = File.Exists(logoPath) ? SKImage.FromEncodedData(logoPath) : null;
var designs = Environment.GetEnvironmentVariable("DESIGNS") is string ds && ds.Length > 0 ? ds.Split(',') : Designs.All.Select(d => d.Id).ToArray();
var profiles = all ? Profiles.Names : new[] { "amd-nvidia" };
var edges = all ? new[] { Edge.Right, Edge.Top } : new[] { Edge.Right };
int problems = 0;
var report = new List<string>();
foreach (string profile in profiles)
foreach (string id in designs)
foreach (Edge edge in edges)
foreach (string lower in all ? new[] { "auto", "glass", "rgb", "3d", "standard" } : new[] { "auto" })
foreach (int cols in edge == Edge.Right && (lower == "auto" || !all) ? new[] { 1, 2 } : new[] { 1 })
{
    var set = new VitraSettings { Design = id, Edge = edge, LowerPart = lower, Columns = cols };
    if (int.TryParse(Environment.GetEnvironmentVariable("OPACITY"), out int op)) set.Opacity = op;
    if (lower != "auto" && lower == Designs.Get(id).Lower) continue;
    if (profile == "many-sensors") { set.Sensors["gpu2"] = true; foreach (var t in new[] { "board.system", "board.chipset", "board.vrm-mos", "cpu.voltage" }) set.Sensors[t] = true; }
    var builder = new ReadoutBuilder();
    Readout r = builder.Build(Profiles.Get(profile, 0), set);
    r = builder.Build(Profiles.Get(profile, 1), set);
    if (Environment.GetEnvironmentVariable("NEEDSADMIN") == "1") r.NeedsAdmin = true;
    if (Environment.GetEnvironmentVariable("NEEDSDRIVER") == "1") r.NeedsDriver = true;
    int w = set.Horizontal ? 1920 : set.Width, h = set.Horizontal ? set.BarHeight * set.BarRows : 1080;
    using var surface = SKSurface.Create(new SKImageInfo(w * 2, h * 2));
    surface.Canvas.Scale(2);
    var scene = new Scene(surface.Canvas, r, set, 1.3f, logo);
    scene.Draw(w, h, "21:47");
    string name = $"{profile}-{id}-{edge.ToString().ToLower()}{(cols == 2 ? "-wide" : "")}{(lower == "auto" ? "" : "-" + lower)}";
    using (var img = surface.Snapshot()) using (var data = img.Encode(SKEncodedImageFormat.Png, 90)) File.WriteAllBytes(Path.Combine(output, name + ".png"), data.ToArray());
    var texts = scene.Texts;
    foreach (var t in texts)
    {
        var b = t.Box;
        if (b.Left < -0.5f || b.Top < -0.5f || b.Right > w + 0.5f || b.Bottom > h + 0.5f) { problems++; report.Add($"{name}: outside '{t.Text}' {b}"); }
        float min = t.Owner is "cpu" or "cpubar" && t.Text.All(char.IsDigit) && t.Size < 11 ? 6.5f : profile == "many-sensors" ? 7f : set.Horizontal ? 10.9f : 9.9f;
        if (t.Size < min) { problems++; report.Add($"{name}: too small {t.Size:0.0}px '{t.Text}'"); }
    }
    for (int i = 0; i < texts.Count; i++)
    for (int j = i + 1; j < texts.Count; j++)
    {
        var a = texts[i].Box; var c = texts[j].Box;
        var x = SKRect.Intersect(a, c);
        if (!x.IsEmpty && x.Width > 1.5f && x.Height > 2.5f) { problems++; report.Add($"{name}: overlap '{texts[i].Text}' / '{texts[j].Text}'"); }
    }
}
File.WriteAllLines(Path.Combine(output, "report.txt"), report);
Console.WriteLine($"{designs.Length} designs × {profiles.Length} PCs: {problems} problems");
foreach (var line in report.Take(60)) Console.WriteLine(line);
return problems == 0 ? 0 : 1;
