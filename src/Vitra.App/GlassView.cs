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
    private readonly DispatcherTimer frames;
    private Readout? readout;
    private VitraSettings settings;
    public bool Resting { get; set; }

    public event Action? SettingsRequested;
    /// <summary>The "start as administrator" button in the sidebar was clicked.</summary>
    public event Action? ElevateRequested;
    public event Action? DriverRequested;
    private static SKRect adminRect; // written on the render thread, read on the UI thread
    private static readonly object adminGate = new();

    public GlassView(VitraSettings settings)
    {
        this.settings = settings;
        frames = new DispatcherTimer(TimeSpan.FromMilliseconds(33), DispatcherPriority.Render, (_, _) => { if (!Resting && IsEffectivelyVisible) InvalidateVisual(); });
        ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Arrow);
        ToolTip.SetTip(this, null);
    }

    public void Apply(VitraSettings s)
    {
        settings = s;
        if (s.Animation) frames.Start(); else frames.Stop();
        InvalidateVisual();
    }

    public void Update(Readout r)
    {
        readout = r;
        if (!settings.Animation || Resting) InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        // A click on the logo or the clock opens the settings; a right click anywhere too.
        var p = e.GetPosition(this);
        SKRect ar; lock (adminGate) ar = adminRect;
        if (e.InitialPressMouseButton == MouseButton.Left && !ar.IsEmpty && ar.Contains((float)p.X, (float)p.Y)) { if (readout?.NeedsAdmin == false && readout.NeedsDriver) DriverRequested?.Invoke(); else ElevateRequested?.Invoke(); return; }
        if (e.InitialPressMouseButton == MouseButton.Right || (settings.Horizontal ? p.X < 80 : p.Y < 52)) SettingsRequested?.Invoke();
    }

    private static readonly Cursor Hand = new(StandardCursorType.Hand);
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        // the header (logo, clock, gear) is the settings button: show a hand there
        var p = e.GetPosition(this);
        SKRect ar; lock (adminGate) ar = adminRect;
        Cursor = (settings.Horizontal ? p.X < 80 : p.Y < 52) || (!ar.IsEmpty && ar.Contains((float)p.X, (float)p.Y)) ? Hand : Cursor.Default;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { frames.Stop(); base.OnDetachedFromVisualTree(e); }

    public override void Render(DrawingContext context)
    {
        if (readout == null) return;
        context.Custom(new Draw(new Rect(Bounds.Size), readout, settings, (float)clock.Elapsed.TotalSeconds, DateTime.Now.ToString("HH:mm")));
    }

    private sealed class Draw : ICustomDrawOperation
    {
        private readonly Readout r; private readonly VitraSettings s; private readonly float t; private readonly string time;
        public Draw(Rect bounds, Readout r, VitraSettings s, float t, string time) { Bounds = bounds; this.r = r; this.s = s; this.t = t; this.time = time; }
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
            try { var sc = new Scene(canvas, r, s, t, Logo); sc.Draw((float)Bounds.Width, (float)Bounds.Height, time); lock (adminGate) adminRect = sc.AdminButton; }
            catch (Exception e) { Platform.Log(e, "draw"); }
            finally { canvas.Restore(); }
        }
    }
}
