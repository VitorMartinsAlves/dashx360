using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DashX360.Linux.Core;

/// <summary>Linux (XDG) aware path resolution for DashX360.</summary>
public static class AppPaths
{
    private static readonly string[] CommandLineArgs = Environment.GetCommandLineArgs();

    public static string AppFolder { get; } = ResolveAppFolder();
    public static string UserDataFolder { get; } = ResolveUserDataFolder();
    public static string LogsFolder { get; } = EnsureFolder(Path.Combine(UserDataFolder, "Logs"));
    public static string ThemesFolder { get; } = EnsureFolder(Path.Combine(UserDataFolder, "Themes"));
    public static string ProfilePicturesFolder { get; } = EnsureFolder(Path.Combine(UserDataFolder, "ProfilePictures"));
    public static string SteamCacheFolder { get; } = EnsureFolder(Path.Combine(UserDataFolder, "SteamCache"));
    public static string LogFile => Path.Combine(LogsFolder, "dashx360.log");

    public static bool HasSwitch(string name) =>
        CommandLineArgs.Any(a => string.Equals(a, name, StringComparison.OrdinalIgnoreCase));

    public static string? GetOption(string name)
    {
        for (int i = 0; i < CommandLineArgs.Length - 1; i++)
        {
            if (string.Equals(CommandLineArgs[i], name, StringComparison.OrdinalIgnoreCase))
                return CommandLineArgs[i + 1];
        }
        return null;
    }

    public static string? GetOptionValue(string[] args, string name)
    {
        for (int i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
        return null;
    }

    public static string? FindAsset(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;
        var normalized = relativePath.Replace('\\', '/').TrimStart('/');
        foreach (var root in CandidateRoots())
        {
            var candidate = Path.Combine(root, normalized.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(candidate) || Directory.Exists(candidate)) return candidate;
        }
        return null;
    }

    public static string AssetPath(string relativePath) => FindAsset(relativePath) ?? Path.Combine(AppFolder, relativePath);

    public static string ResolveGamePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return string.Empty;
        if (Path.IsPathRooted(path))
        {
            // Windows save files may contain asset paths with backslashes.
            if (File.Exists(path)) return path;
            var asset = FindAsset(path.TrimStart('\\', '/'));
            return asset ?? path;
        }
        var expanded = path.Replace('\\', '/');
        if (expanded.StartsWith("~/", StringComparison.Ordinal))
            expanded = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), expanded[2..]);
        return FindAsset(expanded) ?? Path.Combine(AppFolder, expanded);
    }

    public static string? FindDataFile(string fileName)
    {
        foreach (var root in CandidateRoots())
        {
            var c = Path.Combine(root, "Data", fileName);
            if (File.Exists(c)) return c;
        }
        foreach (var root in CandidateRoots())
        {
            var c = Path.Combine(root, fileName);
            if (File.Exists(c)) return c;
        }
        return null;
    }

    private static IEnumerable<string> CandidateRoots()
    {
        var list = new List<string>();
        void Add(string? dir)
        {
            if (string.IsNullOrWhiteSpace(dir)) return;
            try
            {
                var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir));
                if (!list.Contains(full, StringComparer.Ordinal)) list.Add(full);
            }
            catch { }
        }
        var env = Environment.GetEnvironmentVariable("DASHX360_APP_DIR");
        Add(env);
        Add(AppFolder);
        Add(AppContext.BaseDirectory);
        Add(Environment.CurrentDirectory);
        Add("/usr/share/dashx360");
        Add("/usr/lib/dashx360");
        Add("/opt/dashx360");
        // Also support running from a source checkout (`dotnet run --project DashX360.Linux`).
        var dir = new DirectoryInfo(Environment.CurrentDirectory);
        for (int i = 0; i < 4 && dir != null; i++, dir = dir.Parent) Add(dir.FullName);
        return list;
    }

    private static string ResolveAppFolder()
    {
        var env = Environment.GetEnvironmentVariable("DASHX360_APP_DIR");
        if (!string.IsNullOrWhiteSpace(env) && Directory.Exists(Path.Combine(env, "Assets"))) return Path.GetFullPath(env);

        var candidates = new List<string>();
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(exe)) candidates.Add(Path.GetDirectoryName(Path.GetFullPath(exe))!);
        }
        catch { }
        candidates.Add(AppContext.BaseDirectory);
        candidates.Add(Environment.CurrentDirectory);
        candidates.Add("/usr/share/dashx360");
        candidates.Add("/usr/lib/dashx360");
        candidates.Add("/opt/dashx360");

        foreach (var candidate in candidates)
        {
            try
            {
                var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(candidate));
                if (Directory.Exists(Path.Combine(full, "Assets"))) return full;
            }
            catch { }
        }
        return Path.TrimEndingDirectorySeparator(Path.GetFullPath(AppContext.BaseDirectory));
    }

    private static string ResolveUserDataFolder()
    {
        var env = Environment.GetEnvironmentVariable("DASHX360_USER_DATA_FOLDER");
        if (!string.IsNullOrWhiteSpace(env)) return EnsureFolder(Path.GetFullPath(env));
        var opt = GetOption("--userdata") ?? GetOption("--user-data");
        if (!string.IsNullOrWhiteSpace(opt)) return EnsureFolder(Path.GetFullPath(opt));

        var xdg = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        var baseDir = !string.IsNullOrWhiteSpace(xdg)
            ? xdg
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
        var target = Path.Combine(baseDir, "DashX360");
        try
        {
            // Migrate a Windows/portable UserData folder when it is the only data available.
            var legacy = Path.Combine(AppFolder, "UserData");
            if (!Directory.Exists(target) && Directory.Exists(legacy)) CopyDirectory(legacy, target);
        }
        catch { }
        return EnsureFolder(target);
    }

    private static string EnsureFolder(string path)
    {
        try { Directory.CreateDirectory(path); } catch { }
        return path;
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (var dir in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
            Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, dir)));
        foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)), overwrite: true);
    }

    public static string ExpandHome(string path)
    {
        if (path == "~") return Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (path.StartsWith("~/", StringComparison.Ordinal))
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), path[2..]);
        return path;
    }
}

public static class AppLog
{
    private static readonly object Sync = new();

    public static void Info(string message) => Write("INFO", message);

    public static void Error(string context, Exception ex) => Write("ERROR", $"{context}: {ex}");

    public static void Write(string level, string message)
    {
        try
        {
            lock (Sync)
                File.AppendAllText(AppPaths.LogFile, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}");
        }
        catch { }
    }
}

public static class Native
{
    public const string SDL2 = "libSDL2-2.0.so.0";

    public static bool TryLoad(string name, out IntPtr handle)
    {
        handle = IntPtr.Zero;
        return NativeLibrary.TryLoad(name, out handle);
    }
}
