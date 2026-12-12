using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Brings the Luxury 3D heroes (ids "x-…") into the sidebar: the values, the switches, the size and the text check.</summary>
public sealed partial class LumenHero
{
    private static readonly Dictionary<string, (float V, float T, float Target)> luxSmooth = new();

    private bool DrawLux(string heroId, SKRect b, float minTextPx)
    {
        int id = Array.IndexOf(Lux.Ids, heroId); if (id < 0) return false;
        var hs = new[] { r.Cpu, r.Gpu }.Where(h => h != null).Select(h => h!).ToArray(); if (hs.Length == 0) return true;
        var sides = new Lux.Side[hs.Length];
        float boot = animate && set.SmartEffects && set.SmartBootFill ? Math.Clamp(t / 1.2f, 0, 1) : 1;
        for (int i = 0; i < hs.Length; i++)
        {
            Hero h = hs[i]; bool cpu = ReferenceEquals(h, r.Cpu);
            Row? lr = cpu ? r.CpuRows.FirstOrDefault(x => x.Key == "cpu.load") : r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"));
            bool hasT = h.Temp is double d && double.IsFinite(d), hasL = lr != null; double load = Math.Clamp(lr?.Fill ?? 0, 0, 1);
            float target = hasT ? (float)h.Temp!.Value : (float)(load * 100), v = target, vel = 0;
            // the needle, the wheels and the light follow the value softly instead of jumping
            string key = heroId + "/" + h.Key;
            if (animate && luxSmooth.TryGetValue(key, out var st))
            {
                float dt = t - st.T;
                if (dt <= 0) v = st.Target == target ? st.V : target;
                else if (dt < 3) { v = st.V + (target - st.V) * (1 - MathF.Exp(-Math.Min(dt, .25f) * (MathF.Abs(target - st.V) > 15 ? 12f : animate && set.FxHeroMotion ? 9f : 3.5f))); vel = (v - st.V) / Math.Min(dt, .25f); }
            }
            // the start: needles sweep up, wheels roll up from zero (the rev counter goes to the limit and back first)
            float bq = t - .1f * i;
            if (boot < 1 && bq < 1.2f)
            {
                static float E(float x) { x = Math.Clamp(x, 0, 1); return 1 - (1 - x) * (1 - x) * (1 - x); }
                v = id == 2 ? (bq < .5f ? 4 + 96 * E(bq / .5f) : 100 + (target - 100) * E((bq - .5f) / .7f)) : id == 9 ? target * E(bq / 1.2f) : 20 + (target - 20) * E(bq / 1.2f);
                vel = 0;
            }
            if (animate) luxSmooth[key] = (v, t, target);
            SKColor accent = pal.Of(h.Tone);
            SKColor tc = Palette.Warned(hasT && set.TempGradient ? Fx.TempColour(v) : accent, pal.TempK(h.Temp));
            string main = hasT ? Math.Round(h.Temp!.Value).ToString("0") + "°" : hasL ? Math.Round(load * 100).ToString("0") + "%" : "—";
            sides[i] = new Lux.Side(h.Label, h.Name, v, (int)Math.Round(load * 100), accent, vel, tc, hasT, hasL && hasT, main, hasT ? main + "C" : main, (int)Math.Round(target));
        }
        // Each part has a cell 177 wide. Big enough: with the label above and the name below. Smaller: the picture and
        // the value only, with the label at the smallest readable size.
        int n = sides.Length; float W = 177 * n, minInk = minTextPx / Math.Max(.5f, ink.Scale); bool own = Lux.OwnPlate(id);
        float top = own ? 68 : 66, bot = own ? 322 : 324, s1 = Math.Min(b.Width / W, b.Height / (bot - top));
        bool compact = s1 < .8f; float capY = 0;
        if (compact && !own)
        {
            top = 92; bot = 306; float s0 = Math.Min(b.Width / W, b.Height / (bot - top)), cap = Math.Max(12 * s0, minInk) * 1.45f / s0;
            top -= cap; s1 = Math.Min(b.Width / W, b.Height / (bot - top)); capY = top + cap * .74f;
        }
        var m0 = c.TotalMatrix; if (!m0.TryInvert(out var inv)) inv = SKMatrix.Identity;
        c.Save(); c.ClipRect(b);
        c.Translate(b.MidX - (13 + W / 2) * s1, b.MidY - (top + bot) / 2 * s1); c.Scale(s1);
        Lux.Tq = t; Lux.Tm = animate && set.FxHeroMotion ? t : 1.3f; Lux.Motion = animate && set.FxHeroMotion;
        Lux.Sparks = animate && set.FxSparks; Lux.Orbits = animate && set.FxOrbits; Lux.Tilt3D = animate && set.Fx3DMotion;
        Lux.Boot = boot; Lux.Compact = compact; Lux.CapY = capY; Lux.MinU = minInk / s1; Lux.MinBig = 14 / s1; Lux.LabelCol = pal.Label;
        Lux.Note = (text, dev, size) =>
        {
            var q = inv.MapRect(dev); float sz = size * inv.ScaleY;
            ink.Boxes.Add(new TextBox(text, new SKRect(q.Left * ink.Scale + ink.Offset.X, q.Top * ink.Scale + ink.Offset.Y, q.Right * ink.Scale + ink.Offset.X, q.Bottom * ink.Scale + ink.Offset.Y), sz * ink.Scale, ink.Owner));
        };
        try
        {
            Lux.Draw(c, id, sides, new SKRect(13, top, 13 + W, bot));
            // the overheat alarm: the part that is too hot gets a calm red ring and a warning sign
            if (r.Alarm != null && set.Alarm)
                for (int i = 0; i < hs.Length; i++)
                    if (hs[i].Temp is double at && at >= set.AlarmTemp - 3) Lux.AlarmMark(c, id, 101.5f + 177 * i, animate ? .5f + .5f * MathF.Sin(t * 2.4f + i) : .8f);
        }
        finally { Lux.Note = null!; c.Restore(); }
        return true;
    }
}
