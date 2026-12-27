using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;

namespace DashX360.Linux.Views;

public sealed class ProfileEditorOverlay : FieldOverlayBase
{
    private static readonly string[] Statuses = { "Online", "Away", "Busy", "Offline" };

    private readonly string _initialGamertag;
    private string _initialPicture;
    private string _gamertag;
    private string _name;
    private string _motto;
    private string _location;
    private string _description;
    private string _status;
    private string _gamerscoreText;
    private string _picturePath;

    private Border _previewAvatar = null!;
    private TextBlock _previewTag = null!;
    private TextBlock _previewMotto = null!;
    private TextBlock _previewStatus = null!;
    private TextBlock _previewScore = null!;
    private TextBlock _previewName = null!;
    private TextBlock _previewLocation = null!;

    public ProfileEditorOverlay(MainWindow shell) : base(shell)
    {
        var p = shell.Store.Profile;
        _initialGamertag = p.Gamertag;
        _initialPicture = p.GamerPicturePath;
        _gamertag = p.Gamertag;
        _name = p.Name;
        _motto = p.Motto;
        _location = p.Location;
        _description = p.Description;
        _status = Statuses.FirstOrDefault(s => string.Equals(s, p.OnlineStatus, StringComparison.OrdinalIgnoreCase)) ?? "Online";
        _gamerscoreText = p.Gamerscore.ToString();
        _picturePath = p.GamerPicturePath;

        OverlayKit.AddBackdrop(this, 0.84, "#0B7A1E");
        OverlayKit.AddTopBar(this, "Edit Profile", "Your gamer profile appears on the dashboard header, Guide, and Blades profile card.", kicker: "Profile", rightText: "Profile · Xbox 360");

        BuildPreview();
        BuildForm();
        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), "Save"), ("B", Color.FromRgb(214, 70, 60), "Cancel"));
    }

    private void BuildPreview()
    {
        var card = OverlayKit.Card(null, 10, 0.78);
        Ui.Place(card, 58, 142, 318, 470);
        var c = new Canvas { Width = 318, Height = 470 };
        card.Child = c;
        Children.Add(card);

        var glow = new CustomControl
        {
            Width = 318, Height = 170,
            IsHitTestVisible = false,
            RenderAction = (ctx, w, h) =>
            {
                var g = Ui.VGradient(Color.FromArgb(120, 18, 160, 54), Color.FromArgb(0, 18, 160, 54));
                ctx.FillRectangle(g, new Rect(0, 0, w, h), 10, 10);
            }
        };
        Ui.Place(glow, 0, 0);
        c.Children.Add(glow);

        _previewAvatar = Ui.Avatar(Shell.ResolveProfilePicturePath(), 108, 10, Ui.B("#CCFFFFFF"), 2.5);
        Ui.Place(_previewAvatar, 105, 30, 108, 108);
        c.Children.Add(_previewAvatar);

        _previewTag = Ui.Tx(_gamertag, 25, Brushes.White, FontWeight.Light, 286, TextAlignment.Center);
        Ui.Place(_previewTag, 16, 150, 286, 34);
        c.Children.Add(_previewTag);

        _previewMotto = Ui.Tx(string.IsNullOrWhiteSpace(_motto) ? "No motto" : _motto, 14.5, Ui.B("#CFE6D2"), FontWeight.Normal, 286, TextAlignment.Center);
        Ui.Place(_previewMotto, 16, 184, 286, 22);
        c.Children.Add(_previewMotto);

        var statusPill = new Border
        {
            CornerRadius = new CornerRadius(11),
            Background = Ui.B("#33000000"),
            BorderBrush = Ui.B("#33FFFFFF"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(12, 4),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        _previewStatus = Ui.Tx("● " + _status, 13, Ui.B("#FF8AEA74"), FontWeight.SemiBold);
        statusPill.Child = _previewStatus;
        var pillHost = new Border { Width = 318, Height = 32, Background = Brushes.Transparent, Child = statusPill };
        Ui.Place(pillHost, 0, 212);
        c.Children.Add(pillHost);

        var line = new Border { Width = 254, Height = 1, Background = Ui.B("#22FFFFFF") };
        Ui.Place(line, 32, 254);
        c.Children.Add(line);

        void Stat(string label, string value, double y, out TextBlock val)
        {
            var l = Ui.Tx(label.ToUpperInvariant(), 11.5, Ui.B("#99FFFFFF"), FontWeight.SemiBold);
            l.LetterSpacing = 1.4;
            Ui.Place(l, 34, y, 250, 16);
            c.Children.Add(l);
            val = Ui.Tx(value, 19, Brushes.White, FontWeight.Light, 250, TextAlignment.Left);
            Ui.Place(val, 34, y + 16, 250, 26);
            c.Children.Add(val);
        }
        Stat("Gamerscore", FormatScore(), 268, out _previewScore);
        Stat("Name", _name, 322, out _previewName);
        Stat("Location", _location, 376, out _previewLocation);
    }

    private void BuildForm()
    {
        var form = new FormList(Focus, 778, Shell.PlaySound) { Spacing = 6, DesignX = 398 };
        var scroll = form.InScroll(800, 506, hiddenBar: true);
        Ui.Place(scroll, 398, 132);
        Children.Add(scroll);

        form.AddField("Gamertag", _gamertag, "Your gamer name", v =>
        {
            _gamertag = v;
            _previewTag.Text = string.IsNullOrWhiteSpace(v) ? "Player" : v;
        }, onSubmit: SaveProfile, hint: "Shown in the header and on Xbox LIVE cards");

        form.AddField("Name", _name, "(No name)", v =>
        {
            _name = v;
            _previewName.Text = string.IsNullOrWhiteSpace(v) ? "(No name)" : v;
        }, onSubmit: SaveProfile);

        form.AddField("Motto", _motto, "(No motto)", v =>
        {
            _motto = v;
            _previewMotto.Text = string.IsNullOrWhiteSpace(v) ? "No motto" : v;
        }, onSubmit: SaveProfile);

        form.AddField("Location", _location, "United States", v =>
        {
            _location = v;
            var loc = string.IsNullOrWhiteSpace(v) ? "(No location)" : v;
            _previewLocation.Text = loc;
        }, onSubmit: SaveProfile);

        form.AddChoice("Online Status", Statuses, () => _status, v =>
        {
            _status = v;
            if (_previewStatus != null)
            {
                _previewStatus.Text = "● " + v;
                _previewStatus.Foreground = Ui.B(v switch
                {
                    "Online" => "#FF8AEA74",
                    "Away" => "#FFF0C060",
                    "Busy" => "#FFF08070",
                    _ => "#FFB0B8BC"
                });
            }
        }, icon: "person", subtitle: "Presence shown to friends and in the Guide");

        form.AddField("Gamerscore", _gamerscoreText, "0", v =>
        {
            _gamerscoreText = v;
            if (int.TryParse(v, out var gs)) _previewScore.Text = gs.ToString("N0") + " G";
        }, onSubmit: SaveProfile, hint: "Total achievement score (G)");

        form.AddField("Description", _description, "Tell friends about your play style", v => _description = v,
            onSubmit: SaveProfile, height: 88, multiline: true, hint: "Bio shown in your profile card");

        form.AddButton("Change Gamer Picture", "photo", () => _ = PickPictureAsync(),
            subtitle: "Choose a PNG, JPG, WebP, or BMP image", value: "Choose…", chevron: true, height: 58);
        form.AddButton("Avatar", "person", Shell.OpenAvatarEditor,
            subtitle: "Customize your Xbox 360 avatar", value: "Edit…", chevron: true, height: 58);

        form.AddButton("Save Profile", "check", SaveProfile,
            subtitle: "Apply your changes across the dashboard", value: "Save", chevron: false, height: 58,
            configure: v => v.Accent = Color.FromRgb(4, 150, 34));
        form.AddButton("Cancel", "close", () => Shell.CloseOverlay(),
            subtitle: "Discard changes and return", height: 58);
    }

    internal void RefreshGamerPicture()
    {
        var picture = Shell.Store.Profile.GamerPicturePath;
        if (_picturePath == _initialPicture) _picturePath = picture;
        _initialPicture = picture;
        RefreshPreviewAvatar();
    }

    private string FormatScore()
    {
        return int.TryParse(_gamerscoreText, out var gs) ? Math.Clamp(gs, 0, 9_999_999).ToString("N0") + " G" : "0 G";
    }

    public override void OnOpened()
    {
        RefreshPreviewAvatar();
        int idx = Math.Min(Focus.Items.Count - 1, 0);
        Focus.Focus(idx, silent: true);
    }

    private void RefreshPreviewAvatar()
    {
        if (_previewAvatar == null) return;
        Ui.SetAvatar(_previewAvatar, Shell.Store.ResolveGamerPicture(_picturePath), 108);
    }

    private async Task PickPictureAsync()
    {
        var file = await Shell.PickFileAsync("Choose gamer picture", "*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp");
        if (string.IsNullOrWhiteSpace(file)) return;
        if (Parent == null) return;
        try
        {
            var ext = Path.GetExtension(file);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".png";
            var dest = Path.Combine(AppPaths.ProfilePicturesFolder, $"profile_{DateTime.Now:yyyyMMdd_HHmmss}{ext}");
            File.Copy(file, dest, overwrite: true);
            _picturePath = dest;
            RefreshPreviewAvatar();
            Shell.ShowToast("Gamer picture selected", "Choose Save Profile to keep this picture.", "photo");
        }
        catch (Exception ex)
        {
            Shell.ShowToast("Could not use image", ex.Message, "warning");
        }
    }

    private void SaveProfile()
    {
        var p = Shell.Store.Profile;
        var tag = (_gamertag ?? string.Empty).Trim();
        p.Gamertag = string.IsNullOrWhiteSpace(tag) ? "Player" : tag;
        p.Name = string.IsNullOrWhiteSpace(_name) ? "(No name)" : _name.Trim();
        p.Motto = string.IsNullOrWhiteSpace(_motto) ? "(No motto)" : _motto.Trim();
        p.Location = string.IsNullOrWhiteSpace(_location) ? "United States" : _location.Trim();
        p.Description = string.IsNullOrWhiteSpace(_description) ? "(No bio)" : _description.Trim();
        p.OnlineStatus = _status;
        p.GamerPicturePath = string.IsNullOrWhiteSpace(_picturePath) ? "Assets/Profile/profilepicture.jpg" : _picturePath;
        if (int.TryParse(_gamerscoreText, out var gs)) p.Gamerscore = Math.Clamp(gs, 0, 9_999_999);
        Shell.Store.SaveProfile();
        Shell.RefreshHeaderProfile();
        Shell.PlaySound("select");
        Shell.ShowToast("Profile saved", $"{p.Gamertag} · {p.Gamerscore:N0} G", "check");
        Shell.CloseOverlay();
    }
}
