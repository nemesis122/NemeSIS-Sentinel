using SkiaSharp;

namespace Vitra.Render;

/// <summary>A picture that is decoded on first use and can be let go again (it is then decoded anew on the
/// next use). Every one is listed, so <see cref="DesignMemory"/> can let all of them go at once.</summary>
internal sealed class ReloadablePicture
{
    private static readonly List<WeakReference<ReloadablePicture>> All = new();
    private readonly Func<SKImage> make;
    private SKImage? value;

    public ReloadablePicture(Func<SKImage> make)
    {
        this.make = make;
        lock (All) All.Add(new WeakReference<ReloadablePicture>(this));
    }

    public SKImage Value { get { lock (this) return value ??= make(); } }
    public bool IsValueCreated => value != null;

    /// <summary>Drops every decoded picture. Nothing is disposed: a picture still being drawn stays valid.</summary>
    public static int ReleaseAll()
    {
        int n = 0;
        lock (All)
        {
            All.RemoveAll(w => !w.TryGetTarget(out _));
            foreach (var w in All)
                if (w.TryGetTarget(out var p)) lock (p) if (p.value != null) { p.value = null; n++; }
        }
        return n;
    }
}
