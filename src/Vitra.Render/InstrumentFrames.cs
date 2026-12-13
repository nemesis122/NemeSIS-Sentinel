using SkiaSharp;

namespace Vitra.Render;

/// <summary>Cycles renders for the four newer Mechanics models. Governor and waterfall
/// frames are arranged in load levels, with one motion loop per level.</summary>
internal static class InstrumentFrames
{
    public const int FirstId = 15;
    public const int WaterfallId = 18;
    private const int LoadLevels = 7;

    private static readonly Lazy<SKImage>[][] Images = Enumerable.Range(FirstId, 4)
        .Select(id => Open(id, "", Phases(id) * (HasLoadLevels(id) ? LoadLevels : 1))).ToArray();

    private static readonly Lazy<SKImage>[] PumpMasks = Open(15, "mask-", Phases(15));
    private static readonly Lazy<SKImage>[] EvaporatorMasks = Open(17, "mask-", Phases(17));

    private static bool HasLoadLevels(int id) => id is 16 or WaterfallId;
    private static int Phases(int id) => HasLoadLevels(id) ? 16 : 24;

    public static int FrameIndex(int id, float phase, float load)
    {
        int phases = Phases(id);
        int frame = (int)(phases * (phase - MathF.Floor(phase))) % phases;
        if (!HasLoadLevels(id)) return frame;
        float reaction = Math.Clamp((load - .35f) / (.99f - .35f), 0, 1);
        int level = (int)MathF.Round(reaction * (LoadLevels - 1));
        return level * phases + frame;
    }

    public static SKImage Image(int id, int frame) => Images[id - FirstId][frame].Value;
    public static SKImage Mask(int id, int frame) => (id == FirstId ? PumpMasks : EvaporatorMasks)[frame].Value;

    private static Lazy<SKImage>[] Open(int id, string prefix, int count) =>
        Enumerable.Range(0, count).Select(frame => new Lazy<SKImage>(() =>
        {
            string name = $"instruments/{prefix}{id}-{frame}.webp";
            using var stream = typeof(InstrumentFrames).Assembly.GetManifestResourceStream(name)
                ?? throw new InvalidDataException(name);
            using var data = SKData.Create(stream);
            return SKImage.FromEncodedData(data) ?? throw new InvalidDataException(name);
        })).ToArray();
}
