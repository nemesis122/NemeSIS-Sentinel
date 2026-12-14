using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Avalonia.Threading;
using Vitra.Core;
using Vitra.Render;

namespace Vitra.App;

/// <summary>Reads the sensors once per interval on a background thread, builds the readout and hands it
/// to the sidebar; owns the tray icon, the settings and the settings window.</summary>
public sealed class Controller
{
    private readonly IClassicDesktopStyleApplicationLifetime desktop;
    private readonly string settingsPath;
    private readonly ISnapshotSource source;
    private readonly SensorHold hold = new();
    private readonly ReadoutBuilder builder = new();
    private readonly AlarmWatch alarm = new();
    private AlarmWindow? alarmWindow;
    private readonly DispatcherTimer timer = new();
    private readonly bool demo;
    private VitraSettings settings;
    private SidebarWindow? window;
    private SettingsWindow? settingsWindow;
    private TrayIcon? tray;
    private bool reading;
    private PhoneServer? phone;
    /// <summary>The address to open on the phone while the phone view runs, a note when it could not start, or null when it is off.</summary>
    public string? PhoneAddress => phone == null || !settings.PhoneView ? null : phone.Error ?? (phone.Running ? $"http://{PhoneServer.LocalAddress() ?? "<address of this PC>"}:{phone.Port}" : null);
    public bool PhoneFailed => phone?.Error != null && settings.PhoneView;

    /// <summary>Writes every sensor LibreHardwareMonitor and OpenHardwareMonitor see (with values) to a text file next
    /// to the settings and opens it: to find out why a fan or sensor is missing.</summary>
    public void SaveSensorReport()
    {
        if (source is not ISensorReport rep) return;
        try
        {
            string text = rep.Report(), file = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(settingsPath) ?? Platform.ExeFolder, "sentinel-sensors.txt");
            System.IO.File.WriteAllText(file, text);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file) { UseShellExecute = true });
        }
        catch (Exception e) { Platform.Log(e, "report"); }
    }

    public Snapshot? Last { get; private set; }
    public Readout? LastReadout { get; private set; }
    public string SettingsPath => settingsPath;
    public bool Demo => demo;
    public string SourceText => source is WindowsSource ws && ws.Paused ? "AIDA64 / HWiNFO (LHM and OHM paused)" : "LibreHardwareMonitor + OpenHardwareMonitor";

    public Controller(IClassicDesktopStyleApplicationLifetime desktop, bool demo)
    {
        this.desktop = desktop;
        this.demo = demo || !OperatingSystem.IsWindows();
        settingsPath = VitraSettings.DefaultPath(Platform.ExeFolder);
        settings = VitraSettings.Load(settingsPath);
        source = this.demo ? new DemoProfileSource() : new WindowsSource(Platform.IsAdministrator, () => settings.SensorSource, () => settings.KnownFans.ToArray(), () => settings.ShowStoppedFans);
    }

    public void Start()
    {
        // smart boot fill: the glasses pour full in the first seconds after start
        var boot = System.Diagnostics.Stopwatch.StartNew(); Vitra.Render.SmartFx.BootClock = () => (float)boot.Elapsed.TotalSeconds;
        CreateTray();
        window = new SidebarWindow(settings);
        window.View.SettingsRequested += OpenSettings;
        window.View.ElevateRequested += () => { if (Platform.TryStartElevated()) { window?.Release(); Environment.Exit(0); } };
        window.View.DriverRequested += InstallPawnIo;
        window.Apply(settings);
        window.Show();
        phone = new PhoneServer(() => LastReadout, () => settings);
        phone.Apply(settings.PhoneView, settings.PhonePort);
        if (!demo && settings.AlwaysAdmin && Platform.IsAdministrator) Task.Run(Platform.EnsureAdminTask);
        if (!demo && Platform.IsAdministrator) Task.Run(Platform.FixAutostartPath);
        timer.Tick += (_, _) => Tick();
        timer.Interval = TimeSpan.FromMilliseconds(settings.IntervalMs);
        timer.Start();
        Tick();
        if (!settings.FirstRunDone) DispatcherTimer.RunOnce(OpenSettings, TimeSpan.FromSeconds(2));
    }

    private async void Tick()
    {
        if (reading) return;
        reading = true;
        try
        {
            window?.CheckFullscreen();
            bool shown = window?.IsVisible == true && window.View.Resting == false;
            var interval = TimeSpan.FromMilliseconds(shown ? settings.IntervalMs : Math.Max(settings.IntervalMs, 5000));
            if (timer.Interval != interval) timer.Interval = interval;
            Snapshot snap = await Task.Run(source.Read);
            snap = hold.Apply(snap);
            Last = snap;
            int knownBefore = settings.KnownFans.Count;
            bool firstRun = !settings.FirstRunDone;
            Readout r = builder.Build(snap, settings);
            if (firstRun)
            {
                // Defaults are written once, on the very first start; later the user's choice always stays.
                settings.SeedDefaults(r.Found.Select(f => f.Key));
                r = builder.Build(snap, settings);
                Save();
            }
            else if (settings.KnownFans.Count != knownBefore) Save();
            Alert(r);
            r.NeedsAdmin = NeedsAdminFor(snap); r.NeedsDriver = NeedsDriver;
            LastReadout = r;
            window?.View.Update(r);
            settingsWindow?.Refresh(r);
        }
        catch (Exception e) { Platform.Log(e, "tick"); }
        finally { reading = false; }
    }

    public VitraSettings Settings => settings;
    private bool NeedsAdminFor(Snapshot snapshot) =>
        !demo && OperatingSystem.IsWindows() && !Platform.IsAdministrator &&
        ((settings.IsOn("cpu.temp") && snapshot.Cpu?.Temperature == null && source is WindowsSource { Paused: false }) ||
         (Designs.Get(settings.Design).IsRealSidebar() && settings.IsOn("drive.c") && snapshot.SystemVolumeAccessDenied));
    private bool NeedsDriver => !demo && OperatingSystem.IsWindows() && settings.PawnIoHint && !PawnIo.Installed;

    /// <summary>"Install PawnIO" in the sidebar or the settings: downloads the official signed installer and
    /// opens it. When the driver is in, Sentinel restarts so the sensor library loads it.</summary>
    public async void InstallPawnIo()
    {
        if (demo || PawnIo.Busy) return;
        string? err = await PawnIo.InstallAsync();
        if (err == null) { window?.Release(); Platform.Restart(); return; }
        if (err != "Cancelled") PawnIo.OpenWebsite();
    }

    /// <summary>Overheat alarm: marks the readout (red frame and notice in the sidebar) and, at most every
    /// five minutes, shows a notice in the corner of the monitor with the Windows warning sound.</summary>
    private void Alert(Readout r)
    {
        string? notice = alarm.Check(r, settings, DateTime.Now);
        r.Alarm = alarm.Active;
        if (notice == null) return;
        try
        {
            if (settings.AlarmSound) AlarmWindow.Sound();
            alarmWindow?.Close();
            alarmWindow = new AlarmWindow(notice, settings.AlarmTemp, settings.AlarmSeconds);
            alarmWindow.Closed += (_, _) => alarmWindow = null;
            alarmWindow.Show();
        }
        catch (Exception e) { Platform.Log(e, "alarm"); }
    }

    /// <summary>One reading without windows or tray (for the screenshot tool).</summary>
    public void ReadOnce()
    {
        Snapshot snap = hold.Apply(source.Read());
        Last = snap;
        LastReadout = builder.Build(snap, settings);
        settings.SeedDefaults(LastReadout.Found.Select(f => f.Key));
        LastReadout = builder.Build(snap, settings);
    }

    /// <summary>Settings changes made by the screenshot tool are not written to disk.</summary>
    public bool ReadOnlySettings { get; set; }

    /// <summary>Called by the settings window after every change.</summary>
    public void Apply(VitraSettings s)
    {
        s.Clamp();
        if (!demo && s.AlwaysAdmin != settings.AlwaysAdmin)
        {
            if (!s.AlwaysAdmin) Task.Run(Platform.RemoveAdminTask);
            else if (Platform.IsAdministrator) Task.Run(Platform.EnsureAdminTask);
        }
        settings = s;
        Save();
        window?.Apply(s);
        if (s.PhoneView) phone ??= new PhoneServer(() => LastReadout, () => settings);
        phone?.Apply(s.PhoneView, s.PhonePort);
        if (Last != null) { LastReadout = builder.Build(Last, s); LastReadout.Alarm = s.Alarm ? alarm.Active : null; LastReadout.NeedsAdmin = NeedsAdminFor(Last); LastReadout.NeedsDriver = NeedsDriver; window?.View.Update(LastReadout); }
        timer.Interval = TimeSpan.FromMilliseconds(s.IntervalMs);
    }

    public void Save()
    {
        if (ReadOnlySettings) return;
        try { settings.Save(settingsPath); } catch (Exception e) { Platform.Log(e, "save settings"); }
    }

    public void OpenSettings()
    {
        if (settingsWindow != null) { settingsWindow.Activate(); return; }
        settingsWindow = new SettingsWindow(this);
        settingsWindow.Closed += (_, _) => settingsWindow = null;
        settingsWindow.Show();
        if (LastReadout != null) settingsWindow.Refresh(LastReadout);
    }

    private void CreateTray()
    {
        var menu = new NativeMenu();
        var open = new NativeMenuItem("Settings"); open.Click += (_, _) => OpenSettings();
        var show = new NativeMenuItem("Show / hide Sentinel"); show.Click += (_, _) => { if (window == null) return; if (window.IsVisible) window.Hide(); else window.Show(); };
        var admin = new NativeMenuItem("Restart as administrator") { IsEnabled = !Platform.IsAdministrator && !demo }; admin.Click += (_, _) => { window?.Release(); Platform.RestartElevated(); };
        var exit = new NativeMenuItem("Exit"); exit.Click += (_, _) => Exit();
        menu.Items.Add(open); menu.Items.Add(show); menu.Items.Add(admin); menu.Items.Add(new NativeMenuItemSeparator()); menu.Items.Add(exit);
        tray = new TrayIcon { ToolTipText = "NemeSIS Sentinel", Menu = menu };
        tray.Icon = SentinelIcon.Load();
        tray.Clicked += (_, _) => OpenSettings();
        TrayIcon.SetIcons(Application.Current!, new TrayIcons { tray });
    }

    public void Exit()
    {
        timer.Stop();
        Save();
        window?.Release();
        tray?.Dispose();
        phone?.Dispose();
        source.Dispose();
        desktop.Shutdown();
    }

    /// <summary>The demo PC (for --demo and for running on systems other than Windows).</summary>
    private sealed class DemoProfileSource : ISnapshotSource
    {
        private int tick;
        public Snapshot Read() => Profiles.Get("amd-nvidia", tick++) with { Time = DateTime.Now };
        public void Dispose() { }
    }
}
