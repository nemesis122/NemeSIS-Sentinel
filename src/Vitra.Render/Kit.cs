using System.Reflection;
using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Fonts, colours and text drawing shared by all designs.</summary>
public static class Fonts
{
    private static SKTypeface Load(string name)
    {
        using Stream? s = typeof(Fonts).Assembly.GetManifestResourceStream(name);
        return s == null ? SKTypeface.Default : SKTypeface.FromStream(s) ?? SKTypeface.Default;
    }
    public static readonly SKTypeface NumberBold = Load("SpaceGrotesk-Bold.ttf");
    public static readonly SKTypeface NumberMedium = Load("SpaceGrotesk-Medium.ttf");
    public static readonly SKTypeface Label = Load("Inter-Medium.otf");
    public static readonly SKTypeface LabelSemi = Load("Inter-SemiBold.otf");
    public static readonly SKTypeface LabelBold = Load("Inter-Bold.otf");
    // Lumen classics
    public static readonly SKTypeface Exo = Load("Exo2-700.ttf");
    public static readonly SKTypeface ExoSemi = Load("Exo2-600.ttf");
    public static readonly SKTypeface Orbitron = Load("Orbitron-Bold.ttf");
    public static readonly SKTypeface Oxanium = Load("Oxanium-700.ttf");
    public static readonly SKTypeface Chakra = Load("ChakraPetch-Bold.ttf");
}

public enum Align { Left, Center, Right }

/// <summary>A text that was drawn, kept for the automatic layout checks (overlap, cut off, too small).</summary>
public sealed record TextBox(string Text, SKRect Box, float Size, string Owner);

/// <summary>Text strips (Settings: "Text in own strips"): while a hero is drawn into the space between the strips, its own
/// texts that would fall outside that space (its label above and its values below) are left out, drawn and counted nowhere.</summary>
internal static class TextGate
{
    [ThreadStatic] public static SKRect? Keep;     // in device pixels
    public static bool Hidden(SKCanvas c, SKRect local)
    {
        if (Keep is not SKRect k) return false;
        var d = c.TotalMatrix.MapRect(local); var i = SKRect.Intersect(d, k);
        return i.IsEmpty || i.Height < d.Height * .5f;
    }
}

public sealed class Palette
{
    internal static readonly SKColor DefaultValue = new(0xEE, 0xF3, 0xF8), DefaultLabel = new(0x9F, 0xB0, 0xC2);
    public SKColor Value, Label, Panel, PanelEdge, Background;
    private readonly bool colourful;
    public bool Colourful => colourful;
    public float Opacity = 1;
    private readonly bool warn; private readonly double warnTemp, warnLoad;

    public Palette(VitraSettings s)
    {
        colourful = s.Colourful;
        warn = s.WarnColours; warnTemp = s.WarnTemp; warnLoad = s.WarnLoad;
        Value = Parse(s.ValueColour, DefaultValue);
        Label = Parse(s.LabelColour, DefaultLabel);
        Opacity = s.Opacity / 100f;
        Background = new SKColor(4, 6, 10, (byte)(255 * Opacity));
        Panel = new SKColor(255, 255, 255, 9);
        PanelEdge = new SKColor(255, 255, 255, 20);
    }

    public static SKColor Parse(string? hex, SKColor fallback) => SKColor.TryParse(hex, out var c) ? c : fallback;

    public static readonly SKColor Gold = new(0xE8, 0xB4, 0x4A), Blue = new(0x3F, 0x7F, 0xE0);

    public SKColor Of(Tone t) => colourful ? t switch
    {
        Tone.Cpu => new SKColor(0xFF, 0x7A, 0x3D), Tone.Gpu => new SKColor(0x3D, 0x8B, 0xFF), Tone.Load => new SKColor(0x2F, 0xE3, 0x9B),
        Tone.Clock => new SKColor(0xFF, 0xC5, 0x3D), Tone.Power => new SKColor(0xA4, 0x6B, 0xFF), Tone.Hot => new SKColor(0xFF, 0x4D, 0x6D),
        Tone.Vram => new SKColor(0xC2, 0x6B, 0xFF), Tone.Fan => new SKColor(0x33, 0xD1, 0xD1), Tone.Ram => new SKColor(0x2F, 0xD4, 0xC0),
        Tone.Drive => new SKColor(0x46, 0xB4, 0xFF), Tone.Drive2 => new SKColor(0x9B, 0xE3, 0x3D), Tone.Down => new SKColor(0x2F, 0xE3, 0x9B),
        Tone.Up => new SKColor(0xFF, 0x9F, 0x3D), Tone.Volt => new SKColor(0xFF, 0xD8, 0x6B), Tone.Board => new SKColor(0xFF, 0x8F, 0x6B),
        Tone.Igpu => new SKColor(0x6B, 0xA8, 0xFF), _ => Gold
    } : t switch
    {
        Tone.Cpu or Tone.Clock or Tone.Power or Tone.Up or Tone.Volt or Tone.Drive2 or Tone.Board => Gold,
        Tone.Hot => new SKColor(0xFF, 0x4D, 0x4D),
        _ => Blue
    };

    // ---------------------------------------------------------------- warning colours
    public static readonly SKColor Red = new(0xFF, 0x2E, 0x2E);
    /// <summary>0 below the limit, gliding to 1 ten degrees above it.</summary>
    public double TempK(double? celsius) => warn && celsius is double t && double.IsFinite(t) ? Math.Clamp((t - warnTemp) / 10 + .15, 0, 1) * (t >= warnTemp ? 1 : 0) : 0;
    /// <summary>0 below the load limit, gliding to 1 at 100 %.</summary>
    public double LoadK(double fill) => warn && double.IsFinite(fill) && fill * 100 >= warnLoad ? Math.Clamp((fill * 100 - warnLoad) / Math.Max(1, 100 - warnLoad) * .85 + .15, 0, 1) : 0;
    /// <summary>How red a row should be: temperatures by their value, load rows by their fill.</summary>
    public double RowK(Row row)
    {
        if (!warn) return 0;
        if (row.Unit == "°C" && double.TryParse(row.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double t)) return TempK(t);
        if (row.Key.EndsWith(".load")) return LoadK(row.Fill);
        return 0;
    }
    public static SKColor Mix(SKColor a, SKColor b, double k)
    {
        if (k <= 0) return a; if (k >= 1) return new SKColor(b.Red, b.Green, b.Blue, a.Alpha);
        float f = (float)k; byte L(byte x, byte y) => (byte)Math.Round(x + (y - x) * f);
        return new SKColor(L(a.Red, b.Red), L(a.Green, b.Green), L(a.Blue, b.Blue), a.Alpha);
    }
    public static SKColor Warned(SKColor c, double k) => Mix(c, Red, k);
    /// <summary>Turns brightness into coverage, so pictures drawn on black leave a see-through background clear.</summary>
    public static SKColorFilter LumCoverage() => SKColorFilter.CreateColorMatrix(new float[] { 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, .9f, 1.6f, .5f, 0, 0 });
    /// <summary>Colour filter that pulls a picture towards red (for baked 3D liquids).</summary>
    public static SKColorFilter? RedFilter(double k)
    {
        if (k <= 0) return null;
        float a = 1 - (float)Math.Clamp(k, 0, 1), b = 1 - a;
        float[] m = {
            a + b * .45f, b * .9f, b * .2f, 0, 0,
            b * .05f, a + b * .12f, b * .02f, 0, 0,
            b * .05f, b * .1f, a + b * .03f, 0, 0,
            0, 0, 0, 1, 0 };
        return SKColorFilter.CreateColorMatrix(m);
    }

    /// <summary>Heading colour of a section. In NemeSIS mode every heading is gold.</summary>
    public SKColor Heading(Tone t) => colourful ? Of(t) : Gold;

    public static SKColor Status(double? celsius) => celsius switch
    {
        null => new SKColor(0x6F, 0x7D, 0x8B),
        < 60 => new SKColor(0x3D, 0xDC, 0x84),
        <= 80 => new SKColor(0xFF, 0xC9, 0x40),
        _ => new SKColor(0xFF, 0x4D, 0x4D)
    };
}

/// <summary>Text with fixed-width digits, so values never jump when they change.</summary>
public sealed class Ink
{
    public readonly List<TextBox> Boxes = new();
    private readonly SKCanvas canvas;
    public string Owner = "";
    public float Scale = 1;
    /// <summary>Offsets the vertical stretch of text in reference art coordinates.</summary>
    internal float GlyphHeightScale { get; set; } = 1;
    internal SKMatrix? TextBoundsTransform { get; set; }
    internal SKRect? TextBoundsClip { get; set; }
    /// <summary>Where the current drawing origin is, in picture units (for the layout check when a part is moved).</summary>
    public SKPoint Offset;
    public Ink(SKCanvas canvas) { this.canvas = canvas; }

    private static readonly Dictionary<(SKTypeface, float), float> digitWidth = new();

    private static SKFont Font(SKTypeface tf, float size) => new(tf, size) { Subpixel = true, Edging = SKFontEdging.Antialias, Hinting = SKFontHinting.None };

    private static float W(SKFont f, string s) { using var p = new SKPaint { Typeface = f.Typeface, TextSize = f.Size, SubpixelText = true }; return p.MeasureText(s); }

    private static float DigitWidth(SKFont f)
    {
        var key = (f.Typeface, f.Size);
        if (!digitWidth.TryGetValue(key, out float w))
        {
            w = 0;
            for (char ch = '0'; ch <= '9'; ch++) w = Math.Max(w, W(f, ch.ToString()));
            digitWidth[key] = w;
        }
        return w;
    }

    public static float Measure(string text, SKTypeface tf, float size)
    {
        using SKFont f = Font(tf, size);
        float dw = DigitWidth(f), w = 0;
        foreach (char ch in text) w += char.IsDigit(ch) ? dw : W(f, ch.ToString());
        return w;
    }

    /// <summary>Draws text; y is the baseline. Digits all take the width of the widest digit.</summary>
    public float Text(string text, float x, float y, SKTypeface tf, float size, SKColor color, Align align = Align.Left, bool halo = false, float maxWidth = 0, bool glow = false)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        using SKFont f = Font(tf, size);
        float dw = DigitWidth(f);
        float w = Measure(text, tf, size);
        if (maxWidth > 0 && w > maxWidth)
        {
            // Names that do not fit are cut with an ellipsis rather than running into the next value.
            while (text.Length > 1 && Measure(text + "…", tf, size) > maxWidth) text = text[..^1];
            text = text.TrimEnd() + "…";
            w = Measure(text, tf, size);
        }
        float x0 = align switch { Align.Center => x - w / 2, Align.Right => x - w, _ => x };
        float glyphHeight = GlyphHeightScale;
        y -= size * .32f * (1 - glyphHeight);
        var visibility = new SKRect(x0, y - size * .78f * glyphHeight, x0 + w, y + size * .2f * glyphHeight);
        if (TextBoundsClip is SKRect clip && SKRect.Intersect(clip, visibility).IsEmpty ||
            TextGate.Hidden(canvas, visibility)) return w;
        using var restore = new SKAutoCanvasRestore(canvas);
        if (glyphHeight != 1)
            canvas.Scale(1, glyphHeight, x0, y);
        using var paint = new SKPaint { Color = color, IsAntialias = true };
        using var stroke = halo ? new SKPaint { Color = new SKColor(0, 0, 0, 140), IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = size * 0.11f, StrokeJoin = SKStrokeJoin.Round } : null;
        // large values on light liquid: a soft dark shadow behind the digits, like an engraving, so a yellow number
        // on yellow liquid still reads
        using var shade = halo && size >= 18 ? new SKPaint { Color = new SKColor(0, 0, 0, 200), IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * 0.16f) } : null;
        using var glowP = glow ? new SKPaint { Color = color.WithAlpha(210), IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * 0.14f), BlendMode = SKBlendMode.Plus } : null;
        float cx = x0;
        foreach (char ch in text)
        {
            string s = ch.ToString();
            float cw = W(f, s), adv = char.IsDigit(ch) ? dw : cw;
            float dx = char.IsDigit(ch) ? (dw - cw) / 2 : 0;
            if (glowP != null) { canvas.DrawText(s, cx + dx, y, f, glowP); canvas.DrawText(s, cx + dx, y, f, glowP); }
            if (shade != null) canvas.DrawText(s, cx + dx, y + size * .03f, f, shade);
            if (stroke != null) canvas.DrawText(s, cx + dx, y, f, stroke);
            canvas.DrawText(s, cx + dx, y, f, paint);
            cx += adv;
        }
        f.GetFontMetrics(out var m);
        var box = new SKRect(x0, y + m.Ascent * .78f * glyphHeight, x0 + w, y + m.Descent * .5f * glyphHeight);
        Boxes.Add(TextBoundsTransform is SKMatrix transform
            ? new TextBox(text, transform.MapRect(box), size * transform.ScaleX, Owner)
            : new TextBox(text, new SKRect(box.Left * Scale + Offset.X, box.Top * Scale + Offset.Y,
                box.Right * Scale + Offset.X, box.Bottom * Scale + Offset.Y), size * Scale, Owner));
        return w;
    }
}
