using System.Text.Json.Serialization;

namespace DashX360.Linux.Core;

// These models intentionally mirror the Windows DashX360 JSON schema so existing
// user data, backups, library files and custom themes import cleanly.

public sealed class GameMetadata
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Title { get; set; } = string.Empty;
    public string LaunchType { get; set; } = "Exe";
    public string ExecutablePath { get; set; } = string.Empty;
    public string SteamAppId { get; set; } = string.Empty;
    public string InstallPath { get; set; } = string.Empty;
    public string LaunchCommand { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
    public string WorkingDirectory { get; set; } = string.Empty;
    public string CoverArtPath { get; set; } = string.Empty;
    public string HeaderImagePath { get; set; } = string.Empty;
    public string StoreScreenshotPath { get; set; } = string.Empty;
    public string BackgroundArtPath { get; set; } = string.Empty;
    public string LogoImagePath { get; set; } = string.Empty;
    public double CoverZoom { get; set; } = 1.0;
    public double CoverOffsetX { get; set; }
    public double CoverOffsetY { get; set; }
    public string Genre { get; set; } = string.Empty;
    public string Rating { get; set; } = string.Empty;
    public string MultiplayerInfo { get; set; } = string.Empty;
    public string CoOpInfo { get; set; } = string.Empty;
    public string StoreDescription { get; set; } = string.Empty;
    public double ReviewStarRating { get; set; }
    public int ReviewCount { get; set; }
    public string Platform { get; set; } = "PC";
    public bool IsFavorite { get; set; }
    public DateTimeOffset? LastPlayed { get; set; }
    public TimeSpan Playtime { get; set; }

    [JsonIgnore] public bool IsSteamGame => string.Equals(LaunchType, "Steam", StringComparison.OrdinalIgnoreCase);
    [JsonIgnore] public bool IsManualGame => !IsSteamGame;
    [JsonIgnore] public string DisplaySource => IsSteamGame ? "Steam" : "Manual";
}

public sealed class GameLibrary
{
    public List<GameMetadata> Games { get; set; } = new();
    public List<string> LibraryPaths { get; set; } = new();
}

public sealed class Profile
{
    public string? AvatarManifest { get; set; }
    public string? AvatarPortrait { get; set; }
    public string Gamertag { get; set; } = "MetroPilot";
    public string Name { get; set; } = "(No name)";
    public string GamerPicturePath { get; set; } = "Assets/Profile/profilepicture.jpg";
    public int Gamerscore { get; set; } = 36000;
    public string OnlineStatus { get; set; } = "Online";
    public string Motto { get; set; } = "(No motto)";
    public string Location { get; set; } = "United States";
    public string Description { get; set; } = "(No bio)";
}

public enum SocialIntegrationMode { LocalOnly, Discord, Steam, Hybrid }
public enum DiscordConnectionState { NotConnected, Connecting, Connected, Failed, NotImplemented, SessionExpired }

public sealed class AppSettings
{
    public bool StartFullscreen { get; set; } = true;
    public bool PlayUiSounds { get; set; } = true;
    public bool EnableControllerInput { get; set; } = true;
    public bool LaunchOnWindowsStartup { get; set; }
    public bool MinimizeOnGameLaunch { get; set; } = true;
    public bool EnableFakeLoading { get; set; } = true;
    public string ThemeName { get; set; } = "Xbox 360";
    public string BingSearchBaseUrl { get; set; } = "https://www.bing.com/search?q=";
    public string DisplayResolution { get; set; } = "16:9";
    public string DashboardStyle { get; set; } = "Metro";
    public string XboxGuide { get; set; } = "Metro";
    public string DashboardSounds { get; set; } = "Metro";
    public string DashboardStartup { get; set; } = "Metro";
    public string OpenTrayGameId { get; set; } = string.Empty;
    public string GameCoverFitMode { get; set; } = "Auto";
    public string DefaultAddDestination { get; set; } = "My Games";
    public string AudioOutputDeviceName { get; set; } = "Default";
    public double DashboardVolume { get; set; } = 1.0;
    public string SpotifyClientId { get; set; } = string.Empty;
    public string SpotifyAccessTokenEncrypted { get; set; } = string.Empty;
    public string SpotifyRefreshTokenEncrypted { get; set; } = string.Empty;
    public string SpotifyTokenExpiresAtUtc { get; set; } = string.Empty;
    public string SpotifyDisplayName { get; set; } = string.Empty;
    public string DashboardTileColor { get; set; } = "#FF028D02";
    public Dictionary<string, DashboardTileCustomization> DashboardTileCustomizations { get; set; } = new();
    public SocialIntegrationMode SocialIntegrationMode { get; set; }
    public DiscordConnectionState DiscordConnectionState { get; set; }
    public bool DiscordConnected
    {
        get => DiscordConnectionState == DiscordConnectionState.Connected;
        set => DiscordConnectionState = value ? DiscordConnectionState.Connected : DiscordConnectionState.NotConnected;
    }
    public string DiscordUserId { get; set; } = string.Empty;
    public string DiscordDisplayName { get; set; } = string.Empty;
    public string DiscordAvatarPathOrUrl { get; set; } = string.Empty;
    public string DiscordAccessTokenEncrypted { get; set; } = string.Empty;
    public string DiscordGrantedScopes { get; set; } = string.Empty;
    public string DiscordTokenType { get; set; } = string.Empty;

    // Linux-specific additions. Naming keeps old settings files working.
    public bool LaunchOnStartup { get; set; }
    public double MusicVolume { get; set; } = 0.8;
    public bool ShowPerformanceOverlay { get; set; }
    public bool ConfirmOnExit { get; set; } = true;
    public string MusicFolder { get; set; } = string.Empty;
    public string SteamExtraLibraryPath { get; set; } = string.Empty;
}

public sealed class DashboardTileCustomization
{
    public string ImagePath { get; set; } = string.Empty;
    public string TitleOverride { get; set; } = string.Empty;
    public string SecondaryTitleOverride { get; set; } = string.Empty;
    public string LaunchExecutablePath { get; set; } = string.Empty;
    public string LaunchWebAddress { get; set; } = string.Empty;
    public double Zoom { get; set; } = 1.0;
    public double OffsetX { get; set; }
    public double OffsetY { get; set; }
}

public sealed class FriendProfile
{
    public string Gamertag { get; set; } = string.Empty;
    public string RealName { get; set; } = string.Empty;
    public string GamerPicturePath { get; set; } = string.Empty;
    public int Gamerscore { get; set; }
    public string Reputation { get; set; } = "★★★★★";
    public string Zone { get; set; } = "Recreation";
    public string Status { get; set; } = "Offline";
    public string Country { get; set; } = "Offline";
    public string DashX360Id { get; set; } = string.Empty;
    public string DashX360FriendCode { get; set; } = string.Empty;
    public string DiscordUserId { get; set; } = string.Empty;
    public DateTimeOffset LastSeenUtc { get; set; }
    public string Activity { get; set; } = string.Empty;
}

public sealed class FriendsData
{
    public List<FriendProfile> Friends { get; set; } = new();
}

public sealed class DashboardTheme
{
    public const string BuiltInThemeName = "Xbox 360";
    public string Name { get; set; } = BuiltInThemeName;
    public string FolderPath { get; set; } = string.Empty;
    public string HomeBackgroundPath { get; set; } = string.Empty;
    public string GamesBackgroundPath { get; set; } = string.Empty;
    public string SettingsBackgroundPath { get; set; } = string.Empty;
    public string AppsBackgroundPath { get; set; } = string.Empty;
    public bool IsBuiltIn { get; set; }

    public string GetBackgroundPath(string sectionKey) => sectionKey switch
    {
        "home" => HomeBackgroundPath,
        "games" => GamesBackgroundPath,
        "settings" => SettingsBackgroundPath,
        "apps" => AppsBackgroundPath,
        _ => string.Empty
    };
}

public sealed class DashboardThemeManifest
{
    public string Name { get; set; } = string.Empty;
    public string HomeImage { get; set; } = "home.png";
    public string GamesImage { get; set; } = "games.png";
    public string SettingsImage { get; set; } = "settings.png";
    public string AppsImage { get; set; } = "apps.png";
}

public sealed class DashboardBackupSettings
{
    public bool StartFullscreen { get; set; }
    public bool PlayUiSounds { get; set; }
    public bool EnableControllerInput { get; set; }
    public bool LaunchOnWindowsStartup { get; set; }
    public bool MinimizeOnGameLaunch { get; set; } = true;
    public bool EnableFakeLoading { get; set; } = true;
    public string ThemeName { get; set; } = string.Empty;
    public string BingSearchBaseUrl { get; set; } = string.Empty;
    public string DisplayResolution { get; set; } = "16:9";
    public string DashboardStyle { get; set; } = "Metro";
    public string XboxGuide { get; set; } = "Metro";
    public string DashboardSounds { get; set; } = "Metro";
    public string DashboardStartup { get; set; } = "Metro";
    public string OpenTrayGameId { get; set; } = string.Empty;
    public string GameCoverFitMode { get; set; } = "Auto";
    public string DefaultAddDestination { get; set; } = "My Games";
    public string AudioOutputDeviceName { get; set; } = "Default";
    public string DashboardTileColor { get; set; } = "#FF028D02";
    public double DashboardVolume { get; set; } = 1.0;
    public double MusicVolume { get; set; } = 0.8;
    public bool LaunchOnStartup { get; set; }
    public Dictionary<string, DashboardTileCustomization> DashboardTileCustomizations { get; set; } = new();
    public List<DashboardBackupTileImage> DashboardTileImages { get; set; } = new();
}

public sealed class DashboardBackupTileImage
{
    public string TileKey { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ImageBase64 { get; set; } = string.Empty;
}

public sealed class DashboardBackupProfile
{
    public string? AvatarManifest { get; set; }
    public string? AvatarPortrait { get; set; }
    public string Gamertag { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string GamerPicturePath { get; set; } = string.Empty;
    public int Gamerscore { get; set; }
    public string OnlineStatus { get; set; } = string.Empty;
    public string Motto { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string GamerPictureFileName { get; set; } = string.Empty;
    public string GamerPictureBase64 { get; set; } = string.Empty;
}

public sealed class DashboardBackupTheme
{
    public string Name { get; set; } = string.Empty;
    public string FolderName { get; set; } = string.Empty;
    public string HomeImageFileName { get; set; } = "home.png";
    public string HomeImageBase64 { get; set; } = string.Empty;
    public string GamesImageFileName { get; set; } = "games.png";
    public string GamesImageBase64 { get; set; } = string.Empty;
    public string SettingsImageFileName { get; set; } = "settings.png";
    public string SettingsImageBase64 { get; set; } = string.Empty;
    public string AppsImageFileName { get; set; } = "apps.png";
    public string AppsImageBase64 { get; set; } = string.Empty;
}

public sealed class DashboardBackup
{
    public string ExportVersion { get; set; } = "1";
    public string AppVersion { get; set; } = "1.3.1-linux";
    public DateTimeOffset ExportedAt { get; set; } = DateTimeOffset.Now;
    public DashboardBackupSettings Settings { get; set; } = new();
    public DashboardBackupProfile Profile { get; set; } = new();
    public GameLibrary Library { get; set; } = new();
    public List<DashboardBackupTheme> CustomThemes { get; set; } = new();
}

public sealed class MusicTrack
{
    public string FilePath { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;
    public string CoverPath { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public string Source { get; set; } = "Local";
}

public enum DashboardAction
{
    None,
    Up,
    Down,
    Left,
    Right,
    Accept,
    Back,
    Details,
    Secondary,
    Search,
    PreviousTab,
    NextTab,
    Guide,
    LeftTrigger,
    RightTrigger
}
