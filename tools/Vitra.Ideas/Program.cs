using SkiaSharp;
using Vitra.Render;

// Drafts of new hero designs for NemeSIS Sentinel (not in the app): one card per idea, plus contact sheets.
// args: outDir [time]
string outDir = args[0]; float T = args.Length > 1 ? float.Parse(args[1]) : 1.3f;
Directory.CreateDirectory(outDir);
const int CW = 540, CH = 800;
SKColor gold = new(0xFF, 0xC4, 0x3D), white = new(0xF4, 0xF6, 0xFA), soft = new(0xA8, 0xB0, 0xC0), cyan = new(0x4D, 0xE8, 0xFF);
float cpuT = 67, cpuL = .54f, gpuT = 58, gpuL = .81f, ram = .46f;

float Clamp01(float v) => Math.Clamp(v, 0f, 1f);
float Hash(int i) { uint x = (uint)i * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u; x = (x >> 22) ^ x; return (x & 0xFFFFFF) / (float)0x1000000; }
SKColor Mix(SKColor a, SKColor b, float k) { k = Clamp01(k); return new SKColor((byte)(a.Red + (b.Red - a.Red) * k), (byte)(a.Green + (b.Green - a.Green) * k), (byte)(a.Blue + (b.Blue - a.Blue) * k), (byte)(a.Alpha + (b.Alpha - a.Alpha) * k)); }
SKColor TempCol(float temp)
{
    var stops = new (float T, SKColor C)[] { (20, new SKColor(0x3A, 0x9B, 0xFF)), (45, new SKColor(0x2E, 0xE6, 0xA6)), (65, new SKColor(0xFF, 0xC4, 0x3D)), (80, new SKColor(0xFF, 0x7A, 0x2E)), (92, new SKColor(0xFF, 0x30, 0x40)) };
    if (temp <= stops[0].T) return stops[0].C;
    for (int i = 1; i < stops.Length; i++) if (temp <= stops[i].T) return Mix(stops[i - 1].C, stops[i].C, (temp - stops[i - 1].T) / (stops[i].T - stops[i - 1].T));
    return stops[^1].C;
}
void Text(SKCanvas c, string s, float x, float y, float size, SKColor col, SKTypeface tf, float a = 1, bool glow = false, SKTextAlign align = SKTextAlign.Center)
{
    using var p = new SKPaint { Typeface = tf, TextSize = size, Color = col.WithAlpha((byte)(col.Alpha * Clamp01(a))), IsAntialias = true, SubpixelText = true, TextAlign = align };
    if (glow) { using var g = new SKPaint { Typeface = tf, TextSize = size, Color = col.WithAlpha(170), IsAntialias = true, TextAlign = align, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * .2f) }; c.DrawText(s, x, y, g); }
    c.DrawText(s, x, y, p);
}
void Glow(SKCanvas c, float x, float y, float r, SKColor col, float a)
{
    using var p = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), r, new[] { col.WithAlpha((byte)(255 * Clamp01(a))), col.WithAlpha(0) }, SKShaderTileMode.Clamp), BlendMode = SKBlendMode.Plus };
    c.DrawCircle(x, y, r, p);
}
SKPaint Fill(SKColor col) => new() { IsAntialias = true, Color = col };
SKPaint Stroke(SKColor col, float w) => new() { IsAntialias = true, Color = col, Style = SKPaintStyle.Stroke, StrokeWidth = w };
SKPaint Lin(float x0, float y0, float x1, float y1, SKColor[] cols, float[]? pos = null) => new() { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(x0, y0), new SKPoint(x1, y1), cols, pos, SKShaderTileMode.Clamp) };
SKPaint Rad(float x, float y, float r, SKColor[] cols, float[]? pos = null) => new() { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), r, cols, pos, SKShaderTileMode.Clamp) };
SKColor[] Metal = { new(70, 74, 84), new(205, 210, 220), new(110, 115, 128), new(50, 53, 60) };
SKColor[] Brass = { new(90, 60, 20), new(240, 200, 110), new(170, 120, 45), new(80, 50, 15) };

// ---------------------------------------------------------------- 12 heroes (draw into 0..540 x 60..560)
void Hourglass(SKCanvas c)
{
    foreach (var (cx, temp, load, lab) in new[] { (160f, cpuT, cpuL, "CPU"), (380f, gpuT, gpuL, "GPU") })
    {
        var col = TempCol(temp);
        using var frame = Lin(cx - 90, 0, cx + 90, 0, Brass, new[] { 0, .35f, .7f, 1 });
        c.DrawRoundRect(new SKRect(cx - 95, 90, cx + 95, 112), 8, 8, frame); c.DrawRoundRect(new SKRect(cx - 95, 498, cx + 95, 520), 8, 8, frame);
        c.DrawRect(cx - 92, 112, 10, 386, frame); c.DrawRect(cx + 82, 112, 10, 386, frame);
        using var glass = new SKPath();
        glass.MoveTo(cx - 70, 114); glass.CubicTo(cx - 70, 240, cx - 8, 270, cx - 8, 305); glass.CubicTo(cx - 8, 340, cx - 70, 370, cx - 70, 496);
        glass.LineTo(cx + 70, 496); glass.CubicTo(cx + 70, 370, cx + 8, 340, cx + 8, 305); glass.CubicTo(cx + 8, 270, cx + 70, 240, cx + 70, 114); glass.Close();
        using (var gp = Fill(new SKColor(255, 255, 255, 18))) c.DrawPath(glass, gp);
        c.Save(); c.ClipPath(glass, antialias: true);
        float topY = 114 + 180 * load; // sand left on top shrinks with load
        using var sand = Lin(0, 120, 0, 500, new[] { Mix(col, SKColors.White, .25f), col, Mix(col, SKColors.Black, .35f) });
        using (var tp = new SKPath()) { tp.MoveTo(cx - 80, topY + 14); tp.QuadTo(cx, topY - 6, cx + 80, topY + 14); tp.LineTo(cx + 80, 300); tp.LineTo(cx - 80, 300); tp.Close(); c.DrawPath(tp, sand); }
        float pile = 496 - 150 * load;
        using (var bp = new SKPath()) { bp.MoveTo(cx - 80, 496); bp.LineTo(cx - 80, pile + 50); bp.QuadTo(cx, pile - 30, cx + 80, pile + 50); bp.LineTo(cx + 80, 496); bp.Close(); c.DrawPath(bp, sand); }
        using (var st = Stroke(Mix(col, SKColors.White, .3f), 3)) c.DrawLine(cx, 305, cx, pile + 12, st);
        using (var dp = Fill(Mix(col, SKColors.White, .5f))) for (int i = 0; i < 12; i++) c.DrawCircle(cx + (Hash(i) - .5f) * 10, 310 + Hash(i + 9) * (pile - 300), 1.6f, dp);
        c.Restore();
        using (var hl = Stroke(new SKColor(255, 255, 255, 90), 2.5f)) c.DrawPath(glass, hl);
        Text(c, lab, cx, 556, 22, soft, Fonts.Orbitron);
    }
}
void Aquarium(SKCanvas c)
{
    var tank = new SKRect(30, 110, 510, 520);
    var water = Mix(new SKColor(0x1E, 0x7A, 0xC8), TempCol(cpuT), .25f);
    using (var wp = Lin(0, 150, 0, 520, new[] { Mix(water, SKColors.White, .2f), water, Mix(water, SKColors.Black, .55f) })) c.DrawRoundRect(new SKRect(tank.Left, 150, tank.Right, tank.Bottom), 14, 14, wp);
    using (var rays = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 150), new SKPoint(0, 450), new[] { new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp) })
        for (int i = 0; i < 5; i++) { using var rp = new SKPath(); float x = 70 + i * 95; rp.MoveTo(x, 150); rp.LineTo(x + 40, 150); rp.LineTo(x + 90, 470); rp.LineTo(x + 20, 470); rp.Close(); c.DrawPath(rp, rays); }
    // sand + plants
    using (var sp = Lin(0, 470, 0, 520, new[] { new SKColor(0xC8, 0xA8, 0x70), new SKColor(0x7A, 0x60, 0x38) })) { using var path = new SKPath(); path.MoveTo(tank.Left, 520); path.LineTo(tank.Left, 480); path.QuadTo(270, 455, tank.Right, 485); path.LineTo(tank.Right, 520); path.Close(); c.DrawPath(path, sp); }
    using (var pl = Stroke(new SKColor(0x2E, 0xC0, 0x70), 7)) { pl.StrokeCap = SKStrokeCap.Round; for (int i = 0; i < 7; i++) { float x = 60 + i * 70 + Hash(i) * 30; using var path = new SKPath(); path.MoveTo(x, 485); path.QuadTo(x + 25 * MathF.Sin(T + i), 420, x + 10 * MathF.Sin(T * 1.3f + i), 360 - Hash(i + 3) * 60); c.DrawPath(path, pl); } }
    // fish: count = load, speed shown as motion lines
    for (int i = 0; i < 7; i++)
    {
        float x = 70 + Hash(i + 20) * 380, y = 200 + Hash(i + 30) * 220; var fc = i % 3 == 0 ? new SKColor(0xFF, 0x8A, 0x2E) : i % 3 == 1 ? new SKColor(0xFF, 0xD4, 0x3D) : cyan; int dir = i % 2 == 0 ? 1 : -1;
        c.Save(); c.Translate(x, y); c.Scale(dir, 1);
        using var body = new SKPath(); body.AddOval(new SKRect(-24, -12, 24, 12)); using (var bp = Fill(fc)) c.DrawPath(body, bp);
        using var tail = new SKPath(); tail.MoveTo(-20, 0); tail.LineTo(-40, -13); tail.LineTo(-40, 13); tail.Close(); using (var tp = Fill(Mix(fc, SKColors.Black, .2f))) c.DrawPath(tail, tp);
        using (var ep = Fill(SKColors.White)) c.DrawCircle(12, -3, 4, ep); using (var ep2 = Fill(SKColors.Black)) c.DrawCircle(13, -3, 2, ep2);
        using (var ml = Stroke(new SKColor(255, 255, 255, 70), 2)) { c.DrawLine(-50, -6, -72, -6, ml); c.DrawLine(-50, 4, -80, 4, ml); }
        c.Restore();
    }
    using (var bb = Stroke(new SKColor(255, 255, 255, 140), 2)) for (int i = 0; i < 14; i++) c.DrawCircle(470 + Hash(i) * 14, 460 - i * 22, 3 + Hash(i + 4) * 4, bb);
    using (var gl = Stroke(new SKColor(255, 255, 255, 110), 3)) c.DrawRoundRect(tank, 14, 14, gl);
    using (var lid = Lin(0, 0, 540, 0, Metal, new[] { 0, .3f, .7f, 1 })) c.DrawRoundRect(new SKRect(20, 98, 520, 116), 6, 6, lid);
    Text(c, "water 67 °C  ·  fish = load", 270, 556, 22, soft, Fonts.Label);
}
void Neon(SKCanvas c)
{
    using (var brick = Fill(new SKColor(0x2A, 0x16, 0x14))) c.DrawRect(10, 70, 520, 500, brick);
    using (var mortar = Stroke(new SKColor(0x12, 0x0A, 0x0A), 3)) for (int r = 0; r < 18; r++) { float y = 70 + r * 28; c.DrawLine(10, y, 530, y, mortar); for (int k = 0; k < 9; k++) { float x = 10 + k * 64 + (r % 2) * 32; c.DrawLine(x, y, x, y + 28, mortar); } }
    void NeonText(string s, float x, float y, float size, SKColor col, bool flick = false)
    {
        using var g = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = size, TextAlign = SKTextAlign.Center, Color = col.WithAlpha(150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * .22f) };
        using var tube = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = size, TextAlign = SKTextAlign.Center, Style = SKPaintStyle.Stroke, StrokeWidth = size * .07f, Color = Mix(col, SKColors.White, .55f), StrokeJoin = SKStrokeJoin.Round };
        using var tube2 = new SKPaint { IsAntialias = true, Typeface = Fonts.Exo, TextSize = size, TextAlign = SKTextAlign.Center, Style = SKPaintStyle.Stroke, StrokeWidth = size * .14f, Color = col.WithAlpha(200), StrokeJoin = SKStrokeJoin.Round, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3) };
        c.DrawText(s, x, y, g); c.DrawText(s, x, y, tube2); c.DrawText(s, x, y, tube);
    }
    Glow(c, 270, 230, 300, TempCol(cpuT), .25f); Glow(c, 270, 420, 300, TempCol(gpuT), .2f);
    NeonText("CPU", 140, 220, 70, new SKColor(0xFF, 0x4D, 0xC8)); NeonText($"{cpuT}°", 360, 230, 110, TempCol(cpuT));
    NeonText("GPU", 140, 410, 70, new SKColor(0x4D, 0xE8, 0xFF)); NeonText($"{gpuT}°", 360, 420, 110, TempCol(gpuT));
    using (var wire = Stroke(new SKColor(40, 40, 45), 3)) { c.DrawLine(80, 70, 120, 160, wire); c.DrawLine(470, 70, 430, 160, wire); }
    NeonText("OPEN 24/7", 270, 510, 40, new SKColor(0x7C, 0xFF, 0x6A));
    Text(c, "flickers like a real sign when hot", 270, 556, 22, soft, Fonts.Label);
}
void Gauge(SKCanvas c, float cx, float cy, float r, float v, string lab, string val, SKColor accent, bool brass = false, int ticks = 10)
{
    using (var bez = Lin(cx - r, cy - r, cx + r, cy + r, brass ? Brass : Metal, new[] { 0, .35f, .7f, 1 })) c.DrawCircle(cx, cy, r + 12, bez);
    using (var face = Rad(cx, cy - r * .3f, r * 1.3f, brass ? new[] { new SKColor(0xF4, 0xE8, 0xC8), new SKColor(0xC8, 0xB0, 0x80) } : new[] { new SKColor(0x22, 0x24, 0x2C), new SKColor(0x08, 0x09, 0x0C) })) c.DrawCircle(cx, cy, r, face);
    var ink = brass ? new SKColor(0x3A, 0x26, 0x10) : white;
    float a0 = 135, sweep = 270;
    using (var red = Stroke(new SKColor(0xFF, 0x30, 0x40, 220), r * .08f)) c.DrawArc(new SKRect(cx - r * .82f, cy - r * .82f, cx + r * .82f, cy + r * .82f), a0 + sweep * .8f, sweep * .2f, false, red);
    using var tk = Stroke(ink, 2.5f);
    for (int i = 0; i <= ticks * 5; i++)
    {
        float a = (a0 + sweep * i / (ticks * 5)) * MathF.PI / 180, r1 = i % 5 == 0 ? r * .72f : r * .8f;
        tk.StrokeWidth = i % 5 == 0 ? 3.5f : 1.5f; c.DrawLine(cx + MathF.Cos(a) * r1, cy + MathF.Sin(a) * r1, cx + MathF.Cos(a) * r * .88f, cy + MathF.Sin(a) * r * .88f, tk);
        if (i % 5 == 0) Text(c, (i / 5).ToString(), cx + MathF.Cos(a) * r * .58f, cy + MathF.Sin(a) * r * .58f + 8, r * .14f, ink, Fonts.Exo);
    }
    Text(c, lab, cx, cy + r * .38f, r * .14f, accent, Fonts.Orbitron);
    Text(c, val, cx, cy + r * .62f, r * .2f, ink, Fonts.Exo);
    float an = (a0 + sweep * v) * MathF.PI / 180;
    using (var nd = new SKPaint { IsAntialias = true, Color = accent, StrokeWidth = 5, StrokeCap = SKStrokeCap.Round }) { using var sh = new SKPaint { IsAntialias = true, Color = accent.WithAlpha(120), StrokeWidth = 12, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }; c.DrawLine(cx, cy, cx + MathF.Cos(an) * r * .86f, cy + MathF.Sin(an) * r * .86f, sh); c.DrawLine(cx - MathF.Cos(an) * r * .15f, cy - MathF.Sin(an) * r * .15f, cx + MathF.Cos(an) * r * .86f, cy + MathF.Sin(an) * r * .86f, nd); }
    using (var hub = Lin(cx - 14, cy - 14, cx + 14, cy + 14, Metal)) c.DrawCircle(cx, cy, 14, hub);
    using (var gl = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(cx, cy - r), new SKPoint(cx, cy), new[] { new SKColor(255, 255, 255, 35), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp) }) c.DrawOval(cx, cy - r * .45f, r * .8f, r * .45f, gl);
}
void Dashboard(SKCanvas c)
{
    using (var carbon = Fill(new SKColor(0x14, 0x15, 0x18))) c.DrawRoundRect(new SKRect(10, 80, 530, 540), 30, 30, carbon);
    using (var weave = Stroke(new SKColor(255, 255, 255, 8), 4)) for (int i = -20; i < 40; i++) c.DrawLine(10 + i * 18, 80, 10 + i * 18 + 460, 540, weave);
    Gauge(c, 150, 290, 100, cpuL, "x1000 RPM", $"CPU {cpuT}°", new SKColor(0xFF, 0x4D, 0x2E));
    Gauge(c, 390, 290, 100, gpuL, "x1000 RPM", $"GPU {gpuT}°", new SKColor(0xFF, 0x4D, 0x2E));
    // fuel = RAM
    using (var fb = Fill(new SKColor(255, 255, 255, 25))) c.DrawRoundRect(new SKRect(150, 470, 390, 488), 9, 9, fb);
    using (var ff = Lin(150, 0, 390, 0, new[] { new SKColor(0xFF, 0x30, 0x40), gold, new SKColor(0x2E, 0xE6, 0xA6) })) c.DrawRoundRect(new SKRect(150, 470, 150 + 240 * (1 - ram), 488), 9, 9, ff);
    Text(c, "E", 135, 487, 20, soft, Fonts.Exo); Text(c, "F", 405, 487, 20, soft, Fonts.Exo); Text(c, "RAM FREE", 270, 520, 18, soft, Fonts.Orbitron);
    Text(c, "red line from 85 °C", 270, 556, 22, soft, Fonts.Label);
}
void Thermometers(SKCanvas c)
{
    using (var board = Lin(0, 80, 0, 540, new[] { new SKColor(0xE8, 0xE2, 0xD4), new SKColor(0xC8, 0xC0, 0xAC) })) c.DrawRoundRect(new SKRect(40, 80, 500, 540), 18, 18, board);
    var items = new[] { ("CPU", cpuT), ("GPU", gpuT), ("SSD", 41f), ("RAM", 38f) };
    for (int i = 0; i < items.Length; i++)
    {
        var (lab, temp) = items[i]; float x = 115 + i * 105, top = 120, bot = 450; float lv = Clamp01(temp / 100f);
        using (var ink = Stroke(new SKColor(0x30, 0x28, 0x20), 2)) for (int k = 0; k <= 10; k++) { float y = bot - (bot - top) * k / 10f; c.DrawLine(x + 22, y, x + (k % 5 == 0 ? 42 : 34), y, ink); if (k % 5 == 0) Text(c, $"{k * 10}", x + 58, y + 6, 15, new SKColor(0x30, 0x28, 0x20), Fonts.Exo); }
        using (var glass = Fill(new SKColor(255, 255, 255, 170))) { c.DrawRoundRect(new SKRect(x - 13, top - 20, x + 13, bot + 10), 13, 13, glass); c.DrawCircle(x, bot + 30, 30, glass); }
        var merc = new SKColor(0xE0, 0x20, 0x30);
        using (var mp = Lin(x - 6, 0, x + 6, 0, new[] { Mix(merc, SKColors.Black, .3f), Mix(merc, SKColors.White, .3f), Mix(merc, SKColors.Black, .3f) })) { c.DrawRect(x - 6, bot - (bot - top) * lv, 12, (bot - top) * lv + 20, mp); }
        using (var bulb = Rad(x - 8, bot + 22, 30, new[] { Mix(merc, SKColors.White, .5f), merc, Mix(merc, SKColors.Black, .4f) })) c.DrawCircle(x, bot + 30, 22, bulb);
        using (var hl = Fill(new SKColor(255, 255, 255, 120))) c.DrawRect(x - 9, top, 3, bot - top, hl);
        Text(c, lab, x, 528, 20, new SKColor(0x30, 0x28, 0x20), Fonts.Orbitron);
    }
    Text(c, "classic glass, red spirit, paper scale", 270, 572, 22, soft, Fonts.Label);
}
void Reactor(SKCanvas c)
{
    var blue = new SKColor(0x3A, 0x9B, 0xFF);
    using (var pool = Rad(270, 310, 260, new[] { new SKColor(0x20, 0x70, 0xFF, 255), new SKColor(0x08, 0x20, 0x60), new SKColor(0x02, 0x06, 0x14) }, new[] { 0, .55f, 1 })) c.DrawCircle(270, 310, 240, pool);
    using (var ring = Stroke(new SKColor(0x60, 0x68, 0x78), 16)) c.DrawCircle(270, 310, 246, ring);
    using (var ring2 = Stroke(new SKColor(0xFF, 0xC4, 0x3D, 200), 4)) { ring2.PathEffect = SKPathEffect.CreateDash(new[] { 26f, 18f }, 0); c.DrawCircle(270, 310, 230, ring2); }
    int n = 0;
    for (int gy = -3; gy <= 3; gy++)
        for (int gx = -3; gx <= 3; gx++)
        {
            float x = 270 + gx * 52, y = 310 + gy * 52; if ((x - 270) * (x - 270) + (y - 310) * (y - 310) > 175 * 175) continue;
            float on = (n++ % 7) / 7f < (gx < 0 ? cpuL : gpuL) ? 1 : .2f;
            Glow(c, x, y, 50, Mix(blue, cyan, on), .55f * on);
            using (var rod = Rad(x - 6, y - 6, 22, new[] { Mix(cyan, SKColors.White, on * .8f), Mix(blue, SKColors.Black, .5f * (1 - on)) })) c.DrawRoundRect(new SKRect(x - 18, y - 18, x + 18, y + 18), 6, 6, rod);
        }
    Text(c, "CPU", 40, 110, 22, cyan, Fonts.Orbitron, align: SKTextAlign.Left); Text(c, "GPU", 500, 110, 22, cyan, Fonts.Orbitron, align: SKTextAlign.Right);
    Text(c, "glowing rods = load (Cherenkov blue)", 270, 580, 22, soft, Fonts.Label);
}
void Scope(SKCanvas c)
{
    using (var body = Lin(0, 80, 0, 540, new[] { new SKColor(0x5A, 0x5C, 0x60), new SKColor(0x2A, 0x2B, 0x2F) })) c.DrawRoundRect(new SKRect(10, 80, 530, 540), 22, 22, body);
    var scr = new SKRect(40, 110, 400, 420);
    using (var s0 = Rad(220, 265, 260, new[] { new SKColor(0x10, 0x30, 0x18), new SKColor(0x02, 0x08, 0x04) })) c.DrawRoundRect(scr, 30, 30, s0);
    var ph = new SKColor(0x6A, 0xFF, 0x8A);
    using (var grid = Stroke(ph.WithAlpha(40), 1.5f)) { for (int i = 1; i < 10; i++) c.DrawLine(scr.Left + i * 36, scr.Top, scr.Left + i * 36, scr.Bottom, grid); for (int i = 1; i < 8; i++) c.DrawLine(scr.Left, scr.Top + i * 39, scr.Right, scr.Top + i * 39, grid); }
    void Wave(float baseY, float amp, float seed, SKColor col)
    {
        using var path = new SKPath(); for (int i = 0; i <= 120; i++) { float x = scr.Left + 10 + i * 2.85f, y = baseY - amp * (.5f + .5f * MathF.Sin(i * .12f + seed) * MathF.Sin(i * .031f + seed * 2)) - 10 * Hash(i + (int)seed * 99); if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y); }
        using var g = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 9, Color = col.WithAlpha(110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }; c.DrawPath(path, g);
        using var p = Stroke(Mix(col, SKColors.White, .4f), 2.5f); c.DrawPath(path, p);
    }
    Wave(250, 110, 1, ph); Wave(400, 110, 4, new SKColor(0xFF, 0xD4, 0x3D));
    Text(c, "CPU 54 %", scr.Left + 20, 140, 18, ph, Fonts.Exo, align: SKTextAlign.Left); Text(c, "GPU 81 %", scr.Left + 20, 300, 18, new SKColor(0xFF, 0xD4, 0x3D), Fonts.Exo, align: SKTextAlign.Left);
    using (var vg = new SKPaint { Shader = SKShader.CreateRadialGradient(new SKPoint(220, 265), 260, new[] { SKColors.Transparent, new SKColor(0, 0, 0, 160) }, SKShaderTileMode.Clamp) }) c.DrawRoundRect(scr, 30, 30, vg);
    for (int k = 0; k < 4; k++) { float y = 150 + k * 80; using (var kn = Rad(462, y - 8, 34, new[] { new SKColor(0x90, 0x92, 0x98), new SKColor(0x20, 0x21, 0x24) })) c.DrawCircle(465, y, 26, kn); using (var mk = Stroke(SKColors.White, 3)) c.DrawLine(465, y, 465 + 18 * MathF.Cos(k + 1), y + 18 * MathF.Sin(k + 1), mk); }
    Text(c, "NEMESIS  SCOPE-2", 220, 470, 20, new SKColor(0xE0, 0xE2, 0xE6), Fonts.Orbitron);
    Text(c, "green phosphor, load history as a trace", 270, 580, 22, soft, Fonts.Label);
}
void Steampunk(SKCanvas c)
{
    using (var wood = Lin(0, 80, 540, 540, new[] { new SKColor(0x4A, 0x2C, 0x18), new SKColor(0x2A, 0x18, 0x0C) })) c.DrawRoundRect(new SKRect(10, 80, 530, 540), 18, 18, wood);
    using (var pipe = Lin(0, 0, 0, 30, Brass, new[] { 0, .35f, .7f, 1 }))
    { c.Save(); c.Translate(0, 470); c.DrawRect(30, 0, 480, 30, pipe); c.Restore(); c.Save(); c.Translate(255, 0); c.RotateDegrees(90); c.Translate(-255, 0); c.Restore(); }
    using (var vp = Lin(250, 0, 290, 0, Brass, new[] { 0, .35f, .7f, 1 })) { c.DrawRect(255, 330, 30, 150, vp); }
    Gauge(c, 145, 250, 105, cpuL, "CPU  BAR", $"{cpuT}°", new SKColor(0x8A, 0x20, 0x10), brass: true, ticks: 8);
    Gauge(c, 395, 250, 105, gpuL, "GPU  BAR", $"{gpuT}°", new SKColor(0x8A, 0x20, 0x10), brass: true, ticks: 8);
    // valve wheel
    c.Save(); c.Translate(270, 420); c.RotateDegrees(T * 40);
    using (var wh = Stroke(new SKColor(0xB0, 0x30, 0x20), 9)) { c.DrawCircle(0, 0, 40, wh); for (int k = 0; k < 6; k++) { float a = k * MathF.PI / 3; c.DrawLine(0, 0, MathF.Cos(a) * 40, MathF.Sin(a) * 40, wh); } }
    c.Restore();
    using (var rv = Rad(0, 0, 8, Brass)) foreach (var (x, y) in new[] { (30, 100), (510, 100), (30, 520), (510, 520) }) { c.Save(); c.Translate(x, y); c.DrawCircle(0, 0, 8, rv); c.Restore(); }
    using (var steam = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 60), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 14) }) for (int i = 0; i < 5; i++) c.DrawCircle(470 + i * 8, 455 - i * 26, 14 + i * 6, steam);
    Text(c, "brass, wood, valves and steam puffs", 270, 580, 22, soft, Fonts.Label);
}
void City(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 540, new[] { new SKColor(0x1A, 0x0A, 0x38), new SKColor(0x5A, 0x1A, 0x5A), new SKColor(0xFF, 0x6A, 0x5A) }, new[] { 0, .6f, 1 })) c.DrawRect(10, 70, 520, 470, sky);
    Glow(c, 270, 540, 300, new SKColor(0xFF, 0x5C, 0xC8), .35f);
    using (var moon = Fill(new SKColor(0xFF, 0xE8, 0xC8))) c.DrawCircle(430, 140, 32, moon);
    var bld = new[] { (30f, 280f, 70f, cpuL, "CPU"), (110f, 200f, 90f, gpuL, "GPU"), (210f, 330f, 60f, ram, "RAM"), (280f, 160f, 100f, .35f, "SSD"), (390f, 260f, 120f, .62f, "NET") };
    foreach (var (x, top, w, load, lab) in bld)
    {
        using (var bp = Lin(x, 0, x + w, 0, new[] { new SKColor(0x10, 0x0C, 0x20), new SKColor(0x24, 0x1C, 0x3C) })) c.DrawRect(x, top, w, 540 - top, bp);
        int cols = (int)(w / 18), rows = (int)((540 - top - 20) / 22), k = 0;
        for (int r = 0; r < rows; r++) for (int cc = 0; cc < cols; cc++, k++)
        {
            bool lit = Hash(k + (int)x * 7) < load; float wx = x + 6 + cc * 18, wy = top + 14 + r * 22;
            using var wp = Fill(lit ? (Hash(k + 3) > .7f ? new SKColor(0x4D, 0xE8, 0xFF) : new SKColor(0xFF, 0xD4, 0x7A)) : new SKColor(0x30, 0x28, 0x48)); c.DrawRect(wx, wy, 9, 12, wp);
        }
        Text(c, lab, x + w / 2, top - 10, 18, new SKColor(0xFF, 0x5C, 0xC8), Fonts.Orbitron, 1, true);
    }
    Text(c, "lit windows = load of each part", 270, 572, 22, soft, Fonts.Label);
}
void Rocket(SKCanvas c)
{
    foreach (var (cx, load, temp, lab) in new[] { (160f, cpuL, cpuT, "CPU"), (380f, gpuL, gpuT, "GPU") })
    {
        // flame first
        float fl = 60 + 140 * load;
        for (int k = 3; k >= 0; k--) { using var fp = new SKPaint { IsAntialias = true, Color = new[] { new SKColor(0xFF, 0x30, 0x20, 120), new SKColor(0xFF, 0x7A, 0x2E, 170), new SKColor(0xFF, 0xD4, 0x3D, 220), new SKColor(255, 255, 230, 255) }[3 - k], MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 6) }; using var path = new SKPath(); float w = 32 - k * 6; path.MoveTo(cx - w, 430); path.QuadTo(cx, 430 + fl * (1 - k * .18f) * 1.2f, cx + w, 430); path.Close(); c.DrawPath(path, fp); }
        // body
        using (var body = Lin(cx - 55, 0, cx + 55, 0, new[] { new SKColor(0x9A, 0x9E, 0xA8), new SKColor(0xF4, 0xF6, 0xFA), new SKColor(0xB0, 0xB4, 0xBE), new SKColor(0x60, 0x64, 0x6E) }, new[] { 0, .3f, .7f, 1 }))
        { using var path = new SKPath(); path.MoveTo(cx, 80); path.CubicTo(cx + 55, 140, cx + 55, 180, cx + 55, 210); path.LineTo(cx + 55, 420); path.LineTo(cx - 55, 420); path.LineTo(cx - 55, 210); path.CubicTo(cx - 55, 180, cx - 55, 140, cx, 80); path.Close(); c.DrawPath(path, body); }
        using (var fin = Fill(new SKColor(0xD0, 0x30, 0x40))) { using var p1 = new SKPath(); p1.MoveTo(cx - 55, 340); p1.LineTo(cx - 90, 440); p1.LineTo(cx - 55, 420); p1.Close(); c.DrawPath(p1, fin); using var p2 = new SKPath(); p2.MoveTo(cx + 55, 340); p2.LineTo(cx + 90, 440); p2.LineTo(cx + 55, 420); p2.Close(); c.DrawPath(p2, fin); }
        // fuel window
        var win = new SKRect(cx - 24, 200, cx + 24, 400);
        using (var wbg = Fill(new SKColor(0x10, 0x12, 0x18))) c.DrawRoundRect(win, 12, 12, wbg);
        var col = TempCol(temp); float fy = win.Bottom - win.Height * (1 - load * .7f);
        using (var fuel = Lin(0, fy, 0, win.Bottom, new[] { Mix(col, SKColors.White, .3f), col })) { c.Save(); c.ClipRoundRect(new SKRoundRect(win, 12, 12), antialias: true); c.DrawRect(win.Left, fy, win.Width, win.Bottom - fy, fuel); c.Restore(); }
        using (var porth = Stroke(new SKColor(0x40, 0x44, 0x50), 4)) c.DrawRoundRect(win, 12, 12, porth);
        using (var port = Rad(cx - 5, 150, 20, new[] { new SKColor(0x8A, 0xD8, 0xFF), new SKColor(0x10, 0x30, 0x60) })) c.DrawCircle(cx, 155, 16, port);
        Text(c, lab, cx, 556, 22, soft, Fonts.Orbitron);
    }
    Text(c, "flame = load, fuel = temp colour", 270, 590, 20, soft, Fonts.Label);
}
void Blades(SKCanvas c)
{
    var items = new[] { ("CPU", cpuL, cpuT), ("GPU", gpuL, gpuT), ("RAM", ram, 40f), ("SSD", .3f, 41f) };
    for (int i = 0; i < items.Length; i++)
    {
        var (lab, load, temp) = items[i]; float y = 140 + i * 105; var col = TempCol(temp);
        using (var hilt = Lin(0, y - 18, 0, y + 18, new[] { new SKColor(0x50, 0x54, 0x5E), new SKColor(0xD8, 0xDC, 0xE4), new SKColor(0x30, 0x32, 0x38) })) c.DrawRoundRect(new SKRect(30, y - 18, 140, y + 18), 6, 6, hilt);
        using (var grip = Stroke(new SKColor(0x18, 0x18, 0x1C), 4)) for (int k = 0; k < 6; k++) c.DrawLine(50 + k * 14, y - 16, 50 + k * 14, y + 16, grip);
        float len = 360 * load, x1 = 145 + len;
        using (var g = new SKPaint { IsAntialias = true, Color = col.WithAlpha(170), StrokeWidth = 34, StrokeCap = SKStrokeCap.Round, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 14) }) c.DrawLine(150, y, x1, y, g);
        using (var core = new SKPaint { IsAntialias = true, Color = Mix(col, SKColors.White, .85f), StrokeWidth = 12, StrokeCap = SKStrokeCap.Round }) c.DrawLine(150, y, x1, y, core);
        Text(c, lab, 85, y - 26, 18, soft, Fonts.Orbitron);
        Text(c, $"{Math.Round(load * 100)} %", Math.Min(x1 + 50, 500), y + 8, 22, white, Fonts.Exo);
    }
    Text(c, "blade length = load, colour = temp", 270, 572, 22, soft, Fonts.Label);
}
void Pints(SKCanvas c)
{
    using (var bar = Lin(0, 480, 0, 540, new[] { new SKColor(0x5A, 0x34, 0x18), new SKColor(0x2A, 0x16, 0x08) })) c.DrawRect(10, 490, 520, 50, bar);
    Glow(c, 270, 300, 320, gold, .12f);
    foreach (var (cx, load, temp, lab) in new[] { (150f, cpuL, cpuT, "CPU"), (390f, gpuL, gpuT, "GPU") })
    {
        using var glass = new SKPath(); glass.MoveTo(cx - 85, 110); glass.LineTo(cx + 85, 110); glass.LineTo(cx + 65, 490); glass.LineTo(cx - 65, 490); glass.Close();
        c.Save(); c.ClipPath(glass, antialias: true);
        float top = 490 - 360 * load; float foam = 14 + 40 * Clamp01((temp - 40) / 40);
        var beer = new SKColor(0xF0, 0xA0, 0x20);
        using (var bp = Lin(0, top, 0, 490, new[] { Mix(beer, SKColors.White, .2f), beer, Mix(beer, SKColors.Black, .35f) })) c.DrawRect(cx - 90, top, 180, 490 - top, bp);
        using (var bub = Fill(new SKColor(255, 255, 230, 160))) for (int i = 0; i < 30; i++) c.DrawCircle(cx - 60 + Hash(i + (int)cx) * 120, top + 20 + Hash(i + 50) * (480 - top), 1.5f + 2 * Hash(i + 9), bub);
        using (var fp = Lin(0, top - foam, 0, top + 6, new[] { new SKColor(0xFF, 0xFC, 0xF0), new SKColor(0xF0, 0xE4, 0xC8) })) { c.DrawRect(cx - 90, top - foam, 180, foam + 6, fp); for (int i = 0; i < 7; i++) c.DrawCircle(cx - 75 + i * 25, top - foam, 14, fp); }
        c.Restore();
        using (var gl = Stroke(new SKColor(255, 255, 255, 120), 3)) c.DrawPath(glass, gl);
        using (var hl = Fill(new SKColor(255, 255, 255, 50))) c.DrawRect(cx - 70, 130, 10, 330, hl);
        Text(c, lab, cx, 530, 22, white, Fonts.Orbitron);
    }
    Text(c, "fill = load, foam = temperature", 270, 572, 22, soft, Fonts.Label);
}


// ---------------------------------------------------------------- round 2
void Stars(SKCanvas c, int seed, float x0 = 10, float y0 = 70, float w = 520, float h = 480)
{
    using var sp = new SKPaint { IsAntialias = true };
    for (int i = 0; i < 120; i++) { sp.Color = SKColors.White.WithAlpha((byte)(40 + 160 * Hash(seed + i * 3))); c.DrawCircle(x0 + Hash(seed + i) * w, y0 + Hash(seed + i + 500) * h, .6f + 1.4f * Hash(seed + i + 900), sp); }
}
void BlackHole(SKCanvas c)
{
    using (var bg = Fill(new SKColor(3, 3, 8))) c.DrawRect(10, 70, 520, 480, bg);
    Stars(c, 5);
    float cx = 270, cy = 300; var hot = TempCol(cpuT); float b = .5f + .5f * cpuL;
    // lensed back of the disk (arc over the top)
    for (int k = 0; k < 18; k++)
    {
        float rr = 92 + k * 4.5f; var col = Mix(new SKColor(255, 250, 220), hot, k / 18f).WithAlpha((byte)(200 * b * (1 - k / 22f)));
        using var p = Stroke(col, 4); p.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2); c.DrawArc(new SKRect(cx - rr, cy - rr * .95f, cx + rr, cy + rr * .95f), 180, 180, false, p);
    }
    Glow(c, cx, cy, 230, hot, .25f * b);
    using (var hole = Fill(SKColors.Black)) c.DrawCircle(cx, cy, 82, hole);
    using (var ring = Stroke(new SKColor(255, 240, 200, (byte)(230 * b)), 3)) { ring.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4); c.DrawCircle(cx, cy, 84, ring); }
    // front disk
    for (int k = 0; k < 26; k++)
    {
        float rx = 100 + k * 7.5f, ry = rx * .2f; var col = Mix(new SKColor(255, 250, 225), hot, k / 26f).WithAlpha((byte)(210 * b * (1 - k / 30f)));
        using var p = Stroke(col, 5); p.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 2.5f);
        c.DrawArc(new SKRect(cx - rx, cy - ry, cx + rx, cy + ry), -8, 196, false, p);
    }
    // GPU: a small star on an orbit
    using (var orb = Stroke(new SKColor(255, 255, 255, 40), 1.5f)) c.DrawOval(cx, cy, 235, 75, orb);
    var gc = TempCol(gpuT); Glow(c, cx + 190, cy + 44, 40, gc, .8f); using (var st = Fill(Mix(gc, SKColors.White, .6f))) c.DrawCircle(cx + 190, cy + 44, 8, st);
    Text(c, "CPU 67°  ·  54 %", cx, 120, 26, white, Fonts.Exo, 1, true);
    Text(c, "GPU 58°", cx + 190, cy + 80, 18, gc, Fonts.Exo);
    Text(c, "disk brightness = load, colour = temp", 270, 572, 22, soft, Fonts.Label);
}
void RingReactor(SKCanvas c)
{
    float cx = 270, cy = 300; var core = new SKColor(0x6A, 0xE4, 0xFF);
    Glow(c, cx, cy, 260, core, .3f);
    using (var housing = Rad(cx, cy, 210, new[] { new SKColor(0x40, 0x44, 0x4E), new SKColor(0x18, 0x1A, 0x20) })) c.DrawCircle(cx, cy, 205, housing);
    // outer coil blocks = GPU load
    for (int k = 0; k < 12; k++)
    {
        bool on = k / 12f < gpuL; c.Save(); c.Translate(cx, cy); c.RotateDegrees(k * 30 - 90);
        var blk = new SKRect(-20, -192, 20, -142);
        using (var bp = Lin(0, -192, 0, -142, on ? new[] { Mix(core, SKColors.White, .6f), core } : new[] { new SKColor(0x50, 0x55, 0x60), new SKColor(0x30, 0x33, 0x3A) })) c.DrawRoundRect(blk, 6, 6, bp);
        if (on) { using var g = Fill(core.WithAlpha(120)); g.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10); c.DrawRoundRect(blk, 6, 6, g); }
        c.Restore();
    }
    using (var r1 = Stroke(new SKColor(0x9A, 0xA0, 0xAC), 10)) c.DrawCircle(cx, cy, 132, r1);
    // inner ring segments = CPU load
    for (int k = 0; k < 24; k++)
    {
        bool on = k / 24f < cpuL; using var p = Stroke(on ? TempCol(cpuT) : new SKColor(0x40, 0x44, 0x4C), 14);
        if (on) p.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 5);
        c.DrawArc(new SKRect(cx - 108, cy - 108, cx + 108, cy + 108), -90 + k * 15 + 2, 11, false, p);
    }
    using (var corep = Rad(cx, cy, 70, new[] { SKColors.White, core, new SKColor(0x10, 0x50, 0x90) }, new[] { 0, .5f, 1 })) c.DrawCircle(cx, cy, 70, corep);
    Glow(c, cx, cy, 120, core, .6f);
    Text(c, "67°", cx, cy + 14, 44, new SKColor(0x05, 0x20, 0x40), Fonts.Exo);
    Text(c, "inner ring CPU 54 %  ·  coils GPU 81 %", 270, 560, 21, soft, Fonts.Label);
}
void Synthwave(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 360, new[] { new SKColor(0x12, 0x04, 0x2A), new SKColor(0x6A, 0x10, 0x6A), new SKColor(0xFF, 0x4A, 0x8A) })) c.DrawRect(10, 70, 520, 290, sky);
    Stars(c, 9, 10, 70, 520, 180);
    float sunY = 330 - 160 * Clamp01(cpuT / 100f) + 60, cx = 270;
    c.Save(); c.ClipRect(new SKRect(10, 70, 530, 360));
    using (var sun = Lin(0, sunY - 110, 0, sunY + 110, new[] { new SKColor(0xFF, 0xE0, 0x5A), new SKColor(0xFF, 0x7A, 0x3A), new SKColor(0xFF, 0x2A, 0x8A) })) c.DrawCircle(cx, sunY, 110, sun);
    using (var cut = Fill(new SKColor(0x6A, 0x10, 0x6A))) for (int k = 0; k < 7; k++) { float y = sunY + 10 + k * 16; c.DrawRect(cx - 120, y, 240, 3 + k * 1.4f, cut); }
    c.Restore();
    Glow(c, cx, sunY, 220, new SKColor(0xFF, 0x4A, 0x8A), .3f);
    using (var mtn = Fill(new SKColor(0x1A, 0x06, 0x30))) { using var m = new SKPath(); m.MoveTo(10, 360); m.LineTo(80, 300); m.LineTo(140, 335); m.LineTo(200, 280); m.LineTo(260, 340); m.LineTo(340, 290); m.LineTo(420, 330); m.LineTo(480, 295); m.LineTo(530, 330); m.LineTo(530, 360); m.Close(); c.DrawPath(m, mtn); }
    using (var floor = Lin(0, 360, 0, 550, new[] { new SKColor(0x20, 0x04, 0x30), new SKColor(0x05, 0x01, 0x0A) })) c.DrawRect(10, 360, 520, 190, floor);
    using (var grid = Stroke(new SKColor(0xFF, 0x3A, 0xD0, 200), 2)) { grid.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3);
        for (int k = -10; k <= 10; k++) c.DrawLine(cx + k * 14, 360, cx + k * 90, 550, grid);
        for (int k = 0; k < 9; k++) { float z = (k + gpuL * 3 % 1) / 9f, y = 360 + 190 * z * z; c.DrawLine(10, y, 530, y, grid); } }
    Text(c, "67°", 270, 470, 78, new SKColor(0xE8, 0xF0, 0xFF), Fonts.Orbitron, 1, true);
    Text(c, "GPU 58°   81 %", 270, 520, 24, new SKColor(0x4D, 0xE8, 0xFF), Fonts.Orbitron, 1, true);
    Text(c, "sun height = CPU temp, grid speed = load", 270, 580, 20, soft, Fonts.Label);
}
void Ferro(SKCanvas c)
{
    foreach (var (cx, load, lab, temp) in new[] { (150f, cpuL, "CPU", cpuT), (390f, gpuL, "GPU", gpuT) })
    {
        float cy = 380; var col = TempCol(temp);
        using (var plate = Lin(cx - 110, 0, cx + 110, 0, Metal, new[] { 0, .3f, .7f, 1 })) c.DrawOval(cx, cy + 50, 110, 24, plate);
        Glow(c, cx, cy + 50, 120, col, .35f);
        float h = 30 + 120 * load;
        using (var dome = Lin(cx, cy - 10, cx, cy + 45, new[] { new SKColor(0x3A, 0x3E, 0x48), new SKColor(0x05, 0x05, 0x08) })) c.DrawOval(cx, cy + 32, 96, 26, dome);
        var cones = Enumerable.Range(0, 15).Select(k => (X: cx + (Hash(k * 7 + (int)cx) - .5f) * 150, Env: 0f, K: k)).Select(q => (q.X, Env: MathF.Cos((q.X - cx) / 150 * MathF.PI * .9f), q.K)).OrderBy(q => -MathF.Abs(q.X - cx)).ToList();
        foreach (var (x, env, k) in cones)
        {
            float hh = h * env * (.7f + .3f * Hash(k + 40)), w = 9 + 7 * env, by = cy + 30 - 8 * env;
            using var cone = new SKPath(); cone.MoveTo(x - w, by); cone.QuadTo(x - w * .2f, by - hh * .5f, x, by - hh); cone.QuadTo(x + w * .2f, by - hh * .5f, x + w, by); cone.Close();
            using (var cp = Lin(x - w, 0, x + w, 0, new[] { new SKColor(0x06, 0x06, 0x08), new SKColor(0x5A, 0x60, 0x6E), new SKColor(0x0A, 0x0A, 0x0E) }, new[] { 0, .4f, 1 })) c.DrawPath(cone, cp);
            using (var rim = Stroke(Mix(col, SKColors.White, .2f).WithAlpha(110), 1.2f)) c.DrawPath(cone, rim);
        }
        Text(c, lab, cx, cy + 110, 24, soft, Fonts.Orbitron);
        Text(c, $"{temp}°  {Math.Round(load * 100)} %", cx, 150, 28, white, Fonts.Exo);
    }
    Text(c, "spikes rise with load, rim glows in temp colour", 270, 580, 20, soft, Fonts.Label);
}
void Gear(SKCanvas c, float cx, float cy, float r, int teeth, float rot, SKColor[] mat)
{
    using var g = new SKPath();
    for (int k = 0; k < teeth * 2; k++)
    {
        float a0 = (k * MathF.PI / teeth) + rot, a1 = ((k + 1) * MathF.PI / teeth) + rot, rr = k % 2 == 0 ? r : r * .86f;
        var p0 = new SKPoint(cx + MathF.Cos(a0) * rr, cy + MathF.Sin(a0) * rr); var p1 = new SKPoint(cx + MathF.Cos(a1) * rr, cy + MathF.Sin(a1) * rr);
        if (k == 0) g.MoveTo(p0); else g.LineTo(p0); g.LineTo(p1);
    }
    g.Close(); g.AddCircle(cx, cy, r * .3f, SKPathDirection.CounterClockwise);
    using (var p = Lin(cx - r, cy - r, cx + r, cy + r, mat, new[] { 0, .35f, .7f, 1 })) c.DrawPath(g, p);
    using (var o = Stroke(new SKColor(0, 0, 0, 90), 2)) c.DrawPath(g, o);
    using (var sp = Stroke(new SKColor(0x50, 0x34, 0x10), 5)) for (int k = 0; k < 5; k++) { float a = rot + k * MathF.PI * 2 / 5; c.DrawLine(cx + MathF.Cos(a) * r * .32f, cy + MathF.Sin(a) * r * .32f, cx + MathF.Cos(a) * r * .74f, cy + MathF.Sin(a) * r * .74f, sp); }
}
void Clockwork(SKCanvas c)
{
    using (var bg = Lin(0, 70, 0, 550, new[] { new SKColor(0x2A, 0x1C, 0x10), new SKColor(0x12, 0x0C, 0x06) })) c.DrawRect(10, 70, 520, 480, bg);
    var copper = new[] { new SKColor(0x70, 0x30, 0x18), new SKColor(0xE8, 0x9A, 0x60), new SKColor(0xA0, 0x50, 0x28), new SKColor(0x50, 0x22, 0x10) };
    Gear(c, 170, 260, 120, 18, .2f, Brass); Gear(c, 345, 220, 80, 12, .5f, copper); Gear(c, 400, 400, 95, 14, .1f, Brass); Gear(c, 120, 450, 60, 10, .9f, copper);
    // dial in the big gear
    using (var face = Rad(170, 260, 60, new[] { new SKColor(0xF4, 0xE8, 0xC8), new SKColor(0xC0, 0xA8, 0x78) })) c.DrawCircle(170, 260, 52, face);
    Text(c, "67°", 170, 270, 30, new SKColor(0x3A, 0x26, 0x10), Fonts.Exo); Text(c, "CPU", 170, 292, 14, new SKColor(0x6A, 0x46, 0x20), Fonts.Orbitron);
    using (var face2 = Rad(400, 400, 45, new[] { new SKColor(0xF4, 0xE8, 0xC8), new SKColor(0xC0, 0xA8, 0x78) })) c.DrawCircle(400, 400, 40, face2);
    Text(c, "58°", 400, 408, 24, new SKColor(0x3A, 0x26, 0x10), Fonts.Exo); Text(c, "GPU", 400, 428, 12, new SKColor(0x6A, 0x46, 0x20), Fonts.Orbitron);
    Text(c, "gears turn faster with load", 270, 580, 22, soft, Fonts.Label);
}
void Vinyl(SKCanvas c)
{
    using (var plinth = Lin(0, 90, 0, 530, new[] { new SKColor(0x3A, 0x26, 0x16), new SKColor(0x1E, 0x12, 0x0A) })) c.DrawRoundRect(new SKRect(20, 90, 520, 530), 20, 20, plinth);
    using (var platter = Lin(60, 0, 420, 0, Metal, new[] { 0, .3f, .7f, 1 })) c.DrawCircle(240, 310, 190, platter);
    using (var rec = Rad(240, 310, 180, new[] { new SKColor(0x20, 0x20, 0x24), new SKColor(0x08, 0x08, 0x0A) })) c.DrawCircle(240, 310, 180, rec);
    using (var grooves = Stroke(new SKColor(255, 255, 255, 14), 1)) for (int k = 0; k < 30; k++) c.DrawCircle(240, 310, 70 + k * 3.6f, grooves);
    using (var shine = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateSweepGradient(new SKPoint(240, 310), new[] { new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 0), new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 0) }) }) c.DrawCircle(240, 310, 178, shine);
    var lc = TempCol(cpuT); using (var label = Fill(lc)) c.DrawCircle(240, 310, 62, label);
    Text(c, "67°", 240, 318, 34, new SKColor(0x20, 0x14, 0x08), Fonts.Exo); Text(c, "CPU  54 %", 240, 344, 13, new SKColor(0x20, 0x14, 0x08), Fonts.Orbitron);
    using (var spindle = Fill(new SKColor(0xD8, 0xDC, 0xE4))) c.DrawCircle(240, 310, 6, spindle);
    // tonearm: angle = GPU load
    float ang = -20 + 35 * gpuL; c.Save(); c.Translate(470, 140); c.RotateDegrees(ang);
    using (var arm = Lin(-6, 0, 6, 0, Metal)) { c.DrawRoundRect(new SKRect(-6, 0, 6, 260), 6, 6, arm); c.DrawRoundRect(new SKRect(-16, 250, 16, 290), 5, 5, arm); }
    c.Restore();
    using (var base0 = Lin(445, 115, 495, 165, Metal)) c.DrawCircle(470, 140, 26, base0);
    Text(c, "GPU 58°  81 %", 440, 500, 20, TempCol(gpuT), Fonts.Exo);
    Text(c, "record spins with CPU load, arm moves with GPU", 270, 575, 19, soft, Fonts.Label);
}
void Vfd(SKCanvas c)
{
    using (var glass = Lin(0, 90, 0, 530, new[] { new SKColor(0x06, 0x10, 0x12), new SKColor(0x02, 0x06, 0x07) })) c.DrawRoundRect(new SKRect(20, 90, 520, 530), 16, 16, glass);
    var vfd = new SKColor(0x40, 0xFF, 0xE0);
    void Seg(string s, float x, float y, float size, SKColor col, SKTextAlign al = SKTextAlign.Left)
    {
        using var ghost = new SKPaint { IsAntialias = true, Typeface = Fonts.Orbitron, TextSize = size, Color = col.WithAlpha(22), TextAlign = al };
        c.DrawText(new string('8', s.Length), x, y, ghost);
        using var g = new SKPaint { IsAntialias = true, Typeface = Fonts.Orbitron, TextSize = size, Color = col.WithAlpha(150), TextAlign = al, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, size * .12f) };
        using var p = new SKPaint { IsAntialias = true, Typeface = Fonts.Orbitron, TextSize = size, Color = Mix(col, SKColors.White, .35f), TextAlign = al };
        c.DrawText(s, x, y, g); c.DrawText(s, x, y, p);
    }
    Seg("CPU", 50, 140, 24, vfd); Seg("67.0", 420, 185, 66, vfd, SKTextAlign.Right); Seg("°C", 430, 185, 28, vfd);
    Seg("GPU", 50, 280, 24, vfd); Seg("58.0", 420, 325, 66, vfd, SKTextAlign.Right); Seg("°C", 430, 325, 28, vfd);
    for (int row = 0; row < 2; row++)
    {
        float y = 200 + row * 140, load = row == 0 ? cpuL : gpuL;
        for (int k = 0; k < 24; k++) { bool on = k / 24f < load; using var p = Fill(on ? vfd : vfd.WithAlpha(25)); if (on) p.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 3); c.DrawRect(50 + k * 18, y, 12, 22, p); }
    }
    Seg("RAM 46%", 50, 470, 28, new SKColor(0xFF, 0xB0, 0x40)); Seg("21:47", 490, 470, 28, new SKColor(0xFF, 0xB0, 0x40), SKTextAlign.Right);
    using (var mesh = Stroke(new SKColor(0, 0, 0, 120), 1)) { for (float x = 20; x < 520; x += 5) c.DrawLine(x, 90, x, 530, mesh); for (float y = 90; y < 530; y += 5) c.DrawLine(20, y, 520, y, mesh); }
    Text(c, "vacuum fluorescent display, like old hi-fi", 270, 575, 20, soft, Fonts.Label);
}
void Tunnel(SKCanvas c)
{
    using (var bg = Fill(new SKColor(4, 4, 8))) c.DrawRect(10, 70, 520, 480, bg);
    float cx = 270, cy = 300; int n = 14;
    for (int k = n - 1; k >= 0; k--)
    {
        float z = MathF.Pow(.82f, k), w = 250 * z, h = 220 * z; bool lit = k / (float)n < cpuL;
        var col = Mix(TempCol(cpuT), new SKColor(0xFF, 0x4D, 0xC8), k / (float)n);
        using var p = Stroke(lit ? col : new SKColor(60, 60, 70), 4 * z + 1); if (lit) p.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 6 * z + 1);
        c.DrawRoundRect(new SKRect(cx - w, cy - h, cx + w, cy + h), 20 * z, 20 * z, p);
        if (lit) { using var dots = Fill(Mix(col, SKColors.White, .5f)); for (int d = 0; d < 12; d++) c.DrawCircle(cx - w + d * w * 2 / 11, cy - h, 2.5f * z + .5f, dots); }
    }
    Text(c, "67°", cx, cy + 22, 64, white, Fonts.Exo, 1, true);
    Text(c, "CPU  54 %", cx, cy + 58, 20, soft, Fonts.Orbitron);
    Text(c, "infinity mirror: depth = load", 270, 575, 22, soft, Fonts.Label);
}
void Radar(SKCanvas c)
{
    float cx = 270, cy = 310, R = 220; var g = new SKColor(0x40, 0xFF, 0x70);
    using (var face = Rad(cx, cy, R, new[] { new SKColor(0x04, 0x22, 0x0C), new SKColor(0x01, 0x08, 0x03) })) c.DrawCircle(cx, cy, R, face);
    using (var rings = Stroke(g.WithAlpha(60), 1.5f)) { for (int k = 1; k <= 4; k++) c.DrawCircle(cx, cy, R * k / 4, rings); c.DrawLine(cx - R, cy, cx + R, cy, rings); c.DrawLine(cx, cy - R, cx, cy + R, rings); }
    float sa = 300; using (var sw = new SKPaint { IsAntialias = true, Shader = SKShader.CreateSweepGradient(new SKPoint(cx, cy), new[] { g.WithAlpha(0), g.WithAlpha(0), g.WithAlpha(120) }, new[] { 0, .75f, 1 }, SKShaderTileMode.Clamp, sa - 360, sa) }) c.DrawCircle(cx, cy, R, sw);
    using (var line = Stroke(g, 2.5f)) c.DrawLine(cx, cy, cx + MathF.Cos(sa * MathF.PI / 180) * R, cy + MathF.Sin(sa * MathF.PI / 180) * R, line);
    var blips = new[] { ("game.exe", .7f, 30f), ("chrome", .45f, 140f), ("obs64", .55f, 210f), ("discord", .3f, 260f), ("steam", .82f, 95f) };
    foreach (var (name, d, a) in blips)
    {
        float x = cx + MathF.Cos(a * MathF.PI / 180) * R * d, y = cy + MathF.Sin(a * MathF.PI / 180) * R * d;
        Glow(c, x, y, 22, g, .7f); using (var bp = Fill(Mix(g, SKColors.White, .5f))) c.DrawCircle(x, y, 4, bp);
        Text(c, name, x + 10, y - 8, 14, g, Fonts.Exo, align: SKTextAlign.Left);
    }
    using (var bez = Stroke(new SKColor(0x50, 0x55, 0x60), 10)) c.DrawCircle(cx, cy, R + 5, bez);
    Text(c, "CPU 67°", 70, 110, 22, g, Fonts.Exo, align: SKTextAlign.Left); Text(c, "GPU 58°", 470, 110, 22, g, Fonts.Exo, align: SKTextAlign.Right);
    Text(c, "blips = busiest programs, closer = more load", 270, 575, 19, soft, Fonts.Label);
}
void Volcano(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 550, new[] { new SKColor(0x10, 0x06, 0x0A), new SKColor(0x40, 0x10, 0x10) })) c.DrawRect(10, 70, 520, 480, sky);
    var lava = TempCol(cpuT + 20);
    Glow(c, 270, 250, 260, lava, .35f); Glow(c, 270, 262, 90, new SKColor(0xFF, 0xE0, 0x80), .6f);
    using (var mtn = Lin(0, 230, 0, 550, new[] { new SKColor(0x2A, 0x18, 0x14), new SKColor(0x0C, 0x06, 0x06) })) { using var m = new SKPath(); m.MoveTo(10, 550); m.CubicTo(120, 520, 180, 330, 220, 255); m.QuadTo(270, 275, 320, 255); m.CubicTo(360, 330, 420, 520, 530, 550); m.Close(); c.DrawPath(m, mtn); }
    // lava flows
    using (var lf = Stroke(lava, 7)) { lf.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 5); lf.StrokeCap = SKStrokeCap.Round;
        foreach (var (x0, x1, len) in new[] { (240f, 170f, 220f), (290f, 360f, 180f), (265f, 280f, 120f) }) { using var path = new SKPath(); path.MoveTo(x0, 255); path.CubicTo(x0 - 10, 300, x1 + 20, 330, x1, 255 + len); c.DrawPath(path, lf); } }
    // eruption = load
    using (var ep = Fill(SKColors.White)) for (int i = 0; i < (int)(140 * cpuL); i++)
    {
        float k = Hash(i), x = 270 + (Hash(i + 7) - .5f) * 260 * k, y = 250 - 200 * MathF.Sin(k * MathF.PI) * (.5f + .5f * Hash(i + 3));
        var ec = Mix(new SKColor(0xFF, 0xF0, 0xA0), lava, Hash(i + 11)); Glow(c, x, y, 12, ec, .6f); ep.Color = ec; c.DrawCircle(x, y, 2 + 3 * Hash(i + 5), ep);
    }
    using (var smoke = new SKPaint { IsAntialias = true, Color = new SKColor(60, 50, 50, 110), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 20) }) for (int i = 0; i < 6; i++) c.DrawCircle(270 + (i - 3) * 25, 150 - i * 12, 40 + i * 8, smoke);
    Text(c, "CPU 67°  ·  54 %", 270, 120, 26, white, Fonts.Exo, 1, true);
    Text(c, "eruption = load, lava colour = temp", 270, 575, 22, soft, Fonts.Label);
}

// ---------------------------------------------------------------- round 3
void Candles(SKCanvas c)
{
    using (var bg = Lin(0, 70, 0, 550, new[] { new SKColor(0x14, 0x0C, 0x08), new SKColor(0x06, 0x04, 0x03) })) c.DrawRect(10, 70, 520, 480, bg);
    var items = new[] { ("CPU", cpuL, cpuT), ("GPU", gpuL, gpuT), ("RAM", ram, 40f) };
    for (int i = 0; i < 3; i++)
    {
        var (lab, load, temp) = items[i]; float cx = 120 + i * 150, h = 300 - 200 * Clamp01((temp - 20) / 70), top = 500 - h; // wax melts with temp
        Glow(c, cx, top - 50, 170, new SKColor(0xFF, 0xA0, 0x40), .25f + .3f * load);
        using (var wax = Lin(cx - 40, 0, cx + 40, 0, new[] { new SKColor(0xD8, 0xC8, 0xB0), new SKColor(0xFF, 0xF6, 0xE8), new SKColor(0xC0, 0xB0, 0x98) })) c.DrawRoundRect(new SKRect(cx - 40, top, cx + 40, 500), 8, 8, wax);
        using (var drip = Fill(new SKColor(0xF4, 0xEC, 0xDC))) { c.DrawRoundRect(new SKRect(cx + 18, top, cx + 30, top + 40 + 30 * Hash(i)), 6, 6, drip); c.DrawOval(cx, top, 40, 8, drip); }
        using (var wick = Stroke(new SKColor(0x20, 0x18, 0x10), 3)) c.DrawLine(cx, top - 2, cx, top - 16, wick);
        float fh = 40 + 70 * load;
        using var flame = new SKPath(); flame.MoveTo(cx, top - 14 - fh); flame.CubicTo(cx + 22, top - 14 - fh * .5f, cx + 16, top - 10, cx, top - 10); flame.CubicTo(cx - 16, top - 10, cx - 22, top - 14 - fh * .5f, cx, top - 14 - fh);
        using (var fg = new SKPaint { IsAntialias = true, Color = new SKColor(0xFF, 0x90, 0x30, 150), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10) }) c.DrawPath(flame, fg);
        using (var fp = Lin(0, top - 14 - fh, 0, top - 10, new[] { new SKColor(0xFF, 0xF0, 0xB0), new SKColor(0xFF, 0xB0, 0x40), new SKColor(0x60, 0x80, 0xFF) }, new[] { 0, .7f, 1 })) c.DrawPath(flame, fp);
        Text(c, lab, cx, 530, 20, soft, Fonts.Orbitron); Text(c, $"{temp}°", cx, top + 40, 22, new SKColor(0x60, 0x48, 0x30), Fonts.Exo);
    }
    Text(c, "flame = load, candle melts with temperature", 270, 575, 20, soft, Fonts.Label);
}
void Rpg(SKCanvas c)
{
    using (var bg = Fill(new SKColor(0x10, 0x10, 0x28))) c.DrawRect(10, 70, 520, 480, bg);
    var px = new SKPaint { IsAntialias = false };
    void PixBox(SKRect r) { px.Color = new SKColor(0xF0, 0xF0, 0xF8); c.DrawRect(r, px); px.Color = new SKColor(0x20, 0x30, 0x90); c.DrawRect(new SKRect(r.Left + 6, r.Top + 6, r.Right - 6, r.Bottom - 6), px); }
    PixBox(new SKRect(30, 90, 510, 530));
    // hero sprite (simple pixel knight)
    string[] spr = { "..XXXX..", ".XXXXXX.", ".XOXXOX.", ".XXXXXX.", "..XXXX..", ".YYYYYY.", "YYYYYYYY", "Y.YYYY.Y", "..Y..Y..", ".YY..YY." };
    for (int y = 0; y < spr.Length; y++) for (int x = 0; x < 8; x++) { char ch = spr[y][x]; if (ch == '.') continue; px.Color = ch == 'X' ? new SKColor(0xFF, 0xD0, 0xA0) : ch == 'O' ? SKColors.Black : new SKColor(0x40, 0x90, 0xFF); c.DrawRect(60 + x * 10, 120 + y * 10, 10, 10, px); }
    Text(c, "SENTINEL  LV 99", 300, 150, 26, SKColors.White, Fonts.Orbitron);
    void Stat(string lab, float y, float v, SKColor col, string val)
    {
        Text(c, lab, 60, y + 22, 24, SKColors.White, Fonts.Orbitron, align: SKTextAlign.Left);
        px.Color = SKColors.Black; c.DrawRect(150, y, 280, 28, px); int n = (int)(20 * v);
        for (int k = 0; k < 20; k++) { px.Color = k < n ? col : new SKColor(0x30, 0x30, 0x40); c.DrawRect(154 + k * 13.6f, y + 4, 11, 20, px); }
        Text(c, val, 485, y + 22, 22, SKColors.White, Fonts.Exo, align: SKTextAlign.Right);
    }
    Stat("HP", 250, 1 - cpuT / 100, new SKColor(0x40, 0xE0, 0x60), "33");
    Stat("MP", 310, 1 - cpuL, new SKColor(0x40, 0x90, 0xFF), "46");
    Stat("XP", 370, gpuL, new SKColor(0xFF, 0xD0, 0x30), "81");
    Text(c, "CPU 67°   GPU 58°", 270, 470, 24, SKColors.White, Fonts.Exo);
    Text(c, "HP = cooling left, MP = CPU free, XP = GPU load", 270, 578, 18, soft, Fonts.Label);
}
void Ecg(SKCanvas c)
{
    using (var bg = Fill(new SKColor(0x02, 0x08, 0x06))) c.DrawRoundRect(new SKRect(20, 90, 520, 530), 16, 16, bg);
    var g = new SKColor(0x40, 0xFF, 0x80);
    using (var grid = Stroke(g.WithAlpha(25), 1)) { for (float x = 20; x < 520; x += 25) c.DrawLine(x, 90, x, 530, grid); for (float y = 90; y < 530; y += 25) c.DrawLine(20, y, 520, y, grid); }
    void Beat(float y0, int bpm, SKColor col)
    {
        using var path = new SKPath(); path.MoveTo(30, y0); float period = 60000f / bpm / 6;
        for (float x = 30; x < 500; x += 2)
        {
            float ph = (x % period) / period, y = y0;
            if (ph > .30f && ph < .34f) y -= 15; else if (ph > .40f && ph < .43f) y += 12; else if (ph > .43f && ph < .47f) y -= 75 * (1 - MathF.Abs(ph - .45f) / .02f); else if (ph > .47f && ph < .50f) y += 22; else if (ph > .62f && ph < .72f) y -= 14 * MathF.Sin((ph - .62f) / .1f * MathF.PI);
            path.LineTo(x, y);
        }
        using var gl = Stroke(col.WithAlpha(110), 7); gl.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5); c.DrawPath(path, gl);
        using var ln = Stroke(Mix(col, SKColors.White, .3f), 2.5f); c.DrawPath(path, ln);
    }
    Beat(230, 60 + (int)(100 * cpuL), g); Beat(410, 60 + (int)(100 * gpuL), new SKColor(0xFF, 0xD0, 0x40));
    Text(c, $"CPU  {60 + (int)(100 * cpuL)} BPM   67°", 40, 130, 22, g, Fonts.Exo, align: SKTextAlign.Left);
    Text(c, $"GPU  {60 + (int)(100 * gpuL)} BPM   58°", 40, 310, 22, new SKColor(0xFF, 0xD0, 0x40), Fonts.Exo, align: SKTextAlign.Left);
    Text(c, "heart rate = load, like a hospital monitor", 270, 575, 20, soft, Fonts.Label);
}
void Traffic(SKCanvas c)
{
    var items = new[] { ("CPU", cpuT), ("GPU", gpuT), ("SSD", 41f) };
    for (int i = 0; i < 3; i++)
    {
        var (lab, temp) = items[i]; float cx = 110 + i * 160; int state = temp >= 80 ? 0 : temp >= 60 ? 1 : 2;
        using (var pole = Lin(cx - 6, 0, cx + 6, 0, Metal)) c.DrawRect(cx - 6, 420, 12, 110, pole);
        using (var box = Lin(cx - 55, 0, cx + 55, 0, new[] { new SKColor(0x2A, 0x2C, 0x30), new SKColor(0x50, 0x54, 0x5C), new SKColor(0x20, 0x22, 0x26) })) c.DrawRoundRect(new SKRect(cx - 52, 110, cx + 52, 430), 22, 22, box);
        var cols = new[] { new SKColor(0xFF, 0x30, 0x30), new SKColor(0xFF, 0xC0, 0x30), new SKColor(0x40, 0xFF, 0x70) };
        for (int k = 0; k < 3; k++)
        {
            float y = 170 + k * 100; bool on = k == state;
            using (var hood = Fill(new SKColor(0x14, 0x14, 0x16))) c.DrawRect(cx - 44, y - 44, 88, 14, hood);
            if (on) Glow(c, cx, y, 90, cols[k], .6f);
            using (var lp = Rad(cx - 8, y - 8, 40, on ? new[] { Mix(cols[k], SKColors.White, .6f), cols[k] } : new[] { Mix(cols[k], SKColors.Black, .7f), Mix(cols[k], SKColors.Black, .85f) })) c.DrawCircle(cx, y, 36, lp);
        }
        Text(c, $"{lab} {temp}°", cx, 555, 22, white, Fonts.Exo);
    }
    Text(c, "green = fine, yellow = warm, red = hot", 270, 590, 20, soft, Fonts.Label);
}
void Coffee(SKCanvas c)
{
    using (var bg = Lin(0, 70, 0, 550, new[] { new SKColor(0x22, 0x16, 0x10), new SKColor(0x0C, 0x08, 0x05) })) c.DrawRect(10, 70, 520, 480, bg);
    using (var table = Lin(0, 440, 0, 550, new[] { new SKColor(0x6A, 0x46, 0x2A), new SKColor(0x3A, 0x24, 0x14) })) c.DrawRect(10, 450, 520, 100, table);
    foreach (var (cx, load, temp, lab) in new[] { (150f, cpuL, cpuT, "CPU"), (390f, gpuL, gpuT, "GPU") })
    {
        using (var saucer = Fill(new SKColor(0xE8, 0xE4, 0xDC))) c.DrawOval(cx, 455, 120, 22, saucer);
        using var cup = new SKPath(); cup.MoveTo(cx - 90, 250); cup.LineTo(cx + 90, 250); cup.CubicTo(cx + 90, 380, cx + 60, 450, cx, 450); cup.CubicTo(cx - 60, 450, cx - 90, 380, cx - 90, 250); cup.Close();
        using (var cp = Lin(cx - 90, 0, cx + 90, 0, new[] { new SKColor(0xD8, 0xD4, 0xCC), new SKColor(0xFF, 0xFF, 0xFC), new SKColor(0xC8, 0xC4, 0xBC) })) c.DrawPath(cup, cp);
        using (var handle = Stroke(new SKColor(0xE8, 0xE4, 0xDC), 16)) c.DrawArc(new SKRect(cx + 60, 280, cx + 130, 360), -80, 170, false, handle);
        using (var coffee = Rad(cx, 250, 90, new[] { new SKColor(0xA0, 0x60, 0x30), new SKColor(0x40, 0x20, 0x0C) })) c.DrawOval(cx, 252 + 40 * (1 - load), 86 - 6 * (1 - load), 18, coffee);
        using (var crema = Stroke(new SKColor(0xD8, 0xA0, 0x60, 140), 3)) c.DrawOval(cx, 252 + 40 * (1 - load), 60, 11, crema);
        using (var steam = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 10, Color = new SKColor(255, 255, 255, (byte)(30 + 100 * Clamp01((temp - 40) / 40))), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8), StrokeCap = SKStrokeCap.Round })
            for (int k = 0; k < 3; k++) { using var sp = new SKPath(); float x = cx - 30 + k * 30; sp.MoveTo(x, 230); sp.CubicTo(x + 25, 190, x - 25, 150, x + 5, 100); c.DrawPath(sp, steam); }
        Text(c, $"{lab} {temp}°", cx, 520, 24, white, Fonts.Exo);
    }
    Text(c, "cup fill = load, steam = temperature", 270, 580, 20, soft, Fonts.Label);
}
void Fireplace(SKCanvas c)
{
    using (var brick = Fill(new SKColor(0x3A, 0x1C, 0x14))) c.DrawRect(10, 70, 520, 480, brick);
    using (var mortar = Stroke(new SKColor(0x1A, 0x0C, 0x08), 3)) for (int r = 0; r < 18; r++) { float y = 70 + r * 28; c.DrawLine(10, y, 530, y, mortar); for (int k = 0; k < 9; k++) { float x = 10 + k * 64 + (r % 2) * 32; c.DrawLine(x, y, x, y + 28, mortar); } }
    using (var hole = Fill(new SKColor(0x08, 0x04, 0x02))) { using var p = new SKPath(); p.MoveTo(90, 520); p.LineTo(90, 260); p.QuadTo(270, 160, 450, 260); p.LineTo(450, 520); p.Close(); c.DrawPath(p, hole); }
    Glow(c, 270, 430, 260, new SKColor(0xFF, 0x70, 0x20), .5f * (.4f + cpuL));
    for (int k = 0; k < 9; k++)
    {
        float x = 150 + k * 30, h = (90 + 150 * cpuL) * (.5f + .5f * MathF.Sin(k * 1.7f + 1) * MathF.Sin(k * .9f)) + 40;
        using var f = new SKPath(); f.MoveTo(x - 28, 470); f.QuadTo(x - 18, 470 - h * .6f, x + (Hash(k) - .5f) * 20, 470 - h); f.QuadTo(x + 18, 470 - h * .6f, x + 28, 470); f.Close();
        using var fp = Lin(0, 470 - h, 0, 470, new[] { new SKColor(0xFF, 0xF0, 0x90, 200), new SKColor(0xFF, 0x80, 0x20, 230), new SKColor(0xD0, 0x30, 0x10, 240) }); fp.BlendMode = SKBlendMode.Plus; c.DrawPath(f, fp);
    }
    using (var logs = Lin(0, 470, 0, 510, new[] { new SKColor(0x6A, 0x40, 0x20), new SKColor(0x2A, 0x16, 0x08) })) { c.DrawRoundRect(new SKRect(140, 472, 400, 498), 13, 13, logs); c.Save(); c.RotateDegrees(-8, 270, 490); c.DrawRoundRect(new SKRect(170, 480, 420, 506), 13, 13, logs); c.Restore(); }
    using (var ember = Fill(new SKColor(0xFF, 0x90, 0x30))) for (int i = 0; i < 25; i++) c.DrawCircle(160 + Hash(i) * 220, 250 + Hash(i + 3) * 200, 1.5f + 1.5f * Hash(i + 6), ember);
    Text(c, "CPU 67°  ·  54 %", 270, 120, 26, white, Fonts.Exo, 1, true);
    Text(c, "fire grows with load", 270, 575, 22, soft, Fonts.Label);
}
void Moons(SKCanvas c)
{
    using (var bg = Fill(new SKColor(4, 5, 12))) c.DrawRect(10, 70, 520, 480, bg); Stars(c, 21);
    var items = new[] { ("CPU", cpuL), ("GPU", gpuL), ("RAM", ram), ("SSD", .3f) };
    for (int i = 0; i < 4; i++)
    {
        var (lab, v) = items[i]; float cx = 140 + (i % 2) * 260, cy = 210 + (i / 2) * 200, r = 70;
        Glow(c, cx, cy, 130, new SKColor(0xC8, 0xD8, 0xFF), .15f + .25f * v);
        using (var dark = Fill(new SKColor(0x20, 0x24, 0x30))) c.DrawCircle(cx, cy, r, dark);
        c.Save(); using (var cl = new SKPath()) { cl.AddCircle(cx, cy, r); c.ClipPath(cl, antialias: true); }
        // lit part: circle minus shifted circle
        using var lit = new SKPath(); lit.AddCircle(cx, cy, r); using var shadow = new SKPath(); shadow.AddCircle(cx - 2 * r * v, cy, r);
        using var phase = lit.Op(shadow, SKPathOp.Difference);
        using (var mp = Rad(cx - 20, cy - 20, r * 1.3f, new[] { new SKColor(0xFF, 0xFC, 0xF0), new SKColor(0xC8, 0xC4, 0xB8) })) if (phase != null) c.DrawPath(phase, mp);
        using (var crater = Fill(new SKColor(0, 0, 0, 30))) for (int k = 0; k < 6; k++) c.DrawCircle(cx + (Hash(k + i * 9) - .5f) * 90, cy + (Hash(k + i * 9 + 4) - .5f) * 90, 6 + 10 * Hash(k + 2), crater);
        c.Restore();
        Text(c, $"{lab} {Math.Round(v * 100)} %", cx, cy + r + 34, 22, white, Fonts.Exo);
    }
    Text(c, "moon phase = load, full moon = 100 %", 270, 575, 20, soft, Fonts.Label);
}
void Cradle(SKCanvas c)
{
    using (var frame = Lin(0, 0, 540, 0, Metal, new[] { 0, .3f, .7f, 1 })) { c.DrawRect(60, 110, 420, 12, frame); c.DrawRect(60, 110, 12, 360, frame); c.DrawRect(468, 110, 12, 360, frame); c.DrawRoundRect(new SKRect(40, 468, 500, 490), 8, 8, frame); }
    float r = 30; float amp = 40 * cpuL;
    for (int k = 0; k < 5; k++)
    {
        float ax = 270 + (k - 2) * 2 * r, ang = k == 0 ? -amp : 0;
        float bx = ax + MathF.Sin(ang * MathF.PI / 180) * 240, by = 122 + MathF.Cos(ang * MathF.PI / 180) * 240;
        using (var str = Stroke(new SKColor(200, 205, 215, 160), 1.5f)) { c.DrawLine(ax - 20, 122, bx, by, str); c.DrawLine(ax + 20, 122, bx, by, str); }
        var col = k == 0 ? TempCol(cpuT) : new SKColor(0xC8, 0xCC, 0xD6);
        using (var ball = Rad(bx - 10, by - 10, r * 1.4f, new[] { SKColors.White, col, Mix(col, SKColors.Black, .6f) }, new[] { 0, .35f, 1 })) c.DrawCircle(bx, by, r, ball);
    }
    Text(c, "CPU 67°  ·  54 %", 270, 530, 26, white, Fonts.Exo);
    Text(c, "the swing gets bigger with load", 270, 575, 22, soft, Fonts.Label);
}
void Circuit(SKCanvas c)
{
    using (var pcb = Lin(0, 70, 0, 550, new[] { new SKColor(0x06, 0x30, 0x1C), new SKColor(0x02, 0x16, 0x0C) })) c.DrawRect(10, 70, 520, 480, pcb);
    var gold2 = new SKColor(0xE8, 0xB8, 0x50);
    using var tr = Stroke(gold2.WithAlpha(140), 4); tr.StrokeJoin = SKStrokeJoin.Round;
    var paths = new List<SKPath>();
    for (int k = 0; k < 14; k++)
    {
        var p = new SKPath(); float y = 110 + k * 30, x0 = 20; p.MoveTo(x0, y); p.LineTo(140, y); p.LineTo(170, y + (k < 7 ? 30 : -30)); p.LineTo(200, y + (k < 7 ? 30 : -30)); paths.Add(p); c.DrawPath(p, tr);
        var p2 = new SKPath(); p2.MoveTo(340, y + (k < 7 ? 30 : -30)); p2.LineTo(370, y + (k < 7 ? 30 : -30)); p2.LineTo(400, y); p2.LineTo(520, y); paths.Add(p2); c.DrawPath(p2, tr);
    }
    // chip
    using (var chip = Lin(200, 180, 340, 420, new[] { new SKColor(0x30, 0x32, 0x38), new SKColor(0x12, 0x13, 0x16) })) c.DrawRoundRect(new SKRect(200, 170, 340, 430), 10, 10, chip);
    using (var pins = Fill(new SKColor(0xC8, 0xCC, 0xD6))) for (int k = 0; k < 12; k++) { c.DrawRect(190, 182 + k * 20, 10, 8, pins); c.DrawRect(340, 182 + k * 20, 10, 8, pins); }
    Text(c, "67°", 270, 305, 44, TempCol(cpuT), Fonts.Exo, 1, true); Text(c, "CPU", 270, 335, 18, soft, Fonts.Orbitron);
    // electrons = load
    for (int i = 0; i < (int)(40 * cpuL); i++)
    {
        var p = paths[(int)(Hash(i) * paths.Count)]; using var m = new SKPathMeasure(p, false); m.GetPosition(m.Length * Hash(i + 50), out var pos);
        Glow(c, pos.X, pos.Y, 14, cyan, .8f); using var dp = Fill(SKColors.White); c.DrawCircle(pos, 3, dp);
    }
    foreach (var p in paths) p.Dispose();
    Text(c, "electrons race along the traces with load", 270, 575, 20, soft, Fonts.Label);
}
void Blocks(SKCanvas c)
{
    using (var bg = Fill(new SKColor(0x08, 0x08, 0x14))) c.DrawRect(10, 70, 520, 480, bg);
    var cols = new[] { new SKColor(0x40, 0xE0, 0xFF), new SKColor(0xFF, 0xD0, 0x30), new SKColor(0xB0, 0x50, 0xFF), new SKColor(0x40, 0xFF, 0x70), new SKColor(0xFF, 0x50, 0x50), new SKColor(0xFF, 0x90, 0x30) };
    foreach (var (x0, load, lab) in new[] { (60f, cpuL, "CPU"), (300f, gpuL, "GPU") })
    {
        using (var well = Stroke(new SKColor(255, 255, 255, 60), 2)) c.DrawRect(x0, 100, 180, 400, well);
        int rows = (int)(20 * load);
        for (int r = 0; r < rows; r++) for (int k = 0; k < 9; k++)
        {
            if (Hash(r * 17 + k + (int)x0) < .12f && r == rows - 1) continue;
            var col = cols[(int)(Hash(r * 9 + k / 3 + (int)x0) * cols.Length)]; float x = x0 + k * 20, y = 480 - r * 20;
            using var bp = Lin(x, y, x + 20, y + 20, new[] { Mix(col, SKColors.White, .4f), col, Mix(col, SKColors.Black, .3f) }); c.DrawRect(x + 1, y + 1, 18, 18, bp);
        }
        // falling piece
        var pc = cols[(int)x0 % cols.Length]; using (var fp = Fill(pc)) { float fy = 140; c.DrawRect(x0 + 60, fy, 18, 18, fp); c.DrawRect(x0 + 80, fy, 18, 18, fp); c.DrawRect(x0 + 100, fy, 18, 18, fp); c.DrawRect(x0 + 80, fy - 20, 18, 18, fp); }
        Text(c, $"{lab} {Math.Round(load * 100)} %", x0 + 90, 530, 22, white, Fonts.Exo);
    }
    Text(c, "the stack grows with load", 270, 578, 22, soft, Fonts.Label);
}
bool round3 = args.Contains("--round3");

// ---------------------------------------------------------------- round 4: animated (T = time in seconds)
string Deg(float v) => $"{Math.Round(v)}°";
string Pc(float v) => $"{Math.Round(v * 100)} %";
void Aurora(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 550, new[] { new SKColor(0x02, 0x04, 0x10), new SKColor(0x06, 0x12, 0x24) })) c.DrawRect(10, 70, 520, 480, sky);
    Stars(c, 31);
    for (int band = 0; band < 3; band++)
    {
        var col = band == 0 ? new SKColor(0x3A, 0xFF, 0x9A) : band == 1 ? new SKColor(0x4D, 0xC8, 0xFF) : new SKColor(0xB0, 0x5C, 0xFF);
        float inten = band == 0 ? cpuL : band == 1 ? gpuL : ram;
        for (float x = 10; x < 530; x += 4)
        {
            float y = 200 + band * 50 + 40 * MathF.Sin(x * .012f + T * (.6f + band * .2f)) + 20 * MathF.Sin(x * .03f - T * 1.1f);
            float h = (60 + 140 * inten) * (.6f + .4f * MathF.Sin(x * .05f + T * 2 + band));
            using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(0, y - h), new SKPoint(0, y + 10), new[] { col.WithAlpha(0), col.WithAlpha((byte)(70 + 90 * inten)), col.WithAlpha(0) }, new[] { 0, .85f, 1 }, SKShaderTileMode.Clamp) };
            c.DrawRect(x, y - h, 4.5f, h + 10, p);
        }
    }
    using (var hills = Fill(new SKColor(0x02, 0x03, 0x06))) { using var m = new SKPath(); m.MoveTo(10, 550); m.LineTo(10, 470); m.QuadTo(140, 420, 260, 470); m.QuadTo(390, 430, 530, 480); m.LineTo(530, 550); m.Close(); c.DrawPath(m, hills); }
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 140, 520, 20, new SKColor(0x3A, 0xFF, 0x9A), Fonts.Exo); Text(c, $"GPU {Deg(gpuT)}  {Pc(gpuL)}", 400, 520, 20, new SKColor(0x4D, 0xC8, 0xFF), Fonts.Exo);
    Text(c, "green = CPU, blue = GPU, violet = RAM", 270, 575, 20, soft, Fonts.Label);
}
void FireflyJar(SKCanvas c)
{
    foreach (var (cx, load, temp, lab) in new[] { (150f, cpuL, cpuT, "CPU"), (390f, gpuL, gpuT, "GPU") })
    {
        var jar = new SKRect(cx - 95, 150, cx + 95, 500);
        using (var glass = Fill(new SKColor(255, 255, 255, 14))) c.DrawRoundRect(jar, 40, 40, glass);
        int n = (int)(6 + 34 * load);
        for (int i = 0; i < n; i++)
        {
            float x = cx + 70 * MathF.Sin(T * (.4f + Hash(i + (int)cx) * .6f) + i * 2.1f), y = 330 + 140 * MathF.Sin(T * (.3f + Hash(i + 9) * .5f) + i * 1.3f);
            float blink = MathF.Max(0, MathF.Sin(T * (2 + 3 * Hash(i + 3)) + i * 7));
            var fc = Mix(new SKColor(0xE8, 0xFF, 0x60), TempCol(temp), .4f);
            Glow(c, x, y, 26, fc, .85f * blink); using (var dot = Fill(Mix(fc, SKColors.White, .5f).WithAlpha((byte)(80 + 175 * blink)))) c.DrawCircle(x, y, 3, dot);
        }
        using (var rim = Stroke(new SKColor(255, 255, 255, 90), 3)) c.DrawRoundRect(jar, 40, 40, rim);
        using (var lid = Lin(cx - 80, 0, cx + 80, 0, Brass, new[] { 0, .35f, .7f, 1 })) c.DrawRoundRect(new SKRect(cx - 80, 128, cx + 80, 156), 8, 8, lid);
        using (var hl = Fill(new SKColor(255, 255, 255, 40))) c.DrawRoundRect(new SKRect(cx - 80, 180, cx - 66, 460), 7, 7, hl);
        Text(c, $"{lab} {Deg(temp)}", cx, 535, 22, white, Fonts.Exo);
    }
    Text(c, "more fireflies = more load", 270, 580, 22, soft, Fonts.Label);
}
void RainWindow(SKCanvas c)
{
    using (var bg = Lin(0, 70, 0, 550, new[] { new SKColor(0x0A, 0x10, 0x20), new SKColor(0x18, 0x10, 0x20) })) c.DrawRect(10, 70, 520, 480, bg);
    for (int i = 0; i < 26; i++) { var bc = new[] { new SKColor(0xFF, 0xB0, 0x40), new SKColor(0xFF, 0x50, 0x90), new SKColor(0x40, 0xC8, 0xFF) }[i % 3]; using var bk = new SKPaint { IsAntialias = true, Color = bc.WithAlpha(70), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 12) }; c.DrawCircle(30 + Hash(i) * 480, 300 + Hash(i + 4) * 240, 14 + 20 * Hash(i + 8), bk); }
    float speed = .3f + 1.6f * cpuL;
    for (int i = 0; i < 40; i++)
    {
        float x = 20 + Hash(i * 3) * 500, life = 3 + Hash(i) * 3, k = ((T * speed + Hash(i + 7) * life) % life) / life, y = 80 + k * 480, r = 4 + 6 * Hash(i + 11);
        using (var trail = Stroke(new SKColor(200, 220, 255, 40), r * .6f)) c.DrawLine(x, 80 + k * 480 * .6f, x + 2 * MathF.Sin(i), y, trail);
        using (var drop = Rad(x - r * .3f, y - r * .3f, r * 1.2f, new[] { new SKColor(255, 255, 255, 220), new SKColor(140, 170, 220, 120) })) c.DrawOval(x, y, r * .8f, r, drop);
    }
    using (var fog = new SKPaint { Color = new SKColor(255, 255, 255, 12) }) c.DrawRect(10, 70, 520, 480, fog);
    Text(c, Deg(cpuT), 270, 300, 90, white, Fonts.Exo, 1, true); Text(c, $"CPU {Pc(cpuL)}   GPU {Deg(gpuT)}", 270, 350, 24, soft, Fonts.Exo);
    Text(c, "raindrops run faster with load", 270, 580, 22, soft, Fonts.Label);
}
void JacobsLadder(SKCanvas c)
{
    using (var bg = Fill(new SKColor(4, 4, 10))) c.DrawRect(10, 70, 520, 480, bg);
    foreach (var (cx, load, lab, temp) in new[] { (150f, cpuL, "CPU", cpuT), (390f, gpuL, "GPU", gpuT) })
    {
        using (var wire = Lin(cx - 60, 0, cx + 60, 0, Metal)) { using var l = Stroke(new SKColor(0xB0, 0xB4, 0xBE), 5); using var path = new SKPath(); path.MoveTo(cx - 12, 500); path.LineTo(cx - 70, 130); c.DrawPath(path, l); using var path2 = new SKPath(); path2.MoveTo(cx + 12, 500); path2.LineTo(cx + 70, 130); c.DrawPath(path2, l); }
        float period = 2.4f - 1.6f * load, k = (T % period) / period, y = 490 - k * 350, gap = 12 + (500 - y) / 370 * 58;
        var col = Mix(new SKColor(0xB0, 0x8C, 0xFF), cyan, load);
        int seed = (int)(T * 20) + (int)cx;
        using var arc = new SKPath(); arc.MoveTo(cx - gap, y);
        for (int s2 = 1; s2 < 10; s2++) arc.LineTo(cx - gap + 2 * gap * s2 / 10f, y - 18 * MathF.Sin(s2 / 10f * MathF.PI) + (Hash(seed * 7 + s2) - .5f) * 12);
        arc.LineTo(cx + gap, y);
        using (var g = Stroke(col.WithAlpha(170), 14)) { g.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8); g.BlendMode = SKBlendMode.Plus; c.DrawPath(arc, g); }
        using (var core = Stroke(SKColors.White, 3)) c.DrawPath(arc, core);
        Glow(c, cx, y, 120, col, .3f);
        using (var base0 = Lin(cx - 60, 500, cx + 60, 530, Metal)) c.DrawRoundRect(new SKRect(cx - 60, 498, cx + 60, 520), 6, 6, base0);
        Text(c, $"{lab} {Deg(temp)} {Pc(load)}", cx, 545, 20, white, Fonts.Exo);
    }
    Text(c, "the arc climbs faster with load", 270, 585, 20, soft, Fonts.Label);
}
void Waterfall(SKCanvas c)
{
    using (var bg = Lin(0, 70, 0, 550, new[] { new SKColor(0x06, 0x14, 0x10), new SKColor(0x02, 0x08, 0x10) })) c.DrawRect(10, 70, 520, 480, bg);
    using (var rock = Fill(new SKColor(0x22, 0x26, 0x2A))) { c.DrawRect(10, 120, 140, 430, rock); c.DrawRect(390, 120, 140, 430, rock); }
    float w = 60 + 180 * cpuL; var wc = Mix(new SKColor(0x60, 0xC8, 0xFF), TempCol(cpuT), .3f);
    using (var fall = Lin(270 - w / 2, 0, 270 + w / 2, 0, new[] { wc.WithAlpha(120), Mix(wc, SKColors.White, .6f).WithAlpha(230), wc.WithAlpha(120) })) c.DrawRect(270 - w / 2, 120, w, 340, fall);
    using (var streak = Stroke(new SKColor(255, 255, 255, 120), 2)) for (int i = 0; i < 30; i++) { float x = 270 - w / 2 + Hash(i) * w, y = 120 + ((T * 300 + Hash(i + 5) * 340) % 340); c.DrawLine(x, y, x, y + 30, streak); }
    using (var pool = Lin(0, 450, 0, 550, new[] { Mix(wc, SKColors.Black, .3f), new SKColor(0x04, 0x10, 0x20) })) c.DrawRect(10, 455, 520, 95, pool);
    using (var mist = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 22) })
        for (int i = 0; i < 14; i++) { mist.Color = new SKColor(255, 255, 255, (byte)(40 + 60 * cpuL)); c.DrawCircle(270 + (i - 7) * 22 + 10 * MathF.Sin(T * 2 + i), 455 - 10 * MathF.Sin(T * 3 + i), 26 + 14 * cpuL, mist); }
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 105, 24, white, Fonts.Exo);
    Text(c, "more water with more load", 270, 580, 22, soft, Fonts.Label);
}
void SpectrumRing(SKCanvas c)
{
    float cx = 270, cy = 310;
    Glow(c, cx, cy, 260, TempCol(cpuT), .2f + .2f * cpuL);
    for (int k = 0; k < 64; k++)
    {
        float a = k / 64f * MathF.PI * 2 - MathF.PI / 2, v = .3f + .7f * MathF.Abs(MathF.Sin(T * (2 + k % 5) + k * .7f)) * (k < 32 ? cpuL : gpuL) + .1f;
        float r0 = 130, r1 = r0 + 100 * v; var col = k < 32 ? TempCol(cpuT) : TempCol(gpuT);
        using var p = new SKPaint { IsAntialias = true, Color = col, StrokeWidth = 8, StrokeCap = SKStrokeCap.Round };
        c.DrawLine(cx + MathF.Cos(a) * r0, cy + MathF.Sin(a) * r0, cx + MathF.Cos(a) * r1, cy + MathF.Sin(a) * r1, p);
    }
    using (var disc = Rad(cx, cy, 120, new[] { new SKColor(0x18, 0x1A, 0x22), new SKColor(0x08, 0x08, 0x0C) })) c.DrawCircle(cx, cy, 118, disc);
    Text(c, Deg(cpuT), cx, cy + 10, 64, white, Fonts.Exo, 1, true); Text(c, $"GPU {Deg(gpuT)}", cx, cy + 50, 22, soft, Fonts.Exo);
    Text(c, "right half CPU, left half GPU", 270, 580, 22, soft, Fonts.Label);
}
void Galaxy(SKCanvas c)
{
    using (var bg = Fill(new SKColor(2, 2, 8))) c.DrawRect(10, 70, 520, 480, bg); Stars(c, 41);
    float cx = 270, cy = 310, rot = T * (.1f + .6f * cpuL);
    Glow(c, cx, cy, 120, new SKColor(0xFF, 0xE0, 0xB0), .7f);
    using var dp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
    for (int i = 0; i < 900; i++)
    {
        float arm = i % 2 * MathF.PI, d = MathF.Pow(Hash(i), .7f), ang = arm + d * 5.5f + rot + (Hash(i + 3) - .5f) * .6f;
        float r = d * 230, x = cx + MathF.Cos(ang) * r, y = cy + MathF.Sin(ang) * r * .55f;
        var col = Mix(new SKColor(0xFF, 0xE8, 0xC0), d > .5f ? new SKColor(0x6A, 0x9C, 0xFF) : TempCol(cpuT), d);
        dp.Color = col.WithAlpha((byte)(60 + 140 * (1 - d))); c.DrawCircle(x, y, .8f + 1.6f * Hash(i + 7), dp);
    }
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 110, 24, white, Fonts.Exo, 1, true);
    Text(c, "spins faster with load", 270, 580, 22, soft, Fonts.Label);
}
void Storm(SKCanvas c)
{
    using (var bg = Lin(0, 70, 0, 550, new[] { new SKColor(0x08, 0x0A, 0x14), new SKColor(0x14, 0x16, 0x20) })) c.DrawRect(10, 70, 520, 480, bg);
    float period = 2.2f - 1.8f * gpuL; float since = T % period; bool flash = since < .18f;
    if (flash) { using var fl = new SKPaint { Color = new SKColor(200, 210, 255, (byte)(60 * (1 - since / .18f))) }; c.DrawRect(10, 70, 520, 480, fl); }
    using (var cloud = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 16) })
        for (int i = 0; i < 16; i++) { cloud.Color = flash ? new SKColor(0x9A, 0xA0, 0xC0) : new SKColor(0x40, 0x44, 0x54); c.DrawCircle(80 + i * 26 + 8 * MathF.Sin(T + i), 170 + 30 * MathF.Sin(i * 1.7f), 50 + 20 * Hash(i), cloud); }
    if (flash)
    {
        int seed = (int)(T / period); float x = 140 + Hash(seed) * 260, y = 210;
        using var bolt = new SKPath(); bolt.MoveTo(x, y);
        while (y < 470) { x += (Hash(seed * 13 + (int)y) - .5f) * 50; y += 30; bolt.LineTo(x, y); }
        using (var g = Stroke(new SKColor(0xB0, 0xC8, 0xFF, 180), 12)) { g.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8); c.DrawPath(bolt, g); }
        using (var core = Stroke(SKColors.White, 3)) c.DrawPath(bolt, core);
    }
    using (var rain = Stroke(new SKColor(160, 180, 220, 90), 1.5f)) for (int i = 0; i < 60; i++) { float x = Hash(i) * 520 + 10, y = 220 + ((T * 500 + Hash(i + 3) * 330) % 330); c.DrawLine(x, y, x - 6, y + 18, rain); }
    Text(c, $"GPU {Deg(gpuT)}  {Pc(gpuL)}", 270, 110, 24, white, Fonts.Exo);
    Text(c, $"CPU {Deg(cpuT)}", 270, 520, 22, soft, Fonts.Exo);
    Text(c, "lightning strikes more often with load", 270, 580, 20, soft, Fonts.Label);
}
void LiquidOrb(SKCanvas c)
{
    float cx = 270, cy = 300; var col = TempCol(cpuT);
    Glow(c, cx, cy, 260, col, .3f);
    using var orb = new SKPath();
    for (int k = 0; k <= 120; k++)
    {
        float a = k / 120f * MathF.PI * 2, wob = (10 + 30 * cpuL) * (MathF.Sin(a * 3 + T * 2) * .5f + MathF.Sin(a * 5 - T * 3) * .3f + MathF.Sin(a * 2 + T * 1.3f) * .2f);
        float r = 150 + wob; var pt = new SKPoint(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r);
        if (k == 0) orb.MoveTo(pt); else orb.LineTo(pt);
    }
    orb.Close();
    using (var p = Rad(cx - 50, cy - 60, 240, new[] { Mix(col, SKColors.White, .6f), col, Mix(col, SKColors.Black, .6f) }, new[] { 0, .4f, 1 })) c.DrawPath(orb, p);
    using (var hl = Fill(new SKColor(255, 255, 255, 90))) c.DrawOval(cx - 50, cy - 70, 40, 22, hl);
    Text(c, Deg(cpuT), cx, cy + 20, 70, new SKColor(255, 255, 255, 235), Fonts.Exo, 1, true);
    Text(c, $"GPU {Deg(gpuT)}  {Pc(gpuL)}", 270, 520, 22, soft, Fonts.Exo);
    Text(c, "the blob wobbles harder with load", 270, 580, 20, soft, Fonts.Label);
}
void OceanBoat(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 330, new[] { new SKColor(0x10, 0x18, 0x40), new SKColor(0xFF, 0x8A, 0x50) })) c.DrawRect(10, 70, 520, 270, sky);
    using (var sun = Fill(new SKColor(0xFF, 0xD0, 0x80))) c.DrawCircle(400, 300, 46, sun);
    float amp = 8 + 40 * gpuL;
    for (int layer = 0; layer < 3; layer++)
    {
        float baseY = 330 + layer * 60; var col = Mix(new SKColor(0x20, 0x50, 0x90), new SKColor(0x06, 0x14, 0x30), layer / 2f);
        using var w = new SKPath(); w.MoveTo(10, 550);
        for (float x = 10; x <= 530; x += 6) w.LineTo(x, baseY + amp * (.6f - layer * .15f) * MathF.Sin(x * .02f + T * (1.2f + layer * .4f) + layer));
        w.LineTo(530, 550); w.Close(); using (var wp = Fill(col)) c.DrawPath(w, wp);
        if (layer == 0)
        {
            float bx = 200, by = baseY + amp * .6f * MathF.Sin(bx * .02f + T * 1.2f) - 6, tilt = MathF.Cos(bx * .02f + T * 1.2f) * amp * .6f;
            c.Save(); c.Translate(bx, by); c.RotateDegrees(tilt * .6f);
            using (var hull = Fill(new SKColor(0x6A, 0x3A, 0x20))) { using var h = new SKPath(); h.MoveTo(-50, -10); h.LineTo(50, -10); h.LineTo(36, 10); h.LineTo(-36, 10); h.Close(); c.DrawPath(h, hull); }
            using (var sail = Fill(new SKColor(0xF4, 0xF0, 0xE6))) { using var sp = new SKPath(); sp.MoveTo(0, -14); sp.LineTo(0, -90); sp.LineTo(40, -20); sp.Close(); c.DrawPath(sp, sail); }
            c.Restore();
        }
    }
    Text(c, $"GPU {Deg(gpuT)}  {Pc(gpuL)}", 270, 110, 24, white, Fonts.Exo, 1, true);
    Text(c, "waves grow with load", 270, 580, 22, soft, Fonts.Label);
}
bool round4 = args.Contains("--round4");

// ---------------------------------------------------------------- round 5: animated
void Snowfall(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 550, new[] { new SKColor(0x0A, 0x14, 0x30), new SKColor(0x20, 0x30, 0x50) })) c.DrawRect(10, 70, 520, 480, sky);
    using (var hill = Fill(new SKColor(0xE8, 0xF0, 0xFA))) { using var h = new SKPath(); h.MoveTo(10, 550); h.LineTo(10, 450); h.QuadTo(270, 400, 530, 450); h.LineTo(530, 550); h.Close(); c.DrawPath(h, hill); }
    // cabin
    using (var wall = Fill(new SKColor(0x6A, 0x3A, 0x20))) c.DrawRect(200, 350, 150, 90, wall);
    using (var roof = Fill(new SKColor(0xF4, 0xF8, 0xFF))) { using var r = new SKPath(); r.MoveTo(185, 355); r.LineTo(275, 290); r.LineTo(365, 355); r.Close(); c.DrawPath(r, roof); }
    var win = TempCol(cpuT); Glow(c, 240, 390, 60, win, .5f); using (var w = Fill(Mix(win, SKColors.White, .3f))) { c.DrawRect(225, 375, 30, 30, w); c.DrawRect(295, 375, 30, 30, w); }
    using (var ch = Fill(new SKColor(0x5A, 0x30, 0x20))) c.DrawRect(320, 290, 20, 40, ch);
    using (var smoke = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 10) })
        for (int i = 0; i < 8; i++) { float k = ((T * .4f + i / 8f) % 1); smoke.Color = new SKColor(200, 205, 215, (byte)(120 * (1 - k) * Clamp01(cpuT / 70))); c.DrawCircle(330 + 30 * k + 8 * MathF.Sin(T + i), 280 - 160 * k, 10 + 24 * k, smoke); }
    using var sp = Fill(SKColors.White);
    int n = (int)(40 + 160 * gpuL);
    for (int i = 0; i < n; i++) { float x = 10 + ((Hash(i) * 520 + 30 * MathF.Sin(T * .8f + i)) % 520 + 520) % 520, y = 70 + ((T * (30 + 40 * Hash(i + 3)) + Hash(i + 7) * 480) % 480); sp.Color = SKColors.White.WithAlpha((byte)(120 + 135 * Hash(i + 9))); c.DrawCircle(x, y, 1.5f + 2.5f * Hash(i + 11), sp); }
    Text(c, $"CPU {Deg(cpuT)}   GPU {Pc(gpuL)}", 270, 110, 24, white, Fonts.Exo, 1, true);
    Text(c, "snow = GPU load, chimney smoke = CPU heat", 270, 580, 19, soft, Fonts.Label);
}
void FishSwarm(SKCanvas c)
{
    using (var sea = Rad(270, 300, 380, new[] { new SKColor(0x0C, 0x40, 0x70), new SKColor(0x02, 0x0C, 0x20) })) c.DrawRect(10, 70, 520, 480, sea);
    float speed = .4f + 1.8f * cpuL; var fc = Mix(new SKColor(0xC8, 0xE8, 0xFF), TempCol(cpuT), .35f);
    for (int i = 0; i < 70; i++)
    {
        float a = T * speed * .5f + Hash(i) * MathF.PI * 2, rr = 80 + 120 * Hash(i + 3) + 20 * MathF.Sin(T + i);
        float x = 270 + MathF.Cos(a) * rr, y = 300 + MathF.Sin(a) * rr * .6f + 15 * MathF.Sin(T * 2 + i);
        float dir = a + MathF.PI / 2;
        c.Save(); c.Translate(x, y); c.RotateRadians(MathF.Atan2(MathF.Cos(dir) * .6f, -MathF.Sin(dir)) + MathF.PI);
        using var body = Fill(fc.WithAlpha((byte)(160 + 95 * Hash(i + 5)))); c.DrawOval(0, 0, 9, 4, body);
        using var tail = new SKPath(); tail.MoveTo(-7, 0); tail.LineTo(-14, -4); tail.LineTo(-14, 4); tail.Close(); c.DrawPath(tail, body);
        c.Restore();
    }
    using (var rays = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateLinearGradient(new SKPoint(0, 70), new SKPoint(0, 400), new[] { new SKColor(255, 255, 255, 30), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp) })
        for (int i = 0; i < 4; i++) { using var rp = new SKPath(); float x = 80 + i * 120 + 20 * MathF.Sin(T * .5f + i); rp.MoveTo(x, 70); rp.LineTo(x + 40, 70); rp.LineTo(x + 100, 420); rp.LineTo(x + 30, 420); rp.Close(); c.DrawPath(rp, rays); }
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 520, 24, white, Fonts.Exo);
    Text(c, "the swarm swims faster with load", 270, 580, 20, soft, Fonts.Label);
}
void NightDrive(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 300, new[] { new SKColor(0x10, 0x04, 0x24), new SKColor(0x6A, 0x10, 0x5A) })) c.DrawRect(10, 70, 520, 230, sky);
    Stars(c, 51, 10, 70, 520, 150);
    using (var city = Fill(new SKColor(0x16, 0x08, 0x28))) for (int i = 0; i < 14; i++) { float x = 10 + i * 38, h = 30 + 70 * Hash(i); c.DrawRect(x, 300 - h, 32, h, city); }
    using (var ground = Fill(new SKColor(0x08, 0x02, 0x10))) c.DrawRect(10, 300, 520, 250, ground);
    float speed = 1 + 5 * cpuL;
    using (var road = Fill(new SKColor(0x1A, 0x10, 0x24))) { using var r = new SKPath(); r.MoveTo(250, 300); r.LineTo(290, 300); r.LineTo(520, 550); r.LineTo(20, 550); r.Close(); c.DrawPath(r, road); }
    using (var edge = Stroke(new SKColor(0xFF, 0x3A, 0xD0), 3)) { edge.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4); c.DrawLine(250, 300, 20, 550, edge); c.DrawLine(290, 300, 520, 550, edge); }
    using (var dash = Fill(new SKColor(0xFF, 0xE0, 0x60)))
        for (int i = 0; i < 8; i++) { float z = ((i / 8f) + T * speed * .15f) % 1, y = 300 + 250 * z * z, w = 2 + 8 * z, h = Math.Min(4 + 26 * z * z, 548 - y); if (h > 0) c.DrawRect(270 - w / 2, y, w, h, dash); }
    using (var poles = Fill(new SKColor(0x4D, 0xE8, 0xFF)))
        for (int i = 0; i < 6; i++) { float z = ((i / 6f) + T * speed * .15f) % 1, y = 300 + 250 * z * z; foreach (int side in new[] { -1, 1 }) { float x = 270 + side * (25 + 260 * z * z); Glow(c, x, y - 40 * z, 30 * z, new SKColor(0x4D, 0xE8, 0xFF), .7f); c.DrawRect(x - 1.5f * z, y - 40 * z, 3 * z + 1, 40 * z, poles); } }
    Text(c, $"{Math.Round(60 + 240 * cpuL)} km/h", 270, 150, 44, white, Fonts.Orbitron, 1, true);
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 190, 22, new SKColor(0xFF, 0x7A, 0xD8), Fonts.Exo);
    Text(c, "drive faster with load", 270, 580, 22, soft, Fonts.Label);
}
void Fireworks(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 550, new[] { new SKColor(0x04, 0x04, 0x14), new SKColor(0x10, 0x08, 0x20) })) c.DrawRect(10, 70, 520, 480, sky);
    using (var city = Fill(new SKColor(0x02, 0x02, 0x06))) for (int i = 0; i < 16; i++) { float x = 10 + i * 33, h = 20 + 60 * Hash(i + 40); c.DrawRect(x, 550 - h, 30, h, city); }
    float rate = .6f + 3 * cpuL; int maxB = 8;
    for (int b = 0; b < maxB; b++)
    {
        float life = 2.2f, start = b / rate, ph = (T - start) % (maxB / rate); if (ph < 0 || ph > life) continue;
        int id = b + (int)((T - start) / (maxB / rate)) * maxB;
        float bx = 80 + Hash(id) * 380, by = 160 + Hash(id + 3) * 160; var col = new[] { new SKColor(0xFF, 0x4D, 0x6A), new SKColor(0xFF, 0xD0, 0x40), new SKColor(0x4D, 0xE8, 0xFF), new SKColor(0xB0, 0x5C, 0xFF), new SKColor(0x40, 0xFF, 0x90) }[(int)(Hash(id + 5) * 5)];
        if (ph < .6f) { float k = ph / .6f; using var tr = Fill(new SKColor(255, 230, 180)); c.DrawCircle(bx, 550 - (550 - by) * k, 2.5f, tr); continue; }
        float e = ph - .6f, fade = 1 - e / (life - .6f);
        using var sp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
        for (int k = 0; k < 40; k++) { float a = k / 40f * MathF.PI * 2, v = 90 + 20 * Hash(id * 7 + k); float x = bx + MathF.Cos(a) * v * e, y = by + MathF.Sin(a) * v * e + 40 * e * e; sp.Color = col.WithAlpha((byte)(255 * fade)); c.DrawCircle(x, y, 2.2f, sp); }
        Glow(c, bx, by, 80, col, .3f * fade);
    }
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 110, 24, white, Fonts.Exo, 1, true);
    Text(c, "more fireworks with more load", 270, 580, 22, soft, Fonts.Label);
}
void Balloons(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 550, new[] { new SKColor(0x6A, 0xB8, 0xF0), new SKColor(0xFF, 0xD8, 0xA8) })) c.DrawRect(10, 70, 520, 480, sky);
    using (var cloud = new SKPaint { IsAntialias = true, Color = new SKColor(255, 255, 255, 180), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8) })
        for (int i = 0; i < 4; i++) { float x = (Hash(i) * 600 + T * 12) % 640 - 50; c.DrawOval(x, 130 + i * 90, 60, 18, cloud); }
    using (var hills = Fill(new SKColor(0x4A, 0x8A, 0x4A))) { using var h = new SKPath(); h.MoveTo(10, 550); h.LineTo(10, 500); h.QuadTo(200, 460, 330, 500); h.QuadTo(430, 470, 530, 495); h.LineTo(530, 550); h.Close(); c.DrawPath(h, hills); }
    foreach (var (cx, temp, load, lab, col) in new[] { (170f, cpuT, cpuL, "CPU", new SKColor(0xFF, 0x5A, 0x40)), (370f, gpuT, gpuL, "GPU", new SKColor(0x40, 0x9C, 0xFF)) })
    {
        float y = 470 - 300 * Clamp01((temp - 30) / 60) + 8 * MathF.Sin(T * 1.3f + cx);
        using (var env = Lin(cx - 60, 0, cx + 60, 0, new[] { Mix(col, SKColors.Black, .2f), Mix(col, SKColors.White, .3f), Mix(col, SKColors.Black, .25f) })) { using var b = new SKPath(); b.MoveTo(cx, y - 120); b.CubicTo(cx + 80, y - 120, cx + 70, y - 30, cx + 22, y); b.LineTo(cx - 22, y); b.CubicTo(cx - 70, y - 30, cx - 80, y - 120, cx, y - 120); c.DrawPath(b, env); }
        using (var stripe = Stroke(new SKColor(255, 255, 255, 120), 3)) { c.DrawLine(cx, y - 120, cx, y, stripe); }
        using (var rope = Stroke(new SKColor(60, 40, 20), 1.5f)) { c.DrawLine(cx - 20, y, cx - 14, y + 26, rope); c.DrawLine(cx + 20, y, cx + 14, y + 26, rope); }
        using (var basket = Fill(new SKColor(0x8A, 0x5A, 0x30))) c.DrawRect(cx - 15, y + 26, 30, 20, basket);
        float flame = 8 + 22 * load * (.7f + .3f * MathF.Sin(T * 20 + cx)); Glow(c, cx, y - 4, 22 + flame, new SKColor(0xFF, 0x90, 0x30), .7f);
        Text(c, $"{lab} {Deg(temp)}", cx, y + 70, 20, new SKColor(0x20, 0x20, 0x30), Fonts.Exo);
    }
    Text(c, "height = temperature, burner = load", 270, 580, 20, soft, Fonts.Label);
}
void Meteors(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 550, new[] { new SKColor(0x02, 0x02, 0x0C), new SKColor(0x0C, 0x10, 0x28) })) c.DrawRect(10, 70, 520, 480, sky);
    Stars(c, 61);
    float rate = 1 + 7 * gpuL; int slots = 12;
    for (int m = 0; m < slots; m++)
    {
        float period = slots / rate, ph = (T + m / rate) % period; if (ph > .9f) continue;
        int id = m + (int)((T + m / rate) / period) * slots; float k = ph / .9f;
        float x0 = 80 + Hash(id) * 500, y0 = 70 + Hash(id + 3) * 150, x = x0 - 300 * k, y = y0 + 180 * k;
        using var tail = new SKPaint { IsAntialias = true, StrokeWidth = 3, StrokeCap = SKStrokeCap.Round, Shader = SKShader.CreateLinearGradient(new SKPoint(x, y), new SKPoint(x + 90, y - 54), new[] { new SKColor(255, 255, 255, (byte)(255 * (1 - k))), new SKColor(120, 180, 255, 0) }, SKShaderTileMode.Clamp) };
        c.DrawLine(x, y, x + 90, y - 54, tail); Glow(c, x, y, 12, new SKColor(200, 220, 255), (1 - k) * .8f);
    }
    using (var mtn = Fill(new SKColor(0x04, 0x04, 0x08))) { using var p = new SKPath(); p.MoveTo(10, 550); p.LineTo(10, 470); p.LineTo(120, 400); p.LineTo(200, 450); p.LineTo(300, 380); p.LineTo(420, 460); p.LineTo(530, 420); p.LineTo(530, 550); p.Close(); c.DrawPath(p, mtn); }
    Text(c, $"GPU {Deg(gpuT)}  {Pc(gpuL)}", 270, 520, 24, white, Fonts.Exo);
    Text(c, "more shooting stars with more load", 270, 580, 20, soft, Fonts.Label);
}
void FlowField(SKCanvas c)
{
    using (var bg = Fill(new SKColor(4, 6, 12))) c.DrawRect(10, 70, 520, 480, bg);
    float speed = .3f + 1.5f * cpuL;
    using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, StrokeCap = SKStrokeCap.Round, BlendMode = SKBlendMode.Plus };
    for (int i = 0; i < 260; i++)
    {
        float x = 10 + Hash(i) * 520, y = 70 + Hash(i + 1) * 480; using var path = new SKPath(); path.MoveTo(x, y);
        float shift = T * speed;
        for (int s2 = 0; s2 < 14; s2++) { float a = MathF.Sin(x * .012f + shift) * 2 + MathF.Cos(y * .011f - shift * .7f) * 2; x += MathF.Cos(a) * 6; y += MathF.Sin(a) * 6; path.LineTo(x, y); }
        p.Color = Mix(TempCol(cpuT), new SKColor(0x4D, 0xC8, 0xFF), Hash(i + 4)).WithAlpha(90); c.DrawPath(path, p);
    }
    Text(c, Deg(cpuT), 270, 320, 80, white, Fonts.Exo, 1, true); Text(c, $"CPU {Pc(cpuL)}   GPU {Deg(gpuT)}", 270, 360, 22, soft, Fonts.Exo);
    Text(c, "the current flows faster with load", 270, 580, 20, soft, Fonts.Label);
}
void Kaleido(SKCanvas c)
{
    using (var bg = Fill(new SKColor(4, 4, 8))) c.DrawRect(10, 70, 520, 480, bg);
    float cx = 270, cy = 300, rot = T * (.1f + .8f * cpuL); var c1 = TempCol(cpuT); var c2 = TempCol(gpuT);
    for (int seg = 0; seg < 12; seg++)
    {
        c.Save(); c.Translate(cx, cy); c.RotateRadians(seg * MathF.PI / 6 + rot); if (seg % 2 == 1) c.Scale(1, -1);
        for (int k = 0; k < 6; k++)
        {
            float d = 40 + k * 32 + 10 * MathF.Sin(T * 1.5f + k), sz = 10 + 12 * MathF.Abs(MathF.Sin(T + k * 1.3f));
            using var pp = new SKPaint { IsAntialias = true, Color = Mix(c1, c2, k / 5f).WithAlpha(190), BlendMode = SKBlendMode.Plus };
            using var tri = new SKPath(); tri.MoveTo(d, 0); tri.LineTo(d + sz, sz * .5f); tri.LineTo(d + sz * .3f, sz * 1.1f); tri.Close(); c.DrawPath(tri, pp);
        }
        c.Restore();
    }
    using (var hub = Rad(cx, cy, 50, new[] { new SKColor(0x18, 0x1A, 0x22), new SKColor(0x08, 0x08, 0x0C) })) c.DrawCircle(cx, cy, 44, hub);
    Text(c, Deg(cpuT), cx, cy + 10, 30, white, Fonts.Exo);
    Text(c, "turns faster with load, colours from temperatures", 270, 580, 19, soft, Fonts.Label);
}
void Lanterns(SKCanvas c)
{
    using (var sky = Lin(0, 70, 0, 550, new[] { new SKColor(0x06, 0x08, 0x20), new SKColor(0x30, 0x14, 0x30) })) c.DrawRect(10, 70, 520, 480, sky);
    Stars(c, 71, 10, 70, 520, 250);
    int n = (int)(6 + 26 * cpuL);
    for (int i = 0; i < n; i++)
    {
        float life = 9 + 4 * Hash(i), k = ((T + Hash(i + 3) * life) % life) / life;
        float x = 40 + Hash(i) * 460 + 20 * MathF.Sin(T * .5f + i), y = 540 - k * 520, sc = .5f + .7f * Hash(i + 7) * (1 - k * .5f);
        var col = Mix(new SKColor(0xFF, 0xB0, 0x40), TempCol(cpuT), .3f);
        Glow(c, x, y, 40 * sc, col, .6f * (1 - k * .6f));
        using var body = new SKPath(); body.MoveTo(x - 9 * sc, y - 14 * sc); body.LineTo(x + 9 * sc, y - 14 * sc); body.LineTo(x + 7 * sc, y + 12 * sc); body.LineTo(x - 7 * sc, y + 12 * sc); body.Close();
        using var bp = Lin(0, y - 14 * sc, 0, y + 12 * sc, new[] { Mix(col, SKColors.White, .5f).WithAlpha((byte)(230 * (1 - k * .5f))), col.WithAlpha((byte)(220 * (1 - k * .5f))) }); c.DrawPath(body, bp);
    }
    using (var water = Lin(0, 480, 0, 550, new[] { new SKColor(0x10, 0x10, 0x28), new SKColor(0x04, 0x04, 0x10) })) c.DrawRect(10, 490, 520, 60, water);
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 110, 24, white, Fonts.Exo, 1, true);
    Text(c, "more lanterns rise with more load", 270, 580, 20, soft, Fonts.Label);
}
void Fountain(SKCanvas c)
{
    using (var bg = Lin(0, 70, 0, 550, new[] { new SKColor(0x08, 0x10, 0x1C), new SKColor(0x04, 0x06, 0x0C) })) c.DrawRect(10, 70, 520, 480, bg);
    using (var basin = Lin(0, 470, 0, 520, Metal)) c.DrawOval(270, 490, 200, 34, basin);
    using (var water = Fill(new SKColor(0x30, 0x70, 0xB0))) c.DrawOval(270, 486, 180, 24, water);
    foreach (var (dx, load, temp) in new[] { (-90f, cpuL, cpuT), (90f, gpuL, gpuT), (0f, (cpuL + gpuL) / 2, (cpuT + gpuT) / 2) })
    {
        var col = Mix(new SKColor(0x80, 0xD0, 0xFF), TempCol(temp), .45f); float h = 80 + 260 * load, x0 = 270 + dx;
        Glow(c, x0, 480, 60, col, .4f);
        using var dp = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus };
        for (int i = 0; i < 60; i++)
        {
            float k = ((T * 1.2f + Hash(i + (int)dx) ) % 1), vx = (Hash(i * 3 + (int)dx) - .5f) * 90;
            float x = x0 + vx * k, y = 480 - (4 * h * k * (1 - k));
            dp.Color = col.WithAlpha((byte)(200 * (1 - k * .5f))); c.DrawCircle(x, y, 2.4f, dp);
        }
    }
    Text(c, $"CPU {Deg(cpuT)}   GPU {Deg(gpuT)}", 270, 110, 24, white, Fonts.Exo);
    Text(c, "jets shoot higher with load", 270, 580, 22, soft, Fonts.Label);
}
bool round5 = args.Contains("--round5");

// ---------------------------------------------------------------- round 6: technical – glass, liquid, light, real hardware
SKColor Coolant(float temp) => Mix(new SKColor(0x2E, 0xC8, 0xFF), TempCol(temp), Clamp01((temp - 40) / 40));
void Flow(SKCanvas c, SKPath path, SKColor col, float width, float speed, float phase0 = 0)
{
    using (var tube = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width + 8, Color = new SKColor(255, 255, 255, 34), StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round }) c.DrawPath(path, tube);
    using (var liq = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width, Color = col.WithAlpha(220), StrokeCap = SKStrokeCap.Round, StrokeJoin = SKStrokeJoin.Round }) c.DrawPath(path, liq);
    using (var glow = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width + 10, Color = col.WithAlpha(70), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 8), BlendMode = SKBlendMode.Plus }) c.DrawPath(path, glow);
    using (var dash = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width * .35f, Color = Mix(col, SKColors.White, .7f).WithAlpha(200), StrokeCap = SKStrokeCap.Round, PathEffect = SKPathEffect.CreateDash(new[] { 10f, 26f }, -(T * speed * 60 + phase0) % 36) }) c.DrawPath(path, dash);
    using (var hl = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(255, 255, 255, 90) }) { c.Save(); c.Translate(-width * .25f, -width * .25f); c.DrawPath(path, hl); c.Restore(); }
}
void Fitting(SKCanvas c, float x, float y, float r = 16) { using (var p = Rad(x - r * .3f, y - r * .3f, r * 1.4f, new[] { new SKColor(240, 242, 248), new SKColor(120, 124, 136), new SKColor(40, 42, 50) })) c.DrawCircle(x, y, r, p); using (var o = Stroke(new SKColor(20, 20, 24), 2)) c.DrawCircle(x, y, r * .55f, o); }
void GpuBackplate(SKCanvas c)
{
    var card = new SKRect(24, 140, 516, 470);
    using (var pcb = Lin(0, card.Top, 0, card.Bottom, new[] { new SKColor(0x26, 0x28, 0x30), new SKColor(0x10, 0x11, 0x16) })) c.DrawRoundRect(card, 16, 16, pcb);
    var glass = new SKRect(44, 160, 496, 450);
    using (var gp = Lin(glass.Left, glass.Top, glass.Right, glass.Bottom, new[] { new SKColor(255, 255, 255, 30), new SKColor(255, 255, 255, 8), new SKColor(255, 255, 255, 22) })) c.DrawRoundRect(glass, 12, 12, gp);
    using var path = new SKPath(); path.MoveTo(70, 190);
    for (int k = 0; k < 5; k++) { float y = 190 + k * 56; path.LineTo(k % 2 == 0 ? 460 : 80, y); if (k < 4) { path.LineTo(k % 2 == 0 ? 460 : 80, y + 56); } }
    path.LineTo(470, 430);
    Flow(c, path, Coolant(gpuT), 18, .6f + 2.4f * gpuL);
    Fitting(c, 70, 190); Fitting(c, 470, 430);
    using (var rgb = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(card.Left, 0), new SKPoint(card.Right, 0), new[] { TempCol(gpuT), Coolant(gpuT), TempCol(gpuT) }, SKShaderTileMode.Clamp) }) c.DrawRoundRect(new SKRect(card.Left + 20, card.Top - 8, card.Right - 20, card.Top - 2), 3, 3, rgb);
    Glow(c, 270, card.Top - 5, 260, TempCol(gpuT), .18f);
    using (var gl = Stroke(new SKColor(255, 255, 255, 70), 2)) c.DrawRoundRect(glass, 12, 12, gl);
    Text(c, $"GPU {Deg(gpuT)}  {Pc(gpuL)}", 270, 110, 26, white, Fonts.Exo, 1, true);
    Text(c, "coolant flows faster with load, colour = temp", 270, 575, 19, soft, Fonts.Label);
}
void PumpImpeller(SKCanvas c)
{
    float cx = 270, cy = 300; var col = Coolant(cpuT);
    using (var ring = Rad(cx - 60, cy - 60, 260, new[] { new SKColor(0xE0, 0xE4, 0xEC), new SKColor(0x6A, 0x6E, 0x7A), new SKColor(0x20, 0x22, 0x28) })) c.DrawCircle(cx, cy, 200, ring);
    using (var rgb = Stroke(TempCol(cpuT), 6)) { rgb.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 6); c.DrawCircle(cx, cy, 186, rgb); }
    using (var liq = Rad(cx, cy, 175, new[] { Mix(col, SKColors.White, .35f), col, Mix(col, SKColors.Black, .5f) })) c.DrawCircle(cx, cy, 176, liq);
    float rot = T * (2 + 22 * cpuL);
    for (int ghost = 3; ghost >= 0; ghost--)
    {
        c.Save(); c.Translate(cx, cy); c.RotateRadians(rot - ghost * .09f * (1 + cpuL * 3));
        using var bp = new SKPaint { IsAntialias = true, Color = new SKColor(250, 250, 255, (byte)(ghost == 0 ? 235 : 55)) };
        for (int b = 0; b < 7; b++) { c.Save(); c.RotateDegrees(b * 360 / 7f); using var blade = new SKPath(); blade.MoveTo(30, -6); blade.CubicTo(80, -30, 120, -10, 150, 20); blade.LineTo(140, 30); blade.CubicTo(110, 5, 75, -5, 30, 8); blade.Close(); c.DrawPath(blade, bp); c.Restore(); }
        c.Restore();
    }
    using (var hub = Rad(cx - 10, cy - 10, 50, new[] { new SKColor(250, 250, 255), new SKColor(120, 124, 136) })) c.DrawCircle(cx, cy, 34, hub);
    using (var bub = Stroke(new SKColor(255, 255, 255, 160), 1.5f)) for (int i = 0; i < 14; i++) { float a = T * 2 + i, r = 40 + (i * 37 % 130); c.DrawCircle(cx + MathF.Cos(a) * r, cy + MathF.Sin(a) * r, 2 + i % 3, bub); }
    using (var glass = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(cx - 170, cy - 170), new SKPoint(cx, cy), new[] { new SKColor(255, 255, 255, 70), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp) }) c.DrawCircle(cx, cy, 176, glass);
    Fitting(c, cx - 150, cy - 150, 20); Fitting(c, cx + 150, cy - 150, 20);
    Text(c, $"{Math.Round(1200 + 3600 * cpuL)} RPM", cx, cy + 6, 26, new SKColor(0x10, 0x18, 0x24), Fonts.Orbitron);
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 545, 24, white, Fonts.Exo);
    Text(c, "pump spins with load, coolant colour = temp", 270, 585, 19, soft, Fonts.Label);
}
void LiquidRam(SKCanvas c)
{
    for (int i = 0; i < 4; i++)
    {
        float x = 70 + i * 110, fill = Clamp01(ram + .08f * MathF.Sin(i * 1.7f));
        using (var pcb = Lin(0, 420, 0, 470, new[] { new SKColor(0x16, 0x30, 0x20), new SKColor(0x0A, 0x18, 0x10) })) c.DrawRect(x, 420, 70, 50, pcb);
        using (var pins = Fill(new SKColor(0xE8, 0xB8, 0x50))) for (int k = 0; k < 9; k++) c.DrawRect(x + 4 + k * 7.4f, 462, 4, 10, pins);
        var g = new SKRect(x - 4, 150, x + 74, 425);
        using (var gp = Fill(new SKColor(255, 255, 255, 22))) c.DrawRoundRect(g, 10, 10, gp);
        float ly = g.Bottom - 10 - (g.Height - 30) * fill; var col = Mix(new SKColor(0xB0, 0x5C, 0xFF), new SKColor(0x4D, 0xC8, 0xFF), i / 3f);
        c.Save(); c.ClipRoundRect(new SKRoundRect(g, 10, 10), antialias: true);
        using (var liq = Lin(0, ly, 0, g.Bottom, new[] { Mix(col, SKColors.White, .3f).WithAlpha(230), col.WithAlpha(220), Mix(col, SKColors.Black, .4f).WithAlpha(230) })) { using var lp = new SKPath(); lp.MoveTo(g.Left, g.Bottom); for (float xx = g.Left; xx <= g.Right; xx += 3) lp.LineTo(xx, ly + 3 * MathF.Sin(xx * .1f + T * 4 + i)); lp.LineTo(g.Right, g.Bottom); lp.Close(); c.DrawPath(lp, liq); }
        using (var bb = Stroke(new SKColor(255, 255, 255, 170), 1.5f)) for (int b = 0; b < 6; b++) { float k = ((T * .5f + Hash(b + i * 10)) % 1); c.DrawCircle(x + 10 + Hash(b + i * 7) * 50, g.Bottom - 10 - k * (g.Bottom - 10 - ly), 2 + 2 * Hash(b), bb); }
        c.Restore();
        using (var rim = Stroke(new SKColor(255, 255, 255, 90), 2)) c.DrawRoundRect(g, 10, 10, rim);
        var bar = new SKRect(x - 4, 128, x + 74, 150);
        using (var lb = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(bar.Left - (T * 80 % 160), 0), new SKPoint(bar.Left - (T * 80 % 160) + 160, 0), new[] { new SKColor(0xFF, 0x4D, 0x6A), new SKColor(0xFF, 0xD0, 0x40), new SKColor(0x40, 0xFF, 0x90), new SKColor(0x4D, 0xC8, 0xFF), new SKColor(0xB0, 0x5C, 0xFF), new SKColor(0xFF, 0x4D, 0x6A) }, null, SKShaderTileMode.Repeat) }) c.DrawRoundRect(bar, 6, 6, lb);
        Glow(c, x + 35, 139, 70, col, .25f);
    }
    Text(c, $"RAM {Pc(ram)}  ·  14.7 / 32 GB", 270, 110, 24, white, Fonts.Exo, 1, true);
    Text(c, "liquid level = memory used, RGB bar on top", 270, 575, 20, soft, Fonts.Label);
}
void GlassRadiator(SKCanvas c)
{
    var rad = new SKRect(40, 200, 500, 420);
    using (var tank = Lin(0, 0, 0, 1, Metal)) { c.DrawRoundRect(new SKRect(20, 190, 60, 430), 8, 8, tank); c.DrawRoundRect(new SKRect(480, 190, 520, 430), 8, 8, tank); }
    using (var fin = Stroke(new SKColor(0x9A, 0xA0, 0xAC, 160), 1.2f)) for (float x = 64; x < 478; x += 5) c.DrawLine(x, 205, x, 415, fin);
    for (int k = 0; k < 6; k++)
    {
        using var p = new SKPath(); float y = 222 + k * 36; p.MoveTo(60, y); p.LineTo(480, y);
        float tIn = cpuT, tOut = cpuT - 12 * gpuL; var col = Coolant(k < 3 ? tIn : tOut);
        Flow(c, p, col, 12, (k % 2 == 0 ? 1 : -1) * (.6f + 2 * cpuL), k * 9);
    }
    Fitting(c, 40, 170, 14); Fitting(c, 500, 450, 14);
    // fan behind: spinning shadow circles
    using (var fanp = new SKPaint { IsAntialias = true, Color = new SKColor(0, 0, 0, 60) }) for (int f = 0; f < 3; f++) { c.Save(); c.Translate(125 + f * 145, 310); c.RotateRadians(T * (3 + 14 * cpuL)); for (int b = 0; b < 7; b++) { c.RotateDegrees(360 / 7f); c.DrawOval(30, 0, 30, 10, fanp); } c.Restore(); }
    if (cpuT > 70) using (var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, Color = TempCol(cpuT).WithAlpha(50), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) }) for (int k = 0; k < 4; k++) { using var w = new SKPath(); for (float x = 60; x < 480; x += 8) { float y = 180 - k * 22 + 6 * MathF.Sin(x * .05f + T * 4 + k); if (x == 60) w.MoveTo(x, y); else w.LineTo(x, y); } c.DrawPath(w, sh); }
    Text(c, $"IN {Deg(cpuT)}   OUT {Deg(cpuT - 12 * gpuL)}", 270, 110, 26, white, Fonts.Exo, 1, true);
    Text(c, $"fans {Math.Round(600 + 1600 * cpuL)} RPM", 270, 470, 22, soft, Fonts.Exo);
    Text(c, "hot coolant in, cooled coolant out", 270, 575, 20, soft, Fonts.Label);
}
void Peltier(SKCanvas c)
{
    float hot = cpuT, cold = cpuT - 40 - 20 * cpuL;
    var hotR = new SKRect(80, 170, 460, 230); var cer = new SKRect(80, 230, 460, 330); var coldR = new SKRect(80, 330, 460, 400);
    using (var cu = Lin(0, hotR.Top, 0, hotR.Bottom, new[] { new SKColor(0xF0, 0xA0, 0x70), new SKColor(0xA0, 0x50, 0x28) })) c.DrawRoundRect(hotR, 6, 6, cu);
    Glow(c, 270, 200, 260, TempCol(hot), .3f + .3f * cpuL);
    using (var ce = Fill(new SKColor(0xEC, 0xEA, 0xE4))) c.DrawRect(cer, ce);
    for (int k = 0; k < 12; k++) { using var pel = Fill(k % 2 == 0 ? new SKColor(0x40, 0x48, 0x58) : new SKColor(0x58, 0x40, 0x40)); c.DrawRect(96 + k * 30, 244, 18, 72, pel); }
    using (var al = Lin(0, coldR.Top, 0, coldR.Bottom, new[] { new SKColor(0xC8, 0xD4, 0xE4), new SKColor(0x70, 0x80, 0x98) })) c.DrawRoundRect(coldR, 6, 6, al);
    // frost growing on the cold side
    using var fr = Stroke(new SKColor(255, 255, 255, 200), 1.4f);
    int crystals = (int)(10 + 50 * cpuL);
    for (int i = 0; i < crystals; i++) { float x = 90 + Hash(i) * 360, y = 400 + Hash(i + 3) * 30, sz = 4 + 10 * Hash(i + 7) * Clamp01(T * .3f % 3); for (int a = 0; a < 6; a++) { float an = a * MathF.PI / 3; c.DrawLine(x, y, x + MathF.Cos(an) * sz, y + MathF.Sin(an) * sz, fr); } }
    Glow(c, 270, 420, 240, new SKColor(0x8A, 0xD8, 0xFF), .25f + .25f * cpuL);
    // heat shimmer above
    using (var sh = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 6, Color = TempCol(hot).WithAlpha(70), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5) })
        for (int k = 0; k < 3; k++) { using var w = new SKPath(); for (float x = 90; x < 450; x += 8) { float y = 150 - k * 20 + 6 * MathF.Sin(x * .05f + T * 4 + k); if (x == 90) w.MoveTo(x, y); else w.LineTo(x, y); } c.DrawPath(w, sh); }
    Text(c, $"HOT {Deg(hot)}", 270, 210, 28, new SKColor(0x40, 0x18, 0x08), Fonts.Orbitron);
    Text(c, $"COLD {Deg(cold)}", 270, 375, 28, new SKColor(0x18, 0x28, 0x40), Fonts.Orbitron);
    Text(c, $"difference {Math.Round(hot - cold)} K   CPU {Pc(cpuL)}", 270, 480, 24, white, Fonts.Exo);
    Text(c, "thermoelectric plate: frost grows with load", 270, 575, 20, soft, Fonts.Label);
}
void HeatpipeTower(SKCanvas c)
{
    using (var fins = Fill(new SKColor(0xB8, 0xC0, 0xCC, 200))) for (int k = 0; k < 26; k++) c.DrawRect(120, 140 + k * 12, 300, 4, fins);
    using (var fan = Rad(270, 290, 170, new[] { new SKColor(0x30, 0x32, 0x3A, 120), new SKColor(0x10, 0x10, 0x14, 0) })) c.DrawCircle(270, 290, 150, fan);
    var col = TempCol(cpuT);
    for (int k = 0; k < 4; k++)
    {
        float x = 165 + k * 70;
        var pipe = new SKRect(x - 11, 120, x + 11, 470);
        using (var cu = Lin(pipe.Left, 0, pipe.Right, 0, new[] { new SKColor(0xA0, 0x50, 0x28), new SKColor(0xF0, 0xA8, 0x78), new SKColor(0x90, 0x48, 0x20) })) c.DrawRoundRect(pipe, 11, 11, cu);
        var win = new SKRect(x - 7, 150, x + 7, 440);
        using (var wg = Fill(new SKColor(10, 12, 18, 220))) c.DrawRoundRect(win, 7, 7, wg);
        c.Save(); c.ClipRoundRect(new SKRoundRect(win, 7, 7), antialias: true);
        using (var vap = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus })
            for (int b = 0; b < 12; b++) { float kk = ((T * (.3f + 1.4f * cpuL) + Hash(b + k * 20)) % 1); vap.Color = Mix(col, SKColors.White, .3f).WithAlpha((byte)(200 * (1 - kk))); c.DrawCircle(x, 440 - kk * 290, 3 + 2 * Hash(b + 3), vap); }
        using (var drip = Fill(new SKColor(0x6A, 0xC8, 0xFF, 160))) for (int b = 0; b < 4; b++) { float kk = ((T * .5f + Hash(b + k * 9 + 50)) % 1); c.DrawCircle(x + 4, 150 + kk * 290, 1.8f, drip); }
        c.Restore();
    }
    using (var base0 = Lin(0, 460, 0, 500, new[] { new SKColor(0xF0, 0xA8, 0x78), new SKColor(0x80, 0x40, 0x18) })) c.DrawRoundRect(new SKRect(130, 462, 410, 500), 8, 8, base0);
    Glow(c, 270, 480, 200, col, .3f + .3f * cpuL);
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 105, 26, white, Fonts.Exo, 1, true);
    Text(c, "vapour rises in the heat pipes, faster with load", 270, 575, 19, soft, Fonts.Label);
}
void Ln2Pot(SKCanvas c)
{
    var pot = new SKRect(180, 200, 360, 470);
    using (var fog = new SKPaint { IsAntialias = true, MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 18) })
        for (int i = 0; i < (int)(10 + 40 * cpuL); i++)
        {
            float life = 3 + 2 * Hash(i), k = ((T + Hash(i + 3) * life) % life) / life; int side = i % 2 == 0 ? -1 : 1;
            float x = 270 + side * (60 + 120 * k + 20 * Hash(i)), y = 200 + 300 * k * k - 20 * (1 - k);
            fog.Color = new SKColor(220, 235, 255, (byte)(110 * (1 - k))); c.DrawCircle(x, y, 20 + 40 * k, fog);
        }
    using (var cu = Lin(pot.Left, 0, pot.Right, 0, new[] { new SKColor(0x90, 0x48, 0x20), new SKColor(0xF8, 0xB8, 0x88), new SKColor(0xC0, 0x70, 0x40), new SKColor(0x70, 0x34, 0x14) }, new[] { 0, .3f, .7f, 1 })) c.DrawRoundRect(pot, 10, 10, cu);
    using (var frost = Fill(new SKColor(240, 248, 255, (byte)(60 + 120 * cpuL)))) for (int i = 0; i < 80; i++) c.DrawCircle(pot.Left + Hash(i) * pot.Width, pot.Top + 20 + Hash(i + 5) * (pot.Height - 20), 1 + 2 * Hash(i + 9), frost);
    using (var top = Rad(270, 200, 90, new[] { new SKColor(0xD8, 0xEC, 0xFF), new SKColor(0x6A, 0x8A, 0xB0) })) c.DrawOval(270, 202, 88, 18, top);
    using (var boil = Stroke(new SKColor(255, 255, 255, 200), 1.5f)) for (int i = 0; i < (int)(6 + 20 * cpuL); i++) { float x = 200 + Hash(i) * 140, ph = (T * 4 + Hash(i + 2) * 6) % 1; c.DrawCircle(x, 202 - 6 * ph, 2 + 5 * ph, boil); }
    using (var ins = Fill(new SKColor(0x20, 0x20, 0x26))) c.DrawRect(150, 470, 240, 30, ins);
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 115, 26, white, Fonts.Exo, 1, true);
    Text(c, "overclocking pot: the nitrogen boils harder with load", 270, 575, 18, soft, Fonts.Label);
}
void FiberBundle(SKCanvas c)
{
    using (var tube = Lin(0, 260, 0, 340, new[] { new SKColor(255, 255, 255, 40), new SKColor(255, 255, 255, 10), new SKColor(255, 255, 255, 30) })) c.DrawRoundRect(new SKRect(150, 262, 390, 338), 38, 38, tube);
    var paths = new List<(SKPath P, SKColor C, bool Down)>();
    for (int k = 0; k < 16; k++)
    {
        var p = new SKPath(); float yl = 130 + k * 24, yr = 130 + ((k * 7) % 16) * 24, ym = 280 + k * 2.6f;
        p.MoveTo(40, yl); p.CubicTo(110, yl, 120, ym, 160, ym); p.LineTo(380, ym); p.CubicTo(420, ym, 430, yr, 500, yr);
        bool down = k % 3 != 0; paths.Add((p, down ? new SKColor(0x40, 0xFF, 0x90) : new SKColor(0xFF, 0x5C, 0xC8), down));
    }
    foreach (var (p, col, down) in paths)
    {
        using (var f = Stroke(new SKColor(255, 255, 255, 40), 2)) c.DrawPath(p, f);
        float speed = down ? .5f + 2.5f * gpuL : .3f + 1.2f * cpuL;
        using var m = new SKPathMeasure(p, false);
        for (int pulse = 0; pulse < 3; pulse++)
        {
            float k = ((T * speed * .3f + pulse / 3f + Hash(paths.IndexOf((p, col, down)))) % 1); if (!down) k = 1 - k;
            m.GetPosition(m.Length * k, out var pos); Glow(c, pos.X, pos.Y, 14, col, .9f); using var dp = Fill(SKColors.White); c.DrawCircle(pos, 2.2f, dp);
        }
    }
    foreach (var (p, _, _) in paths) p.Dispose();
    using (var ring = Lin(0, 0, 1, 0, Metal)) { c.DrawRoundRect(new SKRect(140, 255, 160, 345), 6, 6, ring); c.DrawRoundRect(new SKRect(380, 255, 400, 345), 6, 6, ring); }
    Text(c, "DOWN 48.2 MB/s", 150, 500, 24, new SKColor(0x40, 0xFF, 0x90), Fonts.Exo); Text(c, "UP 3.1 MB/s", 400, 500, 24, new SKColor(0xFF, 0x5C, 0xC8), Fonts.Exo);
    Text(c, "light pulses = network traffic", 270, 575, 20, soft, Fonts.Label);
}
void CpuDie(SKCanvas c)
{
    using (var sub = Lin(0, 120, 0, 500, new[] { new SKColor(0x1A, 0x4A, 0x2A), new SKColor(0x0C, 0x28, 0x16) })) c.DrawRoundRect(new SKRect(60, 110, 480, 510), 14, 14, sub);
    using (var smd = Fill(new SKColor(0xC8, 0xA0, 0x50))) for (int i = 0; i < 30; i++) c.DrawRect(80 + (i % 15) * 26, i < 15 ? 125 : 485, 12, 6, smd);
    var die = new SKRect(130, 160, 410, 460);
    using (var dp = Lin(die.Left, die.Top, die.Right, die.Bottom, new[] { new SKColor(0x30, 0x34, 0x44), new SKColor(0x16, 0x18, 0x22) })) c.DrawRect(die, dp);
    for (int k = 0; k < 8; k++)
    {
        float load = Clamp01(cpuL + .35f * MathF.Sin(T * (1.2f + k * .37f) + k * 2)); var col = TempCol(40 + 50 * load);
        var core = new SKRect(145 + (k % 4) * 64, k < 4 ? 175 : 340, 145 + (k % 4) * 64 + 54, (k < 4 ? 175 : 340) + 105);
        using (var cp = Fill(col.WithAlpha((byte)(60 + 170 * load)))) c.DrawRect(core, cp);
        using (var grid = Stroke(new SKColor(0, 0, 0, 80), 1)) { for (float x = core.Left; x < core.Right; x += 6) c.DrawLine(x, core.Top, x, core.Bottom, grid); for (float y = core.Top; y < core.Bottom; y += 6) c.DrawLine(core.Left, y, core.Right, y, grid); }
        Glow(c, core.MidX, core.MidY, 50, col, .3f * load);
        Text(c, $"{Math.Round(load * 100)}", core.MidX, core.MidY + 7, 18, new SKColor(255, 255, 255, 230), Fonts.Exo);
    }
    using (var cache = Lin(140, 290, 400, 330, new[] { new SKColor(0x6A, 0x5C, 0xFF, 120), new SKColor(0x4D, 0xC8, 0xFF, 120) })) c.DrawRect(140, 290, 260, 40, cache);
    Text(c, "L3 CACHE", 270, 316, 16, white, Fonts.Orbitron);
    using (var glass = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(die.Left, die.Top), new SKPoint(die.MidX, die.MidY), new[] { new SKColor(255, 255, 255, 50), new SKColor(255, 255, 255, 0) }, SKShaderTileMode.Clamp) }) c.DrawRect(die, glass);
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 95, 24, white, Fonts.Exo, 1, true);
    Text(c, "every core glows with its own load", 270, 575, 20, soft, Fonts.Label);
}
void LiquidFans(SKCanvas c)
{
    for (int f = 0; f < 3; f++)
    {
        float cx = 270, cy = 165 + f * 140, r = 62; float load = f == 0 ? cpuL : f == 1 ? gpuL : (cpuL + gpuL) / 2; float temp = f == 0 ? cpuT : f == 1 ? gpuT : (cpuT + gpuT) / 2;
        using (var frame = Fill(new SKColor(0x1A, 0x1C, 0x22))) c.DrawRoundRect(new SKRect(cx - 200, cy - 68, cx + 200, cy + 68), 14, 14, frame);
        // liquid channel ring in the frame
        using (var ch = Stroke(new SKColor(255, 255, 255, 40), 16)) c.DrawCircle(cx, cy, r + 2, ch);
        var col = Coolant(temp);
        using (var liq = Stroke(col.WithAlpha(210), 10)) c.DrawCircle(cx, cy, r + 2, liq);
        using (var dash = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 4, Color = Mix(col, SKColors.White, .7f), PathEffect = SKPathEffect.CreateDash(new[] { 8f, 20f }, -(T * 80 * (.5f + load)) % 28) }) c.DrawCircle(cx, cy, r + 2, dash);
        Glow(c, cx, cy, r + 40, TempCol(temp), .25f);
        float rot = T * (2 + 18 * load);
        for (int g = 2; g >= 0; g--)
        {
            c.Save(); c.Translate(cx, cy); c.RotateRadians(rot - g * .1f * (1 + 3 * load));
            using var bp = new SKPaint { IsAntialias = true, Color = new SKColor(220, 225, 235, (byte)(g == 0 ? 220 : 50)) };
            for (int b = 0; b < 9; b++) { c.RotateDegrees(40); using var blade = new SKPath(); blade.MoveTo(12, -4); blade.QuadTo(40, -18, 54, 0); blade.QuadTo(36, 6, 12, 6); blade.Close(); c.DrawPath(blade, bp); }
            c.Restore();
        }
        using (var hub = Rad(cx - 4, cy - 4, 18, new[] { new SKColor(0x40, 0x44, 0x50), new SKColor(0x10, 0x10, 0x14) })) c.DrawCircle(cx, cy, 14, hub);
        string lab = f == 0 ? "CPU" : f == 1 ? "GPU" : "CASE";
        Text(c, lab, cx - 150, cy - 4, 22, TempCol(temp), Fonts.Orbitron); Text(c, Deg(temp), cx - 150, cy + 24, 22, white, Fonts.Exo);
        Text(c, $"{Math.Round(500 + 1700 * load)}", cx + 150, cy - 4, 22, white, Fonts.Exo); Text(c, "RPM", cx + 150, cy + 20, 14, soft, Fonts.Orbitron);
    }
    Text(c, "fans with a coolant ring, speed = load", 270, 590, 20, soft, Fonts.Label);
}
bool round6 = args.Contains("--round6");

// ---------------------------------------------------------------- round 7: more technical hardware
void GlassBoard(SKCanvas c)
{
    var pcb = new SKRect(40, 110, 500, 520);
    using (var g = Lin(pcb.Left, pcb.Top, pcb.Right, pcb.Bottom, new[] { new SKColor(255, 255, 255, 26), new SKColor(255, 255, 255, 8) })) c.DrawRoundRect(pcb, 12, 12, g);
    using (var rim = Stroke(new SKColor(255, 255, 255, 70), 2)) c.DrawRoundRect(pcb, 12, 12, rim);
    // socket, slots, VRM
    var sock = new SKRect(180, 160, 320, 300); using (var sp = Fill(new SKColor(0x30, 0x32, 0x3A))) c.DrawRoundRect(sock, 8, 8, sp);
    Glow(c, sock.MidX, sock.MidY, 120, TempCol(cpuT), .35f + .3f * cpuL);
    using (var vrm = Lin(0, 0, 1, 0, Metal)) { c.DrawRoundRect(new SKRect(110, 150, 160, 310), 6, 6, vrm); c.DrawRoundRect(new SKRect(180, 125, 320, 150), 6, 6, vrm); }
    using (var dimm = Fill(new SKColor(0x8A, 0x5C, 0xFF, 150))) for (int k = 0; k < 4; k++) c.DrawRect(350 + k * 26, 150, 12, 170, dimm);
    using (var pcie = Fill(new SKColor(0x40, 0x42, 0x4A))) { c.DrawRect(90, 360, 360, 18, pcie); c.DrawRect(90, 430, 360, 18, pcie); }
    using (var m2 = Fill(new SKColor(0x2E, 0xE6, 0xA6, 140))) { c.DrawRect(110, 396, 200, 14, m2); c.DrawRect(110, 466, 200, 14, m2); }
    // traces with data pulses
    var traces = new[] { (new SKPoint(320, 230), new SKPoint(350, 230)), (new SKPoint(250, 300), new SKPoint(250, 360)), (new SKPoint(180, 230), new SKPoint(160, 230)), (new SKPoint(210, 300), new SKPoint(210, 396)), (new SKPoint(290, 300), new SKPoint(290, 466)) };
    foreach (var (a, b) in traces)
    {
        using (var tr = Stroke(new SKColor(0xE8, 0xB8, 0x50, 140), 3)) c.DrawLine(a, b, tr);
        for (int k = 0; k < 2; k++) { float f = ((T * (.5f + 1.5f * cpuL) + k * .5f) % 1); var pt = new SKPoint(a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f); Glow(c, pt.X, pt.Y, 12, cyan, .9f); }
    }
    Text(c, Deg(cpuT), sock.MidX, sock.MidY + 10, 34, white, Fonts.Exo, 1, true);
    Text(c, $"CPU {Pc(cpuL)}   GPU {Deg(gpuT)}   RAM {Pc(ram)}", 270, 95, 22, white, Fonts.Exo);
    Text(c, "see-through mainboard, data runs along the traces", 270, 580, 19, soft, Fonts.Label);
}
void InlineFlow(SKCanvas c)
{
    var col = Coolant(cpuT);
    using var pipe = new SKPath(); pipe.MoveTo(20, 330); pipe.LineTo(520, 330);
    Flow(c, pipe, col, 40, .6f + 2.5f * cpuL);
    var body = new SKRect(170, 200, 370, 420);
    using (var g = Fill(new SKColor(255, 255, 255, 26))) c.DrawRoundRect(body, 30, 30, g);
    using (var liq = Rad(270, 310, 120, new[] { Mix(col, SKColors.White, .3f).WithAlpha(200), col.WithAlpha(150) })) c.DrawCircle(270, 310, 92, liq);
    c.Save(); c.Translate(270, 310); c.RotateRadians(T * (1 + 14 * cpuL));
    using (var pw = Fill(new SKColor(255, 255, 255, 230))) for (int k = 0; k < 6; k++) { c.RotateDegrees(60); c.DrawRoundRect(new SKRect(-6, -84, 6, -20), 4, 4, pw); }
    c.Restore();
    using (var hub = Rad(266, 306, 20, new[] { new SKColor(250, 250, 255), new SKColor(110, 114, 126) })) c.DrawCircle(270, 310, 16, hub);
    using (var rim = Stroke(new SKColor(255, 255, 255, 110), 3)) c.DrawRoundRect(body, 30, 30, rim);
    var lcd = new SKRect(190, 130, 350, 190);
    using (var l = Fill(new SKColor(0x08, 0x14, 0x10))) c.DrawRoundRect(lcd, 8, 8, l);
    Text(c, $"{Deg(cpuT)}  {(80 + 220 * cpuL):0} L/h", 270, 170, 24, new SKColor(0x6A, 0xFF, 0x8A), Fonts.Orbitron, 1, true);
    Fitting(c, 170, 330, 26); Fitting(c, 370, 330, 26);
    Text(c, "inline sensor: paddle wheel spins with flow", 270, 575, 20, soft, Fonts.Label);
}
void ThermalCam(SKCanvas c)
{
    var view = new SKRect(30, 110, 510, 470);
    using (var bg = Fill(new SKColor(0x10, 0x04, 0x30))) c.DrawRoundRect(view, 10, 10, bg);
    c.Save(); c.ClipRoundRect(new SKRoundRect(view, 10, 10), antialias: true);
    void Hot(float x, float y, float r, float k)
    {
        var stops = new[] { new SKColor(255, 255, 230), new SKColor(255, 220, 60), new SKColor(255, 90, 20), new SKColor(200, 20, 120), new SKColor(60, 10, 140, 0) };
        using var p = new SKPaint { IsAntialias = true, BlendMode = SKBlendMode.Plus, Shader = SKShader.CreateRadialGradient(new SKPoint(x, y), r * (.5f + k), stops.Select(s2 => s2.WithAlpha((byte)(s2.Alpha * Clamp01(.3f + k)))).ToArray(), new[] { 0, .2f, .45f, .75f, 1 }, SKShaderTileMode.Clamp) };
        c.DrawCircle(x, y, r * (.5f + k), p);
    }
    Hot(180, 220, 130, (cpuT - 30) / 60 + .05f * MathF.Sin(T * 3)); Hot(330, 380, 160, (gpuT - 30) / 60 + .05f * MathF.Sin(T * 2.3f)); Hot(420, 200, 60, .3f); Hot(110, 400, 50, .25f);
    using (var outline = Stroke(new SKColor(255, 255, 255, 50), 1.5f)) { c.DrawRect(130, 170, 100, 100, outline); c.DrawRect(220, 330, 220, 100, outline); c.DrawRect(390, 150, 60, 120, outline); }
    c.Restore();
    using (var cross = Stroke(SKColors.White, 2)) { c.DrawLine(170, 220, 190, 220, cross); c.DrawLine(180, 210, 180, 230, cross); }
    Text(c, $"{cpuT:0.0}°C", 180, 200, 20, SKColors.White, Fonts.Exo);
    using (var scale = new SKPaint { Shader = SKShader.CreateLinearGradient(new SKPoint(60, 0), new SKPoint(480, 0), new[] { new SKColor(60, 10, 140), new SKColor(200, 20, 120), new SKColor(255, 90, 20), new SKColor(255, 220, 60), new SKColor(255, 255, 230) }, SKShaderTileMode.Clamp) }) c.DrawRect(60, 490, 420, 12, scale);
    Text(c, "25°", 60, 525, 16, soft, Fonts.Exo); Text(c, "95°", 480, 525, 16, soft, Fonts.Exo);
    Text(c, $"CPU {Deg(cpuT)}   GPU {Deg(gpuT)}", 270, 95, 22, white, Fonts.Exo);
    Text(c, "thermal camera view of your parts", 270, 580, 20, soft, Fonts.Label);
}
void VaporChamber(SKCanvas c)
{
    var ch = new SKRect(50, 160, 490, 440);
    using (var cu = Lin(0, ch.Top, 0, ch.Bottom, new[] { new SKColor(0xC0, 0x70, 0x40), new SKColor(0x70, 0x34, 0x14) })) c.DrawRoundRect(new SKRect(ch.Left - 10, ch.Top - 10, ch.Right + 10, ch.Bottom + 10), 20, 20, cu);
    using (var g = Fill(new SKColor(0x10, 0x14, 0x1C))) c.DrawRoundRect(ch, 14, 14, g);
    c.Save(); c.ClipRoundRect(new SKRoundRect(ch, 14, 14), antialias: true);
    var hot = TempCol(cpuT); float spread = 80 + 200 * cpuL;
    for (int ring = 0; ring < 5; ring++) { float k = ((T * (.3f + cpuL) + ring / 5f) % 1); using var rp = Stroke(Mix(hot, new SKColor(0x8A, 0xD8, 0xFF), k).WithAlpha((byte)(160 * (1 - k))), 4); rp.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3); c.DrawOval(270, 300, spread * k + 10, (spread * k + 10) * .6f, rp); }
    Glow(c, 270, 300, 90, hot, .7f);
    using (var wick = Stroke(new SKColor(0x6A, 0xC8, 0xFF, 120), 2)) for (int k = 0; k < 12; k++) { float a = k * MathF.PI / 6; float r1 = 200 - ((T * 60 + k * 20) % 140); c.DrawCircle(270 + MathF.Cos(a) * r1, 300 + MathF.Sin(a) * r1 * .6f, 2.5f, wick); }
    using (var pillars = Fill(new SKColor(0x90, 0x50, 0x28))) for (int i = 0; i < 6; i++) for (int j = 0; j < 3; j++) c.DrawCircle(110 + i * 64, 210 + j * 90, 5, pillars);
    c.Restore();
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 120, 26, white, Fonts.Exo, 1, true);
    Text(c, "vapour spreads from the hot spot, water returns", 270, 575, 19, soft, Fonts.Label);
}
void CapacitorBank(SKCanvas c)
{
    float watts = 80 + 520 * (cpuL * .4f + gpuL * .6f);
    for (int k = 0; k < 6; k++)
    {
        float x = 80 + k * 76, charge = Clamp01(watts / 600 * (1.1f - k * .05f) + .05f * MathF.Sin(T * 3 + k));
        var cap = new SKRect(x - 28, 180, x + 28, 440);
        using (var gl = Fill(new SKColor(255, 255, 255, 22))) c.DrawRoundRect(cap, 14, 14, gl);
        var col = Mix(new SKColor(0x4D, 0xC8, 0xFF), new SKColor(0xFF, 0xD0, 0x40), charge);
        float top = cap.Bottom - 12 - (cap.Height - 30) * charge;
        using (var e = Lin(0, top, 0, cap.Bottom, new[] { Mix(col, SKColors.White, .5f), col })) { c.Save(); c.ClipRoundRect(new SKRoundRect(cap, 14, 14), antialias: true); c.DrawRect(cap.Left, top, cap.Width, cap.Bottom - top, e); c.Restore(); }
        Glow(c, x, top, 50, col, .4f * charge);
        using (var foil = Stroke(new SKColor(255, 255, 255, 40), 1)) for (int i = 0; i < 8; i++) c.DrawLine(cap.Left + 6, 200 + i * 30, cap.Right - 6, 200 + i * 30, foil);
        using (var capTop = Lin(0, 0, 1, 0, Metal)) c.DrawRoundRect(new SKRect(x - 30, 165, x + 30, 185), 6, 6, capTop);
        using (var leg = Stroke(new SKColor(0xC8, 0xCC, 0xD6), 3)) { c.DrawLine(x - 10, 440, x - 10, 470, leg); c.DrawLine(x + 10, 440, x + 10, 470, leg); }
        using (var rim = Stroke(new SKColor(255, 255, 255, 90), 2)) c.DrawRoundRect(cap, 14, 14, rim);
    }
    if (watts > 450) { int seed = (int)(T * 15); using var arc = Stroke(new SKColor(200, 230, 255, 220), 2); using var path = new SKPath(); path.MoveTo(80, 165); for (int i = 1; i < 12; i++) path.LineTo(80 + i * 38, 150 + (Hash(seed + i) - .5f) * 30); c.DrawPath(path, arc); }
    Text(c, $"{Math.Round(watts)} W", 270, 120, 44, white, Fonts.Orbitron, 1, true);
    Text(c, "glass capacitors charge with the power draw", 270, 575, 19, soft, Fonts.Label);
}
void GpuHbm(SKCanvas c)
{
    using (var sub = Fill(new SKColor(0x18, 0x3A, 0x24))) c.DrawRoundRect(new SKRect(50, 140, 490, 470), 14, 14, sub);
    var core = new SKRect(170, 200, 370, 410); var col = TempCol(gpuT);
    using (var cp = Lin(core.Left, core.Top, core.Right, core.Bottom, new[] { new SKColor(0x30, 0x34, 0x44), new SKColor(0x18, 0x1A, 0x24) })) c.DrawRect(core, cp);
    for (int i = 0; i < 8; i++) for (int j = 0; j < 8; j++)
    {
        float v = Clamp01(gpuL + .3f * MathF.Sin(T * 2 + i * .7f + j * 1.3f)); using var sm = Fill(col.WithAlpha((byte)(40 + 200 * v))); c.DrawRect(core.Left + 8 + i * 23.5f, core.Top + 8 + j * 24.5f, 19, 20, sm);
    }
    Glow(c, core.MidX, core.MidY, 160, col, .3f + .3f * gpuL);
    float vram = .55f + .3f * MathF.Sin(T * .4f);
    foreach (float x in new[] { 85f, 395f }) for (int s2 = 0; s2 < 2; s2++)
    {
        var st = new SKRect(x, 200 + s2 * 110, x + 60, 300 + s2 * 110);
        using (var sb = Fill(new SKColor(0x26, 0x28, 0x30))) c.DrawRect(st, sb);
        int layers = 8, lit = (int)(layers * vram);
        for (int l = 0; l < layers; l++) { using var lp = Fill(l < lit ? new SKColor(0xB0, 0x5C, 0xFF, 220) : new SKColor(0x40, 0x34, 0x60, 120)); c.DrawRect(st.Left + 4, st.Bottom - 6 - (l + 1) * 11.5f, 52, 9, lp); }
    }
    Text(c, $"GPU {Deg(gpuT)}  {Pc(gpuL)}", 270, 110, 26, white, Fonts.Exo, 1, true);
    Text(c, $"VRAM {Pc(vram)}", 270, 450, 20, new SKColor(0xB0, 0x5C, 0xFF), Fonts.Exo);
    Text(c, "GPU core glows with load, memory stacks fill with VRAM", 270, 575, 18, soft, Fonts.Label);
}
void Chiller(SKCanvas c)
{
    var box = new SKRect(60, 140, 480, 480);
    using (var b = Lin(0, box.Top, 0, box.Bottom, new[] { new SKColor(0xE8, 0xEA, 0xEE), new SKColor(0xA8, 0xAC, 0xB4) })) c.DrawRoundRect(box, 16, 16, b);
    var win = new SKRect(90, 200, 330, 450);
    using (var w = Fill(new SKColor(0x10, 0x16, 0x20))) c.DrawRoundRect(win, 10, 10, w);
    c.Save(); c.ClipRoundRect(new SKRoundRect(win, 10, 10), antialias: true);
    using var coil = Stroke(new SKColor(0xC8, 0xD8, 0xE8), 8);
    using var path = new SKPath(); path.MoveTo(110, 220); for (int k = 0; k < 6; k++) { float y = 220 + k * 36; path.LineTo(310, y); path.LineTo(310, y + 18); path.LineTo(110, y + 18); path.LineTo(110, y + 36); }
    c.DrawPath(path, coil);
    using (var frost = Fill(new SKColor(255, 255, 255, (byte)(80 + 140 * cpuL)))) for (int i = 0; i < 140; i++) c.DrawCircle(110 + Hash(i) * 200, 220 + Hash(i + 3) * 220, 1 + 2 * Hash(i + 5), frost);
    Glow(c, 210, 330, 160, new SKColor(0x8A, 0xD8, 0xFF), .25f + .25f * cpuL);
    c.Restore();
    var lcd = new SKRect(350, 200, 460, 260); using (var l = Fill(new SKColor(0x06, 0x10, 0x14))) c.DrawRoundRect(lcd, 6, 6, l);
    float water = 30 - 18 * cpuL + 2 * MathF.Sin(T);
    Text(c, $"{water:0.0}°", 405, 240, 26, new SKColor(0x4D, 0xE8, 0xFF), Fonts.Orbitron, 1, true);
    using (var grill = Stroke(new SKColor(0x60, 0x64, 0x70), 3)) for (int k = 0; k < 8; k++) c.DrawLine(350, 290 + k * 18, 460, 290 + k * 18, grill);
    Fitting(c, 380, 470, 14); Fitting(c, 430, 470, 14);
    Text(c, $"CPU {Deg(cpuT)}  {Pc(cpuL)}", 270, 115, 26, white, Fonts.Exo, 1, true);
    Text(c, "water chiller: the coil frosts up under load", 270, 575, 19, soft, Fonts.Label);
}
void VrmPhases(SKCanvas c)
{
    float amps = 20 + 180 * cpuL;
    for (int k = 0; k < 8; k++)
    {
        float x = 70 + k * 56; bool on = (k + (int)(T * 8)) % 8 < 2 + 6 * cpuL;
        using (var choke = Lin(x - 22, 0, x + 22, 0, new[] { new SKColor(0x30, 0x32, 0x38), new SKColor(0x70, 0x74, 0x80), new SKColor(0x26, 0x28, 0x2E) })) c.DrawRoundRect(new SKRect(x - 22, 210, x + 22, 260), 6, 6, choke);
        Text(c, "R22", x, 240, 12, new SKColor(200, 200, 210), Fonts.Exo);
        var mos = new SKRect(x - 16, 280, x + 16, 312);
        using (var m = Fill(on ? TempCol(cpuT) : new SKColor(0x22, 0x24, 0x2A))) c.DrawRect(mos, m);
        if (on) Glow(c, x, 296, 34, TempCol(cpuT), .6f);
        using (var tr = Stroke(new SKColor(0xE8, 0xB8, 0x50, 140), 4)) c.DrawLine(x, 312, x, 380, tr);
        if (on) { float f = (T * 3 + k * .2f) % 1; Glow(c, x, 312 + 68 * f, 10, cyan, .9f); }
    }
    using (var bus = Stroke(new SKColor(0xE8, 0xB8, 0x50, 200), 8)) c.DrawLine(60, 384, 480, 384, bus);
    using (var sock = Fill(new SKColor(0x30, 0x32, 0x3A))) c.DrawRoundRect(new SKRect(190, 400, 350, 480), 10, 10, sock);
    Text(c, Deg(cpuT), 270, 452, 30, TempCol(cpuT), Fonts.Exo, 1, true);
    Text(c, $"{Math.Round(amps)} A   {Math.Round(amps * 1.25f)} W", 270, 140, 34, white, Fonts.Orbitron, 1, true);
    Text(c, "power phases light up as the CPU draws current", 270, 575, 19, soft, Fonts.Label);
}
void PovFan(SKCanvas c)
{
    float cx = 270, cy = 300, R = 190;
    using (var frame = Fill(new SKColor(0x14, 0x15, 0x1A))) c.DrawRoundRect(new SKRect(cx - 220, cy - 220, cx + 220, cy + 220), 30, 30, frame);
    using (var disk = Fill(new SKColor(0x04, 0x04, 0x08))) c.DrawCircle(cx, cy, R, disk);
    // persistence of vision: the spinning LED blade paints the text
    var col = TempCol(cpuT);
    using (var rec = new SKPaint { IsAntialias = true, Typeface = Fonts.Orbitron, TextSize = 96, TextAlign = SKTextAlign.Center, Color = col.WithAlpha(230), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) }) c.DrawText(Deg(cpuT), cx, cy + 34, rec);
    using (var sub = new SKPaint { IsAntialias = true, Typeface = Fonts.Orbitron, TextSize = 26, TextAlign = SKTextAlign.Center, Color = new SKColor(0x4D, 0xC8, 0xFF, 220) }) { c.DrawText("CPU", cx, cy - 70, sub); c.DrawText(Pc(cpuL), cx, cy + 90, sub); }
    // scan dots (LED grid look)
    using (var mask = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = new SKColor(4, 4, 8, 200) }) for (float r = 6; r < R; r += 6) c.DrawCircle(cx, cy, r, mask);
    float a = T * 18; using (var blade = Stroke(new SKColor(255, 255, 255, 80), 6)) { c.DrawLine(cx, cy, cx + MathF.Cos(a) * R, cy + MathF.Sin(a) * R, blade); c.DrawLine(cx, cy, cx - MathF.Cos(a) * R, cy - MathF.Sin(a) * R, blade); }
    using (var hub = Rad(cx - 6, cy - 6, 24, new[] { new SKColor(0x80, 0x84, 0x90), new SKColor(0x20, 0x22, 0x28) })) c.DrawCircle(cx, cy, 18, hub);
    Text(c, "hologram fan: LED blades paint the numbers in the air", 270, 575, 18, soft, Fonts.Label);
}
void Dekatron(SKCanvas c)
{
    foreach (var (cx, load, lab, temp) in new[] { (150f, cpuL, "CPU", cpuT), (390f, gpuL, "GPU", gpuT) })
    {
        float cy = 300, R = 85;
        using (var glass = Rad(cx - 30, cy - 40, 150, new[] { new SKColor(255, 255, 255, 50), new SKColor(255, 255, 255, 8) })) c.DrawCircle(cx, cy, 110, glass);
        using (var rim = Stroke(new SKColor(255, 255, 255, 80), 2)) c.DrawCircle(cx, cy, 110, rim);
        using (var pins = Fill(new SKColor(0x90, 0x94, 0xA0))) for (int k = 0; k < 30; k++) { float a = k / 30f * MathF.PI * 2; c.DrawCircle(cx + MathF.Cos(a) * R, cy + MathF.Sin(a) * R, 3, pins); }
        // the glowing dot runs around faster with load, trailing
        float pos = T * (1 + 9 * load);
        for (int tr = 0; tr < 6; tr++) { float a = (MathF.Floor(pos * 5) - tr) / 30f * MathF.PI * 2; Glow(c, cx + MathF.Cos(a) * R, cy + MathF.Sin(a) * R, 26 - tr * 3, new SKColor(0xFF, 0x7A, 0x30), .9f - tr * .15f); }
        using (var cat = Rad(cx, cy, 40, new[] { new SKColor(0x60, 0x64, 0x70), new SKColor(0x20, 0x22, 0x28) })) c.DrawCircle(cx, cy, 34, cat);
        Text(c, Deg(temp), cx, cy + 9, 26, new SKColor(0xFF, 0xB0, 0x70), Fonts.Exo);
        Text(c, $"{lab}  {Pc(load)}", cx, 450, 24, white, Fonts.Exo);
        using (var base0 = Lin(0, 0, 1, 0, Metal)) c.DrawRoundRect(new SKRect(cx - 60, 412, cx + 60, 426), 4, 4, base0);
    }
    Text(c, "vintage counter tubes: the neon dot runs with load", 270, 575, 19, soft, Fonts.Label);
}
bool round7 = args.Contains("--round7");
bool round2 = args.Contains("--round2");
var ideas = new (string Name, Action<SKCanvas> Draw)[]
{
    ("Hourglass", Hourglass), ("Aquarium", Aquarium), ("Neon Sign", Neon), ("Car Dashboard", Dashboard),
    ("Mercury Thermometers", Thermometers), ("Reactor Core", Reactor), ("CRT Oscilloscope", Scope), ("Steampunk Gauges", Steampunk),
    ("Night City", City), ("Rocket Tanks", Rocket), ("Energy Blades", Blades), ("Pint Glasses", Pints),
};
if (round2) ideas = new (string Name, Action<SKCanvas> Draw)[]
{
    ("Black Hole", BlackHole), ("Ring Reactor", RingReactor), ("Synthwave Sun", Synthwave), ("Ferrofluid", Ferro),
    ("Clockwork", Clockwork), ("Turntable", Vinyl), ("VFD Display", Vfd), ("Infinity Tunnel", Tunnel),
    ("Radar", Radar), ("Volcano", Volcano),
};
if (round7) ideas = new (string Name, Action<SKCanvas> Draw)[]
{
    ("Glass Mainboard", GlassBoard), ("Inline Flow Sensor", InlineFlow), ("Thermal Camera", ThermalCam), ("Vapor Chamber", VaporChamber), ("Capacitor Bank", CapacitorBank),
    ("GPU Core + HBM", GpuHbm), ("Water Chiller", Chiller), ("Power Phases", VrmPhases), ("Hologram Fan", PovFan), ("Dekatron Tubes", Dekatron),
};
if (round6) ideas = new (string Name, Action<SKCanvas> Draw)[]
{
    ("GPU Coolant Backplate", GpuBackplate), ("Pump Impeller", PumpImpeller), ("Liquid RAM", LiquidRam), ("Glass Radiator", GlassRadiator), ("Peltier Plate", Peltier),
    ("Heatpipe Tower", HeatpipeTower), ("LN2 Pot", Ln2Pot), ("Fiber Optic Bundle", FiberBundle), ("Glass CPU Die", CpuDie), ("Liquid Fans", LiquidFans),
};
if (round5) ideas = new (string Name, Action<SKCanvas> Draw)[]
{
    ("Snowy Cabin", Snowfall), ("Fish Swarm", FishSwarm), ("Night Drive", NightDrive), ("Fireworks", Fireworks), ("Hot Air Balloons", Balloons),
    ("Meteor Shower", Meteors), ("Flow Field", FlowField), ("Kaleidoscope", Kaleido), ("Sky Lanterns", Lanterns), ("Fountain", Fountain),
};
if (round4) ideas = new (string Name, Action<SKCanvas> Draw)[]
{
    ("Aurora Ribbons", Aurora), ("Firefly Jars", FireflyJar), ("Rain Window", RainWindow), ("Jacob's Ladder", JacobsLadder), ("Waterfall", Waterfall),
    ("Spectrum Ring", SpectrumRing), ("Spiral Galaxy", Galaxy), ("Storm Cloud", Storm), ("Liquid Orb", LiquidOrb), ("Ocean Boat", OceanBoat),
};
if (round3) ideas = new (string Name, Action<SKCanvas> Draw)[]
{
    ("Candles", Candles), ("RPG Stats", Rpg), ("Heart Monitor", Ecg), ("Traffic Lights", Traffic), ("Coffee Cups", Coffee),
    ("Fireplace", Fireplace), ("Moon Phases", Moons), ("Newton's Cradle", Cradle), ("Circuit Board", Circuit), ("Falling Blocks", Blocks),
};

// a sidebar-like card: header, hero, the usual rows below
void Card(SKCanvas c, int i)
{
    using (var bg = Lin(0, 0, 0, CH, new[] { new SKColor(0x10, 0x11, 0x16), new SKColor(0x07, 0x08, 0x0B) })) c.DrawRoundRect(new SKRect(0, 0, CW, CH), 26, 26, bg);
    using (var bo = Stroke(new SKColor(255, 255, 255, 30), 2)) c.DrawRoundRect(new SKRect(1, 1, CW - 1, CH - 1), 26, 26, bo);
    Text(c, "NemeSIS Sentinel", 26, 44, 22, gold, Fonts.LabelSemi, align: SKTextAlign.Left);
    Text(c, "21:47", CW - 26, 44, 22, soft, Fonts.Exo, align: SKTextAlign.Right);
    c.Save(); c.ClipRect(new SKRect(0, 60, CW, 600)); ideas[i].Draw(c); c.Restore();
    var rows = new[] { ("CPU", $"{Math.Round(cpuT)} °C", cpuL, TempCol(cpuT)), ("GPU", $"{Math.Round(gpuT)} °C", gpuL, TempCol(gpuT)), ("RAM", "14.7 GB", ram, new SKColor(0x8A, 0x5C, 0xFF)) };
    for (int k = 0; k < rows.Length; k++)
    {
        var (lab, val, l, col) = rows[k]; float y = 640 + k * 48;
        Text(c, lab, 30, y + 8, 22, soft, Fonts.LabelSemi, align: SKTextAlign.Left);
        using (var tr = Fill(new SKColor(255, 255, 255, 18))) c.DrawRoundRect(new SKRect(110, y - 6, 380, y + 8), 7, 7, tr);
        using (var fl = Lin(110, 0, 380, 0, new[] { Mix(col, SKColors.Black, .2f), col })) c.DrawRoundRect(new SKRect(110, y - 6, 110 + 270 * l, y + 8), 7, 7, fl);
        Text(c, val, CW - 30, y + 9, 24, white, Fonts.Exo, align: SKTextAlign.Right);
    }
}

string? videoOut = args.SkipWhile(a => a != "--video").Skip(1).FirstOrDefault();
if (videoOut != null)
{
    const int VW = 1080, VH = 1920, FPS = 30; float per = 4.5f, intro = 2.2f, outro = 3.5f, total = intro + ideas.Length * per + outro;
    var vinfo = new SKImageInfo(VW, VH, SKColorType.Rgba8888, SKAlphaType.Premul);
    using var vs = SKSurface.Create(vinfo); using var cs = SKSurface.Create(new SKImageInfo(CW, CH));
    var psi = new System.Diagnostics.ProcessStartInfo("ffmpeg", $"-v error -y -f rawvideo -pix_fmt rgba -s {VW}x{VH} -r {FPS} -i - -c:v libx264 -crf 20 -preset veryfast -pix_fmt yuv420p \"{videoOut}\"") { RedirectStandardInput = true, UseShellExecute = false };
    using var ff = System.Diagnostics.Process.Start(psi)!; var buf = new byte[VW * VH * 4];
    for (int f = 0; f < (int)(total * FPS); f++)
    {
        float v = f / (float)FPS; var c = vs.Canvas; c.Clear(SKColors.Black);
        using (var bg = Rad(VW / 2, VH / 2, VH * .8f, new[] { new SKColor(0x12, 0x10, 0x0A), new SKColor(2, 2, 3) })) c.DrawRect(0, 0, VW, VH, bg);
        if (v < intro)
        {
            float a = Clamp01(v / .5f);
            Text(c, "NemeSIS SENTINEL", VW / 2, 820, 40, soft.WithAlpha((byte)(255 * a)), Fonts.Orbitron);
            Text(c, "ANIMATED DESIGNS", VW / 2, 950, 86, gold.WithAlpha((byte)(255 * a)), Fonts.Orbitron, 1, true);
            Text(c, $"{ideas.Length} new ideas  ·  drafts, not in the app yet", VW / 2, 1040, 36, white.WithAlpha((byte)(255 * a)), Fonts.Label);
        }
        else if (v < intro + ideas.Length * per)
        {
            int i = (int)((v - intro) / per); float u = v - intro - i * per;
            T = v * 1.0f;
            cpuL = Clamp01(.35f + .5f * (.5f + .5f * MathF.Sin(v * .9f)) + .15f * MathF.Sin(v * 3.1f)); cpuT = 45 + 45 * cpuL;
            gpuL = Clamp01(.4f + .5f * (.5f + .5f * MathF.Sin(v * .7f + 2))); gpuT = 40 + 45 * gpuL; ram = .46f;
            cs.Canvas.Clear(SKColors.Transparent); Card(cs.Canvas, i); using var img = cs.Snapshot();
            float a = Math.Min(Clamp01(u / .3f), Clamp01((per - u) / .3f)), sc = 1.75f, x = (VW - CW * sc) / 2, y = 330;
            Text(c, $"ANIMATED DESIGN  {i + 1:00}/{ideas.Length}", VW / 2, 180, 32, soft.WithAlpha((byte)(255 * a)), Fonts.Orbitron);
            Text(c, ideas[i].Name.ToUpperInvariant(), VW / 2, 265, 64, gold.WithAlpha((byte)(255 * a)), Fonts.Orbitron, 1, true);
            using var ip = new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * a)), FilterQuality = SKFilterQuality.High };
            c.DrawImage(img, new SKRect(x, y, x + CW * sc, y + CH * sc), ip);
            Text(c, "draft – not in the app yet", VW / 2, 1830, 26, soft.WithAlpha((byte)(160 * a)), Fonts.Label);
        }
        else
        {
            float u = v - intro - ideas.Length * per, a = Clamp01(u / .4f) * Clamp01((outro - u) / .6f);
            Text(c, "WHICH ONES SHOULD GO IN?", VW / 2, 560, 52, gold.WithAlpha((byte)(255 * a)), Fonts.Orbitron, 1, true);
            for (int i = 0; i < ideas.Length; i++) Text(c, $"{i + 1:00}  {ideas[i].Name}", VW / 2, 700 + i * 80, 40, white.WithAlpha((byte)(255 * a)), Fonts.Exo);
        }
        vs.Canvas.Flush();
        unsafe { fixed (byte* b = buf) vs.ReadPixels(vinfo, (IntPtr)b, VW * 4, 0, 0); }
        ff.StandardInput.BaseStream.Write(buf, 0, buf.Length);
    }
    ff.StandardInput.Close(); ff.WaitForExit();
    Console.WriteLine("video ok " + total);
    return;
}
var info = new SKImageInfo(CW, CH);
var cards = new List<SKImage>();
for (int i = 0; i < ideas.Length; i++)
{
    using var s = SKSurface.Create(info); s.Canvas.Clear(SKColors.Transparent); Card(s.Canvas, i);
    var img = s.Snapshot(); cards.Add(img);
    using var d = img.Encode(SKEncodedImageFormat.Png, 100); File.WriteAllBytes(Path.Combine(outDir, $"idea-{i + 1:00}.png"), d.ToArray());
}
// two sheets of six, phone friendly
int sheets = (ideas.Length + 5) / 6;
for (int sheet = 0; sheet < sheets; sheet++)
{
    int count = Math.Min(6, ideas.Length - sheet * 6), SW = 2 * CW + 120, SH = (count + 1) / 2 * (CH + 90) + 200;
    using var s = SKSurface.Create(new SKImageInfo(SW, SH)); var c = s.Canvas;
    using (var bg = Rad(SW / 2, SH / 2, SH * .8f, new[] { new SKColor(0x12, 0x10, 0x0A), new SKColor(2, 2, 3) })) c.DrawRect(0, 0, SW, SH, bg);
    Text(c, "NEW DESIGN IDEAS", SW / 2, 90, 54, gold, Fonts.Orbitron, 1, true);
    Text(c, $"{(round7 ? "round 7 · " : round6 ? "round 6 · " : round5 ? "round 5 · " : round4 ? "round 4 · " : round3 ? "round 3 · " : round2 ? "round 2 · " : "")}drafts {sheet * 6 + 1}–{sheet * 6 + count} of {ideas.Length} · not in the app yet", SW / 2, 140, 28, soft, Fonts.Label);
    for (int k = 0; k < count; k++)
    {
        int i = sheet * 6 + k; float x = 40 + (k % 2) * (CW + 40), y = 190 + (k / 2) * (CH + 90);
        c.DrawImage(cards[i], x, y);
        Text(c, $"{i + 1:00}  {ideas[i].Name}", x + CW / 2, y + CH + 52, 34, white, Fonts.Exo);
    }
    using var img = s.Snapshot(); using var d = img.Encode(SKEncodedImageFormat.Jpeg, 90);
    File.WriteAllBytes(Path.Combine(outDir, $"New Design Ideas {(round7 ? "R7 " : round6 ? "R6 " : round5 ? "R5 " : round4 ? "R4 " : round3 ? "R3 " : round2 ? "R2 " : "")}{sheet + 1}.jpg"), d.ToArray());
}
Console.WriteLine("ok");
