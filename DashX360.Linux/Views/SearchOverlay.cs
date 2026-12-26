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
    private readonly ScrollViewer _results = new();
    private readonly List<TileButton> _keys = new();
    private Action? _firstResult;

    public SearchOverlay(MainWindow shell, string initial) : base(shell)
    {
        OverlayKit.AddBackdrop(this, .94);
        OverlayKit.AddTopBar(this, "Search", "Find games, apps and dashboard features, or search the web.", kicker: "Bing");
        _query = Ui.Input(initial, "Search DashX360…", 1140);
        Ui.Place(_query, 66, 141, 1140, 48);
        Children.Add(_query);
        Ui.Place(_results, 626, 217, 584, 419);
        _results.HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
        Children.Add(_results);

        const string characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        for (int i = 0; i < characters.Length; i++)
        {
            string key = characters[i].ToString();
            AddKey(key, 66 + 89 * (i % 6), 217 + 54 * (i / 6), 81, () => _query.Text += key.ToLowerInvariant());
        }
        AddKey("Space", 66, 544, 259, () => _query.Text += " ");
        AddKey("⌫", 333, 544, 81, () =>
        {
            if (_query.Text is { Length: > 0 } text)
            {
                var elements = System.Globalization.StringInfo.ParseCombiningCharacters(text);
                _query.Text = text[..elements[^1]];
            }
        });
        AddKey("Clear", 422, 544, 170, () => _query.Text = "");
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
        var list = new ListColumn(Focus, 565, Shell.PlaySound) { DesignX = 626, DesignY = 217 };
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
            list.AddRow(title, subtitle, icon, open, chevron: true, height: 54);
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
        var label = Ui.Tx(text, 20, align: TextAlignment.Center);
        var tile = new TileButton(label, Ui.B("#29FFFFFF"), 4) { DesignBounds = new Rect(x, y, width, 46) };
        tile.OnFocus = () => Focus.FocusItem(tile);
        tile.OnSelected = () => { };
        tile.Activated = activate;
        Ui.Place(tile, x, y, width, 46);
        _keys.Add(tile);
        Children.Add(tile);
    }
}
