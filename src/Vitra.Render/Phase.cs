namespace Vitra.Render;

/// <summary>Turning and flowing things whose speed follows the load: the position is added up frame by frame
/// (speed × time since the last picture), so a new load value changes the pace without the picture jumping.
/// The phone view draws on another thread with its own clock, so every thread keeps its own table.</summary>
internal static class Phase
{
    [ThreadStatic] private static Dictionary<string, (float T, float P)>? map;
    public static float Of(string key, float t, float rate)
    {
        map ??= new();
        if (map.TryGetValue(key, out var e) && t >= e.T && t - e.T < 1)
        {
            float p = e.P + (t - e.T) * rate; map[key] = (t, p); return p;
        }
        float p0 = t * rate; map[key] = (t, p0); return p0;
    }
}
