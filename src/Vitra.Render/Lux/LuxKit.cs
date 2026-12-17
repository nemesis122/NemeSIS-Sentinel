#nullable disable
using SkiaSharp;
using static Vitra.Render.FrameKeep;
namespace Vitra.Render;

/// <summary>The Luxury 3D heroes: metal, stone, carbon and gold instead of glass.</summary>
internal static partial class Lux
{
    public sealed record Side(string Label, string Name, float TempF, int Load, SKColor Accent, float Vel, SKColor Tc, bool HasTemp, bool HasLoad, string Main, string MainC, int Shown)
    {
        public int Temp => (int)MathF.Round(TempF);
        /// <summary>The value for wheels with digits: it rests on the number that is shown and only rolls on the way to a new one.</summary>
        public float Wheel { get { float e = TempF - Shown; return Shown + MathF.Sign(e) * MathF.Max(0, MathF.Abs(e) - .5f); } }
    }
    public static readonly string[] Ids = { "x-chrono", "x-hifi", "x-cockpit", "x-knobs", "x-monolith", "x-deco", "x-gems", "x-turbine", "x-tower", "x-counter", "x-sphere", "x-gyro", "x-tourbillon", "x-vault", "x-bullion", "x-rose", "x-piston", "x-crystal", "x-katana", "x-lens", "x-brakes", "x-speaker", "x-turntable", "x-splitflap", "x-coins", "x-cradle", "x-forge", "x-exhaust", "x-die", "x-astrolabe", "x-honeycomb", "x-throttle", "x-orb", "x-gyroliquid", "x-decanter", "x-reactor", "x-d-ferro", "x-d-coolant", "x-d-metal", "x-d-plasma", "x-d-hourglass", "x-d-waterfall", "x-d-gyrotank", "x-d-obsidian", "x-d-lspheres", "x-d-auroratank", "x-d-knobcounter", "x-d-pendulum", "x-d-armillary", "x-d-cube", "x-d-boiler", "x-d-drop", "x-d-floatmono", "x-d-manometer", "x-d-nixie", "x-d-thermo", "x-d-pilot", "x-d-tape", "x-d-compass", "x-d-waterland", "x-d-medal", "x-n-0", "x-n-1", "x-n-2", "x-n-3", "x-n-4", "x-n-5", "x-n-6", "x-n-7", "x-n-8", "x-n-9", "x-n-10", "x-n-11", "x-n-12", "x-n-13", "x-n-14", "x-n-15", "x-n-16", "x-n-17", "x-n-18", "x-n-19" };
    /// <summary>Designs that bring their own plate with the label and the name engraved on it.</summary>
    public static bool OwnPlate(int id) => id == 9;
    /// <summary>Tm drives the motion of the parts, Tq the particles, comets and the 3D sway.</summary>
    public static float Tm, Tq, MinU, MinBig, CapY;
    /// <summary>0 → 1 while Sentinel starts: needles sweep, wheels roll up, the fan unfolds.</summary>
    public static float Boot = 1;
    public static bool Sparks, Orbits, Tilt3D, Motion, Compact;
    public static SKColor LabelCol = new SKColor(0xFFA9B0B8);
    /// <summary>Told about every text that carries a value or a label: the text, its box on the canvas and its size there.</summary>
    public static Action<string, SKRect, float> Note;
    static float Unfold = 1, GemRot = 0;
    static readonly SKColor White = SKColors.White, Black = SKColors.Black;
    static readonly uint[] Steel = { 0xFFF4F6F8, 0xFF8A9098, 0xFFE4E8EC, 0xFF4E545C, 0xFFF0F2F4, 0xFF9299A2, 0xFFDDE1E6, 0xFF565C64, 0xFFF4F6F8 };
    static readonly uint[] Gold = { 0xFFFFF0B4, 0xFFC8962C, 0xFFFFE08A, 0xFF7A5210, 0xFFFFEAA0, 0xFFB8842A, 0xFFFFE49A, 0xFF80581A, 0xFFFFF0B4 };
    const float PI = MathF.PI;
    static float Hot(Side s) => Math.Clamp((s.TempF - 80) / 8f, 0, 1);
    internal static float Hash(int k) { uint x = (uint)(k * 2654435761u); x ^= x >> 15; x *= 2246822519u; x ^= x >> 13; return (x & 0xFFFFFF) / (float)0x1000000; }
    static void Glint(SKCanvas c, SKPath clip, SKRect r, float period, float phase, float a) { }
    static SKPath RectPath(SKRect r, float rad = 0) { var p = new SKPath(); p.AddRoundRect(r, rad, rad); return p; }
    static SKPath CirclePath(float cx, float cy, float r) { var p = new SKPath(); p.AddCircle(cx, cy, r); return p; }
    internal static void Tilt(SKCanvas c, float cx, float cy, float ry, float rx) { if (!Tilt3D) return; using var v = new SK3dView(); v.RotateYDegrees(ry); v.RotateXDegrees(rx); var m = v.Matrix; c.Translate(cx, cy); c.Concat(ref m); c.Translate(-cx, -cy); }
    internal static void Orbit(SKCanvas c, float cx, float cy, float rx, float ry, float rot, SKColor tc, bool front, float head, bool ring = true)
    {
        if (!Orbits) return;
        c.Save(); c.RotateDegrees(rot, cx, cy); float lo = front ? 0 : 180;
        if (ring) { using var tr = Arc(cx, cy, rx, ry, lo, 180); c.DrawPath(tr, Str(A(tc, front ? .38f : .16f), 1.1f)); }
        float h1 = ((head % 360) + 360) % 360; if (h1 < lo) h1 += 360; float h0 = MathF.Max(h1 - 64, lo);
        if (h1 <= lo + 180 + 64)
        {
            float e = MathF.Min(h1, lo + 180);
            if (e > h0) { using var cm = Arc(cx, cy, rx, ry, h0, e - h0); c.DrawPath(cm, SoftStr(A(tc, front ? .9f : .4f), 4.5f, 3)); c.DrawPath(cm, Str(A(Mix(tc, White, .6f), front ? 1 : .45f), 1.7f, true)); }
            if (h1 <= lo + 180) { float hx = cx + rx * Cos(h1), hy = cy + ry * Sin(h1); c.DrawCircle(hx, hy, 5, Soft(A(Mix(tc, White, .5f), front ? 1 : .5f), 3, true)); c.DrawCircle(hx, hy, 1.8f, Fill(A(White, front ? 1 : .55f))); }
        }
        c.Restore();
    }
    internal static void Rise(SKCanvas c, float cx, float y0, float y1, float spread, SKColor tc, int n, float al, int seed)
    {
        if (!Sparks) return;
        for (int k = 0; k < n; k++)
        {
            float pp = (Tq * (.4f + .3f * Hash(k + seed)) + Hash(k + seed + 20)) % 1, x = cx + (Hash(k + seed + 70) - .5f) * spread * (1 - .3f * pp) + 3 * MathF.Sin(Tq * 2 + k), y = y0 + (y1 - y0) * pp, a = MathF.Sin(PI * pp) * al;
            c.DrawCircle(x, y, 2.4f, Soft(A(tc, a), 2, true)); c.DrawCircle(x, y, .8f, Fill(A(Mix(tc, White, .7f), a)));
        }
    }
    static void Burst(SKCanvas c, float cx, float cy, float r0, float r1, SKColor tc, int n, float al, int seed)
    {
        if (!Sparks) return;
        for (int k = 0; k < n; k++)
        {
            float pp = (Tq * (.6f + .45f * Hash(k + seed)) + Hash(k + seed + 20)) % 1, ang = Hash(k + seed + 70) * 360 + 30 * pp, a = (1 - pp) * al; var p = Pol(cx, cy, r0 + (r1 - r0) * pp, ang); var q = Pol(cx, cy, r0 + (r1 - r0) * pp - 5, ang);
            c.DrawLine(q, p, SoftStr(A(tc, a), 1.6f, 1.2f)); c.DrawCircle(p, .9f, Fill(A(Mix(tc, White, .7f), a)));
        }
    }
    static float Cos(float d) => MathF.Cos(d * PI / 180); static float Sin(float d) => MathF.Sin(d * PI / 180);
    internal static SKColor A(SKColor c, float a) => c.WithAlpha((byte)(Math.Clamp(a, 0, 1) * 255));
    static SKColor C(uint v) => new SKColor(v);
    static SKColor[] Cs(uint[] v) => v.Select(x => new SKColor(x)).ToArray();
    internal static SKColor Mix(SKColor a, SKColor b, float t) { t = Math.Clamp(t, 0, 1); return new SKColor((byte)(a.Red + (b.Red - a.Red) * t), (byte)(a.Green + (b.Green - a.Green) * t), (byte)(a.Blue + (b.Blue - a.Blue) * t), (byte)(a.Alpha + (b.Alpha - a.Alpha) * t)); }
    static SKColor TempCol(float t)
    {
        (float, uint)[] st = { (30, 0xFF3BA0FF), (48, 0xFF3ED6A0), (60, 0xFFC9D24A), (70, 0xFFFFA23A), (82, 0xFFFF5A2A), (95, 0xFFFF2A2A) };
        if (t <= st[0].Item1) return C(st[0].Item2);
        for (int i = 1; i < st.Length; i++) if (t <= st[i].Item1) return Mix(C(st[i - 1].Item2), C(st[i].Item2), (t - st[i - 1].Item1) / (st[i].Item1 - st[i - 1].Item1));
        return C(st[^1].Item2);
    }
    static SKPaint Fill(SKColor c) => K(new SKPaint { Color = c, IsAntialias = true });
    static SKPaint FillS(SKShader s) => K(new SKPaint { Shader = s, IsAntialias = true });
    static SKPaint Str(SKColor c, float w, bool round = false) => K(new SKPaint { Color = c, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w, StrokeCap = round ? SKStrokeCap.Round : SKStrokeCap.Butt });
    static SKPaint StrS(SKShader s, float w) => K(new SKPaint { Shader = s, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = w });
    internal static SKPaint Soft(SKColor c, float blur, bool plus = false) => K(new SKPaint { Color = c, IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, blur), BlendMode = plus ? SKBlendMode.Plus : SKBlendMode.SrcOver });
    static SKPaint SoftStr(SKColor c, float w, float blur, bool plus = true) { var p = Soft(c, blur, plus); p.Style = SKPaintStyle.Stroke; p.StrokeWidth = w; p.StrokeCap = SKStrokeCap.Round; return p; }
    static SKShader LG(float x0, float y0, float x1, float y1, params uint[] cols) => SKShader.CreateLinearGradient(new SKPoint(x0, y0), new SKPoint(x1, y1), Cs(cols), null, SKShaderTileMode.Clamp);
    static SKShader LGP(float x0, float y0, float x1, float y1, uint[] cols, float[] pos) => SKShader.CreateLinearGradient(new SKPoint(x0, y0), new SKPoint(x1, y1), Cs(cols), pos, SKShaderTileMode.Clamp);
    static SKShader LGc(float x0, float y0, float x1, float y1, params SKColor[] cols) => SKShader.CreateLinearGradient(new SKPoint(x0, y0), new SKPoint(x1, y1), cols, null, SKShaderTileMode.Clamp);
    static SKShader RG(float cx, float cy, float r, params uint[] cols) => SKShader.CreateRadialGradient(new SKPoint(cx, cy), r, Cs(cols), null, SKShaderTileMode.Clamp);
    static SKShader RGP(float cx, float cy, float r, uint[] cols, float[] pos) => SKShader.CreateRadialGradient(new SKPoint(cx, cy), r, Cs(cols), pos, SKShaderTileMode.Clamp);
    static SKShader RGc(float cx, float cy, float r, params SKColor[] cols) => SKShader.CreateRadialGradient(new SKPoint(cx, cy), r, cols, null, SKShaderTileMode.Clamp);
    static SKShader SW(float cx, float cy, float rot, uint[] cols) => SKShader.CreateSweepGradient(new SKPoint(cx, cy), Cs(cols), null, SKMatrix.CreateRotationDegrees(rot, cx, cy));
    static SKPoint Pol(float cx, float cy, float r, float deg) => new SKPoint(cx + r * Cos(deg), cy + r * Sin(deg));
    static SKPath Poly(params SKPoint[] p) { var q = K(new SKPath()); q.MoveTo(p[0]); for (int i = 1; i < p.Length; i++) q.LineTo(p[i]); q.Close(); return q; }
    static SKPoint Pt(float x, float y) => new SKPoint(x, y);
    static SKPath Arc(float cx, float cy, float rx, float ry, float start, float sweep) { var q = K(new SKPath()); q.AddArc(new SKRect(cx - rx, cy - ry, cx + rx, cy + ry), start, sweep); return q; }

    /// <summary>Text. It never gets smaller than the smallest readable size; small print is left out when the hero is drawn small.
    /// rec = false: a shadow, glow or outline of a text that is told about once already. raw: part of the picture (a digit on a wheel).</summary>
    static float T(SKCanvas c, string s, float x, float y, float size, SKTypeface tf, SKColor col, int al = 0, SKShader sh = null, SKPaint custom = null, bool rec = true, bool raw = false)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        if (!raw) { if (Compact && size < 12) return 0; size = MathF.Max(size, size >= 20 ? MinBig : MinU); }
        using var f = new SKFont(tf, size) { Subpixel = true, Edging = SKFontEdging.Antialias };
        var p = custom ?? K(new SKPaint { Color = col, IsAntialias = true, Shader = sh });
        float w = Measure(s, tf, size); float xx = al == 0 ? x - w / 2 : al > 0 ? x - w : x;
        if (TextGate.Hidden(c, new SKRect(xx, y - size * .72f, xx + w, y + size * .1f))) return w;
        c.DrawText(s, xx, y, f, p);
        if (rec && !raw) Rec(c, s, new SKRect(xx, y - size * .72f, xx + w, y + size * .1f), size);
        return w;
    }
    /// <summary>The same text for the new designs (NewIdeas): readable minimum, small print left out when small, checked like every text.</summary>
    internal static float Text(SKCanvas c, string s, float x, float y, float size, SKTypeface tf, SKColor col, int al = 0, SKPaint custom = null, bool rec = true) => T(c, s, x, y, size, tf, col, al, null, custom, rec);
    static float Measure(string s, SKTypeface tf, float size) { using var mp = new SKPaint { Typeface = tf, TextSize = size, IsAntialias = true }; return mp.MeasureText(s); }
    static void Rec(SKCanvas c, string s, SKRect box, float size) { if (Note == null) return; var d = c.TotalMatrix.MapRect(box); Note(s, d, size * d.Height / Math.Max(.01f, box.Height)); }
    /// <summary>A name cut with an ellipsis so that it fits.</summary>
    static string Fit(string s, SKTypeface tf, float size, float maxW)
    {
        size = MathF.Max(size, MinU); if (Measure(s, tf, size) <= maxW) return s;
        while (s.Length > 1 && Measure(s + "…", tf, size) > maxW) s = s[..^1];
        return s.TrimEnd() + "…";
    }
    static void TGlow(SKCanvas c, string s, float x, float y, float size, SKTypeface tf, SKColor col, float blur, float a, int al = 0) => T(c, s, x, y, size, tf, col, al, null, Soft(A(col, a), blur, true), false);
    static void TOut(SKCanvas c, string s, float x, float y, float size, SKTypeface tf, SKColor col, float w, int al = 0) { var p = Str(col, w); p.StrokeJoin = SKStrokeJoin.Round; T(c, s, x, y, size, tf, col, al, null, p, false); }
    static void Eng(SKCanvas c, string s, float x, float y, float size, SKTypeface tf, SKColor dark, SKColor light, int al = 0) { T(c, s, x, y + .8f, size, tf, light, al, null, null, false); T(c, s, x, y, size, tf, dark, al); }

    static void Labels(SKCanvas c, Side[] sd, float[] cx)
    {
        for (int i = 0; i < sd.Length; i++)
        {
            if (Compact) { float sz = MathF.Max(12, MinU); c.DrawCircle(cx[i] - 78 + sz * .3f, CapY - sz * .36f, sz * .28f, Fill(sd[i].Tc)); T(c, sd[i].Label, cx[i] - 78 + sz * .8f, CapY, sz, Fonts.LabelBold, sd[i].Accent, -1); continue; }
            c.DrawCircle(cx[i] - 72, 80, 4, Fill(sd[i].Tc)); T(c, sd[i].Label, cx[i] - 60, 85, 13.5f, Fonts.LabelBold, sd[i].Accent, -1);
            if (!string.IsNullOrEmpty(sd[i].Name)) T(c, Fit(sd[i].Name, Fonts.Label, 11.2f, 170), cx[i], 317, 11.2f, Fonts.Label, LabelCol);
        }
    }
    static void Brushed(SKCanvas c, SKRect r, float rad, int seed, float a, bool vertical = false)
    {
        var rnd = new Random(seed); c.Save(); c.ClipRoundRect(new SKRoundRect(r, rad), antialias: true);
        if (!vertical) for (float y = r.Top; y < r.Bottom; y += .55f) { float v = (float)rnd.NextDouble(); c.DrawLine(r.Left, y, r.Right, y, Str(A(v > .5f ? White : Black, a * MathF.Abs(v - .5f) * 2), .55f)); }
        else for (float x = r.Left; x < r.Right; x += .55f) { float v = (float)rnd.NextDouble(); c.DrawLine(x, r.Top, x, r.Bottom, Str(A(v > .5f ? White : Black, a * MathF.Abs(v - .5f) * 2), .55f)); }
        c.Restore();
    }
    static void Screw(SKCanvas c, float x, float y, float r, uint[] metal, float rot)
    {
        c.DrawCircle(x + .6f, y + 1, r + .6f, Soft(A(Black, .7f), 1.2f));
        c.DrawCircle(x, y, r, FillS(SW(x, y, rot, metal))); c.DrawCircle(x, y, r, Str(A(Black, .55f), .6f));
        c.DrawLine(Pol(x, y, r - 1, rot + 20), Pol(x, y, r - 1, rot + 200), Str(A(Black, .8f), 1.1f));
        c.DrawLine(Pol(x, y + .7f, r - 1, rot + 20), Pol(x, y + .7f, r - 1, rot + 200), Str(A(White, .35f), .5f));
    }
    static void Glare(SKCanvas c, float cx, float cy, float r, float a = .19f)
    {
        c.Save(); using var dp = new SKPath(); dp.AddCircle(cx, cy, r); c.ClipPath(dp, antialias: true);
        c.DrawOval(new SKRect(cx - r * 1.35f, cy - r * 1.9f, cx + r * .75f, cy - r * .22f), FillS(LGc(0, cy - r, 0, cy - r * .2f, A(White, a), A(White, .01f))));
        c.Restore();
    }

    static void ChromeBall(SKCanvas c, float cx, float cy, float R, SKColor tc)
    {
        c.DrawCircle(cx, cy, R, FillS(RGP(cx - R * .28f, cy - R * .34f, R * 1.45f, new uint[] { 0xFFD4DAE4, 0xFF6A727E, 0xFF191B20, 0xFF020203 }, new[] { 0f, .34f, .72f, 1f })));
        c.Save(); using (var sp = CirclePath(cx, cy, R)) c.ClipPath(sp, antialias: true);
        c.DrawOval(new SKRect(cx - R * 1.15f, cy, cx + R * 1.15f, cy + R * .34f), Soft(A(Black, .62f), R * .1f));
        c.DrawOval(new SKRect(cx - R * .78f, cy + R * .52f, cx + R * .78f, cy + R * 1.12f), Soft(A(tc, .85f), R * .14f, true));
        c.Save(); c.RotateDegrees(-20, cx, cy); c.DrawRoundRect(new SKRect(cx - R * .62f, cy - R * .74f, cx + R * .16f, cy - R * .40f), R * .14f, R * .14f, Soft(A(White, .92f), R * .05f)); c.Restore();
        c.Restore();
        c.DrawCircle(cx, cy, R - .5f, StrS(LGc(0, cy - R, 0, cy + R, A(White, .55f), A(White, .02f), A(tc, .75f)), 1));
    }
    static void Gear(SKCanvas c, float x, float y, float r, int n, float rot, uint[] metal, int spokes)
    {
        using var p = new SKPath(); float st = 360f / n;
        for (int i = 0; i < n; i++) { float a = rot + i * st; var p0 = Pol(x, y, r - 2.6f, a); if (i == 0) p.MoveTo(p0); else p.LineTo(p0); p.LineTo(Pol(x, y, r, a + st * .2f)); p.LineTo(Pol(x, y, r, a + st * .5f)); p.LineTo(Pol(x, y, r - 2.6f, a + st * .7f)); }
        p.Close();
        c.Save(); c.Translate(1, 1.8f); c.DrawPath(p, Soft(A(Black, .75f), 1.6f)); c.Restore();
        c.DrawPath(p, FillS(SW(x, y, rot, metal))); c.DrawPath(p, Str(A(Black, .45f), .5f));
        c.DrawCircle(x, y, r * .72f, Fill(A(Black, .66f))); c.DrawCircle(x, y, r * .72f, StrS(LG(0, y - r, 0, y + r, 0xCC000000, 0x77FFFFFF), .7f));
        for (int k = 0; k < spokes; k++) { float a = rot + k * 360f / spokes; c.DrawLine(Pol(x, y, 0, a), Pol(x, y, r * .75f, a), StrS(SW(x, y, rot, metal), r * .14f)); }
        c.DrawCircle(x, y, r * .27f, FillS(SW(x, y, rot + 40, metal))); c.DrawCircle(x, y, r * .27f, Str(A(Black, .4f), .5f));
        c.DrawCircle(x, y, r * .13f, FillS(RG(x - r * .04f, y - r * .04f, r * .17f, 0xFFFFB0C0, 0xFFD0143C, 0xFF5A0818)));
    }
    static SKPath Hex(float x, float y, float r, float rot = 30) { var p = new SKPath(); for (int i = 0; i < 6; i++) { var q = Pol(x, y, r, rot + i * 60); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.Close(); return p; }
    internal static void Sparkle(SKCanvas c, float x, float y, float r)
    {
        c.DrawCircle(x, y, r * .45f, Soft(A(White, .9f), r * .3f, true));
        using var a = Poly(Pt(x - r, y), Pt(x, y - r * .12f), Pt(x + r, y), Pt(x, y + r * .12f)); using var b = Poly(Pt(x, y - r), Pt(x + r * .12f, y), Pt(x, y + r), Pt(x - r * .12f, y));
        c.DrawPath(a, Fill(White)); c.DrawPath(b, Fill(White));
    }
    static void SideText(SKCanvas c, Side s, float tx, SKColor tc)
    {
        T(c, s.Main, tx + 3, 190, 35, Fonts.NumberBold, White); if (s.HasTemp) T(c, "°C", tx, 207, 10.5f, Fonts.LabelBold, A(tc, .95f));
        if (!s.HasLoad) return;
        c.DrawLine(tx - 22, 218, tx + 22, 218, Str(A(White, .14f), .8f));
        T(c, "LOAD", tx, 234, 9.4f, Fonts.LabelBold, A(White, .5f)); T(c, s.Load + " %", tx, 253, 16, Fonts.NumberBold, A(White, .9f));
    }
    static void LoadLine(SKCanvas c, Side s, float cx, float y) { if (s.HasLoad) T(c, "LOAD  " + s.Load + " %", cx, y, 10.8f, Fonts.LabelBold, C(0xFFB8BEC6)); }
    static SKColor BB(float t)
    {
        (float, uint)[] st = { (20, 0xFF3A3D44), (45, 0xFF7A160A), (62, 0xFFE8480E), (75, 0xFFFF8A1C), (88, 0xFFFFC840), (100, 0xFFFFF4C0) };
        if (t <= st[0].Item1) return C(st[0].Item2);
        for (int i = 1; i < st.Length; i++) if (t <= st[i].Item1) return Mix(C(st[i - 1].Item2), C(st[i].Item2), (t - st[i - 1].Item1) / (st[i].Item1 - st[i - 1].Item1));
        return C(st[^1].Item2);
    }

    /// <summary>Which bars go with a Luxury 3D design in the lower part: "steel", "gold" or "carbon".</summary>
    public static string BarStyle(string hero) => hero switch
    {
        "x-deco" or "x-counter" or "x-gyro" or "x-gyroliquid" or "x-decanter" or "x-bullion" or "x-rose" or "x-katana" or "x-coins" or "x-astrolabe" or "x-hifi" or "x-turntable" => "gold",
        "x-cockpit" or "x-turbine" or "x-piston" or "x-brakes" or "x-speaker" or "x-lens" or "x-exhaust" or "x-throttle" or "x-die" or "x-forge" => "carbon",
        _ => "steel",
    };
    static SKShader barCarbon;
    /// <summary>One bar of the lower part in the style of the design: brushed steel with a light line, gold in black enamel, or LEDs on carbon.</summary>
    public static void Bar(SKCanvas c, string style, SKRect R, float f, SKColor col)
    {
        f = Math.Clamp(f, 0, 1); float cy = R.MidY; var I = new SKRect(R.Left + 1.6f, R.Top + 1.6f, R.Right - 1.6f, R.Bottom - 1.6f); float fx = I.Left + Math.Max(I.Width * f, style == "carbon" ? 0 : I.Height);
        if (style == "steel")
        {
            c.DrawRoundRect(SKRect.Inflate(R, 1, 1), R.Height / 2 + 1, R.Height / 2 + 1, FillS(LG(0, R.Top, 0, R.Bottom, 0xFF000000, 0xFF7A8088)));
            c.DrawRoundRect(R, R.Height / 2, R.Height / 2, Fill(C(0xFF07080A)));
            if (f <= 0) return; var F = new SKRect(I.Left, I.Top, fx, I.Bottom);
            c.DrawRoundRect(F, F.Height / 2, F.Height / 2, FillS(LG(0, F.Top, 0, F.Bottom, 0xFFE4E8EC, 0xFF8A9098, 0xFF3A3F46, 0xFF5A6068)));
            if (F.Width > 9) { c.DrawLine(F.Left + 4, cy + .4f, F.Right - 4, cy + .4f, Str(A(Black, .55f), 4.4f, true)); c.DrawLine(F.Left + 4, cy + .4f, F.Right - 4, cy + .4f, SoftStr(A(col, .95f), 4.5f, 2.4f)); c.DrawLine(F.Left + 4, cy + .4f, F.Right - 4, cy + .4f, Str(col, 2.8f, true)); c.DrawLine(F.Left + 4, F.Top + 1.1f, F.Right - 4, F.Top + 1.1f, Str(A(White, .8f), .7f)); }
        }
        else if (style == "gold")
        {
            c.DrawRoundRect(SKRect.Inflate(R, 1, 1), 3.5f, 3.5f, FillS(LG(0, R.Top, 0, R.Bottom, 0xFFFFF0B4, 0xFFC8962C, 0xFF6A4410)));
            c.DrawRoundRect(R, 2.5f, 2.5f, FillS(LG(0, R.Top, 0, R.Bottom, 0xFF000000, 0xFF14110A)));
            c.DrawLine(I.Left, R.Bottom + 2.6f, I.Left + I.Width * f, R.Bottom + 2.6f, Str(A(col, .95f), 1.3f));
            if (f <= 0) return; var F = new SKRect(I.Left, I.Top + .6f, fx, I.Bottom - .6f);
            c.DrawRect(F, Soft(A(C(0xFFFFC850), .45f), 3, true));
            c.DrawRect(F, FillS(LG(0, F.Top, 0, F.Bottom, 0xFFFFF6CC, 0xFFE8B840, 0xFFA87418, 0xFFD2A038))); c.DrawLine(F.Left, F.Top + .6f, F.Right, F.Top + .6f, Str(A(White, .85f), .6f));
            float dh = R.Height * .48f; using var dm = Poly(Pt(fx, cy - dh), Pt(fx + dh * .68f, cy), Pt(fx, cy + dh), Pt(fx - dh * .68f, cy));
            c.DrawPath(dm, FillS(LG(fx - 4, cy - 5, fx + 4, cy + 5, 0xFFFFFFFF, 0xFFFFE08A, 0xFF9A6C18))); c.DrawPath(dm, Str(A(C(0xFF2A1C04), .8f), .5f));
        }
        else
        {
            barCarbon ??= Carbon();
            c.DrawRoundRect(SKRect.Inflate(R, 1, 1), 3.5f, 3.5f, FillS(LG(0, R.Top, 0, R.Bottom, 0xFF000000, 0xFF6A7078)));
            c.DrawRoundRect(R, 2.5f, 2.5f, FillS(barCarbon)); c.DrawRoundRect(R, 2.5f, 2.5f, Fill(A(Black, .4f)));
            int n = Math.Max(6, (int)(I.Width / 6)); float sw = I.Width / n;
            for (int q = 0; q < n; q++)
            {
                var sr = new SKRect(I.Left + q * sw + .7f, I.Top + .8f, I.Left + (q + 1) * sw - .7f, I.Bottom - .8f); bool on = f > 0 && (q + .5f) / n <= Math.Max(f, .5f / n); var sc = q >= n - Math.Max(1, n / 7) ? C(0xFFFF3B30) : col;
                if (on) { c.DrawRect(sr, Soft(A(sc, .8f), 2.2f, true)); c.DrawRoundRect(sr, 1, 1, FillS(LGc(0, sr.Top, 0, sr.Bottom, Mix(sc, White, .55f), sc, Mix(sc, Black, .35f)))); }
                else c.DrawRoundRect(sr, 1, 1, Fill(A(Black, .55f)));
            }
        }
    }

    /// <summary>One core of the processor in the lower part: a column of steel, gold or LEDs on carbon instead of a test tube.</summary>
    public static void Core(SKCanvas c, string style, SKRect R, float f, SKColor col)
    {
        f = Math.Clamp(f, .03f, 1);
        var S = new SKRect(R.Left + 1.5f, R.Top, R.Right - 1.5f, R.Bottom); var I = new SKRect(S.Left + 1.4f, S.Top + 1.4f, S.Right - 1.4f, S.Bottom - 1.4f); float fy = I.Bottom - I.Height * f;
        if (style == "carbon")
        {
            barCarbon ??= Carbon();
            c.DrawRoundRect(SKRect.Inflate(S, 1, 1), 3, 3, FillS(LG(0, S.Top, 0, S.Bottom, 0xFF000000, 0xFF6A7078)));
            c.DrawRoundRect(S, 2, 2, FillS(barCarbon)); c.DrawRoundRect(S, 2, 2, Fill(A(Black, .4f)));
            int n = Math.Clamp((int)(I.Height / 5.5f), 4, 10); float sh = I.Height / n;
            for (int q = 0; q < n; q++)
            {
                var sr = new SKRect(I.Left + .4f, I.Bottom - (q + 1) * sh + .7f, I.Right - .4f, I.Bottom - q * sh - .7f); bool on = (q + .5f) / n <= Math.Max(f, .5f / n); var sc = q >= n - 1 ? C(0xFFFF3B30) : col;
                if (on) { c.DrawRect(sr, Soft(A(sc, .8f), 2, true)); c.DrawRoundRect(sr, 1, 1, Fill(Mix(sc, White, .2f))); } else c.DrawRoundRect(sr, 1, 1, Fill(A(Black, .55f)));
            }
            return;
        }
        bool gold = style == "gold"; float rad = gold ? 2 : Math.Min(5, S.Width / 2);
        c.DrawRoundRect(SKRect.Inflate(S, 1, 1), rad + 1, rad + 1, FillS(gold ? LG(0, S.Top, 0, S.Bottom, 0xFFFFF0B4, 0xFFC8962C, 0xFF6A4410) : LG(0, S.Top, 0, S.Bottom, 0xFF000000, 0xFF8A9098)));
        c.DrawRoundRect(S, rad, rad, Fill(C(0xFF07080A)));
        var F = new SKRect(I.Left, fy, I.Right, I.Bottom);
        if (gold)
        {
            c.DrawRect(F, Soft(A(C(0xFFFFC850), .4f), 2.5f, true)); c.DrawRect(F, FillS(LG(F.Left, 0, F.Right, 0, 0xFFA87418, 0xFFFFF6CC, 0xFFE8B840, 0xFF9A6C18)));
            c.DrawLine(F.Left, F.Top, F.Right, F.Top, Str(A(White, .9f), .8f)); c.DrawLine(S.Left - 2.2f, I.Bottom, S.Left - 2.2f, fy, Str(col, 1.2f));
        }
        else
        {
            c.DrawRoundRect(F, Math.Min(3.5f, F.Width / 2), Math.Min(3.5f, F.Width / 2), FillS(LG(F.Left, 0, F.Right, 0, 0xFF4A4F57, 0xFFE4E8EC, 0xFF8A9098, 0xFF3A3F46)));
            if (F.Height > 7) { c.DrawLine(F.MidX, F.Bottom - 3, F.MidX, F.Top + 3, SoftStr(A(col, .95f), 4, 2.2f)); c.DrawLine(F.MidX, F.Bottom - 3, F.MidX, F.Top + 3, Str(col, Math.Min(2.2f, F.Width * .3f), true)); }
        }
    }
    /// <summary>One drive in the lower part: a canister of steel, gold or carbon with a window that shows how full it is.</summary>
    public static void Drive(SKCanvas c, string style, SKRect R, float f, SKColor col)
    {
        f = Math.Clamp(f, .04f, 1); float capH = Math.Min(16, R.Height * .15f);
        var B = new SKRect(R.Left + 3, R.Top + capH, R.Right - 3, R.Bottom - 2); float mx = B.MidX, rad = Math.Min(7, B.Width * .2f);
        uint[] m = style == "gold" ? new uint[] { 0xFF6A4410, 0xFFE8B840, 0xFFFFF6CC, 0xFFC8962C, 0xFF7A5210, 0xFFB8842A, 0xFF4A2E06 } : style == "carbon" ? new uint[] { 0xFF050506, 0xFF30333A, 0xFF4A4F57, 0xFF1C1E22, 0xFF08090A, 0xFF22252A, 0xFF020203 } : new uint[] { 0xFF3A3F46, 0xFFB4BAC2, 0xFFFFFFFF, 0xFFA8AEB6, 0xFF565C64, 0xFF8A9098, 0xFF2A2D32 };
        c.DrawOval(new SKRect(B.Left - 4, B.Bottom - 4, B.Right + 6, B.Bottom + 6), Soft(A(Black, .9f), 3));
        c.DrawOval(new SKRect(B.Left - 2, B.Bottom - 3, B.Right + 2, B.Bottom + 5), Soft(A(col, .35f), 5, true));
        c.DrawRoundRect(new SKRect(mx - B.Width * .22f, R.Top + capH * .25f, mx + B.Width * .22f, B.Top + 6), 3, 3, FillS(LG(mx - B.Width * .22f, 0, mx + B.Width * .22f, 0, m)));
        c.DrawRoundRect(B, rad, rad, FillS(LG(B.Left, 0, B.Right, 0, m))); c.DrawRoundRect(B, rad, rad, Str(A(Black, .6f), .7f));
        if (style == "carbon")
        {
            barCarbon ??= Carbon(); c.Save(); using (var cp = RectPath(B, rad)) c.ClipPath(cp, antialias: true);
            c.DrawRect(B, K(new SKPaint { Shader = barCarbon, Color = A(White, .7f) })); c.DrawRect(B, FillS(LG(B.Left, 0, B.Right, 0, 0xAA000000, 0x00000000, 0x22FFFFFF, 0x00000000, 0xCC000000))); c.Restore();
        }
        foreach (float by in new[] { B.Top + 9, B.Bottom - 9 }) { c.DrawLine(B.Left + 1, by, B.Right - 1, by, Str(A(Black, .45f), 1.2f)); c.DrawLine(B.Left + 1, by + 1, B.Right - 1, by + 1, Str(A(White, .35f), .6f)); }
        float ww = Math.Min(6.5f, B.Width * .19f); var W = new SKRect(mx - ww, B.Top + 15, mx + ww, B.Bottom - 15); if (W.Height < 8) return;
        c.DrawRoundRect(SKRect.Inflate(W, 1, 1), ww + 1, ww + 1, FillS(LG(0, W.Top, 0, W.Bottom, 0xFF000000, 0xCCFFFFFF)));
        c.DrawRoundRect(W, ww, ww, Fill(C(0xFF050608)));
        var Fl = new SKRect(W.Left + 1.5f, W.Bottom - 1.5f - (W.Height - 3) * f, W.Right - 1.5f, W.Bottom - 1.5f); float fr = Math.Min(ww - 1.5f, Fl.Height / 2);
        c.DrawRoundRect(Fl, fr, fr, Soft(A(col, .8f), 3, true)); c.DrawRoundRect(Fl, fr, fr, FillS(LGc(0, Fl.Top, 0, Fl.Bottom, Mix(col, White, .5f), col, Mix(col, Black, .3f))));
        c.DrawLine(B.Left + 5, B.Top + 12, B.Left + 5, B.Bottom - 12, Str(A(White, style == "carbon" ? .12f : .45f), 1.2f));
    }
    /// <summary>The overheat alarm on one part: a calm red ring (or a frame around a plate) and a warning sign next to the label.</summary>
    public static void AlarmMark(SKCanvas c, int id, float cx, float pulse)
    {
        var red = C(0xFFFF2A20);
        using var glow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 7, Color = A(red, .8f * pulse), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6), BlendMode = SKBlendMode.Plus };
        using var line = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2.2f, Color = A(C(0xFFFF6A5A), .35f + .65f * pulse) };
        (float cy, float r) ring = id switch { 0 => (196, 80), 2 => (198, 79), 3 => (192, 80), 7 => (188, 79), 11 => (176, 78), 33 => (176, 78), 32 => (168, 74), 12 => (172, 76), 13 => (186, 81), 19 => (188, 81), 20 => (186, 81), 21 => (186, 81), 29 => (194, 78), 30 => (188, 76), _ => (0, 0) };
        if (ring.r > 0) { c.DrawCircle(cx, ring.cy, ring.r, glow); c.DrawCircle(cx, ring.cy, ring.r, line); }
        else { var rr = OwnPlate(id) ? new SKRect(cx - 83, 70, cx + 83, 320) : new SKRect(cx - 85, 91, cx + 85, 305); c.DrawRoundRect(rr, 10, 10, glow); c.DrawRoundRect(rr, 10, 10, line); }
        if (Compact || OwnPlate(id)) return;
        float bx = cx + 66, by = 80; using var tri = Poly(Pt(bx, by - 10), Pt(bx + 10.5f, by + 8), Pt(bx - 10.5f, by + 8));
        c.DrawPath(tri, Soft(A(red, .7f * pulse), 4, true)); c.DrawPath(tri, Fill(C(0xFFFFC737))); var ol = Str(C(0xFF2A1C04), 1.4f); ol.StrokeJoin = SKStrokeJoin.Round; c.DrawPath(tri, ol);
        c.DrawLine(bx, by - 3.5f, bx, by + 2.5f, Str(C(0xFF1A1204), 2.2f, true)); c.DrawCircle(bx, by + 5.6f, 1.3f, Fill(C(0xFF1A1204)));
    }

    /// <summary>Draws design id for the given parts (processor, graphics card) into area. Each part has a cell 177 wide.</summary>
    // the comet with a chrome moon from Chrome Spheres, for the round designs where it fits
    static readonly int[] CometIds = { 3, 6, 7, 11, 12, 17, 20, 21, 34, 29, 32, 33, 35, 36 + 6, 36 + 8, 36 + 10, 36 + 12, 36 + 15, 36 + 16, 36 + 17, 36 + 20, 36 + 22, 36 + 24 };
    static float CometY(int id) => id switch { 36 + 20 => 172, 17 => 205, 34 => 200, 3 => 192, 7 => 188, 12 => 190, 15 => 190, 20 => 186, 21 => 190, 6 => 196, 11 => 184, 29 => 190, 32 => 180, 33 => 184, 35 => 186, _ => 182 };
    static void CometRing(SKCanvas c, float x, float cy, int i, SKColor tc, bool front, float rx = 74, float ry = 24)
    {
        if (!Orbits) return;
        float hd = -Tq * 95 + i * 90, ma = Tq * 70 + i * 200, mr = 22; bool mfront = Sin(ma) > 0; float mx = x + rx * Cos(ma), my = cy + ry * Sin(ma);
        c.Save(); c.RotateDegrees(mr, x, cy); Orbit(c, x, cy, rx, ry, 0, Mix(tc, White, .5f), front, hd);
        if (front && mfront) { c.DrawCircle(mx + 1, my + 2, 6, Soft(A(Black, .6f), 2)); ChromeBall(c, mx, my, 6.5f, tc); }
        else if (!front && !mfront) ChromeBall(c, mx, my, 5.5f, tc);
        c.Restore();
    }
    /// <summary>The comet with the chrome moon for designs drawn outside Luxury 3D: the back half before the design,
    /// the front half after it. t is the design clock.</summary>
    public static void Comet(SKCanvas c, float x, float cy, float rx, float ry, int i, SKColor tc, bool front, float t)
    {
        float keepT = Tq; bool keepO = Orbits; Tq = t; Orbits = true;
        try { CometRing(c, x, cy, i, tc, front, rx, ry); } finally { Tq = keepT; Orbits = keepO; }
    }
    /// <summary>The floating pad of Chrome Spheres: a chrome disc with a glowing ring, a soft beam up to the object
    /// and light motes rising in it. py = the top of the disc, top = where the beam ends.</summary>
    public static void HoverPad(SKCanvas c, float cx, float py, float top, SKColor tc, float t, bool motes, float sc = 1)
    {
        c.Save(); c.Translate(cx, py); c.Scale(sc); c.Translate(-cx, -py); top = py + (top - py) / sc;
        using (var body = new SKPath()) { body.AddRect(new SKRect(cx - 50, py, cx + 50, py + 12)); body.AddOval(new SKRect(cx - 50, py + 1, cx + 50, py + 23)); c.DrawOval(new SKRect(cx - 56, py + 8, cx + 56, py + 30), Soft(A(Black, .9f), 5)); c.DrawPath(body, FillS(LG(cx - 50, 0, cx + 50, 0, 0xFF08090A, 0xFF565C64, 0xFF16181B, 0xFF4A4F57, 0xFF050506))); }
        c.DrawOval(new SKRect(cx - 50, py - 11, cx + 50, py + 11), FillS(LG(0, py - 11, 0, py + 11, 0xFF34373E, 0xFF101114)));
        c.DrawOval(new SKRect(cx - 50, py - 11, cx + 50, py + 11), Str(A(White, .3f), .7f));
        c.DrawOval(new SKRect(cx - 37, py - 8, cx + 37, py + 8), SoftStr(A(tc, .9f), 4, 4)); c.DrawOval(new SKRect(cx - 37, py - 8, cx + 37, py + 8), Str(Mix(tc, White, .5f), 1.5f));
        c.DrawOval(new SKRect(cx - 24, py - 5, cx + 24, py + 5), Soft(A(Black, .75f), 3));
        if (top < py - 4) using (var cone = Poly(Pt(cx - 37, py), Pt(cx + 37, py), Pt(cx + 26, top), Pt(cx - 26, top))) c.DrawPath(cone, K(new SKPaint { Shader = LGc(0, py, 0, top, A(tc, .30f), A(tc, .02f)), IsAntialias = true, BlendMode = SKBlendMode.Plus }));
        for (int k = 0; k < 10 && motes && top < py - 4; k++)
        {
            float pp = (t * (.5f + .3f * Hash(k + 3)) + Hash(k + 20)) % 1, ex = cx + (Hash(k + 70) - .5f) * 62 * (1 - .35f * pp), ey = py - pp * (py - top), al = MathF.Sin(PI * pp) * .9f;
            c.DrawCircle(ex, ey, 2.4f, Soft(A(tc, al), 2, true)); c.DrawCircle(ex, ey, .8f, Fill(A(Mix(tc, White, .7f), al)));
        }
        c.Restore();
    }
    // drafts that float and get the pad under them: Compass
    static float PadY(int id) => id switch { 36 + 22 => 256, _ => -1 };
    // liquid-metal plates under the Luxury pieces that stand on the floor: y, width
    static (float Y, float Rx) LuxPlate(int id) => id switch { 34 => (265, 58), 17 => (262, 70), _ => (-1, 0) };
    /// <summary>The load and value speed of the part being drawn, for the living waves.</summary>
    internal static float WaveL = .3f, WaveV;
    public static void Draw(SKCanvas c, int id, Side[] sd, SKRect area)
    {
        int n = sd.Length; var cx = new float[n]; for (int i = 0; i < n; i++) cx[i] = 101.5f + 177 * i;
        if (id == 2) { c.Save(); c.ClipRoundRect(new SKRoundRect(area, 10), antialias: true); c.DrawRect(area, FillS(Carbon())); c.DrawRect(area, FillS(LG(area.Left, area.Top, area.Right, area.Bottom, 0x00FFFFFF, 0x16FFFFFF, 0x00FFFFFF, 0x0CFFFFFF, 0x00FFFFFF))); c.DrawRect(area, FillS(RGc(area.MidX, area.MidY, 260, A(Black, 0), A(Black, .55f)))); c.Restore(); }
        if (id == 5) { c.Save(); c.ClipRoundRect(new SKRoundRect(area, 10), antialias: true); c.DrawRect(area, FillS(LG(0, area.Top, 0, area.Bottom, 0xFF17140D, 0xFF0B0A07, 0xFF060504))); c.DrawRect(area, FillS(RGc(area.MidX, area.Top + 40, 240, A(C(0xFFD2A038), .10f), A(Black, 0)))); c.Restore(); }
        if (id == 1) HiFi(c, sd, cx);
        if (id >= 61) { NewIdeas.DrawSides(c, id - 61, sd, Tm); return; }
        if (id >= 36 && Drafts.Full(id - 36)) { Drafts.DrawFull(c, id - 36, sd, area, Tm); return; }
        for (int i = 0; i < n; i++)
        {
            WaveL = sd[i].HasLoad ? sd[i].Load / 100f : .3f; WaveV = sd[i].Vel;
            var s = sd[i]; float x = cx[i]; var tc = s.Tc; float bob = Tilt3D ? 3.5f * MathF.Sin(Tq * 2 + i * 1.4f) : 0, hot = Hot(s);
            if (PadY(id) > 0) HoverPad(c, x, PadY(id), PadY(id) - 26, tc, Tq, Sparks, .82f);
            if (LuxPlate(id).Y > 0) OrbitExtras.FloorPlate(c, x, LuxPlate(id).Y, LuxPlate(id).Rx, Tm);
            bool comet = Array.IndexOf(CometIds, id) >= 0; if (comet) CometRing(c, x, CometY(id), i, tc, false, id is 36 + 20 or 17 ? 90 : 74, id == 36 + 20 ? 26 : 24);
            // a value jump gives the object a short jolt: it stretches up, squashes and settles with the value
            float jolt = Motion ? Math.Clamp(s.Vel / 260f, -1, 1) : 0;
            c.Save(); if (MathF.Abs(jolt) > .01f) { c.Translate(x, 262); c.Scale(1 - .025f * jolt, 1 + .045f * jolt); c.Translate(-x, -262); }
            switch (id)
            {
                case 0: { float rot = -14 + 6 * MathF.Sin(Tq * 1.1f + i), hd = Tq * 115 + i * 150; Orbit(c, x, 200, 84, 44, rot, tc, false, hd); c.Save(); c.Translate(0, bob); Tilt(c, x, 196, 18 * MathF.Sin(Tq * 1.4f + i * 1.7f), 12 * MathF.Cos(Tq * 1.1f + i)); Chrono(c, s, x); c.Restore(); Orbit(c, x, 200, 84, 44, rot, tc, true, hd); break; }
                case 2: { c.Save(); Tilt(c, x, 198, Math.Clamp(s.Vel * .5f, -18, 18) + 7 * MathF.Sin(Tq * 1.3f + i), 8 * MathF.Cos(Tq * 1.7f + i)); Cockpit(c, s, x);
                    if (Orbits) { float ha = Tq * 150 + i * 120; using (var cm = Arc(x, 198, 67.5f, 67.5f, ha - 60, 60)) { c.DrawPath(cm, SoftStr(A(C(0xFFFF3B30), .9f), 4.5f, 3)); c.DrawPath(cm, Str(C(0xFFFFB0A8), 1.6f, true)); } var hp = Pol(x, 198, 67.5f, ha); c.DrawCircle(hp, 5, Soft(A(C(0xFFFF6A5A), 1), 3, true)); c.DrawCircle(hp, 1.8f, Fill(White)); }
                    c.Restore(); break; }
                case 3: { c.Save(); Tilt(c, x, 192, 15 * MathF.Sin(Tq * 1.5f + i * 2), 15 * MathF.Cos(Tq * 1.5f + i * 2)); Knobs(c, s, x); c.Restore(); var hp = Pol(x, 192, 71, 135 + 270 * Math.Clamp((s.TempF - 20) / 80f, 0, 1)); Burst(c, hp.X, hp.Y, 3, 26 + 20 * hot, tc, 9, .9f, 11 + i); break; }
                case 4: { float hd = Tq * 105 + i * 170; Rise(c, x - 8, 296, 104, 130, tc, 12, .55f + .4f * hot, 5 + i); Orbit(c, x - 9, 262 + bob, 64, 12, -6, tc, false, hd); c.Save(); c.Translate(0, Tilt3D ? bob - 5 : 0); Monolith(c, s, x); c.Restore(); Orbit(c, x - 9, 262 + bob, 64, 12, -6, tc, true, hd); break; }
                case 5: { float bu = Boot - 1; Unfold = (Motion ? 1 + .035f * MathF.Sin(Tm * 3.2f + i) : 1) * (Boot < 1 ? 1 + 2.70158f * bu * bu * bu + 1.70158f * bu * bu : 1); Deco(c, s, x); Unfold = 1; Rise(c, x, 238, 104, 150, C(0xFFFFD870), 16, .85f, 31 + i); break; }
                case 6: { GemRot = Motion ? Tm * 30 * (i == 0 ? 1 : -1) : 0; Gem(c, s, x, i); GemRot = 0; Rise(c, x, 236, 100, 120, Mix(tc, White, .6f), 12, .9f, 51 + i); break; }
                case 7: { c.Save(); Tilt(c, x, 188, 20 * MathF.Cos(Tq * 1.6f + i * 2), 14 * MathF.Sin(Tq * 1.6f + i * 2)); Turbine(c, s, x); c.Restore(); Burst(c, x, 188, 62, 96, tc, 16, .25f + .75f * hot, 71 + i); break; }
                case 8: { float hd = Tq * 110 + i * 140; Orbit(c, x - 37, 198 + bob, 54, 13, -10, tc, false, hd); c.Save(); c.Translate(0, bob); Tower(c, s, x); c.Restore(); Orbit(c, x - 37, 198 + bob, 54, 13, -10, tc, true, hd); break; }
                case 9: Counter(c, s, x, i); break;
                case 10: { float hd = -Tq * 95 + i * 90, ma = Tq * 70 + i * 200, mr = 22; bool mfront = Sin(ma) > 0; float mx = x + 70 * Cos(ma), my = 164 + 24 * Sin(ma);
                    c.Save(); c.RotateDegrees(mr, x, 164); Orbit(c, x, 164, 70, 24, 0, Mix(tc, White, .5f), false, hd); if (Orbits && !mfront) ChromeBall(c, mx, my, 5.5f, tc); c.Restore(); Sphere(c, s, x);
                    c.Save(); c.RotateDegrees(mr, x, 164); Orbit(c, x, 164, 70, 24, 0, Mix(tc, White, .5f), true, hd); if (Orbits && mfront) { c.DrawCircle(mx + 1, my + 2, 6, Soft(A(Black, .6f), 2)); ChromeBall(c, mx, my, 6.5f, tc); } c.Restore(); break; }
                case 11: { c.Save(); c.Translate(0, -6); Tilt(c, x, 190, 17 * MathF.Cos(Tq * 1.2f + i * 2), 10 * MathF.Sin(Tq * 1.2f + i * 2)); Gyro(c, s, x); c.Restore(); Burst(c, x, 176, 30, 64, tc, 12, .45f + .5f * hot, 91 + i); break; }
                case 13: { float hd = Tq * 75 + i * 150, rot = -12 + 5 * MathF.Sin(Tq * 1.1f + i); Orbit(c, x, 190, 86, 42, rot, tc, false, hd); c.Save(); Tilt(c, x, 186, 16 * MathF.Sin(Tq * 1.4f + i * 1.7f), 10 * MathF.Cos(Tq * 1.1f + i)); Vault(c, s, x); c.Restore(); Orbit(c, x, 190, 86, 42, rot, tc, true, hd); break; }
                case 19: { c.Save(); Tilt(c, x, 188, 17 * MathF.Sin(Tq * 1.3f + i * 2), 11 * MathF.Cos(Tq * 1.5f + i)); Lens(c, s, x);
                    if (Orbits) { float ha = Tq * 100 + i * 120; using (var cm = Arc(x, 188, 69.5f, 69.5f, ha - 60, 60)) { c.DrawPath(cm, SoftStr(A(tc, .9f), 4.5f, 3)); c.DrawPath(cm, Str(Mix(tc, White, .6f), 1.6f, true)); } var hp = Pol(x, 188, 69.5f, ha); c.DrawCircle(hp, 5, Soft(A(Mix(tc, White, .5f), 1), 3, true)); c.DrawCircle(hp, 1.8f, Fill(White)); }
                    c.Restore(); break; }
                case 20: { c.Save(); Tilt(c, x, 186, 18 * MathF.Cos(Tq * 1.5f + i * 2), 12 * MathF.Sin(Tq * 1.5f + i * 2)); Brakes(c, s, x); c.Restore(); Burst(c, x, 186, 46, 92, tc, 18, .15f + .85f * hot, 111 + i); break; }
                case 17: { c.Save(); c.Translate(0, Tilt3D ? 4.5f * MathF.Sin(Tq * 1.8f + i * 1.6f) : 0); Crystals(c, s, x); c.Restore(); Rise(c, x, 250, 100, 130, Mix(tc, White, .6f), 16, .95f, 131 + i); break; }
                case 26: { Forge(c, s, x); var bbc = BB(s.TempF); float ff = Math.Clamp((s.TempF - 40) / 50f, 0, 1); Burst(c, x + 2, 203, 16, 60 + 30 * hot, bbc, 20, .35f + .65f * ff, 151 + i); Rise(c, x, 196, 110, 90, bbc, 10, .5f + .5f * hot, 171 + i); break; }
                case 12: Tourbillon(c, s, x); break; case 14: Bullion(c, s, x); break; case 15: RoseRings(c, s, x); break;
                case 16: Pistons(c, s, x); break; case 18: Katana(c, s, x); break;
                case 21: Speaker(c, s, x); break; case 22: Turntable(c, s, x, i); break; case 23: SplitFlap(c, s, x, i); break;
                case 24: Coins(c, s, x); break; case 25: Cradle(c, s, x); break; case 27: Exhaust(c, s, x); break;
                case 32: Orb(c, s, x, i); break;
                case 33: { c.Save(); c.Translate(0, -6); Tilt(c, x, 190, 12 * MathF.Cos(Tq * 1.0f + i * 2), 8 * MathF.Sin(Tq * 1.0f + i * 2)); GyroLiquid(c, s, x, i); c.Restore(); break; }
                case 34: Decanter(c, s, x, i); break; case 35: Reactor(c, s, x, i); break;
                case 28: Die(c, s, x); break; case 29: Astrolabe(c, s, x); break; case 30: Honeycomb(c, s, x); break; case 31: Throttle(c, s, x, i); break;
                default: if (id >= 36) { c.Save(); c.Translate(0, bob * .6f); Tilt(c, x, 196, 10 * MathF.Sin(Tq * 1.2f + i * 2), 6 * MathF.Cos(Tq * 1.0f + i)); Drafts.Draw(c, id - 36, sd, i, Tm); c.Restore(); Rise(c, x, 240, 100, 130, Mix(tc, White, .6f), 12, .35f + .6f * hot, 201 + i); } break;
            }
            c.Restore();
            if (comet) CometRing(c, x, CometY(id), i, tc, true, id is 36 + 20 or 17 ? 90 : 74, id == 36 + 20 ? 26 : 24);
        }
        if (!OwnPlate(id)) Labels(c, sd, cx);
    }
}
