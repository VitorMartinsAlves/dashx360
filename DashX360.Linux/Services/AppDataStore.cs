using DashX360.Linux.Core;
using System.Reflection;

namespace DashX360.Linux.Services;

/// <summary>Loads, normalizes and persists the same JSON files used by the Windows app.</summary>
public sealed class AppDataStore
{
    public AppSettings Settings { get; private set; } = new();
    public Profile Profile { get; private set; } = new();
    public GameLibrary Library { get; private set; } = new();
    public FriendsData Friends { get; private set; } = new();
    public List<DashboardTheme> Themes { get; private set; } = new();

    public string SettingsPath => Path.Combine(AppPaths.UserDataFolder, "settings.json");
    public string ProfilePath => Path.Combine(AppPaths.UserDataFolder, "profile.json");
    public string LibraryPath => Path.Combine(AppPaths.UserDataFolder, "library.json");
    public string FriendsPath => Path.Combine(AppPaths.UserDataFolder, "friends.json");

    public void Load()
    {
        Settings = Jsons.ReadFile<AppSettings>(SettingsPath) ?? new AppSettings();
        NormalizeSettings(Settings);
        if (!File.Exists(SettingsPath)) SaveSettings();

        Profile = Jsons.ReadFile<Profile>(ProfilePath) ?? new Profile();
        if (string.IsNullOrWhiteSpace(Profile.GamerPicturePath)) Profile.GamerPicturePath = "Assets/Profile/profilepicture.jpg";
        if (!string.IsNullOrWhiteSpace(Profile.Gamertag) == false) Profile.Gamertag = "MetroPilot";
        if (!File.Exists(ProfilePath)) SaveProfile();

        var lib = Jsons.ReadFile<GameLibrary>(LibraryPath);
        if (lib == null)
        {
            var seed = AppPaths.FindDataFile("library.seed.json");
            lib = seed != null ? Jsons.ReadFile<GameLibrary>(seed) : null;
            lib ??= new GameLibrary();
            SeedEnrichment.Apply(lib);
            Library = lib;
            SaveLibrary();
        }
        else
        {
            Library = lib;
            SeedEnrichment.Apply(Library);
        }
        Library.Games ??= new();
        Library.LibraryPaths ??= new();
        Library.Games.RemoveAll(g => g == null);

        Friends = Jsons.ReadFile<FriendsData>(FriendsPath) ?? CreateDefaultFriends();
        if (Friends.Friends == null || Friends.Friends.Count == 0) Friends = CreateDefaultFriends();
        if (!File.Exists(FriendsPath)) SaveFriends();

        LoadThemes();
    }

    private static void NormalizeSettings(AppSettings s)
    {
        s.DashboardStyle = Eq(s.DashboardStyle, "Blades") ? "Blades" : "Metro";
        s.XboxGuide = Eq(s.XboxGuide, "Blades") ? "Blades" : "Metro";
        s.DashboardSounds = Eq(s.DashboardSounds, "Blades") ? "Blades" : "Metro";
        s.DashboardStartup = Eq(s.DashboardStartup, "Blades") ? "Blades" : "Metro";
        if (string.IsNullOrWhiteSpace(s.DisplayResolution) || s.DisplayResolution != "21:9") s.DisplayResolution = "16:9";
        if (string.IsNullOrWhiteSpace(s.BingSearchBaseUrl)) s.BingSearchBaseUrl = "https://www.bing.com/search?q=";
        if (string.IsNullOrWhiteSpace(s.ThemeName)) s.ThemeName = DashboardTheme.BuiltInThemeName;
        if (string.IsNullOrWhiteSpace(s.DashboardTileColor)) s.DashboardTileColor = "#FF028D02";
        s.LaunchOnStartup |= s.LaunchOnWindowsStartup;
        s.DashboardVolume = Math.Clamp(s.DashboardVolume, 0, 1);
        s.MusicVolume = Math.Clamp(s.MusicVolume, 0, 1);
        s.DashboardTileCustomizations ??= new();
        if (string.IsNullOrWhiteSpace(s.DefaultAddDestination)) s.DefaultAddDestination = "My Games";
        if (string.IsNullOrWhiteSpace(s.GameCoverFitMode)) s.GameCoverFitMode = "Auto";
        if (string.IsNullOrWhiteSpace(s.AudioOutputDeviceName)) s.AudioOutputDeviceName = "Default";
    }

    private static bool Eq(string? a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static FriendsData CreateDefaultFriends()
    {
        var names = new (string tag, string real, string file, int score, string status, string activity)[]
        {
            ("ZivvoZ", "Vitor", "20002.png", 48210, "Online", "Playing Halo 3"),
            ("MetroPilot", "Alex", "20003.png", 36000, "Online", "In Xbox Guide"),
            ("NovaStriker", "Riley", "20006.png", 28940, "Online", "Playing Forza Horizon"),
            ("RetroBlade", "Sam", "20007.png", 15320, "Away", "Last seen 12m ago"),
            ("PixelWarden", "Jordan", "20008.png", 62750, "Online", "Playing Gears of War"),
            ("EchoRunner", "Casey", "20009.png", 21480, "Offline", "Last seen yesterday"),
            ("TacoTitan", "Morgan", "2000a.png", 33775, "Online", "In a party"),
            ("GlitchWitch", "Taylor", "2000c.png", 44990, "Offline", "Last seen 3d ago")
        };
        var data = new FriendsData();
        for (int i = 0; i < names.Length; i++)
        {
            var n = names[i];
            data.Friends.Add(new FriendProfile
            {
                Gamertag = n.tag,
                RealName = n.real,
                GamerPicturePath = "Assets/Profile/FriendPool/" + n.file,
                Gamerscore = n.score,
                Reputation = "★★★★★",
                Zone = i % 2 == 0 ? "Recreation" : "Pro",
                Status = n.status,
                Country = "United States",
                Activity = n.activity,
                LastSeenUtc = DateTimeOffset.UtcNow.AddMinutes(-i * 17)
            });
        }
        return data;
    }

    public void LoadThemes()
    {
        var list = new List<DashboardTheme>
        {
            new() { Name = DashboardTheme.BuiltInThemeName, IsBuiltIn = true }
        };
        var roots = new List<string>();
        var bundled = AppPaths.FindAsset(Path.Combine("Assets", "Custom Files", "Themes"));
        if (!string.IsNullOrWhiteSpace(bundled) && Directory.Exists(bundled)) roots.Add(bundled);
        if (!roots.Contains(AppPaths.ThemesFolder)) roots.Add(AppPaths.ThemesFolder);

        foreach (var root in roots)
        {
            try
            {
                foreach (var dir in Directory.EnumerateDirectories(root).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
                {
                    var manifest = Jsons.ReadFile<DashboardThemeManifest>(Path.Combine(dir, "theme.json"));
                    if (manifest == null || string.IsNullOrWhiteSpace(manifest.Name)) continue;
                    if (list.Any(t => string.Equals(t.Name, manifest.Name, StringComparison.OrdinalIgnoreCase))) continue;
                    string Resolve(string name) => !string.IsNullOrWhiteSpace(name) && File.Exists(Path.Combine(dir, name)) ? Path.Combine(dir, name) : string.Empty;
                    list.Add(new DashboardTheme
                    {
                        Name = manifest.Name,
                        FolderPath = dir,
                        HomeBackgroundPath = Resolve(manifest.HomeImage),
                        GamesBackgroundPath = Resolve(manifest.GamesImage),
                        SettingsBackgroundPath = Resolve(manifest.SettingsImage),
                        AppsBackgroundPath = Resolve(manifest.AppsImage)
                    });
                }
            }
            catch (Exception ex) { AppLog.Error("LoadThemes", ex); }
        }
        Themes = list;
    }

    public DashboardTheme SelectedTheme => Themes.FirstOrDefault(t => string.Equals(t.Name, Settings.ThemeName, StringComparison.OrdinalIgnoreCase)) ?? Themes[0];

    public string? ResolveGamerPicture(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return AppPaths.FindAsset("Assets/Profile/profilepicture.jpg");
        if (path.StartsWith("data:", StringComparison.OrdinalIgnoreCase)) return null;
        if (Path.IsPathRooted(path) && File.Exists(path)) return path;
        return AppPaths.FindAsset(path);
    }

    public string ResolveGameArt(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return string.Empty;
        var resolved = AppPaths.ResolveGamePath(path);
        return File.Exists(resolved) ? resolved : string.Empty;
    }

    public void SaveSettings() => Jsons.WriteFile(SettingsPath, Settings);
    public void SaveProfile() => Jsons.WriteFile(ProfilePath, Profile);

    internal void SaveAvatar(AvatarEditorResult avatar)
    {
        if (!AvatarEditorHost.IsManifest(avatar.Manifest))
            throw new InvalidDataException("Invalid 360sona avatar.");

        var profile = Profile;
        var previousManifest = profile.AvatarManifest;
        var previousPortrait = profile.AvatarPortrait;
        var previousPicture = profile.GamerPicturePath;
        string? newPicture = null;
        try
        {
            if (avatar.Gamerpic != null)
            {
                var image = AvatarEditorHost.DecodePng(avatar.Gamerpic)
                    ?? throw new InvalidDataException("Invalid gamer picture.");
                newPicture = Path.Combine(AppPaths.ProfilePicturesFolder, $"avatar-{Guid.NewGuid():N}.png");
                File.WriteAllBytes(newPicture, image);
                profile.GamerPicturePath = newPicture;
            }
            profile.AvatarManifest = avatar.Manifest;
            profile.AvatarPortrait = AvatarEditorHost.DecodePng(avatar.Portrait) != null ? avatar.Portrait :
                previousManifest == avatar.Manifest ? previousPortrait : null;
            if (!Jsons.WriteFile(ProfilePath, profile))
                throw new IOException("Could not write the profile.");
        }
        catch
        {
            profile.AvatarManifest = previousManifest;
            profile.AvatarPortrait = previousPortrait;
            profile.GamerPicturePath = previousPicture;
            if (newPicture != null) File.Delete(newPicture);
            throw;
        }
    }
    public void SaveLibrary() => Jsons.WriteFile(LibraryPath, Library);
    public void SaveFriends() => Jsons.WriteFile(FriendsPath, Friends);
    public void SaveAll() { SaveSettings(); SaveProfile(); SaveLibrary(); SaveFriends(); }

    public static string AppVersion =>
        Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0]
        ?? "1.3.1-linux";
}

/// <summary>Gives the bundled demo seed library attractive bundled Steam artwork where it matches.</summary>
public static class SeedEnrichment
{
    private static readonly Dictionary<string, string> SeedArtByTitle = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Halo Reach"] = "976730"
    };

    public static void Apply(GameLibrary library)
    {
        foreach (var game in library.Games)
        {
            if (!string.IsNullOrWhiteSpace(game.CoverArtPath) || !string.IsNullOrWhiteSpace(game.HeaderImagePath)) continue;
            if (SeedArtByTitle.TryGetValue(game.Title ?? string.Empty, out var appId))
            {
                var cover = AppPaths.FindAsset($"Assets/GameArt/Steam/{appId}/cover.jpg");
                var header = AppPaths.FindAsset($"Assets/GameArt/Steam/{appId}/header.jpg");
                var hero = AppPaths.FindAsset($"Assets/GameArt/Steam/{appId}/hero.jpg");
                var logo = AppPaths.FindAsset($"Assets/GameArt/Steam/{appId}/logo.png");
                if (cover != null) game.CoverArtPath = cover;
                if (header != null) game.HeaderImagePath = header;
                if (hero != null) game.BackgroundArtPath = hero;
                if (logo != null) game.LogoImagePath = logo;
                if (string.IsNullOrWhiteSpace(game.StoreDescription))
                    game.StoreDescription = $"{game.Title} — a classic Xbox 360 era favourite, ready to launch from your DashX360 library.";
                int titleHash = (game.Title ?? string.Empty).GetHashCode();
                if (game.ReviewStarRating <= 0) game.ReviewStarRating = 4.5 + (Math.Abs(titleHash % 5) * 0.1);
                if (game.ReviewCount <= 0) game.ReviewCount = 1200 + Math.Abs(titleHash % 9000);
            }
        }
    }
}
