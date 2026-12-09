using System.Reflection;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;
// Renders 3D designs at extreme values, missing sensors, both colour modes and many animation times.
// Fails loudly on exceptions; writes a montage per design so clipping can be seen.
string outDir = args.FirstOrDefault() ?? "/tmp/check"; Directory.CreateDirectory(outDir);
var only = Environment.GetEnvironmentVariable("DESIGNS")?.Split(',', StringSplitOptions.RemoveEmptyEntries);
var designs = Designs.All.Where(d => only == null ? d.Is3D() || d.Id == "glass-cylinders" : only.Contains(d.Id)).ToList();
void Set(object o, string prop, object? v) => o.GetType().GetProperty(prop)!.SetValue(o, v);
Readout With(Readout src, double f, bool missing)
{
    var r = (Readout)typeof(Readout).GetMethod("MemberwiseClone", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(src, null)!;
    if (missing) { Set(r, "Gpu", null); Set(r, "Cpu", src.Cpu! with { Temp = null, Fill = 0 }); }
    else { Set(r, "Cpu", src.Cpu! with { Temp = f * 100, Fill = f }); Set(r, "Gpu", src.Gpu! with { Temp = f * 100, Fill = f }); }
    Set(r, "CpuRows", src.CpuRows.Select(x => x with { Fill = missing ? 0 : f }).ToList());
    Set(r, "GpuRows", src.GpuRows.Select(x => x with { Fill = missing ? 0 : f }).ToList());
    return r;
}
int errors = 0, frames = 0;
var fills = new[] { 0.0, 0.25, 0.5, 0.75, 1.0 };
foreach (var d in designs)
{
    var cols = new List<SKImage>();
    foreach (bool colourful in new[] { true, false })
    foreach (var (f, missing) in fills.Select(x => (x, false)).Append((0, true)))
    {
        var set = new VitraSettings { Design = d.Id, Colourful = colourful };
        var b = new ReadoutBuilder(); b.Build(Profiles.Get("amd-nvidia", 0), set); var r0 = b.Build(Profiles.Get("amd-nvidia", 1), set);
        var r = With(r0, f, missing);
        if (f >= 1) r.Alarm = "CPU 100 °C";
        using (var wide = SKSurface.Create(new SKImageInfo(760, 1080)))
        {
            var ws = set.Copy(); ws.Columns = 2;
            try { new Scene(wide.Canvas, r, ws, 0.5f, null).Draw(760, 1080, "21:47"); frames++; }
            catch (Exception e) { errors++; Console.WriteLine($"ERROR wide {d.Id} f={f}: {e.Message}"); }
            if (f >= 1 && colourful && d.Id == "3d-coolant-loop") { using var wi = wide.Snapshot(); using var wd = wi.Encode(SKEncodedImageFormat.Png, 85); File.WriteAllBytes(Path.Combine(outDir, "wide-hot.png"), wd.ToArray()); }
        }
        using var s = SKSurface.Create(new SKImageInfo(380, 330));
        for (int ti = 0; ti < 6; ti++)
        {
            try { s.Canvas.Clear(SKColors.Black); new Scene(s.Canvas, r, set, ti * 0.37f + 0.1f, null).Draw(380, 1080, "21:47"); frames++; }
            catch (Exception e) { errors++; Console.WriteLine($"ERROR {d.Id} f={f} missing={missing} colourful={colourful}: {e.GetType().Name} {e.Message}"); }
        }
        if (colourful || f == 0.5) cols.Add(s.Snapshot());
    }
    using var m = SKSurface.Create(new SKImageInfo(380 * cols.Count, 330));
    for (int i = 0; i < cols.Count; i++) { m.Canvas.DrawImage(cols[i], i * 380, 0); cols[i].Dispose(); }
    using var img = m.Snapshot(); using var data = img.Encode(SKEncodedImageFormat.Png, 85); File.WriteAllBytes(Path.Combine(outDir, d.Id + ".png"), data.ToArray());
}
Console.WriteLine($"{designs.Count} designs, {frames} frames, {errors} errors");
