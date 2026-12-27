using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public sealed partial class MainWindow
{
    private readonly List<Border> _toasts = new();
    private readonly List<OverlayBase> _overlayStack = new();
    private bool _exitConfirmed;
    private CancellationTokenSource? _avatarEditor;
    private ConfirmOverlay? _exitPrompt;
    public SteamLibraryScanner Scanner => _scanner;
    public ImportExportService ImportExport => _io;

    // ---------- Overlay infrastructure ----------
    public void OpenOverlay(OverlayBase overlay, bool playSound = true)
    {
        if (_overlay != null)
        {
            _overlay.OnClosed();
            _overlayHost.Children.Remove(_overlay);
            _overlayStack.Add(_overlay);
            if (_overlayStack.Count > 4) _overlayStack.RemoveAt(0);
        }
        else
        {
            _overlayHost.Children.Clear();
        }
        _overlay = overlay;
        _overlayHost.IsVisible = true;
        _overlayHost.Children.Add(overlay);
        overlay.Opacity = 1;
        if (playSound) _audio.Play("guide-open");
        overlay.OnOpened();
        MarkActivity();
    }

    public void CloseOverlay(bool restorePrevious = true, string? sound = null)
    {
        if (_overlay == null) return;
        var cur = _overlay;
        cur.OnClosed();
        _overlayHost.Children.Remove(cur);
        _overlay = null;
        _audio.Play(sound ?? "guide-back");
        if (restorePrevious && _overlayStack.Count > 0)
        {
            var prev = _overlayStack[^1];
            _overlayStack.RemoveAt(_overlayStack.Count - 1);
            _overlay = prev;
            _overlayHost.Children.Add(prev);
            prev.RefreshData();
            prev.OnOpened();
        }
        else
        {
            _overlayHost.Children.Clear();
            RefreshHeaderProfile();
            if (_overlayStack.Count > 0 && !restorePrevious) _overlayStack.Clear();
        }
        MarkActivity();
    }

    public void CloseAllOverlays()
    {
        if (_overlay != null)
        {
            _overlay.OnClosed();
        }
        _overlay = null;
        _overlayStack.Clear();
        _overlayHost.Children.Clear();
        RefreshHeaderProfile();
    }

    public bool HasOverlay => _overlay != null;

    public void RefreshHeaderProfile()
    {
        if (_gamertagText != null) _gamertagText.Text = _store.Profile.Gamertag;
        if (_avatarHost != null)
        {
            Ui.SetAvatar(_avatarHost, _store.ResolveGamerPicture(_store.Profile.GamerPicturePath), 31);
        }
        if (_showStats) RebuildStatsState();
        _bg?.InvalidateVisual();
        _blades?.RefreshProfile();
        RefreshSocialAvatar();
    }

    public void ShowConfirm(string title, string message, string confirmLabel, Action onConfirm, bool destructive = false)
    {
        OpenOverlay(new ConfirmOverlay(this, title, message, confirmLabel, onConfirm, destructive), playSound: false);
        _audio.Play("guide-open");
    }

    // ---------- Overlay openers ----------
    public void OpenGuide(string section = "main", string? friend = null) => OpenOverlay(new GuideOverlay(this, section, friend));
    public void OpenMyGames(string filter = "all") => OpenOverlay(new MyGamesOverlay(this, filter));
    public void OpenMyApps() => OpenOverlay(new MyAppsOverlay(this));
    public void OpenGameDetails(GameMetadata game) => OpenOverlay(new GameDetailsOverlay(this, game));
    public void OpenMusicPlayer() => OpenOverlay(new MusicPlayerOverlay(this));
    public void OpenProfileEditor() => OpenOverlay(new ProfileEditorOverlay(this));
    public void OpenAvatarEditor() => _ = EditAvatarAsync();

    private async Task EditAvatarAsync()
    {
        if (_avatarEditor != null || _closingDone) return;
        using var lifetime = new CancellationTokenSource();
        _avatarEditor = lifetime;
        try
        {
            var result = await AvatarEditorHost.OpenAsync(new(
                _store.Profile.AvatarManifest ?? "", WindowState == WindowState.FullScreen,
                _store.Settings.EnableControllerInput), lifetime.Token);
            if (lifetime.IsCancellationRequested || result == null) return;
            _store.SaveAvatar(result);
            if (_overlay is ProfileEditorOverlay editor) editor.RefreshGamerPicture();
            RefreshHeaderProfile();
            PlaySound("select");
            ShowToast("Avatar saved", _store.Profile.Gamertag, "check");
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception error)
        {
            AppLog.Error("Avatar Editor", error);
            if (!_closingDone) ShowToast("Avatar Editor", error.Message, "warning");
        }
        finally
        {
            _avatarEditor = null;
            if (!_closingDone) MarkActivity();
        }
    }
    public void OpenThemePicker() => OpenOverlay(new ThemePickerOverlay(this));
    public void OpenCustomizer() => OpenOverlay(new DashboardCustomizerOverlay(this));
    public void OpenSearch(string initial = "") => OpenOverlay(new SearchOverlay(this, initial));
    public void OpenAddGame(GameMetadata? existing = null) => OpenOverlay(new GameEditorOverlay(this, existing));
    public void OpenSettingsSection(string section = "console") => OpenOverlay(new SettingsViewOverlay(this, section));

    public void OpenThemeCreator() => OpenOverlay(new ThemeCreatorOverlay(this));

    public void RequestExit()
    {
        if (_exitPrompt != null && ReferenceEquals(_overlay, _exitPrompt)) return;
        _exitPrompt = new ConfirmOverlay(this, "Turn Off DashX360", "Close the dashboard and return to your desktop?", "Turn Off", () =>
        {
            _exitConfirmed = true;
            Close();
        }, destructive: true);
        OpenOverlay(_exitPrompt);
    }

    public void StartSteamScan(Action? onComplete = null)
    {
        OpenOverlay(new SteamScanOverlay(this, onComplete), playSound: false);
    }

    // ---------- Toasts ----------
    public void ShowToast(string title, string message = "", string icon = "info")
    {
        try
        {
            var color = icon switch
            {
                "warning" or "error" => Color.FromRgb(196, 70, 48),
                "controller" or "gamepad" or "disc" => Color.FromRgb(74, 140, 60),
                "play" or "video" => Color.FromRgb(52, 120, 200),
                "music" => Color.FromRgb(150, 72, 190),
                "market" or "bag" => Color.FromRgb(218, 130, 30),
                "check" => Color.FromRgb(4, 150, 34),
                _ => Color.FromRgb(54, 112, 132)
            };
            bool hasMessage = !string.IsNullOrWhiteSpace(message);
            double height = hasMessage ? 78 : 56;
            var card = new Border
            {
                Width = 372,
                Height = height,
                CornerRadius = new CornerRadius(7),
                Background = Ui.VGradient(Color.Parse("#F71B1F22"), Color.Parse("#F70B0D0F")),
                BorderBrush = Ui.B("#3AFFFFFF"),
                BorderThickness = new Thickness(1),
                BoxShadow = new BoxShadows(new BoxShadow { Blur = 26, OffsetY = 8, Color = Color.FromArgb(120, 0, 0, 0) }),
                IsHitTestVisible = true,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            var content = new Canvas { Width = 370, Height = height };
            var tile = new IconTile { Icon = icon, Color = color, Width = 42, Height = 42, IconScale = 0.52, Radius = 21, Circle = true };
            Ui.Place(tile, 14, (height - 42) / 2);
            content.Children.Add(tile);
            var titleText = Ui.Tx(title, 16.5, Brushes.White, FontWeight.SemiBold);
            Ui.Place(titleText, 70, hasMessage ? 12 : 16, 286, 24);
            content.Children.Add(titleText);
            if (hasMessage)
            {
                var msg = Ui.Tx(message, 13.2, Ui.B("#CCFFFFFF"), FontWeight.Normal, 288, TextAlignment.Left, wrap: true);
                msg.MaxHeight = 38;
                Ui.Place(msg, 70, 36, 288, 38);
                content.Children.Add(msg);
            }
            card.Child = content;
            Border? captured = card;
            card.PointerPressed += (_, _) =>
            {
                if (captured != null) DismissToast(captured);
            };
            _toasts.Insert(0, card);
            while (_toasts.Count > 3)
            {
                var old = _toasts[^1];
                _toasts.RemoveAt(_toasts.Count - 1);
                _toastHost.Children.Remove(old);
            }
            _toastHost.Children.Add(card);
            LayoutToasts();
            card.Opacity = 0;
            Anim.Run(220, t =>
            {
                if (captured == null) return;
                card.Opacity = t;
                if (card.RenderTransform is TranslateTransform tr) tr.X = 28 * (1 - t);
            });
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(4200) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                if (captured != null) DismissToast(captured);
            };
            timer.Start();
        }
        catch (Exception ex) { AppLog.Error("ShowToast", ex); }
    }

    private void LayoutToasts()
    {
        double y = 626;
        foreach (var toast in _toasts)
        {
            if (!_toastHost.Children.Contains(toast)) continue;
            Ui.Place(toast, 1280 - 372 - 42, y - toast.Height);
            y -= toast.Height + 10;
        }
    }

    private void DismissToast(Border card)
    {
        if (!_toasts.Contains(card)) return;
        _toasts.Remove(card);
        var captured = card;
        Anim.Run(180, t => captured.Opacity = 1 - t, () =>
        {
            _toastHost.Children.Remove(captured);
            LayoutToasts();
        }, Anim.EaseInOut);
        LayoutToasts();
    }
}

/// <summary>Centered confirmation dialog.</summary>
public sealed class ConfirmOverlay : OverlayBase
{
    private readonly string _title;
    private readonly string _message;
    private readonly string _confirmLabel;
    private readonly Action _onConfirm;
    private readonly bool _destructive;
    private readonly ListColumn _list;

    public override bool WrapNavigation => true;

    public ConfirmOverlay(MainWindow shell, string title, string message, string confirmLabel, Action onConfirm, bool destructive) : base(shell)
    {
        _title = title;
        _message = message;
        _confirmLabel = confirmLabel;
        _onConfirm = onConfirm;
        _destructive = destructive;

        Children.Add(new OverlayBackdrop { Width = 1280, Height = 720, Darkness = 0.72, Radial = false });

        var panel = OverlayKit.Card(null, 10, 0.88);
        panel.Width = 560;
        panel.Height = 280;
        Ui.Place(panel, (1280 - 560) / 2, (720 - 280) / 2 - 10);
        var canvas = new Canvas { Width = 560, Height = 280 };
        panel.Child = canvas;

        var heading = Ui.ShadowTx(title, 27, Brushes.White, FontWeight.Light);
        Ui.Place(heading, 36, 28, 488, 38);
        canvas.Children.Add(heading);
        var msg = Ui.Tx(message, 17, Ui.B("#DDDDDDDD"), FontWeight.Normal, 488, TextAlignment.Left, wrap: true);
        Ui.Place(msg, 36, 78, 488, 90);
        canvas.Children.Add(msg);

        var buttons = new Canvas { Width = 488, Height = 58 };
        Ui.Place(buttons, 36, 192);
        canvas.Children.Add(buttons);
        _list = new ListColumn(Focus, 488, Shell.PlaySound);
        _list.Spacing = 0;

        var confirmVisual = new RowVisual
        {
            Title = confirmLabel,
            Icon = destructive ? "power" : "check",
            Accent = destructive ? Color.FromRgb(196, 70, 48) : Color.FromRgb(4, 150, 34),
            TitleSize = 19
        };
        var cancelVisual = new RowVisual { Title = "Cancel", Icon = "close", TitleSize = 19 };

        var confirmBtn = MakeButton(confirmVisual, 228, 52, new Rect(0, 0, 228, 52));
        confirmBtn.Activated = () =>
        {
            Shell.PlaySound("guide-select");
            Shell.CloseOverlay();
            _onConfirm();
        };
        var cancelBtn = MakeButton(cancelVisual, 228, 52, new Rect(260, 0, 228, 52));
        cancelBtn.Activated = () =>
        {
            Shell.PlaySound("guide-select");
            Shell.CloseOverlay();
        };
        Ui.Place(confirmBtn, 0, 0);
        Ui.Place(cancelBtn, 260, 0);
        buttons.Children.Add(confirmBtn);
        buttons.Children.Add(cancelBtn);
        Focus.Add(confirmBtn);
        Focus.Add(cancelBtn);

        Children.Add(panel);
        Focus.Focus(1, silent: true);
    }

    private TileButton MakeButton(RowVisual visual, double w, double h, Rect bounds)
    {
        visual.Width = w;
        visual.Height = h;
        visual.IsHitTestVisible = false;
        var btn = new TileButton(visual, Brushes.Transparent, 4, null, 0, true)
        {
            SoftFocus = true,
            Width = w,
            Height = h,
            DesignBounds = bounds
        };
        btn.FocusVisualChanged = f => { visual.IsHighlighted = f; visual.InvalidateVisual(); };
        btn.OnFocus = () => Focus.FocusItem(btn);
        return btn;
    }

    public override void OnOpened()
    {
        // Default selection: Cancel (safe).
        Focus.Focus(1, silent: true);
    }
}

/// <summary>Overlay that runs a Steam library scan with live progress lines.</summary>
public sealed class SteamScanOverlay : OverlayBase
{
    private readonly Action? _onComplete;
    private readonly TextBlock _title;
    private readonly TextBlock _status;
    private readonly TextBlock _detail;
    private readonly IconTile _icon;
    private bool _running;
    private bool _done;

    public override bool CloseOnBack => _done;
    public override bool PlayFocusSound => false;

    public SteamScanOverlay(MainWindow shell, Action? onComplete) : base(shell)
    {
        _onComplete = onComplete;
        Children.Add(new OverlayBackdrop { Width = 1280, Height = 720, Darkness = 0.86 });

        var panel = OverlayKit.Card(null, 12, 0.9);
        panel.Width = 640;
        panel.Height = 300;
        Ui.Place(panel, 320, 200);
        var c = new Canvas { Width = 640, Height = 300 };
        panel.Child = c;

        _icon = new IconTile { Icon = "gamepad", Width = 72, Height = 72, Radius = 14, Color = Color.FromRgb(32, 92, 150), IconScale = 0.5 };
        Ui.Place(_icon, 38, 38);
        c.Children.Add(_icon);

        _title = Ui.ShadowTx("Scanning Steam libraries", 28, Brushes.White, FontWeight.Light);
        Ui.Place(_title, 132, 42, 470, 38);
        c.Children.Add(_title);

        _status = Ui.Tx("Looking for Steam install folders…", 16, Ui.B("#D8FFFFFF"));
        Ui.Place(_status, 132, 88, 470, 24);
        c.Children.Add(_status);

        var barBg = new Border { Width = 556, Height = 6, CornerRadius = new CornerRadius(3), Background = Ui.B("#33FFFFFF") };
        Ui.Place(barBg, 42, 176);
        c.Children.Add(barBg);
        var bar = new Border { Width = 70, Height = 6, CornerRadius = new CornerRadius(3), Background = Ui.BGradient(Color.Parse("#FF2FB3FF"), Color.Parse("#FF0A7A2A")), HorizontalAlignment = HorizontalAlignment.Left };
        Ui.Place(bar, 42, 176);
        bar.RenderTransformOrigin = new RelativePoint(0, 0.5, RelativeUnit.Relative);
        bar.RenderTransform = new ScaleTransform(0.1, 1);
        c.Children.Add(bar);
        _detail = Ui.Tx("", 14, Ui.B("#B0FFFFFF"));
        Ui.Place(_detail, 42, 204, 556, 60);
        _detail.TextWrapping = TextWrapping.Wrap;
        c.Children.Add(_detail);
        Children.Add(panel);

        Anim.Run(5000, t => { if (!_done) { if (bar.RenderTransform is ScaleTransform st) st.ScaleX = 0.08 + 0.58 * t; } });
    }

    public override void OnOpened()
    {
        if (_running) return;
        _running = true;
        _ = RunAsync();
    }

    private async Task RunAsync()
    {
        try
        {
            var progress = new Progress<string>(line => Dispatcher.UIThread.Post(() =>
            {
                _status.Text = line;
                _detail.Text = line;
            }));
            var result = await Task.Run(() => Shell.Scanner.ScanAsync(Shell.Store, progress));
            _done = true;
            _settingDone(result);
        }
        catch (Exception ex)
        {
            _done = true;
            _title.Text = "Steam scan failed";
            _status.Text = ex.Message;
            _detail.Text = "";
        }
    }

    private void _settingDone(SteamScanResult result)
    {
        _title.Text = result.Found > 0 ? "Steam scan complete" : "Steam scan finished";
        _status.Text = result.Found > 0
            ? $"{result.Found} games scanned · {result.Added} added · {result.Updated} updated"
            : "No installed Steam games were found.";
        _detail.Text = result.Warnings.Count > 0
            ? string.Join("\n", result.Warnings.Take(3))
            : (result.Found > 0 ? "Your library is up to date. Opening My Games…" : "Tip: check that Steam libraries exist under ~/.local/share/Steam.");
        _icon.Icon = result.Found > 0 ? "check" : "info";
        _icon.InvalidateVisual();
        _detail.InvalidateVisual();
        Shell.ShowToast("Steam scan", result.Added > 0 ? $"{result.Added} new games added to your library." : $"{result.Found} games scanned.", "gamepad");
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(result.Found > 0 ? 1100 : 2400) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            if (Parent == null) return;
            Shell.CloseOverlay(false);
            _onComplete?.Invoke();
        };
        timer.Start();
    }
}
