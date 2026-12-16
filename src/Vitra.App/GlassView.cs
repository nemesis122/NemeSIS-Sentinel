using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using SkiaSharp;
using Vitra.Core;
using Vitra.Render;

namespace Vitra.App;

/// <summary>The sidebar itself: one control that draws the whole design with Skia on the GPU.
/// Animated designs are redrawn about 30 times a second while visible; the animation rests when the
/// sidebar is hidden or a full-screen program covers its monitor.</summary>
public sealed class GlassView : Control
{
    private static SKImage? logo;
    public static SKImage? Logo => logo ??= LoadLogo();

    private static SKImage? LoadLogo()
    {
        try
        {
            using Stream s = AssetLoader.Open(new Uri("avares://Sentinel/Assets/nemesis-256.png"));
            using var ms = new MemoryStream(); s.CopyTo(ms);
            return SKImage.FromEncodedData(ms.ToArray());
        }
        catch { return null; }
    }

    private readonly Stopwatch clock = Stopwatch.StartNew();
    /// <summary>The animation clock: it runs at the chosen pace (Animation speed), and changing the pace never makes
    /// anything jump, because the clock only adds up the time that passed at the pace of that moment.</summary>
    private double animT, animLast = -1;
    private float AnimClock()
    {
        double now = clock.Elapsed.TotalSeconds;
        if (animLast >= 0) animT += Math.Clamp(now - animLast, 0, .5) * settings.TempoFactor;
        animLast = now; return (float)animT;
    }
    private readonly DispatcherTimer frames;
    private Readout? readout;
    private VitraSettings settings;
    public bool Resting { get; set; }

    public event Action? SettingsRequested;
    /// <summary>A right click on the sidebar: the quick menu.</summary>
    public event Action? MenuRequested;
    /// <summary>The "start as administrator" button in the sidebar was clicked.</summary>
    public event Action? ElevateRequested;
    public event Action? DriverRequested;
    private static SKRect adminRect; // written on the render thread, read on the UI thread
    private static readonly object adminGate = new();

    public GlassView(VitraSettings settings)
    {
        this.settings = settings;
        glassworksMotion = Designs.Get(settings.Design).IsRealSidebar();
        // fallback only: the frames normally come from the display's own refresh (see Tick)
        frames = new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, (_, _) => { if (!Resting && IsEffectivelyVisible) InvalidateVisual(); });
        ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Arrow);
        ToolTip.SetTip(this, null);
    }

    // Soft design change: for a moment the old design is drawn too, and the new one fades in over it.
    private VitraSettings? fadeSettings; private Readout? fadeReadout; private double fadeAt;
    private const double FadeTime = .6, GlassworksFadeTime = .23;
    // Sweep: after a design change every value goes to full scale and back in about one second (up .35 s, hold, down).
    private double sweepAt = -10;
    private const double SweepTime = 1.0;
    private Readout? Swept(Readout? r)
    {
        if (r == null || !settings.Animation || Resting) return r;
        double u = clock.Elapsed.TotalSeconds - sweepAt;
        if (u < 0 || u >= SweepTime) return r;
        static double E(double x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
        double k = u < .35 ? 1 - Math.Pow(1 - u / .35, 3) : u < .45 ? 1 : 1 - E((u - .45) / (SweepTime - .45));
        return ReadoutBlend.Sweep(r, k);
    }

    public void Apply(VitraSettings s)
    {
        bool sameShape = s.Edge == settings.Edge && s.Columns == settings.Columns && s.Fullscreen == settings.Fullscreen && s.Width == settings.Width && s.BarHeight == settings.BarHeight && s.BarRows == settings.BarRows;
        if (s.SoftDesignChange && s.Animation && !Resting && readout != null && s.Design != settings.Design && sameShape)
        { fadeSettings = settings; fadeReadout = Swept(Shown()); fadeAt = clock.Elapsed.TotalSeconds; }   // swept: the old design fades out from where it was, no jump
        else if (s.Design != settings.Design || !sameShape) { fadeSettings = null; fadeReadout = null; }
        if (s.DesignSweep && s.Animation && !Resting && readout != null && s.Design != settings.Design) sweepAt = clock.Elapsed.TotalSeconds;
        settings = s;
        glassworksMotion = Designs.Get(s.Design).IsRealSidebar();
        Animate(s.Animation);
        InvalidateVisual();
    }

    // Steady frames: drawn on the display's refresh (vsync), about 30 per second with even spacing. A plain timer
    // fires every 31 or 47 ms on Windows (15.6 ms ticks), which made the animations stutter.
    // 60 frames a second when the design draws fast enough (on a 60 Hz screen every refresh gets a new picture, so
    // nothing jitters); designs that take longer than about 11 ms per picture fall back to an even 30.
    private bool animating, slowFrames, glassworksMotion;
    private double lastFrame = -1;
    internal static double DrawMs = 8; // smoothed time of one picture, written on the render thread

    private void Animate(bool on)
    {
        if (on == animating) return;
        animating = on;
        if (!on) { frames.Stop(); return; }
        if (TopLevel.GetTopLevel(this) is { } top) top.RequestAnimationFrame(Tick); else frames.Start();
    }
    private void Tick(TimeSpan _)
    {
        if (!animating) return;
        double now = clock.Elapsed.TotalSeconds;
        // Hysteresis keeps borderline designs from switching refresh cadence every few frames.
        double renderMs = Volatile.Read(ref DrawMs);
        slowFrames = glassworksMotion ? (slowFrames ? renderMs >= 9 : renderMs > 14) : renderMs >= 11;
        double interval = (slowFrames ? 1.0 / 30 : 1.0 / 60) - (glassworksMotion ? .003 : .004);
        if (now - lastFrame >= interval && !Resting && IsEffectivelyVisible)
        {
            lastFrame = now;
            InvalidateVisual();
        }
        if (TopLevel.GetTopLevel(this) is { } top) top.RequestAnimationFrame(Tick); else { animating = false; Animate(true); }
    }
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (settings.Animation) { animating = false; frames.Stop(); Animate(true); }
    }

    // Smooth values: a new reading glides in over BlendTime instead of jumping.
    private Readout? from; private double changedAt;
    private const double BlendTime = .8;
    private Readout? Shown()
    {
        if (readout == null || from == null || !settings.Animation || Resting) return readout;
        double k = Math.Clamp((clock.Elapsed.TotalSeconds - changedAt) / BlendTime, 0, 1);
        return k >= 1 ? readout : ReadoutBlend.Blend(from, readout, settings.FxHeroMotion ? ReadoutBlend.Spring(k) : k * k * (3 - 2 * k));
    }

    public void Update(Readout r)
    {
        from = Shown() ?? r; changedAt = clock.Elapsed.TotalSeconds;
        readout = r;
        if (!settings.Animation || Resting) InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        // A click on the logo or the clock opens the settings; a right click anywhere opens the quick menu.
        var p = e.GetPosition(this);
        SKRect ar; lock (adminGate) ar = adminRect;
        if (e.InitialPressMouseButton == MouseButton.Left && !ar.IsEmpty && ar.Contains((float)p.X, (float)p.Y)) { if (readout?.NeedsAdmin == false && readout.NeedsDriver) DriverRequested?.Invoke(); else ElevateRequested?.Invoke(); return; }
        if (e.InitialPressMouseButton == MouseButton.Right) { if (MenuRequested != null) MenuRequested(); else SettingsRequested?.Invoke(); return; }
        if (OverSettingsHeader(p)) SettingsRequested?.Invoke();
    }

    private bool OverSettingsHeader(Point pointer) =>
        !settings.Horizontal || Designs.Get(settings.Design).IsRealSidebar()
            ? pointer.Y < 52 : pointer.X < 80;

    private static readonly Cursor Hand = new(StandardCursorType.Hand);
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        // the header (logo, clock, gear) is the settings button: show a hand there
        var p = e.GetPosition(this);
        SKRect ar; lock (adminGate) ar = adminRect;
        Cursor = OverSettingsHeader(p) || (!ar.IsEmpty && ar.Contains((float)p.X, (float)p.Y)) ? Hand : Cursor.Default;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { animating = false; frames.Stop(); base.OnDetachedFromVisualTree(e); }

    public override void Render(DrawingContext context)
    {
        var shown = Shown(); var heroShown = Swept(shown);
        if (shown == null) return;
        float fade = 1;
        if (fadeSettings != null)
        {
            double k = (clock.Elapsed.TotalSeconds - fadeAt) / (glassworksMotion ? GlassworksFadeTime : FadeTime);
            if (k >= 1 || Resting) { fadeSettings = null; fadeReadout = null; } else fade = (float)(k * k * (3 - 2 * k));
        }
        context.Custom(new Draw(new Rect(Bounds.Size), shown, settings, heroShown, AnimClock(), DateTime.Now.ToString("HH:mm"), fadeSettings, fadeReadout, fade));
    }

    private sealed class Draw : ICustomDrawOperation
    {
        private readonly Readout r; private readonly Readout? heroR; private readonly VitraSettings s; private readonly float t; private readonly string time;
        private readonly VitraSettings? oldS; private readonly Readout? oldR; private readonly float fade;
        public Draw(Rect bounds, Readout r, VitraSettings s, Readout? heroR, float t, string time, VitraSettings? oldS = null, Readout? oldR = null, float fade = 1) { Bounds = bounds; this.r = r; this.heroR = ReferenceEquals(heroR, r) ? null : heroR; this.s = s; this.t = t; this.time = time; this.oldS = oldS; this.oldR = oldR; this.fade = fade; }
        public Rect Bounds { get; }
        public bool HitTest(Point p) => Bounds.Contains(p);
        public bool Equals(ICustomDrawOperation? other) => false;
        public void Dispose() { }
        public void Render(ImmediateDrawingContext context)
        {
            var lease = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (lease == null) return;
            using var api = lease.Lease();
            SKCanvas canvas = api.SkCanvas;
            canvas.Save();
            Monitor.Enter(Scene.Gate);
            long t0 = Stopwatch.GetTimestamp();
            try
            {
                bool blend = oldS != null && oldR != null && fade < 1;
                if (blend)
                {
                    // the old design fades out, the new one fades in
                    using var po = new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * (1 - fade))) };
                    canvas.SaveLayer(po); canvas.Save();
                    try { new Scene(canvas, oldR!, oldS!, t, Logo).Draw((float)Bounds.Width, (float)Bounds.Height, time); } finally { canvas.Restore(); canvas.Restore(); }
                    using var pn = new SKPaint { Color = SKColors.White.WithAlpha((byte)(255 * fade)) };
                    canvas.SaveLayer(pn);
                }
                try { var sc = new Scene(canvas, r, s, t, Logo) { HeroReadout = heroR }; sc.Draw((float)Bounds.Width, (float)Bounds.Height, time); lock (adminGate) adminRect = sc.AdminButton; }
                finally { if (blend) canvas.Restore(); }
            }
            catch (Exception e) { Platform.Log(e, "draw"); }
            finally
            {
                double ms = Stopwatch.GetElapsedTime(t0).TotalMilliseconds;
                Volatile.Write(ref DrawMs, Volatile.Read(ref DrawMs) * .9 + Math.Min(ms, 60) * .1);
                Monitor.Exit(Scene.Gate); canvas.Restore();
            }
        }
    }
}
