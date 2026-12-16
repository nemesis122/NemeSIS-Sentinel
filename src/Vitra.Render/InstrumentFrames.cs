using SkiaSharp;

namespace Vitra.Render;

/// <summary>Cycles renders for the newer Mechanics models. Some
/// frames are arranged in load levels, with one motion loop per level.</summary>
internal static class InstrumentFrames
{
    public const int FirstId = 15;
    public const int WaterfallId = 18;
    // Order matches the stable studio IDs. Load-responsive assets place each
    // phase loop in a separate bank, from idle to full scale.
    private static readonly (int Phases, int Levels)[] Geometry =
    {
        (48, 1), (32, 7), (48, 1), (16, 7),   // 18: our 3D waterfall (one wide scene)
        (48, 1), (48, 1), (32, 7), (32, 7),
        (1, 25), (28, 7), (32, 7), (48, 1),
    };

    private static readonly ReloadablePicture[][] Images = Geometry
        .Select((layout, index) => Open(FirstId + index, "", layout.Phases * layout.Levels)).ToArray();

    private static readonly Dictionary<int, ReloadablePicture[]> WaterMasks =
        new[] { 15, 17, 21, 24 }.ToDictionary(id => id, id =>
        {
            var (phases, levels) = Geometry[id - FirstId];
            return Open(id, "mask-", phases * levels);
        });

    public static int FrameIndex(int id, float phase, float load)
    {
        var (phases, levels) = Geometry[id - FirstId];
        int frame = (int)(phases * (phase - MathF.Floor(phase))) % phases;
        if (levels == 1) return frame;
        float reaction = Math.Clamp((load - .35f) / (.99f - .35f), 0, 1);
        int level = (int)MathF.Round(reaction * (levels - 1));
        return level * phases + frame;
    }

    /// <summary>The load level as a fraction (0 .. levels-1), for models that blend between two levels.</summary>
    public static float LevelAt(int id, float load)
    {
        var (_, levels) = Geometry[id - FirstId];
        return Math.Clamp((load - .35f) / (.99f - .35f), 0, 1) * (levels - 1);
    }

    public static SKImage Image(int id, int frame) => Images[id - FirstId][frame].Value;
    public static SKImage Mask(int id, int frame) => WaterMasks[id][frame].Value;

    private static ReloadablePicture[] Open(int id, string prefix, int count) =>
        Enumerable.Range(0, count).Select(frame => new ReloadablePicture(() =>
        {
            string name = $"instruments/{prefix}{id}-{frame}.webp";
            using var stream = typeof(InstrumentFrames).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidDataException(name);
            using var data = SKData.Create(stream);
            return SKImage.FromEncodedData(data) ?? throw new InvalidDataException(name);
        })).ToArray();
}
