using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public sealed class TileDef
{
    public string Tab { get; init; } = string.Empty;
    public string Key { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Secondary { get; init; } = string.Empty;
    public double X { get; init; }
    public double Y { get; init; }
    public double W { get; init; }
    public double H { get; init; }
    public bool IsGreen { get; init; }
    public string Icon { get; init; } = string.Empty;
    public string Image { get; init; } = string.Empty;
    public string Placeholder { get; init; } = "#FF202628";
    public string Brand { get; init; } = string.Empty;
    public string TitleColor { get; init; } = "#FFFFFFFF";
    public bool ImageEditable { get; init; } = true;
    public bool LaunchEditable { get; init; } = true;
    public double DefaultOffsetY { get; init; }
    public string FullKey => $"{Tab}.{Key}";
    public string KindLabel => IsGreen ? "Icon tile" : ImageEditable ? "Artwork tile" : "Tile";
}

public static class DashboardTileCatalog
{
    public static readonly (string key, string title)[] Tabs =
    {
        ("home", "Home"), ("video", "Video"), ("games", "Games"), ("music", "Music"), ("apps", "Apps")
    };

    private static List<TileDef>? _all;
    public static IReadOnlyList<TileDef> All => _all ??= Build();

    public static IReadOnlyList<TileDef> ForTab(string tab) => All.Where(t => t.Tab == tab).ToList();

    private static List<TileDef> Build()
    {
        var list = new List<TileDef>();
        void Add(string tab, string key, string title, double x, double y, double w, double h, bool green = false, string icon = "",
            string image = "", string placeholder = "#FF202628", string brand = "", string titleColor = "#FFFFFFFF",
            bool imageEditable = true, bool launchEditable = true, string secondary = "", double offsetY = 0)
        {
            list.Add(new TileDef
            {
                Tab = tab, Key = key, Title = title, X = x, Y = y, W = w, H = h, IsGreen = green, Icon = icon,
                Image = image, Placeholder = placeholder, Brand = brand, TitleColor = titleColor,
                ImageEditable = imageEditable, LaunchEditable = launchEditable, Secondary = secondary, DefaultOffsetY = offsetY
            });
        }

        // Home
        Add("home", "open-tray", "Open Tray", 0, 0, 177, 122, green: true, icon: "tray", launchEditable: false);
        Add("home", "pins", "My Pins", 0, 123, 177, 122, green: true, icon: "pin", launchEditable: false);
        Add("home", "recent", "Recent", 0, 246, 177, 122, green: true, icon: "clock", launchEditable: false);
        Add("home", "halo", "Halo 4", 179, 0, 423, 242, image: "Assets/Tiles/halo4home.jpg");
        Add("home", "dexter", "Dexter", 179, 244, 210, 124, image: "Assets/Tiles/dexterhome.jpg");
        Add("home", "maroon5", "Maroon 5", 391, 244, 211, 124, image: "Assets/Tiles/maroon5home.jpg");
        Add("home", "kinect", "Kinect Central", 604, 0, 160, 122, image: "Assets/Tiles/dancecentralhome.jpg", offsetY: -0.25);
        Add("home", "sports", "Sports", 604, 123, 160, 122, image: "Assets/Tiles/espn.jpg");
        Add("home", "youtube", "YouTube", 604, 246, 160, 122, image: "Assets/Tiles/youtubehome.jpg");

        // Video
        Add("video", "apps", "My Video Apps", 0, 0, 146, 148, green: true, icon: "video", launchEditable: false);
        Add("video", "marketplace", "Video Marketplace", 0, 150, 146, 148, green: true, icon: "market", launchEditable: false);
        Add("video", "feature", "The Dark Knight", 148, 0, 308, 301, image: "Assets/Tiles/thedarkkightvideo.jpg");
        Add("video", "cloudy", "Cloudy with a Chance of Meatballs", 458, 0, 148, 150, image: "Assets/Tiles/cloudywithachanceofmeatballsvideo.jpg");
        Add("video", "recent", "Recent", 608, 0, 198, 150, icon: "play", placeholder: "#FF2B2B2B", imageEditable: false);
        Add("video", "kungfu", "Kung Fu Panda 2", 458, 152, 148, 149, image: "Assets/Tiles/kungfupanda2video.jpg");
        Add("video", "hbogo", "HBO GO", 608, 152, 198, 149, image: "Assets/Tiles/hbogovideo.jpg");

        // Games
        Add("games", "mygames", "My Games", 0, 0, 155, 153, green: true, icon: "gamepad", launchEditable: false);
        Add("games", "marketplace", "Game Marketplace", 0, 155, 155, 149, green: true, icon: "bag", launchEditable: false);
        Add("games", "forza", "Forza Horizon", 157, 0, 400, 303, image: "Assets/Tiles/forzahorizongames.jpg", secondary: "December IGN Pack");
        Add("games", "minecraft", "Minecraft", 559, 0, 200, 151, image: "Assets/Tiles/minecraftgames.jpg");
        Add("games", "blackops", "Black Ops II", 559, 153, 200, 150, image: "Assets/Tiles/blackops2games.jpg");

        // Music
        Add("music", "player", "Music Player", 0, 0, 148, 148, green: true, icon: "music", launchEditable: false);
        Add("music", "marketplace", "Music Marketplace", 0, 150, 148, 148, green: true, icon: "disc", launchEditable: false);
        Add("music", "feature", "Overexposed", 150, 0, 306, 298, image: "Assets/Tiles/overexposedmusic.jpg", secondary: "Maroon 5 - Overexposed");
        Add("music", "recent", "Recent Music", 458, 0, 158, 148, image: "Assets/Tiles/evanescencerecent.png");
        Add("music", "search", "Search", 618, 0, 188, 148, icon: "search", placeholder: "#FF191919", imageEditable: false);
        Add("music", "panchiko", "Panchiko", 458, 150, 348, 148, image: "Assets/Tiles/panchikomusic.jpg");

        // Apps
        Add("apps", "myapps", "My Apps", 0, 0, 148, 148, green: true, icon: "apps", launchEditable: false);
        Add("apps", "browse", "Browse Apps", 0, 150, 148, 148, green: true, icon: "bag", launchEditable: false);
        Add("apps", "hbogo", "HBO GO", 150, 0, 306, 298, image: "Assets/Tiles/hbogoapps.jpg", placeholder: "#FF101010", brand: "HBO GO");
        Add("apps", "netflix", "Netflix", 458, 0, 158, 148, image: "Assets/Tiles/netflixapps.png", placeholder: "#FF141414", brand: "NETFLIX");
        Add("apps", "youtube", "YouTube", 618, 0, 188, 148, image: "Assets/Tiles/youtubeapps.jpg", placeholder: "#FF181818", brand: "YouTube");
        Add("apps", "hulu", "Hulu Plus", 458, 150, 158, 148, placeholder: "#FF1CE783", brand: "hulu", titleColor: "#FF101010");
        Add("apps", "espn", "ESPN", 618, 150, 188, 148, placeholder: "#FFD20A0A", brand: "ESPN");
        return list;
    }
}

public sealed class DashboardCustomizerOverlay : OverlayBase
{
    private string _tab = "home";
    private int _contentStart;

    public DashboardCustomizerOverlay(MainWindow shell) : base(shell)
    {
        Build();
    }

    public override void RefreshData() => Build();

    private void Build()
    {
        Children.Clear();
        Focus.Clear();
        OverlayKit.AddBackdrop(this, 0.84, "#0B7A1E");
        OverlayKit.AddTopBar(this, "Customize Tiles", "Personalize dashboard tiles with custom artwork, titles, launch targets, crop, zoom, and color.", kicker: "Dashboard · Dashboard Customization", rightText: "Changes apply instantly");

        var nav = new ListColumn(Focus, 248, Shell.PlaySound) { Spacing = 6, DesignX = 66 };
        foreach (var (key, title) in DashboardTileCatalog.Tabs)
        {
            bool active = key == _tab;
            var k = key;
            nav.AddRow(title, active ? "Customize tiles on this tab" : "Switch tab", active ? "check" : "grid", () =>
            {
                if (_tab == k) { Focus.Focus(_contentStart, silent: true); return; }
                _tab = k;
                Build();
                int target = Math.Min(Focus.Items.Count - 1, _contentStart);
                if (target >= 0) Focus.Focus(target, silent: false);
            }, value: active ? "Editing" : "", configure: v => v.TitleSize = 19);
        }
        var navSv = nav.InScroll(248, 504, hiddenBar: true);
        Ui.Place(navSv, 66, 136);
        Children.Add(navSv);

        var panel = OverlayKit.Card(null, 10, 0.72);
        Ui.Place(panel, 342, 130, 872, 524);
        Children.Add(panel);

        var content = new ListColumn(Focus, 812, Shell.PlaySound) { Spacing = 6, DesignX = 392 };
        _contentStart = Focus.Items.Count;

        var st = Shell.Store.Settings;
        foreach (var def in DashboardTileCatalog.ForTab(_tab))
        {
            var d = def;
            bool customized = st.DashboardTileCustomizations.ContainsKey(d.FullKey);
            string title = customized && st.DashboardTileCustomizations.TryGetValue(d.FullKey, out var c) && !string.IsNullOrWhiteSpace(c.TitleOverride) ? c.TitleOverride : d.Title;
            content.AddRow(title, $"{d.W:0}×{d.H:0} at ({d.X:0}, {d.Y:0}) · {d.KindLabel}{(d.ImageEditable ? " · custom image" : "")}",
                d.IsGreen ? d.Icon : (string.IsNullOrEmpty(d.Image) ? (string.IsNullOrEmpty(d.Icon) ? "photo" : d.Icon) : "photo"),
                () => Shell.OpenOverlay(new TileEditorOverlay(Shell, d)),
                value: customized ? "Customized" : "Default", chevron: true, height: 62);
        }

        content.AddRow("Reset All Tile Customizations", "Restore original artwork, titles, crop, and launch settings for every tile.", "close", () =>
        {
            Shell.ShowConfirm("Reset tile customizations", "Restore every dashboard tile to its original image, title, and launch behavior?", "Reset", () =>
            {
                Shell.Store.Settings.DashboardTileCustomizations.Clear();
                Shell.Store.SaveSettings();
                Shell.RefreshTabContents();
                Shell.ShowToast("Tiles restored", "All dashboard tiles are back to their original look.", "check");
                RefreshData();
            }, destructive: true);
        }, chevron: true, height: 62);

        content.AddRow("Dashboard Tile Color", "Change the accent color used by the signature green icon tiles.", "photo", () =>
        {
            CycleTileColor();
            RefreshData();
        }, value: CurrentColorName(), chevron: true, height: 62);

        var sv = content.InScroll(812, 496, hiddenBar: true);
        Ui.Place(sv, 372, 144);
        Children.Add(sv);

        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), "Edit Tile"), ("B", Color.FromRgb(214, 70, 60), "Back"));
    }

    private static readonly (string name, string hex)[] Colors =
    {
        ("Xbox Green", "#FF028D02"), ("Azure Blue", "#FF0B6FA4"), ("Crimson", "#FFB02525"),
        ("Amber", "#FFD9661A"), ("Violet", "#FF8F58D6"), ("Graphite", "#FF3C4143")
    };

    private string CurrentColorName()
    {
        var cur = Shell.Store.Settings.DashboardTileColor;
        return Colors.FirstOrDefault(c => string.Equals(c.hex, cur, StringComparison.OrdinalIgnoreCase)).name ?? "Custom";
    }

    private void CycleTileColor()
    {
        var cur = Shell.Store.Settings.DashboardTileColor;
        int pos = Array.FindIndex(Colors, c => string.Equals(c.hex, cur, StringComparison.OrdinalIgnoreCase));
        var next = Colors[(pos + 1 + Colors.Length) % Colors.Length];
        Shell.Store.Settings.DashboardTileColor = next.hex;
        Shell.Store.SaveSettings();
        Shell.ApplyTileAccentColor();
        Shell.ShowToast("Tile color updated", next.name, "photo");
    }
}

public sealed class TileEditorOverlay : FieldOverlayBase
{
    private readonly TileDef _def;
    private readonly string _title;
    private readonly string _secondary;
    private readonly string _launchExe;
    private readonly string _launchWeb;
    private string _imagePath;
    private double _zoom;
    private double _offsetX;
    private double _offsetY;

    private MetroTileVisual _preview = null!;
    private Border _previewHost = null!;
    private RowVisual? _imageRow;

    public TileEditorOverlay(MainWindow shell, TileDef def) : base(shell)
    {
        _def = def;
        shell.Store.Settings.DashboardTileCustomizations.TryGetValue(def.FullKey, out var c);
        _title = !string.IsNullOrWhiteSpace(c?.TitleOverride) ? c!.TitleOverride! : def.Title;
        _secondary = !string.IsNullOrWhiteSpace(c?.SecondaryTitleOverride) ? c!.SecondaryTitleOverride! : def.Secondary;
        _imagePath = c?.ImagePath ?? string.Empty;
        _launchExe = c?.LaunchExecutablePath ?? string.Empty;
        _launchWeb = c?.LaunchWebAddress ?? string.Empty;
        _zoom = c?.Zoom > 1.0 ? c.Zoom : 1.0;
        _offsetX = c?.OffsetX ?? 0;
        _offsetY = c?.OffsetY ?? def.DefaultOffsetY;

        OverlayKit.AddBackdrop(this, 0.84, "#0B7A1E");
        OverlayKit.AddTopBar(this, "Customize Tile", $"{def.Tab} tab · {def.Title} · {def.W:0}×{def.H:0} at ({def.X:0}, {def.Y:0})", kicker: "Dashboard · Tiles", rightText: "Tile customization");
        BuildPreview();
        BuildForm();
        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), "Save"), ("B", Color.FromRgb(214, 70, 60), "Cancel"));
    }

    private void BuildPreview()
    {
        var card = OverlayKit.Card(null, 10, 0.72);
        Ui.Place(card, 58, 142, 330, 330);
        Children.Add(card);
        var host = new Canvas { Width = 330, Height = 330 };
        card.Child = host;

        double scale = Math.Min(292 / _def.W, 232 / _def.H);
        double pw = _def.W * scale, ph = _def.H * scale;
        _previewHost = new Border
        {
            Width = pw + 6,
            Height = ph + 6,
            Background = Brushes.Black,
            BorderBrush = Ui.B("#33FFFFFF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            ClipToBounds = true,
            BoxShadow = new BoxShadows(new BoxShadow { Blur = 22, OffsetY = 8, Color = Color.FromArgb(110, 0, 0, 0) })
        };
        _preview = new MetroTileVisual
        {
            Width = pw,
            Height = ph,
            TileColor = Ui.AccentColor(Shell.Store.Settings.DashboardTileColor),
            PlaceholderColor = Ui.C(_def.Placeholder),
            BrandText = string.IsNullOrEmpty(_def.Brand) ? null : _def.Brand,
            Icon = string.IsNullOrEmpty(_def.Icon) ? null : _def.Icon,
            IsGreen = _def.IsGreen,
            TitleColor = Ui.C(_def.TitleColor),
            TitleSize = _def.H >= 240 ? 22 : (_def.W >= 300 ? 21 : 17)
        };
        _previewHost.Child = _preview;
        Ui.Place(_previewHost, (330 - (pw + 6)) / 2, 24 + (232 - ph) / 2);
        host.Children.Add(_previewHost);

        var caption = Ui.Tx("Live preview", 13, Ui.B("#B0FFFFFF"), FontWeight.Medium, 300, TextAlignment.Center);
        Ui.Place(caption, 15, 288, 300, 20);
        host.Children.Add(caption);
        var hint = Ui.Tx(string.IsNullOrEmpty(_def.Image) ? "No image chosen — brand placeholder is shown." : "Shows your custom crop, zoom, offset, title, and image.", 11.5, Ui.B("#8CFFFFFF"), FontWeight.Normal, 294, TextAlignment.Center, wrap: true);
        Ui.Place(hint, 18, 304, 294, 30);
        host.Children.Add(hint);
        UpdatePreview();
    }

    private string EffectiveImage()
    {
        if (!string.IsNullOrWhiteSpace(_imagePath))
        {
            var p = AppPaths.ResolveGamePath(_imagePath);
            if (File.Exists(p)) return p;
        }
        if (!_def.IsGreen && !string.IsNullOrWhiteSpace(_def.Image))
            return AppPaths.FindAsset(_def.Image) ?? _def.Image;
        return string.Empty;
    }

    private void UpdatePreview()
    {
        if (_preview == null) return;
        _preview.Title = _title;
        _preview.Subtitle = _secondary;
        _preview.ImagePath = EffectiveImage();
        _preview.ImageZoom = Math.Max(1.0, _zoom);
        _preview.ImageOffsetX = _offsetX;
        _preview.ImageOffsetY = _offsetY;
        _preview.BrandText = string.IsNullOrEmpty(_def.Brand) ? null : _def.Brand;
        _preview.TileColor = Ui.AccentColor(Shell.Store.Settings.DashboardTileColor);
        _preview.InvalidateVisual();
    }

    private void BuildForm()
    {
        var form = new FormList(Focus, 756, Shell.PlaySound) { Spacing = 6, DesignX = 424 };
        var sv = form.InScroll(790, 510, hiddenBar: true);
        Ui.Place(sv, 416, 132);
        Children.Add(sv);

        form.AddField(_def.IsGreen ? "Tile Title" : "Display Title", _title, _def.Title, v =>
        {
            _title = v;
            UpdatePreview();
        }, onSubmit: Save, hint: "Leave blank to use the original title");

        form.AddField("Secondary Title", _secondary, _def.Secondary.Length > 0 ? _def.Secondary : "Optional subtitle", v =>
        {
            _secondary = v;
            UpdatePreview();
        }, onSubmit: Save, hint: "Smaller line shown above the title");

        if (_def.ImageEditable)
        {
            form.AddButton("Tile Image", "photo", () => _ = PickImageAsync(),
                subtitle: string.IsNullOrEmpty(_imagePath) ? (_def.Image.Length > 0 ? "Using " + Path.GetFileName(_def.Image) : "Using the brand placeholder") : Path.GetFileName(_imagePath),
                value: "Choose…", chevron: true, height: 62, configure: v => _imageRow = v);
            form.AddButton("Reset Image to Default", "repeat", () =>
            {
                _imagePath = string.Empty;
                if (_imageRow != null)
                {
                    _imageRow.Subtitle = _def.Image.Length > 0 ? "Using " + Path.GetFileName(_def.Image) : "Using the brand placeholder";
                    _imageRow.InvalidateVisual();
                }
                UpdatePreview();
                Shell.PlaySound("guide-select");
            }, subtitle: "Clear any custom image chosen for this tile", height: 56);

            AddSliderRow(form, "Image Zoom", "Use Left / Right to change zoom (1.00× – 2.00×)", () => _zoom, v =>
            {
                _zoom = Math.Clamp(v, 1.0, 2.0);
                UpdatePreview();
            }, () => $"{_zoom:0.00}×", 1.0, 2.0, 0.05);

            AddSliderRow(form, "Move Left / Right", "Shift the artwork horizontally inside the tile", () => _offsetX, v =>
            {
                _offsetX = Math.Clamp(v, -1, 1);
                UpdatePreview();
            }, () => $"{_offsetX:+0.00;-0.00;0.00}", -1, 1, 0.05);

            AddSliderRow(form, "Move Up / Down", "Shift the artwork vertically inside the tile", () => _offsetY, v =>
            {
                _offsetY = Math.Clamp(v, -1, 1);
                UpdatePreview();
            }, () => $"{_offsetY:+0.00;-0.00;0.00}", -1, 1, 0.05);
        }

        if (_def.LaunchEditable)
        {
            form.AddField("Launch Executable or URL", _launchExe, "e.g. /usr/bin/game or https://…", v => _launchExe = v, onSubmit: Save,
                hint: "Optional — overrides what selecting this tile launches");
            form.AddField("Launch Web Address", _launchWeb, "https://example.com", v => _launchWeb = v, onSubmit: Save,
                hint: "Optional — opens in your default browser");
        }

        form.AddButton("Save Tile", "check", Save, subtitle: "Apply changes to the dashboard", value: "Save", height: 58,
            configure: v => v.Accent = Color.FromRgb(4, 150, 34));
        form.AddButton("Reset This Tile", "close", ResetTile, subtitle: "Restore this tile to its original look and behavior", height: 56);
        form.AddButton("Cancel", "close", () => Shell.CloseOverlay(), subtitle: "Discard changes", height: 54);
    }

    private static void AddSliderRow(FormList form, string title, string subtitle, Func<double> get, Action<double> set, Func<string> format, double min, double max, double step)
    {
        RowVisual? visual = null;
        var btn = form.AddButton(title, "grid", () => { }, subtitle: subtitle, value: format(), height: 56, configure: v =>
        {
            v.Progress = (get() - min) / (max - min);
            visual = v;
        });
        btn.Activated = () =>
        {
            // Accept cycles gently upward for controller convenience.
            double next = get() + step;
            if (next > max + 0.0001) next = min;
            set(next);
            if (visual != null)
            {
                visual.Value = format();
                visual.Progress = (get() - min) / (max - min);
                visual.InvalidateVisual();
            }
        };
        btn.ActionInterceptor = action =>
        {
            if (action is not (DashboardAction.Left or DashboardAction.Right or DashboardAction.Accept)) return false;
            double delta = action switch { DashboardAction.Left => -step, DashboardAction.Right => step, _ => step };
            double next = get() + delta;
            if (next > max + 0.0001) next = min;
            if (next < min - 0.0001) next = max;
            set(next);
            if (visual != null)
            {
                visual.Value = format();
                visual.Progress = (get() - min) / (max - min);
                visual.InvalidateVisual();
            }
            return true;
        };
    }

    private async Task PickImageAsync()
    {
        var file = await Shell.PickFileAsync("Choose tile artwork", "*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp");
        if (string.IsNullOrWhiteSpace(file)) return;
        if (Parent == null) return;
        try
        {
            var dir = Path.Combine(AppPaths.UserDataFolder, "TileImages");
            Directory.CreateDirectory(dir);
            var ext = Path.GetExtension(file);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".png";
            var dest = Path.Combine(dir, $"{_def.Tab}_{_def.Key}_{DateTime.Now:yyyyMMdd_HHmmss}{ext}");
            File.Copy(file, dest, overwrite: true);
            _imagePath = dest;
            if (_imageRow != null)
            {
                _imageRow.Subtitle = Path.GetFileName(file);
                _imageRow.InvalidateVisual();
            }
            UpdatePreview();
            Shell.ShowToast("Tile image chosen", "Its crop is shown in the preview. Choose Save Tile to keep it.", "photo");
        }
        catch (Exception ex)
        {
            Shell.ShowToast("Could not use image", ex.Message, "warning");
        }
    }

    private void Save()
    {
        var st = Shell.Store.Settings;
        var cust = new DashboardTileCustomization
        {
            ImagePath = _imagePath ?? string.Empty,
            TitleOverride = string.Equals(_title.Trim(), _def.Title, StringComparison.Ordinal) ? string.Empty : _title.Trim(),
            SecondaryTitleOverride = string.Equals(_secondary.Trim(), _def.Secondary, StringComparison.Ordinal) ? string.Empty : _secondary.Trim(),
            LaunchExecutablePath = _def.LaunchEditable ? _launchExe.Trim() : string.Empty,
            LaunchWebAddress = _def.LaunchEditable ? _launchWeb.Trim() : string.Empty,
            Zoom = Math.Clamp(_zoom, 1.0, 2.0),
            OffsetX = Math.Clamp(_offsetX, -1, 1),
            OffsetY = Math.Clamp(_offsetY, -1, 1)
        };
        bool isDefault = string.IsNullOrWhiteSpace(cust.ImagePath) && string.IsNullOrWhiteSpace(cust.TitleOverride) &&
                         string.IsNullOrWhiteSpace(cust.SecondaryTitleOverride) && string.IsNullOrWhiteSpace(cust.LaunchExecutablePath) &&
                         string.IsNullOrWhiteSpace(cust.LaunchWebAddress) && cust.Zoom <= 1.0001 && Math.Abs(cust.OffsetX) < 0.0001 &&
                         Math.Abs(cust.OffsetY - _def.DefaultOffsetY) < 0.0001;
        if (isDefault) st.DashboardTileCustomizations.Remove(_def.FullKey);
        else st.DashboardTileCustomizations[_def.FullKey] = cust;
        Shell.Store.SaveSettings();
        Shell.RefreshTabContents();
        Shell.PlaySound("select");
        Shell.ShowToast("Tile saved", $"{(_def.Tab)} · {(_title.Trim().Length > 0 ? _title.Trim() : _def.Title)}", "check");
        Shell.CloseOverlay();
    }

    private void ResetTile()
    {
        Shell.Store.Settings.DashboardTileCustomizations.Remove(_def.FullKey);
        Shell.Store.SaveSettings();
        Shell.RefreshTabContents();
        Shell.PlaySound("select");
        Shell.ShowToast("Tile reset", $"{_def.Tab} · {_def.Title} restored to default.", "check");
        Shell.CloseOverlay();
    }
}
