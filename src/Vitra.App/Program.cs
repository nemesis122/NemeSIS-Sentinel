using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace Vitra.App;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // fewer long garbage-collection pauses while the sidebar animates (those showed as a short jerk)
        System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
        using var mutex = new Mutex(true, "Local\\NemeSIS.Sentinel", out bool first);
        if (!first && args.Contains("--elevated"))
        {
            // The non-elevated copy is closing right now; wait for it.
            try { first = mutex.WaitOne(TimeSpan.FromSeconds(20)); } catch (AbandonedMutexException) { first = true; }
        }
        if (!first) return 0;
        // Administrator once: the first start asks Windows for administrator rights (UAC), later starts
        // go through a scheduled task and need no prompt. Without these rights CPU sensors are missing.
        if (OperatingSystem.IsWindows() && !args.Contains("--elevated") && !args.Contains("--demo") && !Platform.IsAdministrator)
        {
            var s = Vitra.Core.VitraSettings.Load(Vitra.Core.VitraSettings.DefaultPath(Platform.ExeFolder));
            if (s.AlwaysAdmin && (Platform.RunAdminTask() || Platform.TryStartElevated())) return 0;
        }
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Platform.Log(e.ExceptionObject as Exception, "fatal");
        TaskScheduler.UnobservedTaskException += (_, e) => { Platform.Log(e.Exception, "task"); e.SetObserved(); };
        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
    }

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<VitraApp>().UsePlatformDetect().WithInterFont();
}

public sealed class VitraApp : Application
{
    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark; // Sentinel is dark only.
        Name = "NemeSIS Sentinel";
        UseGold(this);
    }

    /// <summary>Switches, focus rings and selections in NemeSIS gold instead of the Windows accent.</summary>
    public static void UseGold(Application app)
    {
        var gold = Avalonia.Media.Color.Parse("#E8B44A");
        app.Resources["SystemAccentColor"] = gold;
        app.Resources["SystemAccentColorDark1"] = Avalonia.Media.Color.Parse("#C99A38");
        app.Resources["SystemAccentColorDark2"] = Avalonia.Media.Color.Parse("#A67E2C");
        app.Resources["SystemAccentColorDark3"] = Avalonia.Media.Color.Parse("#7F6022");
        app.Resources["SystemAccentColorLight1"] = Avalonia.Media.Color.Parse("#EEC46A");
        app.Resources["SystemAccentColorLight2"] = Avalonia.Media.Color.Parse("#F3D38E");
        app.Resources["SystemAccentColorLight3"] = Avalonia.Media.Color.Parse("#F8E3B4");
        app.Resources["ToggleSwitchKnobFillOn"] = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#111111"));
        app.Resources["ToggleSwitchKnobFillOnPointerOver"] = new Avalonia.Media.SolidColorBrush(Avalonia.Media.Color.Parse("#111111"));
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Dispatcher.UIThread.UnhandledException += (_, e) => { Platform.Log(e.Exception, "ui"); e.Handled = true; };
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            new Controller(desktop, desktop.Args?.Contains("--demo") == true).Start();
        base.OnFrameworkInitializationCompleted();
    }
}
