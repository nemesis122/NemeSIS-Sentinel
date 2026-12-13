using SkiaSharp;

if (args.Length == 2 && args[0] == "--variants")
{
    var frames = Directory.CreateDirectory("src/Vitra.Render/Variants");
    var masks = Directory.CreateDirectory("src/Vitra.Render/Instruments");
    for (int i = 0; i < 4; i++) Encode($"static-{i}", $"static-{i}", "frames", frames, 92);
    for (int i = 1; i <= 140; i++) Encode($"night-{i:0000}", $"night-{i:0000}", "frames", frames, 90);
    foreach (var (model, count) in new[] { (21, 224), (24, 196) })
        for (int i = 0; i < count; i++)
            Encode($"{model}-{i + 1:0000}", $"mask-{model}-{i}", "masks", masks, 100);

    void Encode(string source, string dest, string folder, DirectoryInfo output, int quality)
    {
        string path = Path.Combine(args[1], folder, source + ".png");
        using var bitmap = SKBitmap.Decode(path) ?? throw new InvalidDataException(path);
        bool mask = folder == "masks";
        using var scaled = mask ? bitmap.Resize(new SKImageInfo(320, 320), SKFilterQuality.High) : null;
        using var bytes = (scaled ?? bitmap).Encode(SKEncodedImageFormat.Webp, quality);
        File.WriteAllBytes(Path.Combine(output.FullName, dest + ".webp"), bytes.ToArray());
    }
    return;
}

if (args.Length == 2 && (args[0] is "--instruments" or "--workshop"))
{
    if (args[0] == "--workshop")
        PackInstruments(args[1], 19, new[] { 48, 48, 224, 224, 25, 196, 224, 48 }, false);
    else
        PackInstruments(args[1], 15, new[] { 48, 224, 48, 224 }, true);
    return;
}
// Run from the repository root with the directory of rendered RGBA PNGs.
var dest = Directory.CreateDirectory("src/Vitra.Render/Mechanics");
for(int i = args.Length > 1 ? int.Parse(args[1]) : 0; i < 15; i++)
{
    var margin = 999;
    for(int f = 0; f < 48; f++)
    {
        using var source = SKBitmap.Decode(Path.Combine(args[0], $"{i}_{f+1:0000}.png"));
        if (source == null || source.Width != source.Height) throw new InvalidDataException($"Invalid frame {i}/{f}");
        using var pixels = source.PeekPixels();
        for(int y = 0; y < source.Height; y++)
        for(int x = 0; x < source.Width; x++)
        {
            int edge = Math.Min(Math.Min(x, source.Width-x-1),Math.Min(y,source.Height-y-1));
            if(edge < margin && pixels.GetPixelColor(x,y).Alpha > 120) margin = edge;
        }
        using var bitmap = source.Resize(new SKImageInfo(320,320),SKFilterQuality.High);
        using var data = bitmap.Encode(SKEncodedImageFormat.Webp,91);
        File.WriteAllBytes(Path.Combine(dest.FullName,$"{i}-{f}.webp"),data.ToArray());
    }
    Console.WriteLine($"{i}: minimum margin {margin} px");
}

static void PackInstruments(string root, int firstId, int[] frameCounts, bool hasMasks)
{
    var output = Directory.CreateDirectory("src/Vitra.Render/Instruments");
    for (int model = 0; model < frameCounts.Length; model++)
    {
        for (int frame = 0; frame < frameCounts[model]; frame++)
        {
            Pack("frames", "");
            if (hasMasks && (model is 0 or 2)) Pack("masks", "mask-");

            void Pack(string folder, string prefix)
            {
                string stem = !hasMasks ? model.ToString() : model == 3 ? "alpine" : $"instrument{model}";
                string path = Path.Combine(root, folder, $"{stem}_{frame + 1:0000}.png");
                using var source = SKBitmap.Decode(path) ?? throw new InvalidDataException(path);
                using var square = new SKBitmap(320, 320, SKColorType.Bgra8888, SKAlphaType.Premul);
                using var canvas = new SKCanvas(square);
                canvas.Clear(SKColors.Transparent);
                using var paint = new SKPaint { FilterQuality = SKFilterQuality.High };
                float height = Math.Min(320, source.Height * 320f / source.Width);
                canvas.DrawBitmap(source, SKRect.Create(0, (320 - height) / 2, 320, height), paint);
                canvas.Flush();
                using var webp = square.Encode(SKEncodedImageFormat.Webp, prefix.Length > 0 ? 100 : 90);
                File.WriteAllBytes(Path.Combine(output.FullName, $"{prefix}{model + firstId}-{frame}.webp"), webp.ToArray());
            }
        }
    }
}
