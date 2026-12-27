using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public sealed class BladesView : Canvas
{
    private const string Artwork = "Assets/Blades";
    private static readonly string[] Keys = { "marketplace", "xbox live", "games", "media", "system" };
    private static readonly string[] Titles = { "Marketplace", "Xbox LIVE", "Games", "Media", "System" };
    private static readonly string[] Masks = { "Marketplace", "XboxLive", "Games", "Media", "System" };
    // Left pixel of each separated rail in the five 1920×1080 source states.
    private static readonly int[,] RailLeft = {
        { 38, 1450, 1535, 1607, 1679 }, { 47, 116, 1519, 1589, 1660 },
        { 48, 114, 183, 1585, 1652 }, { 47, 116, 184, 257, 1657 },
        { 45, 119, 192, 257, 324 }
    };
    private static readonly Color[] Accents = { Color.Parse("#E75E0C"), Color.Parse("#F9B71B"),
        Color.Parse("#2CB52A"), Color.Parse("#2294DE"), Color.Parse("#8F58D6") };
    private static readonly double[] ContentLeft = { 158, 196, 253, 305, 357 };
    private static readonly double[] ContentRight = { 951, 1000, 1058, 1106, 1131 };
    private readonly MainWindow _shell;
    private readonly FocusGroup _focus = new();
    private readonly Canvas _content = new() { Width = Ui.W, Height = Ui.H };
    private readonly List<(Image Image, int Index)> _rails = new();
    private readonly (string Title, string Icon, Action Open)[][] _menus;
    private int _index = 2;
    private TextBlock? _gamertag;
    private TextBlock? _gamerscore;
    private Border? _avatar;

    public BladesView(MainWindow shell)
    {
        _shell = shell;
        Width = Ui.W;
        Height = Ui.H;
        ClipToBounds = true;
        _focus.PlaySound = shell.PlaySound;
        _menus = new[]
        {
            new (string, string, Action)[] {
                ("Spotlight", "star", () => Marketplace("Spotlight")),
                ("New Arrivals", "download", () => Marketplace("New Arrivals")),
                ("Game Store", "market", () => shell.OpenExternalUrl("https://store.steampowered.com/")),
                ("Video Store", "video", shell.OpenMyApps),
                ("Redeem Code", "market", () => Marketplace("Redeem Code")),
                ("Active Downloads", "download", () => Marketplace("Active Downloads")),
                ("Account Management", "person", shell.OpenProfileEditor) },
            new (string, string, Action)[] {
                ("Inside Xbox", "xbox", () => shell.OpenExternalUrl("https://news.xbox.com/")),
                ("Friends", "person", () => shell.OpenGuide("friends")),
                ("Chat and IM", "chat", () => shell.OpenGuide("party")) },
            new (string, string, Action)[] {
                ("Games Library", "gamepad", () => shell.OpenBladeTarget("My Games")),
                ("Achievements", "trophy", () => shell.OpenBladeTarget("Achievements")),
                ("Played Games", "clock", () => shell.OpenBladeTarget("Played Games")) },
            new (string, string, Action)[] {
                ("Music", "music", shell.OpenMusicPlayer),
                ("Pictures", "photo", () => OpenFolder(Environment.SpecialFolder.MyPictures)),
                ("Videos", "video", () => OpenFolder(Environment.SpecialFolder.MyVideos)),
                ("Video Store", "market", shell.OpenMyApps),
                ("Media Center", "apps", shell.OpenMyApps) },
            new (string, string, Action)[] {
                ("Console Settings", "gear", () => shell.OpenSettingsSection("console")),
                ("Family Settings", "person", () => Unavailable("Family Settings")),
                ("Memory", "save", () => shell.OpenSettingsSection("data")),
                ("Network Settings", "gear", () => StartSystemSettings("kcm_networkmanagement")),
                ("Computers", "folder", () => OpenFolder(Environment.SpecialFolder.UserProfile)),
                ("Xbox LIVE Vision", "photo", () => Unavailable("Xbox LIVE Vision")),
                ("Initial Setup", "gear", () => shell.OpenSettingsSection("console")) }
        };
        PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
            double x = e.GetPosition(this).X;
            if (x < ContentLeft[_index] - 15) shell.SetBlade(_index - 1, playSound: true);
            else if (x > ContentRight[_index] + 15) shell.SetBlade(_index + 1, playSound: true);
        };
        Build();
    }

    public void SetBlade(int index, bool animate)
    {
        if (_index == index) return;
        int previous = _index;
        int direction = Math.Sign(index - previous);
        _index = index;
        Build();
        if (!animate) return;
        AnimateContent(38 * direction);
        foreach (var (rail, railIndex) in _rails)
        {
            double offset = (RailLeft[previous, railIndex] - RailLeft[index, railIndex]) * (Ui.W / 1920);
            if (offset == 0) continue;
            var transform = new TranslateTransform(offset, 0);
            rail.RenderTransform = transform;
            Anim.Run(220, progress => transform.X = offset * (1 - progress));
        }
    }

    public void HandleAction(DashboardAction action)
    {
        switch (action)
        {
            case DashboardAction.Left: _shell.SetBlade(_index - 1, playSound: true); break;
            case DashboardAction.Right: _shell.SetBlade(_index + 1, playSound: true); break;
            case DashboardAction.Details:
                var profile = _shell.Store.Profile;
                profile.OnlineStatus = profile.OnlineStatus == "Offline" ? "Online" : "Offline";
                _shell.Store.SaveProfile();
                Build();
                break;
            case DashboardAction.Back: _shell.PlaySound("back"); break;
            default: _focus.MoveOrActivate(action); break;
        }
    }

    public void RefreshProfile()
    {
        var profile = _shell.Store.Profile;
        if (_gamertag != null) _gamertag.Text = profile.Gamertag;
        if (_gamerscore != null) _gamerscore.Text = $"{profile.Gamerscore:N0} G";
        if (_avatar != null) Ui.SetAvatar(_avatar, _shell.ResolveProfilePicturePath(), 76);
    }

    public void PlayStartupReveal()
    {
        AnimateContent(24);
        var left = AddArtwork(this, "Startup/anim-left-runner.png");
        var right = AddArtwork(this, "Startup/anim-right-runner.png");
        if (left == null || right == null)
        {
            if (left != null) Children.Remove(left);
            if (right != null) Children.Remove(right);
            return;
        }
        Anim.Run(570, progress =>
        {
            left.RenderTransform = new TranslateTransform(270 - progress * 540, 0);
            right.RenderTransform = new TranslateTransform(-270 + progress * 540, 0);
            left.Opacity = right.Opacity = 1 - progress;
        }, () => { Children.Remove(left); Children.Remove(right); });
    }

    private void AnimateContent(double offset)
    {
        var transform = new TranslateTransform(offset, 0);
        _content.RenderTransform = transform;
        _content.Opacity = 0;
        Anim.Run(235, progress =>
        {
            if (!ReferenceEquals(_content.RenderTransform, transform)) return;
            transform.X = offset * (1 - progress);
            _content.Opacity = progress;
        });
    }

    private void Build()
    {
        Children.Clear();
        _content.Children.Clear();
        _content.RenderTransform = null;
        _content.Opacity = 1;
        _focus.Clear();
        _rails.Clear();
        _gamertag = _gamerscore = null;
        _avatar = null;
        var accent = Accents[_index];
        var body = new RadialGradientBrush { Center = new RelativePoint(.52, .49, RelativeUnit.Relative) };
        body.GradientStops.Add(new GradientStop(Ui.Blend(accent, Colors.Black, .32), 0));
        body.GradientStops.Add(new GradientStop(accent, .45));
        body.GradientStops.Add(new GradientStop(Ui.Blend(accent, Colors.White, .19), .72));
        body.GradientStops.Add(new GradientStop(Ui.Blend(accent, Colors.Black, .23), 1));
        Background = body;
        foreach (var edge in new[] { "Top", "Bottom" })
        {
            var mask = BitmapCache.Get($"{Artwork}/FocusedOverlays/{Masks[_index]}Focused{edge}.png");
            if (mask == null) continue;
            var panel = Ui.Box(null, Ui.B("#30000000"), Ui.W, Ui.H);
            panel.OpacityMask = new ImageBrush(mask) { Stretch = Stretch.Fill };
            panel.IsHitTestVisible = false;
            Children.Add(panel);
        }
        string folder = $"Separated/{Keys[_index]} focused";
        if (AddArtwork(this, $"{folder}/{Keys[_index]} focused left runner.png") != null)
        {
            AddArtwork(this, $"{folder}/{Keys[_index]} focused right runner.png");
            foreach (int i in Enumerable.Range(0, Keys.Length).OrderByDescending(i => Math.Abs(i - _index)))
            {
                string name = _index == 3 && i == 0 ? "marketplace.png" : $"{Keys[i]} blade.png";
                var rail = AddArtwork(this, $"{folder}/{name}");
                if (rail != null) _rails.Add((rail, i));
            }
        }
        else BuildOriginalRails(x: ContentLeft[_index] - 20, right: ContentRight[_index] + 18, accent);

        Children.Add(_content);
        double x = ContentLeft[_index], right = ContentRight[_index];
        double menuWidth = Math.Min(408, (right - x) * .51);
        AddText(_content, Titles[_index], x + 6, 54, menuWidth, 31, Brushes.White);
        bool showProfile = _index is 1 or 2 or 3;
        if (showProfile) BuildProfile(x, menuWidth - 12);
        var menu = _menus[_index];
        for (int i = 0; i < menu.Length; i++)
        {
            var entry = menu[i];
            AddRow(entry.Title, entry.Icon, x, (showProfile ? 266 : 118) + i * 42,
                menuWidth, 42, entry.Open, entryIndex: i);
        }

        AddPromotion(x + menuWidth + 20, right - x - menuWidth - 20);
        if (showProfile)
        {
            var game = _shell.Store.Library.Games.FirstOrDefault(g => g.Id == _shell.Store.Settings.OpenTrayGameId);
            AddRow(game?.Title ?? "Open Tray", "tray", x + 10, 526, right - x - 10, 55, _shell.OpenTrayFromAnywhere, radius: 27.5);
        }

        bool signedIn = _shell.Store.Profile.OnlineStatus != "Offline";
        AddFooterButton("X", signedIn ? "Sign Out" : "Sign In", "Y", x + 25, rightAligned: false);
        AddFooterButton("A", "Select", "B", right - 91, rightAligned: true);
        _focus.Focus(0, silent: true);
        RefreshProfile();
    }

    private void BuildOriginalRails(double x, double right, Color accent)
    {
        Children.Add(new CustomControl
        {
            Width = Ui.W, Height = Ui.H, IsHitTestVisible = false,
            RenderAction = (ctx, w, h) =>
            {
                if (w <= 0 || h <= 0) return;
                var surround = Ui.VGradient(Color.Parse("#727C81"), Color.Parse("#273439"));
                ctx.FillRectangle(surround, new Rect(0, 0, x, h));
                ctx.FillRectangle(surround, new Rect(right, 0, w - right, h));
                for (int i = 0; i < Keys.Length; i++)
                {
                    bool left = i <= _index;
                    double edge = left ? x - (_index - i) * 39 : right + (i - _index) * 39;
                    double direction = left ? 1 : -1;
                    var rail = new StreamGeometry();
                    using (var path = rail.Open())
                    {
                        path.BeginFigure(new Point(edge - direction * 56, 0), true);
                        path.LineTo(new Point(edge - direction * 13, 0));
                        path.CubicBezierTo(new Point(edge + direction * 14, h * .30),
                            new Point(edge + direction * 14, h * .74), new Point(edge - direction * 13, h));
                        path.LineTo(new Point(edge - direction * 56, h));
                        path.CubicBezierTo(new Point(edge - direction * 31, h * .74),
                            new Point(edge - direction * 31, h * .30), new Point(edge - direction * 56, 0));
                        path.EndFigure(true);
                    }
                    var finish = i == _index
                        ? Ui.HGradient(Ui.Blend(accent, Colors.Black, .35), Ui.Blend(accent, Colors.White, .35))
                        : Ui.HGradient(Color.Parse("#AFBBBF"), Color.Parse("#E7EEED"));
                    ctx.DrawGeometry(finish, new Pen(Ui.B("#59646B"), 1.3), rail);
                    using (ctx.PushTransform(Matrix.CreateRotation(Math.PI / 2) *
                        Matrix.CreateTranslation(edge - direction * 19 + 10, 166)))
                        Draw.TextAt(ctx, Titles[i], 0, 0, 17, Ui.B("#10212A"), FontWeight.Medium);
                }
            }
        });
    }

    private void BuildProfile(double x, double width)
    {
        var panel = new Canvas { Width = width, Height = 140 };
        var card = Ui.Box(panel, Ui.VGradient(Color.Parse("#EAECE2A5"), Color.Parse("#DCE2EDCF")),
            width, 140, 8, Ui.B("#6042573F"), 1);
        Ui.Place(card, x, 98);
        _content.Children.Add(card);
        var band = Ui.Box(null, Ui.B("#68F5CC52"), width - 2, 36, 7);
        panel.Children.Add(band);
        _gamertag = AddText(panel, "", 13, 3, width - 26, 27, Ui.B("#171C16"));
        _avatar = Ui.Avatar(null, 76, 2, Ui.B("#60708070"), 2);
        Ui.Place(_avatar, 14, 48);
        panel.Children.Add(_avatar);
        AddText(panel, "Rep", 101, 42, 130, 20, Ui.B("#171C16"));
        AddText(panel, "★★★★★", 101, 41, width - 115, 22, Ui.B("#91721A"), TextAlignment.Right);
        AddText(panel, "Gamerscore", 101, 70, 160, 20, Ui.B("#171C16"));
        _gamerscore = AddText(panel, "", 101, 70, width - 115, 20, Ui.B("#171C16"), TextAlignment.Right);
        AddText(panel, "Zone", 101, 98, 120, 20, Ui.B("#171C16"));
        AddText(panel, "Recreation", 101, 98, width - 115, 20, Ui.B("#171C16"), TextAlignment.Right);
    }

    private void AddPromotion(double x, double width)
    {
        var logo = Ui.Img(_index is 2 or 3 ? "Assets/Misc/xbox-360-1.png" : $"{Artwork}/ProvidedIcons/livelogo.png");
        if (logo.Source != null)
        {
            Ui.Place(logo, x + 20, 103, width - 40, 133);
            _content.Children.Add(logo);
        }
        else
        {
            var mark = new IconTile { Icon = _menus[_index][0].Icon, Color = Accents[_index], Radius = 21 };
            Ui.Place(mark, x + (width - 102) / 2, 125, 102, 102);
            _content.Children.Add(mark);
        }
        string title = _index == 2 ? "Xbox LIVE" : Titles[_index];
        string detail = _index switch
        {
            0 => "Explore games, video and entertainment.",
            1 => "See what your friends are playing and get together.",
            2 => "Games. Tournaments.\nEntertainment. All the\nrewards. Endless possibilities.\nWhat are you waiting for?",
            3 => "Your music, pictures and videos.",
            _ => "Manage your dashboard, storage and preferences."
        };
        AddText(_content, title, x, 268, width, 26, Ui.B("#151D16"));
        var body = Ui.Tx(detail, 23, Ui.B("#151D16"), width: width - 14, wrap: true);
        body.LineHeight = 31;
        Ui.Place(body, x + 14, 308);
        _content.Children.Add(body);
        if (_index != 2) return;
        var liveLogo = Ui.Img($"{Artwork}/ProvidedIcons/livelogo.png");
        liveLogo.Margin = new Thickness(90, 11);
        Control bannerContent = liveLogo.Source != null ? liveLogo :
            Ui.Tx("DASHX360  /  GAMES", 22, Brushes.White, FontWeight.Medium, align: TextAlignment.Center);
        var bannerLayer = new Grid { ClipToBounds = true };
        bannerLayer.Children.Add(new CustomControl
        {
            RenderAction = (ctx, w, h) =>
            {
                for (int i = 0; i < 4; i++)
                    ctx.DrawEllipse(null, new Pen(Ui.B("#68B4CB28"), 1.4), new Point(-9, h / 2), 24 + i * 16, 24 + i * 16);
            }
        });
        bannerLayer.Children.Add(bannerContent);
        var banner = Ui.Box(bannerLayer, Ui.VGradient(Color.Parse("#AC5F6D61"), Color.Parse("#CC414D43")),
            391, 92, 8, Ui.B("#67505C52"), 1);
        Ui.Place(banner, ContentLeft[_index], 410);
        _content.Children.Add(banner);
    }

    private void AddRow(string title, string icon, double x, double y, double width, double height, Action open,
        int entryIndex = -1, double radius = 3)
    {
        bool tray = entryIndex < 0;
        string file = (_index, entryIndex) switch
        {
            (1, 0) => "dashcomm__ico_64x_InsideXbox.png",
            (1, 1) or (2, _) => title + ".png",
            (4, 5) => "XBOX LIVE Vision.png",
            _ => title.ToLowerInvariant() + ".png"
        };
        var artwork = tray ? null : BitmapCache.Get($"{Artwork}/ProvidedIconsFit/{Keys[_index]}/{file}");
        var label = new CustomControl
        {
            Width = width, Height = height, IsHitTestVisible = false,
            RenderAction = (ctx, w, h) =>
            {
                if (w <= 76 || h <= 0) return;
                if (tray)
                {
                    var glass = new RadialGradientBrush { GradientStops = new GradientStops
                        { new(Color.Parse("#8DFFFFFF"), 0), new(Color.Parse("#143B5B2B"), 1) } };
                    ctx.DrawEllipse(glass, new Pen(Ui.B("#70405228"), 1.5), new Point(28, h / 2), 27, 27);
                    var eject = new StreamGeometry();
                    using (var path = eject.Open())
                    {
                        path.BeginFigure(new Point(20, h / 2), true);
                        path.LineTo(new Point(31, h / 2 - 10));
                        path.LineTo(new Point(31, h / 2 + 10));
                        path.EndFigure(true);
                    }
                    ctx.DrawGeometry(Ui.B("#88516E38"), null, eject);
                    ctx.FillRectangle(Ui.B("#88516E38"), new Rect(34, h / 2 - 10, 3, 20));
                }
                else if (artwork != null)
                    Draw.DrawImageContain(ctx, artwork, new Rect(22, (h - 28) / 2, 28, 28));
                else
                    IconRenderer.Draw(ctx, icon, 36, h / 2, 25, Ui.B("#EAF3E8"));
                if (!tray)
                    ctx.DrawLine(new Pen(Ui.B("#50315C2E"), 1), new Point(0, h - .5), new Point(w, h - .5));
                Draw.TextAt(ctx, title, tray ? 80 : 67, (h - 25) / 2, 21, Ui.B("#111B12"), maxWidth: w - 94);
            }
        };
        var normal = tray ? Ui.VGradient(Color.Parse("#65FFFFFF"), Color.Parse("#1E3B5B2B")) : Brushes.Transparent;
        var row = new TileButton(label, normal, radius) { SoftFocus = true, DesignBounds = new Rect(x, y, width, height) };
        row.OnFocus = () => _focus.FocusItem(row);
        row.FocusVisualChanged = selected => row.Background = selected
            ? Ui.HGradient(Color.Parse("#FAFFFFFF"), Color.Parse("#D6E7E0D9")) : normal;
        row.Activated = () => { _shell.PlaySound("select"); open(); };
        Ui.Place(row, x, y, width, height);
        _focus.Add(row);
        _content.Children.Add(row);
    }

    private void AddFooterButton(string letter, string label, string inactive, double x, bool rightAligned)
    {
        var art = Ui.Img($"{Artwork}/ProvidedIcons/{letter}-Button.png");
        Control face = art.Source != null ? art : Ui.Box(null,
            Ui.VGradient(Color.Parse(letter == "A" ? "#6CB344" : "#4F8BE0"), Color.Parse("#344544")), 24, 24, 12);
        Ui.Place(face, x, 659, 24, 24);
        _content.Children.Add(face);
        AddText(_content, letter, x, 662, 24, 14, Brushes.White, TextAlignment.Center);
        AddText(_content, label, rightAligned ? x - 123 : x + 38, 657, 111, 20, Brushes.White,
            rightAligned ? TextAlignment.Right : TextAlignment.Left);
        double ghostX = x + (rightAligned ? -17 : 17);
        var ghost = Ui.Box(null, Ui.B("#67F4F4F4"), 23, 23, 11.5);
        Ui.Place(ghost, ghostX, 632);
        _content.Children.Add(ghost);
        AddText(_content, inactive, ghostX, 635, 23, 13, Ui.B("#779876"), TextAlignment.Center);
    }

    private static TextBlock AddText(Canvas canvas, string text, double x, double y, double width,
        double size, IBrush color, TextAlignment alignment = TextAlignment.Left)
    {
        var label = Ui.Tx(text, size, color, width: width, align: alignment);
        Ui.Place(label, x, y);
        canvas.Children.Add(label);
        return label;
    }

    private static Image? AddArtwork(Canvas canvas, string path)
    {
        var image = Ui.Img($"{Artwork}/{path}", Stretch.Fill);
        if (image.Source == null) return null;
        image.IsHitTestVisible = false;
        Ui.Place(image, 0, 0, Ui.W, Ui.H);
        canvas.Children.Add(image);
        return image;
    }

    private void Marketplace(string title) => _shell.ShowToast(title, "The classic Xbox LIVE Marketplace is offline.", "market");
    private void Unavailable(string title) => _shell.ShowToast(title, "This Xbox 360 feature is unavailable on Linux.", "info");

    private void StartSystemSettings(string module)
    {
        var settings = LinuxShell.FindExecutable("systemsettings");
        if (settings == null || !LinuxShell.StartDetached(settings, new[] { module })) Unavailable("Network Settings");
    }

    private void OpenFolder(Environment.SpecialFolder folder)
    {
        string path = Environment.GetFolderPath(folder);
        if (!LinuxShell.OpenFolder(path)) _shell.ShowToast("Folder unavailable", "Configure this folder in your desktop settings.", "folder");
    }
}
