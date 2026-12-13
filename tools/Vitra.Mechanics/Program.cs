using SkiaSharp;

if (args.Length == 2 && args[0] == "--instruments")
{
    PackInstruments(args[1]);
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

static void PackInstruments(string root)
{
    var output = Directory.CreateDirectory("src/Vitra.Render/Instruments");
    int[] frameCounts = { 24, 112, 24, 112 };
    for (int model = 0; model < frameCounts.Length; model++)
    {
        for (int frame = 0; frame < frameCounts[model]; frame++)
        {
            Pack("frames", "");
            if (model is 0 or 2) Pack("masks", "mask-");

            void Pack(string folder, string prefix)
            {
                string path = Path.Combine(root, folder, $"{model}_{frame + 1:0000}.png");
                using var source = SKBitmap.Decode(path) ?? throw new InvalidDataException(path);
                using var square = new SKBitmap(320, 320, SKColorType.Bgra8888, SKAlphaType.Premul);
                using var canvas = new SKCanvas(square);
                canvas.Clear(SKColors.Transparent);
                using var paint = new SKPaint { FilterQuality = SKFilterQuality.High };
                float height = Math.Min(320, source.Height * 320f / source.Width);
                canvas.DrawBitmap(source, SKRect.Create(0, (320 - height) / 2, 320, height), paint);
                canvas.Flush();
                using var webp = square.Encode(SKEncodedImageFormat.Webp, prefix.Length > 0 ? 100 : 90);
                File.WriteAllBytes(Path.Combine(output.FullName, $"{prefix}{model + 15}-{frame}.webp"), webp.ToArray());
            }
        }
    }
}
