using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

internal sealed class VariantHero(
    SKCanvas canvas, Ink ink, Palette palette, VitraSettings? settings,
    Readout readout, float time, bool animate, Func<string, double> fill)
{
    private const int RiverPhases = 20;
    private const int RiverLevels = 7;
    private const string Dial = "variant-dial";
    private const string Counter = "variant-counter";
    private const string Orbit = "variant-orbit";
    private const string Spillway = "variant-spillway";
    [ThreadStatic] private static Dictionary<int, Reel>? rolls;
    private readonly record struct Reel(double Start, int Target, float Changed, float Last);

    private static readonly ReloadablePicture[] Base = Enumerable.Range(0, 4)
        .Select(i => Open($"static-{i}")).ToArray();
    private static readonly ReloadablePicture[] River = Enumerable.Range(0, RiverPhases * RiverLevels)
        .Select(i => Open($"night-{i + 1:0000}")).ToArray();

    public static bool Has(string hero) => hero is Dial or Counter or Orbit or Spillway;
    public static BakedManifest Manifest(string hero) => new() { hero = hero, h = 258 };

    private static ReloadablePicture Open(string name) => new(() =>
    {
        string resource = $"variants/{name}.webp";
        using var stream = typeof(VariantHero).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidDataException(resource);
        using var data = SKData.Create(stream);
        return SKImage.FromEncodedData(data) ?? throw new InvalidDataException(resource);
    });

    public void Draw(string hero, float ox, float oy, float scale)
    {
        using var imagePaint = new SKPaint { FilterQuality = SKFilterQuality.Medium, IsAntialias = true };
        var options = settings ?? new VitraSettings();
        bool motion = animate && options.FxHeroMotion;
        double cpuLoad = fill("cpu.load"), gpuLoad = fill("gpu.load");
        if (hero == Spillway)
        {
            float load = (float)Math.Clamp(Math.Max(cpuLoad, gpuLoad), 0, 1);
            float phase = motion ? Phase.Of(hero, time, .56f + load * .86f) : 0;
            int frame = (int)((phase - MathF.Floor(phase)) * RiverPhases);
            int level = motion ? (int)MathF.Round(6 * load) : 0;
            var lake = Map(new SKRect(4, 5, 352, 197), ox, oy, scale);
            using (var clip = new SKRoundRect(lake, 9 * scale))
            {
                canvas.Save();
                canvas.ClipRoundRect(clip, antialias: true);
                // Blend neighbouring river pictures and load levels, so the spillway widens smoothly.
                float along = (phase - MathF.Floor(phase)) * RiverPhases;
                int next = (frame + 1) % RiverPhases;
                float lv = motion ? 6 * load : 0; int l0 = (int)MathF.Floor(lv), l1 = Math.Min(l0 + 1, RiverLevels - 1);
                Studio.DrawBlend(canvas, lake, imagePaint, (River[l0 * RiverPhases + frame].Value, River[l0 * RiverPhases + next].Value,
                    River[l1 * RiverPhases + frame].Value, River[l1 * RiverPhases + next].Value), along - MathF.Floor(along), lv - l0);
                if (animate)
                {
                    double? temp = Math.Max(readout.Cpu?.Temp ?? double.NegativeInfinity, readout.Gpu?.Temp ?? double.NegativeInfinity);
                    canvas.Translate(ox + 178 * scale, oy + 135 * scale);
                    canvas.Scale(scale);
                    var mist = new SKRect(-54, -54, 54, 43);
                    Fx.Steam(canvas, mist, 14, Fx.HotK(temp, options) * .48, time, 0);
                    Fx.Glints(canvas, mist, Fx.ColdK(temp, options) * .52, time, 1, new SKColor(166, 214, 233));
                    Fx.Glints(canvas, new SKRect(-29, 3, 29, 44), Fx.LoadK(load, options), time, 4, new SKColor(190, 232, 244));
                }
                canvas.Restore();
            }
            Text(Temperature(readout.Cpu?.Temp), 47, 224, 24, palette.Value);
            Text(Temperature(readout.Gpu?.Temp), 134, 224, 24, palette.Value);
            Text(LoadText(cpuLoad), 221, 224, 22, palette.Value);
            Text(LoadText(gpuLoad), 308, 224, 22, palette.Value);
            Text("CPU", 47, 245, 12, palette.Heading(Tone.Cpu), false);
            Text("GPU", 134, 245, 12, palette.Heading(Tone.Gpu), false);
            Text(options.Horizontal ? "CPU %" : "CPU LOAD", 221, 245, 12, palette.Label, false);
            Text(options.Horizontal ? "GPU %" : "GPU LOAD", 308, 245, 12, palette.Label, false);
            return;
        }

        for (int side = 0; side < 2; side++)
        {
            float x = 88 + side * 180;
            double? temp = side == 0 ? readout.Cpu?.Temp : readout.Gpu?.Temp;
            double load = Math.Clamp(side == 0 ? cpuLoad : gpuLoad, 0, 1);
            SKColor tint = Fx.HeatColour(temp, options, side);
            SKColor accent = hero == Orbit && side == 0 ? new SKColor(240, 192, 90) : new SKColor(111, 227, 215);
            float bob = hero == Orbit && animate && options.Fx3DMotion ? 1.5f * MathF.Sin(time * 2.1f + side) : 0;
            float middle = hero == Counter ? 137 : 122 + bob;
            var box = new SKRect(-87, -87, 87, 87);
            int index = hero == Dial ? 0 : hero == Counter ? 1 : 2 + side;
            SKImage image = Base[index].Value;
            canvas.Save();
            canvas.Translate(ox + x * scale, oy + middle * scale);
            canvas.Scale(scale);
            bool orbit = animate && options.FxOrbits && hero != Counter;
            float cometTime = motion ? Phase.Of(hero + "-orbit" + side, time, .68f + (float)load * 1.2f) : 0;
            if (orbit) Lux.Comet(canvas, 0, hero == Orbit ? -15 : 0, hero == Orbit ? 56 : 66, 19, side, accent, false, cometTime);
            canvas.DrawImage(image, box, imagePaint);
            if (hero == Dial) DrawDial(load, tint, options);
            if (orbit) Lux.Comet(canvas, 0, hero == Orbit ? -15 : 0, hero == Orbit ? 56 : 66, 19, side, accent, true, cometTime);
            if (animate)
            {
                DrawAtmosphere(image, box, options, temp, load, time, side, hero == Orbit);
                if (options.SmartEffects && options.SmartPulse)
                {
                    var state = SmartFx.Track(hero + side, time, load, temp, load, options);
                    if (SmartFx.Active(state, time, options) == SmartFx.Kind.Pulse)
                        Fx.Glints(canvas, new SKRect(-66, -65, 66, 70), .48, time, side, accent);
                }
            }
            canvas.Restore();

            Text(side == 0 ? "CPU" : "GPU", x, 25, 14, palette.Heading(side == 0 ? Tone.Cpu : Tone.Gpu), false);
            if (hero == Dial)
            {
                Text(Temperature(temp), x, middle + 9, 26, new SKColor(12, 18, 25), shadow: true);
                Text("LOAD " + LoadText(load), x, 229, 13, palette.Label, false);
            }
            else if (hero == Counter)
            {
                Drums(temp, x, middle - 23, 39, 26, 10, side * 2);
                Drums(load * 100, x, middle + 43, 24, 18, 7.5f, side * 2 + 1);
            }
            else Text(Temperature(temp), x, 231, 25, palette.Value, shadow: true);
            if (options.ShowHardwareNames)
                Text(side == 0 ? readout.CpuName : readout.GpuName, x, 252, 11, palette.Label, false);
        }

        void Text(string? value, float x, float y, float size, SKColor colour, bool numeral = true, bool shadow = false)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            ink.Text(value, ox + x * scale, oy + y * scale,
                numeral ? Fonts.NumberBold : Fonts.LabelBold, Math.Max(options.Horizontal ? 11.2f : 10.5f, size * scale), colour,
                Align.Center, halo: shadow && colour == palette.Value, maxWidth: 163 * scale);
        }

        void Drums(double? value, float x, float y, float spacing, float size, float halfHeight, int reel)
        {
            if (value is not double v || !double.IsFinite(v))
            {
                Text("—", x, y + size * .31f, size, palette.Value);
                return;
            }
            int target = (int)Math.Clamp(Math.Round(v), -999, 999);
            if (target < 0 || target > 99)
            {
                Text(target.ToString(), x, y + size * .31f, size * .78f, palette.Value);
                return;
            }
            v = motion ? Roll(reel, target, time) : target;
            float left = x - spacing * .5f, right = x + spacing * .5f;
            double digits = Math.Floor(v / 10);
            if (motion) digits += Math.Max(0, v - digits * 10 - 9);
            else v = Math.Round(v);
            Digit(left, motion ? digits : Math.Floor(v / 10));
            Digit(right, v);

            void Digit(float column, double input)
            {
                int digit = (int)Math.Floor(input) % 10;
                float part = (float)(input - Math.Floor(input));
                var aperture = Map(new SKRect(column - spacing * .47f, y - halfHeight,
                    column + spacing * .47f, y + halfHeight), ox, oy, scale);
                canvas.Save();
                canvas.ClipRect(aperture);
                float baseline = y + size * .34f - part * (halfHeight * 2 + 3);
                Text(digit.ToString(), column, baseline, size, new SKColor(243, 236, 219));
                if (part > 0) Text(((digit + 1) % 10).ToString(), column, baseline + halfHeight * 2 + 3, size, new SKColor(243, 236, 219));
                canvas.Restore();
            }
        }
    }

    private static double Roll(int key, int target, float t)
    {
        rolls ??= new();
        if (!rolls.TryGetValue(key, out var state) || t < state.Last || t - state.Last > .6f || target == 99)
            state = new Reel(target, target, t, t);
        double position = At(state, t);
        if (state.Target != target)
        {
            // Limit the transient to the adjacent number so large sensor
            // changes settle at a readable value in a fraction of a second.
            double step = Math.Clamp(position - target, -1, 1);
            state = new Reel(target + step, target, t, t);
            position = state.Start;
        }
        rolls[key] = state with { Last = t };
        return position;

        static double At(Reel reel, float time)
        {
            double u = Math.Clamp((time - reel.Changed) / .11, 0, 1);
            return reel.Start + (reel.Target - reel.Start) * (1 - Math.Pow(1 - u, 3));
        }
    }

    private void DrawDial(double load, SKColor temperature, VitraSettings options)
    {
        SKColor lit = options.TempGradient ? temperature : new SKColor(111, 227, 215);
        using var p = new SKPaint { IsAntialias = true };
        for (int tick = 0; tick < 35; tick++)
        {
            float a = (-132 + tick * 264f / 34) * MathF.PI / 180;
            bool active = tick < Math.Round(load * 35);
            if (active && options.FxGlow)
            {
                p.Color = lit.WithAlpha(43);
                canvas.DrawCircle(66 * MathF.Sin(a), -66 * MathF.Cos(a), 3.8f, p);
            }
            p.Color = active ? lit : new SKColor(37, 47, 57, 220);
            canvas.DrawCircle(66 * MathF.Sin(a), -66 * MathF.Cos(a), 1.85f, p);
        }
        canvas.Save();
        canvas.RotateDegrees(-132 + (float)load * 264);
        p.Color = new SKColor(10, 23, 28);
        canvas.DrawRoundRect(new SKRect(-2.9f, -47, 2.9f, -35), 2, 2, p);
        p.Color = lit;
        canvas.DrawRoundRect(new SKRect(-1.35f, -45, 1.35f, -37), 1, 1, p);
        canvas.Restore();
    }

    private void DrawAtmosphere(SKImage image, SKRect box, VitraSettings options, double? temp, double load, float t, int side, bool orb)
    {
        float top = orb ? -53 : -48;
        double cold = Fx.ColdK(temp, options), hot = Fx.HotK(temp, options), sparks = Fx.LoadK(load, options);
        if (cold > 0)
        {
            canvas.SaveLayer(box, null);
            Fx.Frost(canvas, new SKRect(-69, -65, 69, 70), cold * .72, t, side, oval: orb);
            using var mask = new SKPaint { BlendMode = SKBlendMode.DstIn };
            canvas.DrawImage(image, box, mask);
            canvas.Restore();
        }
        if (hot > 0)
        {
            canvas.Save();
            canvas.ClipRect(new SKRect(-81, -92, 81, -30));
            Fx.Steam(canvas, new SKRect(-52, -104, 52, 20), top, hot * .45, t, side);
            canvas.Restore();
        }
        if (sparks > 0)
            Fx.SparkParticles(canvas, new SKRect(-53, -46, 53, 57), 41, sparks * .65, t, side);
    }

    private static SKRect Map(SKRect r, float x, float y, float s) =>
        new(x + r.Left * s, y + r.Top * s, x + r.Right * s, y + r.Bottom * s);

    private static string Temperature(double? t) => t is double c && double.IsFinite(c) ? $"{c:0}°" : "—";
    private static string LoadText(double load) => $"{Math.Clamp(load, 0, 1) * 100:0}%";
}
