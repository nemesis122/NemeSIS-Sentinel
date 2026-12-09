using System.Diagnostics;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
// Measures frame time for every design and writes an animation strip for some 3D designs.
string outDir = args.Length > 0 ? args[0] : "/tmp/perf"; Directory.CreateDirectory(outDir);
var results = new List<(string, double)>();
foreach (var d in Designs.All)
{
    var set = new VitraSettings { Design = d.Id };
    var b = new ReadoutBuilder(); b.Build(Profiles.Get("amd-nvidia", 0), set); var r = b.Build(Profiles.Get("amd-nvidia", 1), set);
    using var surface = SKSurface.Create(new SKImageInfo(570, 1620));
    var sw = new Stopwatch();
    for (int f = 0; f < 40; f++)
    {
        if (f == 10) sw.Start();
        surface.Canvas.Save(); surface.Canvas.Scale(1.5f);
        new Scene(surface.Canvas, r, set, f / 30f, null).Draw(380, 1080, "21:47");
        surface.Canvas.Restore(); surface.Canvas.Flush();
    }
    sw.Stop(); results.Add((d.Id, sw.Elapsed.TotalMilliseconds / 30));
}
foreach (var (id, ms) in results.OrderByDescending(x => x.Item2).Take(12)) Console.WriteLine($"{id,-28} {ms,6:0.0} ms/frame");
Console.WriteLine($"average {results.Average(x => x.Item2):0.0} ms, 3D average {results.Where(x => x.Item1.StartsWith("3d")).Average(x => x.Item2):0.0} ms");
foreach (string id in new[] { "3d-glass-v8", "3d-floating-spheres", "3d-flow-meter", "3d-edge-lit-acrylic", "3d-helix-pair" })
{
    var set = new VitraSettings { Design = id };
    var b = new ReadoutBuilder(); b.Build(Profiles.Get("amd-nvidia", 0), set); var r = b.Build(Profiles.Get("amd-nvidia", 1), set);
    using var strip = SKSurface.Create(new SKImageInfo(380 * 4, 330));
    for (int f = 0; f < 4; f++)
    {
        using var s = SKSurface.Create(new SKImageInfo(380, 1080));
        new Scene(s.Canvas, r, set, 1 + f * 0.37f, null).Draw(380, 1080, "21:47");
        using var im = s.Snapshot(); strip.Canvas.DrawImage(im, new SKRect(0, 0, 380, 330), new SKRect(f * 380, 0, f * 380 + 380, 330));
    }
    using var o = strip.Snapshot(); using var data = o.Encode(SKEncodedImageFormat.Png, 90); File.WriteAllBytes(Path.Combine(outDir, id + ".png"), data.ToArray());
}
