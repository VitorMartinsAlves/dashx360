using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public sealed class GuideTabVisual : Control
{
    public string Title { get; set; } = string.Empty;
    public bool Selected { get; set; }
    public bool IsHighlighted { get; set; }
    public Color Accent { get; set; } = Color.FromRgb(4, 150, 34);
    public bool BladesStyle { get; set; }

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 2 || h <= 2) return;
        var area = new Rect(0, 0, w, h);
        if (BladesStyle)
        {
            var top = Selected ? Ui.Blend(Accent, Colors.White, 0.22) : Ui.Blend(Accent, Colors.Black, 0.52);
            var bottom = Selected ? Ui.Blend(Accent, Colors.Black, 0.22) : Ui.Blend(Accent, Colors.Black, 0.78);
            ctx.DrawRectangle(Ui.VGradient(top, bottom), new Pen(Selected ? new SolidColorBrush(Color.FromArgb(210, 255, 255, 255)) : new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)), Selected ? 1.5 : 1), area, 3, 3);
            var gloss = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
            };
            gloss.GradientStops.Add(new GradientStop(Color.FromArgb(Selected ? (byte)70 : (byte)30, 255, 255, 255), 0));
            gloss.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1));
            ctx.FillRectangle(gloss, new Rect(1, 1, w - 2, h * 0.5), 2, 2);
            Draw.TextAt(ctx, Title, 0, (h - 19) / 2 - 0.5, 15.5, Selected ? Brushes.White : Ui.B("#D0FFFFFF"), Selected ? FontWeight.SemiBold : FontWeight.Medium, w, TextAlignment.Center, shadow: Selected);
            if (IsHighlighted)
            {
                ctx.DrawRectangle(null, new Pen(Brushes.White, 2.4), new Rect(1.2, 1.2, w - 2.4, h - 2.4), 3, 3);
            }
        }
        else
        {
            if (IsHighlighted)
            {
                ctx.DrawRectangle(Ui.B("#30FFFFFF"), null, new Rect(0, 2, w, h - 4), 4, 4);
                ctx.DrawRectangle(null, new Pen(Ui.B("#E6FFFFFF"), 2), new Rect(1, 3, w - 2, h - 6), 3, 3);
            }
            Draw.TextAt(ctx, Title, 0, (h - 19) / 2 - 1, 15.5, Selected || IsHighlighted ? Brushes.White : Ui.B("#A8FFFFFF"), Selected ? FontWeight.SemiBold : FontWeight.Normal, w, TextAlignment.Center, shadow: true);
            if (Selected)
            {
                ctx.FillRectangle(new SolidColorBrush(Accent), new Rect(w * 0.16, h - 3.5, w * 0.68, 3), 1.5, 1.5);
            }
        }
    }
}

public sealed class GuideChromeVisual : Control
{
    public bool BladesStyle { get; set; }
    public Color Accent { get; set; } = Color.FromRgb(4, 150, 34);

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 2 || h <= 2) return;
        var area = new Rect(0, 0, w, h);
        if (BladesStyle)
        {
            // Full-screen Blades-style guide backdrop tinted by tab accent.
            var top = Ui.Blend(Accent, Colors.Black, 0.42);
            var bottom = Ui.Blend(Accent, Colors.Black, 0.86);
            ctx.FillRectangle(Ui.VGradient(top, bottom), area);
            // Silver rails on both sides
            var railL = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative)
            };
            railL.GradientStops.Add(new GradientStop(Color.Parse("#FFE8EBEC"), 0));
            railL.GradientStops.Add(new GradientStop(Color.Parse("#FFB4B9BB"), 0.45));
            railL.GradientStops.Add(new GradientStop(Color.Parse("#FF8E9497"), 0.82));
            railL.GradientStops.Add(new GradientStop(Color.Parse("#FF6E7477"), 1));
            ctx.FillRectangle(railL, new Rect(0, 0, 54, h));
            var railR = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative)
            };
            railR.GradientStops.Add(new GradientStop(Color.Parse("#FF6E7477"), 0));
            railR.GradientStops.Add(new GradientStop(Color.Parse("#FF8E9497"), 0.18));
            railR.GradientStops.Add(new GradientStop(Color.Parse("#FFB4B9BB"), 0.55));
            railR.GradientStops.Add(new GradientStop(Color.Parse("#FFE8EBEC"), 1));
            ctx.FillRectangle(railR, new Rect(w - 54, 0, 54, h));
            ctx.FillRectangle(new SolidColorBrush(Color.FromArgb(130, 0, 0, 0)), new Rect(54, 0, 4, h));
            ctx.FillRectangle(new SolidColorBrush(Color.FromArgb(130, 0, 0, 0)), new Rect(w - 58, 0, 4, h));
            // Diagonal haze streaks
            for (int i = 0; i < 5; i++)
            {
                double x = 120 + i * 260;
                var haze = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative)
                };
                haze.GradientStops.Add(new GradientStop(Color.FromArgb(24, 255, 255, 255), 0));
                haze.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1));
                ctx.FillRectangle(haze, new Rect(x, 0, 130, h));
            }
            var bottomShade = Ui.VGradient(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(110, 0, 0, 0));
            ctx.FillRectangle(bottomShade, new Rect(0, h * 0.72, w, h * 0.28));
        }
        else
        {
            // Left translucent guide panel with green ambience.
            var panel = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative)
            };
            panel.GradientStops.Add(new GradientStop(Color.FromArgb(244, 10, 13, 15), 0));
            panel.GradientStops.Add(new GradientStop(Color.FromArgb(236, 12, 16, 18), 0.82));
            panel.GradientStops.Add(new GradientStop(Color.FromArgb(214, 12, 16, 18), 1));
            ctx.FillRectangle(panel, new Rect(0, 0, 852, h));
            ctx.FillRectangle(Ui.HGradient(Color.FromArgb(90, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)), new Rect(0, 0, 852, 1.5));
            ctx.FillRectangle(Ui.HGradient(Color.FromArgb(70, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)), new Rect(852, 0, 2, h));
            var glow = new SolidColorBrush(Color.FromArgb(28, 34, 190, 74));
            ctx.DrawEllipse(glow, null, new Point(80, 40), 420, 260);
            var bottomShade = Ui.VGradient(Color.FromArgb(0, 0, 0, 0), Color.FromArgb(120, 0, 0, 0));
            ctx.FillRectangle(bottomShade, new Rect(0, h * 0.7, w, h * 0.3));
        }
    }
}

public sealed class GuideProfileCardVisual : Control
{
    public string AvatarPath { get; set; } = string.Empty;
    public string Gamertag { get; set; } = string.Empty;
    public string RealName { get; set; } = string.Empty;
    public string Status { get; set; } = "Online";
    public int Gamerscore { get; set; }
    public string Reputation { get; set; } = "★★★★★";
    public string Zone { get; set; } = "Recreation";
    public string Location { get; set; } = string.Empty;
    public string Activity { get; set; } = string.Empty;
    public string Motto { get; set; } = string.Empty;
    public bool ClassicCard { get; set; }

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 2 || h <= 2) return;
        var area = new Rect(0, 0, w, h);
        if (ClassicCard)
        {
            ctx.FillRectangle(Ui.VGradient(Color.Parse("#FFE9F5C9"), Color.Parse("#FFB7E2A0")), area, 6, 6);
            ctx.FillRectangle(Ui.VGradient(Color.Parse("#FFFFF4C4"), Color.Parse("#FFF3DE9A")), area, 6, 6);
            var header = new Rect(1, 1, w - 2, 40);
            ctx.FillRectangle(Ui.VGradient(Color.Parse("#FFFBF3C9"), Color.Parse("#FFE9DC9C")), header, 5, 5);
            Draw.TextAt(ctx, Gamertag, 16, 8, 21, Color.Parse("#FF1A1C14") is var c1 ? new SolidColorBrush(c1) : Brushes.Black, FontWeight.Medium, w - 32);
        }
        else
        {
            ctx.DrawRectangle(Ui.VGradient(Color.Parse("#E61B2226"), Color.Parse("#E60D1113")), new Pen(Ui.B("#30FFFFFF"), 1), area, 8, 8);
            Draw.TextAt(ctx, Gamertag, 20, 16, 22, Brushes.White, FontWeight.SemiBold, w - 40);
        }
        double baseY = ClassicCard ? 48 : 0;
        var fg = ClassicCard ? Ui.B("#FF1A1C14") : Brushes.White;
        var dimFg = ClassicCard ? new SolidColorBrush(Color.Parse("#FF3A4430")) : Ui.B("#B8FFFFFF");

        // Avatar
        double ax = 20, ay = baseY + 16, asz = 96;
        ctx.DrawRectangle(ClassicCard ? Ui.VGradient(Color.Parse("#FFEFE8B4"), Color.Parse("#FFCFD99D")) : Ui.B("#FF20282B"), new Pen(ClassicCard ? Ui.B("#FF7A8A58") : Ui.B("#66FFFFFF"), ClassicCard ? 1.5 : 1.5), new Rect(ax, ay, asz, asz), 4, 4);
        var bmp = BitmapCache.Get(AvatarPath);
        if (bmp != null)
        {
            using (ctx.PushClip(new RoundedRect(new Rect(ax + 4, ay + 4, asz - 8, asz - 8), 3)))
                Draw.DrawImageCover(ctx, bmp, new Rect(ax + 4, ay + 4, asz - 8, asz - 8));
        }
        else
        {
            IconRenderer.Draw(ctx, "person", ax + asz / 2, ay + asz / 2, 48, ClassicCard ? Ui.B("#FF3D4A34") : Ui.B("#CCFFFFFF"));
        }

        double tx = ax + asz + 22;
        double ty = ay - 2;
        if (ClassicCard)
        {
            Draw.TextAt(ctx, "Rep", tx, ty, 15, fg, FontWeight.Medium);
            for (int i = 0; i < 5; i++)
                IconRenderer.Draw(ctx, "star", tx + 42 + i * 19, ty + 10, 17, Ui.B("#FFFFCC2E"), Ui.B("#FF7A5A00"));
            Draw.TextAt(ctx, "Gamerscore", tx, ty + 26, 15, fg, FontWeight.Medium);
            Draw.TextAt(ctx, Gamerscore.ToString("N0"), w - 20, ty + 22, 22, fg, FontWeight.SemiBold, 160, TextAlignment.Right);
            Draw.TextAt(ctx, "Zone", tx, ty + 56, 15, fg, FontWeight.Medium);
            Draw.TextAt(ctx, Zone, w - 20, ty + 54, 17, fg, FontWeight.Medium, 180, TextAlignment.Right);
        }
        else
        {
            Draw.TextAt(ctx, $"{RealName}", tx, ty + 2, 14, dimFg);
            Draw.TextAt(ctx, "● " + Status, tx, ty + 24, 15, Ui.B("#FF86E06C"), FontWeight.SemiBold);
            Draw.TextAt(ctx, "Gamerscore", tx, ty + 52, 12.5, dimFg);
            Draw.TextAt(ctx, Gamerscore.ToString("N0") + " G", tx, ty + 68, 22, fg, FontWeight.Light);
            Draw.TextAt(ctx, Reputation, tx + 150, ty + 60, 16, Ui.B("#FFFFD24A"));
            Draw.TextAt(ctx, "Zone", tx, ty + 100, 12.5, dimFg);
            Draw.TextAt(ctx, Zone, tx + 46, ty + 100, 14, fg, FontWeight.Medium);
        }

        double infoY = baseY + 132;
        double lineX = 20, lineW = w - 40;
        if (!ClassicCard)
        {
            ctx.FillRectangle(Ui.B("#22FFFFFF"), new Rect(lineX, infoY, lineW, 1));
            infoY += 14;
            Draw.TextAt(ctx, string.IsNullOrWhiteSpace(Activity) ? "No recent activity" : Activity, lineX, infoY, 15, fg, FontWeight.Medium, lineW);
            infoY += 26;
            if (!string.IsNullOrWhiteSpace(Motto))
                Draw.TextAt(ctx, "“" + Motto + "”", lineX, infoY, 14, dimFg, maxWidth: lineW, style: FontStyle.Italic);
            infoY += 26;
            Draw.TextAt(ctx, (string.IsNullOrWhiteSpace(Location) ? "Unknown location" : Location) + " · " + (string.IsNullOrWhiteSpace(RealName) ? "Xbox LIVE member" : RealName), lineX, infoY, 13.5, dimFg, FontWeight.Normal, lineW);
        }
    }
}

public sealed class GuideOverlay : OverlayBase
{
    private static readonly string[] TabNames = { "Games & Apps", "Profile", "Xbox Home", "Media", "Settings" };
    private static readonly Color[] TabAccents =
    {
        Color.FromRgb(44, 181, 42),
        Color.FromRgb(249, 183, 27),
        Color.FromRgb(231, 94, 12),
        Color.FromRgb(34, 148, 222),
        Color.FromRgb(143, 88, 214)
    };
    private static readonly string[] SortNames = { "Online first", "Name (A-Z)", "Gamerscore" };
    private static readonly string[] SampleMessages =
    {
        "Want to play Halo Reach tonight?",
        "GGs last night — that was a great match!",
        "Did you see the new dashboard theme?",
        "Party up for some Forza?",
        "Sent you a game invite.",
        "Checking in — haven't seen you online lately."
    };

    private readonly string _initialSection;
    private string _section;
    private int _tab;
    private bool _bladesStyle;
    private int _itemStart;
    private bool _focusTabRequested;
    private string _friendTag = string.Empty;
    private int _friendSort;
    private readonly HashSet<string> _party = new();
    private TextBlock? _musicTitle;
    private TextBlock? _musicSub;
    private TextBlock? _clockText;

    public override bool CloseOnBack => true;

    public GuideOverlay(MainWindow shell, string section, string? friend = null) : base(shell)
    {
        _initialSection = NormalizeSection(section);
        _section = _initialSection;
        if (!string.IsNullOrEmpty(friend))
        {
            _friendTag = friend;
            _section = "friend";
        }
        _bladesStyle = string.Equals(shell.Store.Settings.XboxGuide, "Blades", StringComparison.OrdinalIgnoreCase);
        if (_section == "friend")
        {
            if (string.IsNullOrEmpty(_friendTag)) { _section = "friends"; }
        }
        Build();
    }

    private static string NormalizeSection(string s) => (s ?? "main").Trim().ToLowerInvariant() switch
    {
        "friends" or "friendlist" => "friends",
        "party" or "chat" or "im" => "party",
        "achievements" => "achievements",
        "messages" or "message" => "messages",
        "friend" or "profile" => "friend",
        _ => "main"
    };

    public override void OnOpened()
    {
        if (Focus.Items.Count == 0) return;
        if (_section == "main") Focus.Focus(_focusTabRequested ? Math.Clamp(_tab, 0, 4) : Math.Min(_itemStart, Focus.Items.Count - 1), silent: true);
        else Focus.Focus(0, silent: true);
    }

    public override bool HandleBack()
    {
        if (_section == "main") return false;
        _section = _section == "friend" ? "friends" : "main";
        _focusTabRequested = false;
        Shell.PlaySound("guide-back");
        Build();
        return true;
    }

    public override void Handle(DashboardAction action)
    {
        if (action is DashboardAction.PreviousTab or DashboardAction.NextTab && _section == "main")
        {
            int d = action == DashboardAction.NextTab ? 1 : -1;
            ChangeTab((_tab + d + TabNames.Length) % TabNames.Length, focusTab: false);
            return;
        }
        base.Handle(action);
    }

    public override void RefreshData()
    {
        RefreshMusic();
    }

    public void RefreshMusic()
    {
        var track = Shell.Music.CurrentTrack;
        if (_musicTitle != null)
        {
            _musicTitle.Text = track == null ? "Nothing playing" : track.Title;
        }
        if (_musicSub != null)
        {
            if (track == null)
                _musicSub.Text = Shell.Music.Tracks.Count > 0 ? "Open Music Player to start playback" : "Choose a music folder in Settings";
            else
            {
                string state = Shell.Music.IsPaused ? "Paused" : (Shell.Music.IsPlaying ? "Playing" : "Stopped");
                _musicSub.Text = $"{track.Artist} · {state}";
            }
        }
        if (_clockText != null) _clockText.Text = DateTime.Now.ToString("h:mm tt");
    }

    private void ChangeTab(int newTab, bool focusTab)
    {
        _tab = Math.Clamp(newTab, 0, TabNames.Length - 1);
        _focusTabRequested = focusTab;
        Shell.PlaySound($"guide-blade-switch-{(_tab == 0 ? 1 : _tab)}");
        Build();
    }

    private void Build()
    {
        Children.Clear();
        Focus.Clear();
        _musicTitle = null;
        _musicSub = null;
        _clockText = null;
        _itemStart = 0;

        var accent = TabAccents[Math.Clamp(_tab, 0, TabAccents.Length - 1)];
        OverlayKit.AddBackdrop(this, _bladesStyle ? 0.92 : 0.78, _bladesStyle ? "#000000" : "#0B7A1E", radial: !_bladesStyle);
        var chrome = new GuideChromeVisual { Width = 1280, Height = 720, BladesStyle = _bladesStyle, Accent = accent, IsHitTestVisible = false };
        Ui.Place(chrome, 0, 0);
        Children.Add(chrome);

        BuildHeader(accent);
        BuildSideCard();

        if (_section == "main") BuildMain(accent);
        else if (_section == "friends") BuildFriends(accent);
        else if (_section == "party") BuildParty(accent);
        else if (_section == "achievements") BuildAchievements(accent);
        else if (_section == "messages") BuildMessages(accent);
        else BuildFriendProfile(accent);

        AddGuideFooter();
        if (IsLoaded) OnOpened();
    }

    private void BuildHeader(Color accent)
    {
        double x = _bladesStyle ? 68 : 52;
        double y = _bladesStyle ? 26 : 28;
        var avatar = Ui.Avatar(Shell.ResolveProfilePicturePath(), _bladesStyle ? 60 : 52, 4, Ui.B("#CCFFFFFF"), 2);
        Ui.Place(avatar, x, y);
        Children.Add(avatar);
        var tag = Ui.ShadowTx(Shell.Store.Profile.Gamertag, _bladesStyle ? 29 : 25, Brushes.White, FontWeight.Light);
        Ui.Place(tag, x + (_bladesStyle ? 76 : 68), y - 2, 420, 34);
        Children.Add(tag);
        string status = Shell.Store.Profile.OnlineStatus;
        var sub = Ui.ShadowTx($"{Shell.Store.Profile.Gamerscore:N0} G  ·  {status}", _bladesStyle ? 15 : 14, Ui.B("#D0FFFFFF"));
        Ui.Place(sub, x + (_bladesStyle ? 77 : 69), y + (_bladesStyle ? 36 : 32), 420, 22);
        Children.Add(sub);

        var badge = Ui.ShadowTx("XBOX GUIDE", 13, Ui.B("#D8FFFFFF"), FontWeight.SemiBold);
        badge.LetterSpacing = 2.4;
        badge.TextAlignment = TextAlignment.Right;
        Ui.Place(badge, 650, y + 4, _bladesStyle ? 562 : 140, 20);
        Children.Add(badge);

        _clockText = Ui.ShadowTx(DateTime.Now.ToString("h:mm tt"), 15, Ui.B("#C8FFFFFF"));
        _clockText.TextAlignment = TextAlignment.Right;
        Ui.Place(_clockText, _bladesStyle ? 1010 : 720, y + 26, _bladesStyle ? 202 : 70, 22);
        Children.Add(_clockText);
        if (_bladesStyle) _clockText.TextAlignment = TextAlignment.Right;
    }

    private void BuildSideCard()
    {
        if (_section != "main") return;
        double x = _bladesStyle ? 948 : 880;
        double y = _bladesStyle ? 190 : 150;
        double w = _bladesStyle ? 268 : 340;
        double h = _bladesStyle ? 360 : 420;
        var card = OverlayKit.Card(null, 10, 0.66);
        Ui.Place(card, x, y, w, h);
        var c = new Canvas { Width = w, Height = h };
        card.Child = c;
        Children.Add(card);

        double cx = 20;
        var avatar = Ui.Avatar(Shell.ResolveProfilePicturePath(), 52, 4, Ui.B("#CCFFFFFF"), 2);
        Ui.Place(avatar, cx, 20);
        c.Children.Add(avatar);
        var tag = Ui.Tx(Shell.Store.Profile.Gamertag, 19, Brushes.White, FontWeight.SemiBold);
        Ui.Place(tag, cx + 64, 18, w - 80, 26);
        c.Children.Add(tag);
        var status = Ui.Tx("● " + Shell.Store.Profile.OnlineStatus, 13.5, Ui.B("#FF86E06C"), FontWeight.Medium);
        Ui.Place(status, cx + 64, 46, w - 80, 20);
        c.Children.Add(status);

        var line1 = new Border { Width = w - 40, Height = 1, Background = Ui.B("#22FFFFFF") };
        Ui.Place(line1, cx, 88);
        c.Children.Add(line1);

        var scoreLabel = Ui.Tx("GAMERSCORE", 11.5, Ui.B("#99FFFFFF"), FontWeight.SemiBold);
        scoreLabel.LetterSpacing = 1.4;
        Ui.Place(scoreLabel, cx, 102);
        c.Children.Add(scoreLabel);
        var score = Ui.Tx(Shell.Store.Profile.Gamerscore.ToString("N0") + " G", 30, Brushes.White, FontWeight.Light);
        Ui.Place(score, cx, 118, 180, 40);
        c.Children.Add(score);
        var stars = Ui.Tx("★★★★★", 17, Ui.B("#FFFFD24A"));
        Ui.Place(stars, cx, 160, 160, 24);
        c.Children.Add(stars);
        var zone = Ui.Tx("Zone · " + Shell.Store.Profile.Motto, 13, Ui.B("#B8FFFFFF"));
        Ui.Place(zone, cx, 186, w - 40, 20);
        c.Children.Add(zone);

        var line2 = new Border { Width = w - 40, Height = 1, Background = Ui.B("#22FFFFFF") };
        Ui.Place(line2, cx, 218);
        c.Children.Add(line2);

        var nowPlaying = Ui.Tx("NOW PLAYING", 11.5, Ui.B("#99FFFFFF"), FontWeight.SemiBold);
        nowPlaying.LetterSpacing = 1.4;
        Ui.Place(nowPlaying, cx, 232);
        c.Children.Add(nowPlaying);
        _musicTitle = Ui.Tx("Nothing playing", 17, Brushes.White, FontWeight.Medium, w - 40);
        Ui.Place(_musicTitle, cx, 250, w - 40, 24);
        c.Children.Add(_musicTitle);
        _musicSub = Ui.Tx("", 13, Ui.B("#B8FFFFFF"), FontWeight.Normal, w - 40);
        Ui.Place(_musicSub, cx, 276, w - 40, 20);
        c.Children.Add(_musicSub);

        var line3 = new Border { Width = w - 40, Height = 1, Background = Ui.B("#22FFFFFF") };
        Ui.Place(line3, cx, 312);
        c.Children.Add(line3);
        var tipLabel = Ui.Tx("QUICK TIPS", 11.5, Ui.B("#99FFFFFF"), FontWeight.SemiBold);
        tipLabel.LetterSpacing = 1.4;
        Ui.Place(tipLabel, cx, 326);
        c.Children.Add(tipLabel);
        var tips = Ui.Tx("LB / RB switch guide tabs\nY opens Search anywhere\nB steps back to the dashboard", 13, Ui.B("#C4FFFFFF"), FontWeight.Normal, w - 40);
        tips.LineHeight = 22;
        Ui.Place(tips, cx, 346, w - 40, 70);
        c.Children.Add(tips);
        RefreshMusic();
    }

    private void AddGuideFooter()
    {
        if (_section == "main")
        {
            OverlayKit.AddFooter(this,
                ("A", Color.FromRgb(108, 179, 68), "Select"),
                ("B", Color.FromRgb(214, 70, 60), "Back"),
                ("LB", Color.FromRgb(108, 179, 68), "Prev Tab"),
                ("RB", Color.FromRgb(108, 179, 68), "Next Tab"));
        }
        else
        {
            OverlayKit.AddFooter(this,
                ("A", Color.FromRgb(108, 179, 68), "Select"),
                ("B", Color.FromRgb(214, 70, 60), "Back"));
        }
    }

    private double PanelWidth => _bladesStyle ? 830 : 744;
    private double PanelX => _bladesStyle ? 68 : 56;

    private string SectionTitle => _section switch
    {
        "friends" => "Friends",
        "party" => "Party",
        "achievements" => "Achievements",
        "messages" => "Messages",
        "friend" => "Friend Profile",
        _ => TabNames[_tab]
    };

    private void BuildSubHeader(string title, string subtitle)
    {
        double x = PanelX;
        double y = _bladesStyle ? 108 : 104;
        var kicker = Ui.ShadowTx("XBOX GUIDE  ›  " + TabNames[_tab].ToUpperInvariant(), 11.5, Ui.B("#B8FFFFFF"), FontWeight.SemiBold);
        kicker.LetterSpacing = 1.8;
        Ui.Place(kicker, x + 2, y - 4, PanelWidth, 16);
        Children.Add(kicker);
        var t = Ui.ShadowTx(title, 30, Brushes.White, FontWeight.Light);
        Ui.Place(t, x, y + 14, PanelWidth, 38);
        Children.Add(t);
        var st = Ui.ShadowTx(subtitle, 14, Ui.B("#C4FFFFFF"), FontWeight.Normal, width: PanelWidth);
        Ui.Place(st, x + 1, y + 52, PanelWidth, 22);
        Children.Add(st);
    }

    private void BuildMain(Color accent)
    {
        bool blades = _bladesStyle;
        double x0 = blades ? 68 : 56;
        double tabY = blades ? 116 : 114;
        double[] widths = blades ? new[] { 206.0, 150, 184, 128, 146 } : new[] { 140.0, 104, 130, 92, 104 };
        double gap = blades ? 8 : 10;
        double tx = x0;
        for (int i = 0; i < TabNames.Length; i++)
        {
            int idx = i;
            var visual = new GuideTabVisual
            {
                Title = TabNames[i],
                Selected = _tab == i,
                Accent = TabAccents[i],
                BladesStyle = blades,
                Width = widths[i],
                Height = blades ? 46 : 40,
                IsHitTestVisible = false
            };
            var btn = new TileButton(visual, Brushes.Transparent, blades ? 3 : 4, null, 0, true)
            {
                SoftFocus = true,
                DesignBounds = new Rect(tx, tabY, widths[i], blades ? 46 : 40),
                Width = widths[i],
                Height = blades ? 46 : 40
            };
            btn.FocusVisualChanged = focused =>
            {
                visual.IsHighlighted = focused;
                visual.InvalidateVisual();
            };
            btn.OnFocus = () => Focus.FocusItem(btn);
            btn.Activated = () =>
            {
                if (_tab == idx)
                {
                    if (_itemStart < Focus.Items.Count) Focus.Focus(_itemStart);
                    else Shell.PlaySound("guide-select");
                }
                else ChangeTab(idx, focusTab: true);
            };
            btn.ActionInterceptor = action =>
            {
                if (action == DashboardAction.Left) { ChangeTab((_tab - 1 + TabNames.Length) % TabNames.Length, focusTab: true); return true; }
                if (action == DashboardAction.Right) { ChangeTab((_tab + 1) % TabNames.Length, focusTab: true); return true; }
                return false;
            };
            Ui.Place(btn, tx, tabY);
            Children.Add(btn);
            Focus.Add(btn);
            tx += widths[i] + gap;
        }
        // Divider under tabs
        var divider = new Border { Width = PanelWidth, Height = 1, Background = Ui.HGradient(Color.FromArgb(80, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)), IsHitTestVisible = false };
        Ui.Place(divider, x0, tabY + (blades ? 54 : 48));
        Children.Add(divider);

        var list = new ListColumn(Focus, PanelWidth, Shell.PlaySound) { Spacing = 4, DesignX = x0, DesignY = tabY + (blades ? 70 : 64) };
        _itemStart = Focus.Items.Count;
        void Row(string title, string? sub, string? icon, Action act, string? value = null, Action? details = null)
        {
            var btn = list.AddRow(title, sub, icon, act, value: value, chevron: true, height: 56, configure: v => v.TitleSize = 19);
            btn.DetailsAction = details;
        }

        switch (_tab)
        {
            case 0:
                Row("My Games", "Open your full games library", "gamepad", () => Go(() => Shell.OpenMyGames("all")), Shell.Store.Library.Games.Count.ToString());
                Row("My Apps", "Streaming and web apps", "apps", () => Go(Shell.OpenMyApps), null);
                Row("Game Marketplace", "Browse classic game store content", "market", () => MarketplaceMessage("Game Marketplace"));
                Row("App Marketplace", "Discover apps and entertainment", "bag", () => MarketplaceMessage("App Marketplace"));
                break;
            case 1:
                Row("Achievements", "Track your Gamerscore and game progress", "trophy", () => EnterSection("achievements"));
                Row("Awards", "View unlocked Xbox LIVE awards", "star", () => ShowInfo("Awards", "Your Xbox LIVE awards will appear here as you play."));
                Row("Recent", "Games you played most recently", "clock", () => Go(() => Shell.OpenMyGames("recent")));
                Row("My Games", "Open your games library", "gamepad", () => Go(() => Shell.OpenMyGames("all")));
                Row("Active Downloads", "See content currently downloading", "download", () => ShowInfo("Active Downloads", "No active marketplace downloads."));
                Row("Redeem Code", "Redeem a prepaid code or card", "bag", () => ShowInfo("Redeem Code", "Marketplace codes are not available in this offline build."));
                break;
            case 2:
                Row("Xbox Home", "Return to the dashboard home screen", "home", () => Go(() => Shell.SwitchTab(1)));
                Row("Friends", "See who is online and what they are doing", "friends", () => EnterSection("friends"), Shell.Store.Friends.Friends.Count.ToString());
                Row("Party", "Chat and play together with friends", "controller", () => EnterSection("party"), (_party.Count + 1).ToString());
                Row("Inside Xbox", "News and features from Xbox", "xbox", () => ShowInfo("Inside Xbox", "No new Inside Xbox stories right now."), "0");
                Row("Minimize", "Close the Guide and resume", "close", () => Shell.CloseOverlay());
                Row("Chat and IM", "Message friends and manage your party", "chat", () => EnterSection("party"));
                var tray = Shell.Store.Library.Games.FirstOrDefault(g => g.Id == Shell.Store.Settings.OpenTrayGameId) ?? Shell.Store.Library.Games.FirstOrDefault();
                Row(tray != null ? tray.Title : "Open Tray", tray != null ? "Currently in the disc tray" : "No game in tray", "disc",
                    () => Go(() => { if (tray != null) Shell.OpenGameDetails(tray); else Shell.OpenTrayFromAnywhere(); }), tray?.IsSteamGame == true ? "Steam" : null);
                break;
            case 3:
                Row("Video Player", "Play videos from your local library", "video", () => PlayVideos());
                Row("Music Player", "Open the full-screen music player", "music", () => Go(Shell.OpenMusicPlayer));
                Row("Picture Viewer", "Browse your pictures folder", "photo", () => OpenPictures());
                Row("Media Center", "Streaming apps and media shortcuts", "play", () => Go(Shell.OpenMyApps));
                break;
            default:
                Row("System Settings", "Console, display, game, audio, and data options", "gear", () => Go(() => Shell.OpenSettingsSection("console")));
                Row("Profile", "Edit your gamertag, motto, and gamer picture", "person", () => Go(Shell.OpenProfileEditor));
                Row("Preferences", "Themes, tile customization, and dashboard style", "gear", () => Go(() => Shell.OpenSettingsSection("dashboard")));
                Row("Turn Off", "Close DashX360 and return to your desktop", "power", () => Go(Shell.RequestExit));
                break;
        }

        var sv = new ScrollViewer
        {
            Width = PanelWidth + 26,
            Height = blades ? 466 : 458,
            Content = list.Canvas,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden,
            Background = Brushes.Transparent
        };
        Ui.Place(sv, x0, tabY + (blades ? 70 : 64));
        Children.Add(sv);
    }

    private void Go(Action open)
    {
        Shell.CloseAllOverlays();
        open();
    }

    private void ShowInfo(string title, string message)
    {
        Shell.ShowToast(title, message, "info");
    }

    private void MarketplaceMessage(string name)
    {
        Shell.PlaySound("back");
        Shell.ShowToast(name, "The classic Marketplace is offline. Use My Games and My Apps instead.", "market");
    }

    private void PlayVideos()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Videos");
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
        LinuxShell.OpenFolder(folder);
        Shell.ShowToast("Videos", "Opened your Videos folder in the file manager.", "video");
    }

    private void OpenPictures()
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Pictures");
        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
        LinuxShell.OpenFolder(folder);
        Shell.ShowToast("Pictures", "Opened your Pictures folder in the file manager.", "photo");
    }

    private void EnterSection(string section)
    {
        _section = section;
        _itemStart = 0;
        _focusTabRequested = false;
        Shell.PlaySound("guide-blade-open");
        Build();
    }

    private List<FriendProfile> SortedFriends()
    {
        var friends = Shell.Store.Friends.Friends.ToList();
        return _friendSort switch
        {
            1 => friends.OrderBy(f => f.Gamertag, StringComparer.OrdinalIgnoreCase).ToList(),
            2 => friends.OrderByDescending(f => f.Gamerscore).ThenBy(f => f.Gamertag, StringComparer.OrdinalIgnoreCase).ToList(),
            _ => friends.OrderBy(f => string.Equals(f.Status, "Online", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenByDescending(f => f.Gamerscore).ThenBy(f => f.Gamertag, StringComparer.OrdinalIgnoreCase).ToList()
        };
    }

    private void BuildFriends(Color accent)
    {
        BuildSubHeader("Friends", $"{Shell.Store.Friends.Friends.Count} friends · {Shell.Store.Friends.Friends.Count(f => string.Equals(f.Status, "Online", StringComparison.OrdinalIgnoreCase))} online");
        double x0 = PanelX;
        double y0 = _bladesStyle ? 192 : 190;
        var list = new ListColumn(Focus, PanelWidth, Shell.PlaySound) { Spacing = 4, DesignX = x0 };

        var friends = SortedFriends();
        list.AddRow($"Sort: {SortNames[_friendSort]}", "Change the order of your friends list", "grid", () =>
        {
            _friendSort = (_friendSort + 1) % SortNames.Length;
            int save = Math.Max(0, Focus.Index - _itemStart);
            Build();
            if (Focus.Items.Count > _itemStart) Focus.Focus(Math.Min(_itemStart + save, Focus.Items.Count - 1), silent: true);
        }, value: SortNames[_friendSort], chevron: true, height: 50, configure: v => v.TitleSize = 17);

        foreach (var f in friends)
        {
            var friend = f;
            bool online = string.Equals(friend.Status, "Online", StringComparison.OrdinalIgnoreCase);
            string sub = (online ? "● Online" : "○ " + friend.Status) + (friend.Activity.Length > 0 ? " · " + friend.Activity : "");
            list.AddRow(friend.Gamertag, sub, "person", () =>
            {
                _friendTag = friend.Gamertag;
                EnterSection("friend");
            }, value: friend.Gamerscore.ToString("N0") + " G", chevron: true, height: 62, configure: v =>
            {
                v.AvatarPath = Shell.Store.ResolveGamerPicture(friend.GamerPicturePath);
                v.TitleSize = 18.5;
            });
        }
        var sv = list.InScroll(PanelWidth + 20, 458, hiddenBar: true);
        Ui.Place(sv, x0, y0);
        Children.Add(sv);
    }

    private void BuildParty(Color accent)
    {
        BuildSubHeader("Party", $"Play and chat together · {_party.Count + 1}/4 in party");
        double x0 = PanelX;
        double y0 = _bladesStyle ? 192 : 190;
        var list = new ListColumn(Focus, PanelWidth, Shell.PlaySound) { Spacing = 4, DesignX = x0 };

        list.AddRow("Your Party", _party.Count == 0 ? "Only you are in the party" : $"{_party.Count} friend{(_party.Count == 1 ? "" : "s")} invited",
            "controller", null, value: $"{_party.Count + 1}/4", height: 56, configure: v => v.TitleSize = 19, guideSound: false);

        foreach (var f in SortedFriends())
        {
            var friend = f;
            bool joined = _party.Contains(friend.Gamertag);
            bool online = string.Equals(friend.Status, "Online", StringComparison.OrdinalIgnoreCase);
            list.AddRow(friend.Gamertag, (online ? "● Online" : "○ " + friend.Status) + " · " + friend.Activity, "controller", () =>
            {
                if (joined)
                {
                    _party.Remove(friend.Gamertag);
                    Shell.PlaySound("guide-back");
                    Shell.ShowToast("Left party", friend.Gamertag + " was removed from the party.", "friends");
                }
                else if (_party.Count >= 3)
                {
                    Shell.PlaySound("back");
                    Shell.ShowToast("Party full", "A party can hold up to 4 players.", "warning");
                    return;
                }
                else
                {
                    _party.Add(friend.Gamertag);
                    Shell.ShowToast("Party invite sent", friend.Gamertag + " joined your party.", "friends");
                }
                int save = Math.Max(0, Focus.Index - _itemStart);
                Build();
                if (Focus.Items.Count > _itemStart) Focus.Focus(Math.Min(_itemStart + save, Focus.Items.Count - 1), silent: false);
            }, value: joined ? "In party" : "Invite", chevron: true, height: 58, configure: v =>
            {
                v.AvatarPath = Shell.Store.ResolveGamerPicture(friend.GamerPicturePath);
                v.TitleSize = 18.5;
            });
        }
        if (_party.Count > 0)
        {
            list.AddRow("Start Party", "Start a private chat with your party", "play", () =>
            {
                Shell.ShowToast("Party started", $"Party of {_party.Count + 1}: you, {string.Join(", ", _party)}", "controller");
            }, chevron: true, height: 54);
        }
        var sv = list.InScroll(PanelWidth + 20, 458, hiddenBar: true);
        Ui.Place(sv, x0, y0);
        Children.Add(sv);
    }

    private void BuildAchievements(Color accent)
    {
        var games = Shell.Store.Library.Games.ToList();
        BuildSubHeader("Achievements", $"{Shell.Store.Profile.Gamerscore:N0} G total · {games.Count} games in library");
        double x0 = PanelX;
        double y0 = _bladesStyle ? 192 : 190;
        var list = new ListColumn(Focus, PanelWidth, Shell.PlaySound) { Spacing = 4, DesignX = x0 };

        var rows = games.Select(g =>
        {
            int hash = Math.Abs((g.Title ?? "?").GetHashCode());
            double pct = 0.25 + (hash % 71) / 100.0;
            if (g.IsFavorite) pct = Math.Min(1.0, pct + 0.12);
            int score = (int)Math.Round(1000 * pct);
            return (game: g, pct, score);
        }).OrderByDescending(r => r.pct).ToList();

        if (rows.Count == 0)
        {
            list.AddRow("No achievements yet", "Add or scan games to start tracking achievements", "trophy", null, height: 60, guideSound: false);
        }
        foreach (var r in rows)
        {
            var game = r.game;
            double pct = r.pct;
            list.AddRow(game.Title, $"{r.score:N0} / 1,000 G · {(game.Playtime > TimeSpan.Zero ? Ui.FormatPlaytime(game.Playtime) + " played" : "Not played yet")}",
                "trophy", () => Go(() => Shell.OpenGameDetails(game)), value: $"{Math.Round(pct * 100)}%", chevron: true, height: 60, configure: v =>
                {
                    v.TitleSize = 18.5;
                    v.Progress = pct;
                });
        }
        var sv = list.InScroll(PanelWidth + 20, 458, hiddenBar: true);
        Ui.Place(sv, x0, y0);
        Children.Add(sv);
    }

    private void BuildMessages(Color accent)
    {
        BuildSubHeader("Messages", "Local message history and quick notes");
        double x0 = PanelX;
        double y0 = _bladesStyle ? 192 : 190;
        var list = new ListColumn(Focus, PanelWidth, Shell.PlaySound) { Spacing = 4, DesignX = x0 };
        list.AddRow("New Message", "Compose a message to a friend", "plus", () =>
        {
            ShowInfo("New Message", "Messages stay on this device in this build. Party chat and invites are available from the Party screen.");
        }, chevron: true, height: 54);
        var friends = SortedFriends();
        int n = Math.Min(friends.Count, SampleMessages.Length);
        for (int i = 0; i < n; i++)
        {
            var f = friends[i];
            string msg = SampleMessages[i];
            string when = i == 0 ? "Just now" : (i * 3) + "h ago";
            list.AddRow(f.Gamertag, msg, "chat", () =>
            {
                ShowInfo("Message from " + f.Gamertag, msg);
            }, value: when, chevron: true, height: 62, configure: v =>
            {
                v.AvatarPath = Shell.Store.ResolveGamerPicture(f.GamerPicturePath);
                v.TitleSize = 18.5;
            });
        }
        var sv = list.InScroll(PanelWidth + 20, 458, hiddenBar: true);
        Ui.Place(sv, x0, y0);
        Children.Add(sv);
    }

    private void BuildFriendProfile(Color accent)
    {
        var friend = Shell.Store.Friends.Friends.FirstOrDefault(f => string.Equals(f.Gamertag, _friendTag, StringComparison.OrdinalIgnoreCase))
                     ?? Shell.Store.Friends.Friends.FirstOrDefault();
        if (friend == null)
        {
            _section = "friends";
            Build();
            return;
        }
        double x0 = PanelX;
        BuildSubHeader("Friend Profile", "Xbox LIVE profile card");
        var cardVisual = new GuideProfileCardVisual
        {
            Width = PanelWidth,
            Height = 214,
            AvatarPath = Shell.Store.ResolveGamerPicture(friend.GamerPicturePath) ?? string.Empty,
            Gamertag = friend.Gamertag,
            RealName = friend.RealName,
            Status = friend.Status,
            Gamerscore = friend.Gamerscore,
            Reputation = friend.Reputation,
            Zone = friend.Zone,
            Location = friend.Country,
            Activity = friend.Activity,
            Motto = string.IsNullOrWhiteSpace(friend.DashX360Id) ? "Xbox LIVE member" : friend.DashX360Id,
            ClassicCard = _bladesStyle
        };
        var host = new Border
        {
            Width = PanelWidth,
            Height = 214,
            CornerRadius = new CornerRadius(7),
            ClipToBounds = true,
            Child = cardVisual,
            BoxShadow = new BoxShadows(new BoxShadow { Blur = 26, OffsetY = 8, Color = Color.FromArgb(110, 0, 0, 0) })
        };
        Ui.Place(host, x0, _bladesStyle ? 190 : 188);
        Children.Add(host);

        var list = new ListColumn(Focus, PanelWidth, Shell.PlaySound) { Spacing = 4, DesignX = x0 };
        _itemStart = Focus.Items.Count;
        list.AddRow("Send Message", "Message " + friend.Gamertag, "chat", () => ShowInfo("Message sent", "Your message to " + friend.Gamertag + " was saved locally."), chevron: true, height: 54);
        list.AddRow("View Achievements", "Compare Gamerscore and achievement progress", "trophy", () => EnterSection("achievements"), chevron: true, height: 54);
        list.AddRow("Back to Friends", "Return to the friends list", "close", () => { _section = "friends"; Shell.PlaySound("guide-back"); Build(); }, height: 54);
        var sv = list.InScroll(PanelWidth + 20, 220, hiddenBar: true);
        Ui.Place(sv, x0, _bladesStyle ? 418 : 414);
        Children.Add(sv);
    }
}
