namespace Vitra.Core;

/// <summary>Watches CPU and GPU temperature. The alarm turns on when one of them stays at or above the
/// alarm limit for the set number of seconds, and off again when both are 3 °C below the limit.
/// While one alarm lasts, the notification repeats at most every five minutes; a new alarm after an
/// all-clear is announced again (after at least a minute). A sensor that stops reporting is no all-clear:
/// the alarm stays until the part is back and cool, or has been silent for a minute.</summary>
public sealed class AlarmWatch
{
    public static readonly TimeSpan Repeat = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan NewAlarmGap = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan MissingFor = TimeSpan.FromSeconds(60);
    private DateTime? overSince, missingSince;
    private DateTime lastNotice = DateTime.MinValue;
    private bool clearedSinceNotice;
    private string? activeName;

    /// <summary>Text of the running alarm, e.g. "CPU 97 °C", or null.</summary>
    public string? Active { get; private set; }

    /// <summary>Updates the state. Returns the text when a notification should be shown now.</summary>
    public string? Check(Readout r, VitraSettings s, DateTime now)
    {
        if (!s.Alarm) { Clear(); overSince = null; return null; }
        var temps = new[] { ("CPU", r.Cpu?.Temp), ("GPU", r.Gpu?.Temp) }
            .Where(x => x.Item2 is double d && double.IsFinite(d)).Select(x => (Name: x.Item1, Temp: x.Item2!.Value)).ToList();
        var hot = temps.Where(x => x.Temp >= s.AlarmTemp).OrderByDescending(x => x.Temp).ToList();
        if (hot.Count == 0)
        {
            overSince = null;
            if (Active == null) return null;
            bool present = temps.Any(x => x.Name == activeName);
            if (!present)
            {
                // the hot part stopped reporting: keep the alarm for a while instead of giving the all-clear
                missingSince ??= now;
                if (now - missingSince.Value < MissingFor) return null;
                Clear();
                return null;
            }
            missingSince = null;
            if (temps.All(x => x.Temp <= s.AlarmTemp - 3)) Clear();
            else { var top = temps.OrderByDescending(x => x.Temp).First(); activeName = top.Name; Active = Text(top); }
            return null;
        }
        missingSince = null;
        overSince ??= now;
        if (now - overSince.Value < TimeSpan.FromSeconds(s.AlarmSeconds))
        {
            if (Active != null) { activeName = hot[0].Name; Active = Text(hot[0]); }
            return null;
        }
        bool isNew = Active == null;
        activeName = hot[0].Name; Active = Text(hot[0]);
        var wait = isNew && clearedSinceNotice ? NewAlarmGap : Repeat;
        if (now - lastNotice < wait) return null;
        lastNotice = now; clearedSinceNotice = false;
        return Active;
    }

    private void Clear()
    {
        if (Active != null) clearedSinceNotice = true;
        Active = null; activeName = null; missingSince = null;
    }

    private static string Text((string Name, double Temp) x) => $"{x.Name} {Math.Round(x.Temp):0} °C";
}
