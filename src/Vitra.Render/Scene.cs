using SkiaSharp;
using Vitra.Core;

namespace Vitra.Render;

/// <summary>Draws a whole sidebar (left/right) or bar (top/bottom) for one design. All designs share this
/// layout; only the hero shape differs. The layout always fills the given height (sidebar) or width (bar)
/// exactly, so the sidebar ends flush at the bottom.</summary>
public sealed class Scene
{
    public const float Pad = 12, Gap = 8, Header = 40;
    private float RowH = 24;
    private bool compact, adminInHeader;

    private readonly Glass g;
    private readonly Ink ink;
    private readonly Palette pal;
    private readonly VitraSettings set;
    private readonly Design design;
    private readonly Readout r;
    private readonly SKImage? logo;
    private string Lower => set.LowerFor(design);
    private bool GlassLower => Lower is "glass" or "rgb";
    private bool RgbLower => Lower == "rgb";
    private bool Lower3D => Lower == "3d";
    private bool Hero3DOn => design.Is3D() && Baked.Has(design.Hero);
    private bool LumenOn => (design.IsLumen() || design.IsOriginal()) && LumenArt.Has(design.Hero);
    /// <summary>A hero that draws its own large picture (real 3D or a Lumen classic).</summary>
    private bool BigHero => Hero3DOn || LumenOn;
    private float LumenPref(float iw) => Math.Clamp(iw * LumenArt.Height(design.Hero) / LumenArt.Width, 240, 440);
    /// <summary>Draws the real-3D or Lumen hero; false for the classic shapes.</summary>
    private bool DrawBigHero(SKRect b, float minText) => LumenOn
        ? new LumenHero(C, r, pal, ink, g.Animate ? g.T : 1.3f, g.Animate, set).Draw(design.Hero, b, minText)
        : Hero3DOn && new Hero3D(C, r, pal, ink, g.Animate ? g.T : 1.3f, g.Animate, set).Draw(design.Hero, b, minText);
    private Parts3D P3 => p3 ??= new Parts3D(C, g.Animate ? g.T : 1.3f) { Clear = pal.Opacity < .995f };
    private Parts3D? p3;

    private void PanelAt(float x, float y, float w, float h, SKColor edge, float opacity)
    {
        g.Panel(x, y, w, h, edge, opacity);
        if (RgbLower) Rgb.Edge(C, x, y, w, g.Animate ? g.T : 1.3f);
    }

    public Scene(SKCanvas canvas, Readout readout, VitraSettings settings, float time, SKImage? logo, Ink? ink = null)
    {
        g = new Glass(canvas, time) { Animate = settings.Animation, Motion = settings.Animation && settings.FxHeroMotion };
        this.ink = ink ?? new Ink(canvas);
        pal = new Palette(settings);
        set = settings;
        design = Designs.Get(settings.Design);
        r = readout;
        this.logo = logo;
    }

    public IReadOnlyList<TextBox> Texts => ink.Boxes;
    /// <summary>Where the "start as administrator" button was drawn (in view coordinates), or empty.</summary>
    public SKRect AdminButton { get; private set; }
    /// <summary>The button in the sidebar: "start as administrator" first, then "install PawnIO".</summary>
    private bool ButtonOn => r.NeedsAdmin || r.NeedsDriver;
    private SKMatrix baseInv = SKMatrix.Identity;
    /// <summary>A rectangle in the coordinates the caller drew with (undoing the scaling this scene added).</summary>
    private SKRect Local(SKRect r) => baseInv.MapRect(C.TotalMatrix.MapRect(r));
    private static readonly SKPaint HiQ = new() { FilterQuality = SKFilterQuality.High, IsAntialias = true };
    private SKCanvas C => g.Canvas;

    // ---------------------------------------------------------------- public entry
    public void Draw(float width, float height, string clock)
    {
        C.TotalMatrix.TryInvert(out baseInv);
        Backdrop.Paint(C, set, r, width, height, g.T);
        if (set.Horizontal) DrawBar(width, height, clock); else if (set.Columns == 2) DrawWide(width, height, clock); else DrawSidebar(width, height, clock);
        if (r.Alarm != null) AlarmFrame(width, height);
    }

    // ---------------------------------------------------------------- sidebar
    private sealed record Block(string Kind, float Min, float Pref, float Grow);

    private List<Block> SidebarBlocks(float iw)
    {
        var list = new List<Block> { new("header", Header, Header, 0) };
        if (ButtonOn && !adminInHeader) list.Add(new("admin", 30, 46, 0));
        if (r.Cpu != null || r.Gpu != null) list.Add(LumenOn ? new("hero", compact ? 170 : 220, LumenPref(iw), 1) : Hero3DOn ? new("hero", compact ? 170 : 240, 300, 1) : new("hero", compact ? 150 : 190, 262, 1));
        else if (r.Limited) list.Add(new("notice", 90, 120, 1));
        if (r.HasCpuPanel) list.Add(new("cpu", CpuPanelH(), CpuPanelH(), 0));
        if (r.HasGpuPanel) list.Add(new("gpu", RowsPanelH(r.GpuRows.Count), RowsPanelH(r.GpuRows.Count), 0));
        if (r.Gpu2Rows.Count > 0) list.Add(new("gpu2", RowsPanelH(r.Gpu2Rows.Count), RowsPanelH(r.Gpu2Rows.Count), 0));
        if (r.HasFanPanel) { float h = FanPanelH(iw); list.Add(new("fans", h, h, 0)); }
        if (r.Board.Count > 0) list.Add(new("board", RowsPanelH(r.Board.Count), RowsPanelH(r.Board.Count), 0));
        if (r.Ram != null) list.Add(new("ram", RgbLower ? 96 : 42, RgbLower ? 96 : 42, 0));
        if (r.Drives.Count > 0) { float h = (float)Math.Ceiling(r.Drives.Count / (double)DrivesPerRow) * (compact ? 84 : 96) + 14; list.Add(new("drives", h, h + 20, 0.5f)); }
        if (r.Net != null) list.Add(new("net", 86, 100, 0.5f));
        return list;
    }

    private int DrivesPerRow => compact && r.Drives.Count > 4 ? 3 : 2;
    private float CoresH => r.Cores.Count > 32 ? 84 : 64;
    private float CpuPanelH() => 30 + r.CpuRows.Count * RowH + (r.Cores.Count > 0 ? CoresH : 0) + 6;
    private float RowsPanelH(int rows) => 30 + rows * RowH + 6;
    private float FanStep => set.Horizontal ? 40 : 46;
    private int FansPerRow(float iw) => Math.Max(1, (int)((iw - 24 - (r.IgpuRows.Count > 0 ? 92 : 0)) / FanStep));
    private float FanPanelH(float iw)
    {
        int rows = r.Fans.Count == 0 ? 0 : (int)Math.Ceiling(r.Fans.Count / (double)FansPerRow(iw));
        return 30 + Math.Max(rows * 92, r.IgpuRows.Count > 0 ? r.IgpuRows.Count * 22 + 40 : 0) + 4;
    }

    private void DrawSidebar(float W, float H, string clock)
    {
        float scale = 1;
        var blocks = SidebarBlocks(W - Pad * 2);
        float need = blocks.Sum(b => b.Min) + Gap * (blocks.Count - 1) + Pad * 2;
        if (need > H)
        {
            // Many sensors: first a denser layout (smaller hero, closer rows, three drives a row).
            compact = true; RowH = 21;
            blocks = SidebarBlocks(W - Pad * 2);
            need = blocks.Sum(b => b.Min) + Gap * (blocks.Count - 1) + Pad * 2;
        }
        if (need > H && ButtonOn)
        {
            // Full sidebar: the administrator button moves into the header instead of taking a row.
            adminInHeader = true;
            blocks = SidebarBlocks(W - Pad * 2);
            need = blocks.Sum(b => b.Min) + Gap * (blocks.Count - 1) + Pad * 2;
        }
        if (need > H)
        {
            // Too much for this screen (many fans or drives): everything is drawn a little smaller, never cut off.
            scale = H / need;
            C.Save(); C.Scale(scale);
            W /= scale; H /= scale;
            blocks = SidebarBlocks(W - Pad * 2);
        }
        ink.Scale = scale;
        float iw = W - Pad * 2;
        float avail = H - Pad * 2 - Gap * (blocks.Count - 1);
        float prefSum = blocks.Sum(b => b.Pref);
        var heights = blocks.Select(b => b.Pref).ToArray();
        if (prefSum > avail)
        {
            float over = prefSum - avail, slack = blocks.Sum(b => b.Pref - b.Min);
            for (int i = 0; i < blocks.Count; i++) heights[i] -= slack > 0 ? over * (blocks[i].Pref - blocks[i].Min) / slack : 0;
        }
        else
        {
            // Drives and network grow a little; the hero takes the rest. The sidebar always ends flush at the bottom.
            float extra = avail - prefSum;
            for (int i = 0; i < blocks.Count; i++)
                if (blocks[i].Grow < 1 && blocks[i].Grow > 0) { float add = Math.Min(extra * 0.25f, 50); heights[i] += add; extra -= add; }
            int main = blocks.FindIndex(b => b.Grow >= 1);
            heights[main >= 0 ? main : blocks.Count - 1] += extra;
        }
        float y = Pad;
        for (int i = 0; i < blocks.Count; i++)
        {
            var rect = new SKRect(Pad, y, Pad + iw, y + heights[i]);
            DrawBlock(blocks[i].Kind, rect, clock, vertical: true);
            y += heights[i] + Gap;
        }
        if (scale != 1) C.Restore();
    }

    // ---------------------------------------------------------------- wide sidebar (two columns)
    private (List<Block> Left, List<Block> Right) WideColumns(float cw)
    {
        var all = SidebarBlocks(cw).Where(b => b.Kind is not ("header" or "hero" or "notice" or "admin")).ToList();
        // CPU stays left, GPU right; the other panels go where both columns end up about the same height
        var fixedL = all.Where(b => b.Kind == "cpu").ToList(); var fixedR = all.Where(b => b.Kind is "gpu" or "gpu2").ToList();
        var free = all.Except(fixedL).Except(fixedR).ToList();
        float H(IEnumerable<Block> l) { var x = l.ToList(); return x.Sum(b => b.Pref) + Gap * Math.Max(0, x.Count - 1); }
        int best = 0; float bestDiff = float.MaxValue;
        for (int mask = 0; mask < 1 << free.Count; mask++)
        {
            var l = fixedL.Concat(free.Where((_, i) => (mask >> i & 1) == 0)); var rr = fixedR.Concat(free.Where((_, i) => (mask >> i & 1) == 1));
            float d = Math.Abs(H(l) - H(rr));
            if (d < bestDiff - .5f) { bestDiff = d; best = mask; }
        }
        var order = all.Select(b => b.Kind).ToList();
        var left = fixedL.Concat(free.Where((_, i) => (best >> i & 1) == 0)).OrderBy(b => order.IndexOf(b.Kind)).ToList();
        var right = fixedR.Concat(free.Where((_, i) => (best >> i & 1) == 1)).OrderBy(b => order.IndexOf(b.Kind)).ToList();
        return (left, right);
    }

    private void DrawWide(float W, float H, string clock)
    {
        float scale = 1;
        float ColH(List<Block> l, bool min) => l.Sum(b => min ? b.Min : b.Pref) + Gap * Math.Max(0, l.Count - 1);
        float cw = (W - Pad * 2 - Gap) / 2;
        var (left, right) = WideColumns(cw);
        bool hasHero = r.Cpu != null || r.Gpu != null;
        float heroMin = hasHero ? (BigHero ? 240 : 190) : r.Limited ? 90 : 0;
        float adminH = ButtonOn ? 46 + Gap : 0;
        float need = Pad * 2 + Header + Gap + adminH + (heroMin > 0 ? heroMin + Gap : 0) + Math.Max(ColH(left, true), ColH(right, true));
        if (need > H)
        {
            compact = true; RowH = 21; heroMin = hasHero ? (BigHero ? 180 : 150) : heroMin;
            (left, right) = WideColumns(cw);
            need = Pad * 2 + Header + Gap + adminH + (heroMin > 0 ? heroMin + Gap : 0) + Math.Max(ColH(left, true), ColH(right, true));
        }
        if (need > H && adminH > 0) { adminInHeader = true; need -= adminH; adminH = 0; }
        if (need > H) { scale = H / need; C.Save(); C.Scale(scale); W /= scale; H /= scale; cw = (W - Pad * 2 - Gap) / 2; (left, right) = WideColumns(cw); }
        ink.Scale = scale;
        float iw = W - Pad * 2, y = Pad;
        DrawBlock("header", new SKRect(Pad, y, Pad + iw, y + Header), clock, vertical: true);
        y += Header + Gap;
        if (ButtonOn && !adminInHeader) { DrawBlock("admin", new SKRect(Pad, y, Pad + iw, y + 46), clock, vertical: true); y += 46 + Gap; }
        float colH = Math.Max(ColH(left, false), ColH(right, false));
        float heroH = heroMin > 0 ? H - Pad - y - Gap - colH : 0;
        if (heroMin > 0 && heroH < heroMin) { colH -= heroMin - heroH; heroH = heroMin; }
        float heroMax = !hasHero ? 120 : BigHero ? 440 : 420;
        if (heroMin > 0 && heroH > heroMax) { colH += heroH - heroMax; heroH = heroMax; }
        if (heroMin > 0)
        {
            DrawBlock(hasHero ? "hero" : "notice", new SKRect(Pad, y, Pad + iw, y + heroH), clock, vertical: true);
            y += heroH + Gap;
        }
        float bottom = H - Pad;
        void Column(List<Block> list, float x)
        {
            if (list.Count == 0) return;
            float avail = bottom - y - Gap * (list.Count - 1);
            var hs = list.Select(b => b.Pref).ToArray();
            float sum = hs.Sum();
            if (sum > avail)
            {
                float over = sum - avail, slack = list.Sum(b => b.Pref - b.Min);
                for (int i = 0; i < list.Count; i++) hs[i] -= slack > 0 ? over * (list[i].Pref - list[i].Min) / slack : 0;
            }
            else
            {
                // the column ends flush at the bottom: drives and network grow first, else the last panel
                float extra = avail - sum; var grow = Enumerable.Range(0, list.Count).Where(i => list[i].Grow > 0).ToList();
                // drives and network take up to 60 px each, the rest is shared by all panels of the column
                foreach (int i in grow) { float add = Math.Min(60, extra / grow.Count); hs[i] += add; }
                extra = avail - hs.Sum();
                for (int i = 0; i < list.Count; i++) hs[i] += extra / list.Count;
            }
            float yy = y;
            for (int i = 0; i < list.Count; i++) { DrawBlock(list[i].Kind, new SKRect(x, yy, x + cw, yy + hs[i]), clock, vertical: true); yy += hs[i] + Gap; }
        }
        Column(left, Pad);
        Column(right, Pad + cw + Gap);
        if (scale != 1) C.Restore();
    }

    // ---------------------------------------------------------------- bar (top / bottom)
    private void DrawBar(float W, float H, string clock)
    {
        // Each block gets a natural width; the blocks are spread over 1–3 rows and stretched to the full width.
        var items = new List<(string Kind, float Width, float Grow)> { ("logo", 70, 0) };
        bool h3 = BigHero && (r.Cpu != null || r.Gpu != null);
        if (h3) items.Add(("hero3d", LumenOn ? Math.Clamp(180 * LumenArt.Width / LumenArt.Height(design.Hero), 200, 300) : 250, 0));
        if (r.Cpu != null || r.HasCpuPanel) items.Add(("cpubar", h3 ? 344 : 470, 1));
        if (r.Gpu != null || r.HasGpuPanel) items.Add(("gpubar", h3 ? 344 : 470, 1));
        if (r.Gpu2Rows.Count > 0) items.Add(("gpu2", 300, 0.5f));
        if (r.HasFanPanel) items.Add(("fans", Math.Max(160, r.Fans.Count * FanStep + 30 + (r.IgpuRows.Count > 0 ? 96 : 0)), 0.3f));
        if (r.Board.Count > 0) items.Add(("board", 260, 0.3f));
        if (r.Ram != null || r.Drives.Count > 0) items.Add(("storage", Math.Max(240, 28 + Math.Max(1, r.Drives.Count) * 104), 0.4f));
        if (r.Net != null) items.Add(("net", 300, 1));
        int rows = Math.Clamp(set.BarRows, 1, 3);
        float total = items.Sum(i => i.Width);
        float rowH = (H - Pad * 2 - Gap * (rows - 1)) / rows;
        var lines = new List<List<(string Kind, float Width, float Grow)>> { new() };
        float target = total / rows, acc = 0;
        foreach (var it in items)
        {
            if (acc > 0 && acc + it.Width / 2 > target * lines.Count && lines.Count < rows) lines.Add(new());
            lines[^1].Add(it); acc += it.Width;
        }
        float rowWidth = W - Pad * 2;
        // A lower bar is drawn smaller as a whole; a crowded row first gives up its spare width.
        float scale = Math.Clamp(rowH / 196f, 0.75f, 1.4f);
        float MinW(string k, float w) => k switch { "cpubar" or "gpubar" => BigHero ? 260 : 380, "net" => 210, "hero3d" => Math.Min(w, 210), _ => w };
        foreach (var line in lines)
        {
            float natural = line.Sum(i => i.Width) + Gap * (line.Count - 1);
            float over = natural - rowWidth / scale;
            if (over <= 0) continue;
            float slack = line.Sum(i => i.Width - MinW(i.Kind, i.Width));
            for (int k = 0; k < line.Count; k++)
            {
                var it = line[k];
                float cut = slack > 0 ? Math.Min(over, slack) * (it.Width - MinW(it.Kind, it.Width)) / slack : 0;
                line[k] = (it.Kind, it.Width - cut, it.Grow);
            }
            natural = line.Sum(i => i.Width) + Gap * (line.Count - 1);
            if (natural * scale > rowWidth) scale = rowWidth / natural;
        }
        ink.Scale = scale;
        C.Save(); C.Scale(scale);
        float sw = W / scale, sRowH = rowH / scale, sPad = Pad / scale;
        for (int li = 0; li < lines.Count; li++)
        {
            var line = lines[li];
            float natural = line.Sum(i => i.Width) + Gap * (line.Count - 1), free = sw - sPad * 2 - natural, grow = line.Sum(i => i.Grow);
            float x = sPad, y = sPad + li * (sRowH + Gap / scale);
            foreach (var it in line)
            {
                float w = it.Width + (grow > 0 ? free * it.Grow / grow : (it == line[^1] ? free : 0));
                DrawBlock(it.Kind, new SKRect(x, y, x + w, y + sRowH), clock, vertical: false);
                x += w + Gap;
            }
        }
        C.Restore();
    }

    // ---------------------------------------------------------------- blocks
    private void DrawBlock(string kind, SKRect b, string clock, bool vertical)
    {
        ink.Owner = kind;
        switch (kind)
        {
            case "header": HeaderBlock(b, clock); break;
            case "admin": AdminBlock(b); break;
            case "logo": LogoBlock(b, clock); break;
            case "hero": HeroBlock(b); break;
            case "hero3d": PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Cpu), pal.Opacity); DrawBigHero(LumenOn ? new SKRect(b.Left + 6, b.Top + 6, b.Right - 6, b.Bottom - 6) : new SKRect(b.Left + 2, b.Top + 2, b.Right - 2, b.Bottom - 2), 11.2f); break;
            case "notice": NoticeBlock(b); break;
            case "cpu": CpuBlock(b, true); break;
            case "gpu": RowsBlock(b, "GPU", Tone.Gpu, r.GpuRows, null); break;
            case "gpu2": RowsBlock(b, "GPU 2", Tone.Gpu, r.Gpu2Rows, r.Gpu2Name); break;
            case "board": RowsBlock(b, "BOARD", Tone.Board, r.Board, null); break;
            case "fans": FansBlock(b); break;
            case "ram": RamBlock(b); break;
            case "drives": DrivesBlock(b, DrivesPerRow); break;
            case "net": NetBlock(b); break;
            case "cpubar": ChipBar(b, BigHero ? null : r.Cpu, Tone.Cpu, "CPU", r.CpuRows, r.Cores); break;
            case "gpubar": ChipBar(b, BigHero ? null : r.Gpu, Tone.Gpu, "GPU", r.GpuRows, Array.Empty<double>()); break;
            case "storage": StorageBar(b); break;
        }
    }

    private void Heading(float x, float y, string text, Tone tone, float size = 12) =>
        ink.Text(text, x, y, Fonts.LabelBold, size, pal.Heading(tone));

    private void AdminBlock(SKRect b)
    {
        float pulse = g.Animate ? .5f + .5f * MathF.Sin(g.T * 3) : 1;
        using (var bg = new SKPaint { IsAntialias = true, Color = Palette.Gold.WithAlpha((byte)(40 + 30 * pulse)) }) C.DrawRoundRect(b, 12, 12, bg);
        using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.5f, Color = Palette.Gold.WithAlpha((byte)(150 + 100 * pulse)) }) C.DrawRoundRect(b, 12, 12, fr);
        // shield
        float sx = b.Left + 22, sy = b.MidY, k = Math.Min(1, b.Height / 46);
        using (var sh = new SKPath()) { sh.MoveTo(sx, sy - 11); sh.LineTo(sx + 9, sy - 7); sh.LineTo(sx + 9, sy); sh.CubicTo(sx + 9, sy + 6, sx + 4, sy + 10, sx, sy + 12); sh.CubicTo(sx - 4, sy + 10, sx - 9, sy + 6, sx - 9, sy); sh.LineTo(sx - 9, sy - 7); sh.Close(); using var sp = new SKPaint { IsAntialias = true, Color = Palette.Gold }; C.DrawPath(sh, sp); }
        bool small = b.Height < 40;
        ink.Text(r.NeedsAdmin ? "Click to start as administrator" : "Click to install the PawnIO driver", b.Left + 40, small ? b.MidY + 5 : b.MidY - 2, Fonts.LabelBold, 13, Palette.Gold, maxWidth: b.Width - 50);
        if (!small) ink.Text(r.NeedsAdmin ? "CPU temperature, clock and power need it" : "CPU, board, fan and voltage sensors need it", b.Left + 40, b.MidY + 14, Fonts.Label, 11, pal.Label, maxWidth: b.Width - 50);
        AdminButton = Local(b);
    }

    private void HeaderBlock(SKRect b, string clock)
    {
        if (logo != null) C.DrawImage(logo, new SKRect(b.Left, b.Top + 4, b.Left + 30, b.Top + 34), HiQ);
        ink.Text("NemeSIS Sentinel", b.Left + 40, b.Top + 25, Fonts.NumberBold, 17, Palette.Gold, maxWidth: b.Width - 128);
        // settings button: a gear at the right end of the header (the whole header opens the settings)
        Gear(b.Right - 10, b.Top + 20, 9, pal.Label);
        if (adminInHeader)
        {
            var pill = new SKRect(b.Right - 92, b.Top + 7, b.Right - 22, b.Top + 33);
            using (var bg = new SKPaint { IsAntialias = true, Color = Palette.Gold.WithAlpha(70) }) C.DrawRoundRect(pill, 13, 13, bg);
            ink.Text(r.NeedsAdmin ? "Admin" : "PawnIO", pill.MidX, pill.MidY + 5, Fonts.LabelBold, 13, Palette.Gold, Align.Center);
            AdminButton = Local(pill);
        }
        else if (r.Alarm != null) AlarmPill(b.Right - 26, b.Top + 20, r.Alarm);
        else ink.Text(clock, b.Right - 26, b.Top + 25, Fonts.NumberMedium, 15, pal.Label, Align.Right);
    }

    private void Gear(float cx, float cy, float r, SKColor col)
    {
        using var path = new SKPath();
        for (int i = 0; i < 16; i++)
        {
            float a0 = i / 16f * MathF.PI * 2, rr = i % 2 == 0 ? r : r * .78f, a1 = (i + 1) / 16f * MathF.PI * 2;
            var p0 = new SKPoint(cx + MathF.Cos(a0) * rr, cy + MathF.Sin(a0) * rr); var p1 = new SKPoint(cx + MathF.Cos(a1) * rr, cy + MathF.Sin(a1) * rr);
            if (i == 0) path.MoveTo(p0); else path.LineTo(p0); path.LineTo(p1);
        }
        path.Close(); path.AddCircle(cx, cy, r * .36f, SKPathDirection.CounterClockwise);
        path.FillType = SKPathFillType.EvenOdd;
        using var p = new SKPaint { IsAntialias = true, Color = col };
        C.DrawPath(path, p);
    }

    // ---------------------------------------------------------------- overheat alarm
    private float Pulse => g.Animate ? .5f + .5f * MathF.Sin(g.T * 6f) : 1f;

    private void AlarmPill(float right, float cy, string text)
    {
        float w = Ink.Measure(text, Fonts.NumberBold, 14) + 34, h = 26, x = right - w;
        using var bg = new SKPaint { IsAntialias = true, Color = Palette.Red.WithAlpha((byte)(150 + 90 * Pulse)) };
        C.DrawRoundRect(x, cy - h / 2, w, h, h / 2, h / 2, bg);
        using var tri = new SKPaint { IsAntialias = true, Color = SKColors.White };
        using (var path = new SKPath()) { path.MoveTo(x + 15, cy - 6); path.LineTo(x + 21, cy + 5); path.LineTo(x + 9, cy + 5); path.Close(); C.DrawPath(path, tri); }
        using (var mark = new SKPaint { IsAntialias = true, Color = Palette.Red, StrokeWidth = 1.6f, Style = SKPaintStyle.Stroke }) { C.DrawLine(x + 15, cy - 2.5f, x + 15, cy + 1.2f, mark); C.DrawPoint(x + 15, cy + 3.3f, mark); }
        ink.Text(text, right - 10, cy + 5, Fonts.NumberBold, 14, SKColors.White, Align.Right);
    }

    private void AlarmFrame(float w, float h)
    {
        using var p = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 3, Color = Palette.Red.WithAlpha((byte)(110 + 145 * Pulse)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Solid, 4) };
        C.DrawRoundRect(2, 2, w - 4, h - 4, 10, 10, p);
    }

    private void LogoBlock(SKRect b, string clock)
    {
        float cx = b.MidX;
        if (logo != null) C.DrawImage(logo, new SKRect(cx - 22, b.MidY - 44, cx + 22, b.MidY), HiQ);
        ink.Text("Sentinel", cx, b.MidY + 22, Fonts.NumberBold, 13, Palette.Gold, Align.Center);
        Gear(b.Right - 12, b.Top + 14, 8, pal.Label);
        if (ButtonOn)
        {
            var pill = new SKRect(b.Left + 4, b.Bottom - 30, b.Right - 4, b.Bottom - 6);
            using (var bg = new SKPaint { IsAntialias = true, Color = Palette.Gold.WithAlpha(60) }) C.DrawRoundRect(pill, 10, 10, bg);
            ink.Text(r.NeedsAdmin ? "Admin" : "PawnIO", pill.MidX, pill.MidY + 4, Fonts.LabelBold, 12.5f, Palette.Gold, Align.Center);
            AdminButton = Local(pill);
        }
        if (r.Alarm != null) ink.Text(r.Alarm, cx, b.MidY + 42, Fonts.NumberBold, 12, Palette.Mix(Palette.Red, SKColors.White, .25 * (1 - Pulse)), Align.Center, maxWidth: b.Width);
        else ink.Text(clock, cx, b.MidY + 42, Fonts.NumberMedium, 13, pal.Label, Align.Center);
    }

    private void HeroBlock(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Cpu), pal.Opacity);
        if (LumenOn && DrawBigHero(new SKRect(b.Left + 8, b.Top + 12, b.Right - 8, b.Bottom - 8), 10.5f)) return;
        if (Hero3DOn && DrawBigHero(new SKRect(b.Left + 1, b.Top + 1, b.Right - 1, b.Bottom - 1), 10.5f)) return;
        var heroes = new[] { r.Cpu, r.Gpu }.Where(h => h != null).ToArray();
        float cw = b.Width / Math.Max(1, heroes.Length);
        for (int i = 0; i < heroes.Length; i++)
        {
            Hero h = heroes[i]!;
            float x = b.Left + i * cw;
            g.Dot(x + 18, b.Top + 20, h.Temp);
            Heading(x + 30, b.Top + 25, h.Label, h.Tone, 13);
            C.Save(); C.ClipRect(b);
            HeroShape(new SKRect(x + 6, b.Top + 34, x + cw - 6, b.Bottom - 26), h);
            C.Restore();
            ink.Text(h.Name, x + cw / 2, b.Bottom - 10, Fonts.Label, 11.5f, pal.Label, Align.Center, maxWidth: cw - 12);
        }
    }

    private void NoticeBlock(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, Palette.Gold, pal.Opacity);
        ink.Text("Temperatures are missing", b.Left + 16, b.MidY - 8, Fonts.LabelBold, 14, Palette.Gold);
        ink.Text("Start Sentinel as administrator and install PawnIO.", b.Left + 16, b.MidY + 14, Fonts.Label, 12, pal.Label, maxWidth: b.Width - 32);
    }

    private void HeroShape(SKRect box, Hero h)
    {
        double k = pal.TempK(h.Temp);
        float tm = g.Animate ? g.T : 1.3f;
        bool liquid = Fx.HasLiquid(design);
        var (fill, _) = Fx.Level("hero/" + design.Id + "/" + h.Key, h.Fill, tm, g.Animate && set.FxSlosh && liquid);
        SKColor baseCol = set.TempGradient ? Fx.TempColour(h.Temp) : pal.Of(h.Tone);
        double load = (h.Tone == Tone.Gpu ? r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load")) : r.CpuRows.FirstOrDefault(x => x.Key == "cpu.load"))?.Fill ?? 0;
        g.Smart = liquid ? ("hero/" + design.Id + "/" + h.Key, h.Temp, load, set) : null;
        var spot = Heroes.Draw(g, design, box.Left, box.Top, box.Width, box.Height, (float)fill, Palette.Warned(baseCol, k), h.Tone == Tone.Gpu);
        g.Smart = null;
        if (liquid) Fx.Liquid(C, new SKRect(spot.X - 45, box.Top + 10, spot.X + 45, box.Bottom - 6), box.Bottom - (float)fill * box.Height * .8f, h.Temp, load, tm, set, h.Tone == Tone.Gpu ? 7 : 3, frost: false, steam: g.SmartKind != SmartFx.Kind.Boil);
        else Fx.Aura(C, design.Hero, new SKRect(spot.X - 55, box.Top + 10, spot.X + 55, box.Bottom - 6), h.Temp, load, tm, set, h.Tone == Tone.Gpu ? 7 : 3);
        g.SmartKind = SmartFx.Kind.None;
        string temp = h.Temp is double t ? Math.Round(t).ToString("0") : "—";
        ink.Text(temp, spot.X, spot.Y, Fonts.NumberBold, spot.Size, pal.Value, Align.Center, halo: true);
        ink.Text("°C", spot.X, spot.Y + Math.Max(14, spot.Size * 0.42f), Fonts.Label, Math.Max(12, spot.Size * 0.28f), pal.Value, Align.Center, halo: true);
    }

    private void Row(float x, float y, float w, Row row)
    {
        const float labelW = 96, valueW = 66, unitW = 34;
        ink.Text(row.Label, x, y + 15, Fonts.Label, 13, pal.Label, maxWidth: labelW - 6);
        float tx = x + labelW, tw = w - labelW - valueW - unitW;
        double k = pal.RowK(row);
        SKColor col = Palette.Warned(set.TempGradient && row.Unit == "°C" && row.Tone != Tone.Hot && double.TryParse(row.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double tv) ? Fx.TempColour(tv) : pal.Of(row.Tone), k);
        if (tw > 20)
        {
            if (Lower3D && P3.Tube(tx + 4, y + 4, tw - 8, 15, (float)row.Fill, col, 0)) { }
            else if (GlassLower) g.Lying(tx, y + 4, tw, 15, (float)row.Fill, col, design.Effect == LiquidEffect.Glitter ? LiquidEffect.Glitter : LiquidEffect.Bubbles);
            else g.Flat(tx, y + 8, tw, 7, (float)row.Fill, col);
        }
        ink.Text(row.Value, x + w - unitW, y + 16, Fonts.NumberBold, 18, Palette.Warned(pal.Value, k), Align.Right);
        ink.Text(row.Unit, x + w - unitW + 5, y + 16, Fonts.Label, 11.5f, pal.Label);
    }

    private void CpuBlock(SKRect b, bool panel)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Cpu), pal.Opacity);
        Heading(b.Left + 14, b.Top + 21, "CPU", Tone.Cpu);
        float y = b.Top + 28;
        foreach (Row row in r.CpuRows) { Row(b.Left + 14, y, b.Width - 28, row); y += RowH; }
        if (r.Cores.Count > 0) Cores(new SKRect(b.Left + 14, b.Bottom - CoresH + 2, b.Right - 14, b.Bottom - 6));
    }

    private void Cores(SKRect b)
    {
        int n = r.Cores.Count, rows = n > 32 ? 2 : 1, per = (n + rows - 1) / rows;
        float gap = per > 24 ? 2 : 4, cw = (b.Width - gap * (per - 1)) / per, numSize = Math.Clamp(cw * 0.62f, 7.5f, 10.5f);
        bool numbers = cw >= 11 && numSize * ink.Scale >= 7.4f;
        float rowH = b.Height / rows;
        for (int i = 0; i < n; i++)
        {
            float cx = b.Left + (i % per) * (cw + gap);
            var cell = new SKRect(cx, b.Top + (i / per) * rowH, cx + cw, b.Top + (i / per + 1) * rowH - (rows > 1 ? 4 : 0));
            DrawCore(cell, r.Cores[i], i, numbers ? numSize : 0);
        }
    }

    private void DrawCore(SKRect b, double v, int i, float numSize)
    {
        {
            float cx = b.Left, cw = b.Width;
            float tubeH = numSize > 0 ? b.Height - 18 : b.Height - 4;
            SKColor coreCol = Palette.Warned(pal.Of(Tone.Cpu), pal.LoadK(v / 100));
            if (Lower3D && P3.Vial(cx, b.Top + 2, cw, tubeH, (float)(v / 100), coreCol)) { }
            else if (RgbLower)
            {
                using var bg = Glass.FillPaint(new SKColor(0x1A, 0x1E, 0x25)); C.DrawRoundRect(cx, b.Top + 2, cw, tubeH, 3, 3, bg);
                float hh = tubeH * (float)(v / 100); using var fg = Glass.FillPaint(Rgb.Hue(i * 22 + (g.Animate ? g.T : 1.3f) * 60)); C.DrawRoundRect(cx, b.Top + 2 + tubeH - hh, cw, hh, 3, 3, fg);
            }
            else if (GlassLower) g.TestTube(cx, b.Top + 2, cw, tubeH, (float)(v / 100), coreCol, design.Effect == LiquidEffect.Glitter ? LiquidEffect.Glitter : LiquidEffect.Bubbles, i * 3);
            else
            {
                using var bg = Glass.FillPaint(new SKColor(255, 255, 255, 16)); C.DrawRoundRect(cx, b.Top + 2, cw, tubeH, 3, 3, bg);
                float hh = tubeH * (float)(v / 100); using var fg = Glass.FillPaint(coreCol); C.DrawRoundRect(cx, b.Top + 2 + tubeH - hh, cw, hh, 3, 3, fg);
            }
            if (numSize > 0) ink.Text(Math.Round(v).ToString("0"), cx + cw / 2, b.Bottom - 2, Fonts.LabelSemi, numSize, pal.Label, Align.Center);
        }
    }

    private void RowsBlock(SKRect b, string title, Tone tone, IReadOnlyList<Row> rows, string? name)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(tone), pal.Opacity);
        float hw = ink.Text(title, b.Left + 14, b.Top + 21, Fonts.LabelBold, 12, pal.Heading(tone));
        if (name != null) ink.Text(name, b.Left + 24 + hw, b.Top + 21, Fonts.Label, 11.5f, pal.Label, maxWidth: b.Width - hw - 40);
        float y = b.Top + 28;
        foreach (Row row in rows) { Row(b.Left + 14, y, b.Width - 28, row); y += RowH; }
    }

    private void FansBlock(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Fan), pal.Opacity);
        bool igpu = r.IgpuRows.Count > 0;
        if (r.Fans.Count > 0) Heading(b.Left + 14, b.Top + 21, "FANS", Tone.Fan);
        if (igpu)
        {
            float rx = b.Right - 14;
            ink.Text("iGPU", rx, b.Top + 21, Fonts.LabelBold, 12, pal.Heading(Tone.Igpu), Align.Right);
            float y = b.Top + 46;
            foreach (Row row in r.IgpuRows)
            {
                string val = row.Value + (row.Unit == "°C" ? "°" : " " + row.Unit); float vs = row.Unit == "°C" ? 22 : 15;
                ink.Text(val, rx, y, Fonts.NumberBold, vs, pal.Value, Align.Right);
                ink.Text(row.Label, rx - Math.Max(50, Ink.Measure(val, Fonts.NumberBold, vs) + 8), y, Fonts.Label, 11.5f, pal.Label, Align.Right);
                y += row.Unit == "°C" ? 26 : 20;
            }
        }
        int per = FansPerRow(b.Width);
        for (int i = 0; i < r.Fans.Count; i++)
        {
            FanRow f = r.Fans[i];
            float fx = b.Left + 14 + (i % per) * FanStep, fy = b.Top + 30 + (i / per) * 92;
            if (Lower3D && P3.Fan(fx + 10, fy + 27, Math.Min(19, FanStep / 2 - 3), f.Rpm, pal.Of(Tone.Fan))) { }
            else if (RgbLower) Rgb.Fan(g, fx + 10, fy + 27, Math.Min(13, FanStep / 2 - 10), (float)f.Rpm);
            else if (GlassLower) g.Capsule(fx, fy, 20, 52, (float)f.Fill, pal.Of(Tone.Fan), design.Effect, i * 7);
            else { g.Flat(fx + 6, fy, 8, 52, 1, new SKColor(255, 255, 255, 16)); using var fg = Glass.FillPaint(pal.Of(Tone.Fan)); float hh = 52 * (float)f.Fill; C.DrawRoundRect(fx + 6, fy + 52 - hh, 8, hh, 4, 4, fg); }
            ink.Text(Math.Round(f.Rpm).ToString("0"), fx + 10, fy + 70, Fonts.NumberBold, 12.5f, pal.Value, Align.Center);
            ink.Text(f.Label, fx + 10, fy + 84, Fonts.Label, 11.5f, pal.Label, Align.Center, maxWidth: FanStep - 2);
        }
    }

    private void RamBlock(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Ram), pal.Opacity);
        Row ram = r.Ram!;
        float cy = b.MidY;
        if (RgbLower)
        {
            Heading(b.Left + 14, b.Top + 22, "RAM", Tone.Ram);
            Rgb.RamSticks(g, b.Left + 64, b.Top + 12, Math.Min(170, b.Width - 200), b.Height - 22, (float)ram.Fill);
            ink.Text(ram.Value, b.Right - 14, cy + 2, Fonts.NumberBold, 22, pal.Value, Align.Right);
            ink.Text(r.RamTotal, b.Right - 14, cy + 22, Fonts.Label, 12, pal.Label, Align.Right);
            return;
        }
        Heading(b.Left + 14, cy + 5, "RAM", Tone.Ram);
        float totalW = Ink.Measure(r.RamTotal, Fonts.Label, 12), valW = Ink.Measure(ram.Value, Fonts.NumberBold, 17);
        float tubeW = b.Width - 60 - totalW - valW - 36;
        if (Lower3D && P3.Tube(b.Left + 62, cy - 9, tubeW - 10, 18, (float)ram.Fill, pal.Of(Tone.Ram), 0)) { }
        else if (GlassLower) g.Lying(b.Left + 56, cy - 9, tubeW, 18, (float)ram.Fill, pal.Of(Tone.Ram), design.Effect);
        else g.Flat(b.Left + 56, cy - 4, tubeW, 8, (float)ram.Fill, pal.Of(Tone.Ram));
        ink.Text(r.RamTotal, b.Right - 14, cy + 6, Fonts.Label, 12, pal.Label, Align.Right);
        ink.Text(ram.Value, b.Right - 20 - totalW, cy + 6, Fonts.NumberBold, 17, pal.Value, Align.Right);
    }

    private void DrivesBlock(SKRect b, int perRow)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Drive), pal.Opacity);
        int rows = (int)Math.Ceiling(r.Drives.Count / (double)perRow);
        float rowH = (b.Height - 14) / Math.Max(1, rows), cw = (b.Width - 16) / perRow;
        for (int i = 0; i < r.Drives.Count; i++)
        {
            DriveRow d = r.Drives[i];
            float x = b.Left + 16 + (i % perRow) * cw, y = b.Top + 10 + (i / perRow) * rowH, bh = Math.Min(rowH - 12, 120);
            SKColor col = pal.Of(d.Tone);
            if (Lower3D && P3.Reservoir(x, y + 4, 40, bh, (float)d.Fill, col)) { }
            else if (RgbLower) { C.Save(); C.Translate(x + 42, y + 4); C.RotateDegrees(90); Rgb.Nvme(g, 0, 0, bh, 42, (float)d.Fill, col); C.Restore(); }
            else if (GlassLower) g.Bottle(x, y + 4, 40, bh, (float)d.Fill, col, 31 + i);
            else { g.Flat(x + 14, y + 4, 12, bh, 1, new SKColor(255, 255, 255, 16)); using var fg = Glass.FillPaint(col); float hh = bh * (float)d.Fill; C.DrawRoundRect(x + 14, y + 4 + bh - hh, 12, hh, 6, 6, fg); }
            // smart download drops: while data comes in, drops fall into the first drive's glass
            if (i == 0 && (GlassLower || Lower3D) && set.SmartEffects && set.SmartDownload && g.Animate && r.Net is { } net)
                SmartFx.DownloadDrop(C, x + 20, y + 4, y + 4 + bh - bh * .72f * (float)Math.Clamp(d.Fill, 0, 1), 40, col, net.DownFill, net.Down, g.T, ink);
            float tx = x + 52, tw = cw - 58;
            float lw = ink.Text(d.Letters, tx, y + 22, Fonts.NumberBold, 16, col, maxWidth: tw * 0.5f);
            if (d.Temp is double t) ink.Text(Math.Round(t).ToString("0") + "°", tx + lw + 8, y + 22, Fonts.NumberBold, 16, pal.Value);
            ink.Text("R " + d.Read, tx, y + 44, Fonts.Label, 12.5f, pal.Value, maxWidth: tw);
            ink.Text("W " + d.Write, tx, y + 62, Fonts.Label, 12.5f, pal.Value, maxWidth: tw);
            ink.Text(Math.Round(d.Fill * 100).ToString("0") + "% used", tx, y + 80, Fonts.Label, 11, pal.Label, maxWidth: tw);
        }
    }

    private void NetBlock(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Down), pal.Opacity);
        NetRow n = r.Net!;
        var lines = new List<(string Label, Tone Tone, string Value, double Fill, float Speed)>();
        if (n.Down != null) lines.Add(("DL", Tone.Down, n.Down, n.DownFill, 26));
        if (n.Up != null) lines.Add(("UP", Tone.Up, n.Up, n.UpFill, 12));
        bool footer = n.Link != null || n.Today != null;
        float area = b.Height - (footer ? 28 : 8) - 8, step = lines.Count == 0 ? 0 : area / lines.Count;
        float valueW = 104;
        for (int i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            float cy = b.Top + 8 + step * (i + 0.5f);
            ink.Text(l.Label, b.Left + 14, cy + 5, Fonts.LabelSemi, 13, pal.Heading(l.Tone));
            float pw = b.Width - 46 - valueW - 14;
            if (Lower3D && P3.Tube(b.Left + 50, cy - 8, pw - 8, 16, (float)l.Fill, pal.Of(l.Tone), l.Speed)) { }
            else if (GlassLower) g.Pipe(b.Left + 46, cy - 10, pw, 20, (float)l.Fill, pal.Of(l.Tone), l.Speed);
            else g.Flat(b.Left + 46, cy - 4, pw, 8, (float)l.Fill, pal.Of(l.Tone));
            ink.Text(l.Value, b.Right - 14, cy + 6, Fonts.NumberBold, 17, pal.Value, Align.Right);
        }
        string? link = n.Link != null ? "Link " + n.Link : null;
        float roomForBoth = b.Width - 40;
        if (link != null && n.Today != null && Ink.Measure(link, Fonts.Label, 11.5f) + Ink.Measure(n.Today, Fonts.Label, 11.5f) > roomForBoth) link = null;
        if (link != null) ink.Text(link, b.Left + 14, b.Bottom - 12, Fonts.Label, 11.5f, pal.Label);
        if (n.Today != null) ink.Text(n.Today, b.Right - 14, b.Bottom - 12, Fonts.Label, 11.5f, pal.Label, Align.Right, maxWidth: b.Width - 28);
    }

    // ---------------------------------------------------------------- bar blocks
    private void ChipBar(SKRect b, Hero? hero, Tone tone, string title, IReadOnlyList<Row> rows, IReadOnlyList<double> cores)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(tone), pal.Opacity);
        float hw = ink.Text(title, b.Left + 14, b.Top + 22, Fonts.LabelBold, 12, pal.Heading(tone));
        if (hero != null)
        {
            g.Dot(b.Left + 24 + hw, b.Top + 18, hero.Temp);
            HeroShape(new SKRect(b.Left + 8, b.Top + 28, b.Left + 132, b.Bottom - 6), hero);
        }
        float x = hero != null || !BigHero ? b.Left + 140 : b.Left + 14, w = b.Right - 14 - x;
        bool hasCores = cores.Count > 0;
        float rowsTop = b.Top + 22, rowsBottom = hasCores ? b.Bottom - 70 : b.Bottom - 6;
        float step = rows.Count == 0 ? RowH : Math.Min(28, (rowsBottom - rowsTop) / rows.Count);
        if (step < 20 && rows.Count > 0)
        {
            // Not enough height for one column: two columns of rows.
            int half = (rows.Count + 1) / 2; float cw = (w - 12) / 2;
            for (int i = 0; i < rows.Count; i++) Row(x + (i / half) * (cw + 12), rowsTop + (i % half) * RowH, cw, rows[i]);
        }
        else for (int i = 0; i < rows.Count; i++) Row(x, rowsTop + i * step, w, rows[i]);
        if (hasCores) Cores(new SKRect(x, b.Bottom - 62, b.Right - 14, b.Bottom - 6));
        if (title == "CPU" && r.Cpu == null && rows.Count == 0) ink.Text(r.CpuName, x, b.MidY, Fonts.Label, 12, pal.Label);
    }

    private void StorageBar(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Ram), pal.Opacity);
        Heading(b.Left + 14, b.Top + 22, r.Ram != null && r.Drives.Count > 0 ? "RAM · DRIVES" : r.Ram != null ? "RAM" : "DRIVES", Tone.Ram);
        float top = b.Top + 30;
        if (r.Ram != null)
        {
            Row ram = r.Ram;
            float totalW = Ink.Measure(r.RamTotal, Fonts.Label, 12), valW = Ink.Measure(ram.Value, Fonts.NumberBold, 16);
            float tubeW = Math.Max(30, b.Width - 28 - totalW - valW - 14);
            if (Lower3D && P3.Tube(b.Left + 20, top + 2, tubeW - 10, 16, (float)ram.Fill, pal.Of(Tone.Ram), 0)) { }
            else if (GlassLower) g.Lying(b.Left + 14, top + 2, tubeW, 16, (float)ram.Fill, pal.Of(Tone.Ram), design.Effect);
            else g.Flat(b.Left + 14, top + 6, tubeW, 8, (float)ram.Fill, pal.Of(Tone.Ram));
            ink.Text(ram.Value, b.Right - 18 - totalW, top + 16, Fonts.NumberBold, 16, pal.Value, Align.Right);
            ink.Text(r.RamTotal, b.Right - 14, top + 16, Fonts.Label, 12, pal.Label, Align.Right);
            top += 30;
        }
        if (r.Drives.Count > 0)
        {
            float cw = (b.Width - 28) / r.Drives.Count, bh = b.Bottom - 10 - top;
            for (int i = 0; i < r.Drives.Count; i++)
            {
                DriveRow d = r.Drives[i]; float x = b.Left + 14 + i * cw; SKColor col = pal.Of(d.Tone);
                if (Lower3D && P3.Reservoir(x, top + 6, 32, bh - 6, (float)d.Fill, col)) { }
                else if (RgbLower) { C.Save(); C.Translate(x + 34, top + 6); C.RotateDegrees(90); Rgb.Nvme(g, 0, 0, bh - 6, 34, (float)d.Fill, col); C.Restore(); }
                else if (GlassLower) g.Bottle(x, top + 6, 32, bh - 6, (float)d.Fill, col, 31 + i);
                else { using var fg = Glass.FillPaint(col); float hh = (bh - 6) * (float)d.Fill; C.DrawRoundRect(x + 10, top + bh - hh, 12, hh, 6, 6, fg); }
                float tx = x + 40, tw = cw - 44;
                float lw = ink.Text(d.Letters, tx, top + 22, Fonts.NumberBold, 15, col, maxWidth: tw * 0.5f);
                if (d.Temp is double t) ink.Text(Math.Round(t).ToString("0") + "°", tx + lw + 6, top + 22, Fonts.NumberBold, 15, pal.Value);
                ink.Text("R " + d.Read, tx, top + 42, Fonts.Label, 11.5f, pal.Value, maxWidth: tw);
                ink.Text("W " + d.Write, tx, top + 58, Fonts.Label, 11.5f, pal.Value, maxWidth: tw);
            }
        }
    }
}
