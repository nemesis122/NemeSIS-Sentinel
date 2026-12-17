namespace Vitra.Render;

/// <summary>Keeps paints, paths and fonts made in the middle of a draw call alive until the picture is finished.
/// A paint written straight into a call (canvas.DrawLine(…, new SKPaint { … })) is garbage the moment its handle is
/// passed on; if the collector runs then, its finalizer frees the native paint while Skia is still drawing with it,
/// and the app crashes now and then. Everything handed to K is held here and freed when the frame ends.</summary>
internal static class FrameKeep
{
    [ThreadStatic] private static List<IDisposable>? kept;
    [ThreadStatic] private static int depth;

    public static T K<T>(T item) where T : IDisposable
    {
        (kept ??= new List<IDisposable>(512)).Add(item);
        return item;
    }

    public static void Begin() => depth++;

    public static void End()
    {
        if (--depth > 0 || kept == null) return;
        depth = 0;
        foreach (var item in kept) item.Dispose();
        kept.Clear();
    }
}
