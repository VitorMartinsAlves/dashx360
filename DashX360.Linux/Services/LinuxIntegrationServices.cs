using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;
using DashX360.Linux.Core;

namespace DashX360.Linux.Services;

public static class LinuxShell
{
    public static string? FindExecutable(string name)
    {
        if (name.Contains('/'))
            return File.Exists(name) ? name : null;
        var path = Environment.GetEnvironmentVariable("PATH") ?? "/usr/local/bin:/usr/bin:/bin";
        foreach (var dir in path.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            var c = Path.Combine(dir, name);
            if (File.Exists(c)) return c;
        }
        foreach (var c in new[] { $"/usr/bin/{name}", $"/bin/{name}", $"/usr/local/bin/{name}", Path.Combine(AppPaths.AppFolder, name) })
            if (File.Exists(c)) return c;
        return null;
    }

    public static bool OpenUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url) || !(url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
            return false;
        return StartDetached("/usr/bin/xdg-open", new[] { url }) || StartDetached(FindExecutable("xdg-open") ?? "xdg-open", new[] { url });
    }

    public static bool OpenFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            return StartDetached("xdg-open", new[] { path });
        }
        catch { return false; }
    }

    public static bool StartDetached(string file, IEnumerable<string> args)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = file,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            foreach (var a in args) psi.ArgumentList.Add(a);
            Process.Start(psi);
            return true;
        }
        catch (Exception ex)
        {
            AppLog.Error("StartDetached " + file, ex);
            return false;
        }
    }
}

public static class StartupService
{
    private static string AutostartFile
    {
        get
        {
            var config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            if (string.IsNullOrWhiteSpace(config))
                config = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
            return Path.Combine(config, "autostart", "dashx360.desktop");
        }
    }

    public static bool IsEnabled()
    {
        try { return File.Exists(AutostartFile); } catch { return false; }
    }

    public static void Apply(bool enabled)
    {
        try
        {
            if (!enabled)
            {
                if (File.Exists(AutostartFile)) File.Delete(AutostartFile);
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(AutostartFile)!);
            var appImage = Environment.GetEnvironmentVariable("APPIMAGE");
            var exe = Environment.ProcessPath ?? "DashX360";
            string exec;
            if (!string.IsNullOrWhiteSpace(appImage))
                exec = Quote(appImage);
            else if (Path.GetFileNameWithoutExtension(exe).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
                exec = $"{Quote(exe)} {Quote(Assembly.GetEntryAssembly()?.Location ?? "DashX360.dll")}";
            else
                exec = Quote(exe);
            var content = $"""
[Desktop Entry]
Type=Application
Version=1.0
Name=DashX360
Comment=Xbox 360 Metro & Blades dashboard for Linux
Exec={exec}
Icon=dashx360
Terminal=false
Categories=Game;Emulator;
StartupNotify=false
X-GNOME-Autostart-enabled=true
""";
            File.WriteAllText(AutostartFile, content);
        }
        catch (Exception ex) { AppLog.Error("StartupService", ex); }
    }

    private static string Quote(string value) => "\"" + value.Replace("\"", "\\\"") + "\"";
}

public sealed record SteamScanResult(int Found, int Added, int Updated, int Total, List<string> Warnings);

public sealed class SteamLibraryScanner
{
    private static readonly HttpClient Http = CreateHttp();

    private static HttpClient CreateHttp()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("DashX360-Linux/1.3.1");
        return c;
    }

    private sealed record Manifest(string AppId, string Name, string InstallDir, string LibraryRoot, string? InstallPath, int PlaytimeMinutes);

    public async Task<SteamScanResult> ScanAsync(AppDataStore store, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var warnings = new List<string>();
        var manifests = new Dictionary<string, Manifest>(StringComparer.OrdinalIgnoreCase);
        foreach (var root in FindSteamRoots())
        {
            progress?.Report($"Scanning {Shorten(root)}…");
            foreach (var lib in FindLibraryFolders(root))
            {
                await ScanAcfDirectoryAsync(lib, manifests, warnings, ct);
            }
        }

        // A manually supplied extra library folder is also supported.
        var extra = Environment.GetEnvironmentVariable("DASHX360_STEAM_LIBRARY");
        if (string.IsNullOrWhiteSpace(extra)) extra = store.Settings.SteamExtraLibraryPath;
        if (!string.IsNullOrWhiteSpace(extra) && Directory.Exists(extra))
            await ScanAcfDirectoryAsync(extra, manifests, warnings, ct);

        progress?.Report($"Found {manifests.Count} installed Steam game{(manifests.Count == 1 ? "" : "s")}. Resolving artwork…");
        var existing = store.Library.Games.Where(g => g.IsSteamGame && !string.IsNullOrWhiteSpace(g.SteamAppId))
            .GroupBy(g => g.SteamAppId).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
        int added = 0, updated = 0;
        var sem = new SemaphoreSlim(4);
        var tasks = new List<Task>();
        foreach (var m in manifests.Values)
        {
            ct.ThrowIfCancellationRequested();
            existing.TryGetValue(m.AppId, out var game);
            if (game == null)
            {
                game = new GameMetadata { Title = m.Name, LaunchType = "Steam", SteamAppId = m.AppId, Platform = "PC" };
                store.Library.Games.Add(game);
                existing[m.AppId] = game;
                added++;
            }
            else updated++;
            game.Title = m.Name;
            game.SteamAppId = m.AppId;
            game.InstallPath = m.InstallPath ?? string.Empty;
            game.ExecutablePath = m.InstallPath ?? string.Empty;
            game.LaunchCommand = $"steam -applaunch {m.AppId}";
            if (m.PlaytimeMinutes > 0 && game.Playtime <= TimeSpan.Zero) game.Playtime = TimeSpan.FromMinutes(m.PlaytimeMinutes);
            tasks.Add(ResolveArtworkAsync(game, m, sem, ct));
        }
        try { await Task.WhenAll(tasks); } catch (OperationCanceledException) { throw; } catch (Exception ex) { warnings.Add("Artwork: " + ex.Message); }
        store.SaveLibrary();
        progress?.Report($"Steam scan complete — {manifests.Count} games ({added} new, {updated} updated).");
        return new SteamScanResult(manifests.Count, added, updated, store.Library.Games.Count, warnings);
    }

    private static async Task ScanAcfDirectoryAsync(string libRoot, Dictionary<string, Manifest> manifests,
        List<string> warnings, CancellationToken ct)
    {
        var steamApps = Path.Combine(libRoot, "steamapps");
        if (!Directory.Exists(steamApps)) return;
        foreach (var acf in Directory.EnumerateFiles(steamApps, "appmanifest_*.acf"))
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                var text = await File.ReadAllTextAsync(acf, ct);
                var appId = Match(text, "\"appid\"\\s+\"(\\d+)\"");
                var name = Unescape(Match(text, "\"name\"\\s+\"([^\"]*)\""));
                var installDir = Unescape(Match(text, "\"installdir\"\\s+\"([^\"]*)\""));
                if (string.IsNullOrWhiteSpace(appId) || string.IsNullOrWhiteSpace(name)) continue;
                if (appId == "228980" || name.Contains("Proton", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("Steam Linux Runtime", StringComparison.OrdinalIgnoreCase) ||
                    name.Contains("Steamworks Common", StringComparison.OrdinalIgnoreCase)) continue;
                if (int.TryParse(Match(text, "\"StateFlags\"\\s+\"(\\d+)\""), out int flags) &&
                    (flags & 4) == 0) continue;
                if (string.IsNullOrWhiteSpace(installDir)) continue;
                var installPath = Path.Combine(steamApps, "common", installDir);
                if (!Directory.Exists(installPath)) continue;
                var play = int.TryParse(Match(text, "\"Playtime\"\\s+\"(\\d+)\""), out var minutes) ? minutes : 0;
                manifests[appId] = new Manifest(appId, name, installDir, libRoot, installPath, play);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { warnings.Add(Path.GetFileName(acf) + ": " + ex.Message); }
        }
    }

    private static IEnumerable<string> FindSteamRoots()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var candidates = new[]
        {
            Path.Combine(home, ".local", "share", "Steam"),
            Path.Combine(home, ".steam", "steam"),
            Path.Combine(home, ".steam", "root"),
            Path.Combine(home, ".var", "app", "com.valvesoftware.Steam", ".local", "share", "Steam"),
            Path.Combine(home, ".var", "app", "com.valvesoftware.Steam", "data", "Steam"),
            "/usr/local/share/Steam"
        };
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<string>();
        foreach (var c in candidates)
        {
            try
            {
                if (!Directory.Exists(c)) continue;
                var real = Path.GetFullPath(c);
                if (seen.Add(real)) result.Add(real);
            }
            catch { }
        }
        return result;
    }

    private static IEnumerable<string> FindLibraryFolders(string root)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        bool Add(string p)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(p) || !Directory.Exists(Path.Combine(p, "steamapps"))) return false;
                var full = Path.GetFullPath(p);
                return seen.Add(full);
            }
            catch { return false; }
        }
        if (Add(root)) yield return root;
        var vdfFiles = new[]
        {
            Path.Combine(root, "steamapps", "libraryfolders.vdf"),
            Path.Combine(root, "config", "libraryfolders.vdf")
        };
        foreach (var vdf in vdfFiles)
        {
            if (!File.Exists(vdf)) continue;
            string text;
            try { text = File.ReadAllText(vdf); } catch { continue; }
            foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
            {
                var path = Unescape(m.Groups[1].Value);
                if (Add(path)) yield return Path.GetFullPath(path);
            }
        }
    }

    private static async Task ResolveArtworkAsync(GameMetadata game, Manifest m, SemaphoreSlim sem, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(game.CoverArtPath) && !string.IsNullOrWhiteSpace(game.HeaderImagePath) &&
            File.Exists(game.CoverArtPath) && File.Exists(game.HeaderImagePath)) return;
        await sem.WaitAsync(ct);
        try
        {
            var artDir = Path.Combine(AppPaths.SteamCacheFolder, "Art", m.AppId);
            Directory.CreateDirectory(artDir);
            string? cover = FindExistingArt(m, "cover.jpg", "library_600x900.jpg", "library_600x900_2x.jpg", "library_capsule.jpg");
            string? header = FindExistingArt(m, "header.jpg", "header_2x.jpg", "library_header.jpg", "capsule_616x353.jpg");
            string? hero = FindExistingArt(m, "hero.jpg", "library_hero.jpg", "library_hero_2x.jpg");
            string? logo = FindExistingArt(m, "logo.png", "logo_2x.png");

            if (cover == null) cover = await DownloadArt(artDir, "cover.jpg", new[]
            {
                $"https://shared.cloudflare.steamstatic.com/store_item_assets/steam/apps/{m.AppId}/library_600x900_2x.jpg",
                $"https://shared.cloudflare.steamstatic.com/store_item_assets/steam/apps/{m.AppId}/library_600x900.jpg",
                $"https://cdn.cloudflare.steamstatic.com/steam/apps/{m.AppId}/library_600x900_2x.jpg"
            }, ct);
            if (header == null) header = await DownloadArt(artDir, "header.jpg", new[]
            {
                $"https://shared.cloudflare.steamstatic.com/store_item_assets/steam/apps/{m.AppId}/header.jpg",
                $"https://cdn.cloudflare.steamstatic.com/steam/apps/{m.AppId}/header.jpg"
            }, ct);
            if (hero == null) hero = await DownloadArt(artDir, "hero.jpg", new[]
            {
                $"https://shared.cloudflare.steamstatic.com/store_item_assets/steam/apps/{m.AppId}/library_hero.jpg",
                $"https://cdn.cloudflare.steamstatic.com/steam/apps/{m.AppId}/library_hero.jpg"
            }, ct);
            if (logo == null) logo = await DownloadArt(artDir, "logo.png", new[]
            {
                $"https://shared.cloudflare.steamstatic.com/store_item_assets/steam/apps/{m.AppId}/logo.png",
                $"https://cdn.cloudflare.steamstatic.com/steam/apps/{m.AppId}/logo.png"
            }, ct);

            if (cover != null) game.CoverArtPath = cover;
            if (header != null) { game.HeaderImagePath = header; if (string.IsNullOrWhiteSpace(game.CoverArtPath)) game.CoverArtPath = header; }
            if (hero != null) game.BackgroundArtPath = hero;
            if (logo != null) game.LogoImagePath = logo;
            if (string.IsNullOrWhiteSpace(game.StoreDescription)) game.StoreDescription = "Steam library game. Launch with the Steam client.";
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex) { AppLog.Write("WARN", $"Steam artwork {m.AppId}: {ex.Message}"); }
        finally { sem.Release(); }
    }

    private static string? FindExistingArt(Manifest m, params string[] names)
    {
        var roots = new List<string>();
        var bundle = AppPaths.FindAsset(Path.Combine("Assets", "GameArt", "Steam", m.AppId));
        if (bundle != null) roots.Add(bundle);
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!string.IsNullOrWhiteSpace(m.LibraryRoot))
        {
            roots.Add(Path.Combine(m.LibraryRoot, "appcache", "librarycache", m.AppId));
            roots.Add(Path.Combine(m.LibraryRoot, "steamapps", "common", m.InstallDir));
        }
        roots.Add(Path.Combine(home, ".local", "share", "Steam", "appcache", "librarycache", m.AppId));
        roots.Add(Path.Combine(AppPaths.SteamCacheFolder, "Art", m.AppId));
        foreach (var r in roots)
            foreach (var n in names)
            {
                var p = Path.Combine(r, n);
                if (File.Exists(p) && new FileInfo(p).Length > 64) return p;
            }
        // Loose local cover images inside the install directory.
        if (!string.IsNullOrWhiteSpace(m.InstallPath) && Directory.Exists(m.InstallPath))
        {
            foreach (var n in new[] { "cover.jpg", "cover.png", "header.jpg" })
            {
                var p = Path.Combine(m.InstallPath, n);
                if (File.Exists(p)) return p;
            }
        }
        return null;
    }

    private static async Task<string?> DownloadArt(string dir, string fileName, string[] urls, CancellationToken ct)
    {
        var target = Path.Combine(dir, fileName);
        if (File.Exists(target) && new FileInfo(target).Length > 64) return target;
        foreach (var url in urls)
        {
            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                cts.CancelAfter(TimeSpan.FromSeconds(8));
                using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                if (!resp.IsSuccessStatusCode) continue;
                var bytes = await resp.Content.ReadAsByteArrayAsync(cts.Token);
                if (bytes.Length < 200) continue;
                await File.WriteAllBytesAsync(target, bytes, ct);
                return target;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { }
            catch { }
        }
        return null;
    }

    private static string Match(string text, string pattern)
    {
        var m = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
        return m.Success ? m.Groups[1].Value : string.Empty;
    }

    private static string Unescape(string s) => s.Replace("\\\\", "\\").Replace("\\\"", "\"");

    private static string Shorten(string path)
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        return path.StartsWith(home, StringComparison.Ordinal) ? "~" + path[home.Length..] : path;
    }
}

public sealed class GameLaunchService : IDisposable
{
    private readonly AppDataStore _store;
    public Process? RunningProcess { get; private set; }
    public GameMetadata? RunningGame { get; private set; }
    public event Action<GameMetadata>? GameStarted;
    public event Action<GameMetadata, TimeSpan>? GameExited;

    public GameLaunchService(AppDataStore store) => _store = store;

    public (bool Ok, string Message) Launch(GameMetadata game)
    {
        try
        {
            string file;
            var args = new List<string>();
            var type = (game.LaunchType ?? "Exe").Trim();
            var exe = AppPaths.ExpandHome((game.ExecutablePath ?? string.Empty).Trim());
            if (game.IsSteamGame && !string.IsNullOrWhiteSpace(game.SteamAppId))
            {
                var steam = LinuxShell.FindExecutable("steam");
                if (steam != null)
                {
                    file = steam;
                    args.Add("-applaunch");
                    args.Add(game.SteamAppId);
                }
                else
                {
                    return LaunchUri($"steam://rungameid/{game.SteamAppId}");
                }
            }
            else if (type.Equals("Url", StringComparison.OrdinalIgnoreCase) ||
                     exe.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                     exe.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                     exe.StartsWith("steam://", StringComparison.OrdinalIgnoreCase))
            {
                return LaunchUri(exe);
            }
            else if (!string.IsNullOrWhiteSpace(exe))
            {
                if (Path.GetExtension(exe).Equals(".exe", StringComparison.OrdinalIgnoreCase))
                    return (false, "Choose a Linux executable or configure a Steam game.");
                if (exe.StartsWith("~/", StringComparison.Ordinal)) exe = AppPaths.ExpandHome(exe);
                if (!Path.IsPathRooted(exe))
                {
                    var found = LinuxShell.FindExecutable(exe);
                    if (found != null) exe = found;
                }
                if (!File.Exists(exe))
                    return (false, $"Executable not found: {exe}");
                file = exe;
                if (!string.IsNullOrWhiteSpace(game.Arguments))
                {
                    // Split arguments while honoring simple quotes.
                    args.AddRange(SplitArguments(game.Arguments));
                }
            }
            else if (!string.IsNullOrWhiteSpace(game.LaunchCommand))
            {
                file = "/bin/sh";
                args.Add("-c");
                args.Add(game.LaunchCommand);
            }
            else
                return (false, "This game has no executable or launch command configured.");

            var workDir = game.WorkingDirectory;
            if (string.IsNullOrWhiteSpace(workDir) && !string.IsNullOrWhiteSpace(game.InstallPath) && Directory.Exists(game.InstallPath))
                workDir = game.InstallPath;
            if (string.IsNullOrWhiteSpace(workDir) && File.Exists(exe)) workDir = Path.GetDirectoryName(exe);
            if (string.IsNullOrWhiteSpace(workDir) || !Directory.Exists(workDir))
                workDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            var psi = new ProcessStartInfo
            {
                FileName = file,
                WorkingDirectory = workDir,
                UseShellExecute = false
            };
            foreach (var a in args) psi.ArgumentList.Add(a);
            var proc = Process.Start(psi);
            game.LastPlayed = DateTimeOffset.Now;
            _store.SaveLibrary();
            if (IsSteamLaunch(game))
            {
                GameStarted?.Invoke(game);
                return (true, $"Launching {game.Title} on Steam…");
            }
            if (proc != null)
            {
                RunningProcess = proc;
                RunningGame = game;
                var start = DateTimeOffset.Now;
                proc.Exited += (_, _) =>
                {
                    var elapsed = DateTimeOffset.Now - start;
                    if (elapsed > TimeSpan.FromSeconds(3)) game.Playtime += elapsed;
                    try { _store.SaveLibrary(); } catch { }
                    GameExited?.Invoke(game, elapsed);
                    proc.Dispose();
                };
                GameStarted?.Invoke(game);
                proc.EnableRaisingEvents = true;
                return (true, $"Launching {game.Title}…");
            }
            GameStarted?.Invoke(game);
            return (true, $"Launching {game.Title}…");
        }
        catch (Exception ex)
        {
            AppLog.Error("Launch " + game.Title, ex);
            return (false, $"Could not launch {game.Title}: {ex.Message}");
        }
    }

    private static bool IsSteamLaunch(GameMetadata g) => g.IsSteamGame && !string.IsNullOrWhiteSpace(g.SteamAppId);

    private (bool Ok, string Message) LaunchUri(string uri)
    {
        var ok = LinuxShell.OpenUrl(uri);
        if (ok) return (true, "Opening " + uri);
        // Steam protocol URIs are allowed through xdg-open.
        if (uri.StartsWith("steam://", StringComparison.OrdinalIgnoreCase) &&
            LinuxShell.StartDetached("xdg-open", new[] { uri })) return (true, "Opening Steam…");
        return (false, "Could not open " + uri);
    }

    public static List<string> SplitArguments(string input)
    {
        var list = new List<string>();
        var current = new System.Text.StringBuilder();
        char quote = '\0';
        bool any = false;
        foreach (var ch in input)
        {
            if (quote != '\0')
            {
                if (ch == quote) quote = '\0';
                else current.Append(ch);
            }
            else if (ch == '"' || ch == '\'') { quote = ch; any = true; }
            else if (char.IsWhiteSpace(ch))
            {
                if (current.Length > 0 || any) { list.Add(current.ToString()); current.Clear(); any = false; }
            }
            else current.Append(ch);
        }
        if (current.Length > 0 || any) list.Add(current.ToString());
        return list;
    }

    public void Dispose()
    {
        try { if (RunningProcess != null && !RunningProcess.HasExited) RunningProcess.Dispose(); } catch { }
    }
}

public sealed class ImportExportService
{
    private readonly AppDataStore _store;
    public ImportExportService(AppDataStore store) => _store = store;

    public string Export(string path)
    {
        var backup = new DashboardBackup
        {
            ExportedAt = DateTimeOffset.Now,
            Library = _store.Library,
            Settings = new DashboardBackupSettings
            {
                StartFullscreen = _store.Settings.StartFullscreen,
                PlayUiSounds = _store.Settings.PlayUiSounds,
                EnableControllerInput = _store.Settings.EnableControllerInput,
                LaunchOnWindowsStartup = _store.Settings.LaunchOnStartup,
                LaunchOnStartup = _store.Settings.LaunchOnStartup,
                MinimizeOnGameLaunch = _store.Settings.MinimizeOnGameLaunch,
                EnableFakeLoading = _store.Settings.EnableFakeLoading,
                ThemeName = _store.Settings.ThemeName,
                BingSearchBaseUrl = _store.Settings.BingSearchBaseUrl,
                DisplayResolution = _store.Settings.DisplayResolution,
                DashboardStyle = _store.Settings.DashboardStyle,
                XboxGuide = _store.Settings.XboxGuide,
                DashboardSounds = _store.Settings.DashboardSounds,
                DashboardStartup = _store.Settings.DashboardStartup,
                OpenTrayGameId = _store.Settings.OpenTrayGameId,
                GameCoverFitMode = _store.Settings.GameCoverFitMode,
                DefaultAddDestination = _store.Settings.DefaultAddDestination,
                AudioOutputDeviceName = _store.Settings.AudioOutputDeviceName,
                DashboardTileColor = _store.Settings.DashboardTileColor,
                DashboardVolume = _store.Settings.DashboardVolume,
                MusicVolume = _store.Settings.MusicVolume,
                DashboardTileCustomizations = _store.Settings.DashboardTileCustomizations
            },
            Profile = new DashboardBackupProfile
            {
                Gamertag = _store.Profile.Gamertag,
                Name = _store.Profile.Name,
                AvatarManifest = _store.Profile.AvatarManifest,
                AvatarPortrait = _store.Profile.AvatarPortrait,
                GamerPicturePath = _store.Profile.GamerPicturePath,
                Gamerscore = _store.Profile.Gamerscore,
                OnlineStatus = _store.Profile.OnlineStatus,
                Motto = _store.Profile.Motto,
                Location = _store.Profile.Location,
                Description = _store.Profile.Description
            }
        };
        var pic = _store.ResolveGamerPicture(_store.Profile.GamerPicturePath);
        if (pic != null && File.Exists(pic) && new FileInfo(pic).Length < 2_000_000)
        {
            backup.Profile.GamerPictureFileName = Path.GetFileName(pic);
            backup.Profile.GamerPictureBase64 = Convert.ToBase64String(File.ReadAllBytes(pic));
        }
        foreach (var theme in _store.Themes.Where(t => !t.IsBuiltIn))
        {
            var bt = new DashboardBackupTheme
            {
                Name = theme.Name,
                FolderName = Path.GetFileName(theme.FolderPath),
                HomeImageFileName = Path.GetFileName(theme.HomeBackgroundPath),
                GamesImageFileName = Path.GetFileName(theme.GamesBackgroundPath),
                SettingsImageFileName = Path.GetFileName(theme.SettingsBackgroundPath),
                AppsImageFileName = Path.GetFileName(theme.AppsBackgroundPath)
            };
            string B64(string p) => !string.IsNullOrEmpty(p) && File.Exists(p) && new FileInfo(p).Length < 4_000_000 ? Convert.ToBase64String(File.ReadAllBytes(p)) : "";
            bt.HomeImageBase64 = B64(theme.HomeBackgroundPath);
            bt.GamesImageBase64 = B64(theme.GamesBackgroundPath);
            bt.SettingsImageBase64 = B64(theme.SettingsBackgroundPath);
            bt.AppsImageBase64 = B64(theme.AppsBackgroundPath);
            backup.CustomThemes.Add(bt);
        }
        if (!Jsons.WriteFile(path, backup)) throw new IOException($"Could not write backup: {path}");
        return path;
    }

    public (bool Ok, string Message) Import(string path)
    {
        var backup = Jsons.ReadFile<DashboardBackup>(path);
        if (backup == null) return (false, "That file is not a readable DashX360 backup.");
        if (backup.Library?.Games != null)
        {
            // Keep valid entries and assign ids where necessary.
            backup.Library.Games.RemoveAll(g => g == null);
            foreach (var g in backup.Library.Games)
            {
                if (string.IsNullOrWhiteSpace(g.Id)) g.Id = Guid.NewGuid().ToString("N");
                if (string.IsNullOrWhiteSpace(g.Title)) g.Title = "Untitled";
            }
            _store.Library.Games = backup.Library.Games;
            _store.Library.LibraryPaths = backup.Library.LibraryPaths ?? new();
            _store.SaveLibrary();
        }
        var s = _store.Settings;
        var bs = backup.Settings;
        if (bs != null)
        {
            s.StartFullscreen = bs.StartFullscreen;
            s.PlayUiSounds = bs.PlayUiSounds;
            s.EnableControllerInput = bs.EnableControllerInput;
            s.LaunchOnStartup = bs.LaunchOnStartup || bs.LaunchOnWindowsStartup;
            StartupService.Apply(s.LaunchOnStartup);
            s.MinimizeOnGameLaunch = bs.MinimizeOnGameLaunch;
            s.EnableFakeLoading = bs.EnableFakeLoading;
            if (!string.IsNullOrWhiteSpace(bs.ThemeName)) s.ThemeName = bs.ThemeName;
            if (!string.IsNullOrWhiteSpace(bs.BingSearchBaseUrl)) s.BingSearchBaseUrl = bs.BingSearchBaseUrl;
            if (!string.IsNullOrWhiteSpace(bs.DisplayResolution)) s.DisplayResolution = bs.DisplayResolution;
            if (!string.IsNullOrWhiteSpace(bs.DashboardStyle)) s.DashboardStyle = bs.DashboardStyle;
            if (!string.IsNullOrWhiteSpace(bs.XboxGuide)) s.XboxGuide = bs.XboxGuide;
            if (!string.IsNullOrWhiteSpace(bs.DashboardSounds)) s.DashboardSounds = bs.DashboardSounds;
            if (!string.IsNullOrWhiteSpace(bs.DashboardStartup)) s.DashboardStartup = bs.DashboardStartup;
            s.OpenTrayGameId = bs.OpenTrayGameId ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(bs.GameCoverFitMode)) s.GameCoverFitMode = bs.GameCoverFitMode;
            if (!string.IsNullOrWhiteSpace(bs.DefaultAddDestination)) s.DefaultAddDestination = bs.DefaultAddDestination;
            if (!string.IsNullOrWhiteSpace(bs.DashboardTileColor)) s.DashboardTileColor = bs.DashboardTileColor;
            s.DashboardVolume = Math.Clamp(bs.DashboardVolume, 0, 1);
            s.MusicVolume = Math.Clamp(bs.MusicVolume, 0, 1);
            if (bs.DashboardTileCustomizations != null) s.DashboardTileCustomizations = bs.DashboardTileCustomizations;
            _store.SaveSettings();
        }
        var bp = backup.Profile;
        if (bp != null)
        {
            var p = _store.Profile;
            if (!string.IsNullOrWhiteSpace(bp.Gamertag)) p.Gamertag = bp.Gamertag;
            p.Name = bp.Name ?? p.Name;
            p.Gamerscore = bp.Gamerscore;
            p.OnlineStatus = bp.OnlineStatus ?? p.OnlineStatus;
            p.Motto = bp.Motto ?? p.Motto;
            p.Location = bp.Location ?? p.Location;
            p.Description = bp.Description ?? p.Description;
            if (AvatarEditorHost.IsManifest(bp.AvatarManifest))
            {
                p.AvatarManifest = bp.AvatarManifest;
                p.AvatarPortrait = AvatarEditorHost.DecodePng(bp.AvatarPortrait) != null ? bp.AvatarPortrait : null;
            }
            if (!string.IsNullOrWhiteSpace(bp.GamerPictureBase64))
            {
                try
                {
                    var ext = Path.GetExtension(bp.GamerPictureFileName);
                    if (string.IsNullOrWhiteSpace(ext)) ext = ".png";
                    var target = Path.Combine(AppPaths.ProfilePicturesFolder, "imported-" + DateTime.Now.Ticks + ext);
                    File.WriteAllBytes(target, Convert.FromBase64String(bp.GamerPictureBase64));
                    p.GamerPicturePath = target;
                }
                catch { }
            }
            else if (!string.IsNullOrWhiteSpace(bp.GamerPicturePath)) p.GamerPicturePath = bp.GamerPicturePath;
            _store.SaveProfile();
        }
        if (backup.CustomThemes != null)
        {
            foreach (var t in backup.CustomThemes)
            {
                if (string.IsNullOrWhiteSpace(t.Name)) continue;
                string directoryName = Sanitize(t.Name);
                if (directoryName is "." or "..") continue;
                try
                {
                    var folder = Path.Combine(AppPaths.ThemesFolder, directoryName);
                    Directory.CreateDirectory(folder);
                    void Write(string b64, string name)
                    {
                        if (!string.IsNullOrWhiteSpace(b64) && !string.IsNullOrWhiteSpace(name))
                            File.WriteAllBytes(Path.Combine(folder, Path.GetFileName(name)), Convert.FromBase64String(b64));
                    }
                    Write(t.HomeImageBase64, t.HomeImageFileName);
                    Write(t.GamesImageBase64, t.GamesImageFileName);
                    Write(t.SettingsImageBase64, t.SettingsImageFileName);
                    Write(t.AppsImageBase64, t.AppsImageFileName);
                    Jsons.WriteFile(Path.Combine(folder, "theme.json"), new DashboardThemeManifest
                    {
                        Name = t.Name,
                        HomeImage = string.IsNullOrWhiteSpace(t.HomeImageFileName) ? "home.png" : t.HomeImageFileName,
                        GamesImage = string.IsNullOrWhiteSpace(t.GamesImageFileName) ? "games.png" : t.GamesImageFileName,
                        SettingsImage = string.IsNullOrWhiteSpace(t.SettingsImageFileName) ? "settings.png" : t.SettingsImageFileName,
                        AppsImage = string.IsNullOrWhiteSpace(t.AppsImageFileName) ? "apps.png" : t.AppsImageFileName
                    });
                }
                catch (Exception ex) { AppLog.Error("Import theme", ex); }
            }
            _store.LoadThemes();
        }
        return (true, $"Imported {_store.Library.Games.Count} games and profile “{_store.Profile.Gamertag}”.");
    }

    private static string Sanitize(string name)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        return name.Replace(' ', '_');
    }
}
