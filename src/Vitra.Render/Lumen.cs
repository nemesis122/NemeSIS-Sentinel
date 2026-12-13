using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>The Lumen classics: fifteen hero designs taken over from Lumen (tubes, holograms, isometric pictures …).
/// Each is drawn in a 360-wide space of its own height and scaled into the hero area.</summary>
public static class LumenArt
{
    public const float Width = 360;
    private static readonly Dictionary<string, SKImage?> parts = new();

    /// <summary>The height of a hero's drawing space (0 = not a Lumen classic).</summary>
    public static float Height(string hero) => hero switch
    {
        "l-eqtube" => 226, "l-hextube" => 226, "l-liquid" => 250, "l-glasstubes" => 258, "l-holopads" => 288,
        "l-holotowers" => 258, "l-isored" => 292, "l-isoflow" => 250, "l-lava" => 262, "l-prism" => 216,
        "l-potion" => 246, "l-spheres" => 274, "l-loop" => 200, "l-crystal" => 218, "l-metal" => 176,
        "l-thermo" => 262, "l-scope" => 214, "l-blades" => 226, "l-dash" => 246,
        "l-aurora" => 250, "l-rain" => 250, "l-jacob" => 262, "l-waterfall" => 250,
        "l-galaxy" => 250, "l-orb" => 262, "l-ocean" => 250,
        "a-tubes" => 226, "a-manifold" => 250, "a-coil" => 226, "a-bank" => 236, "a-utube" => 250, "a-flow" => 226, "a-rings" => 222, "a-helix" => 226, "a-thermo" => 222,
        "g-hardline" => 250, "g-pumpres" => 230, "g-syringe" => 250, "g-sight" => 208, "g-cryo" => 234, "g-ferro" => 224, "g-distro" => 250, "g-chip" => 250,
        "g-engine" => 228, "g-flowwheel" => 204, "g-column" => 236, "g-cells" => 232, _ => hero.StartsWith("v-") ? 330 : hero.StartsWith("x-") ? 272 : 0,
    };
    public static bool Has(string hero) => Height(hero) > 0;
    /// <summary>Lumen classics with a liquid (slosh, steam, frost, sparks).</summary>
    public static readonly HashSet<string> Liquids = new() { "l-eqtube", "l-hextube", "l-liquid", "l-glasstubes", "l-lava", "l-potion", "l-spheres", "l-loop",
        "a-tubes", "a-manifold", "a-coil", "a-utube", "a-flow", "a-rings", "a-helix", "a-thermo", "g-pumpres", "g-syringe", "g-sight", "g-cryo", "g-cells", "g-chip" };

    /// <summary>An isometric hardware picture: art = cpu, gpu, ram, ssd; tint = base, red, gold, metal.</summary>
    public static SKImage? Part(string art, string tint)
    {
        string key = art + "_" + tint;
        lock (parts)
        {
            if (parts.TryGetValue(key, out var img)) return img;
            using Stream? s = typeof(LumenArt).Assembly.GetManifestResourceStream("lumen/" + key + ".webp");
            img = s == null ? null : SKImage.FromEncodedData(SKData.Create(s));
            parts[key] = img;
            return img;
        }
    }

    public static SKColor[] Colours(string hero) => (hero switch
    {
        "l-eqtube" => new[] { "#4AC8FF", "#7A6AFF", "#C04AFF", "#FF4A9A" },
        "l-hextube" => new[] { "#FF7A2A", "#2A7AFF", "#18C47A", "#B04AFF" },
        "l-liquid" => new[] { "#40DCC8", "#B57CFF", "#FFAA3C", "#5AA9FF" },
        "l-glasstubes" => new[] { "#FF6A3D", "#3DA5FF", "#3DFFA8", "#FFC93D" },
        "l-holopads" => new[] { "#3DE7FF", "#B57CFF", "#4DFFA8", "#FFB84D" },
        "l-lava" => new[] { "#FF8A3C", "#FF4FD8", "#B57CFF", "#40DCC8" },
        "l-prism" => new[] { "#FFC531", "#FFE08A", "#FF9A2E", "#FFF0C0" },
        "l-loop" => new[] { "#2FD6E0", "#3DA5FF", "#3DDC97", "#FFC233" },
        "l-crystal" => new[] { "#7AB8FF", "#C07AFF", "#3EE08F", "#FFB04A" },
        "l-metal" => new[] { "#E8EBEF", "#C9CED6", "#AEB4BC", "#9AA1AA" },
        "l-isored" => new[] { "#FF2E3E", "#FF2E3E", "#FF2E3E", "#FF2E3E" },
        "l-thermo" => new[] { "#E0202E", "#E0202E", "#E0202E", "#E0202E" },
        "l-dash" => new[] { "#FF4D2E", "#FF4D2E", "#8A5CFF", "#3DA5FF" },
        "l-scope" => new[] { "#6AFF8A", "#FFD43D", "#4DE8FF", "#FF7AD8" },
        "a-tubes" or "a-manifold" or "a-coil" or "a-bank" or "a-utube" or "a-flow" or "a-rings" or "a-helix" or "a-thermo" => new[] { "#3CE6C8", "#FF788C", "#8FA0FF", "#FFD23C" },
        "g-hardline" or "g-distro" => new[] { "#3CE6FF", "#FF50C8", "#5AFF96", "#FFC846" },
        "g-pumpres" => new[] { "#78FFDC", "#FF8CBE", "#A4B4FF", "#FFD98A" },
        "g-syringe" or "g-chip" or "g-cells" => new[] { "#50E6FF", "#FF5ABE", "#78FF96", "#FFC846" },
        "g-sight" or "g-flowwheel" or "g-engine" or "g-column" => new[] { "#3CDCFF", "#FF9640", "#78FF96", "#C88CFF" },
        "g-cryo" => new[] { "#78DCFF", "#BEAAFF", "#8CFFE6", "#DCF0FF" },
        "g-ferro" => new[] { "#FFC878", "#FF8C5A", "#78DCFF", "#C8A0FF" },
        _ => new[] { "#FF7A45", "#3DA5FF", "#3DDC97", "#FFC233" },
    }).Select(h => SKColor.Parse(h)).ToArray();
}

/// <summary>Draws one Lumen classic hero with live values.</summary>
public sealed partial class LumenHero
{
    private readonly SKCanvas c;
    private readonly Readout r;
    private readonly Palette pal;
    private readonly Ink ink;
    private readonly float t;
    private readonly bool animate;
    private readonly VitraSettings set;
    private string hero = "";
    private float s = 1, ox, oy, minText;
    private bool liquid;
    private readonly List<(string Text, float X, float Y, SKTypeface Tf, float Size, SKColor Col, Align Al, float MaxW, bool Glow)> texts = new();

    public LumenHero(SKCanvas canvas, Readout readout, Palette palette, Ink ink, float time, bool animate, VitraSettings settings)
    {
        c = canvas; r = readout; pal = palette; this.ink = ink; this.animate = animate; t = animate ? time : 1.3f; set = settings;
    }

    private sealed record Item(string Key, string Caption, string Value, double Fill, double? Temp, double Load, string Art, int Colour)
    {
        public bool Big => Art is "cpu" or "gpu";
    }

    private static string Deg(double? v) => v is double d && double.IsFinite(d) ? Math.Round(d).ToString("0") + "°" : "—";
    private static string Pct(double f) => double.IsFinite(f) ? Math.Round(f * 100).ToString("0") + " %" : "—";

    private List<Item> Items()
    {
        var list = new List<Item>();
        double cpuLoad = r.CpuRows.FirstOrDefault(x => x.Key == "cpu.load")?.Fill ?? 0;
        double gpuLoad = r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"))?.Fill ?? 0;
        if (r.Cpu is Hero hc) list.Add(new("cpu", "CPU", Deg(hc.Temp), hc.Fill, hc.Temp, cpuLoad, "cpu", 0));
        if (r.Gpu is Hero hg) list.Add(new("gpu", "GPU", Deg(hg.Temp), hg.Fill, hg.Temp, gpuLoad, "gpu", 1));
        if (r.Ram is Row ram) list.Add(new("ram", "RAM", Pct(ram.Fill), ram.Fill, null, 0, "ram", 2));
        int i = 0;
        foreach (var d in r.Drives)
        {
            if (list.Count >= 5 || i >= 2) break;
            string cap = string.IsNullOrWhiteSpace(d.Letters) ? "SSD" : d.Letters.Split(' ', StringSplitOptions.RemoveEmptyEntries)[0];
            list.Add(new("drive" + i, cap, d.Temp is double dt ? Deg(dt) : Pct(d.Fill), d.Temp is double x ? Math.Clamp(x / 100, 0, 1) : d.Fill, d.Temp, 0, "ssd", 3));
            i++;
        }
        return list;
    }

    // ---------------------------------------------------------------- colours, levels, motion
    private SKColor Col(Item i)
    {
        var cs = LumenArt.Colours(hero);
        SKColor b = cs[Math.Min(i.Colour, cs.Length - 1)];
        if (set.TempGradient && i.Temp != null && hero is not ("l-metal" or "l-prism" or "l-isored" or "l-thermo" or "l-scope" or "l-dash") && !OwnColours) b = Fx.TempColour(i.Temp);
        return Palette.Warned(b, K(i));
    }
    /// <summary>Aurora Glass and Glass tech keep their own colours; a hot part still turns red.</summary>
    private bool OwnColours => hero.StartsWith("a-") || hero.StartsWith("g-");
    private double K(Item i) => i.Temp != null ? pal.TempK(i.Temp) : 0;
    private double Lv(Item i) => Fx.Level("lumen/" + hero + "/" + i.Key, Math.Clamp(i.Fill, 0, 1), t, animate && set.FxSlosh && liquid).Fill;
    /// <summary>Dark glass fills follow the opacity setting, so the sidebar can be fully see-through.</summary>
    private SKColor Back(SKColor col) => col.WithAlpha((byte)(col.Alpha * Math.Clamp(pal.Opacity, 0, 1)));

    private sealed class Mo
    {
        public double Phase, Speed;
        public (float X, float Y, float R)[] B = Array.Empty<(float, float, float)>();
        public double Run(double a, double b = 0) => Phase * (a + b * .5);
    }
    private Mo M(int seed, int bubbles = 6)
    {
        var rnd = new Random(seed * 31 + 7);
        double p0 = rnd.NextDouble() * Math.PI * 2, sp = 2.2 + rnd.NextDouble() * 1.4;
        var m = new Mo { Speed = sp, Phase = p0 + t * sp };
        m.B = new (float, float, float)[bubbles];
        for (int k = 0; k < bubbles; k++)
        {
            float x = .2f + .6f * (float)rnd.NextDouble(), y0 = (float)rnd.NextDouble(), bs = .5f + (float)rnd.NextDouble() * .7f, rad = 1.4f + (float)rnd.NextDouble() * 1.8f;
            float y = (y0 + t * bs * .245f) % 1f;
            m.B[k] = (x, y, rad);
        }
        return m;
    }

    // ---------------------------------------------------------------- drawing helpers (design coordinates)
    private static SKColor A(SKColor col, double a) => col.WithAlpha((byte)Math.Round(Math.Clamp(a, 0, 1) * 255));
    private static SKColor W(byte a) => new(255, 255, 255, a);
    private static SKColor Mx(SKColor a, SKColor b, double k)
    {
        float f = (float)Math.Clamp(k, 0, 1); byte L(byte x, byte y) => (byte)Math.Round(x + (y - x) * f);
        return new SKColor(L(a.Red, b.Red), L(a.Green, b.Green), L(a.Blue, b.Blue), L(a.Alpha, b.Alpha));
    }
    private static SKColor Lighter(SKColor col, double k) => Mx(col, SKColors.White.WithAlpha(col.Alpha), k);
    private static SKColor Darker(SKColor col, double k) => Mx(col, SKColors.Black.WithAlpha(col.Alpha), k);
    private static SKColor Hex(string h) => SKColor.Parse(h);
    private static SKPoint P(double x, double y) => new((float)x, (float)y);

    private static SKShader V(SKRect r, params (SKColor C, float At)[] st) =>
        SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top), new SKPoint(r.Left, r.Bottom), st.Select(x => x.C).ToArray(), st.Select(x => x.At).ToArray(), SKShaderTileMode.Clamp);
    private static SKShader Hz(SKRect r, params (SKColor C, float At)[] st) =>
        SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top), new SKPoint(r.Right, r.Top), st.Select(x => x.C).ToArray(), st.Select(x => x.At).ToArray(), SKShaderTileMode.Clamp);
    private static SKShader Diag(SKRect r, params (SKColor C, float At)[] st) =>
        SKShader.CreateLinearGradient(new SKPoint(r.Left, r.Top), new SKPoint(r.Right, r.Bottom), st.Select(x => x.C).ToArray(), st.Select(x => x.At).ToArray(), SKShaderTileMode.Clamp);
    /// <summary>An elliptical radial gradient filling the ellipse (cx, cy, rx, ry).</summary>
    private static SKShader Rad(float cx, float cy, float rx, float ry, params (SKColor C, float At)[] st) =>
        SKShader.CreateRadialGradient(new SKPoint(cx, cy), Math.Max(.1f, rx), st.Select(x => x.C).ToArray(), st.Select(x => x.At).ToArray(), SKShaderTileMode.Clamp, SKMatrix.CreateScale(1, Math.Max(.01f, ry / Math.Max(.1f, rx)), cx, cy));

    private void Fill(SKPath p, SKColor col) { using var pt = new SKPaint { IsAntialias = true, Color = col }; c.DrawPath(p, pt); }
    private void Fill(SKPath p, SKShader sh) { using (sh) using (var pt = new SKPaint { IsAntialias = true, Shader = sh }) c.DrawPath(p, pt); }
    private void Stroke(SKPath p, SKColor col, float w, SKPathEffect? fx = null)
    {
        using var pt = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, Color = col, StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round, PathEffect = fx };
        c.DrawPath(p, pt); fx?.Dispose();
    }
    private void Fill(SKRect r, float rad, SKColor col) { using var pt = new SKPaint { IsAntialias = true, Color = col }; c.DrawRoundRect(r, rad, rad, pt); }
    private void Fill(SKRect r, float rad, SKShader sh) { using (sh) using (var pt = new SKPaint { IsAntialias = true, Shader = sh }) c.DrawRoundRect(r, rad, rad, pt); }
    private void Stroke(SKRect r, float rad, SKColor col, float w) { using var pt = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, Color = col }; c.DrawRoundRect(r, rad, rad, pt); }
    private void Oval(float cx, float cy, float rx, float ry, SKColor col) { using var pt = new SKPaint { IsAntialias = true, Color = col }; c.DrawOval(cx, cy, rx, ry, pt); }
    private void Oval(float cx, float cy, float rx, float ry, SKShader sh) { using (sh) using (var pt = new SKPaint { IsAntialias = true, Shader = sh }) c.DrawOval(cx, cy, rx, ry, pt); }
    private void OvalLine(float cx, float cy, float rx, float ry, SKColor col, float w, SKPathEffect? fx = null)
    {
        using var pt = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, Color = col, PathEffect = fx };
        c.DrawOval(cx, cy, rx, ry, pt); fx?.Dispose();
    }
    private void Line(float x1, float y1, float x2, float y2, SKColor col, float w) { using var pt = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, Color = col, StrokeCap = SKStrokeCap.Round }; c.DrawLine(x1, y1, x2, y2, pt); }
    private void Glow(float cx, float cy, float rx, float ry, SKColor col, double a) => Oval(cx, cy, rx, ry, Rad(cx, cy, rx, ry, (A(col, a), 0), (A(col, 0), 1)));
    private static SKPath Poly(params SKPoint[] p) { var path = new SKPath(); path.AddPoly(p, true); return path; }
    private static SKPath RR(SKRect r, float rad) { var p = new SKPath(); p.AddRoundRect(r, rad, rad); return p; }
    private static SKPath Ell(SKRect r) { var p = new SKPath(); p.AddOval(r); return p; }
    private static SKRect Box(float x, float y, float w, float h) => new(x, y, x + w, y + h);
    private static SKRect Deflate(SKRect r, float d) => new(r.Left + d, r.Top + d, r.Right - d, r.Bottom - d);

    private void Image(SKImage? img, SKRect into, float alpha = 1)
    {
        if (img == null) return;
        float k = Math.Min(into.Width / img.Width, into.Height / img.Height), w = img.Width * k, h = img.Height * k;
        var dst = new SKRect(into.MidX - w / 2, into.MidY - h / 2, into.MidX + w / 2, into.MidY + h / 2);
        using var p = new SKPaint { FilterQuality = SKFilterQuality.High, IsAntialias = true, Color = SKColors.White.WithAlpha((byte)(255 * alpha)) };
        c.DrawImage(img, dst, p);
    }

    private void Text(string text, float x, float y, SKTypeface tf, float size, SKColor col, Align al = Align.Center, float maxW = 0, bool glow = false) =>
        texts.Add((text, x, y + tdy, tf, size, col, al, maxW, glow));

    /// <summary>A liquid with a waving surface inside clip, filled from bottom up to top (Lumen's ArtMotion.Liquid).</summary>
    private float waveK = 1;
    private void Liquid(SKPath clip, SKRect box, float top, float bottom, SKColor col, float amp, Mo m)
    {
        amp *= waveK;
        c.Save(); c.ClipPath(clip, antialias: true);
        using (var body = new SKPath())
        {
            body.MoveTo(box.Left - 2, top);
            for (int i = 1; i <= 18; i++) body.LineTo(box.Left - 2 + (box.Width + 4) * i / 18, top + (float)Math.Sin(m.Phase + i * .5) * amp);
            body.LineTo(box.Right + 2, bottom + 2); body.LineTo(box.Left - 2, bottom + 2); body.Close();
            Fill(body, Hz(new SKRect(box.Left - 2, top, box.Right + 2, bottom), (Mx(col, SKColors.Black, .45), 0), (Mx(col, SKColors.White, .22), .38f), (col, .62f), (Mx(col, SKColors.Black, .5), 1)));
        }
        var glowR = new SKRect(box.Left, top - box.Width * .4f, box.Right, top);
        Fill(glowR, 0, V(glowR, (A(col, 0), 0), (A(col, .25), 1)));
        using (var wave = new SKPath())
        {
            wave.MoveTo(box.Left - 2, top + (float)Math.Sin(m.Phase) * amp);
            for (int i = 1; i <= 18; i++) wave.LineTo(box.Left - 2 + (box.Width + 4) * i / 18, top + (float)Math.Sin(m.Phase + i * .5) * amp);
            Stroke(wave, new SKColor(255, 255, 255, 150), 1.2f);
        }
        float depth = bottom - top;
        if (depth > 8)
            foreach (var b in m.B)
            {
                float y = bottom - b.Y * depth, rr = b.R * Math.Clamp(box.Width / 50, .6f, 1.8f);
                if (y < top + rr + 2) continue;
                OvalLine(box.Left + b.X * box.Width, y, rr, rr, new SKColor(255, 255, 255, 140), 1);
            }
        c.Restore();
    }

    // ---------------------------------------------------------------- the drawings (ported from Lumen)
    private void Capsule(SKRect r, double level, float radius, float amp, SKColor col, Mo m)
    {
        using var glass = RR(r, radius);
        Fill(glass, W(14));
        var inner = Deflate(r, 2.5f);
        using var innerP = RR(inner, Math.Max(0, radius - 2.5f));
        float top = r.Bottom - 2.5f - (r.Height - 5) * (float)Math.Clamp(level, .02, .98);
        Liquid(innerP, inner, top, r.Bottom - 2.5f, col, amp, m);
        Stroke(glass, W(115), 1.2f);
        float sw = Math.Max(1.5f, r.Width * .1f);
        Fill(Box(r.Left + r.Width * .18f, r.Top + radius * .8f, sw, Math.Max(0, r.Height - radius * 1.8f)), sw / 2, W(120));
        Fill(Box(r.Left + r.Width * .72f, r.Top + radius, Math.Max(1, r.Width * .05f), r.Height * .35f), 1, W(55));
    }

    private float EqTube(SKRect a, double level, SKColor col, Mo m)
    {
        var r = Deflate(a, 3);
        double shown = Math.Clamp(level * (.8 + .2 * Math.Sin(m.Phase * 4 + m.Speed * 3)) + .04 * Math.Sin(m.Phase * 7.3), .03, 1);
        Capsule(r, shown, r.Width / 2, 0, col, m);
        double peak = Math.Clamp(level + .07, shown, 1);
        float py = r.Bottom - 2.5f - (r.Height - 5) * (float)peak;
        Fill(Box(r.Left + 2, py - 2, r.Width - 4, 2.5f), 1, Lighter(col, .5));
        return r.Bottom - 2.5f - (r.Height - 5) * (float)shown;
    }

    private float HexTube(SKRect a, double level, SKColor col, Mo m)
    {
        float w = a.Width, h = a.Height, hw = Math.Min(w * .8f, 44) / 2, cx = a.MidX, cap = hw * .4f, top = a.Top + cap + 1, bottom = a.Top + h - cap - 1;
        SKPoint[] Ring(float y) => new[] { P(cx - hw, y), P(cx - hw / 2, y - cap), P(cx + hw / 2, y - cap), P(cx + hw, y), P(cx + hw / 2, y + cap), P(cx - hw / 2, y + cap) };
        using (var body = Poly(P(cx - hw, top), P(cx - hw, bottom), P(cx - hw / 2, bottom + cap), P(cx + hw / 2, bottom + cap), P(cx + hw, bottom), P(cx + hw, top), P(cx + hw / 2, top - cap), P(cx - hw / 2, top - cap)))
        { Fill(body, W(14)); Stroke(body, W(100), 1); }
        float ly = bottom - (bottom - top) * (float)Math.Clamp(level, .03, 1) + (float)Math.Sin(m.Phase) * 1.2f;
        using (var fill = Poly(P(cx - hw + 2, ly), P(cx - hw + 2, bottom), P(cx - hw / 2, bottom + cap - 2), P(cx + hw / 2, bottom + cap - 2), P(cx + hw - 2, bottom), P(cx + hw - 2, ly)))
            Fill(fill, Hz(new SKRect(cx - hw, ly, cx + hw, bottom), (Darker(col, .1), 0), (Darker(col, .5), 1)));
        Fill(new SKRect(cx - hw / 2, ly, cx + hw / 2, bottom + cap - 2), 0, A(Lighter(col, .45), .45));
        foreach (var b in m.B)
        {
            float y = bottom - b.Y * (bottom - ly);
            if (y > ly + 4) OvalLine(cx - hw * .7f + hw * 1.4f * b.X, y, b.R * .8f, b.R * .8f, W(140), 1);
        }
        using (var ring = Poly(Ring(ly))) Fill(ring, A(Lighter(col, .55), .85));
        Line(cx - hw / 2, top + cap, cx - hw / 2, bottom + cap, W(70), 1);
        Line(cx + hw / 2, top + cap, cx + hw / 2, bottom + cap, W(70), 1);
        using (var ringTop = Poly(Ring(top))) Stroke(ringTop, W(70), 1);
        return ly;
    }

    private float LiquidTube(SKRect a, double level, SKColor col, Mo m)
    {
        var glass = Deflate(a, 1); float rr = glass.Width / 2;
        Fill(glass, rr, V(glass, (Back(Hex("#0A0D12")), 0), (Back(Hex("#05070A")), 1)));
        Stroke(glass, rr, Hex("#2A3038"), 1.6f);
        var inside = Deflate(glass, 3); float ir = inside.Width / 2;
        float f = (float)Math.Max(.06, level), top = inside.Bottom - inside.Height * f, amp = Math.Min(3.2f, inside.Width * .08f);
        c.Save();
        using (var clip = RR(inside, ir)) c.ClipPath(clip, antialias: true);
        using (var body = new SKPath())
        {
            body.MoveTo(inside.Left, top);
            for (int i = 1; i <= 16; i++) body.LineTo(inside.Left + inside.Width * i / 16, top + (float)Math.Sin(m.Phase + i * .55) * amp);
            body.LineTo(inside.Right, inside.Bottom + 2); body.LineTo(inside.Left, inside.Bottom + 2); body.Close();
            Fill(body, V(new SKRect(inside.Left, top, inside.Right, inside.Bottom), (Mx(col, SKColors.White, .12), 0), (A(col, .45), 1)));
        }
        var g = new SKRect(inside.Left, top - inside.Width * 1.2f, inside.Right, top);
        Fill(g, 0, V(g, (A(col, 0), 0), (A(col, .22), 1)));
        float depth = inside.Bottom - top;
        if (depth > 10)
            foreach (var b in m.B)
            {
                float y = inside.Bottom - b.Y * depth, br = b.R * Math.Clamp(inside.Width / 40, .6f, 1.6f);
                if (y < top + br + 2) continue;
                Oval(inside.Left + b.X * inside.Width, y, br, br, new SKColor(255, 255, 255, 120));
            }
        c.Restore();
        var sh = Box(inside.Left + inside.Width * .14f, inside.Top + 8, Math.Max(2, inside.Width * .11f), inside.Height - 16);
        Fill(sh, 2, V(sh, (W(60), 0), (W(10), 1)));
        return top;
    }

    /// <summary>Hero motion: a sloshing wave on the tube's liquid surface.</summary>
    private void TubeWave(SKRect rect, float inner, SKColor col, SKRect outer, float rr)
    {
        float seed = rect.Left * .05f, slosh = MathF.Sin(t * 1.9f - seed), amp = inner * (.1f + .06f * MathF.Abs(slosh)), y0 = rect.Top + inner * .42f;
        c.Save(); using (var clip = RR(new SKRect(outer.Left + 3, outer.Top + 3, outer.Right - 3, outer.Bottom - 3), rr - 3)) c.ClipPath(clip, antialias: true);
        using var path = new SKPath(); using var top = new SKPath();
        for (float x = rect.Left; x <= rect.Right + .01f; x += 1)
        {
            float u = (x - rect.Left) / inner;
            float y = y0 - amp + amp * (.7f * MathF.Sin(u * 5f + t * 3.8f + seed) + .3f * MathF.Sin(u * 11f - t * 4.6f)) + (u - .5f) * amp * 2.4f * slosh;
            if (x == rect.Left) { path.MoveTo(x, y); top.MoveTo(x, y); } else { path.LineTo(x, y); top.LineTo(x, y); }
        }
        path.LineTo(rect.Right, y0 + inner * .35f); path.LineTo(rect.Left, y0 + inner * .35f); path.Close();
        var hi = Mx(col, SKColors.White, .25);
        using (var sh = SKShader.CreateLinearGradient(new SKPoint(0, y0 - amp * 2), new SKPoint(0, y0 + inner * .35f), new[] { hi, hi.WithAlpha(0) }, new[] { .5f, 1f }, SKShaderTileMode.Clamp))
        using (var fp = new SKPaint { IsAntialias = true, Shader = sh }) c.DrawPath(path, fp);
        using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = new SKColor(255, 255, 255, 170) }) c.DrawPath(top, hl);
        c.Restore();
    }

    private float GlassTube(SKRect a, double level, SKColor col, Mo m)
    {
        float w = a.Width, h = a.Height, rr = w / 2;
        var outer = new SKRect(a.Left + .5f, a.Top + .5f, a.Right - .5f, a.Bottom - .5f);
        Fill(outer, rr, Hz(outer, (W(46), 0), (W(10), 1)));
        Stroke(outer, rr, W(76), 1);
        float f = (float)level, inner = w - 10, fill = Math.Max(inner, (h - 10) * f), surface = a.Bottom;
        if (f > 0)
        {
            float bob = (float)Math.Sin(m.Phase) * Math.Min(1.6f, fill * .02f);
            var rect = Box(a.Left + 5, a.Top + h - 5 - fill + bob, inner, fill - bob);
            surface = rect.Top;
            Fill(new SKRect(rect.Left - 4, rect.Top - 4, rect.Right + 4, rect.Bottom + 4), inner / 2 + 4, A(col, .3));
            Fill(rect, inner / 2, V(rect, (Mx(col, SKColors.White, .25), 0), (col, .3f), (A(col, .6), 1)));
            if (animate && set.FxHeroMotion && rect.Height > inner * .9f) TubeWave(rect, inner, col, outer, rr);
            if (rect.Height > inner * 1.6f)
            {
                c.Save();
                using (var clip = RR(rect, inner / 2)) c.ClipPath(clip, antialias: true);
                foreach (var b in m.B)
                {
                    float y = rect.Bottom - inner * .4f - (rect.Height - inner) * b.Y;
                    Oval(rect.Left + inner * b.X, y, b.R * .8f, b.R * .8f, new SKColor(255, 255, 255, 95));
                }
                c.Restore();
            }
        }
        Fill(Box(a.Left + w * .2f, a.Top + h * .05f, Math.Max(2, w * .13f), h * .62f), w * .07f, W(110));
        return surface;
    }

    private static SKColor LavaGlow(double? celsius)
    {
        (double At, SKColor C)[] stops = { (30, new SKColor(138, 91, 255)), (48, new SKColor(255, 79, 216)), (65, new SKColor(255, 138, 60)), (85, new SKColor(255, 59, 59)) };
        double tc = Math.Clamp(celsius ?? 30, 30, 85);
        for (int i = 1; i < stops.Length; i++)
            if (tc <= stops[i].At) return Mx(stops[i - 1].C, stops[i].C, (tc - stops[i - 1].At) / (stops[i].At - stops[i - 1].At));
        return stops[^1].C;
    }

    private float LavaLamp(SKRect a, double level, SKColor lava, int seed, Mo m)
    {
        float w = a.Width, h = a.Height, x0 = a.Left, y0 = a.Top;
        float capH = h * .07f, baseH = h * .17f, gx = x0 + w * .12f, gw = w - 2 * w * .12f, gy = y0 + capH, gh = h - capH - baseH, rr = gw / 2;
        var metalR = new SKRect(x0, y0, x0 + w, y0 + h);
        using (var cap = Poly(P(x0 + w * .3, y0), P(x0 + w * .7, y0), P(gx + gw * .92, y0 + capH + 2), P(gx + gw * .08, y0 + capH + 2)))
            Fill(cap, Hz(new SKRect(x0, y0, x0 + w, y0 + h), (Hex("#16181D"), 0), (Hex("#6A707C"), .22f), (Hex("#E4E8EE"), .36f), (Hex("#5A606A"), .55f), (Hex("#262A31"), .8f), (Hex("#0C0D10"), 1)));
        using (var foot = Poly(P(gx + gw * .05, y0 + h - baseH - 2), P(gx + gw * .95, y0 + h - baseH - 2), P(x0 + w - 1, y0 + h), P(x0 + 1, y0 + h)))
            Fill(foot, Hz(new SKRect(x0, y0, x0 + w, y0 + h), (Hex("#16181D"), 0), (Hex("#6A707C"), .22f), (Hex("#E4E8EE"), .36f), (Hex("#5A606A"), .55f), (Hex("#262A31"), .8f), (Hex("#0C0D10"), 1)));
        // the lamp lights the wall behind it
        Oval(gx + gw / 2, gy + gh * .55f, gw * 1.3f, gh * .62f, Rad(gx + gw / 2, gy + gh * .55f, gw * 1.3f, gh * .62f, (A(lava, .22), 0), (A(lava, 0), 1)));
        var glass = Box(gx, gy, gw, gh);
        Fill(glass, rr * .7f, V(glass, (Back(Hex("#14121C")), 0), (Back(Hex("#0B0A10")), 1)));
        Stroke(glass, rr * .7f, Hex("#2E2A3A"), 1);
        float f = (float)level, top = gy + gh * (1 - Math.Max(.08f, f)); double slow = m.Phase * .22;
        SKShader Hot() => V(new SKRect(gx, gy, gx + gw, gy + gh), (Mx(lava, SKColors.White, .28), 0), (Mx(lava, SKColors.Black, .2), 1));
        c.Save();
        using (var clip = RR(Deflate(glass, 2), rr * .7f)) c.ClipPath(clip, antialias: true);
        Oval(gx + gw / 2, top - gh * .3f + gh / 2, gw * 1.5f, gh / 2, Rad(gx + gw / 2, top - gh * .3f + gh / 2, gw * 1.5f, gh / 2, (A(lava, .32), 0), (A(lava, 0), 1)));
        Fill(Box(gx, top + 4, gw, gh), 0, Hot());
        var rnd = new Random(seed);
        for (int k = 0; k < 3; k++)
        {
            double bx = gx + gw * (.2 + .6 * rnd.NextDouble()), br = gw * (.2 + .1 * rnd.NextDouble()), wobble = 1 + .08 * Math.Sin(slow * 2.3 + k * 2.1);
            using var blob = Ell(new SKRect((float)(bx + Math.Sin(slow + k) * gw * .04 - br * wobble), (float)(top + 4 - br * .9 / wobble), (float)(bx + Math.Sin(slow + k) * gw * .04 + br * wobble), (float)(top + 4 + br * .9 / wobble)));
            Fill(blob, Hot());
        }
        for (int k = 0; k < 3; k++)
        {
            double room = top - gy - 12; if (room < 16) break;
            double br = gw * (.12 + .1 * rnd.NextDouble()), start = rnd.NextDouble(), bx = gx + gw * (.3 + .4 * rnd.NextDouble());
            double at = Math.Clamp(start + .35 * Math.Sin(slow * (.7 + .25 * k) + k * 1.9), 0, 1);
            double by = gy + 6 + br + (room - br) * at, cx = bx + Math.Sin(slow * 1.3 + k) * gw * .05;
            using var blob = Ell(new SKRect((float)(cx - br), (float)(by - br * 1.25), (float)(cx + br), (float)(by + br * 1.25)));
            Fill(blob, Hot());
        }
        c.Restore();
        Fill(Box(gx + gw * .16f, gy + gh * .06f, Math.Max(2, gw * .1f), gh * .6f), gw * .05f, W(40));
        Fill(Box(gx + gw * .78f, gy + gh * .1f, Math.Max(1.5f, gw * .05f), gh * .45f), gw * .03f, W(22));
        Stroke(glass, rr * .7f, W(34), 1);
        Fill(Box(x0 + w * .25f, y0 + h - baseH * .45f, w * .5f, 2), 1, A(lava, .5));
        return top;
    }

    private float Potion(SKRect a, double level, SKColor col, int shape, Mo m)
    {
        float w = a.Width, h = a.Height, Y0 = a.Top;
        float corkH = h * .07f, neck = w * .34f, x0 = a.Left + 1, x1 = a.Left + w - 1, top = Y0 + corkH, bottom = Y0 + h - 4, neckEnd = top + (bottom - top) * .24f;
        float nl = a.Left + w / 2 - neck / 2, nr = a.Left + w / 2 + neck / 2;
        using var body = new SKPath();
        body.MoveTo(nl, top); body.LineTo(nr, top);
        switch (shape % 3)
        {
            case 0:
            {
                float rr = Math.Min((x1 - x0) / 2, (bottom - neckEnd) / 2);
                body.LineTo(nr, bottom - 2 * rr + rr * .1f);
                body.ArcTo(rr, rr, 0, SKPathArcSize.Large, SKPathDirection.Clockwise, nl, bottom - 2 * rr + rr * .1f);
                break;
            }
            case 1:
                body.LineTo(nr, neckEnd); body.LineTo(x1, bottom - 6); body.QuadTo(x1, bottom, x1 - 6, bottom);
                body.LineTo(x0 + 6, bottom); body.QuadTo(x0, bottom, x0, bottom - 6); body.LineTo(nl, neckEnd);
                break;
            default:
                body.LineTo(nr, neckEnd); body.CubicTo(x1, neckEnd + 6, x1, neckEnd + 10, x1, neckEnd + 26);
                body.LineTo(x1, bottom - 8); body.QuadTo(x1, bottom, x1 - 8, bottom); body.LineTo(x0 + 8, bottom);
                body.QuadTo(x0, bottom, x0, bottom - 8); body.LineTo(x0, neckEnd + 26);
                body.CubicTo(x0, neckEnd + 10, x0, neckEnd + 6, nl, neckEnd);
                break;
        }
        body.Close();
        Glow(a.MidX, bottom + 1, w * .55f, 6, col, .45);
        Fill(body, W(14));
        float fill = (float)Math.Max(.04, level), lt = bottom - (bottom - neckEnd) * fill;
        Liquid(body, new SKRect(x0, top, x1, bottom), lt, bottom, col, Math.Min(2.6f, w * .05f), m);
        Stroke(body, W(120), 1.4f);
        var sh = Box(x0 + w * .16f, neckEnd + 8, Math.Max(2, w * .07f), Math.Max(4, bottom - neckEnd - 24));
        Fill(sh, 2, Hz(sh, (W(46), 0), (W(6), 1)));
        var cork = Box(a.MidX - neck / 2 - 2, Y0, neck + 4, corkH + 2);
        Fill(cork, 3, V(cork, (Hex("#C08A4E"), 0), (Hex("#7A5228"), 1)));
        return lt;
    }

    private float Sphere(SKRect a, double level, SKColor col, Mo m)
    {
        float w = a.Width, h = a.Height, standH = h * .12f, d = Math.Min(w, h - standH) - 2, rr = d / 2;
        float cx = a.MidX, cy = a.Top + 1 + rr;
        Glow(cx, cy + rr, rr * .8f, standH * .9f, col, .45);
        using (var stand = Poly(P(cx - rr * .5, cy + rr * .92), P(cx + rr * .5, cy + rr * .92), P(cx + rr * .62, cy + rr + standH * .8), P(cx - rr * .62, cy + rr + standH * .8)))
        { Fill(stand, V(new SKRect(cx - rr, cy + rr * .9f, cx + rr, cy + rr + standH), (Hex("#3A404A"), 0), (Hex("#15181D"), 1))); Stroke(stand, Hex("#4A515C"), 1); }
        var ballR = new SKRect(cx - rr, cy - rr, cx + rr, cy + rr);
        using var ball = Ell(ballR);
        Fill(ball, W(14));
        using var inner = Ell(Deflate(ballR, 3));
        float top = cy + rr - 3 - (d - 6) * (float)Math.Max(.04, level);
        Liquid(inner, ballR, top, cy + rr, col, Math.Min(3.2f, rr * .07f), m);
        Fill(ball, SKShader.CreateRadialGradient(new SKPoint(cx - rr * .36f, cy - rr * .44f), rr * 1.42f, new[] { W(70), W(8), W(30) }, new[] { 0f, .5f, 1f }, SKShaderTileMode.Clamp));
        Stroke(ball, W(120), 1.4f);
        c.Save(); c.Translate(cx - rr * .38f, cy - rr * .45f); c.RotateRadians(-.6f);
        Oval(0, 0, rr * .22f, rr * .11f, W(150));
        c.Restore();
        return top;
    }

    private void HoloTower(SKRect a, double level, SKColor col, Mo m, int seed)
    {
        float w = a.Width, h = a.Height, cx = a.MidX, baseY = a.Top + h - 10, rx = w * .46f, ry = Math.Max(4, w * .13f), slice = Math.Max(5, w * .19f);
        float towerH = (h - 30) * (float)Math.Max(.05, level), floatY = (float)Math.Sin(m.Phase * .6) * 3;
        float scan = (float)((t * (.35 + .25) + seed * .37) % 1);
        using (var cone = Poly(P(cx - rx, baseY), P(cx - rx * .32, baseY - towerH - 14), P(cx + rx * .32, baseY - towerH - 14), P(cx + rx, baseY)))
            Fill(cone, V(new SKRect(cx - rx, baseY - towerH - 14, cx + rx, baseY), (A(col, 0), 0), (A(col, .16), 1)));
        Glow(cx, baseY, rx * 1.2f, ry * 1.6f, col, .5);
        OvalLine(cx, baseY, rx, ry, Mx(col, SKColors.White, .3), 2.4f);
        OvalLine(cx, baseY, rx * .7f, ry * .7f, A(col, .6), 1);
        int n = Math.Max(1, (int)Math.Round(towerH / (slice * 1.05f)));
        float half = w * .2f;
        for (int k = 0; k < n; k++)
        {
            float y = baseY - 8 - k * slice * 1.05f + floatY; double al = .3 + .55 * (k + 1) / n;
            using var dia = Poly(P(cx - half, y), P(cx, y - slice * .36), P(cx + half, y), P(cx, y + slice * .36));
            Fill(dia, A(col, al * .55)); Stroke(dia, A(Mx(col, SKColors.White, .4), al), 1);
        }
        float sy = baseY - 8 - scan * (n * slice * 1.05f) + floatY;
        Line(cx - half * .9f, sy, cx + half * .9f, sy, new SKColor(255, 255, 255, 150), 1.2f);
    }

    private void HoloPad(SKRect a, SKColor col, Mo m)
    {
        float w = a.Width, h = a.Height, cx = a.MidX, padY = a.Top + h - 14, rx = w * .36f, ry = Math.Max(5, w * .08f), topY = a.Top + h * .18f;
        using (var cone = Poly(P(cx - rx, padY), P(cx + rx, padY), P(a.Right - 2, topY), P(a.Left + 2, topY)))
            Fill(cone, V(new SKRect(a.Left, topY, a.Right, padY), (A(col, 0), 0), (A(col, .42), 1)));
        for (int k = 0; k < 2; k++)
        {
            float tt = (float)(((m.Phase * .11 + k * .5) % 1 + 1) % 1), y = padY - (padY - topY) * tt, spread = rx + (w / 2 - 2 - rx) * tt;
            OvalLine(cx, y, spread, ry * (1 + tt * .6f), A(col, .45 * (1 - tt)), 1.2f);
        }
        Oval(cx, padY, rx, ry, A(col, .35)); OvalLine(cx, padY, rx, ry, col, 2);
        OvalLine(cx, padY + 4, rx * 1.08f, ry * 1.1f, A(col, .6), 1.5f, SKPathEffect.CreateDash(new[] { 6f, 3f }, (float)(m.Phase * 1.5)));
    }

    private void CrystalPrism(SKRect a, double level, SKColor col, Mo m)
    {
        float w = a.Width, h = a.Height, cw = Math.Min(w * .42f, 26), cx = a.MidX, bottom = a.Top + h - 4, height = (h - 8) * (float)(.3 + .7 * Math.Clamp(level, 0, 1)), top = bottom - height;
        double pulse = .6 + .4 * Math.Sin(m.Run(1, 1));
        Glow(cx, bottom - height / 2, cw * 1.6f, height * .6f, col, .45 * pulse);
        Oval(cx, bottom, cw * 1.2f, 4, new SKColor(0, 0, 0, 90));
        var bb = new SKRect(cx - cw, top, cx + cw, bottom);
        using (var left = Poly(P(cx - cw, bottom - 10), P(cx - cw, top + cw * .8), P(cx, top), P(cx, bottom))) Fill(left, V(bb, (Lighter(col, .6), 0), (col, 1)));
        using (var right = Poly(P(cx, bottom), P(cx, top), P(cx + cw, top + cw * .8), P(cx + cw, bottom - 10))) Fill(right, V(bb, (Lighter(col, .2), 0), (Darker(col, .45), 1)));
        using (var shine = Poly(P(cx - cw * .55, top + height * .3), P(cx - cw * .25, top + height * .12), P(cx - cw * .1, top + height * .3), P(cx - cw * .4, bottom - 14))) Fill(shine, W(90));
        float tt = (float)((m.Phase * .2) % 1); float ax = cx - cw * .5f, ay = bottom - 10 - tt * (height - 10);
        Glow(ax, ay, 4, 4, SKColors.White, .9 * (1 - tt));
    }

    private void FlowLine(float x0, float x1, float y, SKColor col, int seed)
    {
        float w = x1 - x0; if (w < 8) return;
        float run = (float)((new Random(seed).NextDouble() + t * (.25 + .45)) % 1);
        Line(x0, y, x1, y, A(col, .28), 2);
        Oval(x0 + 2, y, 3, 3, col);
        for (int k = 0; k < 2; k++)
        {
            float x = x0 + ((run + k * .5f) % 1) * w;
            Glow(x, y, 9, 5, col, .9);
            Oval(x, y, 2, 2, Mx(col, SKColors.White, .5));
        }
    }

    private void Bar(SKRect r, double level, SKColor col)
    {
        float rad = r.Height / 2;
        Fill(r, rad, W(16));
        float f = (float)Math.Clamp(level, 0, 1);
        if (f <= 0) return;
        var fr = new SKRect(r.Left, r.Top, r.Left + Math.Max(r.Height, r.Width * f), r.Bottom);
        using (var gl = new SKPaint { IsAntialias = true, Color = A(col, .45), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4) }) c.DrawRoundRect(fr, rad, rad, gl);
        Fill(fr, rad, Hz(fr, (Darker(col, .15), 0), (Lighter(col, .25), 1)));
    }

    // ---------------------------------------------------------------- entry
    /// <summary>Draws the hero into b. Returns false when the design is not a Lumen classic.</summary>
    public bool Draw(string heroId, SKRect b, float minTextPx)
    {
        float H = LumenArt.Height(heroId); if (H <= 0) return false;
        if (heroId.StartsWith("x-")) return DrawLux(heroId, b, minTextPx);
        // living waves: the surfaces grow with the CPU load (calm at idle)
        waveK = animate && set.FxHeroMotion ? .45f + 1.6f * (float)Math.Clamp(r.CpuRows.FirstOrDefault(x => x.Key == "cpu.load")?.Fill ?? .3, 0, 1) : 1;
        hero = heroId; liquid = LumenArt.Liquids.Contains(heroId); tdy = 0;
        bool all = heroId.StartsWith("v-"); lvCache.Clear(); vt = 1; vz = 1;
        var items = Items(); if (items.Count == 0 && !all) return true;
        s = Math.Min(b.Width / LumenArt.Width, b.Height / H);
        ox = b.MidX - LumenArt.Width * s / 2; oy = b.MidY - H * s / 2;
        minText = minTextPx / Math.Max(.5f, ink.Scale);
        if (all)
        {   // these fill the box they get: 360 wide, as tall as the box allows
            s = b.Width / LumenArt.Width; float hd = b.Height / s; if (hd < 120) { s = b.Height / 120; hd = 120; }
            vH = Math.Min(hd, 440); ox = b.MidX - LumenArt.Width * s / 2; oy = b.MidY - vH * s / 2; vu = minText / s; vf = ValueFloor / s;
        }
        c.Save(); c.ClipRect(b); c.Translate(ox, oy); c.Scale(s);
        switch (heroId)
        {
            case "l-eqtube": Row(items, 24, 150, 12, 186, 204, true, (rr, i, k, lv) => EqTube(rr, lv, Col(i), M(k, 0))); break;
            case "l-hextube": Row(items, 46, 150, 14, 188, 206, true, (rr, i, k, lv) => HexTube(rr, lv, Col(i), M(k, 4))); break;
            case "l-crystal": Row(items, 46, 150, 6, 184, 202, true, (rr, i, k, lv) => { CrystalPrism(rr, lv, Col(i), M(k, 0)); return rr.Top; }); break;
            case "l-glasstubes": Row(items, 40, 190, 6, 226, 246, false, (rr, i, k, lv) => GlassTube(rr, lv, Col(i), M(k, 5))); break;
            case "l-liquid": LiquidRow(items); break;
            case "l-holotowers": TopValueRow(items, 56, 190, 34, (rr, i, k, lv) => { HoloTower(rr, lv, Col(i), M(k, 0), k); return rr.Top; }); break;
            case "l-potion": TopValueRow(items, 54, 162, 34, (rr, i, k, lv) => Potion(rr, lv, Col(i), k, M(k))); break;
            case "l-lava": LavaRow(items); break;
            case "l-spheres": Spheres(items); break;
            case "l-holopads": Pads(items); break;
            case "l-isoflow": IsoFlow(items); break;
            case "l-prism": Prism(items); break;
            case "l-metal": Metal(items); break;
            case "l-loop": Loop(items); break;
            case "l-isored": IsoRed(items); break;
            case "l-thermo": Thermometers(items); break;
            case "l-scope": Scope(items); break;
            case "l-blades": Blades(items); break;
            case "l-dash": Dashboard(items); break;
            case "l-aurora": Aurora(items); break;
            case "l-rain": RainWindow(items); break;
            case "l-jacob": JacobsLadder(items); break;
            case "l-waterfall": Waterfall(items); break;
            case "l-galaxy": Galaxy(items); break;
            case "l-orb": LiquidOrb(items); break;
            case "l-ocean": Ocean(items); break;
            case "a-tubes": AgTubes(items); break;
            case "a-manifold": AgManifold(items); break;
            case "a-coil": AgCoil(items); break;
            case "a-bank": AgBank(items); break;
            case "a-utube": AgUTube(items); break;
            case "a-flow": AgFlow(items); break;
            case "a-rings": AgRings(items); break;
            case "a-helix": AgHelix(items); break;
            case "a-thermo": AgThermo(items); break;
            case "g-hardline": GtHardline(items); break;
            case "g-pumpres": GtPumpRes(items); break;
            case "g-syringe": GtSyringe(items); break;
            case "g-sight": GtSight(items); break;
            case "g-cryo": GtCryo(items); break;
            case "g-ferro": GtFerro(items); break;
            case "g-distro": GtDistro(items); break;
            case "g-chip": GtChip(items); break;
            case "g-engine": GtEngine(items); break;
            case "g-flowwheel": GtFlowWheel(items); break;
            case "g-column": GtColumn(items); break;
            case "g-cells": GtCells(items); break;
            default: if (all) AllValues(heroId); break;
        }
        c.Restore();
        // Texts keep a readable size even in a small hero; one that would then run into a text above it moves down.
        var placed = new List<SKRect>();
        foreach (var x in texts)
        {
            float size = Math.Max(x.Size * s, x.Size >= 20 ? 14 : minText);
            float px = ox + x.X * s, py = oy + x.Y * s, maxW = x.MaxW > 0 ? Math.Max(x.MaxW * s, size * 2.4f) : 0;
            float w = Math.Min(Ink.Measure(x.Text, x.Tf, size), maxW > 0 ? maxW : float.MaxValue);
            SKFontMetrics m; using (var f2 = new SKFont(x.Tf, size)) f2.GetFontMetrics(out m);
            float left = x.Al switch { Align.Center => px - w / 2, Align.Right => px - w, _ => px };
            bool free = false;
            for (int pass = 0; pass < 5; pass++)
            {
                var box = new SKRect(left, py + m.Ascent * .78f, left + w, py + m.Descent * .5f);
                var hit = placed.FirstOrDefault(o => { var i = SKRect.Intersect(o, box); return !i.IsEmpty && i.Width > 1 && i.Height > 1; });
                if (hit.IsEmpty) { free = true; break; }
                if (pass < 4) py += hit.Bottom - box.Top + 1.5f;
            }
            // still on top of another text (a very small hero with many values): this one is left out rather than overlap
            if (!free) continue;
            placed.Add(new SKRect(left, py + m.Ascent * .78f, left + w, py + m.Descent * .5f));
            ink.Text(x.Text, px, py, x.Tf, size, x.Col, x.Al, maxWidth: maxW, glow: x.Glow);
        }
        return true;
    }

    /// <summary>Effects for the processor and graphics drawing (steam, frost, sparks, heat glow).</summary>
    private void Effects(Item i, SKRect rect, float surface, int seed)
    {
        if (!i.Big) return;
        if (liquid) Fx.Liquid(c, rect, surface, i.Temp, i.Load, t, set, seed, frost: true);
        else Fx.Aura(c, hero, rect, i.Temp, i.Load, t, set, seed);
    }

    private static float[] Centres(int n, float colMax = 90)
    {
        float cw = Math.Min(LumenArt.Width / n, colMax), x0 = LumenArt.Width / 2 - cw * n / 2;
        return Enumerable.Range(0, n).Select(k => x0 + cw * (k + .5f)).ToArray();
    }

    // ---------------------------------------------------------------- layouts
    /// <summary>One vessel per part; value and name below.</summary>
    private void Row(List<Item> items, float vw, float vh, float top, float valueY, float capY, bool colourCaption, Func<SKRect, Item, int, double, float> art)
    {
        var xs = Centres(items.Count);
        for (int k = 0; k < items.Count; k++)
        {
            var i = items[k]; var rr = Box(xs[k] - vw / 2, top, vw, vh);
            float surface = art(rr, i, k, Lv(i));
            Effects(i, rr, surface, k * 3 + 1);
            Text(i.Value, xs[k], valueY, Fonts.Exo, i.Big ? 20 : 17.5f, Palette.Warned(pal.Value, K(i)), maxW: 70);
            Text(i.Caption, xs[k], capY, Fonts.ExoSemi, 10.5f, colourCaption ? Col(i) : pal.Label, maxW: 70);
        }
    }

    /// <summary>Value above the drawing, name below (Hologram Towers, Potion Bottles).</summary>
    private void TopValueRow(List<Item> items, float vw, float vh, float top, Func<SKRect, Item, int, double, float> art)
    {
        var xs = Centres(items.Count);
        for (int k = 0; k < items.Count; k++)
        {
            var i = items[k]; float w = i.Big ? vw * 1.08f : vw, h = i.Big ? vh : vh * .93f;
            var rr = Box(xs[k] - w / 2, top + vh - h, w, h);
            float surface = art(rr, i, k, Lv(i));
            Effects(i, rr, surface, k * 3 + 1);
            Text(i.Value, xs[k], 22, Fonts.Exo, i.Big ? 20 : 17.5f, Palette.Warned(pal.Value, K(i)), maxW: 70);
            Text(i.Caption, xs[k], top + vh + 26, Fonts.ExoSemi, 10.5f, Col(i), maxW: 70);
        }
    }

    private void LiquidRow(List<Item> items)
    {
        var xs = Centres(items.Count);
        for (int k = 0; k < items.Count; k++)
        {
            var i = items[k]; float w = i.Big ? 40 : 36, h = i.Big ? 162 : 150;
            var rr = Box(xs[k] - w / 2, 30 + 162 - h, w, h);
            float surface = LiquidTube(rr, Math.Max(.06, Lv(i)), Col(i), M(k));
            Effects(i, rr, surface, k * 3 + 1);
            Image(LumenArt.Part(i.Art, "base"), Box(xs[k] - 22, 198, 44, 26));
            Text(i.Value, xs[k], 20, Fonts.Exo, i.Big ? 20 : 17.5f, Palette.Warned(pal.Value, K(i)), maxW: 70);
            Text(i.Caption, xs[k], 244, Fonts.ExoSemi, 10.5f, Col(i), maxW: 70);
        }
    }

    private void LavaRow(List<Item> items)
    {
        var xs = Centres(items.Count);
        for (int k = 0; k < items.Count; k++)
        {
            var i = items[k]; float w = i.Big ? 54 : 46, h = i.Big ? 200 : 180;
            var rr = Box(xs[k] - w / 2, 4 + 200 - h, w, h);
            var lava = Palette.Warned(set.TempGradient && (i.Temp != null || i.Key == "ram") ? LavaGlow(i.Temp) : LavaGlow(null), K(i));
            float surface = LavaLamp(rr, Lv(i), lava, k * 7 + 3, M(k * 7 + 3, 0));
            Effects(i, rr, surface, k * 3 + 1);
            Text(i.Value, xs[k], 230, Fonts.Exo, i.Big ? 20 : 17.5f, Palette.Warned(pal.Value, K(i)), maxW: 70);
            Text(i.Caption, xs[k], 248, Fonts.ExoSemi, 10.5f, pal.Label, maxW: 70);
        }
    }

    private void Spheres(List<Item> items)
    {
        var big = items.Where(i => i.Big).ToList(); var small = items.Where(i => !i.Big).ToList();
        float y = 0; int k = 0;
        if (big.Count > 0)
        {
            var xs = Centres(big.Count, 170);
            for (int j = 0; j < big.Count; j++, k++)
            {
                var i = big[j]; var rr = Box(xs[j] - 55, y, 110, 124);
                float surface = Sphere(rr, Lv(i), Col(i), M(k));
                Effects(i, new SKRect(rr.Left + 8, rr.Top, rr.Right - 8, rr.Bottom - 16), surface, k * 3 + 1);
                Text(i.Value, xs[j], y + 150, Fonts.Exo, 24, Palette.Warned(pal.Value, K(i)), maxW: 110);
                Text(i.Caption, xs[j], y + 165, Fonts.ExoSemi, 10.5f, Col(i), maxW: 110);
            }
            y += 172;
        }
        if (small.Count > 0)
        {
            var xs = Centres(small.Count, 110);
            for (int j = 0; j < small.Count; j++, k++)
            {
                var i = small[j]; var rr = Box(xs[j] - 32, y, 64, 72);
                Sphere(rr, Lv(i), Col(i), M(k + 2));
                Text(i.Value, xs[j], y + 90, Fonts.Exo, 17, Palette.Warned(pal.Value, K(i)), maxW: 90);
                Text(i.Caption, xs[j], y + 104, Fonts.ExoSemi, 10.5f, Col(i), maxW: 90);
            }
        }
    }

    private void Pads(List<Item> items)
    {
        var big = items.Where(i => i.Big).ToList(); var small = items.Where(i => !i.Big).ToList();
        float y = 0; int k = 0;
        void Pad(Item i, float cx, float top, float width, float text)
        {
            var col = Col(i); float height = width * 1.42f;
            var a = Box(cx - width / 2, top, width, height);
            HoloPad(a, col, M(i.Colour + (int)width));
            Image(LumenArt.Part(i.Art, "base"), Box(cx - width * .28f, top + height * .42f, width * .56f, width * .42f), .8f);
            if (i.Big) Fx.Aura(c, hero, new SKRect(a.Left + 8, a.Top + height * .3f, a.Right - 8, a.Bottom), i.Temp, i.Load, t, set, k * 3 + 1);
            Text(i.Caption, cx, top + 11, Fonts.Chakra, 10.5f, col, maxW: width);
            Text(i.Value, cx, top + 13 + text * .95f, Fonts.Orbitron, text, Palette.Warned(new SKColor(0xEE, 0xF4, 0xFF), K(i)), maxW: width);
        }
        if (big.Count > 0)
        {
            var xs = Centres(big.Count, 170);
            for (int j = 0; j < big.Count; j++, k++) Pad(big[j], xs[j], y, 118, 28);
            y += 118 * 1.42f + 4;
        }
        if (small.Count > 0)
        {
            var xs = Centres(small.Count, 110);
            for (int j = 0; j < small.Count; j++, k++) Pad(small[j], xs[j], y, 80, 19);
        }
    }

    private void IsoFlow(List<Item> items)
    {
        float y = 0; int k = 0;
        foreach (var i in items)
        {
            float ph = i.Big ? 52 : 40, pw = i.Big ? 80 : 64; var col = Col(i);
            var pic = Box(i.Big ? 0 : 8, y, pw, ph);
            Image(LumenArt.Part(i.Art, "base"), pic);
            if (i.Big) Fx.Aura(c, hero, pic, i.Temp, i.Load, t, set, k * 3 + 1);
            float bh = i.Big ? 46 : 38, by = y + ph / 2 - bh / 2;
            var box = Box(240, by, 120, bh);
            FlowLine(pic.Right + 6, box.Left - 6, y + ph / 2, col, k);
            Fill(box, 8, Back(Hex("#0B0D10")));
            Stroke(box, 8, col, 1.5f);
            Text(i.Caption, box.Left + 9, by + 14, Fonts.ExoSemi, 10.5f, pal.Value, Align.Left, maxW: 56);
            Text(i.Value, box.Right - 9, by + bh - 8, Fonts.Exo, i.Big ? 21 : 17, Palette.Warned(pal.Value, K(i)), Align.Right, maxW: 70);
            y += ph + 6; k++;
        }
    }

    private void Prism(List<Item> items)
    {
        var big = items.Where(i => i.Big).ToList(); var rest = items.Where(i => !i.Big).ToList();
        var surface = Hex("#0B0E14");
        int k = 0;
        void Dress(SKRect r, SKColor tint)
        {
            using (var glowP = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = A(tint, .38), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }) c.DrawRoundRect(r, 16, 16, glowP);
            Fill(r, 16, Diag(r, (Back(Mx(surface, tint, .13)), 0), (Back(Mx(surface, tint, .04)), 1)));
            Stroke(r, 16, A(tint, .85), 1);
        }
        void BigCell(Item i, SKRect r)
        {
            var tint = Col(i); Dress(r, tint);
            var pic = Box(r.Right - 74, r.Top + 8, 64, 50);
            Image(LumenArt.Part(i.Art, "gold"), pic);
            Fx.Aura(c, hero, pic, i.Temp, i.Load, t, set, k * 3 + 1);
            Text(i.Caption, r.Left + 14, r.Top + 22, Fonts.Oxanium, 11, tint, Align.Left, maxW: 80);
            Text(i.Value, r.Left + 14, r.Top + 80, Fonts.Oxanium, 40, Palette.Warned(pal.Value, K(i)), Align.Left, maxW: r.Width - 28);
            Text("LOAD", r.Left + 14, r.Top + 102, Fonts.Oxanium, 10, pal.Label, Align.Left);
            Text(Math.Round(i.Load * 100).ToString("0") + " %", r.Left + 60, r.Top + 102, Fonts.Oxanium, 13, pal.Value, Align.Left);
            Bar(Box(r.Left + 14, r.Bottom - 16, r.Width - 28, 6), Math.Max(i.Load, .02), tint);
            k++;
        }
        void SmallCell(Item i, SKRect r)
        {
            var tint = Col(i); Dress(r, tint);
            Image(LumenArt.Part(i.Art, "gold"), Box(r.Right - 48, r.Top + 8, 40, 30));
            Text(i.Caption, r.Left + 12, r.Top + 20, Fonts.Oxanium, 10.5f, tint, Align.Left, maxW: r.Width - 60);
            Text(i.Value, r.Left + 12, r.Top + 52, Fonts.Oxanium, 24, Palette.Warned(pal.Value, K(i)), Align.Left, maxW: r.Width - 20);
            Bar(Box(r.Left + 12, r.Bottom - 12, r.Width - 24, 5), Lv(i), tint);
            k++;
        }
        float y = 0;
        if (big.Count > 0)
        {
            float bw = (360 - 10 * (big.Count - 1)) / big.Count;
            for (int j = 0; j < big.Count; j++) BigCell(big[j], Box(j * (bw + 10), 0, bw, 128));
            y = 138;
        }
        if (rest.Count > 0)
        {
            float sw = (360 - 8 * (rest.Count - 1)) / rest.Count;
            for (int j = 0; j < rest.Count; j++) SmallCell(rest[j], Box(j * (sw + 8), y, sw, 76));
        }
    }

    private void Metal(List<Item> items)
    {
        var big = items.Where(i => i.Big).ToList(); var rest = items.Where(i => !i.Big).ToList();
        int k = 0; float y = 0;
        if (big.Count > 0)
        {
            float cw = (360 - 16 * (big.Count - 1)) / big.Count;
            for (int j = 0; j < big.Count; j++, k++)
            {
                var i = big[j]; float x = j * (cw + 16);
                var pic = Box(x, 4, 80, 60);
                Image(LumenArt.Part(i.Art, "metal"), pic);
                Fx.Aura(c, hero, pic, i.Temp, i.Load, t, set, k * 3 + 1);
                Text(i.Caption, x + 88, 20, Fonts.Orbitron, 10.5f, pal.Label, Align.Left, maxW: cw - 90);
                Text(i.Value, x + 88, 60, Fonts.Orbitron, 34, Palette.Warned(pal.Value, K(i)), Align.Left, maxW: cw - 90);
                Bar(Box(x, 80, cw, 7), Lv(i), Col(i));
            }
            y = 102;
        }
        if (rest.Count > 0)
        {
            float cw = (360 - 12 * (rest.Count - 1)) / rest.Count;
            for (int j = 0; j < rest.Count; j++, k++)
            {
                var i = rest[j]; float x = j * (cw + 12);
                Image(LumenArt.Part(i.Art, "metal"), Box(x, y + 4, 46, 34));
                Text(i.Caption, x + 52, y + 15, Fonts.Orbitron, 10, pal.Label, Align.Left, maxW: cw - 54);
                Text(i.Value, x + 52, y + 40, Fonts.Orbitron, 19, Palette.Warned(pal.Value, K(i)), Align.Left, maxW: cw - 54);
                Bar(Box(x, y + 56, cw, 5), Lv(i), Col(i));
            }
        }
    }

    private void Loop(List<Item> items)
    {
        var cpu = items.FirstOrDefault(i => i.Art == "cpu"); var gpu = items.FirstOrDefault(i => i.Art == "gpu");
        var rest = items.Where(i => !i.Big).ToList();
        var cols = LumenArt.Colours(hero);
        SKColor coolant = Palette.Warned(set.TempGradient && cpu?.Temp != null ? Fx.TempColour(cpu.Temp) : cols[0], cpu != null ? K(cpu) : 0);
        double act = cpu?.Load ?? .5;
        var m = M(5, 7);
        // the scene is drawn in a 330 x 240 space, scaled to 82 %; the other parts stand beside it
        const float sc = .82f;
        bool side = rest.Count > 0;
        float sx = side ? 0 : (360 - 330 * sc) / 2;
        c.Save(); c.Translate(sx, 0); c.Scale(sc);
        float flow = (float)((t * 40) % 40), pump = (float)((t * 450) % 360);
        void Tube(params SKPoint[] p)
        {
            using var g = new SKPath(); g.AddPoly(p, false);
            Stroke(g, W(40), 14); Stroke(g, A(coolant, .85), 8);
            Stroke(g, new SKColor(255, 255, 255, 150), 2, SKPathEffect.CreateDash(new[] { 3f, 7f }, flow / 2));
        }
        Tube(P(52, 40), P(104, 40));
        Tube(P(236, 57), P(268, 57), P(268, 72));
        Tube(P(268, 190), P(268, 222), P(170, 222), P(170, 202));
        Tube(P(170, 100), P(170, 116));
        Tube(P(104, 186), P(70, 186), P(52, 186));
        var res = Box(14, 14, 40, 150);
        Fill(res, 20, W(14));
        var resInner = Deflate(res, 4);
        double lv = cpu != null ? Lv(cpu) : .5;
        float lt = resInner.Bottom - resInner.Height * (float)(.55 + .35 * Math.Max(.05, lv));
        using (var clip = RR(resInner, 16)) Liquid(clip, resInner, lt, resInner.Bottom, coolant, 2, m);
        Stroke(res, 20, W(120), 1.4f);
        var sh = Box(res.Left + 7, res.Top + 18, 5, res.Height - 36);
        Fill(sh, 2, Hz(sh, (W(46), 0), (W(6), 1)));
        if (cpu != null) Effects(cpu, res, lt, 2);
        var pc = P(34, 196);
        Oval(pc.X, pc.Y, 26, 26, Back(Hex("#14171C"))); OvalLine(pc.X, pc.Y, 26, 26, Hex("#3A414E"), 3);
        c.Save(); c.Translate(pc.X, pc.Y); c.RotateDegrees(pump);
        for (int k = 0; k < 6; k++)
        {
            double an = k * Math.PI / 3;
            using var blade = Poly(P(0, 0), P(20 * Math.Cos(an - .25), 20 * Math.Sin(an - .25)), P(21 * Math.Cos(an + .15), 21 * Math.Sin(an + .15)));
            Fill(blade, Hex("#D8DDE6"));
        }
        c.Restore();
        Oval(pc.X, pc.Y, 5, 5, Hex("#2A303A")); OvalLine(pc.X, pc.Y, 5, 5, coolant, 1.5f);
        SKRect[] blocks = { Box(104, 14, 132, 86), Box(104, 116, 132, 86) };
        foreach (var bk in blocks)
        {
            Fill(bk, 12, V(bk, (Back(Hex("#171B22")), 0), (Back(Hex("#0E1116")), 1)));
            Stroke(bk, 12, A(coolant, .8), 2);
            Fill(Deflate(bk, 6), 8, A(coolant, .12));
        }
        var rad = Box(252, 72, 34, 118);
        Fill(rad, 6, Back(Hex("#14171C"))); Stroke(rad, 6, Hex("#3A414E"), 1.5f);
        for (int k = 0; k < 9; k++) Line(rad.Left + 5, rad.Top + 10 + k * 12, rad.Right - 5, rad.Top + 10 + k * 12, Hex("#3A414E"), 3);
        c.Restore();
        void Block(int at, Item? i)
        {
            if (i == null) return;
            var bk = at == 0 ? Box(sx + 104 * sc, 14 * sc, 132 * sc, 86 * sc) : Box(sx + 104 * sc, 116 * sc, 132 * sc, 86 * sc);
            Text(i.Value, bk.MidX, bk.Top + 42, Fonts.Exo, 26, Palette.Warned(pal.Value, K(i)), maxW: 100);
            Text(i.Caption + " BLOCK", bk.MidX, bk.Top + 60, Fonts.ExoSemi, 10, Col(i), maxW: 100);
        }
        Block(0, cpu); Block(1, gpu);
        if (side)
        {
            float gap = 6, bh = Math.Min(62, (200 - gap * (rest.Count - 1)) / rest.Count), top = 100 - (bh * rest.Count + gap * (rest.Count - 1)) / 2;
            for (int k = 0; k < rest.Count; k++)
            {
                var i = rest[k]; var col = Col(i); var bx = Box(284, top + k * (bh + gap), 76, bh);
                Fill(bx, 10, Back(Hex("#0E1116"))); Stroke(bx, 10, A(col, .45), 1);
                Text(i.Value, bx.MidX, bx.MidY + 2, Fonts.Exo, 18, Palette.Warned(pal.Value, K(i)), maxW: 70);
                Text(i.Caption, bx.MidX, bx.MidY + 18, Fonts.ExoSemi, 10.5f, col, maxW: 70);
            }
        }
    }

    private void IsoRed(List<Item> items)
    {
        var red = Hex("#FF2E3E");
        var cpu = items.FirstOrDefault(i => i.Art == "cpu"); var gpu = items.FirstOrDefault(i => i.Art == "gpu"); var ram = items.FirstOrDefault(i => i.Art == "ram");
        SKColor Hot(Item i) => Palette.Warned(red, K(i));
        var line = A(red, .85);
        void Frame(SKRect bx) { Fill(bx, 4, Back(Hex("#17171B"))); Stroke(bx, 4, Hex("#3A2A2E"), 1); }
        string Rv(IReadOnlyList<Row> rows, Func<Row, bool> f, string unit) => rows.FirstOrDefault(f) is Row x ? x.Value + " " + unit : "";
        if (cpu != null || gpu != null) Line(18, 70, 18, 268, line, 1.6f);
        if (cpu != null)
        {
            if (!string.IsNullOrWhiteSpace(r.CpuName)) Text("CPU · " + r.CpuName, 4, 11, Fonts.Label, 10, pal.Label, Align.Left, maxW: 350);
            var pic = Box(10, 24, 124, 92);
            Image(LumenArt.Part("cpu", "red"), pic);
            Fx.Aura(c, hero, pic, cpu.Temp, cpu.Load, t, set, 1);
            var bx = Box(150, 24, 210, 74); Frame(bx);
            Line(130, 70, 150, 60, line, 1.6f);
            Text("CPU", bx.Left + 10, bx.Top + 20, Fonts.Orbitron, 14, pal.Value, Align.Left);
            Text(cpu.Value.TrimEnd('°') + " °C", bx.Left + 10, bx.Top + 44, Fonts.Orbitron, 14, Hot(cpu), Align.Left, maxW: 100);
            Text(Math.Round(cpu.Load * 100).ToString("0") + " %", bx.Right - 10, bx.Top + 44, Fonts.Orbitron, 14, pal.Value, Align.Right);
            string volt = Rv(r.CpuRows, x => x.Key == "cpu.voltage", "V"), power = Rv(r.CpuRows, x => x.Key == "cpu.power", "W");
            if (volt.Length > 0) Text(volt, bx.Left + 10, bx.Top + 66, Fonts.Orbitron, 11, pal.Value, Align.Left);
            if (power.Length > 0) Text(power, bx.Right - 10, bx.Top + 66, Fonts.Orbitron, 11, pal.Value, Align.Right);
        }
        if (gpu != null)
        {
            var pic = Box(0, 112, 140, 124);
            Image(LumenArt.Part("gpu", "red"), pic);
            Fx.Aura(c, hero, pic, gpu.Temp, gpu.Load, t, set, 4);
            var bx = Box(150, 106, 210, 70); Frame(bx);
            Line(138, 150, 150, 140, line, 1.6f);
            Text("GPU", bx.Left + 10, bx.Top + 20, Fonts.Orbitron, 14, pal.Value, Align.Left);
            Text(gpu.Value.TrimEnd('°') + " °C", bx.Left + 10, bx.Top + 44, Fonts.Orbitron, 14, Hot(gpu), Align.Left, maxW: 100);
            Text(Math.Round(gpu.Load * 100).ToString("0") + " %", bx.Right - 10, bx.Top + 44, Fonts.Orbitron, 14, pal.Value, Align.Right);
            string power = Rv(r.GpuRows, x => x.Key.EndsWith(".power"), "W");
            if (power.Length > 0) Text(power, bx.Right - 10, bx.Top + 63, Fonts.Orbitron, 11, pal.Value, Align.Right);
            var extra = r.GpuRows.Where(x => x.Unit == "°C").Take(2).ToList();
            for (int k = 0; k < extra.Count; k++)
            {
                var row = extra[k]; var sb = Box(150 + k * 108, 184, 102, 42); Frame(sb);
                Text(row.Label, sb.Left + 8, sb.Top + 14, Fonts.Label, 10, pal.Label, Align.Left, maxW: 86);
                double.TryParse(row.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double tv);
                Text(row.Value + " °C", sb.Right - 8, sb.Top + 34, Fonts.Orbitron, 13, Palette.Warned(pal.Value, pal.TempK(tv)), Align.Right);
            }
        }
        if (ram != null)
        {
            var pic = Box(16, 236, 106, 56);
            Image(LumenArt.Part("ram", "red"), pic);
            var bx = Box(150, 238, 210, 44); Frame(bx);
            Line(18, 268, 30, 268, line, 1.6f); Line(124, 262, 150, 260, line, 1.6f);
            Text("RAM", bx.Left + 10, bx.Top + 28, Fonts.Orbitron, 14, pal.Value, Align.Left);
            Text(ram.Value, bx.Right - 10, bx.Top + 28, Fonts.Orbitron, 14, red, Align.Right);
        }
    }
}
