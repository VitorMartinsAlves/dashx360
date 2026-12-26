using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

/// <summary>Preview swatch for a dashboard theme section.</summary>
public sealed class ThemeSwatch : Control
{
    public string? ImagePath { get; set; }
    public string Label { get; set; } = string.Empty;
    public string SubLabel { get; set; } = string.Empty;
    public bool BuiltIn { get; set; }
    public bool Selected { get; set; }
    public Color Accent { get; set; } = Color.FromRgb(4, 150, 34);

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 2 || h <= 2) return;
        var area = new Rect(0, 0, w, h);
        ctx.FillRectangle(Ui.VGradient(Color.Parse("#FF1A2024"), Color.Parse("#FF2E383D")), area, 6, 6);
        var bmp = BitmapCache.Get(ImagePath);
        if (bmp != null)
        {
            Draw.DrawImageCover(ctx, bmp, area, 1.0);
        }
        else
        {
            // Built-in classic Xbox 360 gradient look.
            ctx.FillRectangle(Ui.VGradient(Color.Parse("#FF3C4143"), Color.Parse("#FF666B6D")), area, 6, 6);
            var glow = new SolidColorBrush(Color.FromArgb(26, 255, 255, 255));
            ctx.DrawEllipse(glow, null, new Point(w * 0.5, h * 0.48), w * 0.36, h * 0.44);
            IconRenderer.Draw(ctx, "xbox", w * 0.5, h * 0.36, Math.Min(w, h) * 0.20, Ui.B("#50FFFFFF"));
            Draw.TextAt(ctx, "Xbox 360", w * 0.5, h * 0.56, 16, Ui.B("#80FFFFFF"), FontWeight.Light, w, TextAlignment.Center);
        }
        var shade = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0.45, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
        };
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0));
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(190, 0, 0, 0), 1));
        using (ctx.PushClip(new RoundedRect(area, 6)))
        {
            ctx.FillRectangle(shade, area);
            if (Selected)
            {
                ctx.DrawRectangle(null, new Pen(Brushes.White, 2.4), new Rect(1.2, 1.2, w - 2.4, h - 2.4), 6, 6);
            }
            else
            {
                ctx.DrawRectangle(null, new Pen(Ui.B("#26FFFFFF"), 1), new Rect(0.5, 0.5, w - 1, h - 1), 6, 6);
            }
        }
        Draw.TextAt(ctx, Label, 14, h - 36, 15, Brushes.White, FontWeight.SemiBold, w - 28, shadow: true);
        if (!string.IsNullOrWhiteSpace(SubLabel))
            Draw.TextAt(ctx, SubLabel, 14, h - 20, 11.5, Ui.B("#C8FFFFFF"), FontWeight.Normal, w - 28, shadow: true);
    }
}

public sealed class ThemePickerOverlay : OverlayBase
{
    private readonly ListColumn _list = null!;
    private readonly Dictionary<TileButton, DashboardTheme> _rowThemes = new();
    private readonly List<(DashboardTheme theme, StyleKind kind, ThemeSwatch swatch)> _swatches = new();
    private TextBlock _previewTitle = null!;
    private TextBlock _previewSub = null!;
    private readonly Canvas _listHost = new();

    private enum StyleKind { Home, Games, Settings, Apps }

    public ThemePickerOverlay(MainWindow shell) : base(shell)
    {
        Focus.SelectionChanged += OnSelectionChanged;
        Build();
    }

    public override void RefreshData()
    {
        Shell.Store.LoadThemes();
        Build();
    }

    public override void OnOpened()
    {
        int idx = 0;
        var selected = Shell.Store.SelectedTheme;
        int i = 0;
        foreach (var btn in Focus.Items)
        {
            if (_rowThemes.TryGetValue(btn, out var t) && string.Equals(t.Name, selected.Name, StringComparison.OrdinalIgnoreCase))
            {
                idx = i;
                break;
            }
            i++;
        }
        Focus.Focus(Math.Min(idx, Focus.Items.Count - 1), silent: true);
        UpdatePreview(selected);
    }

    private void Build()
    {
        Children.Clear();
        Focus.Clear();
        _rowThemes.Clear();
        _swatches.Clear();
        _listHost.Children.Clear();

        OverlayKit.AddBackdrop(this, 0.84, "#0B7A1E");
        OverlayKit.AddTopBar(this, "Themes", "Pick a classic dashboard look or build your own with custom section backgrounds.", kicker: "Dashboard", rightText: $"Theme · {Shell.Store.SelectedTheme.Name}");

        var list = new ListColumn(Focus, 330, Shell.PlaySound) { Spacing = 6, DesignX = 66 };
        var selectedTheme = Shell.Store.SelectedTheme;
        foreach (var theme in Shell.Store.Themes)
        {
            var t = theme;
            bool active = string.Equals(t.Name, selectedTheme.Name, StringComparison.OrdinalIgnoreCase);
            string count = "";
            if (!t.IsBuiltIn)
            {
                int parts = new[] { t.HomeBackgroundPath, t.GamesBackgroundPath, t.SettingsBackgroundPath, t.AppsBackgroundPath }.Count(p => !string.IsNullOrWhiteSpace(p));
                count = $" · {parts} background{(parts == 1 ? "" : "s")}";
            }
            var btn = list.AddRow(t.Name, t.IsBuiltIn ? "Built-in Xbox 360 dashboard" : "Custom theme" + count, active ? "check" : "photo", () =>
            {
                ApplyTheme(t);
            }, value: active ? "Active" : "", configure: v => v.TitleSize = 19);
            _rowThemes[btn] = t;
            btn.OnSelected = () => { };
        }
        _listHost.Width = 330;
        _listHost.Height = 498;
        Ui.Place(_listHost, 0, 0);
        var sv = new ScrollViewer
        {
            Width = 338,
            Height = 506,
            Content = list.Canvas,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            Background = Brushes.Transparent
        };
        Ui.Place(sv, 66, 132);
        Children.Add(sv);

        list.AddRow("Create New Theme", "Combine your own Home, Games, Settings, and Apps images into a theme.", "plus", () =>
        {
            int idx = Focus.Index;
            Shell.OpenThemeCreator();
        }, value: "Create", chevron: true);
        list.AddRow("Open Themes Folder", AppPaths.ThemesFolder, "folder", () =>
        {
            if (!LinuxShell.OpenFolder(AppPaths.ThemesFolder)) Shell.ShowToast("Themes folder", AppPaths.ThemesFolder, "folder");
        }, value: "Open", chevron: true);
        list.AddRow("Refresh Themes", "Rescan bundled and user theme folders.", "repeat", () =>
        {
            RefreshData();
            OnOpened();
            Shell.ShowToast("Themes refreshed", $"{Shell.Store.Themes.Count} themes available.", "photo");
        }, chevron: true);

        // Preview panel
        var card = OverlayKit.Card(null, 10, 0.72);
        Ui.Place(card, 430, 130, 784, 524);
        var c = new Canvas { Width = 784, Height = 524 };
        card.Child = c;
        Children.Add(card);

        _previewTitle = Ui.ShadowTx(selectedTheme.Name, 25, Brushes.White, FontWeight.Light);
        Ui.Place(_previewTitle, 22, 14, 520, 32);
        c.Children.Add(_previewTitle);
        _previewSub = Ui.Tx(selectedTheme.IsBuiltIn ? "Built-in theme · classic Xbox 360 backgrounds" : "Custom theme", 13.5, Ui.B("#B8FFFFFF"));
        Ui.Place(_previewSub, 23, 46, 700, 20);
        c.Children.Add(_previewSub);

        var home = new ThemeSwatch { Label = "HOME", SubLabel = "Dashboard home background", Accent = OverlayKit.Green };
        var games = new ThemeSwatch { Label = "GAMES", SubLabel = "Games & library sections" };
        var settings = new ThemeSwatch { Label = "SETTINGS", SubLabel = "Settings section" };
        var apps = new ThemeSwatch { Label = "APPS", SubLabel = "Apps section" };
        double sw = 364, sh = 205;
        Ui.Place(home, 20, 72, sw, sh);
        Ui.Place(games, 400, 72, sw, sh);
        Ui.Place(settings, 20, 289, sw, sh);
        Ui.Place(apps, 400, 289, sw, sh);
        c.Children.Add(home);
        c.Children.Add(games);
        c.Children.Add(settings);
        c.Children.Add(apps);
        _swatches.Add((selectedTheme, StyleKind.Home, home));
        _swatches.Add((selectedTheme, StyleKind.Games, games));
        _swatches.Add((selectedTheme, StyleKind.Settings, settings));
        _swatches.Add((selectedTheme, StyleKind.Apps, apps));

        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), "Apply Theme"), ("B", Color.FromRgb(214, 70, 60), "Back"));
    }

    private void OnSelectionChanged(TileButton item)
    {
        if (_rowThemes.TryGetValue(item, out var theme))
        {
            UpdatePreview(theme);
        }
    }

    private void UpdatePreview(DashboardTheme theme)
    {
        if (_previewTitle == null) return;
        _previewTitle.Text = theme.Name;
        _previewSub.Text = theme.IsBuiltIn ? "Built-in theme · classic Xbox 360 backgrounds" : "Custom theme · backgrounds for Home, Games, Settings, and Apps";
        foreach (var (_, kind, swatch) in _swatches)
        {
            string path = kind switch
            {
                StyleKind.Home => theme.HomeBackgroundPath,
                StyleKind.Games => theme.GamesBackgroundPath,
                StyleKind.Settings => theme.SettingsBackgroundPath,
                _ => theme.AppsBackgroundPath
            };
            swatch.ImagePath = path;
            swatch.BuiltIn = string.IsNullOrWhiteSpace(path);
            swatch.InvalidateVisual();
        }
    }

    private void ApplyTheme(DashboardTheme theme)
    {
        Shell.Store.Settings.ThemeName = theme.Name;
        Shell.Store.SaveSettings();
        Shell.UpdateBackground();
        foreach (var kv in _rowThemes)
        {
            bool active = string.Equals(kv.Value.Name, theme.Name, StringComparison.OrdinalIgnoreCase);
            if (kv.Key.ContentControl is RowVisual rv)
            {
                rv.Value = active ? "Active" : "";
                rv.Icon = active ? "check" : "photo";
                rv.InvalidateVisual();
            }
        }
        Shell.ShowToast("Theme applied", theme.IsBuiltIn ? "Classic Xbox 360 look restored." : $"{theme.Name} is now your dashboard theme.", "photo");
    }
}

public sealed class ThemeCreatorOverlay : FieldOverlayBase
{
    private readonly Dictionary<string, string> _images = new();
    private readonly Dictionary<string, RowVisual> _rows = new();
    private string _name = "";
    private ThemeSwatch _swatch = null!;
    private RowVisual? _previewHint;

    private static readonly (string key, string label, string section)[] Sections =
    {
        ("home", "Home Background", "home"),
        ("games", "Games Background", "games"),
        ("settings", "Settings Background", "settings"),
        ("apps", "Apps Background", "apps")
    };

    public ThemeCreatorOverlay(MainWindow shell) : base(shell)
    {
        OverlayKit.AddBackdrop(this, 0.84, "#0B7A1E");
        OverlayKit.AddTopBar(this, "Create Theme", "Choose at least one background image. Images are copied into your user Themes folder.", kicker: "Dashboard · Themes", rightText: "Saves to ~/.local/share/DashX360/Themes");
        BuildForm();
        BuildPreview();
        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), "Create Theme"), ("B", Color.FromRgb(214, 70, 60), "Cancel"));
    }

    private void BuildForm()
    {
        var form = new FormList(Focus, 440, Shell.PlaySound) { Spacing = 6, DesignX = 66 };
        var sv = form.InScroll(456, 512, hiddenBar: true);
        Ui.Place(sv, 66, 130);
        Children.Add(sv);

        form.AddField("Theme Name", _name, "My Custom Theme", v => _name = v, onSubmit: CreateTheme, hint: "Shown in the Themes list");
        foreach (var sec in Sections)
        {
            var key = sec.key;
            var label = sec.label;
            form.AddButton(label, "photo", () => _ = PickImageAsync(key), subtitle: "Uses the default Xbox 360 look", value: "Choose…", chevron: true,
                height: 58, configure: v => _rows[key] = v);
        }
        form.AddButton("Create Theme", "check", CreateTheme, subtitle: "Save images and apply the new theme", value: "Create", height: 60,
            configure: v => v.Accent = Color.FromRgb(4, 150, 34));
        form.AddButton("Cancel", "close", () => Shell.CloseOverlay(), subtitle: "Return without creating a theme", height: 56);
    }

    private void BuildPreview()
    {
        var card = OverlayKit.Card(null, 10, 0.72);
        Ui.Place(card, 548, 130, 666, 524);
        var c = new Canvas { Width = 666, Height = 524 };
        card.Child = c;
        Children.Add(card);

        var title = Ui.ShadowTx("Live Preview", 25, Brushes.White, FontWeight.Light);
        Ui.Place(title, 24, 16, 400, 32);
        c.Children.Add(title);
        var sub = Ui.Tx("The Home background is shown here. Each section can use its own image.", 13.5, Ui.B("#B8FFFFFF"));
        Ui.Place(sub, 25, 50, 600, 20);
        c.Children.Add(sub);

        _swatch = new ThemeSwatch { Label = "HOME", SubLabel = "Default Xbox 360 background" };
        Ui.Place(_swatch, 24, 84, 618, 344);
        c.Children.Add(_swatch);

        var tips = new Canvas { Width = 618, Height = 68 };
        Ui.Place(tips, 24, 442);
        c.Children.Add(tips);
        var tip1 = Ui.Tx("• Supported images: PNG, JPG, WebP, BMP", 14, Ui.B("#CCFFFFFF"));
        Ui.Place(tip1, 0, 0, 600, 22);
        tips.Children.Add(tip1);
        var tip2 = Ui.Tx("• Recommended size: 1920×1080 (16:9)", 14, Ui.B("#CCFFFFFF"));
        Ui.Place(tip2, 0, 24, 600, 22);
        tips.Children.Add(tip2);
        var tip3 = Ui.Tx("• Themes are included in DashX360 backups", 14, Ui.B("#CCFFFFFF"));
        Ui.Place(tip3, 0, 48, 600, 22);
        tips.Children.Add(tip3);
    }

    private async Task PickImageAsync(string key)
    {
        var file = await Shell.PickFileAsync("Choose a background image", "*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp");
        if (string.IsNullOrWhiteSpace(file)) return;
        _images[key] = file;
        if (_rows.TryGetValue(key, out var rv))
        {
            rv.Subtitle = Path.GetFileName(file);
            rv.Value = "Chosen";
            rv.InvalidateVisual();
        }
        string previewPath = _images.TryGetValue("home", out var hp) ? hp : _images.Values.FirstOrDefault() ?? "";
        if (_swatch != null)
        {
            _swatch.ImagePath = previewPath;
            _swatch.SubLabel = string.IsNullOrWhiteSpace(previewPath) ? "Default Xbox 360 background" : Path.GetFileName(previewPath);
            _swatch.Label = _images.ContainsKey("home") ? "HOME" : "PREVIEW";
            _swatch.InvalidateVisual();
        }
        Shell.ShowToast("Background selected", Path.GetFileName(file), "photo");
    }

    private static string SafeFolderName(string name)
    {
        var chars = name.Trim().Select(ch => char.IsLetterOrDigit(ch) || ch is ' ' or '-' or '_' ? ch : '_').ToArray();
        var result = new string(chars).Trim();
        if (string.IsNullOrWhiteSpace(result)) result = "Custom Theme";
        if (result.Length > 48) result = result[..48].Trim();
        return result;
    }

    private void CreateTheme()
    {
        if (_images.Count == 0)
        {
            Shell.ShowToast("Choose an image first", "Pick at least one background image for your theme.", "warning");
            Shell.PlaySound("back");
            return;
        }
        string name = string.IsNullOrWhiteSpace(_name) ? "My Custom Theme" : _name.Trim();
        try
        {
            string baseName = SafeFolderName(name);
            string folder = Path.Combine(AppPaths.ThemesFolder, baseName);
            int n = 2;
            while (Directory.Exists(folder))
            {
                folder = Path.Combine(AppPaths.ThemesFolder, $"{baseName} {n}");
                n++;
            }
            Directory.CreateDirectory(folder);
            var manifest = new DashboardThemeManifest { Name = name };
            foreach (var sec in Sections)
            {
                if (!_images.TryGetValue(sec.key, out var src) || !File.Exists(src)) continue;
                string ext = Path.GetExtension(src);
                if (string.IsNullOrWhiteSpace(ext)) ext = ".png";
                string fileName = sec.key + ext.ToLowerInvariant();
                File.Copy(src, Path.Combine(folder, fileName), overwrite: true);
                switch (sec.key)
                {
                    case "home": manifest.HomeImage = fileName; break;
                    case "games": manifest.GamesImage = fileName; break;
                    case "settings": manifest.SettingsImage = fileName; break;
                    case "apps": manifest.AppsImage = fileName; break;
                }
            }
            Jsons.WriteFile(Path.Combine(folder, "theme.json"), manifest);
            Shell.Store.LoadThemes();
            Shell.Store.Settings.ThemeName = name;
            Shell.Store.SaveSettings();
            Shell.UpdateBackground();
            Shell.PlaySound("select");
            Shell.ShowToast("Theme created", $"{name} is now applied to your dashboard.", "check");
            Shell.CloseOverlay();
        }
        catch (Exception ex)
        {
            Shell.ShowToast("Could not create theme", ex.Message, "warning");
            AppLog.Error("ThemeCreator", ex);
        }
    }
}
