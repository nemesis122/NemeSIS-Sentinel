using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>The NemeSIS originals: heroes new in Sentinel, drawn like the Lumen classics in a 360-wide space.</summary>
public sealed partial class LumenHero
{
    private double LvOf(Item i, double fill) => Fx.Level("lumen/" + hero + "/" + i.Key, Math.Clamp(fill, 0, 1), t, false).Fill;
    private static double TempFill(Item i) => i.Temp is double d && double.IsFinite(d) ? Math.Clamp(d / 100, 0, 1) : i.Fill;
    private static double LoadFill(Item i) => i.Big ? (double.IsFinite(i.Load) ? i.Load : 0) : i.Fill;

    // ---------------------------------------------------------------- Thermometers: glass, red spirit, paper scale
    private void Thermometers(List<Item> items)
    {
        var board = Box(6, 4, 348, 254);
        // a black glass board with a soft sheen and a fine light edge (was a light beige board)
        Fill(board, 14, V(board, (Back(new SKColor(0x1C, 0x1E, 0x26)), 0), (Back(new SKColor(0x08, 0x09, 0x0C)), 1)));
        Fill(Box(6, 4, 348, 60), 14, V(Box(6, 4, 348, 60), (W(26), 0), (W(0), 1)));
        Stroke(board, 14, Back(new SKColor(0xFF, 0xFF, 0xFF, 50)), 1.2f);
        var ink2 = new SKColor(0xC8, 0xCE, 0xD8);
        var xs = Centres(items.Count, 72);
        const float top = 40, bot = 196;
        for (int k = 0; k < items.Count; k++)
        {
            var i = items[k]; float x = xs[k];
            // scale
            for (int n = 0; n <= 10; n++)
            {
                float y = bot - (bot - top) * n / 10f;
                Line(x + 10, y, x + (n % 5 == 0 ? 24 : 18), y, A(ink2, .85), n % 5 == 0 ? 1.6f : 1);
                if (n % 5 == 0 && k == 0) Text($"{n * 10}", x + 27, y + 3, Fonts.Exo, 7.5f, ink2, Align.Left);
            }
            // glass
            Fill(Box(x - 7, top - 12, 14, bot - top + 22), 7, W(190));
            Oval(x, bot + 18, 15, 15, W(190));
            var col = Col(i);
            float f = (float)LvOf(i, TempFill(i)), my = bot - (bot - top) * f;
            var stem = Box(x - 3.2f, my, 6.4f, bot - my + 14);
            Fill(Box(x - 6, my, 12, bot - my + 14), 6, A(col, .25));
            Fill(stem, 0, Hz(stem, (Darker(col, .3), 0), (Lighter(col, .35), .45f), (Darker(col, .3), 1)));
            Oval(x, bot + 18, 11, 11, Rad(x - 4, bot + 14, 14, 14, (Lighter(col, .5), 0), (col, .55f), (Darker(col, .4), 1)));
            Line(x - 4.5f, top - 4, x - 4.5f, bot - 4, W(130), 1.4f);
            Effects(i, Box(x - 16, top, 32, bot - top + 30), my, k * 3 + 1);
            Text(i.Value, x, 24, Fonts.Exo, i.Big ? 17 : 15, Palette.Warned(SKColors.White, K(i)), maxW: 66);
            Text(i.Caption, x, 252, Fonts.ExoSemi, 10.5f, Col(i), maxW: 66);
        }
    }

    // ---------------------------------------------------------------- Oscilloscope: green phosphor, load history as a trace
    private static readonly Dictionary<string, (List<double> V, float Last)> scopeHist = new();
    private double[] Trace(string key, double now)
    {
        const int N = 90;
        if (!animate)
        {   // still pictures: a calm made-up history that ends at the current value
            var rnd = new Random(StableSeed(key)); // the same picture in every run (string hash codes change per run)
            double v = Math.Clamp(now - .25 + rnd.NextDouble() * .2, 0, 1); var arr = new double[N];
            for (int n = 0; n < N; n++) { v = Math.Clamp(v + (rnd.NextDouble() - .5) * .09 + (now - v) * .03, 0, 1); arr[n] = v; }
            arr[^1] = now; return arr;
        }
        lock (scopeHist)
        {
            if (!scopeHist.TryGetValue(key, out var h) || t < h.Last || t - h.Last > 30) { h = (new List<double>(), t - 1); }
            while (t - h.Last >= .25f) { h.V.Add(now); h.Last += .25f; }
            if (h.V.Count > N) h.V.RemoveRange(0, h.V.Count - N);
            scopeHist[key] = h;
            // until enough has been measured, the line starts flat at the first value
            var arr = new double[N]; int pad = N - h.V.Count; double first = h.V.Count > 0 ? h.V[0] : now;
            for (int n = 0; n < N; n++) arr[n] = n < pad ? first : h.V[n - pad];
            arr[^1] = now;
            return arr;
        }
    }
    private static int StableSeed(string key)
    {
        uint h = 2166136261;
        foreach (char c in key) h = (h ^ c) * 16777619;
        return (int)(h & 0xFFFF);
    }
    private void Scope(List<Item> items)
    {
        var body = Box(4, 4, 352, 206);
        Fill(body, 16, V(body, (Back(new SKColor(0x5A, 0x5C, 0x62)), 0), (Back(new SKColor(0x26, 0x27, 0x2B)), 1)));
        Stroke(body, 16, W(30), 1);
        var scr = Box(14, 14, 252, 170);
        Fill(scr, 18, Rad(scr.MidX, scr.MidY, 170, 130, (new SKColor(0x0E, 0x2C, 0x16), 0), (new SKColor(0x02, 0x07, 0x04), 1)));
        var ph = new SKColor(0x6A, 0xFF, 0x8A);
        for (int n = 1; n < 10; n++) Line(scr.Left + n * scr.Width / 10, scr.Top + 4, scr.Left + n * scr.Width / 10, scr.Bottom - 4, A(ph, .13), .8f);
        for (int n = 1; n < 8; n++) Line(scr.Left + 4, scr.Top + n * scr.Height / 8, scr.Right - 4, scr.Top + n * scr.Height / 8, A(ph, .13), .8f);
        var traces = items.Where(i => i.Big).ToList();
        if (traces.Count == 0) traces = items.Take(1).ToList();
        float laneH = (scr.Height - 16) / traces.Count;
        c.Save(); c.ClipRoundRect(new SKRoundRect(scr, 18), antialias: true);
        for (int k = 0; k < traces.Count; k++)
        {
            var i = traces[k]; var col = Palette.Warned(Col(i), K(i));
            float y0 = scr.Top + 8 + laneH * (k + 1) - 6, amp = laneH - 22;
            var v = Trace(hero + "/" + i.Key, LoadFill(i));
            using var path = new SKPath();
            for (int n = 0; n < v.Length; n++)
            {
                float x = scr.Right - 8 - (v.Length - 1 - n) * (scr.Width - 16) / 89f, y = y0 - (float)v[n] * amp;
                if (n == 0) path.MoveTo(x, y); else path.LineTo(x, y);
            }
            using (var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, Color = A(col, .4), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }) c.DrawPath(path, g);
            Stroke(path, Lighter(col, .35), 1.8f);
            if (v.Length > 0) { float yy = y0 - (float)v[^1] * amp; Glow(scr.Right - 8, yy, 12, 12, col, .8); Oval(scr.Right - 8, yy, 2.6f, 2.6f, Lighter(col, .7)); }
            Text($"{i.Caption} {Pct(LoadFill(i))}", scr.Left + 12, y0 - amp - 2, Fonts.Exo, 11.5f, col, Align.Left);
            Text(i.Value, scr.Right - 12, y0 - amp - 2, Fonts.Exo, 11.5f, Palette.Warned(pal.Value, K(i)), Align.Right);
            Effects(i, new SKRect(scr.Left, y0 - amp, scr.Right, y0), y0 - amp, k * 3 + 1);
        }
        c.Restore();
        Fill(scr, 18, Rad(scr.MidX, scr.MidY, 175, 120, (SKColors.Transparent, .6f), (new SKColor(0, 0, 0, 150), 1)));
        Stroke(scr, 18, new SKColor(0x10, 0x10, 0x12), 3);
        // right panel: two knobs and the other parts
        for (int n = 0; n < 2; n++)
        {
            float cx = 294 + n * 40, cy = 34;
            Oval(cx, cy, 15, 15, Rad(cx - 4, cy - 5, 20, 20, (new SKColor(0x9A, 0x9C, 0xA2), 0), (new SKColor(0x22, 0x23, 0x26), 1)));
            double a = (n == 0 ? 2.2 : 4.1) + (animate ? Math.Sin(t * .3 + n) * .1 : 0);
            Line(cx, cy, cx + (float)Math.Cos(a) * 10, cy + (float)Math.Sin(a) * 10, W(220), 2);
        }
        var rest = items.Where(i => !traces.Contains(i)).ToList();
        for (int k = 0; k < rest.Count; k++)
        {
            var i = rest[k]; float y = 76 + k * 34;
            Text(i.Caption, 314, y, Fonts.ExoSemi, 10.5f, Col(i), maxW: 72);
            Text(i.Value, 314, y + 16, Fonts.Exo, 14, Palette.Warned(pal.Value, K(i)), maxW: 72);
        }
        Text("SENTINEL SCOPE", 140, 202, Fonts.Orbitron, 8.5f, new SKColor(0xD8, 0xDA, 0xDE));
    }

    // ---------------------------------------------------------------- Energy Blades: length = load, colour = temperature
    private void Blades(List<Item> items)
    {
        int n = items.Count; float rowH = Math.Min(48, 220f / n), y0 = (226 - rowH * n) / 2 + rowH * .62f;
        for (int k = 0; k < n; k++)
        {
            var i = items[k]; float y = y0 + k * rowH;
            var col = i.Temp != null && set.TempGradient ? Palette.Warned(Fx.TempColour(i.Temp), K(i)) : Col(i);
            var hilt = Box(6, y - 8, 64, 16);
            Fill(hilt, 4, V(hilt, (new SKColor(0x4C, 0x50, 0x5A), 0), (new SKColor(0xDA, 0xDE, 0xE6), .4f), (new SKColor(0x2C, 0x2E, 0x34), 1)));
            for (int g = 0; g < 5; g++) Line(16 + g * 9, y - 7, 16 + g * 9, y + 7, new SKColor(0x16, 0x16, 0x1A), 2.5f);
            Oval(64, y, 3, 3, Lighter(col, .4));
            float f = (float)LvOf(i, LoadFill(i)), x1 = 76 + Math.Max(4, 214 * f);
            float flick = animate ? 1 + .06f * (float)Math.Sin(t * 37 + k * 2.1) * (float)Math.Sin(t * 11 + k) : 1;
            using (var gl = new SKPaint { IsAntialias = true, Color = A(col, .55), StrokeWidth = 16 * flick, StrokeCap = SKStrokeCap.Round, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 7) }) c.DrawLine(76, y, x1, y, gl);
            using (var mid = new SKPaint { IsAntialias = true, Color = A(Lighter(col, .3), .9), StrokeWidth = 8, StrokeCap = SKStrokeCap.Round }) c.DrawLine(76, y, x1, y, mid);
            using (var core = new SKPaint { IsAntialias = true, Color = Mx(col, SKColors.White, .88), StrokeWidth = 4, StrokeCap = SKStrokeCap.Round }) c.DrawLine(76, y, x1, y, core);
            Effects(i, Box(76, y - 14, x1 - 76, 28), y - 4, k * 3 + 1);
            Text(i.Caption, 8, y - 12, Fonts.ExoSemi, 10.5f, pal.Label, Align.Left);
            Text(i.Value, 354, y + 6, Fonts.Exo, i.Big ? 18 : 15.5f, Palette.Warned(pal.Value, K(i)), Align.Right, maxW: 58);
        }
    }

    // ---------------------------------------------------------------- Car Dashboard: rev counters (needle = load), fuel bars for the rest
    private void Gauge(float cx, float cy, float r, Item i, double v)
    {
        var accent = Palette.Warned(Col(i), K(i));
        Oval(cx, cy, r + 8, r + 8, Diag(Box(cx - r, cy - r, 2 * r, 2 * r), (new SKColor(70, 74, 84), 0), (new SKColor(210, 214, 222), .35f), (new SKColor(110, 115, 128), .7f), (new SKColor(46, 49, 56), 1)));
        Oval(cx, cy, r, r, Rad(cx, cy - r * .3f, r * 1.3f, r * 1.3f, (new SKColor(0x24, 0x26, 0x2E), 0), (new SKColor(0x07, 0x08, 0x0B), 1)));
        const float a0 = 135, sweep = 270;
        using (var red = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = r * .09f, Color = new SKColor(0xFF, 0x30, 0x40, 220) })
            c.DrawArc(new SKRect(cx - r * .8f, cy - r * .8f, cx + r * .8f, cy + r * .8f), a0 + sweep * .8f, sweep * .2f, false, red);
        using var num = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = r * .17f, Color = W(225), TextAlign = SKTextAlign.Center };
        for (int n = 0; n <= 50; n++)
        {
            double a = (a0 + sweep * n / 50.0) * Math.PI / 180; float r1 = n % 5 == 0 ? r * .7f : r * .79f;
            Line(cx + (float)Math.Cos(a) * r1, cy + (float)Math.Sin(a) * r1, cx + (float)Math.Cos(a) * r * .88f, cy + (float)Math.Sin(a) * r * .88f, W(n % 5 == 0 ? (byte)235 : (byte)150), n % 5 == 0 ? 1.8f : .8f);
            if (n % 5 == 0) c.DrawText((n / 5).ToString(), cx + (float)Math.Cos(a) * r * .55f, cy + (float)Math.Sin(a) * r * .55f + r * .06f, num);
        }
        using (var unit = new SKPaint { IsAntialias = true, Typeface = Fonts.Orbitron, TextSize = r * .1f, Color = A(accent, .9), TextAlign = SKTextAlign.Center }) c.DrawText("x1000 RPM", cx, cy + r * .32f, unit);
        double an = (a0 + sweep * Math.Clamp(v, 0, 1)) * Math.PI / 180;
        float nx = cx + (float)Math.Cos(an) * r * .86f, ny = cy + (float)Math.Sin(an) * r * .86f;
        using (var sh = new SKPaint { IsAntialias = true, Color = A(accent, .5), StrokeWidth = 7, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }) c.DrawLine(cx, cy, nx, ny, sh);
        Line(cx - (float)Math.Cos(an) * r * .15f, cy - (float)Math.Sin(an) * r * .15f, nx, ny, accent, 2.6f);
        Oval(cx, cy, 8, 8, Diag(Box(cx - 8, cy - 8, 16, 16), (new SKColor(210, 214, 222), 0), (new SKColor(60, 64, 72), 1)));
        Oval(cx, cy - r * .45f, r * .78f, r * .42f, V(Box(cx - r, cy - r, 2 * r, r), (W(30), 0), (W(0), 1)));
        Text(i.Value, cx, cy + r * .66f, Fonts.Exo, 15, Palette.Warned(pal.Value, K(i)), maxW: r * 1.2f);
        Text(i.Caption, cx, cy - r - 14, Fonts.Orbitron, 10.5f, accent, maxW: r * 1.6f);
        Effects(i, Box(cx - r, cy - r, 2 * r, 2 * r), cy, (int)cx);
    }
    private void Dashboard(List<Item> items)
    {
        var panel = Box(2, 2, 356, 242);
        Fill(panel, 18, Back(new SKColor(0x14, 0x15, 0x19)));
        c.Save(); c.ClipRoundRect(new SKRoundRect(panel, 18), antialias: true);
        for (int n = -12; n < 30; n++) Line(n * 14, 0, n * 14 + 240, 246, W(7), 3);
        c.Restore();
        var big = items.Where(i => i.Big).ToList(); var small = items.Where(i => !i.Big).ToList();
        var xs = big.Count == 1 ? new[] { 180f } : new[] { 92f, 268f };
        for (int k = 0; k < big.Count && k < 2; k++) Gauge(xs[k], 112, 74, big[k], LvOf(big[k], LoadFill(big[k])));
        for (int k = 0; k < small.Count && k < 3; k++)
        {
            var i = small[k]; float y = 206 + k * 14 - (small.Count - 1) * 4;
            Text(i.Caption, 30, y + 4, Fonts.ExoSemi, 9.5f, pal.Label, Align.Left, maxW: 40);
            var bar = Box(80, y - 3.5f, 200, 7);
            Fill(bar, 3.5f, W(22));
            float f = (float)LvOf(i, i.Fill); var col = Col(i);
            var fr = Box(80, y - 3.5f, Math.Max(7, 200 * f), 7);
            Fill(fr, 3.5f, Hz(bar, (new SKColor(0x2E, 0xE6, 0xA6), 0), (new SKColor(0xFF, 0xC4, 0x3D), .6f), (new SKColor(0xFF, 0x30, 0x40), 1)));
            Text(i.Value, 334, y + 4, Fonts.Exo, 11.5f, Palette.Warned(pal.Value, K(i)), Align.Right, maxW: 50);
        }
    }
}
