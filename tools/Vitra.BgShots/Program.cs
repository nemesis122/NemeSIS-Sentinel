using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

// Preview pictures: the sidebar on every live background and on every background colour (drafts, not in the app yet).
string output = Path.GetFullPath(args.FirstOrDefault() ?? "bg");
Directory.CreateDirectory(output);
string design = Environment.GetEnvironmentVariable("DESIGN") ?? "lumen-glass-tubes";
using SKImage? logo = SKImage.FromEncodedData(Path.Combine(AppContext.BaseDirectory, "nemesis.png"));
Readout Read(VitraSettings set) { var b = new ReadoutBuilder(); b.Build(Profiles.Get("amd-nvidia", 0), set); return b.Build(Profiles.Get("amd-nvidia", 1), set); }
void Shot(string name, Action<SKCanvas, float, float> background, int opacity)
{
    var set = new VitraSettings { Design = design, Opacity = opacity };
    var r = Read(set);
    int w = set.Width, h = 1080;
    using var surface = SKSurface.Create(new SKImageInfo(w * 2, h * 2));
    var c = surface.Canvas; c.Scale(2); c.Clear(SKColors.Transparent);
    background(c, w, h);
    new Scene(c, r, set, 1.3f, logo).Draw(w, h, "21:47");
    using var img = surface.Snapshot(); using var data = img.Encode(SKEncodedImageFormat.Png, 90);
    File.WriteAllBytes(Path.Combine(output, name + ".png"), data.ToArray());
}
foreach (var kind in Backdrop.Kinds.Skip(1))
    Shot("live-" + kind, (c, w, h) => { for (int i = 0; i < 40; i++) Backdrop.Draw(c, kind, w, h, 3f + i / 30f, .45, .55); }, 0);
foreach (var (key, name, surfaceHex, card) in Backdrop.Colours)
    Shot("colour-" + key, (c, w, h) =>
    {
        using var sh = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, h), new[] { SKColor.Parse(surfaceHex), Palette.Mix(SKColor.Parse(surfaceHex), SKColor.Parse(card), .6) }, SKShaderTileMode.Clamp);
        using var p = new SKPaint { Shader = sh }; c.DrawRect(0, 0, w, h, p);
    }, 0);
Console.WriteLine("ok");
