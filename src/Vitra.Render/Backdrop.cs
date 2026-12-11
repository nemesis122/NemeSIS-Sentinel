using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Live backgrounds behind the sidebar, taken over from Lumen. Each reacts to the PC: energy = the higher
/// of CPU and GPU load, heat = the temperature (0 cool … 1 hot). Only shapes and gradients, so they cost little.</summary>
public static class Backdrop
{
    public static readonly string[] Kinds = VitraSettings.LiveBackgrounds.Select(x => x.Key).ToArray();

    /// <summary>How much a background is darkened so values stay easy to read (bright skies and lava more).</summary>
    public static float Dim(string kind) => kind switch
    {
        "clouds" => DateTime.Now.TimeOfDay.TotalHours is >= 6 and < 21 ? .5f : .25f,
        "lava" => .35f, "sunset" => .25f, "rain" => .2f, "matrix" => .25f, "aurora" => .15f, "ocean" => .15f, _ => .1f,
    };

    /// <summary>Paints the whole background: the live background (darkened) or the background colour, at the sidebar's opacity.</summary>
    public static void Paint(SKCanvas c, VitraSettings set, Readout r, float w, float h, float t)
    {
        float op = Math.Clamp(set.Opacity / 100f, 0, 1);
        if (op <= 0) return;
        if (set.LiveBackground != "off")
        {
            double load = Math.Max(r.CpuRows.FirstOrDefault(x => x.Key == "cpu.load")?.Fill ?? 0, r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"))?.Fill ?? 0);
            double? temp = r.Cpu?.Temp ?? r.Gpu?.Temp;
            double heat = temp is double tc && double.IsFinite(tc) ? Math.Clamp((tc - 35) / 45, 0, 1) : .2;
            using (var layer = new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * op)) }) c.SaveLayer(new SKRect(0, 0, w, h), layer);
            c.ClipRect(new SKRect(0, 0, w, h));
            Draw(c, set.LiveBackground, w, h, set.Animation ? t : 1.3f, Math.Clamp(load, 0, 1), heat);
            using (var dim = new SKPaint { Color = SKColors.Black.WithAlpha((byte)(255 * Dim(set.LiveBackground))) }) c.DrawRect(0, 0, w, h, dim);
            c.Restore();
            return;
        }
        var bg = VitraSettings.Backgrounds.FirstOrDefault(x => x.Key == set.Background);
        if (bg.Key == null) bg = VitraSettings.Backgrounds[0];
        SKColor top = SKColor.Parse(bg.Surface), bottom = Palette.Mix(top, SKColor.Parse(bg.Card), .6);
        using var sh = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, h), new[] { top.WithAlpha((byte)(255 * op)), bottom.WithAlpha((byte)(255 * op)) }, SKShaderTileMode.Clamp);
        using var p = new SKPaint { Shader = sh };
        c.DrawRect(0, 0, w, h, p);
    }

    private sealed class Clock { public float Last = float.NaN; public double Travel, Phase; }
    private static readonly Dictionary<string, Clock> clocks = new();

    private static readonly Lazy<SKTypeface> Katakana = new(() => SKFontManager.Default.MatchCharacter('ア') ?? SKTypeface.Default);
    private static double Frac(double v) => v - Math.Floor(v);
    private static SKColor C(string hex) => SKColor.Parse(hex);
    private static SKColor Mix(SKColor a, SKColor b, double k) => Palette.Mix(a, b, Math.Clamp(k, 0, 1));
    private static (double X, double Y, double Z, double S)[] Dots(string kind, int n)
    {
        var r = new Random(kind.Length * 7919 + kind[0] * 31);
        return Enumerable.Range(0, n).Select(_ => (r.NextDouble(), r.NextDouble(), r.NextDouble(), r.NextDouble())).ToArray();
    }
    private static SKPaint Fill(SKColor col) => new() { IsAntialias = true, Color = col };
    private static SKShader Vertical(float y0, float y1, SKColor top, SKColor bottom) => SKShader.CreateLinearGradient(new SKPoint(0, y0), new SKPoint(0, y1), new[] { top, bottom }, SKShaderTileMode.Clamp);
    private static void Glow(SKCanvas c, float x, float y, float rx, float ry, SKColor col, double alpha)
    {
        using var sh = SKShader.CreateRadialGradient(new SKPoint(x, y), Math.Max(.1f, rx), new[] { col.WithAlpha((byte)(255 * alpha)), col.WithAlpha(0) }, null, SKShaderTileMode.Clamp, SKMatrix.CreateScale(1, ry / Math.Max(.1f, rx), x, y));
        using var p = new SKPaint { IsAntialias = true, Shader = sh };
        c.DrawOval(x, y, rx, ry, p);
    }

    /// <summary>Draws the live background into (0, 0, w, h). t = seconds, energy and heat 0..1.</summary>
    public static void Draw(SKCanvas c, string kind, float w, float h, float t, double energy, double heat)
    {
        if (kind == "off" || w <= 0 || h <= 0) return;
        Clock ck;
        lock (clocks) { if (!clocks.TryGetValue(kind, out ck!)) clocks[kind] = ck = new Clock(); }
        float dt = float.IsNaN(ck.Last) ? 0 : t - ck.Last; ck.Last = t;
        if (dt < 0 || dt > 1) dt = 0;
        if (ck.Travel == 0 && ck.Phase == 0) { ck.Travel = t * .6; ck.Phase = t * 1.6; }
        ck.Travel += dt * .6; ck.Phase += dt * 1.6; // a steady pace: the load shows in how much there is, not how fast it moves
        double travel = ck.Travel, phase = ck.Phase;
        var all = new SKRect(0, 0, w, h);
        switch (kind)
        {
            case "ocean":
            {
                using (var sh = Vertical(0, h, C("#020610"), C("#03101C"))) using (var p = new SKPaint { Shader = sh }) c.DrawRect(all, p);
                SKColor cool = C("#1E6FDC"), warm = C("#14DCE6"), hot = C("#FF7A3D");
                var water = heat < .5 ? Mix(cool, warm, heat / .5) : Mix(warm, hot, (heat - .5) / .5);
                float level = (float)(.22 + .5 * heat), top = h - level * h;
                using (var sh = SKShader.CreateLinearGradient(new SKPoint(0, top - 60), new SKPoint(0, top + 100), new[] { water.WithAlpha(0), water.WithAlpha((byte)(55 + 55 * energy)), water.WithAlpha(0) }, new[] { 0f, .35f, 1f }, SKShaderTileMode.Clamp))
                using (var p = new SKPaint { Shader = sh }) c.DrawRect(0, top - 60, w, 160, p);
                for (int layer = 0; layer < 3; layer++)
                {
                    double amp = (5 + 16 * energy) * (1 - layer * .25);
                    using var wave = new SKPath(); wave.MoveTo(0, h);
                    for (float x = 0; x <= w + 6; x += 6)
                        wave.LineTo(Math.Min(x, w), (float)(top + layer * 18 + Math.Sin(x / 38.0 + phase * (1 + layer * .3) + layer) * amp + Math.Sin(x / 17.0 - phase * 1.7) * amp * .3));
                    wave.LineTo(w, h); wave.Close();
                    using (var p = Fill(water.WithAlpha((byte)(255 * (.14 + .06 * layer))))) c.DrawPath(wave, p);
                    if (layer == 0) using (var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = water.WithAlpha(140) }) c.DrawPath(wave, p);
                }
                var bubbles = Dots(kind, 60); int shown = (int)Math.Round(15 + 45 * energy);
                using var ring = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = water.WithAlpha(128) };
                for (int i = 0; i < shown; i++)
                {
                    var b = bubbles[i];
                    float y = (float)(h - Frac(b.Y + travel * (.05 + .08 * b.S)) * (h - top));
                    if (y < top + 6) continue;
                    c.DrawCircle((float)(b.X * w + Math.Sin(y / 20.0) * 3), y, (float)(1 + b.Z * 2.6), ring);
                }
                break;
            }
            case "aurora":
            {
                using (var sh = Vertical(0, h, C("#020814"), C("#061A22"))) using (var p = new SKPaint { Shader = sh }) c.DrawRect(all, p);
                using (var p = Fill(SKColors.White)) foreach (var d in Dots(kind, 70)) { p.Color = SKColors.White.WithAlpha((byte)(255 * (.25 + .5 * d.S))); c.DrawRect((float)(d.X * w), (float)(d.Y * h), 1.2f, 1.2f, p); }
                SKColor[] tones = { C("#3CFFAA"), C("#50C8FF"), C("#AA5AFF"), C("#3CFFAA") };
                for (int b = 0; b < 4; b++)
                    for (int layer = 0; layer < 3; layer++)
                    {
                        using var g = new SKPath();
                        double baseY = h * (.18 + b * .19);
                        for (float px = 0; px <= w + 8; px += 8)
                        {
                            float y = (float)(baseY + Math.Sin(px / 46.0 + travel * (1 + b * .3) + b) * (18 + 18 * energy));
                            if (px == 0) g.MoveTo(px, y); else g.LineTo(px, y);
                        }
                        using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round, StrokeWidth = 30 - layer * 9, Color = tones[b].WithAlpha((byte)(255 * (.10 + .05 * (2 - layer)))) };
                        c.DrawPath(g, p);
                    }
                break;
            }
            case "stars":
            {
                using (var p = Fill(C("#03030A"))) c.DrawRect(all, p);
                Glow(c, w * .62f, h * .62f, w * .9f, h * .45f, Mix(C("#3C3CC8"), C("#C83CA0"), heat), .45);
                float cx = w / 2, cy = h / 2;
                using var pen = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeCap = SKStrokeCap.Round };
                foreach (var d in Dots(kind, 160))
                {
                    double z = Frac(d.Z + travel * .18), ang = d.X * Math.PI * 2, dist = (.05 + d.Y) * Math.Max(w, h) * z * z, streak = 2 + 14 * z * (.3 + energy);
                    float x = (float)(cx + Math.Cos(ang) * dist), y = (float)(cy + Math.Sin(ang) * dist);
                    pen.Color = SKColors.White.WithAlpha((byte)(255 * (.2 + .7 * z))); pen.StrokeWidth = (float)(.6 + z);
                    c.DrawLine((float)(x - Math.Cos(ang) * streak), (float)(y - Math.Sin(ang) * streak), x, y, pen);
                }
                break;
            }
            case "rain":
            {
                using (var sh = Vertical(0, h, C("#1B2836"), C("#0B121A"))) using (var p = new SKPaint { Shader = sh }) c.DrawRect(all, p);
                var bokeh = Mix(C("#FFC878"), C("#FF7A3D"), heat);
                var r = Dots(kind, 110);
                for (int i = 0; i < 14; i++) { float s = (float)(14 + 26 * r[i].S); Glow(c, (float)(r[i].X * w), (float)(h * (.55 + .45 * r[i].Y)), s, s, bokeh, .35); }
                int drops = (int)(40 + 70 * energy);
                using var line = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = C("#C8E1FF").WithAlpha(36) };
                using var drop = Fill(C("#C8E1FF").WithAlpha(115));
                for (int i = 14; i < 14 + drops && i < r.Length; i++)
                {
                    float y = (float)(Frac(r[i].Y + travel * (.08 + .12 * r[i].S)) * (h + 40) - 20), x = (float)(r[i].X * w), s = (float)(1.2 + 2.4 * r[i].S);
                    line.StrokeWidth = s * .6f; c.DrawLine(x, y - 26 * (float)r[i].S, x, y, line);
                    c.DrawOval(x, y, s, s * 1.35f, drop);
                }
                break;
            }
            case "lava":
            {
                using (var sh = Vertical(0, h, C("#1A0602"), C("#3A0C02"))) using (var p = new SKPaint { Shader = sh }) c.DrawRect(all, p);
                var hotC = Mix(C("#FFBE3C"), C("#FF3C14"), heat);
                foreach (var d in Dots(kind, 11))
                {
                    float y = (float)(h - Frac(d.Y + travel * (.04 + .05 * d.S)) * (h + 160) + 80), x = (float)(d.X * w + Math.Sin(travel + d.Z * 6) * 14), s = (float)(22 + 46 * d.S);
                    Glow(c, x, y, s, s * (float)(.9 + .2 * Math.Sin(travel * 2 + d.Z * 9)), hotC, .9);
                }
                break;
            }
            case "particles":
            {
                using (var p = Fill(C("#070B14"))) c.DrawRect(all, p);
                var tone = Mix(C("#5AAAFF"), C("#FF8A5A"), heat);
                int count = (int)(26 + 34 * energy);
                var ds = Dots(kind, 60);
                var pts = new SKPoint[count];
                for (int i = 0; i < count; i++) pts[i] = new SKPoint((float)((ds[i].X + Math.Sin(travel * .6 + ds[i].Z * 9) * .04) * w), (float)((ds[i].Y + Math.Cos(travel * .5 + ds[i].S * 9) * .04) * h));
                using var pen = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = .8f };
                for (int i = 0; i < count; i++)
                    for (int j = i + 1; j < count; j++)
                    {
                        float dd = SKPoint.Distance(pts[i], pts[j]);
                        if (dd < 70) { pen.Color = tone.WithAlpha((byte)(255 * .45 * (1 - dd / 70))); c.DrawLine(pts[i], pts[j], pen); }
                    }
                using (var p = Fill(tone)) foreach (var pt in pts) c.DrawCircle(pt, 1.8f, p);
                break;
            }
            case "matrix":
            {
                using (var p = Fill(C("#020804"))) c.DrawRect(all, p);
                const float step = 15;
                int columns = (int)(w / 13) + 1;
                var ds = Dots(kind, Math.Max(1, columns));
                using var font = new SKFont(Katakana.Value, 12);
                using var paint = new SKPaint { IsAntialias = true };
                for (int col = 0; col < columns; col++)
                {
                    var d = ds[col]; int length = 8 + (int)(d.S * 18);
                    double head = Frac(d.Y + travel * (.12 + .1 * d.Z)) * (h + length * step);
                    for (int k = 0; k < length; k++)
                    {
                        float y = (float)(head - k * step);
                        if (y < -step || y > h + step) continue;
                        char glyph = (char)(0x30A0 + (int)(Frac(d.X * 97 + k * .37 + Math.Floor(travel * 3) * .13) * 90));
                        paint.Color = k == 0 ? C("#D8FFE0").WithAlpha(230) : C("#28FF78").WithAlpha((byte)(255 * .75 * (1 - (double)k / length)));
                        c.DrawText(glyph.ToString(), col * 13, y + 12, font, paint);
                    }
                }
                break;
            }
            case "clouds":
            {
                double hour = DateTime.Now.TimeOfDay.TotalHours;
                (SKColor top, SKColor bottom) sky = hour < 6 || hour >= 21 ? (C("#060B1A"), C("#16264A")) : hour < 9 ? (C("#3A5A8C"), C("#F2B48C")) : hour < 18 ? (C("#1C3D6E"), C("#8FB3D9")) : (C("#2A1E4A"), C("#E88A5A"));
                using (var sh = Vertical(0, h, sky.top, sky.bottom)) using (var p = new SKPaint { Shader = sh }) c.DrawRect(all, p);
                bool night = hour < 6 || hour >= 21;
                foreach (var d in Dots(kind, 9))
                {
                    float x = (float)(Frac(d.X + travel * (.015 + .02 * d.S)) * (w + 160) - 80), y = (float)(h * (.08 + .85 * d.Y));
                    for (int puff = 0; puff < 5; puff++)
                    {
                        float s = (float)(18 + 16 * d.Z + (puff % 2) * 6);
                        Glow(c, x + puff * 20, y + (float)Math.Sin(puff) * 6, s * 1.4f, s, night ? C("#8C96B4") : SKColors.White, night ? .25 : .55);
                    }
                }
                break;
            }
            case "sunset":
            {
                float horizon = h * .58f;
                using (var sh = Vertical(0, horizon, C("#1A0530"), C("#4A0C58"))) using (var p = new SKPaint { Shader = sh }) c.DrawRect(0, 0, w, horizon, p);
                using (var p = Fill(C("#07020E"))) c.DrawRect(0, horizon, w, h - horizon, p);
                float sun = Math.Min(w, h) * .24f, sy = horizon - sun * .35f;
                c.Save(); c.ClipRect(new SKRect(0, 0, w, horizon));
                using (var sh = Vertical(sy - sun, sy + sun, C("#FFD23A").WithAlpha(153), C("#FF3FA8").WithAlpha(153))) using (var p = new SKPaint { IsAntialias = true, Shader = sh }) c.DrawCircle(w / 2, sy, sun, p);
                using (var p = Fill(C("#4A0C58"))) for (int i = 0; i < 5; i++) c.DrawRect(w / 2 - sun, sy + sun * (.1f + i * .16f), sun * 2, 2 + i * 1.4f, p);
                c.Restore();
                using var pen = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(255, 79, 216, 120) };
                for (int j = -12; j <= 12; j++) c.DrawLine(w / 2 + j * w * .03f, horizon, w / 2 + j * w * .22f, h, pen);
                double shift = Frac(travel * .5);
                for (int k = 0; k < 12; k++) { float tt = (float)((k + shift) / 12.0), y = horizon + (h - horizon) * tt * tt; c.DrawLine(0, y, w, y, pen); }
                break;
            }
        }
    }
}
