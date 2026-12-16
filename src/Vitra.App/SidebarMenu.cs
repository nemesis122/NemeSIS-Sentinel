using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Vitra.Core;

namespace Vitra.App;

/// <summary>The quick menu on a right click on the sidebar: designs, favourites, position, animation,
/// hide for a while, settings and exit, in dark glass with gold, without opening the settings.</summary>
public static class SidebarMenu
{
    private static readonly IBrush Glass = new SolidColorBrush(Color.Parse("#F00E1218")), Edge = new SolidColorBrush(Color.Parse("#2C3540")),
        Ink = new SolidColorBrush(Color.Parse("#E8EDF2")), Soft = new SolidColorBrush(Color.Parse("#9AA6B2")), Gold = new SolidColorBrush(Color.Parse("#E8B44A")),
        Hover = new SolidColorBrush(Color.Parse("#1A222C")), Faint = new SolidColorBrush(Color.Parse("#6F7B88"));
    private static readonly Dictionary<string, Bitmap?> previews = new();

    public static ContextMenu Build(Controller c)
    {
        var s = c.Settings;
        var current = Designs.Get(s.Design);
        var menu = new ContextMenu
        {
            Background = Glass, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14),
            Padding = new Thickness(8), MinWidth = 300, Placement = PlacementMode.Pointer,
        };
        // the submenus take the same glass and gold from these theme resources
        foreach (var (key, value) in new (string, object)[]
        {
            ("MenuFlyoutPresenterBackground", Glass), ("MenuFlyoutPresenterBorderBrush", Edge), ("MenuFlyoutItemBackgroundPointerOver", Hover),
            ("MenuFlyoutItemBackgroundPressed", Hover), ("MenuFlyoutItemForeground", Ink), ("MenuFlyoutItemForegroundPointerOver", Ink),
            ("MenuFlyoutItemKeyboardAcceleratorTextForeground", Faint), ("MenuFlyoutItemKeyboardAcceleratorTextForegroundPointerOver", Gold),
            ("MenuFlyoutSubItemChevron", Faint), ("MenuFlyoutSubItemChevronSubMenuOpened", Gold), ("MenuFlyoutSubItemBackgroundSubMenuOpened", Hover),
            ("OverlayCornerRadius", new CornerRadius(14)),
        }) menu.Resources[key] = value;

        // header: logo, name and the design now shown
        var logo = new Image { Width = 30, Height = 30, Source = new Bitmap(AssetLoader.Open(new Uri("avares://Sentinel/Assets/nemesis-256.png"))) };
        var title = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 1, Children =
        {
            new TextBlock { Text = "NemeSIS Sentinel", Foreground = Gold, FontSize = 16, FontWeight = FontWeight.SemiBold },
            new TextBlock { Text = $"{current.Name} · {current.Group()}", Foreground = Soft, FontSize = 11.5, MaxWidth = 230, TextTrimming = TextTrimming.CharacterEllipsis },
        } };
        menu.Items.Add(new MenuItem { Header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { logo, title } }, IsHitTestVisible = false, Padding = new Thickness(6, 6, 6, 8) });
        menu.Items.Add(new Separator());

        menu.Items.Add(Item("›", "Next design", () => c.StepDesign(1)));
        menu.Items.Add(Item("‹", "Previous design", () => c.StepDesign(-1)));

        var favs = new MenuItem { Header = Label("★", "Favourites"), Foreground = Ink, Padding = new Thickness(10, 8) };
        var list = s.Favourites.Where(id => Designs.All.Any(d => d.Id == id)).Select(Designs.Get).ToList();
        if (list.Count == 0) favs.Items.Add(new MenuItem { Header = new TextBlock { Text = "No favourites yet – add the design you see", Foreground = Soft, FontSize = 13 }, IsHitTestVisible = false });
        foreach (var d in list) favs.Items.Add(Favourite(c, d, d.Id == s.Design));
        menu.Items.Add(favs);
        menu.Items.Add(Item(c.IsFavourite ? "★" : "☆", c.IsFavourite ? "Remove from favourites" : "Add to favourites", c.ToggleFavourite));
        menu.Items.Add(Item("⤨", "Surprise me", c.SurpriseDesign));
        menu.Items.Add(new Separator());

        var place = new MenuItem { Header = Label("▣", "Position"), Foreground = Ink, Padding = new Thickness(10, 8) };
        foreach (var (name, edge) in new (string, Vitra.Core.Edge?)[] { ("Left", Vitra.Core.Edge.Left), ("Right", Vitra.Core.Edge.Right), ("Top", Vitra.Core.Edge.Top), ("Bottom", Vitra.Core.Edge.Bottom), ("Fullscreen", null) })
        {
            bool on = edge == null ? s.Fullscreen : !s.Fullscreen && s.Edge == edge;
            place.Items.Add(Choice(name, on, () => c.SetPlace(edge)));
        }
        menu.Items.Add(place);
        var pace = new MenuItem { Header = Label("≈", "Animation"), Foreground = Ink, Padding = new Thickness(10, 8) };
        foreach (var (name, tempo) in new[] { ("Still", "still"), ("Calm", "slow"), ("Normal", "normal"), ("Lively", "fast") })
            pace.Items.Add(Choice(name, c.Liveliness == tempo, () => c.SetLiveliness(tempo)));
        menu.Items.Add(pace);
        menu.Items.Add(Item("◐", "Hide for 10 minutes", () => c.HideFor(TimeSpan.FromMinutes(10))));
        menu.Items.Add(new Separator());
        menu.Items.Add(Item("⚙", "Settings…", c.OpenSettings));
        menu.Items.Add(Item("✕", "Exit Sentinel", c.Exit));
        return menu;
    }

    private static Control Label(string icon, string text) => new StackPanel
    {
        Orientation = Orientation.Horizontal, Spacing = 12, Children =
        {
            new TextBlock { Text = icon, Foreground = Gold, Width = 18, TextAlignment = TextAlignment.Center, FontSize = 15, VerticalAlignment = VerticalAlignment.Center },
            new TextBlock { Text = text, FontSize = 14.5, VerticalAlignment = VerticalAlignment.Center },
        }
    };

    private static MenuItem Item(string icon, string text, Action click)
    {
        var item = new MenuItem { Header = Label(icon, text), Foreground = Ink, Padding = new Thickness(10, 8) };
        item.Click += (_, _) => Run(click);
        return item;
    }

    private static MenuItem Choice(string text, bool on, Action click)
    {
        var item = new MenuItem
        {
            Header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children =
            {
                new TextBlock { Text = on ? "●" : "", Foreground = Gold, Width = 14, FontSize = 10, VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Text = text, FontSize = 14, Foreground = on ? Gold : Ink, VerticalAlignment = VerticalAlignment.Center },
            } },
            Padding = new Thickness(10, 7), MinWidth = 170,
        };
        item.Click += (_, _) => Run(click);
        return item;
    }

    private static MenuItem Favourite(Controller c, Vitra.Core.Design d, bool now)
    {
        var pic = new Border
        {
            Width = 60, Height = 52, CornerRadius = new CornerRadius(7), ClipToBounds = true, BorderBrush = now ? Gold : Edge, BorderThickness = new Thickness(1),
            Child = new Image { Source = WizardWindow.Top(Preview(d.Id), 52.0 / 60), Stretch = Stretch.UniformToFill },
        };
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 2, Children =
        {
            new TextBlock { Text = d.Name, FontSize = 14, Foreground = now ? Gold : Ink, FontWeight = now ? FontWeight.SemiBold : FontWeight.Normal },
            new TextBlock { Text = now ? d.Group() + " · now" : d.Group(), FontSize = 11.5, Foreground = Soft },
        } };
        var item = new MenuItem { Header = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { pic, text } }, Padding = new Thickness(6), MinWidth = 280 };
        item.Click += (_, _) => Run(() => c.ShowDesign(d.Id));
        return item;
    }

    /// <summary>The small picture of a design: the preview shipped with the app.</summary>
    private static Bitmap? Preview(string id)
    {
        if (previews.TryGetValue(id, out var b)) return b;
        try
        {
            using var stream = AssetLoader.Open(new Uri($"avares://Sentinel/Assets/Thumbs/{id}.webp"));
            b = Bitmap.DecodeToWidth(stream, 120, BitmapInterpolationMode.HighQuality);
        }
        catch (Exception e) { Platform.Log(e, "menu preview"); b = null; }
        return previews[id] = b;
    }

    private static void Run(Action a) { try { a(); } catch (Exception e) { Platform.Log(e, "menu"); } }
}
