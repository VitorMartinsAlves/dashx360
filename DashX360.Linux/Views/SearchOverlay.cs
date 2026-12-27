using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;

namespace DashX360.Linux.Views;

public sealed class SearchOverlay : OverlayBase
{
    private readonly TextBox _query;
    private readonly ScrollViewer _results = new() { VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Top };
    private readonly List<TileButton> _keys = new();
    private Action? _firstResult;

    public SearchOverlay(MainWindow shell, string initial) : base(shell)
    {
        OverlayKit.AddBackdrop(this, .69, radial: false);
        var panel = Ui.Box(null, Ui.B("#F0F4F6F4"), 760, 494, 2, Brushes.White, 2);
        Ui.Place(panel, 260, 113);
        Children.Add(panel);
        var title = Ui.Tx("Bing", 42, Ui.B("#1A1C1B"), FontWeight.Light);
        Ui.Place(title, 288, 134);
        Children.Add(title);
        var hint = Ui.Tx("Search games, help, stores, and the web.", 17, Ui.B("#4D5650"));
        Ui.Place(hint, 290, 187);
        Children.Add(hint);
        _query = Ui.Input(initial, "Search DashX360…", 704);
        _query.Background = Brushes.White;
        _query.Foreground = Ui.B("#1D1D1D");
        _query.CaretBrush = Ui.B("#028D02");
        _query.BorderBrush = Ui.B("#9DA8A0");
        _query.Resources["TextControlBackgroundFocused"] = Brushes.White;
        _query.Resources["TextControlForegroundFocused"] = Ui.B("#1D1D1D");
        _query.Resources["TextControlBorderBrushFocused"] = Ui.B("#028D02");
        _query.Resources["TextControlPlaceholderForegroundFocused"] = Ui.B("#6C756F");
        Ui.Place(_query, 288, 221, 704, 48);
        Children.Add(_query);
        Ui.Place(_results, 642, 287, 349, 291);
        _results.HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
        Children.Add(_results);

        const string characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        for (int i = 0; i < characters.Length; i++)
        {
            string key = characters[i].ToString();
            AddKey(key, 288 + 57 * (i % 6), 287 + 42 * (i / 6), 53, () => _query.Text += key.ToLowerInvariant());
        }
        AddKey("Space", 288, 539, 167, () => _query.Text += " ");
        AddKey("⌫", 459, 539, 53, () =>
        {
            if (_query.Text is { Length: > 0 } text)
            {
                var elements = System.Globalization.StringInfo.ParseCombiningCharacters(text);
                _query.Text = text[..elements[^1]];
            }
        });
        AddKey("Clear", 516, 539, 110, () => _query.Text = "");
        OverlayKit.AddFooter(this, ("A", Colors.ForestGreen, "Select"), ("B", Colors.IndianRed, "Back"),
            ("RB", Colors.ForestGreen, "Results"), ("LB", Colors.ForestGreen, "Keyboard"));
        _query.TextChanged += (_, _) => RefreshData();
        RefreshData();
    }

    public override void OnOpened()
    {
        base.OnOpened();
        _query.Focus();
        _query.CaretIndex = _query.Text?.Length ?? 0;
    }

    public override bool HandleKey(KeyEventArgs e)
    {
        if (!_query.IsFocused) return false;
        if (e.Key == Key.Enter)
        {
            _firstResult?.Invoke();
            return true;
        }
        if (e.Key != Key.Down) return false;
        Handle(DashboardAction.NextTab);
        return true;
    }

    public override void Handle(DashboardAction action)
    {
        if (action == DashboardAction.NextTab)
            Focus.Focus(_keys.Count);
        else if (action == DashboardAction.PreviousTab)
            Focus.Focus(0);
        else
            base.Handle(action);
    }

    public override void RefreshData()
    {
        int selected = Focus.Index;
        var query = _query.Text?.Trim() ?? "";
        Focus.Clear();
        foreach (var key in _keys) Focus.Add(key);
        var list = new ListColumn(Focus, 332, Shell.PlaySound) { DesignX = 642, DesignY = 287, Spacing = 0 };
        _firstResult = null;
        if (query.Length > 0)
        {
            bool Matches(string text) => text.Contains(query, StringComparison.OrdinalIgnoreCase);
            foreach (var game in Shell.Store.Library.Games.Where(g => Matches(g.Title)).Take(30))
                Result(game.Title, game.IsSteamGame ? "Steam" : "Library", "gamepad", () => Shell.OpenGameDetails(game));
            foreach (var app in MyAppsOverlay.BuiltIns.Where(a => Matches(a.Title)))
                Result(app.Title, "Web app", "apps", () => Shell.OpenExternalUrl(app.Url));
            foreach (var friend in Shell.Store.Friends.Friends.Where(f => Matches(f.Gamertag)).Take(15))
                Result(friend.Gamertag, friend.Status, "person", () => Shell.OpenGuide("friends", friend.Gamertag));
            foreach (var (title, icon, open) in Shortcuts().Where(s => Matches(s.Title)))
                Result(title, "Dashboard", icon, open);
            Result($"Search Bing for “{query}”", "Open in your browser", "search",
                () => Shell.OpenExternalUrl(Shell.Store.Settings.BingSearchBaseUrl + Uri.EscapeDataString(query)));
        }
        else
        {
            foreach (var (title, icon, open) in Shortcuts())
                Result(title, "Dashboard", icon, open);
        }
        _results.Content = list.Canvas;
        if (selected >= 0)
            Focus.Focus(Math.Min(selected, Focus.Items.Count - 1), silent: true);

        void Result(string title, string subtitle, string icon, Action open)
        {
            _firstResult ??= open;
            list.AddRow(title, subtitle, icon, open, height: 42, configure: row =>
            {
                row.ClassicGuide = true;
                row.Accent = Ui.AccentColor(Shell.Store.Settings.DashboardTileColor);
            });
        }
    }

    private (string Title, string Icon, Action Open)[] Shortcuts() => new (string, string, Action)[]
    {
        ("My Games", "gamepad", () => Shell.OpenMyGames("all")),
        ("My Apps", "apps", Shell.OpenMyApps),
        ("Friends", "person", () => Shell.OpenGuide("friends")),
        ("Music Player", "music", Shell.OpenMusicPlayer),
        ("Console Settings", "gear", () => Shell.OpenSettingsSection("console")),
        ("Audio Settings", "music", () => Shell.OpenSettingsSection("audio")),
        ("Themes", "photo", Shell.OpenThemePicker),
        ("Profile", "person", Shell.OpenProfileEditor)
    };

    private void AddKey(string text, double x, double y, double width, Action activate)
    {
        var label = Ui.Tx(text, 18, Ui.B("#323B36"), align: TextAlignment.Center);
        var tile = new TileButton(label, Ui.B("#DDE4DF"), 2) { DesignBounds = new Rect(x, y, width, 38), SoftFocus = true };
        tile.FocusVisualChanged = focused =>
        {
            tile.Background = focused ? Ui.B(Ui.AccentColor(Shell.Store.Settings.DashboardTileColor)) : Ui.B("#DDE4DF");
            label.Foreground = focused ? Brushes.White : Ui.B("#323B36");
        };
        tile.OnFocus = () => Focus.FocusItem(tile);
        tile.OnSelected = () => { };
        tile.Activated = activate;
        Ui.Place(tile, x, y, width, 38);
        _keys.Add(tile);
        Children.Add(tile);
    }
}
