using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public static class GameArt
{
    public static string ResolveCover(AppDataStore store, GameMetadata game)
    {
        foreach (var p in new[] { game.CoverArtPath, game.HeaderImagePath, game.BackgroundArtPath })
        {
            var r = store.ResolveGameArt(p);
            if (!string.IsNullOrEmpty(r) && File.Exists(r)) return r;
        }
        if (!string.IsNullOrWhiteSpace(game.SteamAppId))
        {
            var b = AppPaths.FindAsset($"Assets/GameArt/Steam/{game.SteamAppId}/cover.jpg")
                    ?? AppPaths.FindAsset($"Assets/GameArt/Steam/{game.SteamAppId}/header.jpg");
            if (b != null) return b;
            foreach (var name in new[] { "cover.jpg", "header.jpg" })
            {
                var s = Path.Combine(AppPaths.SteamCacheFolder, "Art", game.SteamAppId, name);
                if (File.Exists(s)) return s;
            }
        }
        return string.Empty;
    }

    public static string ResolveHeader(AppDataStore store, GameMetadata game)
    {
        foreach (var p in new[] { game.HeaderImagePath, game.BackgroundArtPath, game.CoverArtPath })
        {
            var r = store.ResolveGameArt(p);
            if (!string.IsNullOrEmpty(r) && File.Exists(r)) return r;
        }
        if (!string.IsNullOrWhiteSpace(game.SteamAppId))
        {
            var b = AppPaths.FindAsset($"Assets/GameArt/Steam/{game.SteamAppId}/header.jpg")
                    ?? AppPaths.FindAsset($"Assets/GameArt/Steam/{game.SteamAppId}/hero.jpg");
            if (b != null) return b;
        }
        return string.Empty;
    }

    public static string ResolveHero(AppDataStore store, GameMetadata game)
    {
        foreach (var p in new[] { game.BackgroundArtPath, game.HeaderImagePath, game.CoverArtPath })
        {
            var r = store.ResolveGameArt(p);
            if (!string.IsNullOrEmpty(r) && File.Exists(r)) return r;
        }
        if (!string.IsNullOrWhiteSpace(game.SteamAppId))
        {
            var b = AppPaths.FindAsset($"Assets/GameArt/Steam/{game.SteamAppId}/hero.jpg")
                    ?? AppPaths.FindAsset($"Assets/GameArt/Steam/{game.SteamAppId}/header.jpg")
                    ?? AppPaths.FindAsset($"Assets/GameArt/Steam/{game.SteamAppId}/cover.jpg");
            if (b != null) return b;
        }
        return string.Empty;
    }

    public static string ResolveLogo(AppDataStore store, GameMetadata game)
    {
        var r = store.ResolveGameArt(game.LogoImagePath);
        if (!string.IsNullOrEmpty(r) && File.Exists(r)) return r;
        if (!string.IsNullOrWhiteSpace(game.SteamAppId))
        {
            var b = AppPaths.FindAsset($"Assets/GameArt/Steam/{game.SteamAppId}/logo.png");
            if (b != null) return b;
        }
        return string.Empty;
    }
}

/// <summary>Vertical game cover card with focus highlight, title, favorite and source badges.</summary>
public sealed class CoverCardVisual : Control
{
    public GameMetadata? Game { get; set; }
    public string CoverPath { get; set; } = string.Empty;
    public bool IsHighlighted { get; set; }
    public bool InTray { get; set; }
    public bool Compact { get; set; }
    public bool OnShelf { get; set; }

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 2 || h <= 2) return;
        if (OnShelf)
        {
            RenderShelfCover(ctx, w, h);
            return;
        }
        double radius = 4;
        var area = new Rect(0, 0, w, h);
        ctx.FillRectangle(Ui.VGradient(Color.Parse("#FF1F2528"), Color.Parse("#FF0E1113")), area, radius, radius);
        var bmp = BitmapCache.Get(CoverPath);
        using (ctx.PushClip(new RoundedRect(area, radius)))
        {
            if (bmp != null)
            {
                Draw.DrawImageCover(ctx, bmp, new Rect(0, 0, w, h));
            }
            else
            {
                var top = Color.FromRgb(36, 96, 52);
                var bottom = Color.FromRgb(12, 18, 22);
                if (Game != null)
                {
                    int hash = (Game.Title ?? "?").GetHashCode() & int.MaxValue;
                    var hue = Color.FromRgb((byte)(40 + hash % 110), (byte)(70 + hash / 7 % 100), (byte)(80 + hash / 13 % 110));
                    top = Ui.Blend(hue, Colors.Black, 0.25);
                    bottom = Ui.Blend(hue, Colors.Black, 0.75);
                }
                var g = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative)
                };
                g.GradientStops.Add(new GradientStop(top, 0));
                g.GradientStops.Add(new GradientStop(bottom, 1));
                ctx.FillRectangle(g, area);
                IconRenderer.Draw(ctx, "gamepad", w * 0.5, h * 0.4, Math.Min(w, h) * 0.34, Ui.B("#40FFFFFF"));
                string initial = string.IsNullOrWhiteSpace(Game?.Title) ? "?" : Game!.Title[..1].ToUpperInvariant();
                Draw.TextAt(ctx, initial, 0, h * 0.38 + Math.Min(w, h) * 0.14, 15, Ui.B("#70FFFFFF"), FontWeight.SemiBold, w, TextAlignment.Center);
            }
            // bottom title scrim
            double stripH = Compact ? 46 : 64;
            var shade = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
            };
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0));
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(215, 0, 0, 0), 1));
            ctx.FillRectangle(shade, new Rect(0, h - stripH, w, stripH));
            if (Game != null)
            {
                var title = Draw.Text(Game.Title ?? "", Compact ? 13.5 : 14.5, Brushes.White, FontWeight.SemiBold, w - 20);
                ctx.DrawText(title, new Point(10, h - title.Height - 10));
                if (!Compact)
                {
                    string sub = Game.IsSteamGame ? "Steam" : "Manual";
                    if (Game.Genre.Length > 0) sub += " · " + Game.Genre;
                    var sft = Draw.Text(sub, 11.5, Ui.B("#BFFFFFFF"), FontWeight.Normal, w - 20);
                    ctx.DrawText(sft, new Point(10, h - 24));
                }
            }
            // badges
            double bx = 8;
            if (Game != null)
            {
                var source = Game.IsSteamGame ? "STEAM" : (string.Equals(Game.LaunchType, "Url", StringComparison.OrdinalIgnoreCase) ? "WEB" : "GAME");
                var sft = Draw.Text(source, 10, Brushes.White, FontWeight.Bold);
                double bw = sft.Width + 12;
                ctx.FillRectangle(new SolidColorBrush(Color.FromArgb(190, 8, 30, 44)), new Rect(bx, 8, bw, 18), 3, 3);
                ctx.DrawText(sft, new Point(bx + 6, 10.5));
            }
            if (Game?.IsFavorite == true)
            {
                Draw.Circle(ctx, w - 18, 18, 11, new SolidColorBrush(Color.FromArgb(180, 0, 0, 0)));
                IconRenderer.Draw(ctx, "star", w - 18, 18, 13, Ui.B("#FFFFD24A"));
            }
            if (InTray)
            {
                Draw.Circle(ctx, w - (Game?.IsFavorite == true ? 42 : 18), 18, 11, new SolidColorBrush(Color.FromArgb(180, 0, 0, 0)));
                IconRenderer.Draw(ctx, "disc", w - (Game?.IsFavorite == true ? 42 : 18), 18, 13, Ui.B("#FF9AD7FF"));
            }
        }
        if (IsHighlighted)
        {
            var pen = new Pen(Brushes.White, 2.6);
            ctx.DrawRectangle(null, pen, new Rect(1.3, 1.3, w - 2.6, h - 2.6), radius, radius);
            ctx.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(120, 255, 255, 255)), 1), new Rect(4.5, 4.5, w - 9, h - 9), 2.5, 2.5);
        }
        else
        {
            ctx.DrawRectangle(null, new Pen(Ui.B("#30FFFFFF"), 1), new Rect(0.5, 0.5, w - 1, h - 1), radius, radius);
        }
    }

    private void RenderShelfCover(DrawingContext ctx, double w, double h)
    {
        ctx.FillRectangle(Ui.B("#F4F4F4"), new Rect(0, 0, w, h));
        var art = new Rect(6, 5, w - 12, h - 89);
        ctx.FillRectangle(Ui.B("#303638"), art);
        var cover = BitmapCache.Get(CoverPath);
        if (cover != null) Draw.DrawImageCover(ctx, cover, art);
        else IconRenderer.Draw(ctx, "gamepad", w / 2, art.Height * .55, 58, Ui.B("#DCE4E6"));
        if (Game == null) return;
        Draw.TextAt(ctx, Game.Title, 14, h - 69, 17, Ui.B("#555555"), FontWeight.SemiBold, w - 28, wrap: true);
        string subtitle = Game.IsSteamGame ? "Steam" : "Manual";
        if (Game.IsFavorite) subtitle += "  ★";
        if (InTray) subtitle += "  ·  Tray";
        Draw.TextAt(ctx, subtitle, 14, h - 26, 14, Ui.B("#777777"), maxWidth: w - 28);
        if (IsHighlighted)
            ctx.DrawRectangle(null, new Pen(Brushes.White, 3), new Rect(1.5, 1.5, w - 3, h - 3));
    }
}

public sealed class AppTileVisual : Control
{
    public string Title { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public Color Color { get; set; } = Color.FromRgb(20, 20, 20);
    public Color TitleColor { get; set; } = Colors.White;
    public string? Icon { get; set; }
    public string? Subtitle { get; set; }
    public bool IsHighlighted { get; set; }
    public bool IsFavorite { get; set; }

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 2 || h <= 2) return;
        var area = new Rect(0, 0, w, h);
        using (ctx.PushClip(new RoundedRect(area, 4)))
        {
            ctx.FillRectangle(Ui.VGradient(Ui.Blend(Color, Colors.White, 0.10), Ui.Blend(Color, Colors.Black, 0.35)), area);
            var bmp = BitmapCache.Get(ImagePath);
            if (bmp != null)
            {
                Draw.DrawImageCover(ctx, bmp, area);
                ctx.FillRectangle(new SolidColorBrush(Color.FromArgb(50, 0, 0, 0)), area);
            }
            else
            {
                var glow = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255));
                ctx.DrawEllipse(glow, null, new Point(w * 0.78, h * 0.2), w * 0.45, h * 0.55);
                if (!string.IsNullOrEmpty(Brand))
                {
                    var ft = Draw.Text(Brand, Brand.Length > 10 ? 24 : 31, new SolidColorBrush(Color.FromArgb(235, TitleColor.R, TitleColor.G, TitleColor.B)), FontWeight.Bold, w - 24, TextAlignment.Center);
                    ctx.DrawText(ft, new Point(12, h * 0.28 - ft.Height / 2));
                }
                if (!string.IsNullOrEmpty(Icon) && string.IsNullOrEmpty(Brand))
                    IconRenderer.Draw(ctx, Icon, w * 0.5, h * 0.40, 46, new SolidColorBrush(Color.FromArgb(220, TitleColor.R, TitleColor.G, TitleColor.B)));
            }
            var shade = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0.4, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
            };
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0));
            shade.GradientStops.Add(new GradientStop(Color.FromArgb(190, 0, 0, 0), 1));
            ctx.FillRectangle(shade, area);
            var titleFt = Draw.Text(Title, 16, Brushes.White, FontWeight.SemiBold, w - 20);
            ctx.DrawText(titleFt, new Point(11, h - titleFt.Height - 9));
            if (!string.IsNullOrWhiteSpace(Subtitle))
            {
                var sft = Draw.Text(Subtitle, 11.5, Ui.B("#C4FFFFFF"), FontWeight.Normal, w - 20);
                ctx.DrawText(sft, new Point(11, h - 26));
            }
            if (IsFavorite)
            {
                Draw.Circle(ctx, w - 18, 18, 11, new SolidColorBrush(Color.FromArgb(170, 0, 0, 0)));
                IconRenderer.Draw(ctx, "star", w - 18, 18, 13, Ui.B("#FFFFD24A"));
            }
        }
        if (IsHighlighted)
        {
            ctx.DrawRectangle(null, new Pen(Brushes.White, 2.6), new Rect(1.3, 1.3, w - 2.6, h - 2.6), 4, 4);
        }
        else
        {
            ctx.DrawRectangle(null, new Pen(Ui.B("#30FFFFFF"), 1), new Rect(0.5, 0.5, w - 1, h - 1), 4, 4);
        }
    }
}

public sealed class HeroBackdropVisual : Control
{
    public string? ImagePath { get; set; }
    public Color Tint { get; set; } = Color.FromRgb(10, 14, 18);

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 1 || h <= 1) return;
        var area = new Rect(0, 0, w, h);
        ctx.FillRectangle(new SolidColorBrush(Tint), area);
        var bmp = BitmapCache.Get(ImagePath);
        if (bmp != null)
        {
            Draw.DrawImageCover(ctx, bmp, area, 1.04, opacity: 0.88);
        }
        // Left + bottom scrims for legibility
        var left = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative)
        };
        left.GradientStops.Add(new GradientStop(Color.FromArgb(250, 7, 9, 11), 0));
        left.GradientStops.Add(new GradientStop(Color.FromArgb(222, 7, 9, 11), 0.38));
        left.GradientStops.Add(new GradientStop(Color.FromArgb(120, 7, 9, 11), 0.70));
        left.GradientStops.Add(new GradientStop(Color.FromArgb(70, 7, 9, 11), 1));
        ctx.FillRectangle(left, area);
        var bottom = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0.55, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
        };
        bottom.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0));
        bottom.GradientStops.Add(new GradientStop(Color.FromArgb(235, 5, 7, 9), 1));
        ctx.FillRectangle(bottom, area);
    }
}

// ============================================================================================
// My Games
// ============================================================================================
public sealed class MyGamesOverlay : OverlayBase
{
    private string _filter = "all";
    private int _sort; // 0 title, 1 recent, 2 playtime
    private string _selectedGameId = string.Empty;
    private readonly List<GameMetadata> _shown = new();
    private readonly Dictionary<TileButton, GameMetadata> _cardGames = new();
    private int _firstCardIndex;
    private TextBlock? _summaryText;

    private static readonly string[] SortNames = { "Title", "Recent", "Playtime" };
    private static readonly string[] Filters = { "all", "favorites", "recent", "steam", "manual" };

    public MyGamesOverlay(MainWindow shell, string filter) : base(shell)
    {
        _filter = NormalizeFilter(filter);
        Build();
    }

    private static string NormalizeFilter(string f) => (f ?? "all").ToLowerInvariant() switch
    {
        "favorites" or "favourites" or "pins" => "favorites",
        "recent" => "recent",
        "steam" => "steam",
        "manual" or "custom" => "manual",
        _ => "all"
    };

    public override void RefreshData()
    {
        string keep = _selectedGameId;
        int oldIndex = Focus.Index - _firstCardIndex;
        Build();
        int target = -1;
        if (!string.IsNullOrEmpty(keep))
        {
            int i = 0;
            foreach (var kv in _cardGames)
            {
                if (kv.Value.Id == keep) { target = i; break; }
                i++;
            }
        }
        if (target < 0 && oldIndex >= 0 && oldIndex < _cardGames.Count) target = oldIndex;
        if (target >= 0) Focus.Focus(_firstCardIndex + target, silent: true);
        else if (Focus.Items.Count > 0) Focus.Focus(Math.Min(_firstCardIndex, Focus.Items.Count - 1), silent: true);
    }

    public override void OnOpened()
    {
        if (Focus.Items.Count > 0)
        {
            int idx = Math.Min(_firstCardIndex, Focus.Items.Count - 1);
            Focus.Focus(idx, silent: true);
        }
    }

    private void Build()
    {
        Children.Clear();
        Focus.Clear();
        _cardGames.Clear();
        _shown.Clear();
        _firstCardIndex = 0;

        var background = new TabBackground { DashboardTab = 4, Width = 1280, Height = 720 };
        Children.Add(background);
        AddLibraryControl("⌄  show me", FilterLabel(), 80, 49, 170, () =>
        {
            _filter = Filters[(Array.IndexOf(Filters, _filter) + 1) % Filters.Length];
            RefreshData();
            Focus.Focus(0, silent: true);
        });
        AddLibraryControl("⌄  sort", SortNames[_sort].ToLowerInvariant(), 286, 49, 170, () =>
        {
            _sort = (_sort + 1) % SortNames.Length;
            RefreshData();
            Focus.Focus(1, silent: true);
        });
        AddLibraryControl("Add Game", "", 75, 570, 145, () => Shell.OpenAddGame());
        AddLibraryControl("Scan Steam Library", "", 237, 570, 197, () => Shell.StartSteamScan());
        _firstCardIndex = Focus.Items.Count;

        // Collect games
        IEnumerable<GameMetadata> q = Shell.Store.Library.Games;
        q = _filter switch
        {
            "favorites" => q.Where(g => g.IsFavorite),
            "recent" => q.Where(g => g.LastPlayed != null),
            "steam" => q.Where(g => g.IsSteamGame),
            "manual" => q.Where(g => g.IsManualGame),
            _ => q
        };
        q = _sort switch
        {
            1 => q.OrderByDescending(g => g.LastPlayed ?? DateTimeOffset.MinValue).ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase),
            2 => q.OrderByDescending(g => g.Playtime).ThenBy(g => g.Title, StringComparer.OrdinalIgnoreCase),
            _ => q.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase)
        };
        _shown.AddRange(q);

        var header = Ui.Tx("My Games", 30, Brushes.White, FontWeight.Light, 260, TextAlignment.Right);
        Ui.Place(header, 942, 56);
        Children.Add(header);
        _summaryText = Ui.Tx($"{_shown.Count} {(_shown.Count == 1 ? "game" : "games")}",
            18, Ui.B("#E8FFFFFF"), width: 260, align: TextAlignment.Right);
        Ui.Place(_summaryText, 942, 96, 260, 28);
        Children.Add(_summaryText);

        const double cw = 188, ch = 327, gapX = 8, padX = 14, padY = 10;
        if (_shown.Count == 0)
        {
            var msg = Ui.Tx(_filter == "favorites" ? "No favorites yet" : "No games found", 28, Brushes.White, FontWeight.Light, 560, TextAlignment.Center);
            Ui.Place(msg, 360, 286);
            Children.Add(msg);
            var hint = Ui.Tx(_filter == "favorites"
                    ? "Press Y on any game in All Games to pin it as a favorite."
                    : "Scan your Steam library or add a game executable to get started.",
                15, Ui.B("#B8FFFFFF"), FontWeight.Normal, 560, TextAlignment.Center, wrap: true);
            Ui.Place(hint, 360, 332, 560, 44);
            Children.Add(hint);
        }
        else
        {
            var shelf = new Canvas { Width = padX * 2 + _shown.Count * (cw + gapX), Height = ch + padY * 2 };
            for (int i = 0; i < _shown.Count; i++)
            {
                var g = _shown[i];
                double x = padX + i * (cw + gapX);
                var visual = new CoverCardVisual
                {
                    Game = g,
                    CoverPath = GameArt.ResolveCover(Shell.Store, g),
                    InTray = Shell.IsInTray(g),
                    OnShelf = true,
                    Width = cw,
                    Height = ch,
                    IsHitTestVisible = false
                };
                var btn = new TileButton(visual, Brushes.Transparent, 0, null, 0, false)
                {
                    Key = g.Id,
                    SoftFocus = true,
                    DesignBounds = new Rect(61 + x, 134 + padY, cw, ch),
                    Width = cw,
                    Height = ch
                };
                btn.FocusVisualChanged = focused =>
                {
                    visual.IsHighlighted = focused;
                    btn.ZIndex = focused ? 1 : 0;
                    btn.RenderTransform = focused ? new ScaleTransform(1.04, 1.04) : null;
                    visual.InvalidateVisual();
                    if (focused)
                    {
                        _selectedGameId = g.Id;
                        if (_summaryText != null)
                            _summaryText.Text = $"{_shown.Count}  ·  {g.Title}";
                    }
                };
                btn.OnFocus = () => Focus.FocusItem(btn);
                btn.Activated = () =>
                {
                    Shell.PlaySound("guide-select");
                    Shell.LaunchGame(g);
                };
                btn.DetailsAction = () =>
                {
                    Shell.PlaySound("guide-select");
                    Shell.OpenGameDetails(g);
                };
                btn.SecondaryAction = () => Shell.ToggleFavorite(g);
                Ui.Place(btn, x, padY);
                shelf.Children.Add(btn);
                Focus.Add(btn);
                _cardGames[btn] = g;
            }
            var sv = new ScrollViewer
            {
                Width = 1158,
                Height = 348,
                Content = shelf,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Left,
                Background = Brushes.Transparent
            };
            sv.PointerWheelChanged += (_, e) =>
            {
                sv.Offset = new Vector(Math.Max(0, sv.Offset.X - e.Delta.Y * 196), 0);
                e.Handled = true;
            };
            Ui.Place(sv, 61, 134);
            Children.Add(sv);
        }

        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), "Launch"),
            ("X", Color.FromRgb(79, 139, 224), "Details"),
            ("Y", Color.FromRgb(224, 195, 60), "Favorite"),
            ("B", Color.FromRgb(214, 70, 60), "Back"));
    }

    public override void Handle(DashboardAction action)
    {
        if (action == DashboardAction.Search) Focus.Current?.FireSecondary();
        else base.Handle(action);
    }

    private void AddLibraryControl(string label, string value, double x, double y, double width, Action open)
    {
        var content = new StackPanel { Spacing = 2 };
        content.Children.Add(Ui.ShadowTx(label, 18, Ui.B("#F2FFFFFF")));
        if (value.Length > 0) content.Children.Add(Ui.ShadowTx(value, 21, Ui.B("#D8FFFFFF"), FontWeight.Light));
        var button = new TileButton(content, Brushes.Transparent, 2) { DesignBounds = new Rect(x, y, width, 47) };
        button.OnFocus = () => Focus.FocusItem(button);
        button.Activated = open;
        Ui.Place(button, x, y, width, 47);
        Children.Add(button);
        Focus.Add(button);
    }

    private string FilterLabel() => _filter switch
    {
        "favorites" => "Favorites",
        "recent" => "Recent",
        "steam" => "Steam",
        "manual" => "Manual",
        _ => "All Games"
    };
}

// ============================================================================================
// My Apps
// ============================================================================================
public sealed class MyAppsOverlay : OverlayBase
{
    internal sealed record BuiltInApp(string Title, string Brand, string Url, Color Color, string? Image, string? Icon, Color TitleColor);

    internal static readonly BuiltInApp[] BuiltIns =
    {
        new("HBO GO", "HBO GO", "https://www.max.com/", Color.FromRgb(18, 18, 20), "Assets/Tiles/hbogoapps.jpg", null, Colors.White),
        new("Netflix", "NETFLIX", "https://www.netflix.com/", Color.FromRgb(18, 18, 18), "Assets/Tiles/netflixapps.png", null, Colors.White),
        new("YouTube", "YouTube", "https://www.youtube.com/", Color.FromRgb(22, 22, 24), "Assets/Tiles/youtubeapps.jpg", null, Colors.White),
        new("Hulu Plus", "hulu", "https://www.hulu.com/", Color.FromRgb(28, 231, 131), null, null, Color.FromRgb(16, 16, 16)),
        new("ESPN", "ESPN", "https://www.espn.com/", Color.FromRgb(210, 10, 10), null, null, Colors.White),
        new("Prime Video", "prime video", "https://www.primevideo.com/", Color.FromRgb(13, 22, 30), null, null, Color.FromRgb(120, 200, 255)),
        new("Disney+", "Disney+", "https://www.disneyplus.com/", Color.FromRgb(14, 27, 58), null, null, Color.FromRgb(210, 225, 255)),
        new("Twitch", "twitch", "https://www.twitch.tv/", Color.FromRgb(100, 65, 165), null, null, Colors.White),
        new("Spotify", "Spotify", "https://open.spotify.com/", Color.FromRgb(28, 185, 84), null, null, Color.FromRgb(10, 20, 12)),
        new("Steam", "STEAM", "https://store.steampowered.com/", Color.FromRgb(27, 40, 56), null, null, Colors.White)
    };

    private string _filter = "all"; // all, pinned, web
    private string _selectedKey = string.Empty;
    private readonly Dictionary<TileButton, string> _keys = new();
    private int _firstCardIndex;
    private TextBlock? _summary;

    public MyAppsOverlay(MainWindow shell) : base(shell)
    {
        Build();
    }

    public override void RefreshData()
    {
        string keep = _selectedKey;
        int oldOffset = Math.Max(0, Focus.Index - _firstCardIndex);
        Build();
        int target = -1;
        int i = 0;
        foreach (var kv in _keys)
        {
            if (kv.Value == keep) { target = i; break; }
            i++;
        }
        if (target < 0) target = Math.Min(oldOffset, Math.Max(0, _keys.Count - 1));
        if (Focus.Items.Count > 0) Focus.Focus(Math.Min(_firstCardIndex + target, Focus.Items.Count - 1), silent: true);
    }

    public override void OnOpened()
    {
        if (Focus.Items.Count > 0) Focus.Focus(Math.Min(_firstCardIndex, Focus.Items.Count - 1), silent: true);
    }

    private void Build()
    {
        Children.Clear();
        Focus.Clear();
        _keys.Clear();

        OverlayKit.AddBackdrop(this, 0.86, "#0B4B7A", radial: true);
        var webApps = Shell.Store.Library.Games.Where(g => string.Equals(g.LaunchType, "Url", StringComparison.OrdinalIgnoreCase)).ToList();
        OverlayKit.AddTopBar(this, "My Apps", $"Streaming, web apps, and custom app shortcuts — {BuiltIns.Length + webApps.Count} available.",
            kicker: "DashX360 · Apps", rightText: "Apps · Xbox 360");

        var nav = new ListColumn(Focus, 234, Shell.PlaySound) { Spacing = 6, DesignX = 66 };
        void FilterRow(string key, string title, string icon, string value)
        {
            bool active = _filter == key;
            var k = key;
            nav.AddRow(title, null, active ? "check" : icon, () =>
            {
                if (_filter == k) return;
                _filter = k;
                RefreshData();
            }, value: value, configure: v => v.TitleSize = 18);
        }
        FilterRow("all", "All Apps", "apps", (BuiltIns.Length + webApps.Count).ToString());
        FilterRow("pinned", "Pinned Apps", "star", webApps.Count(g => g.IsFavorite).ToString());
        FilterRow("web", "My Web Apps", "apps", webApps.Count.ToString());
        nav.AddRow("Add App", "Add a web app or custom shortcut", "plus", () =>
        {
            Shell.OpenOverlay(new GameEditorOverlay(Shell, null, asApp: true));
        }, chevron: true, height: 58);
        nav.AddRow("Open My Games", "Switch to your game library", "gamepad", () => Shell.OpenMyGames("all"), chevron: true, height: 58);
        nav.AddRow("Back to Dashboard", "Close My Apps", "close", () => Shell.CloseOverlay(), height: 54);

        var navScroll = nav.InScroll(234, 510, hiddenBar: true);
        Ui.Place(navScroll, 66, 138);
        Children.Add(navScroll);

        var panel = OverlayKit.Card(null, 10, 0.55);
        Ui.Place(panel, 320, 128, 900, 528);
        Children.Add(panel);
        _summary = Ui.Tx("", 14.5, Ui.B("#C4FFFFFF"), FontWeight.Medium);
        Ui.Place(_summary, 340, 140, 560, 22);
        Children.Add(_summary);

        var entries = new List<(string Key, string Title, string Brand, string? Image, string? Icon, Color Color, Color TitleColor, string? Sub, bool Fav, Action Activate, Action? Details)>();
        foreach (var app in BuiltIns)
        {
            if (_filter == "web") continue;
            var a = app;
            entries.Add(("builtin:" + a.Title, a.Title, a.Brand, a.Image, a.Icon, a.Color, a.TitleColor, "Web app", false,
                () => { Shell.ShowToast("Opening " + a.Title, "Launching in your default browser…", "play"); Shell.OpenExternalUrl(a.Url); }, null));
        }
        foreach (var g in webApps)
        {
            if (_filter == "pinned" && !g.IsFavorite) continue;
            var app = g;
            string url = app.ExecutablePath;
            entries.Add(("game:" + app.Id, app.Title, string.Empty, GameArt.ResolveCover(Shell.Store, app), "apps", Color.FromRgb(30, 56, 84), Colors.White,
                app.IsFavorite ? "Pinned · Web app" : "Web app", app.IsFavorite,
                () => { Shell.PlaySound("guide-select"); Shell.LaunchGame(app); },
                () => { Shell.PlaySound("guide-select"); Shell.OpenGameDetails(app); }));
        }
        entries = entries.OrderBy(e => e.Title, StringComparer.OrdinalIgnoreCase).ToList();

        _summary.Text = $"{entries.Count} app{(entries.Count == 1 ? "" : "s")} · {(_filter == "pinned" ? "Pinned Apps" : _filter == "web" ? "My Web Apps" : "All Apps")}";

        if (entries.Count == 0)
        {
            var emptyIcon = new IconTile { Icon = "star", Color = Color.FromRgb(50, 100, 150), Width = 76, Height = 76, Radius = 38, Circle = true, IconScale = 0.48 };
            Ui.Place(emptyIcon, 452, 268);
            Children.Add(emptyIcon);
            var msg = Ui.Tx(_filter == "pinned" ? "No pinned apps" : "No web apps yet", 22, Brushes.White, FontWeight.Light, 500, TextAlignment.Center);
            Ui.Place(msg, 320, 366, 900, 32);
            Children.Add(msg);
            var hint = Ui.Tx(_filter == "pinned" ? "Pin a web app from All Apps or My Games using C to add it here." : "Press Add App to create a shortcut to your favorite website or web app.",
                15, Ui.B("#B8FFFFFF"), FontWeight.Normal, 560, TextAlignment.Center, wrap: true);
            Ui.Place(hint, 490, 404, 560, 44);
            Children.Add(hint);
            var addBtn = OverlayKit.PrimaryButton("Add App", () => Shell.OpenOverlay(new GameEditorOverlay(Shell, null, asApp: true)), 150, 40);
            Ui.Place(addBtn, 695, 458);
            Children.Add(addBtn);
        }
        else
        {
            var grid = new Canvas { Width = 850, Height = 10 };
            const int cols = 4;
            const double cw = 200, ch = 132, gapX = 14, gapY = 14, padX = 6, padY = 8;
            int rows = (int)Math.Ceiling(entries.Count / (double)cols);
            grid.Height = padY * 2 + rows * ch + Math.Max(0, rows - 1) * gapY;
            _firstCardIndex = Focus.Items.Count;
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                int col = i % cols, row = i / cols;
                double x = padX + col * (cw + gapX), y = padY + row * (ch + gapY);
                var visual = new AppTileVisual
                {
                    Title = e.Title,
                    Brand = e.Brand,
                    ImagePath = e.Image == null || e.Image.StartsWith("Assets/", StringComparison.Ordinal) ? AppPaths.FindAsset(e.Image ?? "") : e.Image,
                    Icon = e.Icon,
                    Color = e.Color,
                    TitleColor = e.TitleColor,
                    Subtitle = e.Sub,
                    IsFavorite = e.Fav,
                    Width = cw,
                    Height = ch,
                    IsHitTestVisible = false
                };
                var key = e.Key;
                var activate = e.Activate;
                var details = e.Details;
                var btn = new TileButton(visual, Brushes.Transparent, 4, null, 0, true)
                {
                    Key = key,
                    SoftFocus = true,
                    DesignBounds = new Rect(338 + x, 172 + y, cw, ch),
                    Width = cw,
                    Height = ch
                };
                btn.FocusVisualChanged = focused =>
                {
                    visual.IsHighlighted = focused;
                    visual.InvalidateVisual();
                    if (focused)
                    {
                        _selectedKey = key;
                        if (_summary != null) _summary.Text = e.Title + " · " + (e.Sub ?? "App");
                    }
                };
                btn.OnFocus = () => Focus.FocusItem(btn);
                btn.Activated = activate;
                btn.DetailsAction = details;
                if (key.StartsWith("game:", StringComparison.Ordinal))
                {
                    var libGame = webApps.FirstOrDefault(g => "game:" + g.Id == key);
                    if (libGame != null) btn.SecondaryAction = () => Shell.ToggleFavorite(libGame);
                }
                Ui.Place(btn, x, y);
                grid.Children.Add(btn);
                Focus.Add(btn);
                _keys[btn] = key;
            }
            var sv = new ScrollViewer
            {
                Width = 878,
                Height = 486,
                Content = grid,
                HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
                Background = Brushes.Transparent
            };
            Ui.Place(sv, 330, 164);
            Children.Add(sv);
        }

        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), "Open"),
            ("Y", Color.FromRgb(224, 195, 60), "Pin"),
            ("B", Color.FromRgb(214, 70, 60), "Back"));
    }

    public override void Handle(DashboardAction action)
    {
        if (action == DashboardAction.Search) Focus.Current?.FireSecondary();
        else base.Handle(action);
    }
}

// ============================================================================================
// Game details
// ============================================================================================
public sealed class GameDetailsOverlay : OverlayBase
{
    private readonly GameMetadata _game;
    private readonly Canvas _actionHost = new();
    private string _focusKey = "play";

    public GameDetailsOverlay(MainWindow shell, GameMetadata game) : base(shell)
    {
        _game = game;
        Build();
    }

    public override void RefreshData()
    {
        Build();
        int idx = 0, i = 0;
        foreach (var item in Focus.Items)
        {
            if (item.Key == _focusKey) { idx = i; break; }
            i++;
        }
        if (Focus.Items.Count > 0) Focus.Focus(Math.Min(idx, Focus.Items.Count - 1), silent: true);
    }

    private void Build()
    {
        Children.Clear();
        Focus.Clear();
        var g = _game;
        string hero = GameArt.ResolveHero(Shell.Store, g);
        string cover = GameArt.ResolveCover(Shell.Store, g);
        string logo = GameArt.ResolveLogo(Shell.Store, g);

        var bg = new HeroBackdropVisual { Width = 1280, Height = 720, ImagePath = hero, IsHitTestVisible = false };
        Ui.Place(bg, 0, 0);
        Children.Add(bg);

        // Top breadcrumb
        var kicker = Ui.ShadowTx("MY GAMES  ›  GAME DETAILS", 12.5, Ui.B("#C8FFFFFF"), FontWeight.SemiBold);
        kicker.LetterSpacing = 1.8;
        Ui.Place(kicker, 70, 34);
        Children.Add(kicker);
        var topRight = Ui.ShadowTx(g.IsSteamGame ? "STEAM LIBRARY" : "LOCAL LIBRARY", 12.5, Ui.B("#C8FFFFFF"), FontWeight.SemiBold);
        topRight.LetterSpacing = 1.8;
        Ui.Place(topRight, 1010, 34, 204, 20);
        topRight.TextAlignment = TextAlignment.Right;
        Children.Add(topRight);

        // Cover art
        var coverHost = new Border
        {
            Width = 206, Height = 296,
            CornerRadius = new CornerRadius(5),
            ClipToBounds = true,
            Background = Ui.B("#FF161A1D"),
            BorderBrush = Ui.B("#44FFFFFF"),
            BorderThickness = new Thickness(1),
            BoxShadow = new BoxShadows(new BoxShadow { Blur = 34, OffsetY = 12, Color = Color.FromArgb(160, 0, 0, 0) })
        };
        var coverVisual = new CoverCardVisual { Game = g, CoverPath = cover, Width = 204, Height = 294 };
        coverHost.Child = coverVisual;
        Ui.Place(coverHost, 70, 158);
        Children.Add(coverHost);

        // Meta under cover
        double metaY = 470;
        void MetaLine(string label, string value, string? icon = null)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            if (icon != null)
            {
                var ic = new IconTile { Icon = icon, Color = Color.FromRgb(40, 80, 52), Width = 24, Height = 24, Radius = 12, Circle = true, IconScale = 0.56, DrawBackground = false };
                Ui.Place(ic, 68, metaY - 1);
                Children.Add(ic);
            }
            var l = Ui.ShadowTx(label.ToUpperInvariant(), 10.5, Ui.B("#9CFFFFFF"), FontWeight.SemiBold);
            l.LetterSpacing = 1.2;
            Ui.Place(l, 100, metaY - 4, 176, 14);
            Children.Add(l);
            var v = Ui.ShadowTx(value, 15, Brushes.White, FontWeight.Medium, null, 176, TextAlignment.Left);
            Ui.Place(v, 100, metaY + 8, 176, 22);
            Children.Add(v);
            metaY += 42;
        }
        MetaLine("Source", g.IsSteamGame ? "Steam" : (g.IsManualGame ? "Manual" : "Library"), "folder");
        MetaLine("Last played", Ui.RelativeDate(g.LastPlayed), "clock");
        MetaLine("Playtime", g.Playtime > TimeSpan.Zero ? Ui.FormatPlaytime(g.Playtime) : "Not played yet", "play");
        MetaLine("Platform", string.IsNullOrWhiteSpace(g.Platform) ? "PC" : g.Platform, "gamepad");

        // Main info column
        double ix = 312;
        double iw = 650;
        if (!string.IsNullOrWhiteSpace(logo))
        {
            var logoImg = Ui.Img(logo, Stretch.Uniform);
            logoImg.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            logoImg.Width = 300;
            logoImg.Height = 88;
            logoImg.Stretch = Stretch.Uniform;
            Ui.Place(logoImg, ix, 140);
            Children.Add(logoImg);
            var titleSmall = Ui.ShadowTx(g.Title, 22, Ui.B("#E8FFFFFF"), FontWeight.Light);
            Ui.Place(titleSmall, ix + 2, 232, iw, 30);
            Children.Add(titleSmall);
        }
        else
        {
            var title = Ui.ShadowTx(g.Title, 42, Brushes.White, FontWeight.Light, null, iw);
            Ui.Place(title, ix, 168, iw, 58);
            Children.Add(title);
        }

        // Badges row
        double badgeX = ix;
        double badgeY = 278;
        void Badge(string text, Color bgColor, string? icon = null)
        {
            var ft = Draw.Text(text, 12.5, Brushes.White, FontWeight.SemiBold);
            double w = ft.Width + (icon != null ? 44 : 24);
            var border = new Border
            {
                Width = w, Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = new SolidColorBrush(Color.FromArgb(180, bgColor.R, bgColor.G, bgColor.B)),
                BorderBrush = Ui.B("#44FFFFFF"),
                BorderThickness = new Thickness(1)
            };
            var c = new Canvas { Width = w, Height = 26 };
            if (icon != null)
            {
                var ic = new IconTile { Icon = icon, Width = 18, Height = 18, IconScale = 0.62, DrawBackground = false };
                Ui.Place(ic, 9, 4);
                c.Children.Add(ic);
            }
            var t = Ui.Tx(text, 12.5, Brushes.White, FontWeight.SemiBold);
            Ui.Place(t, icon != null ? 31 : 12, 4.5);
            c.Children.Add(t);
            border.Child = c;
            Ui.Place(border, badgeX, badgeY);
            Children.Add(border);
            badgeX += w + 8;
        }
        Badge(g.IsSteamGame ? "Steam" : "Manual Game", g.IsSteamGame ? Color.FromRgb(28, 72, 110) : Color.FromRgb(60, 88, 62), g.IsSteamGame ? "download" : "folder");
        if (g.IsFavorite) Badge("Favorite", Color.FromRgb(130, 100, 24), "star");
        if (Shell.IsInTray(g)) Badge("In Tray", Color.FromRgb(40, 96, 130), "disc");
        if (!string.IsNullOrWhiteSpace(g.Genre)) Badge(g.Genre, Color.FromRgb(52, 66, 74));

        // Rating + review
        double ry = 316;
        if (g.ReviewStarRating > 0)
        {
            var starCanvas = new Canvas { Width = 122, Height = 24 };
            Ui.Place(starCanvas, ix, ry);
            for (int s = 0; s < 5; s++)
            {
                double fill = Math.Clamp(g.ReviewStarRating - s, 0, 1);
                var full = new IconTile { Icon = "star", Width = 20, Height = 20, IconScale = 0.85, DrawBackground = false, Opacity = 0.25 };
                Ui.Place(full, s * 22, 1);
                starCanvas.Children.Add(full);
                if (fill > 0.05)
                {
                    var on = new IconTile { Icon = "star", Width = 20, Height = 20, IconScale = 0.85, DrawBackground = false };
                    Ui.Place(on, s * 22, 1);
                    starCanvas.Children.Add(on);
                }
            }
            Children.Add(starCanvas);
            var ratingText = Ui.ShadowTx($"{g.ReviewStarRating.ToString("0.0", CultureInfo.InvariantCulture)} / 5" + (g.ReviewCount > 0 ? $"  ·  {g.ReviewCount:N0} ratings" : ""), 14, Ui.B("#D8FFFFFF"));
            Ui.Place(ratingText, ix + 130, ry + 1, 420, 22);
            Children.Add(ratingText);
        }

        // Playtime stats row
        double statY = 356;
        void Stat(string label, string value, double x)
        {
            var l = Ui.ShadowTx(label.ToUpperInvariant(), 10.5, Ui.B("#99FFFFFF"), FontWeight.SemiBold);
            l.LetterSpacing = 1.2;
            Ui.Place(l, x, statY, 180, 14);
            Children.Add(l);
            var v = Ui.ShadowTx(value, 19, Brushes.White, FontWeight.Medium, null, 180);
            Ui.Place(v, x, statY + 16, 180, 26);
            Children.Add(v);
        }
        Stat("Playtime", g.Playtime > TimeSpan.Zero ? Ui.FormatPlaytime(g.Playtime) : "—", ix);
        Stat("Last Played", Ui.RelativeDate(g.LastPlayed), ix + 170);
        Stat("Multiplayer", string.IsNullOrWhiteSpace(g.MultiplayerInfo) ? "—" : g.MultiplayerInfo, ix + 340);
        Stat("Co-op", string.IsNullOrWhiteSpace(g.CoOpInfo) ? "—" : g.CoOpInfo, ix + 510);

        var descLine = new Border { Width = iw, Height = 1, Background = Ui.B("#22FFFFFF") };
        Ui.Place(descLine, ix, 414);
        Children.Add(descLine);

        string description = string.IsNullOrWhiteSpace(g.StoreDescription)
            ? $"{g.Title} is part of your DashX360 library. Launch it from here or press Edit Game to add artwork, genre, and launch details."
            : g.StoreDescription;
        if (!string.IsNullOrWhiteSpace(g.Rating)) description += $"\nRated {g.Rating}.";
        var desc = Ui.ShadowTx(description, 15.5, Ui.B("#E0FFFFFF"), FontWeight.Normal, null, iw);
        desc.TextWrapping = TextWrapping.Wrap;
        desc.TextTrimming = TextTrimming.CharacterEllipsis;
        desc.MaxHeight = 150;
        Ui.Place(desc, ix, 430, iw, 150);
        Children.Add(desc);

        if (!string.IsNullOrWhiteSpace(g.ExecutablePath) || !string.IsNullOrWhiteSpace(g.SteamAppId))
        {
            string target = g.IsSteamGame ? $"Steam App ID {g.SteamAppId}" : g.ExecutablePath;
            var targetLabel = Ui.ShadowTx("LAUNCH TARGET", 10.5, Ui.B("#8CFFFFFF"), FontWeight.SemiBold);
            targetLabel.LetterSpacing = 1.2;
            Ui.Place(targetLabel, ix, 596);
            Children.Add(targetLabel);
            var targetText = Ui.ShadowTx(target, 13.5, Ui.B("#BFFFFFFF"), FontWeight.Normal, null, iw);
            Ui.Place(targetText, ix, 612, iw, 22);
            Children.Add(targetText);
        }

        // Action sidebar
        var actionsCard = OverlayKit.Card(null, 10, 0.60);
        Ui.Place(actionsCard, 986, 150, 238, 484);
        Children.Add(actionsCard);

        var list = new ListColumn(Focus, 214, Shell.PlaySound) { Spacing = 6, DesignX = 998 };
        // Note: ListColumn positions internal buttons at x=0 relative to Canvas; host Canvas at (998, 164).
        var sidebarCanvasHost = new Canvas { Width = 214, Height = 456 };
        Ui.Place(sidebarCanvasHost, 998, 164);
        Children.Add(sidebarCanvasHost);

        TileButton ActionRow(string key, string title, string subtitle, string icon, Action activate, Color? accent = null)
        {
            var btn = list.AddRow(title, subtitle, icon, activate, chevron: true, height: 62, configure: v =>
            {
                if (accent.HasValue) v.Accent = accent.Value;
                v.TitleSize = 17.5;
            });
            btn.Key = key;
            btn.FocusVisualChanged += focused =>
            {
                if (focused) _focusKey = key;
            };
            return btn;
        }

        ActionRow("play", "Play", "Launch this game now", "play", () =>
        {
            Shell.PlaySound("guide-select");
            Shell.LaunchGame(g, closeOverlays: true);
        }, Color.FromRgb(4, 150, 34)).Key = "play";

        ActionRow("tray", Shell.IsInTray(g) ? "Remove from Tray" : "Put in Tray", "Choose the Open Tray disc", "disc", () =>
        {
            Shell.PinToTray(g);
            RefreshData();
        });

        ActionRow("favorite", g.IsFavorite ? "Remove Favorite" : "Add to Favorites", "Pin game to your favorites", "star", () =>
        {
            Shell.ToggleFavorite(g);
            RefreshData();
        });

        string? storeUrl = g.IsSteamGame && !string.IsNullOrWhiteSpace(g.SteamAppId)
            ? $"https://store.steampowered.com/app/{g.SteamAppId}/"
            : (string.Equals(g.LaunchType, "Url", StringComparison.OrdinalIgnoreCase) && g.ExecutablePath.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? g.ExecutablePath : null);
        if (storeUrl != null)
        {
            ActionRow("store", "Open Store Page", g.IsSteamGame ? "View on Steam" : "Open web link", "market", () =>
            {
                Shell.PlaySound("guide-select");
                Shell.OpenExternalUrl(storeUrl);
            });
        }

        ActionRow("edit", "Edit Game", "Artwork, launch target, details", "gear", () =>
        {
            Shell.OpenAddGame(g);
        });

        ActionRow("remove", "Remove from Library", "Delete this library entry", "close", () =>
        {
            Shell.ShowConfirm("Remove " + g.Title, "This removes the game from your DashX360 library. Your files on disk are not touched.", "Remove", () =>
            {
                Shell.RemoveGame(g);
                Shell.CloseOverlay();
            }, destructive: true);
        }, Color.FromRgb(190, 72, 56));

        sidebarCanvasHost.Children.Add(list.Canvas);

        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), "Select"),
            ("B", Color.FromRgb(214, 70, 60), "Back"));
    }
}

// ============================================================================================
// Game editor (add / edit game or web app)
// ============================================================================================
public sealed class GameEditorOverlay : FieldOverlayBase
{
    private readonly GameMetadata? _existing;
    private readonly bool _asApp;
    private readonly string _id;

    private string _title;
    private string _launchType;
    private string _exe;
    private string _steamId;
    private string _arguments;
    private string _workDir;
    private string _coverPath;
    private string _headerPath;
    private string _heroPath;
    private string _logoPath;
    private string _genre;
    private string _rating;
    private string _description;
    private string _multiplayer;
    private string _coop;
    private bool _favorite;
    private string _platform;
    private string _screenshotPath;

    private CoverCardVisual _preview = null!;
    private TextBlock _previewTitle = null!;
    private TextBlock _previewSub = null!;
    private readonly Dictionary<string, RowVisual> _pickRows = new();
    private FieldHandle? _titleField;
    private FieldHandle? _exeField;

    private static readonly string[] LaunchTypes = { "Exe", "Steam", "Url" };

    public GameEditorOverlay(MainWindow shell, GameMetadata? existing = null, bool asApp = false) : base(shell)
    {
        _existing = existing;
        _asApp = asApp;
        _id = existing?.Id ?? Guid.NewGuid().ToString("N");
        _title = existing?.Title ?? string.Empty;
        _launchType = existing != null
            ? (LaunchTypes.FirstOrDefault(t => string.Equals(t, existing.LaunchType, StringComparison.OrdinalIgnoreCase)) ?? (existing.IsSteamGame ? "Steam" : "Exe"))
            : (asApp ? "Url" : (string.Equals(shell.Store.Settings.DefaultAddDestination, "My Apps", StringComparison.OrdinalIgnoreCase) ? "Url" : "Exe"));
        _exe = existing?.ExecutablePath ?? string.Empty;
        _steamId = existing?.SteamAppId ?? string.Empty;
        _arguments = existing?.Arguments ?? string.Empty;
        _workDir = existing?.WorkingDirectory ?? string.Empty;
        _coverPath = existing?.CoverArtPath ?? string.Empty;
        _headerPath = existing?.HeaderImagePath ?? string.Empty;
        _heroPath = existing?.BackgroundArtPath ?? string.Empty;
        _logoPath = existing?.LogoImagePath ?? string.Empty;
        _genre = existing?.Genre ?? string.Empty;
        _rating = existing?.Rating ?? string.Empty;
        _description = existing?.StoreDescription ?? string.Empty;
        _multiplayer = existing?.MultiplayerInfo ?? string.Empty;
        _coop = existing?.CoOpInfo ?? string.Empty;
        _favorite = existing?.IsFavorite ?? (asApp ? false : true);
        _platform = existing?.Platform ?? "PC";
        _screenshotPath = existing?.StoreScreenshotPath ?? string.Empty;

        Build();
    }

    private string HeaderTitle => _existing != null ? (_asApp ? "Edit App" : "Edit Game") : (_asApp ? "Add App" : "Add Game");
    private string HeaderSub => _asApp
        ? "Create a shortcut to a web app or website. Pinned apps appear in My Apps and My Games."
        : "Add a native Linux executable, Steam app, or web link to your library.";

    private void Build()
    {
        Children.Clear();
        Focus.Clear();
        _pickRows.Clear();

        OverlayKit.AddBackdrop(this, 0.85, _asApp ? "#0B4B7A" : "#0B7A1E");
        OverlayKit.AddTopBar(this, HeaderTitle, HeaderSub, kicker: "DashX360 · Library", rightText: _existing != null ? "Editing existing entry" : "New library entry");

        // Preview panel
        var card = OverlayKit.Card(null, 10, 0.72);
        Ui.Place(card, 58, 138, 306, 474);
        var previewHost = new Canvas { Width = 306, Height = 474 };
        card.Child = previewHost;
        Children.Add(card);

        var coverBorder = new Border
        {
            Width = 176, Height = 252,
            CornerRadius = new CornerRadius(5),
            ClipToBounds = true,
            BorderBrush = Ui.B("#44FFFFFF"),
            BorderThickness = new Thickness(1),
            BoxShadow = new BoxShadows(new BoxShadow { Blur = 24, OffsetY = 8, Color = Color.FromArgb(120, 0, 0, 0) })
        };
        _preview = new CoverCardVisual { Width = 174, Height = 250 };
        coverBorder.Child = _preview;
        Ui.Place(coverBorder, 65, 26);
        previewHost.Children.Add(coverBorder);

        _previewTitle = Ui.ShadowTx("", 21, Brushes.White, FontWeight.Light, null, 270, TextAlignment.Center);
        Ui.Place(_previewTitle, 18, 296, 270, 30);
        previewHost.Children.Add(_previewTitle);
        _previewSub = Ui.Tx("", 13.5, Ui.B("#B8FFFFFF"), FontWeight.Normal, 270, TextAlignment.Center);
        Ui.Place(_previewSub, 18, 332, 270, 22);
        previewHost.Children.Add(_previewSub);
        var hint = Ui.Tx(_asApp ? "Shown as an app card in My Apps when titled clearly." : "Cover art, title, and launch details are previewed live.",
            12.5, Ui.B("#8CFFFFFF"), FontWeight.Normal, 260, TextAlignment.Center, wrap: true);
        Ui.Place(hint, 23, 402, 260, 40);
        previewHost.Children.Add(hint);
        UpdatePreview();

        BuildForm();
        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), _existing != null ? "Save Changes" : "Save"),
            ("B", Color.FromRgb(214, 70, 60), "Cancel"));
    }

    private void BuildForm()
    {
        var form = new FormList(Focus, 800, Shell.PlaySound) { Spacing = 6, DesignX = 390 };
        var sv = form.InScroll(830, 512, hiddenBar: true);
        Ui.Place(sv, 382, 130);
        Children.Add(sv);

        _titleField = form.AddField("Title", _title, _asApp ? "My Web App" : "Game title", v => { _title = v; UpdatePreview(); },
            hint: _asApp ? "Name shown in My Apps" : "Shown on tiles, details, and in your library");
        form.AddChoice("Launch Type", LaunchTypes, () => _launchType, v =>
        {
            _launchType = v;
            int focusIdx = Focus.Index;
            BuildFormRefresh(sv, focusIdx);
        }, icon: "gamepad", subtitle: "Executable, Steam app, or web link");

        if (_launchType == "Exe")
        {
            _exeField = form.AddField("Executable Path", _exe, "/usr/bin/game or command name", v => _exe = v,
                hint: "Path to a native Linux executable or command in PATH");
            form.AddButton("Browse for Executable", "folder", () => _ = PickFileInto("Executable Path", p => { _exe = p; _exeField?.SetText(p); }, "Choose executable"),
                subtitle: "Pick a file from your system", value: "Browse…", chevron: true, height: 54);
            form.AddField("Arguments", _arguments, "--fullscreen", v => _arguments = v, hint: "Optional command-line arguments");
            form.AddField("Working Directory", _workDir, "Defaults to the executable folder", v => _workDir = v, hint: "Optional starting directory");
        }
        else if (_launchType == "Steam")
        {
            form.AddField("Steam App ID", _steamId, "e.g. 976730", v => { _steamId = v; UpdatePreview(); },
                hint: "Numeric Steam App ID — launched with steam -applaunch");
            form.AddButton("Open Steam Store Page", "market", () =>
            {
                if (!string.IsNullOrWhiteSpace(_steamId) && _steamId.All(char.IsDigit))
                    Shell.OpenExternalUrl($"https://store.steampowered.com/app/{_steamId}/");
                else Shell.ShowToast("Enter a Steam App ID first", "Use the numeric ID from the store URL.", "info");
            }, subtitle: "Preview the store page for this App ID", value: "Open", chevron: true, height: 54);
        }
        else
        {
            form.AddField(_asApp ? "Website URL" : "URL", _exe, "https://example.com", v => { _exe = v; UpdatePreview(); },
                hint: "Opened in your default browser");
            form.AddButton("Test Link", "play", () =>
            {
                if (!string.IsNullOrWhiteSpace(_exe)) Shell.OpenExternalUrl(_exe);
                else Shell.ShowToast("Enter a URL first", "Example: https://example.com", "info");
            }, subtitle: "Open this link in your browser", value: "Open", chevron: true, height: 54);
        }

        form.AddButton("Choose Cover Image", "photo", () => _ = PickImageAsync("cover"), subtitle: FileLabel(_coverPath, "Portrait game cover (recommended 600×900)"), value: "Choose…", chevron: true, height: 56, configure: v => _pickRows["cover"] = v);
        form.AddButton("Choose Header Image", "photo", () => _ = PickImageAsync("header"), subtitle: FileLabel(_headerPath, "Wide header used on tiles and details"), value: "Choose…", chevron: true, height: 56, configure: v => _pickRows["header"] = v);
        form.AddButton("Choose Hero Background", "photo", () => _ = PickImageAsync("hero"), subtitle: FileLabel(_heroPath, "Full-screen details background (recommended 1920×620)"), value: "Choose…", chevron: true, height: 56, configure: v => _pickRows["hero"] = v);
        form.AddButton("Choose Logo Image", "photo", () => _ = PickImageAsync("logo"), subtitle: FileLabel(_logoPath, "Transparent PNG logo shown on the details page"), value: "Choose…", chevron: true, height: 56, configure: v => _pickRows["logo"] = v);

        form.AddField("Genre", _genre, "Action, Racing, RPG…", v => _genre = v, hint: "Optional genre label");
        form.AddField("Content Rating", _rating, "ESRB M, PEGI 18…", v => _rating = v, hint: "Optional rating");
        form.AddField("Description", _description, "Describe this game for the details page", v => _description = v, height: 84, multiline: true, hint: "Shown on the details screen");
        form.AddField("Multiplayer", _multiplayer, "e.g. 2–16 online", v => _multiplayer = v, hint: "Optional multiplayer information");
        form.AddField("Co-op", _coop, "e.g. 2–4 players", v => _coop = v, hint: "Optional co-op information");
        form.AddChoice("Platform", new[] { "PC", "Steam", "Linux", "Web", "Console" }, () => _platform, v => _platform = v, icon: "gamepad", height: 58);
        form.AddToggle("Pin to Favorites", _favorite, v => _favorite = v, icon: "star", subtitle: "Show this entry on the Favorites filter and dashboard pins", height: 58);

        form.AddButton(_existing != null ? "Save Changes" : (_asApp ? "Add App" : "Add Game"), "check", Save, subtitle: "Store this entry in your library", value: "Save", height: 58,
            configure: v => v.Accent = Color.FromRgb(4, 150, 34));
        if (_existing != null)
        {
            form.AddButton(_asApp ? "Delete App" : "Delete Game", "close", () =>
            {
                Shell.ShowConfirm("Delete " + _existing.Title, "Remove this entry from your DashX360 library? Files on disk stay untouched.", "Delete", () =>
                {
                    Shell.RemoveGame(_existing);
                    Shell.CloseOverlay();
                }, destructive: true);
            }, subtitle: "Remove this entry from your library", height: 56, configure: v => v.Accent = Color.FromRgb(190, 72, 56));
        }
        form.AddButton("Cancel", "close", () => Shell.CloseOverlay(), subtitle: "Discard changes and go back", height: 54);

        // Focus first field after opening.
        if (Focus.Items.Count > 0)
        {
            // handled in OnOpened
        }
    }

    private void BuildFormRefresh(ScrollViewer oldScroll, int focusIndex)
    {
        // Rebuild form while keeping the scroll container's parent children intact.
        if (Parent == null) { Build(); return; }
        var rootChildren = Children;
        // Easiest: rebuild everything, then restore focus near the same index.
        Build();
        if (Focus.Items.Count > 0) Focus.Focus(Math.Clamp(focusIndex, 0, Focus.Items.Count - 1), silent: true);
    }

    public override void OnOpened()
    {
        if (Focus.Items.Count > 0)
        {
            int contentStart = 0;
            Focus.Focus(contentStart, silent: true);
        }
    }

    private static string FileLabel(string path, string fallback)
    {
        if (string.IsNullOrWhiteSpace(path)) return fallback;
        try { return Path.GetFileName(path); } catch { return path; }
    }

    private void UpdatePreview()
    {
        if (_preview == null) return;
        string title = string.IsNullOrWhiteSpace(_title) ? (_asApp ? "New App" : "New Game") : _title.Trim();
        var temp = new GameMetadata
        {
            Title = title,
            LaunchType = _launchType,
            SteamAppId = _launchType == "Steam" ? _steamId : string.Empty,
            CoverArtPath = _coverPath,
            HeaderImagePath = _headerPath,
            BackgroundArtPath = _heroPath,
            LogoImagePath = _logoPath
        };
        string cover = string.Empty;
        if (!string.IsNullOrWhiteSpace(_coverPath))
        {
            var resolved = AppPaths.ResolveGamePath(_coverPath);
            if (File.Exists(resolved)) cover = resolved;
        }
        if (string.IsNullOrEmpty(cover))
        {
            var h = AppPaths.ResolveGamePath(_headerPath);
            if (!string.IsNullOrEmpty(h) && File.Exists(h)) cover = h;
        }
        if (string.IsNullOrEmpty(cover))
        {
            var hero = AppPaths.ResolveGamePath(_heroPath);
            if (!string.IsNullOrEmpty(hero) && File.Exists(hero)) cover = hero;
        }
        _preview.Game = temp;
        _preview.CoverPath = cover;
        _preview.InvalidateVisual();
        _previewTitle.Text = title;
        _previewSub.Text = _launchType switch
        {
            "Steam" => string.IsNullOrWhiteSpace(_steamId) ? "Steam app" : "Steam · App " + _steamId.Trim(),
            "Url" => "Web link",
            _ => "Native executable"
        };
    }

    private async Task PickFileInto(string label, Action<string> apply, string title)
    {
        var file = await Shell.PickFileAsync(title);
        if (string.IsNullOrWhiteSpace(file)) return;
        apply(file);
        UpdatePreview();
        Shell.ShowToast(label, Path.GetFileName(file), "folder");
    }

    private async Task PickImageAsync(string kind)
    {
        var file = await Shell.PickFileAsync("Choose image", "*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp", "*.gif");
        if (string.IsNullOrWhiteSpace(file)) return;
        if (Parent == null) return;
        try
        {
            var dir = Path.Combine(AppPaths.UserDataFolder, "GameArt");
            Directory.CreateDirectory(dir);
            var ext = Path.GetExtension(file);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".png";
            var dest = Path.Combine(dir, $"{kind}_{_id}_{DateTime.Now:yyyyMMdd_HHmmss}{ext}");
            File.Copy(file, dest, overwrite: true);
            switch (kind)
            {
                case "cover": _coverPath = dest; break;
                case "header": _headerPath = dest; break;
                case "hero": _heroPath = dest; break;
                case "logo": _logoPath = dest; break;
            }
            if (_pickRows.TryGetValue(kind, out var rv))
            {
                rv.Subtitle = Path.GetFileName(file);
                rv.InvalidateVisual();
            }
            UpdatePreview();
            Shell.ShowToast("Image selected", Path.GetFileName(file), "photo");
        }
        catch (Exception ex)
        {
            Shell.ShowToast("Could not use image", ex.Message, "warning");
        }
    }

    private void Save()
    {
        string title = (_title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            Shell.PlaySound("back");
            Shell.ShowToast("Title required", "Give this entry a name before saving.", "warning");
            return;
        }
        string type = _launchType;
        string exe = (_exe ?? string.Empty).Trim();
        string steamId = (_steamId ?? string.Empty).Trim();
        if (type == "Steam")
        {
            if (steamId.Length == 0)
            {
                Shell.PlaySound("back");
                Shell.ShowToast("Steam App ID required", "Enter the numeric App ID from the Steam store URL.", "warning");
                return;
            }
        }
        else if (exe.Length == 0)
        {
            Shell.PlaySound("back");
            Shell.ShowToast(type == "Url" ? "URL required" : "Executable required", type == "Url" ? "Enter a website address such as https://example.com." : "Choose an executable or command to launch.", "warning");
            return;
        }
        if (type == "Url" && !exe.Contains("://", StringComparison.Ordinal))
            exe = "https://" + exe;
        if (type == "Steam" && !steamId.All(char.IsDigit))
        {
            Shell.PlaySound("back");
            Shell.ShowToast("Invalid Steam App ID", "Steam App IDs are numbers — check the store URL.", "warning");
            return;
        }

        var g = _existing ?? new GameMetadata();
        g.Title = title;
        g.LaunchType = type;
        g.ExecutablePath = exe;
        g.SteamAppId = type == "Steam" ? steamId : string.Empty;
        g.Arguments = type == "Exe" ? (_arguments ?? string.Empty).Trim() : string.Empty;
        g.WorkingDirectory = type == "Exe" ? (_workDir ?? string.Empty).Trim() : string.Empty;
        g.CoverArtPath = _coverPath ?? string.Empty;
        g.HeaderImagePath = _headerPath ?? string.Empty;
        g.BackgroundArtPath = _heroPath ?? string.Empty;
        g.LogoImagePath = _logoPath ?? string.Empty;
        g.StoreScreenshotPath = _screenshotPath ?? string.Empty;
        g.Genre = (_genre ?? string.Empty).Trim();
        g.Rating = (_rating ?? string.Empty).Trim();
        g.StoreDescription = (_description ?? string.Empty).Trim();
        g.MultiplayerInfo = (_multiplayer ?? string.Empty).Trim();
        g.CoOpInfo = (_coop ?? string.Empty).Trim();
        g.Platform = string.IsNullOrWhiteSpace(_platform) ? "PC" : _platform;
        g.IsFavorite = _favorite;
        if (type == "Steam") g.LaunchCommand = $"steam -applaunch {steamId}";
        else if (g.LaunchCommand.StartsWith("steam -applaunch", StringComparison.OrdinalIgnoreCase)) g.LaunchCommand = string.Empty;

        if (_existing == null)
        {
            Shell.Store.Library.Games.Add(g);
        }
        Shell.Store.SaveLibrary();
        Shell.PlaySound("select");
        Shell.ShowToast(_existing != null ? "Saved" : (_asApp ? "App added" : "Game added"), $"{g.Title} · {type}", "check");
        Shell.RefreshTabContentsPublic();
        Shell.RefreshBladesVisual();
        Shell.CloseOverlay();
    }
}
