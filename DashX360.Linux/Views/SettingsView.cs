using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public sealed partial class MainWindow
{
    private Canvas BuildSettingsTab(FocusGroup group)
    {
        var c = NewTabCanvas();
        AddTile(group, c, "settings", "console", "Console Settings", 0, 4, 188, 180, () => OpenSettingsSection("console"), icon: "gear", green: true, titleSize: 19, details: () => OpenSettingsSection("console"));
        AddTile(group, c, "settings", "customize", "Customize Tiles", 190, 4, 188, 180, OpenCustomizer, icon: "grid", green: true, titleSize: 19, details: OpenCustomizer);
        AddTile(group, c, "settings", "profile", "Profile", 380, 4, 188, 180, OpenProfileEditor, icon: "person", green: true, titleSize: 19, details: OpenProfileEditor);
        AddTile(group, c, "settings", "themes", "Themes", 570, 4, 188, 180, OpenThemePicker, icon: "photo", green: true, titleSize: 19, details: OpenThemePicker);
        AddTile(group, c, "settings", "games", "Games Setup", 0, 186, 188, 180, () => OpenSettingsSection("games"), icon: "gamepad", green: true, titleSize: 19, details: () => OpenSettingsSection("games"));
        AddTile(group, c, "settings", "audio", "Audio", 190, 186, 188, 180, () => OpenSettingsSection("audio"), icon: "music", green: true, titleSize: 19, details: () => OpenSettingsSection("audio"));
        AddTile(group, c, "settings", "data", "Data Control", 380, 186, 188, 180, () => OpenSettingsSection("data"), icon: "download", green: true, titleSize: 19, details: () => OpenSettingsSection("data"));
        AddTile(group, c, "settings", "power", "Turn Off", 570, 186, 188, 180, RequestExit, icon: "power", green: true, titleSize: 19, details: RequestExit);

        // Profile status card at the right edge of the settings grid.
        var card = OverlayKit.Card(null, 8, 0.46);
        Ui.Place(card, 1004, 46, 196, 356);
        var inner = new Canvas { Width = 196, Height = 356 };
        card.Child = inner;
        var avatarPath = ResolveProfilePicturePath();
        var avatar = Ui.Avatar(avatarPath, 78, 6, Ui.B("#55FFFFFF"), 1.5);
        Ui.Place(avatar, 59, 24);
        inner.Children.Add(avatar);
        var tag = Ui.Tx(Store.Profile.Gamertag, 19, Brushes.White, FontWeight.SemiBold, 178, TextAlignment.Center);
        Ui.Place(tag, 9, 112, 178, 26);
        inner.Children.Add(tag);
        var status = Ui.Tx("● " + (string.IsNullOrWhiteSpace(Store.Profile.OnlineStatus) ? "Online" : Store.Profile.OnlineStatus), 13.5, Ui.B("#FF86E06C"), FontWeight.Medium, 178, TextAlignment.Center);
        Ui.Place(status, 9, 139, 178, 20);
        inner.Children.Add(status);
        var line = new Border { Width = 140, Height = 1, Background = Ui.B("#33FFFFFF") };
        Ui.Place(line, 28, 170);
        inner.Children.Add(line);
        void Stat(string label, string value, double y)
        {
            var l = Ui.Tx(label, 12.5, Ui.B("#A6FFFFFF"), FontWeight.Medium);
            Ui.Place(l, 22, y, 152, 18);
            inner.Children.Add(l);
            var v = Ui.Tx(value, 20, Brushes.White, FontWeight.Light, 152, TextAlignment.Left);
            Ui.Place(v, 22, y + 18, 152, 26);
            inner.Children.Add(v);
        }
        Stat("GAMERSCORE", Store.Profile.Gamerscore.ToString("N0") + " G", 184);
        Stat("GAMES", Store.Library.Games.Count.ToString(), 240);
        Stat("THEME", Store.SelectedTheme.Name, 296);
        c.Children.Add(card);
        return c;
    }
}

public sealed class SettingsViewOverlay : OverlayBase
{
    private static readonly (string key, string title, string sub, string icon)[] Sections =
    {
        ("console", "Console Settings", "Startup, display, controller, and dashboard behavior.", "gear"),
        ("dashboard", "Dashboard", "Themes, tile artwork, customization, and tile color.", "photo"),
        ("games", "Games Setup", "Scan Steam, add games, and choose library behavior.", "gamepad"),
        ("audio", "Audio", "Choose output and music behavior, volumes, and local music.", "music"),
        ("data", "Data Control", "Back up, restore, and manage your dashboard data.", "download"),
        ("about", "About", "System information, storage location, and logs.", "info")
    };

    private static readonly (string name, string hex)[] TileColors =
    {
        ("Xbox Green", "#FF028D02"),
        ("Azure Blue", "#FF0B6FA4"),
        ("Crimson", "#FFB02525"),
        ("Amber", "#FFD9661A"),
        ("Violet", "#FF8F58D6"),
        ("Graphite", "#FF3C4143")
    };

    private string _section;
    private int _contentStart;
    private readonly string _initialSection;

    public override bool CloseOnBack => true;

    public SettingsViewOverlay(MainWindow shell, string section) : base(shell)
    {
        _initialSection = NormalizeSection(section);
        _section = _initialSection;
        Build();
    }

    private static string NormalizeSection(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "console";
        foreach (var sec in Sections)
            if (string.Equals(sec.key, s, StringComparison.OrdinalIgnoreCase)) return sec.key;
        return s.ToLowerInvariant() switch
        {
            "themes" or "customize" or "customization" or "tiles" => "dashboard",
            "steam" or "library" => "games",
            "volume" or "music" => "audio",
            "backup" or "import" or "export" => "data",
            _ => "console"
        };
    }

    public override void OnOpened()
    {
        if (Focus.Items.Count > 0)
        {
            int first = Math.Min(Focus.Items.Count - 1, _contentStart);
            Focus.Focus(first, silent: true);
        }
    }

    private void Build()
    {
        Children.Clear();
        Focus.Clear();
        var sectionInfo = Sections.FirstOrDefault(s => s.key == _section);
        var title = sectionInfo.title ?? "System Settings";
        var sub = sectionInfo.sub ?? "Configure DashX360.";

        OverlayKit.AddBackdrop(this, 0.84, "#0B7A1E", radial: true);
        OverlayKit.AddTopBar(this, "System Settings", sub, kicker: "DashX360 · " + AppDataStore.AppVersion, rightText: _section == "console" ? "Changes save automatically" : null);

        var nav = new ListColumn(Focus, 292, Shell.PlaySound) { Spacing = 6, DesignX = 66 };
        foreach (var sec in Sections)
        {
            bool active = sec.key == _section;
            var key = sec.key;
            var row = nav.AddRow(sec.title, sec.sub, sec.icon, () =>
            {
                if (key == _section) { Focus.Focus(_contentStart, silent: true); return; }
                _section = key;
                Build();
                Focus.Focus(_contentStart, silent: true);
            }, configure: v =>
            {
                if (active) { v.Icon = sec.icon; v.Value = "●"; }
            });
            if (active)
            {
                // Mark the current section with a subtle accent in its normal state.
                if (row.ContentControl is RowVisual rv)
                {
                    rv.Title = sec.title;
                }
            }
        }
        var navScroll = nav.InScroll(292, 520, hiddenBar: true);
        Ui.Place(navScroll, 66, 138);
        Children.Add(navScroll);

        var panel = OverlayKit.Card(null, 10, 0.72);
        Ui.Place(panel, 392, 126, 822, 528);
        Children.Add(panel);

        var content = new ListColumn(Focus, 782, Shell.PlaySound) { Spacing = 6, DesignX = 414 };
        _contentStart = Focus.Items.Count;
        BuildSection(content);

        var sv = content.InScroll(782, 496, hiddenBar: true);
        Ui.Place(sv, 434, 142);
        Children.Add(sv);

        OverlayKit.AddFooter(this, ("A", Color.FromRgb(108, 179, 68), "Select"), ("B", Color.FromRgb(214, 70, 60), "Back"));
    }

    private void Save() => Shell.Store.SaveSettings();

    private void RebuildKeep(int oldIndex)
    {
        int contentOffset = Math.Max(0, oldIndex - _contentStart);
        Build();
        int target = Math.Min(Focus.Items.Count - 1, _contentStart + contentOffset);
        if (target >= 0) Focus.Focus(target, silent: true);
    }

    private TileButton Toggle(ListColumn list, string title, string sub, string icon, bool value, Action<bool> set)
    {
        TileButton? btn = null;
        btn = list.AddRow(title, sub, icon, () =>
        {
            int idx = Focus.Index;
            set(!value);
            Save();
            RebuildKeep(idx);
        }, configure: v => v.ToggleState = value);
        return btn;
    }

    private TileButton Choice(ListColumn list, string title, string sub, string icon, string current, string[] options, Action<string> set)
    {
        return list.AddRow(title, sub, icon, () =>
        {
            int idx = Focus.Index;
            int pos = Array.FindIndex(options, o => string.Equals(o, current, StringComparison.OrdinalIgnoreCase));
            string next = options[(pos + 1 + options.Length) % options.Length];
            set(next);
            Save();
            RebuildKeep(idx);
        }, value: current, chevron: true);
    }

    private TileButton Slider(ListColumn list, string title, string sub, string icon, Func<double> get, Action<double> set)
    {
        double current = Math.Clamp(get(), 0, 1);
        var btn = list.AddRow(title, sub, icon, () => { }, value: $"{Math.Round(current * 100)}%", configure: v => v.Progress = current);
        btn.Activated = () => { };
        btn.ActionInterceptor = action =>
        {
            double delta = action switch
            {
                DashboardAction.Left => -0.05,
                DashboardAction.Right => 0.05,
                DashboardAction.Accept => 0.10,
                _ => 0
            };
            if (delta == 0) return false;
            int idx = Focus.Index;
            double next = get() + delta;
            if (next > 1.0001) next = 0;
            set(Math.Clamp(next, 0, 1));
            Save();
            Shell.PlaySound("settings-box");
            RebuildKeep(idx);
            return true;
        };
        return btn;
    }

    private void AddInfo(ListColumn list, string title, string sub, string icon, string value = "")
    {
        list.AddRow(title, sub, icon, guideSound: false, value: value, configure: v => v.ShowChevron = false);
    }

    private void BuildSection(ListColumn list)
    {
        switch (_section)
        {
            case "console": BuildConsole(list); break;
            case "dashboard": BuildDashboard(list); break;
            case "games": BuildGames(list); break;
            case "audio": BuildAudio(list); break;
            case "data": BuildData(list); break;
            default: BuildAbout(list); break;
        }
    }

    private void BuildConsole(ListColumn list)
    {
        var st = Shell.Store.Settings;
        Choice(list, "Display Aspect Ratio", "Classic 16:9 fills the screen; 21:9 keeps the dashboard shape on ultrawide displays.", "photo",
            st.DisplayResolution, new[] { "16:9", "21:9" }, v => st.DisplayResolution = v);
        Choice(list, "Dashboard Style", "Choose the Metro dashboard or the classic Xbox 360 Blades shell.", "grid",
            st.DashboardStyle, new[] { "Metro", "Blades" }, v =>
            {
                if (string.Equals(v, "Blades", StringComparison.OrdinalIgnoreCase)) Shell.EnterBlades(4);
                else Shell.ExitBladesToMetro(7);
            });
        Choice(list, "Xbox Guide", "Choose the Guide overlay style independently of the dashboard.", "controller",
            st.XboxGuide, new[] { "Metro", "Blades" }, v => st.XboxGuide = v);
        Choice(list, "Dashboard Sounds", "Choose which classic sound set plays during navigation.", "music",
            st.DashboardSounds, new[] { "Metro", "Blades" }, v => st.DashboardSounds = v);
        Choice(list, "Dashboard Startup Video", "Choose which intro plays when DashX360 opens.", "video",
            st.DashboardStartup, new[] { "Metro", "Blades" }, v => st.DashboardStartup = v);
        Toggle(list, "Start Fullscreen", "Open the dashboard in fullscreen mode. Press F11 any time to toggle.", "video", st.StartFullscreen, v =>
        {
            st.StartFullscreen = v;
            Shell.ApplyWindowModeFromSettings();
        });
        Toggle(list, "Play UI Sounds", "Play navigation and selection sounds using the Metro or Blades sound theme.", "music", st.PlayUiSounds, v => st.PlayUiSounds = v);
        Toggle(list, "Enable Controller Input", "Use an Xbox-compatible controller (SDL2 GameController or generic gamepad).", "controller", st.EnableControllerInput, v => st.EnableControllerInput = v);
        Toggle(list, "Launch on Startup", "Start DashX360 automatically when you sign in to your desktop.", "power", st.LaunchOnStartup, v =>
        {
            st.LaunchOnStartup = v;
            st.LaunchOnWindowsStartup = v;
            StartupService.Apply(v);
        });
        Toggle(list, "Minimize on Game Launch", "Hide the dashboard while a selected game is running.", "gamepad", st.MinimizeOnGameLaunch, v => st.MinimizeOnGameLaunch = v);
        Toggle(list, "Enable Fake Loading", "Show the classic Xbox-style loading transition during startup.", "clock", st.EnableFakeLoading, v => st.EnableFakeLoading = v);
        list.AddRow("Save & Apply", "Save settings to disk and apply display and startup options now.", "save", () =>
        {
            Save();
            Shell.ApplyWindowModeFromSettings();
            StartupService.Apply(st.LaunchOnStartup);
            Shell.ShowToast("Settings saved", "Your console settings have been applied.", "check");
        }, chevron: true);
    }

    private void BuildDashboard(ListColumn list)
    {
        var st = Shell.Store.Settings;
        list.AddRow("Choose Theme", $"Current theme: {Shell.Store.SelectedTheme.Name}. Built-in plus bundled and custom themes.", "photo", () =>
        {
            Shell.OpenThemePicker();
        }, value: Shell.Store.SelectedTheme.Name, chevron: true);
        list.AddRow("Create Theme", "Build a custom theme with your own Home, Games, Settings, and Apps backgrounds.", "plus", () =>
        {
            Shell.OpenThemeCreator();
        }, chevron: true);
        list.AddRow("Customize Tiles", "Change dashboard tile images, titles, launch targets, crop, zoom, and offset.", "grid", () =>
        {
            Shell.OpenCustomizer();
        }, chevron: true);
        int colorIndex = Array.FindIndex(TileColors, c => string.Equals(c.hex, st.DashboardTileColor, StringComparison.OrdinalIgnoreCase));
        if (colorIndex < 0) colorIndex = 0;
        list.AddRow("Dashboard Tile Color", "Recolor the signature green dashboard tiles across Home, Games, Music, and Settings.", "photo", () =>
        {
            int idx = Focus.Index;
            colorIndex = (colorIndex + 1) % TileColors.Length;
            st.DashboardTileColor = TileColors[colorIndex].hex;
            Save();
            Shell.ApplyTileAccentColor();
            RebuildKeep(idx);
        }, value: TileColors[colorIndex].name, chevron: true);
        AddInfo(list, "Active Customizations", "Tile overrides save automatically with your settings and backups.", "info", $"{st.DashboardTileCustomizations.Count} tiles");
        list.AddRow("Reset Tile Customizations", "Restore every dashboard tile to its original image, title, and launch behavior.", "close", () =>
        {
            Shell.ShowConfirm("Reset tile customizations", "This restores original artwork, titles and launch targets for all dashboard tiles.", "Reset", () =>
            {
                Shell.Store.Settings.DashboardTileCustomizations.Clear();
                Shell.Store.SaveSettings();
                Shell.RefreshTabContents();
                Shell.ShowToast("Tiles restored", "All dashboard tiles are back to their original look.", "check");
            }, destructive: true);
        }, chevron: true);
    }

    private void BuildGames(ListColumn list)
    {
        var st = Shell.Store.Settings;
        var lib = Shell.Store.Library.Games;
        AddInfo(list, "Library", "Games scanned from Steam plus games you add manually.", "gamepad", $"{lib.Count} games · {lib.Count(g => g.IsSteamGame)} Steam");
        list.AddRow("Add Executable", "Add a native Linux executable, command, or web app to your library.", "plus", () =>
        {
            Shell.OpenAddGame();
        }, chevron: true);
        list.AddRow("Scan Steam Games", "Find installed Steam games in native and Flatpak libraries and fetch artwork.", "download", () =>
        {
            int idx = Focus.Index;
            Shell.StartSteamScan(() => { });
        }, chevron: true);
        list.AddRow("Open My Games", "Browse, launch, pin, favorite, and edit your game library.", "gamepad", () =>
        {
            Shell.OpenMyGames("all");
        }, chevron: true);
        Choice(list, "Add Items To", "Choose where newly added games or apps should appear by default.", "grid",
            st.DefaultAddDestination, new[] { "My Games", "My Apps" }, v => st.DefaultAddDestination = v);
        Choice(list, "Game Cover Fit Mode", "Control how cover art fills game tiles and library cards.", "photo",
            st.GameCoverFitMode, new[] { "Auto", "Fit", "Fill" }, v => st.GameCoverFitMode = v);
        list.AddRow("Steam Setup", "On Linux, Steam libraries are found automatically — including Flatpak and extra library folders. Set an extra Steam library path if yours is in a custom location.", "market", () =>
        {
            _ = PickSteamExtraPath(list);
        }, value: string.IsNullOrWhiteSpace(st.SteamExtraLibraryPath) ? "Automatic" : "Custom path", chevron: true);
    }

    private async Task PickSteamExtraPath(ListColumn list)
    {
        int idx = Focus.Index;
        var folder = await Shell.PickFolderAsync("Choose an extra Steam library folder");
        if (string.IsNullOrWhiteSpace(folder)) return;
        if (Parent == null) return;
        Shell.Store.Settings.SteamExtraLibraryPath = folder;
        Shell.Store.SaveSettings();
        Shell.ShowToast("Steam library added", folder, "folder");
        RebuildKeep(idx);
    }

    private void BuildAudio(ListColumn list)
    {
        var st = Shell.Store.Settings;
        AddInfo(list, "Output Device", "All dashboard and music audio uses the system default PipeWire/PulseAudio output via SDL2.", "music",
            Shell.Audio.AudioAvailable ? "SDL2 · Default" : "System player fallback");
        Slider(list, "Dashboard Volume", "Adjust UI sound volume. Use Left / Right to change by 5%, or A to step up.", "music",
            () => st.DashboardVolume, v => st.DashboardVolume = v);
        Slider(list, "Music Volume", "Adjust music playback volume independently from UI sounds.", "music",
            () => st.MusicVolume, v => st.MusicVolume = v);
        Toggle(list, "Play UI Sounds", "Enable or mute navigation, selection, and Guide sounds.", "music", st.PlayUiSounds, v => st.PlayUiSounds = v);
        list.AddRow("Test Sound", "Play the selection sound to check your current volume.", "play", () =>
        {
            Shell.PlaySound("select");
            Shell.ShowToast("UI sound played", "Dashboard volume is set to " + (int)Math.Round(st.DashboardVolume * 100) + "%.", "music");
        }, chevron: true);
        var folder = string.IsNullOrWhiteSpace(st.MusicFolder)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Music")
            : AppPaths.ExpandHome(st.MusicFolder);
        list.AddRow("Choose Music Folder", "Scan a folder for MP3, FLAC, OGG, WAV, Opus, and M4A files to play in the Music Player.", "folder", () =>
        {
            _ = ChooseMusicFolderAsync();
        }, value: ShortPath(folder), chevron: true);
        list.AddRow("Add Music Files", "Pick one or more audio files and add them to the current playlist.", "plus", () =>
        {
            _ = AddMusicFilesAsync();
        }, chevron: true);
        list.AddRow("Open Music Player", "Open the full-screen player with visualizer and playlist controls.", "music", () =>
        {
            Shell.OpenMusicPlayer();
        }, chevron: true);
        list.AddRow("Browse Music Folder", "Open the active music folder in your file manager.", "folder", () =>
        {
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            if (!LinuxShell.OpenFolder(folder)) Shell.ShowToast("Could not open folder", folder, "folder");
        }, chevron: true);
    }

    private async Task ChooseMusicFolderAsync()
    {
        var folder = await Shell.PickFolderAsync("Choose your music folder");
        if (string.IsNullOrWhiteSpace(folder)) return;
        int count = await Shell.Music.LoadFolderAsync(folder, persist: true);
        if (Parent == null) return;
        Shell.ShowToast(count > 0 ? "Music folder loaded" : "No music found", count > 0 ? $"{count} tracks found in {ShortPath(folder)}." : "No supported audio files were found in that folder.", "music");
        if (Parent != null) { int offset = Math.Max(0, Focus.Index - _contentStart); Build(); Focus.Focus(Math.Min(Focus.Items.Count - 1, _contentStart + offset), silent: true); }
    }

    private async Task AddMusicFilesAsync()
    {
        var files = await Shell.PickFilesAsync("Add music files", "*.mp3", "*.flac", "*.wav", "*.ogg", "*.opus", "*.m4a", "*.aac");
        if (files.Count == 0) return;
        int added = await Shell.Music.AddFilesAsync(files);
        Shell.ShowToast(added > 0 ? "Music added" : "Nothing added", added > 0 ? $"{added} track{(added == 1 ? "" : "s")} added to your playlist." : "Those files could not be added.", "music");
    }

    private void BuildData(ListColumn list)
    {
        list.AddRow("Export Data", "Create a portable JSON backup of your library, profile, settings, and custom themes.", "download", () =>
        {
            _ = ExportAsync();
        }, chevron: true);
        list.AddRow("Import Data", "Restore a backup exported from DashX360 on Windows or Linux.", "folder", () =>
        {
            _ = ImportAsync();
        }, chevron: true);
        AddInfo(list, "Backup Format", "Compatible with Windows DashX360 v1 backups, including profile pictures and theme backgrounds.", "info");
        list.AddRow("Open Data Folder", "Your settings.json, library.json, profile.json, friends.json, Themes, and Logs live here.", "folder", () =>
        {
            if (!LinuxShell.OpenFolder(AppPaths.UserDataFolder)) Shell.ShowToast("Data folder", AppPaths.UserDataFolder, "folder");
        }, value: "Open", chevron: true);
        AddInfo(list, "User Data Folder", AppPaths.UserDataFolder, "folder");
        Toggle(list, "Launch on Startup", "Start DashX360 automatically when signing in (freedesktop autostart entry).", "power", Shell.Store.Settings.LaunchOnStartup, v =>
        {
            Shell.Store.Settings.LaunchOnStartup = v;
            Shell.Store.Settings.LaunchOnWindowsStartup = v;
            StartupService.Apply(v);
        });
    }

    private async Task ExportAsync()
    {
        var name = $"dashx360-backup-{DateTime.Now:yyyyMMdd-HHmm}.json";
        var path = await Shell.PickSaveFileAsync("Export DashX360 backup", name, "*.json");
        if (string.IsNullOrWhiteSpace(path)) return;
        try
        {
            Shell.ImportExport.Export(path);
            Shell.ShowToast("Backup exported", Path.GetFileName(path), "check");
        }
        catch (Exception ex)
        {
            Shell.ShowToast("Export failed", ex.Message, "warning");
        }
    }

    private async Task ImportAsync()
    {
        var path = await Shell.PickFileAsync("Import DashX360 backup", "*.json");
        if (string.IsNullOrWhiteSpace(path)) return;
        if (Parent == null) return;
        Shell.ShowConfirm("Import dashboard data", "This replaces your library, profile picture, settings, and custom themes with the contents of the backup.", "Import", () =>
        {
            var result = Shell.ImportExport.Import(path);
            if (result.Ok)
            {
                Shell.Store.LoadThemes();
                Shell.RefreshTabContents();
                Shell.RefreshHeaderProfile();
                Shell.ApplyImportedSettings();
                Shell.CloseAllOverlays();
                Shell.ShowToast("Data imported", result.Message, "check");
            }
            else
            {
                Shell.ShowToast("Import failed", result.Message, "warning");
            }
        }, destructive: true);
    }

    private void BuildAbout(ListColumn list)
    {
        AddInfo(list, "DashX360 for Linux", "Native Avalonia port of the Windows Xbox 360 Metro & Blades dashboard.", "xbox", "v" + AppDataStore.AppVersion);
        AddInfo(list, "App Folder", AppPaths.AppFolder, "folder");
        AddInfo(list, "User Data Folder", AppPaths.UserDataFolder, "folder");
        AddInfo(list, "Library", "Bundled assets and user files stay readable and editable.", "gamepad", $"{Shell.Store.Library.Games.Count} games · {Shell.Store.Themes.Count} themes");
        AddInfo(list, "Audio", "SDL2 output for UI sounds and streaming music; ffmpeg for decoding.", "music", Shell.Audio.AudioAvailable ? "SDL2 ready" : "Fallback mode");
        AddInfo(list, "Controller", "SDL2 GameController with generic joystick fallback and hotplug.", "controller", Shell.ControllerSummary);
        list.AddRow("Open Logs Folder", "Inspect the application log if something does not behave as expected.", "folder", () =>
        {
            if (!LinuxShell.OpenFolder(AppPaths.LogsFolder)) Shell.ShowToast("Logs", AppPaths.LogFile, "folder");
        }, chevron: true);
        list.AddRow("Open Dashboard Folder", "Open the application folder containing bundled Assets and Data.", "folder", () =>
        {
            if (!LinuxShell.OpenFolder(AppPaths.AppFolder)) Shell.ShowToast("App folder", AppPaths.AppFolder, "folder");
        }, chevron: true);
        list.AddRow("Check for Updates", "This build is packaged for Linux and updates with your package or AppImage.", "check", () =>
        {
            Shell.ShowToast("DashX360 is up to date", $"You are running version {AppDataStore.AppVersion}.", "check");
        }, chevron: true);
    }

    private static string ShortPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "Default";
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrEmpty(home) && path.StartsWith(home, StringComparison.Ordinal))
            return "~" + path[home.Length..];
        return path.Length > 34 ? "…" + path[^32..] : path;
    }
}
