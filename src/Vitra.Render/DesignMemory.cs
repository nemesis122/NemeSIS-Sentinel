namespace Vitra.Render;

/// <summary>Keeps the pictures of only the last few designs shown. When a fourth design comes along, every
/// decoded picture is let go (Glassworks, Mechanics, Luxury 3D, Real 3D) and the next draw decodes again what it
/// needs. Without this the app grows with every design looked at, up to over 2 GB after all of them.</summary>
internal static class DesignMemory
{
    public const int Keep = 3;
    private static readonly List<string> recent = new();
    public static int Releases { get; private set; }

    public static void Touch(string designId)
    {
        lock (recent)
        {
            if (recent.Contains(designId)) return;
            if (recent.Count >= Keep) { Release(); recent.Clear(); }
            recent.Add(designId);
        }
    }

    public static void Release()
    {
        RealSidebar.ClearCaches();
        GlassworksUnstretched.ClearCache();
        ReloadablePicture.ReleaseAll();
        IdleLife.ClearCache();
        HeroMotion.ClearCache();
        InstrumentLab.ClearCache();
        SkiaSharp.SKGraphics.PurgeResourceCache();   // Skia's own copies of decoded pictures
        Releases++;
        Task.Run(() => { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); });
    }
}
