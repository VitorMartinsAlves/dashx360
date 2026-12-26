using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public sealed partial class MainWindow : Window
{
    private readonly AppDataStore _store = new();
    private AudioEngine _audio = null!;
    private MusicService _music = null!;
    private ControllerService _controller = null!;
    private GameLaunchService _launcher = null!;
    private ImportExportService _io = null!;
    private SteamLibraryScanner _scanner = null!;

    private Canvas _root = null!;
    private Canvas _bgHost = null!;
    private TabBackground _bg = null!;
    private Canvas _metroLayer = null!;
    private Canvas _headerLayer = null!;
    private Canvas _contentHost = null!;
    private Canvas _footerLayer = null!;
    private Canvas _bladesHost = null!;
    private Canvas _overlayHost = null!;
    private Canvas _toastHost = null!;
    private Canvas _bootHost = null!;
    private BladesView? _blades;
    private OverlayBase? _overlay;
    private BootOverlay? _boot;

    private readonly Canvas[] _tabViews = new Canvas[8];
    private readonly FocusGroup[] _tabFocus = new FocusGroup[8];
    private readonly int[] _tabSavedFocus = new int[8];
    private readonly Border[] _tabLabels = new Border[8];
    private readonly TextBlock[] _tabTexts = new TextBlock[8];

    private TextBlock _gamertagText = null!;
    private Border _avatarHost = null!;
    private Canvas _plainHeaderState = null!;
    private StackPanel _statsState = null!;
    private bool _showStats;
    private DateTimeOffset _lastActivity = DateTimeOffset.Now;
    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromMilliseconds(250) };

    private int _tab = 1;
    private int _bladeIndex = 2;
    private bool _inBlades;
    private bool _started;
    private bool _closingDone;
    private bool _revealed;
    private bool _forceWindowed;
    private bool _noBoot;
    private string? _debugOpen;
    private string? _debugDetails;

    private static readonly string[] TabNames = { "bing", "home", "social", "video", "games", "music", "apps", "settings" };

    public MainWindow()
    {
        _store.Load();
        ParseCommandLineOverrides();

        Title = "DashX360";
        Width = 1280;
        Height = 720;
        MinWidth = 960;
        MinHeight = 540;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = Brushes.Black;
        try
        {
            var ico = AppPaths.FindAsset("Assets/Misc/256x256.ico");
            if (ico != null) Icon = new WindowIcon(ico);
        }
        catch { }

        _audio = new AudioEngine(
            () => _store.Settings.PlayUiSounds,
            () => _store.Settings.DashboardVolume,
            () => _store.Settings.MusicVolume,
            () => _store.Settings.DashboardSounds);
        _music = new MusicService(_store, _audio);
        _launcher = new GameLaunchService(_store);
        _io = new ImportExportService(_store);
        _scanner = new SteamLibraryScanner();
        HookLauncherEvents();
        _controller = new ControllerService(OnControllerAction, () => _store.Settings.EnableControllerInput);
        _controller.ConnectionChanged += OnControllerConnectionChanged;
        _music.PlaybackDispatcher = action => Dispatcher.UIThread.Post(() =>
        {
            if (!_closingDone) action();
        });
        _music.StateChanged += () => Dispatcher.UIThread.Post(OnMusicStateChanged);
        _music.TracksChanged += () => Dispatcher.UIThread.Post(OnMusicTracksChanged);

        BuildRoot();
        _clock.Tick += OnClockTick;
        Opened += OnWindowOpened;
        Closing += OnWindowClosing;
        AddHandler(KeyDownEvent, OnWindowKeyDown, RoutingStrategies.Tunnel);
        Deactivated += (_, _) => { if (!_forceWindowed && WindowState == WindowState.FullScreen && _store.Settings.MinimizeOnGameLaunch) { /* keep fullscreen; window manager handles focus */ } };
    }

    private void ParseCommandLineOverrides()
    {
        _forceWindowed = AppPaths.HasSwitch("--windowed") || AppPaths.HasSwitch("-w");
        _noBoot = AppPaths.HasSwitch("--no-boot");
        _debugOpen = AppPaths.GetOption("--open");
        _debugDetails = AppPaths.GetOption("--details");
        var style = AppPaths.GetOption("--style");
        if (!string.IsNullOrWhiteSpace(style))
        {
            _store.Settings.DashboardStyle = style.Equals("Blades", StringComparison.OrdinalIgnoreCase) ? "Blades" : "Metro";
            _store.Settings.DashboardStartup = _store.Settings.DashboardStyle;
            _store.Settings.DashboardSounds = _store.Settings.DashboardStyle;
        }
        var guide = AppPaths.GetOption("--guide");
        if (!string.IsNullOrWhiteSpace(guide)) _store.Settings.XboxGuide = guide.Equals("Blades", StringComparison.OrdinalIgnoreCase) ? "Blades" : "Metro";
        var tab = AppPaths.GetOption("--tab");
        if (!string.IsNullOrWhiteSpace(tab))
        {
            int idx = Array.FindIndex(TabNames, t => string.Equals(t, tab, StringComparison.OrdinalIgnoreCase));
            if (idx >= 0) _tab = idx;
        }
        if (AppPaths.HasSwitch("--mute"))
        {
            _store.Settings.DashboardVolume = 0;
            _store.Settings.MusicVolume = 0;
        }
    }

    private void BuildRoot()
    {
        _root = new Canvas { Width = 1280, Height = 720, ClipToBounds = true, Background = Brushes.Black };

        _bgHost = new Canvas { Width = 1280, Height = 720, ClipToBounds = true };
        _bg = new TabBackground { Width = 1280, Height = 720, DashboardTab = _tab };
        _bgHost.Children.Add(_bg);
        _root.Children.Add(_bgHost);

        _metroLayer = new Canvas { Width = 1280, Height = 720, ClipToBounds = true };
        _root.Children.Add(_metroLayer);

        _headerLayer = new Canvas { Width = 1280, Height = 146, ClipToBounds = false };
        _metroLayer.Children.Add(_headerLayer);

        _contentHost = new Canvas { Width = 1280, Height = 502, ClipToBounds = true };
        Ui.Place(_contentHost, 0, 146);
        _metroLayer.Children.Add(_contentHost);

        _footerLayer = new Canvas { Width = 1280, Height = 72 };
        Ui.Place(_footerLayer, 0, 648);
        _metroLayer.Children.Add(_footerLayer);

        _bladesHost = new Canvas { Width = 1280, Height = 720, IsVisible = false };
        _root.Children.Add(_bladesHost);

        _overlayHost = new Canvas { Width = 1280, Height = 720, IsHitTestVisible = true };
        _root.Children.Add(_overlayHost);

        _toastHost = new Canvas { Width = 1280, Height = 720, IsHitTestVisible = false };
        _root.Children.Add(_toastHost);

        _bootHost = new Canvas { Width = 1280, Height = 720, IsVisible = false };
        _root.Children.Add(_bootHost);

        BuildHeader();
        BuildTabViews();
        BuildFooterBase();

        Content = new Grid
        {
            Background = Brushes.Black,
            Children =
            {
                new Viewbox
                {
                    Stretch = Stretch.Uniform,
                    StretchDirection = StretchDirection.Both,
                    Child = _root,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            }
        };
    }

    private void BuildHeader()
    {
        // Top-right profile chrome (in Metro only)
        _plainHeaderState = new Canvas { Width = 360, Height = 40 };
        Ui.Place(_plainHeaderState, 830, 36);
        _gamertagText = Ui.ShadowTx(_store.Profile.Gamertag, 19, Ui.B("#F2FFFFFF"), FontWeight.Normal, Color.FromArgb(130, 0, 0, 0), 182, TextAlignment.Right);
        Ui.Place(_gamertagText, 0, 2, 180, 30);
        _plainHeaderState.Children.Add(_gamertagText);
        _avatarHost = Ui.Avatar(_store.ResolveGamerPicture(_store.Profile.GamerPicturePath), 31, 0, Ui.B("#FF028D02"), 2);
        Ui.Place(_avatarHost, 318, 2);
        _avatarHost.Cursor = new Cursor(StandardCursorType.Hand);
        _avatarHost.PointerPressed += (_, e) => { if (e.GetCurrentPoint(_avatarHost).Properties.IsLeftButtonPressed) { MarkActivity(); OpenProfileEditor(); e.Handled = true; } };
        _plainHeaderState.Children.Add(_avatarHost);
        _headerLayer.Children.Add(_plainHeaderState);

        _statsState = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Height = 40 };
        Ui.Place(_statsState, 820, 38, 360, 40);
        _statsState.IsVisible = false;
        _headerLayer.Children.Add(_statsState);

        // Tab labels (positions match the original Metro chrome)
        var xs = new[] { 180.0, 274.0, 388.0, 512.0, 634.0, 776.0, 896.0, 994.0 };
        var ws = new[] { 58.0, 78.0, 86.0, 82.0, 94.0, 88.0, 68.0, 128.0 };
        for (int i = 0; i < 8; i++)
        {
            int idx = i;
            var text = new TextBlock
            {
                Text = TabNames[i],
                FontFamily = Ui.Font,
                FontSize = 27,
                FontWeight = FontWeight.Light,
                Foreground = Ui.B("#66FFFFFF"),
                TextAlignment = TextAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(0, -2, 0, 0),
                HorizontalAlignment = HorizontalAlignment.Center,
                RenderTransformOrigin = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
                RenderTransform = new ScaleTransform(1, 1)
            };
            var label = new Border
            {
                Width = ws[i],
                Height = 40,
                Background = Brushes.Transparent,
                Child = text,
                Cursor = new Cursor(StandardCursorType.Hand)
            };
            Ui.Place(label, xs[i], 112);
            label.PointerEntered += (_, _) => { if (_tab != idx && _revealed) text.Foreground = Ui.B("#CCFFFFFF"); };
            label.PointerExited += (_, _) => { if (_tab != idx) text.Foreground = Ui.B("#66FFFFFF"); };
            label.PointerPressed += (_, e) =>
            {
                if (e.GetCurrentPoint(label).Properties.IsLeftButtonPressed)
                {
                    MarkActivity();
                    if (WantsBlades) { ExitBladesToMetro(idx); }
                    else SwitchTab(idx);
                    e.Handled = true;
                }
            };
            _tabLabels[i] = label;
            _tabTexts[i] = text;
            _headerLayer.Children.Add(label);
        }

        // A subtle drop shadow line under header for legibility
        var scrim = new Border
        {
            Width = 1280, Height = 146,
            Background = Ui.VGradient(Color.FromArgb(34, 0, 0, 0), Color.FromArgb(0, 0, 0, 0)),
            IsHitTestVisible = false
        };
        Ui.Place(scrim, 0, 0);
        _headerLayer.Children.Add(scrim);
    }

    private void BuildFooterBase()
    {
        _footerLayer.Children.Clear();
    }

    private void UpdateFooter()
    {
        _footerLayer.Children.Clear();
        if (_inBlades) return;
        var left = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18 };
        Ui.Place(left, 112, 22);
        void Add(string letter, Color c, string label) => left.Children.Add(PromptBadge.Button(letter, c, label, 15.5));

        Add("A", Color.FromRgb(108, 179, 68), "Select");
        Add("B", Color.FromRgb(214, 70, 60), "Back");
        Add("X", Color.FromRgb(79, 139, 224), "Details");
        Add("Y", Color.FromRgb(224, 195, 60), "Search");
        Add("LB", Color.FromRgb(108, 179, 68), "Previous");
        Add("RB", Color.FromRgb(108, 179, 68), "Next");
        _footerLayer.Children.Add(left);

        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, HorizontalAlignment = HorizontalAlignment.Right };
        var guide = Ui.ShadowTx("Guide: Back + Start", 14, Ui.B("#CCFFFFFF"));
        right.Children.Add(guide);
        var pill = new Border
        {
            Background = Ui.B("#33FFFFFF"), CornerRadius = new CornerRadius(11), Padding = new Thickness(10, 3),
            Child = Ui.Tx(WantsBlades ? "BLADES" : "METRO", 11.5, Ui.B("#EEFFFFFF"), FontWeight.SemiBold)
        };
        right.Children.Add(pill);
        Ui.Place(right, 900, 25, 280, 26);
        _footerLayer.Children.Add(right);
    }

    private void MarkActivity()
    {
        _lastActivity = DateTimeOffset.Now;
        if (_showStats)
        {
            _showStats = false;
            _plainHeaderState.IsVisible = true;
            _statsState.IsVisible = false;
        }
    }

    private void OnClockTick(object? sender, EventArgs e)
    {
        if (!_revealed) return;
        if (!_showStats && DateTimeOffset.Now - _lastActivity > TimeSpan.FromSeconds(8) && !_inBlades && _overlay == null && _store.Settings.EnableControllerInput)
        {
            _showStats = true;
            _plainHeaderState.IsVisible = false;
            _statsState.IsVisible = true;
            RebuildStatsState();
        }
        _blades?.Tick();
        if (_overlay is MusicPlayerOverlay mp) mp.Tick();
    }

    private void RebuildStatsState()
    {
        _statsState.Children.Clear();
        int online = _store.Friends.Friends.Count(f => string.Equals(f.Status, "Online", StringComparison.OrdinalIgnoreCase));
        _statsState.Children.Add(Ui.ShadowTx("●", 15, Ui.B("#FF7ED957")));
        _statsState.Children.Add(Ui.ShadowTx($"{online} online", 17, Ui.B("#F0FFFFFF")));
        _statsState.Children.Add(Ui.ShadowTx($"{_store.Friends.Friends.Count} friends", 17, Ui.B("#DDE8E8E8")));
        _statsState.Children.Add(Ui.ShadowTx($"{_store.Profile.Gamerscore:N0} G", 17, Ui.B("#FFFFFFFF"), FontWeight.SemiBold));
    }

    private async void OnWindowOpened(object? sender, EventArgs e)
    {
        if (_started) return;
        _started = true;
        ApplyWindowMode();
        _clock.Start();

        _ = _music.LoadInitialAsync();
        _controller.Start();

        if (WantsBlades)
        {
            _inBlades = true;
            _metroLayer.IsVisible = false;
            _bladesHost.IsVisible = true;
            GetBladesView().SetBlade(_bladeIndex, animate: false);
            UpdateBackground();
        }
        else
        {
            _inBlades = false;
            _bladesHost.IsVisible = false;
            _metroLayer.IsVisible = true;
            ApplyTabChrome(_tab, silent: true);
        }

        if (_noBoot)
        {
            RevealDashboard(playStartup: false);
            ProcessDebugArgs();
        }
        else
        {
            StartBootSequence();
        }
        await Task.CompletedTask;
    }

    private void ApplyWindowMode()
    {
        if (_forceWindowed)
        {
            WindowState = WindowState.Normal;
            return;
        }
        if (_store.Settings.StartFullscreen)
            WindowState = WindowState.FullScreen;
        else
            WindowState = WindowState.Normal;
    }

    public void ToggleFullscreen()
    {
        WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
    }

    private void RevealDashboard(bool playStartup)
    {
        if (_revealed) return;
        _revealed = true;
        _bootHost.IsVisible = false;
        _bootHost.Children.Clear();
        _boot = null;
        if (!WantsBlades)
        {
            _metroLayer.IsVisible = true;
            _contentHost.Opacity = 0;
            _contentHost.RenderTransform = new TranslateTransform(18, 0);
            Anim.Run(420, t =>
            {
                _contentHost.Opacity = t;
                if (_contentHost.RenderTransform is TranslateTransform tr) tr.X = 18 * (1 - t);
            });
        }
        else
        {
            _bladesHost.IsVisible = true;
            _blades?.PlayStartupReveal();
        }
        if (playStartup)
            _audio.Play("startup");
        _lastActivity = DateTimeOffset.Now;
        UpdateFooter();
    }

    private void ProcessDebugArgs()
    {
        if (!string.IsNullOrWhiteSpace(_debugOpen))
        {
            switch (_debugOpen.ToLowerInvariant())
            {
                case "guide": OpenGuide("main"); break;
                case "mygames": case "games": OpenMyGames("all"); break;
                case "music": OpenMusicPlayer(); break;
                case "settings": SwitchTab(7); break;
                case "themes": OpenThemePicker(); break;
                case "profile": OpenProfileEditor(); break;
                case "search": OpenSearch(""); break;
                case "addgame": OpenAddGame(); break;
            }
        }
        if (!string.IsNullOrWhiteSpace(_debugDetails))
        {
            var game = _store.Library.Games.FirstOrDefault(g => g.Title.Contains(_debugDetails, StringComparison.OrdinalIgnoreCase));
            if (game != null) OpenGameDetails(game);
        }
    }

    private void OnWindowClosing(object? sender, WindowClosingEventArgs e)
    {
        if (_closingDone) return;
        if (_store.Settings.ConfirmOnExit && !_exitConfirmed && _revealed && !AppPaths.HasSwitch("--no-confirm"))
        {
            e.Cancel = true;
            RequestExit();
            return;
        }
        _closingDone = true;
        try { _clock.Stop(); } catch { }
        try { _controller.Dispose(); } catch { }
        try { _boot?.Cancel(); } catch { }
        try { _music.Dispose(); } catch { }
        try { _audio.Dispose(); } catch { }
        try { _launcher.Dispose(); } catch { }
        try { _store.SaveAll(); } catch { }
        AppLog.Info("DashX360 closed.");
    }

    // ---------- Background ----------
    public void UpdateBackground()
    {
        _bg.DashboardTab = _tab;
        var theme = _store.SelectedTheme;
        bool custom = !theme.IsBuiltIn;
        string key = TabNames[Math.Clamp(_tab, 0, 7)];
        string themePath = custom ? ThemePathFor(theme, key) : string.Empty;
        _bg.HasCustomTheme = custom && !string.IsNullOrWhiteSpace(themePath);
        _bg.ThemeBackground = themePath;
        _bg.InvalidateVisual();
    }

    private static string ThemePathFor(DashboardTheme theme, string key)
    {
        var p = theme.GetBackgroundPath(key);
        if (!string.IsNullOrWhiteSpace(p)) return p;
        return theme.GetBackgroundPath("home");
    }

    // ---------- Audio / controller helpers ----------
    public void PlaySound(string name) => _audio.Play(name);
    public AppDataStore Store => _store;
    public MusicService Music => _music;
    public AudioEngine Audio => _audio;
    public bool WantsBlades => string.Equals(_store.Settings.DashboardStyle, "Blades", StringComparison.OrdinalIgnoreCase);

    private void OnControllerAction(DashboardAction action)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_closingDone || !IsActive) return;
            MarkActivity();
            DispatchAction(action);
        });
    }

    private void OnControllerConnectionChanged(string name, bool connected)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (!_revealed) return;
            if (connected) ShowToast("Controller connected", name, "controller");
            else ShowToast("Controller disconnected", name + " was removed", "controller");
            if (_overlay is SettingsViewOverlay sv) sv.RefreshData();
        });
    }

    private void OnMusicStateChanged()
    {
        if (_overlay is MusicPlayerOverlay mp) mp.RefreshData();
        else if (_overlay is GuideOverlay guide) guide.RefreshMusic();
        _blades?.Tick();
    }

    private void OnMusicTracksChanged()
    {
        if (_overlay is MusicPlayerOverlay mp) mp.RefreshData();
        else if (_overlay is GuideOverlay guide) guide.RefreshMusic();
    }

    // ---------- Input ----------
    private void OnWindowKeyDown(object? sender, KeyEventArgs e)
    {
        if (!_revealed)
        {
            if (_boot != null && e.Key is Key.Enter or Key.Space or Key.Escape or Key.Back)
            {
                _boot.Skip();
                e.Handled = true;
            }
            return;
        }
        if (_activeOverlay != null && _activeOverlay.HandleKey(e))
        {
            MarkActivity();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.F11)
        {
            ToggleFullscreen();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.F1)
        {
            DispatchAction(DashboardAction.Guide);
            e.Handled = true;
            return;
        }
        // Let text fields receive their own typing and caret movement.
        if (e.Source is TextBox && e.Key != Key.Escape)
        {
            if (e.Key == Key.Enter)
            {
                DispatchAction(DashboardAction.Accept);
                e.Handled = true;
            }
            return;
        }
        DashboardAction action = e.Key switch
        {
            Key.Up or Key.W => DashboardAction.Up,
            Key.Down or Key.S => DashboardAction.Down,
            Key.Left or Key.A => DashboardAction.Left,
            Key.Right or Key.D => DashboardAction.Right,
            Key.Enter or Key.Space => DashboardAction.Accept,
            Key.Escape or Key.Back => DashboardAction.Back,
            Key.X => DashboardAction.Details,
            Key.C => DashboardAction.Secondary,
            Key.Y => DashboardAction.Search,
            Key.Q or Key.PageUp => DashboardAction.PreviousTab,
            Key.E or Key.PageDown => DashboardAction.NextTab,
            Key.G => DashboardAction.Guide,
            _ => DashboardAction.None
        };
        if (action == DashboardAction.None) return;
        e.Handled = true;
        MarkActivity();
        DispatchAction(action);
    }

    private void DispatchAction(DashboardAction action)
    {
        if (!_revealed)
        {
            if (action is DashboardAction.Accept or DashboardAction.Back) _boot?.Skip();
            return;
        }
        if (_activeOverlay != null)
        {
            if (action == DashboardAction.Guide)
            {
                if (_activeOverlay is GuideOverlay) CloseOverlay();
                else { CloseOverlay(); OpenGuide("main"); }
                return;
            }
            if (action == DashboardAction.Back)
            {
                if (_activeOverlay.HandleBack()) return;
                if (_activeOverlay.CloseOnBack) CloseOverlay();
                return;
            }
            _activeOverlay.Handle(action);
            return;
        }

        if (action == DashboardAction.Guide)
        {
            OpenGuide("main");
            return;
        }
        if (action == DashboardAction.Search)
        {
            OpenSearch("");
            return;
        }
        if (action == DashboardAction.PreviousTab || action == DashboardAction.NextTab)
        {
            int d = action == DashboardAction.NextTab ? 1 : -1;
            if (WantsBlades)
            {
                SetBlade((_bladeIndex + d + 5) % 5, playSound: true);
            }
            else
            {
                int next = (_tab + d + 8) % 8;
                SwitchTab(next);
            }
            return;
        }
        if (WantsBlades)
        {
            _blades?.HandleAction(action);
            return;
        }
        if (action == DashboardAction.Back)
        {
            if (_tab != 1) { SwitchTab(1); return; }
            _audio.Play("back");
            return;
        }
        if (action == DashboardAction.Details)
        {
            var cur = _tabFocus[_tab]?.Current;
            if (cur?.DetailsAction != null) { cur.FireDetails(); return; }
        }
        if (action == DashboardAction.Secondary)
        {
            var cur = _tabFocus[_tab]?.Current;
            if (cur?.SecondaryAction != null) { cur.FireSecondary(); return; }
        }
        _tabFocus[_tab]?.MoveOrActivate(action);
    }

    public void SetBlade(int index, bool playSound)
    {
        index = Math.Clamp(index, 0, 4);
        if (playSound && index != _bladeIndex)
            _audio.Play($"tab-switch-{index}");
        _bladeIndex = index;
        _blades?.SetBlade(index, playSound);
    }

    public void ExitBladesToMetro(int tabIndex = -1)
    {
        _store.Settings.DashboardStyle = "Metro";
        _store.SaveSettings();
        _inBlades = false;
        _bladesHost.IsVisible = false;
        _metroLayer.IsVisible = true;
        ApplyTabChrome(_tab, silent: true);
        SwitchTab(tabIndex >= 0 ? tabIndex : 1, silent: true);
        UpdateFooter();
    }

    public void EnterBlades(int blade = 2)
    {
        _store.Settings.DashboardStyle = "Blades";
        _store.SaveSettings();
        _inBlades = true;
        _metroLayer.IsVisible = false;
        _bladesHost.IsVisible = true;
        _bladeIndex = blade;
        var view = GetBladesView();
        view.SetBlade(blade, false);
        view.PlayStartupReveal();
        UpdateBackground();
        UpdateFooter();
    }

    public void SwitchStyle()
    {
        if (WantsBlades) ExitBladesToMetro(7);
        else EnterBlades(2);
    }

    private BladesView GetBladesView()
    {
        if (_blades != null) return _blades;
        _blades = new BladesView(this);
        _bladesHost.Children.Add(_blades);
        return _blades;
    }

    // ---------- File pickers ----------
    public async Task<string?> PickFileAsync(string title, params string[] patterns)
    {
        try
        {
            var types = patterns.Length > 0
                ? new[] { new FilePickerFileType("Supported files") { Patterns = patterns } }
                : null;
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = title,
                AllowMultiple = false,
                FileTypeFilter = types
            });
            return files.Count > 0 ? files[0].TryGetLocalPath() : null;
        }
        catch (Exception ex)
        {
            AppLog.Error("PickFile", ex);
            ShowToast("File picker unavailable", ex.Message, "folder");
            return null;
        }
    }

    public async Task<IReadOnlyList<string>> PickFilesAsync(string title, params string[] patterns)
    {
        try
        {
            var types = patterns.Length > 0
                ? new[] { new FilePickerFileType("Supported files") { Patterns = patterns } }
                : null;
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = title,
                AllowMultiple = true,
                FileTypeFilter = types
            });
            return files.Select(f => f.TryGetLocalPath()).Where(p => !string.IsNullOrWhiteSpace(p)).Select(p => p!).ToList();
        }
        catch (Exception ex)
        {
            AppLog.Error("PickFiles", ex);
            ShowToast("File picker unavailable", ex.Message, "folder");
            return Array.Empty<string>();
        }
    }

    public async Task<string?> PickSaveFileAsync(string title, string suggestedName, params string[] patterns)
    {
        try
        {
            var types = patterns.Length > 0
                ? new[] { new FilePickerFileType("Supported files") { Patterns = patterns } }
                : null;
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = title,
                SuggestedFileName = suggestedName,
                DefaultExtension = patterns.FirstOrDefault()?.Replace("*.", ""),
                FileTypeChoices = types
            });
            return file?.TryGetLocalPath();
        }
        catch (Exception ex)
        {
            AppLog.Error("PickSaveFile", ex);
            ShowToast("File picker unavailable", ex.Message, "folder");
            return null;
        }
    }

    public async Task<string?> PickFolderAsync(string title)
    {
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = title,
                AllowMultiple = false
            });
            return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
        }
        catch (Exception ex)
        {
            AppLog.Error("PickFolder", ex);
            ShowToast("Folder picker unavailable", ex.Message, "folder");
            return null;
        }
    }
}

public static class FocusGroupExtensions
{
    public static void MoveOrActivate(this FocusGroup group, DashboardAction action)
    {
        switch (action)
        {
            case DashboardAction.Up:
            case DashboardAction.Down:
            case DashboardAction.Left:
            case DashboardAction.Right:
                group.Move(action);
                break;
            case DashboardAction.Accept:
                group.Current?.Activate();
                break;
        }
    }
}
