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
    private Readout r;
    /// <summary>Values for the big graphic at the top only (the sweep after a design change); the panels keep the real values.</summary>
    public Readout? HeroReadout { get; set; }
    private readonly SKImage? logo;
    private string Lower => set.LowerFor(design);
    private bool GlassLower => Lower is "glass" or "rgb";
    private bool RgbLower => Lower == "rgb";
    private bool Lower3D => Lower == "3d";
    /// <summary>Luxury 3D designs bring bars of steel, gold or carbon for the lower part (unless another lower part is chosen).</summary>
    private bool LuxBars => design.IsLuxury() && !Lux.IsLiquid(design.Hero) && set.LowerPart is not ("glass" or "rgb" or "3d" or "standard");
    private void LuxBar(float x, float y, float w, float h, float fill, SKColor col) => Lux.Bar(C, Lux.BarStyle(design.Hero), new SKRect(x, y, x + w, y + h), fill, col);
    private bool HardwareOn => HardwareHero.Has(design.Hero);
    private bool Hero3DOn => design.Is3D() && Baked.Has(design.Hero);
    private bool HasHero => r.Cpu != null || r.Gpu != null || HardwareOn;
    private bool LumenOn => (design.IsLumen() || design.IsOriginal() || design.IsGlassTech()) && LumenArt.Has(design.Hero);
    /// <summary>A hero that draws its own large picture (real 3D or a Lumen classic).</summary>
    private bool BigHero => Hero3DOn || LumenOn;
    private float LumenPref(float iw) => Math.Clamp(iw * LumenArt.Height(design.Hero) / LumenArt.Width, 240, 440);
    /// <summary>Draws the real-3D or Lumen hero; false for the classic shapes.</summary>
    private bool DrawBigHero(SKRect b, float minText)
    {
        bool life = g.Animate && set.FxHeroMotion && set.FxIdleLife && IdleLife.Designs.Contains(design.Id);
        if (!life) return DrawBigHeroStill(b, minText);
        C.Save();
        var before = C.TotalMatrix;
        IdleLife.Hover(C, b, g.T);
        // texts that the strips leave out must stay out while the model hovers: the gate moves with it
        var gate = TextGate.Keep;
        if (gate is SKRect keep && before.TryInvert(out var inverse))
            TextGate.Keep = SKMatrix.Concat(C.TotalMatrix, inverse).MapRect(keep);
        try { return DrawBigHeroStill(b, minText); }
        finally { TextGate.Keep = gate; C.Restore(); }
    }

    private bool DrawBigHeroStill(SKRect b, float minText)
    {
        bool ok = HardwareOn
            ? HardwareHero.Draw(C, ink, pal, set, r, HeroReadout ?? r, design.Hero, b, g.Animate ? g.T : 0, minText, PaintHeroStrip)
            : LumenOn
            ? new LumenHero(C, HeroReadout ?? r, pal, ink, g.Animate ? g.T : 1.3f, g.Animate, set).Draw(design.Hero, b, minText)
            : Hero3DOn && new Hero3D(C, HeroReadout ?? r, pal, ink, g.Animate ? g.T : 1.3f, g.Animate, set).Draw(design.Hero, b, minText);
        // designs that stand still at idle get a sheen, a breath and glints on the model itself (and hover, above)
        SKRect? shownText = TextGate.Keep is SKRect gate && C.TotalMatrix.TryInvert(out var toLocal) ? toLocal.MapRect(gate) : null;
        if (ok && g.Animate && set.FxHeroMotion && set.FxIdleLife && IdleLife.Designs.Contains(design.Id))
            IdleLife.Draw(C, design.Id, b, g.T, (cv, probe) => HardwareOn
                ? HardwareHero.Draw(cv, probe, pal, set, r, HeroReadout ?? r, design.Hero, b, 0, minText, (_, _) => { })
                : LumenOn
                ? new LumenHero(cv, HeroReadout ?? r, pal, probe, 1.3f, false, set).Draw(design.Hero, b, minText)
                : new Hero3D(cv, HeroReadout ?? r, pal, probe, 1.3f, false, set).Draw(design.Hero, b, minText), shownText);
        return ok;
    }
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

    /// <summary>Held while a design is drawn away from the screen (the phone view), and by the sidebar while it draws:
    /// the effects keep their state in shared tables, so only one picture is drawn at a time.</summary>
    public static readonly object Gate = new();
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
        FrameKeep.Begin();
        try { DrawFrame(width, height, clock); }
        finally { FrameKeep.End(); }
    }

    private void DrawFrame(float width, float height, string clock)
    {
        C.TotalMatrix.TryInvert(out baseInv);
        DesignMemory.Touch(design.Id);
        if (design.IsRealSidebar())
        {
            // Photographed designs sit on black. With an own background colour or a live background the black lets that
            // background through (lighten): glass, metal, liquid and values stay as they are.
            bool through = set.LiveBackground != "off" || set.Background != "black";
            if (through)
            {
                Backdrop.Paint(C, set, r, width, height, g.T);
                using var lighten = new SKPaint { BlendMode = SKBlendMode.Lighten };
                C.SaveLayer(lighten);
                using var black = new SKPaint { Color = SKColors.Black };
                C.DrawRect(0, 0, width, height, black);
            }
            PhotoBody(width, height, clock, through);
            if (through) C.Restore();
            if (r.Alarm != null) AlarmFrame(width, height);
            return;
        }
        Backdrop.Paint(C, set, r, width, height, g.T);
        if (set.Fullscreen) DrawFull(width, height, clock); else if (set.Horizontal) DrawBar(width, height, clock); else if (set.Columns == 2) DrawWide(width, height, clock); else DrawSidebar(width, height, clock);
        if (r.Alarm != null) AlarmFrame(width, height);
    }

    /// <summary>The photographed families: Crystal, Instrument Lab and Sovereign, and the Glassworks families.</summary>
    private void PhotoBody(float width, float height, string clock, bool through)
    {
        if (design.IsCrystal())
        {
            // 22/23 Classic Tank Dark and Chrome: their own renderer with water inlet and outlet; where it does not fit,
            // the 01 Classic Tank they come from
            int crystal = design.GlassworksVariant - 200;
            if (ClassicTankFlow.Handles(design.Id, set, width, height))
            {
                using var black = new SKPaint { Color = SKColors.Black };
                C.DrawRect(0, 0, width, height, black);
                new ClassicTankFlow(C, ink, set, r, HeroReadout, g.T, width, height).DrawBody();
            }
            else if (!new CrystalGlass(C, ink, r, HeroReadout ?? r, set, crystal is 22 or 23 ? 1 : crystal, g.T).Draw(width, height))
                new InstrumentLab(C, ink, r, HeroReadout ?? r, set, 13, g.T).Draw(width, height);
        }
        else if (design.IsInstrumentLab())
            new InstrumentLab(C, ink, r, HeroReadout ?? r, set, design.GlassworksVariant, g.T).Draw(width, height);
        else
        {
            if (through) { }   // the background is already there
            else if (design.IsCoolantHardware() || design.IsGlassworksInstrument())
            {
                using var black = new SKPaint { Color = SKColors.Black };
                C.DrawRect(0, 0, width, height, black);
            }
            else Backdrop.Paint(C, set, r, width, height, g.T);
            const float bodyTop = 52;
            if (!GlassworksUnstretched.Draw(C, ink, set, r, HeroReadout ?? r, g.T, design, width, height, bodyTop))
            {
                var art = new RealSidebar(C,ink,set,r,HeroReadout ?? r,g.T,design);
                if (!art.DrawReference(width, height, bodyTop))
                    art.Draw(width, height, bodyTop);
            }
        }
        ink.Owner = "header";
        adminInHeader = ButtonOn;
        HeaderBlock(SKRect.Create(Pad, 8, width - Pad * 2, Header), clock);
    }

    // ---------------------------------------------------------------- sidebar
    private sealed record Block(string Kind, float Min, float Pref, float Grow);

    private List<Block> SidebarBlocks(float iw)
    {
        var list = new List<Block> { new("header", Header, Header, 0) };
        if (ButtonOn && !adminInHeader) list.Add(new("admin", 30, 46, 0));
        if (HasHero) list.Add(LumenOn ? new("hero", compact ? 170 : 220, LumenPref(iw), 1) : Hero3DOn ? new("hero", compact ? 170 : 240, 300, 1) : new("hero", compact ? 150 : 190, 262, 1));
        else if (r.Limited) list.Add(new("notice", 90, 120, 1));
        if (EssentialsOn) { list.AddRange(EssentialBlocks()); return list; }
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
    /// <summary>Fans as a list (one row per fan: name in the tube, rpm on the right) in the sidebar; the bar and
    /// RGB designs keep their fan tubes.</summary>
    private int FanCols => r.Fans.Count > 3 ? 2 : 1;
    private float FanRowH => FanCols == 2 ? 28 : 30;
    private bool FanList => !set.Horizontal && !RgbLower && r.IgpuRows.Count == 0 && r.Fans.Count is > 0 and <= 8;
    private float FanStep => set.Horizontal ? 40 : 46;
    private int FansPerRow(float iw) => Math.Max(1, (int)((iw - 24 - (r.IgpuRows.Count > 0 ? 92 : 0)) / FanStep));
    private float FanPanelH(float iw)
    {
        if (r.Fans.Count == 0 && r.IgpuRows.Count > 0 && !set.Horizontal) return RowsPanelH(r.IgpuRows.Count);
        if (FanList) return 34 + (int)Math.Ceiling(r.Fans.Count / (double)FanCols) * FanRowH + 4;
        int rows = r.Fans.Count == 0 ? 0 : (int)Math.Ceiling(r.Fans.Count / (double)FansPerRow(iw));
        return 30 + Math.Max(rows * 92, r.IgpuRows.Count > 0 ? r.IgpuRows.Count * 22 + 40 : 0) + 4;
    }

    private void DrawSidebar(float W, float H, string clock)
    {
        float scale = 1;
        // The administrator / PawnIO notice is a pulsing button in the header: as an own row it took space from the
        // design, which then moved and shrank whenever the notice came or went.
        adminInHeader = ButtonOn;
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
            float essSum = blocks.Where(b => b.Kind.StartsWith("e-")).Sum(b => b.Pref);
            if (essSum > 0)
            {
                // Essentials: the large value panels share the free space, the hero keeps its size
                for (int i = 0; i < blocks.Count; i++) if (blocks[i].Kind.StartsWith("e-")) heights[i] += extra * blocks[i].Pref / essSum;
                extra = 0;
            }
            for (int i = 0; i < blocks.Count; i++)
                if (blocks[i].Grow < 1 && blocks[i].Grow > 0 && extra > 0) { float add = Math.Min(extra * 0.25f, 50); heights[i] += add; extra -= add; }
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
        var fixedL = all.Where(b => b.Kind is "cpu" or "e-cpu").ToList(); var fixedR = all.Where(b => b.Kind is "gpu" or "gpu2" or "e-gpu").ToList();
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
        bool hasHero = HasHero;
        float heroMin = hasHero ? (BigHero ? 240 : 190) : r.Limited ? 90 : 0;
        adminInHeader = ButtonOn;   // the notice is a button in the header, the design keeps its place
        float adminH = 0;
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

    // ---------------------------------------------------------------- full screen dashboard
    /// <summary>The whole monitor: header on top, the hero large in the middle (or on the left), CPU / fans / network
    /// in one column, GPU / RAM / drives in the other. Laid out in a space 830 units tall and scaled up; the columns
    /// are scaled again so that they fill the height.</summary>
    private void DrawFull(float W, float H, string clock)
    {
        float scale = Math.Max(.5f, H / 830f);
        C.Save(); C.Scale(scale); W /= scale; H /= scale; ink.Scale = scale;
        adminInHeader = ButtonOn;
        DrawBlock("header", new SKRect(Pad, Pad, W - Pad, Pad + Header), clock, vertical: true);
        float top = Pad + Header + Gap * 2, bottom = H - Pad, avail = bottom - top;
        bool left = set.FullscreenLayout == "left", hasHero = HasHero;
        var bk = Hero3DOn && !HardwareOn ? Baked.Hero(design.Hero) : null;
        // hero box
        float textH = bk != null ? 96 : 0;
        float heroW = !hasHero ? 0
            : bk is { } b0 ? Math.Min(W * (left ? .42f : .44f), (avail - textH) * b0.M.w / b0.M.h)
            : LumenOn ? Math.Min(W * (left ? .4f : .42f), (avail - 20) * LumenArt.Width / LumenArt.Height(design.Hero) + 16)
            : Math.Min(W * (left ? .38f : .4f), avail * .72f);
        // without temperatures the middle holds the notice instead of the hero
        float slotW = hasHero ? heroW : r.Limited ? Math.Min(W * .3f, 440) : 0;
        float colsW = W - Pad * 2 - slotW - (slotW > 0 ? Gap * 6 : 0), colWp = (colsW - Gap * 3) / 2;
        // the board panel goes to whichever column is shorter without it (it can be long: board fans and temperatures)
        bool boardFirst = false;
        List<(string Kind, float H)> Kinds(bool first, float cw)
        {
            var l = new List<(string, float)>();
            if (first)
            {
                if (r.HasCpuPanel) l.Add(("cpu", CpuPanelH()));
                if (r.HasFanPanel) l.Add(("fans", FanPanelH(cw)));
                if (boardFirst && r.Board.Count > 0) l.Add(("board", RowsPanelH(r.Board.Count)));
                if (r.Net != null) l.Add(("net", 100));
            }
            else
            {
                if (r.HasGpuPanel) l.Add(("gpu", RowsPanelH(r.GpuRows.Count)));
                if (r.Gpu2Rows.Count > 0) l.Add(("gpu2", RowsPanelH(r.Gpu2Rows.Count)));
                if (!boardFirst && r.Board.Count > 0) l.Add(("board", RowsPanelH(r.Board.Count)));
                if (r.Ram != null) l.Add(("ram", RgbLower ? 96 : 42));
                if (r.Drives.Count > 0) l.Add(("drives", (float)Math.Ceiling(r.Drives.Count / (double)DrivesPerRow) * (compact ? 84 : 96) + 14));
            }
            return l;
        }
        float Sum(List<(string Kind, float H)> l) => l.Sum(x => x.H) + Gap * 1.5f * Math.Max(0, l.Count - 1);
        if (r.Board.Count > 0) { var f0 = Kinds(true, colWp); var s0 = Kinds(false, colWp); boardFirst = Sum(f0) < Sum(s0.Where(x => x.Kind != "board").ToList()); }
        // column scale: as large as the height allows, never narrower than 300 units of panel
        float cs = 1, cw = colWp;
        for (int pass = 0; pass < 3; pass++)
        {
            var a1 = Kinds(true, cw); var a2 = Kinds(false, cw);
            float need = Math.Max(Sum(a1), Sum(a2));
            cs = Math.Clamp(Math.Min(avail / Math.Max(1, need), colWp / 300f), .6f, 1.7f);
            cw = colWp / cs;
        }
        var colA = Kinds(true, cw); var colB = Kinds(false, cw);
        if (Math.Max(Sum(colA), Sum(colB)) * cs > avail) { compact = true; RowH = 21; colA = Kinds(true, cw); colB = Kinds(false, cw); }
        while (Sum(colB) * cs > avail && colB.Count > 1 && (Sum(colA) + colB[^1].H + Gap * 1.5f) * cs <= avail) { colA.Add(colB[^1]); colB.RemoveAt(colB.Count - 1); }
        float xA, xB, heroX;
        if (left) { heroX = Pad; xA = Pad + slotW + (slotW > 0 ? Gap * 6 : 0); xB = xA + colWp + Gap * 3; }
        else { xA = Pad; xB = W - Pad - colWp; heroX = Pad + colWp + Gap * 3 + (W - Pad * 2 - colWp * 2 - Gap * 6 - slotW) / 2; }
        void Column(List<(string Kind, float H)> l, float x)
        {
            if (l.Count == 0) return;
            float k = Math.Min(cs, avail / Math.Max(1, Sum(l))), h = Sum(l) * k, y = top + (avail - h) / 2;
            C.Save(); C.Translate(x, y); C.Scale(k); ink.Scale = scale * k; ink.Offset = new SKPoint(x * scale, y * scale);
            var hs = l.Select(e => e.H).ToArray();
            {
                // the column fills the height: drives and network grow first, then every panel alike
                y = top; float extra = avail / k - Sum(l);
                var grow = Enumerable.Range(0, l.Count).Where(i => l[i].Kind is "drives" or "net").ToList();
                foreach (int i in grow) { float add = Math.Min(60, extra / grow.Count); hs[i] += add; }
                extra = avail / k - (hs.Sum() + Gap * 1.5f * (l.Count - 1));
                for (int i = 0; i < hs.Length; i++) hs[i] += extra / hs.Length;
                C.Restore(); C.Save(); C.Translate(x, y); C.Scale(k); ink.Offset = new SKPoint(x * scale, y * scale);
            }
            float yy = 0;
            for (int i = 0; i < l.Count; i++) { DrawBlock(l[i].Kind, new SKRect(0, yy, colWp / k, yy + hs[i]), clock, vertical: true); yy += hs[i] + Gap * 1.5f; }
            C.Restore(); ink.Scale = scale; ink.Offset = default;
        }
        Column(colA, xA);
        Column(colB, xB);
        if (!hasHero) { if (r.Limited) NoticeBlock(new SKRect(heroX, top + avail / 2 - 70, heroX + slotW, top + avail / 2 + 70)); C.Restore(); return; }
        if (bk is { } bb)
        {
            // baked heroes keep their shape: as large as fits, the temperatures large underneath, all in one panel
            float hh = heroW * bb.M.h / bb.M.w, y0 = top + (avail - hh - textH) / 2;
            var hr = new SKRect(heroX, y0, heroX + heroW, y0 + hh);
            ink.Owner = "hero";
            {
                // one panel over the full height, the temperatures inside it
                PanelAt(heroX, top, heroW, avail, pal.Of(Tone.Cpu), pal.Opacity);
                float inner = Math.Min(heroW - 4, (avail - textH - 24) * bb.M.w / bb.M.h), ih = inner * bb.M.h / bb.M.w;
                float iy = top + (avail - ih - textH - 8) / 2;
                hr = new SKRect(heroX + (heroW - inner) / 2, iy, heroX + (heroW + inner) / 2, iy + ih);
                DrawBigHero(new SKRect(hr.Left + 2, hr.Top + 2, hr.Right - 2, hr.Bottom - 2), 11.2f);
                hr = new SKRect(heroX, hr.Top, heroX + heroW, hr.Bottom);
            }
            float ty = hr.Bottom + 52;
            string Deg(double? t) => t is double v ? Math.Round(v).ToString("0") + "°" : "—";
            if (r.Cpu != null) ink.Text("CPU " + Deg(r.Cpu.Temp), r.Gpu != null ? hr.Left + hr.Width * .27f : hr.MidX, ty, Fonts.NumberBold, 40, Palette.Warned(pal.Of(Tone.Cpu), pal.TempK(r.Cpu.Temp)), Align.Center);
            if (r.Gpu != null) ink.Text("GPU " + Deg(r.Gpu.Temp), r.Cpu != null ? hr.Left + hr.Width * .73f : hr.MidX, ty, Fonts.NumberBold, 40, Palette.Warned(pal.Of(Tone.Gpu), pal.TempK(r.Gpu.Temp)), Align.Center);
            string? cl = r.CpuRows.FirstOrDefault(x => x.Key == "cpu.load")?.Value, gl = r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"))?.Value;
            string load = string.Join("   ·   ", new[] { cl != null ? "CPU load " + cl + " %" : null, gl != null ? "GPU load " + gl + " %" : null }.Where(x => x != null));
            if (load.Length > 0) ink.Text(load, hr.MidX, ty + 36, Fonts.NumberMedium, 18, pal.Label, Align.Center);
        }
        else if (LumenOn)
        {
            // Lumen art keeps its shape too: centred in a panel over the full height
            float lh = Math.Min(avail, (heroW - 16) * LumenArt.Height(design.Hero) / LumenArt.Width + 20), ly = top + (avail - lh) / 2;
            ink.Owner = "hero";
            PanelAt(heroX, top, heroW, avail, pal.Of(Tone.Cpu), pal.Opacity);
            DrawBigHero(new SKRect(heroX + 8, ly + 12, heroX + heroW - 8, ly + lh - 8), 10.5f);
        }
        else DrawBlock("hero", new SKRect(heroX, top, heroX + heroW, bottom), clock, vertical: true);
        C.Restore();
    }

    // ---------------------------------------------------------------- bar (top / bottom)
    private void DrawBar(float W, float H, string clock)
    {
        // Each block gets a natural width; the blocks are spread over 1–3 rows and stretched to the full width.
        var items = new List<(string Kind, float Width, float Grow)> { ("logo", 70, 0) };
        bool h3 = BigHero && HasHero;
        if (h3) items.Add(("hero3d", LumenOn ? (design.IsAllValues() ? 430 : Math.Clamp(180 * LumenArt.Width / LumenArt.Height(design.Hero), 200, 300)) : 250, 0));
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
        float MinW(string k, float w) => k switch { "cpubar" or "gpubar" => BigHero ? 260 : 380, "net" => 210, "hero3d" => Math.Min(w, design.IsAllValues() ? 320 : 210), _ => w };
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
            case "hero": { var keep = r; if (HeroReadout != null) r = HeroReadout; try { bool ox = vertical && OrbitExtras.Has(design.Id); float ot = g.Animate ? g.T : 1.3f; if (ox) OrbitExtras.Draw(C, design.Id, b, r, set, g.Animate, ot, false); HeroBlock(b); if (ox) OrbitExtras.Draw(C, design.Id, b, r, set, g.Animate, ot, true); } finally { r = keep; } break; }
            case "hero3d": { var keep = r; if (HeroReadout != null) r = HeroReadout; try { PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Cpu), pal.Opacity); DrawBigHero(LumenOn ? new SKRect(b.Left + 6, b.Top + 6, b.Right - 6, b.Bottom - 6) : new SKRect(b.Left + 2, b.Top + 2, b.Right - 2, b.Bottom - 2), 11.2f); } finally { r = keep; } break; }
            case "notice": NoticeBlock(b); break;
            case "cpu": CpuBlock(b, true); break;
            case "gpu": RowsBlock(b, "GPU", Tone.Gpu, r.GpuRows, null); break;
            case "gpu2": RowsBlock(b, "GPU 2", Tone.Gpu, r.Gpu2Rows, r.Gpu2Name); break;
            case "board": RowsBlock(b, "BOARD", Tone.Board, r.Board, null); break;
            case "fans": FansBlock(b); break;
            case "ram": RamBlock(b); break;
            case "drives": DrivesBlock(b, DrivesPerRow); break;
            case "net": NetBlock(b); break;
            case "e-cpu": EssChip(b, "CPU", Tone.Cpu, r.Cpu, CpuLoadRow); break;
            case "e-gpu": EssChip(b, "GPU", Tone.Gpu, r.Gpu, GpuLoadRow); break;
            case "e-ram": EssRam(b); break;
            case "e-drives": EssDrives(b); break;
            case "e-net": EssNet(b); break;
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
        bool instrumentTitle = design.IsInstrumentLab();
        bool glassworksTitle = design.Family is Designs.GlassworksCoolant or Designs.GlassworksInstruments || instrumentTitle;
        string title = instrumentTitle ? (design.IsSovereign() ? Designs.Sovereign : Designs.InstrumentLab) : glassworksTitle ? "NemeSIS Glassworks" : "NemeSIS Sentinel";
        // Keep a clear gap to the clock: the longer Glassworks title shrinks on narrow sidebars.
        float titleWidth = glassworksTitle
            ? Math.Max(1, b.Width - 40 - (!adminInHeader && r.Alarm == null
                ? 26 + Ink.Measure(clock, Fonts.NumberMedium, 15) + 14 : 96))
            : b.Width - 128;
        float titleSize = glassworksTitle ? Math.Min(17, 17 * titleWidth / Ink.Measure(title, Fonts.NumberBold, 17)) : 17;
        ink.Text(title, b.Left + 40, b.Top + 25, Fonts.NumberBold, titleSize, Palette.Gold, maxWidth: titleWidth);
        // settings button: a gear at the right end of the header (the whole header opens the settings)
        Gear(b.Right - 10, b.Top + 20, 9, pal.Label);
        if (adminInHeader && r.Alarm == null)
        {
            var pill = new SKRect(b.Right - 92, b.Top + 7, b.Right - 22, b.Top + 33);
            float pulse = g.Animate ? .5f + .5f * MathF.Sin(g.T * 3) : 1;
            using (var bg = new SKPaint { IsAntialias = true, Color = Palette.Gold.WithAlpha((byte)(50 + 40 * pulse)) }) C.DrawRoundRect(pill, 13, 13, bg);
            using (var fr = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = Palette.Gold.WithAlpha((byte)(120 + 120 * pulse)) }) C.DrawRoundRect(pill, 13, 13, fr);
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
        if (StripsOn && StripHero(b)) return;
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

    // ---------------------------------------------------------------- text strips
    /// <summary>Real 3D, Luxury 3D and Mechanics with their texts above and below the model.</summary>
    private bool StripsOn => set.TextStrips && !set.Horizontal && !HardwareOn && (design.Is3D() || design.IsLuxury()) && (LumenOn || Hero3DOn);
    private readonly record struct StripFit(bool Ok, SKRect Box, SKRect Art, bool TempInside, bool LoadBelow, bool TwoSides = false);
    private static readonly Dictionary<string, StripFit> stripFits = new();
    private const float StripTop = 30, StripBottom = 24;
    /// <summary>The hardware name without the maker's brand, so it fits the strip at a readable size ("RTX 4080").</summary>
    /// <summary>Names a little brighter than the labels, on dark designs only.</summary>
    private static SKColor NameColour(SKColor c)
    {
        float lum = (.3f * c.Red + .59f * c.Green + .11f * c.Blue) / 255;
        return lum < .35f ? c : new SKColor((byte)(c.Red + (255 - c.Red) * .35f), (byte)(c.Green + (255 - c.Green) * .35f), (byte)(c.Blue + (255 - c.Blue) * .35f));
    }
    private static string ShortName(string n)
    {
        foreach (var p in new[] { "NVIDIA GeForce ", "AMD Radeon ", "Intel Arc ", "AMD ", "Intel Core ", "Intel " }) if (n.StartsWith(p)) return n[p.Length..];
        return n;
    }

    /// <summary>Draws the hero once into a box without showing anything and finds its picture: what lies between its own
    /// label row on top and its value rows below. Values drawn into the model (a temperature in a liquid) belong to the picture.</summary>
    private StripFit MeasureStrips(SKRect box)
    {
        using var bmp = new SKBitmap(1, 1); using var cv = new SKCanvas(bmp);
        var probe = new Ink(cv);
        bool ok = LumenOn ? new LumenHero(cv, HeroReadout ?? r, pal, probe, 1.3f, false, set).Draw(design.Hero, box, 10.5f)
                          : new Hero3D(cv, HeroReadout ?? r, pal, probe, 1.3f, false, set).Draw(design.Hero, box, 10.5f);
        if (!ok || probe.Boxes.Count == 0) return default;
        float y0 = probe.Boxes.Min(x => x.Box.Top), y1 = probe.Boxes.Max(x => x.Box.Bottom), h = y1 - y0;
        var top = probe.Boxes.Where(x => x.Box.Bottom <= y0 + .2f * h).ToList();
        var bottom = probe.Boxes.Where(x => x.Box.Top >= Math.Max(y0 + .7f * h, box.Top + .62f * box.Height)).ToList();
        if (top.Count == 0 || bottom.Count == 0) return default;
        // the top row may only hold labels: a value up there (a row of readings) means the design is built differently
        if (top.Any(x => x.Text.Any(char.IsDigit))) return default;
        var art = new SKRect(box.Left, top.Max(x => x.Box.Bottom) + 2, box.Right, bottom.Min(x => x.Box.Top) - 2);
        if (art.Height < 60) return default;
        var inside = probe.Boxes.Except(top).Except(bottom);
        // a design that draws a CPU half on the left and a GPU half on the right (also when one value is missing)
        var cpuL = top.FirstOrDefault(x => x.Text == "CPU"); var gpuL = top.FirstOrDefault(x => x.Text == "GPU");
        bool twoSides = cpuL != null && gpuL != null && cpuL.Box.MidX < gpuL.Box.MidX;
        return new StripFit(true, box, art, inside.Any(x => x.Text.Contains('°')), bottom.Any(x => x.Text.Contains('%')), twoSides);
    }

    /// <summary>True when the model itself (not its texts) has visible pixels where the strips will be.</summary>
    private bool CutsModel(StripFit fit, SKRect zone)
    {
        var box = fit.Box; float dy = zone.MidY - fit.Art.MidY;    // where it will be drawn
        box.Offset(0, dy);
        int w = (int)Math.Ceiling(box.Width) + 2, h = (int)Math.Ceiling(box.Height) + 2;
        if (w <= 0 || h <= 0 || h > 4000) return true;
        using var pix = new SKBitmap(w, h); using var pc = new SKCanvas(pix); pc.Clear(SKColors.Black); pc.Translate(-box.Left, -box.Top);
        var art = fit.Art; art.Offset(0, dy);
        TextGate.Keep = pc.TotalMatrix.MapRect(new SKRect(box.Left, art.Top, box.Right, art.Bottom));   // the gate works in device pixels
        try { if (LumenOn) new LumenHero(pc, HeroReadout ?? r, pal, new Ink(pc), 1.3f, false, set).Draw(design.Hero, box, 10.5f); else new Hero3D(pc, HeroReadout ?? r, pal, new Ink(pc), 1.3f, false, set).Draw(design.Hero, box, 10.5f); }
        finally { TextGate.Keep = null; }
        bool Busy(float y0, float y1)
        {
            for (int y = Math.Max(0, (int)(y0 - box.Top)); y < Math.Min(h, (int)(y1 - box.Top)); y++)
            {
                int n = 0; for (int x = 0; x < w; x += 2) { var c = pix.GetPixel(x, y); if (c.Red + c.Green + c.Blue > 150) n++; }
                if (n > w / 30) return true;   // more than a status dot beside a label (those stay outside the clip anyway)
            }
            return false;
        }
        return Busy(zone.Bottom + 4, zone.Bottom + 22) || Busy(zone.Top - 22, zone.Top - 4);
    }

    /// <summary>Text strips: the label and the value in a strip on top, the name in a strip below, the model in between.
    /// The hero is drawn so that its picture fills the space between the strips; its own label and value rows are left out.</summary>
    private bool StripHero(SKRect b)
    {
        var zone = new SKRect(b.Left + 1, b.Top + StripTop, b.Right - 1, b.Bottom - StripBottom);
        if (zone.Height < 120) return false;
        string key = $"{design.Id}/{b.Width:0}x{b.Height:0}/{set.ShowHardwareNames}/{r.Cpu != null}{r.Gpu != null}";
        if (!stripFits.TryGetValue(key, out var fit))
        {
            fit = MeasureStrips(new SKRect(zone.Left, b.Top, zone.Right, b.Bottom));
            // grow the box until the picture fills the zone (a picture bound by the width stops growing), then centre it
            for (int k = 0; k < 3 && fit.Ok; k++)
            {
                float grow = Math.Clamp(zone.Height / fit.Art.Height, .6f, 1.6f);
                float H = fit.Box.Height * grow, artMid = (fit.Art.MidY - fit.Box.Top) * grow;
                float Y = zone.MidY - artMid;
                var next = MeasureStrips(new SKRect(zone.Left, Y, zone.Right, Y + H));
                if (!next.Ok) { fit = default; break; }
                fit = next;
                if (MathF.Abs(fit.Art.Height - zone.Height) < 2) break;
            }
            // a picture that cannot shrink into the space (a small hero, many sensors) keeps the old layout instead of being cut
            if (fit.Ok && fit.Art.Height > zone.Height + 3) fit = default;
            // and none whose model reaches past its own text rows (it would be cut by the strips): checked on the real pixels
            if (fit.Ok && CutsModel(fit, zone)) fit = default;
            if (fit.Ok)
            {   // centre the picture between the strips
                float dy = zone.MidY - fit.Art.MidY;
                fit = fit with { Box = new SKRect(fit.Box.Left, fit.Box.Top + dy, fit.Box.Right, fit.Box.Bottom + dy), Art = new SKRect(fit.Art.Left, fit.Art.Top + dy, fit.Art.Right, fit.Art.Bottom + dy) };
            }
            stripFits[key] = fit;
        }
        if (!fit.Ok) return false;
        // the model, clipped to the zone with soft edges; its own texts above and below its picture are left out
        var keep = SKRect.Intersect(fit.Art, zone); keep.Inflate(0, 2);
        // only the picture: marks that belong to the left-out rows (a status dot beside a label) stay outside too
        var clip = new SKRect(zone.Left, Math.Max(zone.Top, keep.Top + 5), zone.Right, Math.Min(zone.Bottom, keep.Bottom + 4));
        C.Save(); C.ClipRect(clip, antialias: true);
        C.SaveLayer(clip, null);
        TextGate.Keep = C.TotalMatrix.MapRect(keep);
        try { DrawBigHero(fit.Box, 10.5f); }
        finally { TextGate.Keep = null; }
        using (var fade = SKShader.CreateLinearGradient(new SKPoint(0, clip.Top), new SKPoint(0, clip.Bottom),
            new[] { SKColors.Transparent, SKColors.White, SKColors.White, SKColors.Transparent }, new[] { 0f, 10 / clip.Height, 1 - 10 / clip.Height, 1f }, SKShaderTileMode.Clamp))
        using (var mask = new SKPaint { Shader = fade, BlendMode = SKBlendMode.DstIn })
            C.DrawRect(clip, mask);
        C.Restore(); C.Restore();
        // the strips
        var heroes = new[] { r.Cpu, r.Gpu }.Where(h => h != null).Select(h => h!).ToArray();
        var hr = HeroReadout ?? r;
        PaintHeroStrip(new SKRect(b.Left + 8, b.Top + 5, b.Right - 8, b.Top + StripTop - 3), true);
        if (set.ShowHardwareNames)
            PaintHeroStrip(new SKRect(b.Left + 8, b.Bottom - StripBottom + 1, b.Right - 8, b.Bottom - 4), false);
        // A design with a CPU half and a GPU half keeps CPU left and GPU right, also when one temperature is
        // missing; the missing one shows "—" instead of the other label sliding over to its side.
        var cols = fit.TwoSides
            ? new (Hero? H, string Label, Tone Tone, string Name)[] { (r.Cpu, "CPU", Tone.Cpu, r.CpuName), (r.Gpu, "GPU", Tone.Gpu, r.GpuName) }
            : heroes.Select(h => ((Hero?)h, h.Label, h.Tone, h.Name)).ToArray();
        float cw = b.Width / Math.Max(1, cols.Length);
        for (int i = 0; i < cols.Length; i++)
        {
            var (h, label, tone, name) = cols[i];
            Hero? shown = h == null ? null : (ReferenceEquals(h, r.Gpu) ? hr.Gpu : hr.Cpu) ?? h;
            float x = b.Left + i * cw, mid = b.Top + StripTop / 2 + 1;
            g.Dot(x + 20, mid - 1, h?.Temp);
            Heading(x + 31, mid + 4, label, tone, 12.5f);
            float lw = Ink.Measure(label, Fonts.LabelBold, 12.5f);
            string? value = h == null ? "—" : !fit.TempInside && shown!.Temp is double t ? Math.Round(t).ToString("0") + "°C" : null;
            if (value == null && fit.LoadBelow)
            {
                var lr = ReferenceEquals(h, r.Cpu) ? r.CpuRows.FirstOrDefault(q => q.Key == "cpu.load") : r.GpuRows.FirstOrDefault(q => q.Key.EndsWith(".load"));
                if (lr != null) value = lr.Value + " %";
            }
            if (value != null)
            {
                var col = h == null ? pal.Label : Palette.Warned(set.TempGradient && !fit.TempInside && shown!.Temp is double tt ? Fx.TempColour(tt) : pal.Value, pal.TempK(h.Temp));
                ink.Text(value, x + 31 + lw + 9, mid + 5, Fonts.NumberBold, 15, h != null && fit.TempInside ? pal.Value : col, maxWidth: cw - lw - 48);
            }
            string nm = h?.Name ?? name ?? "";
            if (set.ShowHardwareNames && nm.Length > 0)
                ink.Text(ShortName(nm), x + cw / 2, b.Bottom - 8.5f, Fonts.LabelSemi, 12.5f, NameColour(pal.Label), Align.Center, maxWidth: cw - 20);
        }
        return true;
    }

    private void PaintHeroStrip(SKRect rr, bool topStrip)
    {
        if (rr.IsEmpty) return;
        // Group-specific edge tint shared by wide hardware and legacy designs.
        SKColor edge = design.IsLuxury() ? new SKColor(0xE8, 0xB4, 0x4A) : design.Family == Designs.Mechanics ? new SKColor(0xD0, 0x9A, 0x58) : new SKColor(0xC8, 0xD2, 0xDE);
        bool hot = set.Alarm && ((r.Cpu?.Temp >= set.AlarmTemp - 3) || (r.Gpu?.Temp >= set.AlarmTemp - 3));
        using var body = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(0, rr.Top), new SKPoint(0, rr.Bottom),
            new[] { edge.WithAlpha(34), new SKColor(255, 255, 255, 10), new SKColor(0, 0, 0, 40) }, new[] { 0f, .45f, 1f }, SKShaderTileMode.Clamp) };
        C.DrawRoundRect(rr, 8, 8, body);
        using var rim = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1, Shader = SKShader.CreateLinearGradient(new SKPoint(rr.Left, 0), new SKPoint(rr.Right, 0),
            new[] { edge.WithAlpha(0), edge.WithAlpha(170), edge.WithAlpha(60), edge.WithAlpha(170), edge.WithAlpha(0) }, null, SKShaderTileMode.Clamp) };
        C.DrawRoundRect(rr, 8, 8, rim);
        {   // a slow gleam runs along the metal edge every few seconds, like light on polished metal
            float cyc = 5.5f, run = 1.6f, tt = (g.T + (topStrip ? 0 : .45f)) % cyc;
            if (tt < run)
            {
                float u = tt / run; u = u * u * (3 - 2 * u);
                float gx = rr.Left - 60 + u * (rr.Width + 120), fade = MathF.Sin(MathF.PI * tt / run);
                var shine = SKColors.White.WithAlpha((byte)(235 * fade)); var warm = edge.WithAlpha((byte)(200 * fade));
                using var gleam = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.6f, Shader = SKShader.CreateLinearGradient(new SKPoint(gx - 55, 0), new SKPoint(gx + 55, 0),
                    new[] { warm.WithAlpha(0), warm, shine, warm, warm.WithAlpha(0) }, new[] { 0f, .35f, .5f, .65f, 1f }, SKShaderTileMode.Clamp) };
                C.DrawRoundRect(rr, 8, 8, gleam);
                using var sheen = new SKPaint { IsAntialias = true, Shader = SKShader.CreateLinearGradient(new SKPoint(gx - 40, rr.Top), new SKPoint(gx + 40, rr.Bottom),
                    new[] { SKColors.White.WithAlpha(0), SKColors.White.WithAlpha((byte)(22 * fade)), SKColors.White.WithAlpha(0) }, null, SKShaderTileMode.Clamp) };
                C.DrawRoundRect(rr, 8, 8, sheen);
            }
        }
        if (hot && topStrip)
        {
            float pulse = .55f + .45f * MathF.Sin(g.T * 4);
            using var glow = new SKPaint { IsAntialias = true, Color = new SKColor(255, 50, 30, (byte)(150 * pulse)), MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 7) };
            C.DrawRoundRect(rr, 8, 8, glow);
            using var fillHot = new SKPaint { IsAntialias = true, Color = new SKColor(255, 40, 20, (byte)(60 * pulse)) };
            C.DrawRoundRect(rr, 8, 8, fillHot);
            using var rimHot = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 1.2f, Color = new SKColor(255, 90, 60, (byte)(220 * pulse)) };
            C.DrawRoundRect(rr, 8, 8, rimHot);
        }
    }

    private void NoticeBlock(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, Palette.Gold, pal.Opacity);
        ink.Text("Temperatures are missing", b.Left + 16, b.MidY - 8, Fonts.LabelBold, 14, Palette.Gold);
        ink.Text("Start Sentinel as administrator and install PawnIO.", b.Left + 16, b.MidY + 14, Fonts.Label, 12, pal.Label, maxWidth: b.Width - 32);
    }

    /// <summary>The hero shape, with the extras some classic designs have: a soft glow, a light pool on the floor, floating,
    /// a slow sway in 3D, a comet and rising sparks. Each has its switch; the motion needs the animation to be on.</summary>
    private void HeroShape(SKRect box, Hero h)
    {
        string kind = design.Hero;
        bool own = kind is "cylinder" or "capsule" or "planet" or "snowglobe" or "geode" or "perfume" or "jellyfish";
        if (!own && !Fx.HasLiquid(design)) { HeroShapeCore(box, h); return; }
        float w = box.Width, hh = box.Height, cx = box.MidX, u = Math.Min(w / 166, hh / 208), tm = g.Animate ? g.T : 1.3f; int i = h.Tone == Tone.Gpu ? 1 : 0;
        bool anim = g.Animate, glow = set.FxGlow, sway = anim && set.Fx3DMotion, comet = anim && set.FxOrbits, sparks = anim && set.FxSparks;
        if (!glow && !sway && !comet && !sparks) { HeroShapeCore(box, h); return; }
        SKColor tc = Palette.Warned(set.TempGradient ? Fx.TempColour(h.Temp) : pal.Of(h.Tone), pal.TempK(h.Temp));
        float pul = anim ? .8f + .2f * MathF.Sin(tm * 2.4f + i) : .9f, floor = box.Bottom - 2;
        float cy = box.MidY, haloR = 0, poolR = 0, bob = 0, orbRx = 0, orbRy = 0, orbY = 0, orbRot = -9, riseW = 0, sparkR = 0; bool tilt = false, ring = true;
        switch (kind)
        {
            case "cylinder": { float cw = Math.Min(w * .78f, hh * .62f); poolR = cw * .6f; riseW = cw * .95f; break; }
            case "capsule": { float tw = Math.Min(w * .5f, hh * .42f); poolR = tw * .8f; orbRx = tw * .88f; orbRy = orbRx * .2f; orbY = box.Top + hh * .81f; orbRot = -6; break; }
            case "planet": { float pr = Math.Min(w * .33f, hh * .4f); haloR = pr * 1.9f; bob = 3.5f * u; tilt = true; orbRx = pr * 1.5f; orbRy = pr * .35f; orbY = cy; orbRot = -12; ring = false; break; }
            case "snowglobe": { float pr = Math.Min(w * .42f, (hh - 26) / 2.1f); cy = box.Top + pr + 4; haloR = pr * 1.6f; poolR = pr * .95f; sparkR = pr * .75f; break; }
            case "geode": { float pr = Math.Min(w * .46f, hh * .46f); haloR = pr * 1.5f; tilt = true; sparkR = pr * .8f; break; }
            case "perfume": { float pw = Math.Min(w * .72f, hh * .62f); poolR = pw * .6f; riseW = pw * .9f; break; }
            case "jellyfish": { cy = box.Top + hh * .45f; haloR = w * .58f; bob = 9 * u; riseW = w * .7f; break; }
            // every other glass with a liquid: the glow and the light pool; sparks rise where bubbles do
            default: { if (kind == "hydrometer") { float big = Math.Clamp(Math.Min(w * .3f, hh * .24f), 22, 52), small = big * .62f; floor -= small + small * .42f + 8; } poolR = Math.Min(w * .36f, hh * .3f); if (kind is "bubblecolumn" or "bubbler" or "fizz") riseW = Math.Min(w * .5f, hh * .4f); break; }
        }
        if (!sway) { bob = 0; tilt = false; } else bob *= MathF.Sin(tm * (kind == "jellyfish" ? 1.5f : 2) + i * 1.6f);
        Lux.Tq = tm; Lux.Orbits = comet; Lux.Sparks = sparks; Lux.Tilt3D = sway;
        if (glow && haloR > 0)
            using (var hp = new SKPaint { IsAntialias = true, Shader = SKShader.CreateRadialGradient(new SKPoint(cx, cy), haloR, new[] { Lux.A(tc, .30f * pul), Lux.A(tc, .10f * pul), Lux.A(tc, 0) }, null, SKShaderTileMode.Clamp) }) C.DrawCircle(cx, cy, haloR, hp);
        if (glow && poolR > 0)
        {
            using (var p1 = Lux.Soft(Lux.A(tc, .55f * pul), 7 * u, true)) C.DrawOval(new SKRect(cx - poolR, floor - 9 * u, cx + poolR, floor + 9 * u), p1);
            using (var p2 = Lux.Soft(Lux.A(Lux.Mix(tc, SKColors.White, .5f), .35f * pul), 4 * u, true)) C.DrawOval(new SKRect(cx - poolR * .7f, floor - 4 * u, cx + poolR * .7f, floor + 4 * u), p2);
        }
        float head = tm * 115 + i * 150;
        void Comet(bool front) { if (orbRx <= 0) return; C.Save(); C.Translate(cx, orbY + bob); C.Scale(u); Lux.Orbit(C, 0, 0, orbRx / u, orbRy / u, orbRot, tc, front, head, ring); C.Restore(); }
        Comet(false);
        C.Save(); C.Translate(0, bob);
        if (tilt) Lux.Tilt(C, cx, cy, 16 * MathF.Sin(tm * 1.4f + i * 1.7f), 10 * MathF.Cos(tm * 1.1f + i));
        if (glow)
        {
            // the picture once more, blurred and laid over itself: the bright liquid glows softly, the number stays sharp
            using var dim = SKColorFilter.CreateBlendMode(new SKColor(255, 255, 255, 88), SKBlendMode.DstIn);
            using var blur = SKImageFilter.CreateBlur(6 * u, 6 * u); using var soft = SKImageFilter.CreateColorFilter(dim, blur);
            using var both = SKImageFilter.CreateBlendMode(SKBlendMode.Screen, null, soft); using var lp = new SKPaint { ImageFilter = both };
            C.SaveLayer(new SKRect(box.Left - 30 * u, box.Top - 30 * u, box.Right + 30 * u, box.Bottom + 30 * u), lp); HeroShapeCore(box, h); C.Restore();
        }
        else HeroShapeCore(box, h);
        C.Restore();
        Comet(true);
        if (riseW > 0) { C.Save(); C.Translate(cx, floor); C.Scale(u); Lux.Rise(C, 0, -6, (box.Top + 10 * u - floor) / u, riseW / u, tc, 14, .9f, 31 + i * 17); C.Restore(); }
        if (sparks && sparkR > 0)
            for (int q = 0; q < 6; q++)
            {
                float tw = MathF.Pow(MathF.Max(0, MathF.Sin(tm * 2.6f + q * 1.9f + i)), 3); if (tw < .05f) continue;
                int slot = (int)(tm * .41f + q * .3f);
                Lux.Sparkle(C, cx + (Lux.Hash(q + i * 13 + slot) - .5f) * sparkR * 1.5f, cy + (Lux.Hash(q + 40 + i * 5 + slot) - .5f) * sparkR * 1.4f, (3 + 7 * tw) * u);
            }
    }

    private void HeroShapeCore(SKRect box, Hero h)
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
        const float labelW = RowLabelW, valueW = RowValueW, unitW = RowUnitW;
        float tx = x + labelW, tw = w - labelW - valueW - unitW;
        // a narrow column (many rows in a bar): no tube, and the label keeps clear of the value
        ink.Text(row.Label, x, y + 15, Fonts.Label, 13, pal.Label, maxWidth: tw > 20 ? labelW - 6 : Math.Max(24, w - unitW - Ink.Measure(row.Value, Fonts.NumberBold, 18) - 8));
        double k = pal.RowK(row);
        SKColor col = Palette.Warned(set.TempGradient && row.Unit == "°C" && row.Tone != Tone.Hot && double.TryParse(row.Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double tv) ? Fx.TempColour(tv) : pal.Of(row.Tone), k);
        if (tw > 20)
        {
            if (Lower3D && P3.Tube(tx + 4, y + 4, tw - 8, 15, (float)row.Fill, col, 0)) { }
            else if (LuxBars) LuxBar(tx, y + 5, tw, 13, (float)row.Fill, col);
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
            else if (LuxBars) Lux.Core(C, Lux.BarStyle(design.Hero), new SKRect(cx + 1, b.Top + 2, cx + cw - 1, b.Top + 2 + tubeH), (float)(v / 100), coreCol);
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
        // more rows than fit (a bar with many board sensors): side by side in columns
        int fit = Math.Max(1, (int)((b.Height - 32) / RowH)), cols = (rows.Count + fit - 1) / fit, per = (rows.Count + cols - 1) / cols;
        float colW = (b.Width - 28 - (cols - 1) * 14) / cols;
        for (int i = 0; i < rows.Count; i++) Row(b.Left + 14 + (i / per) * (colW + 14), b.Top + 28 + (i % per) * RowH, colW, rows[i]);
    }

    private void FansBlock(SKRect b)
    {
        // no fans here, only the integrated graphics: its rows like every other panel, without empty room for fans
        if (r.Fans.Count == 0 && r.IgpuRows.Count > 0 && !set.Horizontal) { ink.Owner = "igpu"; RowsBlock(b, "iGPU", Tone.Igpu, r.IgpuRows, null); ink.Owner = "fans"; return; }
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
        if (FanList)
        {
            // one row per fan: the name written in the tube, the rpm on the right
            // more than three fans: two columns, so the panel stays about as tall as before
            int n = r.Fans.Count, cols = FanCols, rows = (n + cols - 1) / cols; float rh = FanRowH, colW = (b.Width - 28 - (cols - 1) * 14) / cols;
            float valW = cols == 2 ? 62 : 84, tw = colW - valW;
            // a taller panel (full screen: panels share the height) spreads the rows a little and centres them
            float extra = Math.Max(0, b.Height - (34 + rows * rh + 4)), rowH = rh + Math.Min(extra / rows, 14), top = b.Top + 34 + (extra - (rowH - rh) * rows) / 2;
            for (int i = 0; i < n; i++)
            {
                FanRow f = r.Fans[i]; float tx = b.Left + 14 + (i / rows) * (colW + 14), right = tx + colW, y = top + (i % rows) * rowH + 13;
                if (Lower3D && P3.Tube(tx + 6, y - 10, tw - 10, 20, (float)f.Fill, pal.Of(Tone.Fan), i)) { }
                else if (LuxBars) LuxBar(tx, y - 7, tw, 14, (float)f.Fill, pal.Of(Tone.Fan));
                else if (GlassLower) g.Lying(tx, y - 10, tw, 20, (float)f.Fill, pal.Of(Tone.Fan), design.Effect);
                else g.Flat(tx, y - 10, tw, 20, (float)f.Fill, pal.Of(Tone.Fan));
                // the speed the board drives the fan at (34 %), beside the name when there is room (one column)
                string name = cols == 1 && f.Percent is double fp && f.Rpm > 0 ? $"{f.Label} · {fp:0} %" : f.Label;
                ink.Text(name, tx + (Lower3D ? 22 : 12), y + 4.5f, Fonts.LabelBold, 12, SKColors.White, halo: true, maxWidth: tw - 34);
                if (f.Rpm <= 0) ink.Text("stopped", right, y + 5, Fonts.Label, 12, pal.Label, Align.Right);
                else if (cols == 2) ink.Text(Math.Round(f.Rpm).ToString("0"), right, y + 5, Fonts.NumberBold, 15, pal.Value, Align.Right);
                else { ink.Text(Math.Round(f.Rpm).ToString("0"), right - 26, y + 5, Fonts.NumberBold, 17, pal.Value, Align.Right); ink.Text("rpm", right, y + 5, Fonts.Label, 12, pal.Label, Align.Right); }
            }
            return;
        }
        int per = FansPerRow(b.Width);
        float step = FanStep, x0 = 0;
        for (int i = 0; i < r.Fans.Count; i++)
        {
            FanRow f = r.Fans[i];
            float fx = b.Left + 14 + x0 + (i % per) * step, fy = b.Top + 30 + (i / per) * 92;
            if (Lower3D && P3.Fan(fx + 10, fy + 27, Math.Min(19, FanStep / 2 - 3), f.Rpm, pal.Of(Tone.Fan))) { }
            else if (RgbLower) Rgb.Fan(g, fx + 10, fy + 27, Math.Min(13, FanStep / 2 - 10), (float)f.Rpm);
            else if (GlassLower) g.Capsule(fx, fy, 20, 52, (float)f.Fill, pal.Of(Tone.Fan), design.Effect, i * 7);
            else { g.Flat(fx + 6, fy, 8, 52, 1, new SKColor(255, 255, 255, 16)); using var fg = Glass.FillPaint(pal.Of(Tone.Fan)); float hh = 52 * (float)f.Fill; C.DrawRoundRect(fx + 6, fy + 52 - hh, 8, hh, 4, 4, fg); }
            ink.Text(Math.Round(f.Rpm).ToString("0"), fx + 10, fy + 70, Fonts.NumberBold, 12.5f, f.Rpm > 0 ? pal.Value : pal.Label, Align.Center);
            ink.Text(f.Label, fx + 10, fy + 84, Fonts.Label, 11.5f, pal.Label, Align.Center, maxWidth: step - 2);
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
        // the same columns as every row: label, a tube of the same length, value and unit
        float x = b.Left + 14, w = b.Width - 28;
        Heading(x, cy + 5, "RAM", Tone.Ram);
        TubeAt(x, w, cy - 11.5f, (float)ram.Fill, pal.Of(Tone.Ram), 0);
        ink.Text(ram.Value, x + w - RowUnitW, cy + 6, Fonts.NumberBold, 18, pal.Value, Align.Right);
        ink.Text(r.RamTotal.Replace("/ ", "/"), x + w - RowUnitW + 5, cy + 6, Fonts.Label, 11.5f, pal.Label);
    }

    private const float RowLabelW = 96, RowValueW = 66, RowUnitW = 34;
    /// <summary>The tube of a row, the same length in every panel (CPU, GPU, board, RAM, network).</summary>
    private void TubeAt(float x, float w, float y, float fill, SKColor col, float speed)
    {
        float tx = x + RowLabelW, tw = w - RowLabelW - RowValueW - RowUnitW;
        if (tw <= 20) return;
        if (Lower3D && P3.Tube(tx + 4, y + 4, tw - 8, 15, fill, col, speed)) { }
        else if (LuxBars) LuxBar(tx, y + 5, tw, 13, fill, col);
        else if (GlassLower) g.Lying(tx, y + 4, tw, 15, fill, col, design.Effect == LiquidEffect.Glitter ? LiquidEffect.Glitter : LiquidEffect.Bubbles);
        else g.Flat(tx, y + 8, tw, 7, fill, col);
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
            else if (LuxBars) Lux.Drive(C, Lux.BarStyle(design.Hero), new SKRect(x, y + 4, x + 40, y + 4 + bh), (float)d.Fill, col);
            else if (GlassLower) g.Bottle(x, y + 4, 40, bh, (float)d.Fill, col, 31 + i);
            else { g.Flat(x + 14, y + 4, 12, bh, 1, new SKColor(255, 255, 255, 16)); using var fg = Glass.FillPaint(col); float hh = bh * (float)d.Fill; C.DrawRoundRect(x + 14, y + 4 + bh - hh, 12, hh, 6, 6, fg); }
            // smart download drops: while data comes in, drops fall into the first drive's glass
            float tx = x + 52, tw = cw - 58;
            float lw = ink.Text(d.Letters, tx, y + 22, Fonts.NumberBold, 16, col, maxWidth: tw * 0.5f);
            if (d.Temp is double t) ink.Text(Math.Round(t).ToString("0") + "°", tx + lw + 8, y + 22, Fonts.NumberBold, 16, pal.Value);
            ink.Text("R " + d.Read, tx, y + 44, Fonts.Label, 12.5f, pal.Value, maxWidth: tw);
            ink.Text("W " + d.Write, tx, y + 62, Fonts.Label, 12.5f, pal.Value, maxWidth: tw);
            ink.Text(Math.Round(d.Fill * 100).ToString("0") + "% used", tx, y + 80, Fonts.Label, 11.5f, pal.Label, maxWidth: tw);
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
            float x = b.Left + 14, w = b.Width - 28;
            if (Lower3D || !GlassLower || LuxBars) TubeAt(x, w, cy - 11.5f, (float)l.Fill, pal.Of(l.Tone), l.Speed);
            else g.Pipe(x + RowLabelW, cy - 8, w - RowLabelW - RowValueW - RowUnitW, 17, (float)l.Fill, pal.Of(l.Tone), l.Speed);
            int sp = l.Value.LastIndexOf(' ');
            string v = sp > 0 ? l.Value[..sp] : l.Value, u = sp > 0 ? l.Value[(sp + 1)..] : "";
            ink.Text(v, x + w - RowUnitW, cy + 6, Fonts.NumberBold, 18, pal.Value, Align.Right);
            ink.Text(u, x + w - RowUnitW + 5, cy + 6, Fonts.Label, 11.5f, pal.Label);
        }
        string? link = n.Link != null ? "Link " + n.Link : null;
        float roomForBoth = b.Width - 40;
        if (link != null && n.Today != null && Ink.Measure(link, Fonts.Label, 11.5f) + Ink.Measure(n.Today, Fonts.Label, 11.5f) > roomForBoth) link = null;
        if (link != null) ink.Text(link, b.Left + 14, b.Bottom - 12, Fonts.Label, 11.5f, pal.Label);
        if (n.Today != null) ink.Text(n.Today, b.Right - 14, b.Bottom - 12, Fonts.Label, 11.5f, pal.Label, Align.Right, maxWidth: b.Width - 28);
    }

    // ---------------------------------------------------------------- essentials
    /// <summary>Essentials: the lower part shows only the key values, large – temperature and load of the processor and
    /// the graphics card, memory, drives and network. Sensors that are switched off stay away here too.</summary>
    private bool EssentialsOn => set.Essentials && !set.Horizontal && !set.Fullscreen;
    private Row? CpuLoadRow => r.CpuRows.FirstOrDefault(x => x.Key == "cpu.load");
    private Row? GpuLoadRow => r.GpuRows.FirstOrDefault(x => x.Key.EndsWith(".load"));
    private int EssDrivesPerRow => r.Drives.Count > 4 ? 3 : Math.Min(2, Math.Max(1, r.Drives.Count));
    private List<Block> EssentialBlocks()
    {
        var list = new List<Block>();
        if (r.Cpu?.Temp is double || CpuLoadRow != null) list.Add(new("e-cpu", 92, 150, 0));
        if (r.Gpu?.Temp is double || GpuLoadRow != null) list.Add(new("e-gpu", 92, 150, 0));
        if (r.Ram != null) list.Add(new("e-ram", 62, 96, 0));
        if (r.Drives.Count > 0) { int rows = (int)Math.Ceiling(r.Drives.Count / (double)EssDrivesPerRow); list.Add(new("e-drives", 16 + rows * 60, 16 + rows * 92, 0)); }
        if (r.Net != null && (r.Net.Down != null || r.Net.Up != null)) list.Add(new("e-net", 78, 112, 0));
        return list;
    }
    /// <summary>The bar of an Essentials panel, in the style of the design's lower part.</summary>
    private void EssBar(float x, float y, float w, float fill, SKColor col)
    {
        if (w <= 20) return;
        if (Lower3D && P3.Tube(x + 4, y, w - 8, 15, fill, col, 0)) { }
        else if (LuxBars) LuxBar(x, y + 1, w, 13, fill, col);
        else if (GlassLower) g.Lying(x, y, w, 15, fill, col, design.Effect == LiquidEffect.Glitter ? LiquidEffect.Glitter : LiquidEffect.Bubbles);
        else g.Flat(x, y + 4, w, 7, fill, col);
    }
    /// <summary>The size for a value: as large as asked for, smaller when the widest value would not fit.</summary>
    private static float EssFit(string widest, SKTypeface tf, float size, float maxW) { float w = Ink.Measure(widest, tf, size); return w > maxW && w > 0 ? size * maxW / w : size; }

    private void EssChip(SKRect b, string title, Tone tone, Hero? hero, Row? load)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(tone), pal.Opacity);
        float x = b.Left + 14, w = b.Width - 28; bool hasT = hero?.Temp is double;
        Heading(x, b.Top + 22, title, tone, 13);
        bool bar = load != null && b.Height >= 84; float barY = b.Bottom - 26, bodyTop = b.Top + 28, bodyBot = bar ? barY - 6 : b.Bottom - 10;
        float big = Math.Clamp((bodyBot - bodyTop) * .98f, 26, 74), small = Math.Clamp(big * .58f, 20, 42);
        string main = hasT ? Math.Round(hero!.Temp!.Value).ToString("0") + "°" : load != null ? load.Value + " %" : "";
        string side = hasT && load != null ? load.Value + " %" : "";
        // room for the widest values, so nothing moves when a value gets one digit more
        float sideW = side.Length > 0 ? Ink.Measure("100 %", Fonts.NumberBold, small) + 16 : 0;
        big = EssFit(hasT ? "100°" : "100 %", Fonts.NumberBold, big, w - sideW);
        float baseY = bodyTop + (bodyBot - bodyTop) / 2 + big * .36f;
        double k = hasT ? pal.TempK(hero!.Temp) : load != null ? pal.LoadK(load.Fill) : 0;
        ink.Text(main, x, baseY, Fonts.NumberBold, big, Palette.Warned(pal.Value, k));
        if (side.Length > 0)
        {
            ink.Text("LOAD", b.Right - 14, baseY - small - 4, Fonts.LabelSemi, 11.5f, pal.Label, Align.Right);
            ink.Text(side, b.Right - 14, baseY, Fonts.NumberBold, small, Palette.Warned(pal.Value, pal.LoadK(load!.Fill)), Align.Right);
        }
        if (bar) EssBar(x, barY, w, (float)load!.Fill, Palette.Warned(pal.Of(hasT ? Tone.Load : tone), pal.LoadK(load.Fill)));
    }

    private void EssRam(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Ram), pal.Opacity);
        Row ram = r.Ram!; float x = b.Left + 14, w = b.Width - 28;
        bool bar = b.Height >= 74; float barY = b.Bottom - 26, bodyTop = b.Top + 8, bodyBot = bar ? barY - 4 : b.Bottom - 8;
        string total = r.RamTotal.Replace("/ ", "/"); float tw = Ink.Measure(total, Fonts.Label, 13);
        float big = EssFit("188.8", Fonts.NumberBold, Math.Clamp((bodyBot - bodyTop) * .8f, 24, 52), w - tw - 8 - 48);
        float baseY = bodyTop + (bodyBot - bodyTop) / 2 + big * .36f;
        Heading(x, baseY, "RAM", Tone.Ram, 13);
        ink.Text(total, b.Right - 14, baseY, Fonts.Label, 13, pal.Label, Align.Right);
        ink.Text(ram.Value, b.Right - 14 - tw - 8, baseY, Fonts.NumberBold, big, pal.Value, Align.Right);
        if (bar) EssBar(x, barY, w, (float)ram.Fill, pal.Of(Tone.Ram));
    }

    private void EssDrives(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Drive), pal.Opacity);
        int per = EssDrivesPerRow, rows = (int)Math.Ceiling(r.Drives.Count / (double)per);
        float rowH = (b.Height - 16) / Math.Max(1, rows), cw = (b.Width - 28) / per;
        float big = Math.Clamp(rowH - 44, 20, 46), used = 24 + big * .8f + 18, oy = Math.Max(0, (rowH - used - 2) / 2);
        for (int i = 0; i < r.Drives.Count; i++)
        {
            DriveRow d = r.Drives[i];
            float x = b.Left + 14 + (i % per) * cw, top = b.Top + 8 + (i / per) * rowH + oy; SKColor col = pal.Of(d.Tone);
            ink.Text(d.Letters, x, top + 18, Fonts.LabelBold, 13, col, maxWidth: cw - 12);
            bool hasT = d.Temp is double; string main = hasT ? Math.Round(d.Temp!.Value).ToString("0") + "°" : Math.Round(d.Fill * 100).ToString("0") + " %";
            float sz = EssFit(hasT ? "100°" : "100 %", Fonts.NumberBold, big, cw - 12);
            ink.Text(main, x, top + 24 + big * .8f, Fonts.NumberBold, sz, Palette.Warned(pal.Value, hasT ? pal.TempK(d.Temp) : 0));
            ink.Text(hasT ? Math.Round(d.Fill * 100).ToString("0") + "% used" : "used", x, top + 24 + big * .8f + 18, Fonts.Label, 12, pal.Label, maxWidth: cw - 8);
        }
    }

    private void EssNet(SKRect b)
    {
        PanelAt(b.Left, b.Top, b.Width, b.Height, pal.Of(Tone.Down), pal.Opacity);
        NetRow n = r.Net!;
        var lines = new List<(string Label, Tone Tone, string Value)>();
        if (n.Down != null) lines.Add(("DL", Tone.Down, n.Down));
        if (n.Up != null) lines.Add(("UP", Tone.Up, n.Up));
        float cw = (b.Width - 28) / Math.Max(1, lines.Count);
        float big = Math.Clamp(b.Height - 62, 20, 56), used = 26 + big * .8f + 18, oy = Math.Max(0, (b.Height - used - 10) / 2);
        for (int i = 0; i < lines.Count; i++)
        {
            var l = lines[i]; float x = b.Left + 14 + i * cw, top = b.Top + oy;
            int sp = l.Value.LastIndexOf(' '); string v = sp > 0 ? l.Value[..sp] : l.Value, u = sp > 0 ? l.Value[(sp + 1)..] : "";
            ink.Text(l.Label, x, top + 20, Fonts.LabelBold, 13, pal.Heading(l.Tone));
            ink.Text(v, x, top + 26 + big * .8f, Fonts.NumberBold, EssFit(v.Length > 5 ? v : "888.8", Fonts.NumberBold, big, cw - 14), pal.Value);
            ink.Text(u, x, top + 26 + big * .8f + 18, Fonts.Label, 12.5f, pal.Label);
        }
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
            else if (LuxBars) LuxBar(b.Left + 14, top + 3, tubeW, 14, (float)ram.Fill, pal.Of(Tone.Ram));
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
                else if (LuxBars) Lux.Drive(C, Lux.BarStyle(design.Hero), new SKRect(x, top + 6, x + 32, top + bh), (float)d.Fill, col);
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
