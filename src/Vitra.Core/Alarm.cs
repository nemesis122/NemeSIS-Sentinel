namespace Vitra.Core;

/// <summary>Watches CPU and GPU temperature. The alarm turns on when one of them stays at or above the
/// alarm limit for the set number of seconds, and off again when both are 3 °C below the limit.
/// A notification is given at most every five minutes.</summary>
public sealed class AlarmWatch
{
    public static readonly TimeSpan Repeat = TimeSpan.FromMinutes(5);
    private DateTime? overSince;
    private DateTime lastNotice = DateTime.MinValue;

    /// <summary>Text of the running alarm, e.g. "CPU 97 °C", or null.</summary>
    public string? Active { get; private set; }

    /// <summary>Updates the state. Returns the text when a notification should be shown now.</summary>
    public string? Check(Readout r, VitraSettings s, DateTime now)
    {
        if (!s.Alarm) { Active = null; overSince = null; return null; }
        var temps = new[] { ("CPU", r.Cpu?.Temp), ("GPU", r.Gpu?.Temp) }
            .Where(x => x.Item2 is double d && double.IsFinite(d)).Select(x => (Name: x.Item1, Temp: x.Item2!.Value)).ToList();
        var hot = temps.Where(x => x.Temp >= s.AlarmTemp).OrderByDescending(x => x.Temp).ToList();
        if (hot.Count == 0)
        {
            overSince = null;
            if (Active != null && temps.All(x => x.Temp <= s.AlarmTemp - 3)) Active = null;
            else if (Active != null) Active = Text(temps.OrderByDescending(x => x.Temp).First());
            return null;
        }
        overSince ??= now;
        if (now - overSince.Value < TimeSpan.FromSeconds(s.AlarmSeconds)) return Active != null ? Active = Text(hot[0]) : null;
        Active = Text(hot[0]);
        if (now - lastNotice < Repeat) return null;
        lastNotice = now;
        return Active;
    }

    private static string Text((string Name, double Temp) x) => $"{x.Name} {Math.Round(x.Temp):0} °C";
}
