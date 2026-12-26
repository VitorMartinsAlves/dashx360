using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public sealed partial class MainWindow
{
    private OverlayBase? _activeOverlay => _overlay;
    private const double GridX = 225;
    private const double GridY = 178;

    private void BuildTabViews()
    {
        for (int i = 0; i < 8; i++)
        {
            _tabFocus[i] = new FocusGroup { FocusSound = "focus", PlaySound = PlaySound };
        }
        _tabViews[0] = BuildBingTab(_tabFocus[0]);
        _tabViews[1] = BuildHomeTab(_tabFocus[1]);
        _tabViews[2] = BuildSocialTab(_tabFocus[2]);
        _tabViews[3] = BuildVideoTab(_tabFocus[3]);
        _tabViews[4] = BuildGamesTab(_tabFocus[4]);
        _tabViews[5] = BuildMusicTab(_tabFocus[5]);
        _tabViews[6] = BuildAppsTab(_tabFocus[6]);
        _tabViews[7] = BuildSettingsTab(_tabFocus[7]);
        for (int i = 0; i < 8; i++)
        {
            _tabViews[i].IsVisible = i == _tab;
            _contentHost.Children.Add(_tabViews[i]);
        }
    }

    private TileButton AddTile(FocusGroup group, Canvas canvas, string tab, string key, string title, double x, double y, double w, double h,
        Action activate, string? image = null, string? icon = null, string? subtitle = "", bool green = false,
        string placeholder = "#FF202628", string? brand = null, string titleColor = "#FFFFFFFF",
        Action? details = null, Action? secondary = null, bool wrapTitle = true, double titleSize = 18,
        double offsetX = 0, double offsetY = 0)
    {
        var (finalTitle, finalSub, finalImage, zoom, ox, oy) = ResolveTile(tab, key, title, subtitle ?? "", image, offsetX, offsetY);
        var tileColor = Ui.AccentColor(_store.Settings.DashboardTileColor);
        var visual = new MetroTileVisual
        {
            Title = finalTitle,
            Subtitle = finalSub,
            ImagePath = finalImage,
            Icon = icon,
            BrandText = brand,
            IsGreen = green,
            TileColor = tileColor,
            PlaceholderColor = Ui.C(placeholder),
            TitleColor = Ui.C(titleColor),
            ImageZoom = zoom,
            ImageOffsetX = ox,
            ImageOffsetY = oy,
            TitleSize = titleSize
        };
        var button = new TileButton(visual, Brushes.Transparent, 0, null, 0, true)
        {
            Key = $"{tab}.{key}",
            DesignBounds = new Rect(x, y, w, h),
            OnFocus = () => { if (group.Current != null && group.Current != group.Items.FirstOrDefault(t => t.Key == $"{tab}.{key}")) { /* resolved below */ } }
        };
        button.OnFocus = () => group.FocusItem(button);
        button.Activated = () =>
        {
            MarkActivity();
            _audio.Play("select");
            if (TryLaunchTileOverride($"{tab}.{key}")) return;
            activate();
        };
        button.DetailsAction = details;
        button.SecondaryAction = secondary;
        var tile = button;
        button.FocusVisualChanged = focused =>
        {
            if (focused) { _lastActivity = DateTimeOffset.Now; }
        };
        group.Add(tile);
        Ui.Place(tile, GridX + x, GridY + y, w, h);
        canvas.Children.Add(tile);
        return tile;
    }

    private (string Title, string Subtitle, string? Image, double Zoom, double OffsetX, double OffsetY) ResolveTile(string tab, string key, string title, string subtitle, string? image, double defaultOffsetX = 0, double defaultOffsetY = 0)
    {
        string finalTitle = title, finalSub = subtitle;
        string? finalImage = string.IsNullOrWhiteSpace(image) ? null : AppPaths.FindAsset(image) ?? image;
        double zoom = 1.0, ox = defaultOffsetX, oy = defaultOffsetY;
        if (_store.Settings.DashboardTileCustomizations.TryGetValue($"{tab}.{key}", out var c))
        {
            if (!string.IsNullOrWhiteSpace(c.TitleOverride)) finalTitle = c.TitleOverride;
            if (!string.IsNullOrWhiteSpace(c.SecondaryTitleOverride)) finalSub = c.SecondaryTitleOverride;
            if (!string.IsNullOrWhiteSpace(c.ImagePath))
            {
                var custom = AppPaths.ResolveGamePath(c.ImagePath);
                if (File.Exists(custom)) finalImage = custom;
            }
            if (c.Zoom > 1.0) zoom = c.Zoom;
            if (c.OffsetX != 0) ox = c.OffsetX;
            if (c.OffsetY != 0) oy = c.OffsetY;
        }
        return (finalTitle, finalSub, finalImage, zoom, ox, oy);
    }

    private bool TryLaunchTileOverride(string tileKey)
    {
        if (!_store.Settings.DashboardTileCustomizations.TryGetValue(tileKey, out var c)) return false;
        var target = (c.LaunchExecutablePath ?? "").Trim();
        var web = (c.LaunchWebAddress ?? "").Trim();
        if (string.IsNullOrWhiteSpace(target) && string.IsNullOrWhiteSpace(web)) return false;
        if (!string.IsNullOrWhiteSpace(target))
        {
            if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || target.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                OpenExternalUrl(target);
                return true;
            }
            var temp = new GameMetadata { Title = c.TitleOverride ?? tileKey, LaunchType = "Exe", ExecutablePath = target };
            var result = _launcher.Launch(temp);
            if (!result.Ok) ShowToast("Launch failed", result.Message, "warning");
            else ShowToast("Launching", temp.Title, "play");
            return true;
        }
        OpenExternalUrl(web);
        return true;
    }

    private Canvas NewTabCanvas()
    {
        return new Canvas { Width = 1280, Height = 502, ClipToBounds = false, Background = Brushes.Transparent };
    }

    // ---------- Tab chrome / switching ----------
    public void ApplyTabChrome(int tab, bool silent)
    {
        _tab = Math.Clamp(tab, 0, 7);
        for (int i = 0; i < 8; i++)
        {
            _tabViews[i].IsVisible = i == _tab;
            bool active = i == _tab && !WantsBlades;
            _tabTexts[i].Foreground = active ? Brushes.White : Ui.B("#66FFFFFF");
            if (_tabTexts[i].RenderTransform is ScaleTransform st)
            {
                st.ScaleX = active ? 1.03 : 1.0;
                st.ScaleY = active ? 1.03 : 1.0;
            }
            _tabLabels[i].IsVisible = !WantsBlades;
        }
        UpdateBackground();
        _plainHeaderState.IsVisible = !WantsBlades && !_showStats;
        _statsState.IsVisible = !WantsBlades && _showStats;
        if (_tabFocus[_tab] is { Items.Count: > 0 } group)
        {
            int idx = Math.Clamp(_tabSavedFocus[_tab], 0, group.Items.Count - 1);
            group.Focus(idx, silent: true);
        }
        if (!silent)
        {
            _bgHost.Opacity = 0.35;
            Anim.Run(240, t => _bgHost.Opacity = 0.35 + 0.65 * t);
        }
        UpdateFooter();
    }

    public void SwitchTab(int index, bool silent = false)
    {
        index = Math.Clamp(index, 0, 7);
        if (WantsBlades)
        {
            if (index == 7) { ExitBladesToMetro(7); return; }
            _bladeIndex = index switch { 0 => 0, 1 => 1, 2 or 3 => 2, 4 => _bladeIndex, 5 or 6 => 3, _ => _bladeIndex };
            _blades?.SetBlade(_bladeIndex, !silent);
            return;
        }
        int prev = _tab;
        if (prev == index && !silent)
        {
            _tabFocus[_tab]?.MoveOrActivate(DashboardAction.Accept);
            return;
        }
        if (!silent)
        {
            int delta = index - prev;
            if (_store.Settings.DashboardSounds.Equals("Blades", StringComparison.OrdinalIgnoreCase))
                _audio.Play(index == 7 ? "tab-switch-4" : "tab");
            else
                _audio.Play(index > prev ? "page-right" : "page-left");
            _contentHost.Opacity = 0.25;
            var tt = new TranslateTransform(delta >= 0 ? 28 : -28, 0);
            _contentHost.RenderTransform = tt;
            Anim.Run(230, t =>
            {
                _contentHost.Opacity = 0.25 + 0.75 * t;
                tt.X = (delta >= 0 ? 28 : -28) * (1 - t);
            });
        }
        else
        {
            _contentHost.Opacity = 1;
            _contentHost.RenderTransform = null;
        }
        ApplyTabChrome(index, silent);
    }

    private void SaveCurrentTabFocus()
    {
        if (_tab >= 0 && _tab < 8 && _tabFocus[_tab] != null)
            _tabSavedFocus[_tab] = Math.Max(0, _tabFocus[_tab].Index);
    }

    // ---------- Bing ----------
    private Canvas BuildBingTab(FocusGroup group)
    {
        var canvas = NewTabCanvas();
        // "bing" wordmark
        var bing = Ui.ShadowTx("bing", 64, Brushes.White, FontWeight.Light, Color.FromArgb(110, 0, 0, 0), null, TextAlignment.Left);
        Ui.Place(bing, 164, 332, 160, 80);
        canvas.Children.Add(bing);

        // Search field rendered as one large focusable tile
        var fieldVisual = new BingSearchVisual();
        var tile = new TileButton(fieldVisual, Brushes.Transparent, 0, null, 0, true)
        {
            DesignBounds = new Rect(0, 0, 806, 86),
            OnFocus = () => group.FocusItem(tile)
        };
        tile.OnFocus = () => group.FocusItem(tile);
        tile.Activated = () => { if (!TryLaunchTileOverride("bing.search")) OpenSearch(""); };
        group.Add(tile);
        Ui.Place(tile, 305, 326, 806, 86);
        // TileButton draw white border when focused; default field border drawn inside BingSearchVisual.
        canvas.Children.Add(tile);

        // Quick suggestion chips
        var suggestions = new[] { "Halo 4", "Forza Horizon", "Xbox 360 dashboard", "Music visualizer" };
        double sx = 306;
        foreach (var s in suggestions)
        {
            var query = s;
            var chip = BuildSuggestionChip(s, () => { if (!TryLaunchTileOverride("bing.search")) OpenSearch(query); });
            Ui.Place(chip, sx, 430, 0, 36);
            canvas.Children.Add(chip);
            sx += EstimateChipWidth(s) + 14;
        }
        var hint = Ui.ShadowTx("Search the web with Bing — press A to open the on-screen keyboard", 17, Ui.B("#D9FFFFFF"));
        Ui.Place(hint, 306, 492, 700, 30);
        canvas.Children.Add(hint);
        return canvas;
    }

    private static double EstimateChipWidth(string text) => Math.Max(90, text.Length * 9.6 + 36);

    private TileButton BuildSuggestionChip(string text, Action click)
    {
        var label = Ui.Tx(text, 16, Brushes.White, FontWeight.Normal);
        var btn = new TileButton(new Border { Child = label, Padding = new Thickness(18, 0), Background = Ui.B("#33000000"), BorderBrush = Ui.B("#55FFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(18) }, Brushes.Transparent, 18, null, 0, false)
        {
            Activated = click
        };
        btn.SetFocusState(false);
        btn.PointerEntered += (_, _) => btn.Background = Ui.B("#44FFFFFF");
        btn.PointerExited += (_, _) => btn.Background = Brushes.Transparent;
        return btn;
    }

    // ---------- Home ----------
    private Canvas BuildHomeTab(FocusGroup group)
    {
        var c = NewTabCanvas();
        AddTile(group, c, "home", "open-tray", "Open Tray", 0, 0, 177, 122, OpenTray, icon: "tray", green: true, details: OpenTrayDetails);
        AddTile(group, c, "home", "pins", "My Pins", 0, 123, 177, 122, () => OpenMyGames("favorites"), icon: "pin", green: true);
        AddTile(group, c, "home", "recent", "Recent", 0, 246, 177, 122, () => OpenMyGames("recent"), icon: "clock", green: true);
        AddTile(group, c, "home", "halo", "Halo 4", 179, 0, 423, 242, () => OpenDetailsByTitle("Halo Reach", "Halo 4"), image: "Assets/Tiles/halo4home.jpg", details: () => OpenDetailsByTitle("Halo Reach", "Halo 4"));
        AddTile(group, c, "home", "dexter", "Dexter", 179, 244, 210, 124, () => { SwitchTab(3); }, image: "Assets/Tiles/dexterhome.jpg");
        AddTile(group, c, "home", "maroon5", "Maroon 5", 391, 244, 211, 124, OpenMusicPlayer, image: "Assets/Tiles/maroon5home.jpg");
        AddTile(group, c, "home", "kinect", "Kinect Central", 604, 0, 160, 122, () => OpenDetailsByTitle("Forza Horizon", "Kinect Central"), image: "Assets/Tiles/dancecentralhome.jpg", offsetY: -0.25);
        AddTile(group, c, "home", "sports", "Sports", 604, 123, 160, 122, () => { SwitchTab(3); }, image: "Assets/Tiles/espn.jpg");
        AddTile(group, c, "home", "youtube", "YouTube", 604, 246, 160, 122, () => OpenSearch(""), image: "Assets/Tiles/youtubehome.jpg");
        return c;
    }

    // ---------- Social ----------
    private Canvas BuildSocialTab(FocusGroup group)
    {
        var c = NewTabCanvas();
        AddTile(group, c, "social", "friends", "Friends", 0, 0, 177, 122, () => OpenGuide("friends"), icon: "friends", green: true,
            details: () => OpenGuide("friends"));
        AddTile(group, c, "social", "messages", "Messages", 0, 123, 177, 122, () => OpenGuide("messages"), icon: "chat", green: true);
        AddTile(group, c, "social", "signin", "Sign In / Out", 0, 246, 177, 122, OpenProfileEditor, icon: "person", green: true);
        AddTile(group, c, "social", "join", "Join the fun", 179, 0, 404, 368, () => OpenGuide("friends"), image: "Assets/Tiles/Social/join_the_fun_text.png");
        AddTile(group, c, "social", "party", "Party", 585, 0, 190, 120, () => OpenGuide("party"), icon: "controller", green: true);
        AddTile(group, c, "social", "achievements", "Achievements", 585, 123, 190, 121, () => OpenGuide("achievements"), icon: "trophy", green: true);
        AddTile(group, c, "social", "themes", "Profile & Themes", 585, 246, 190, 122, OpenProfileEditor, icon: "photo", green: true);
        var avatars = Ui.Img("Assets/Tiles/Social/transparent_avatars.png", Stretch.Uniform);
        avatars.Opacity = 0.95;
        Ui.Place(avatars, 804, 100, 330, 280);
        avatars.IsHitTestVisible = false;
        c.Children.Add(avatars);
        return c;
    }

    // ---------- Video ----------
    private Canvas BuildVideoTab(FocusGroup group)
    {
        var c = NewTabCanvas();
        AddTile(group, c, "video", "apps", "My Video Apps", 0, 0, 146, 148, () => SwitchTab(6), icon: "video", green: true);
        AddTile(group, c, "video", "marketplace", "Video Marketplace", 0, 150, 146, 148, () => MarketplaceUnavailable("Video Marketplace"), icon: "market", green: true);
        AddTile(group, c, "video", "feature", "The Dark Knight", 148, 0, 308, 301, () => OpenMediaLink("The Dark Knight", "https://www.youtube.com/results?search_query=The+Dark+Knight+trailer"), image: "Assets/Tiles/thedarkkightvideo.jpg", titleSize: 21);
        AddTile(group, c, "video", "cloudy", "Cloudy with a Chance of Meatballs", 458, 0, 148, 150, () => OpenMediaLink("Cloudy with a Chance of Meatballs", "https://www.youtube.com/results?search_query=Cloudy+with+a+Chance+of+Meatballs+trailer"), image: "Assets/Tiles/cloudywithachanceofmeatballsvideo.jpg", titleSize: 15);
        AddTile(group, c, "video", "recent", "Recent", 608, 0, 198, 150, () => ShowToast("Recent videos", "Your recently watched videos will appear here.", "video"), icon: "play", placeholder: "#FF2B2B2B", titleColor: "#FFFFFFFF", titleSize: 19);
        AddTile(group, c, "video", "kungfu", "Kung Fu Panda 2", 458, 152, 148, 149, () => OpenMediaLink("Kung Fu Panda 2", "https://www.youtube.com/results?search_query=Kung+Fu+Panda+2+trailer"), image: "Assets/Tiles/kungfupanda2video.jpg", titleSize: 17);
        AddTile(group, c, "video", "hbogo", "HBO GO", 608, 152, 198, 149, () => OpenMediaLink("HBO GO", "https://www.max.com/"), image: "Assets/Tiles/hbogovideo.jpg");
        return c;
    }

    // ---------- Games ----------
    private Canvas BuildGamesTab(FocusGroup group)
    {
        var c = NewTabCanvas();
        AddTile(group, c, "games", "mygames", "My Games", 0, 0, 155, 153, () => OpenMyGames("all"), icon: "gamepad", green: true, details: () => OpenMyGames("all"));
        AddTile(group, c, "games", "marketplace", "Game Marketplace", 0, 155, 155, 149, () => MarketplaceUnavailable("Game Marketplace"), icon: "bag", green: true, wrapTitle: true, titleSize: 17);
        AddTile(group, c, "games", "forza", "Forza Horizon", 157, 0, 400, 303, () => OpenDetailsByTitle("Forza Horizon", "Forza Horizon"), image: "Assets/Tiles/forzahorizongames.jpg", subtitle: "December IGN Pack", titleSize: 22);
        AddTile(group, c, "games", "minecraft", "Minecraft", 559, 0, 200, 151, () => OpenDetailsByTitle("Minecraft", "Minecraft"), image: "Assets/Tiles/minecraftgames.jpg");
        AddTile(group, c, "games", "blackops", "Black Ops II", 559, 153, 200, 150, () => OpenDetailsByTitle("Black Ops II", "Call of Duty: Black Ops II"), image: "Assets/Tiles/blackops2games.jpg");
        return c;
    }

    // ---------- Music ----------
    private Canvas BuildMusicTab(FocusGroup group)
    {
        var c = NewTabCanvas();
        AddTile(group, c, "music", "player", "Music Player", 0, 0, 148, 148, OpenMusicPlayer, icon: "music", green: true, details: OpenMusicPlayer);
        AddTile(group, c, "music", "marketplace", "Music Marketplace", 0, 150, 148, 148, () => MarketplaceUnavailable("Music Marketplace"), icon: "disc", green: true, titleSize: 17);
        AddTile(group, c, "music", "feature", "Overexposed", 150, 0, 306, 298, OpenMusicPlayer, image: "Assets/Tiles/overexposedmusic.jpg", subtitle: "Maroon 5 - Overexposed", titleSize: 22);
        AddTile(group, c, "music", "recent", "Recent Music", 458, 0, 158, 148, OpenMusicPlayer, image: "Assets/Tiles/evanescencerecent.png", titleSize: 17);
        AddTile(group, c, "music", "search", "Search", 618, 0, 188, 148, () => OpenSearch(""), icon: "search", placeholder: "#FF191919", titleColor: "#FFFFFFFF", titleSize: 19);
        AddTile(group, c, "music", "panchiko", "Panchiko", 458, 150, 348, 148, OpenMusicPlayer, image: "Assets/Tiles/panchikomusic.jpg");
        return c;
    }

    // ---------- Apps ----------
    private Canvas BuildAppsTab(FocusGroup group)
    {
        var c = NewTabCanvas();
        AddTile(group, c, "apps", "myapps", "My Apps", 0, 0, 148, 148, OpenMyApps, icon: "apps", green: true);
        AddTile(group, c, "apps", "browse", "Browse Apps", 0, 150, 148, 148, OpenMyApps, icon: "bag", green: true);
        AddTile(group, c, "apps", "hbogo", "HBO GO", 150, 0, 306, 298, () => OpenAppLink("HBO GO", "https://www.max.com/"), image: "Assets/Tiles/hbogoapps.jpg", brand: "HBO GO", placeholder: "#FF101010");
        AddTile(group, c, "apps", "netflix", "Netflix", 458, 0, 158, 148, () => OpenAppLink("Netflix", "https://www.netflix.com/"), image: "Assets/Tiles/netflixapps.png", brand: "NETFLIX", placeholder: "#FF141414");
        AddTile(group, c, "apps", "youtube", "YouTube", 618, 0, 188, 148, () => OpenAppLink("YouTube", "https://www.youtube.com/"), image: "Assets/Tiles/youtubeapps.jpg", brand: "YouTube", placeholder: "#FF181818");
        AddTile(group, c, "apps", "hulu", "Hulu Plus", 458, 150, 158, 148, () => OpenAppLink("Hulu", "https://www.hulu.com/"), brand: "hulu", placeholder: "#FF1CE783", titleColor: "#FF101010");
        AddTile(group, c, "apps", "espn", "ESPN", 618, 150, 188, 148, () => OpenAppLink("ESPN", "https://www.espn.com/"), brand: "ESPN", placeholder: "#FFD20A0A");
        return c;
    }

    // ---------- Tile actions ----------
    private GameMetadata? FindGame(string title)
    {
        return _store.Library.Games.FirstOrDefault(g => string.Equals(g.Title, title, StringComparison.OrdinalIgnoreCase))
            ?? _store.Library.Games.FirstOrDefault(g => g.Title.Contains(title, StringComparison.OrdinalIgnoreCase));
    }

    private GameMetadata? TrayGame()
    {
        if (!string.IsNullOrWhiteSpace(_store.Settings.OpenTrayGameId))
        {
            var pinned = _store.Library.Games.FirstOrDefault(g => g.Id == _store.Settings.OpenTrayGameId);
            if (pinned != null) return pinned;
        }
        return _store.Library.Games.FirstOrDefault(g => g.IsFavorite) ?? _store.Library.Games.FirstOrDefault();
    }

    private void OpenTray()
    {
        var game = TrayGame();
        if (game == null)
        {
            ShowToast("Open Tray", "No game is in the tray. Add or scan games first.", "disc");
            OpenMyGames("all");
            return;
        }
        if (!string.IsNullOrWhiteSpace(_store.Settings.OpenTrayGameId)) OpenGameDetails(game);
        else OpenGameDetails(game);
    }

    private void OpenTrayDetails()
    {
        var game = TrayGame();
        if (game != null) OpenGameDetails(game);
        else OpenMyGames("all");
    }

    private void OpenDetailsByTitle(string title, string fallbackTitle)
    {
        var game = FindGame(title);
        if (game != null) { OpenGameDetails(game); return; }
        ShowToast(fallbackTitle, "Not in your library yet — scan Steam or add a game to open its details.", "info");
    }

    private void MarketplaceUnavailable(string name)
    {
        _audio.Play("back");
        ShowToast(name, "The classic Marketplace is offline. Use My Games to launch or scan your library.", "market");
    }

    private void OpenMediaLink(string title, string url)
    {
        if (TryLaunchTileOverrideForTitle(title)) return;
        ShowToast("Opening in browser", title, "play");
        OpenExternalUrl(url);
    }

    private bool TryLaunchTileOverrideForTitle(string title) => false;

    private void OpenAppLink(string name, string url)
    {
        ShowToast("Opening " + name, "Launching in your default browser…", "play");
        OpenExternalUrl(url);
    }

    public void OpenExternalUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        if (!url.Contains("://", StringComparison.Ordinal)) url = "https://" + url;
        if (!LinuxShell.OpenUrl(url))
            ShowToast("Could not open browser", "Install xdg-utils (xdg-open) to open links.", "warning");
    }

    private sealed class BingSearchVisual : Control
    {
        public override void Render(DrawingContext ctx)
        {
            var w = Bounds.Width;
            var h = Bounds.Height;
            if (w <= 2 || h <= 2) return;
            var rect = new Rect(1, 1, w - 2, h - 2);
            ctx.DrawRectangle(Ui.B("#8C0E1012"), new Pen(Ui.B("#F2FFFFFF"), 2), rect, 1, 1);
            Draw.TextAt(ctx, "search Xbox for TV…", 26, (h - 38) / 2, 27, Ui.B("#F2FFFFFF"), FontWeight.Light);
            IconRenderer.Draw(ctx, "search", w - 46, h / 2, 30, Brushes.White);
            var glow = Ui.VGradient(Color.FromArgb(26, 255, 255, 255), Color.FromArgb(0, 255, 255, 255));
            ctx.FillRectangle(glow, new Rect(2, 2, w - 4, 24));
        }
    }
}
