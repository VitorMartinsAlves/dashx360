using System.Diagnostics;
using System.Globalization;
using DashX360.Linux.Core;

namespace DashX360.Linux.Services;

public enum RepeatMode { Off, All, One }

/// <summary>Music library, playlist and playback state on top of AudioEngine.</summary>
public sealed class MusicService : IDisposable
{
    private static readonly string[] Extensions = { ".mp3", ".flac", ".wav", ".ogg", ".oga", ".opus", ".m4a", ".aac", ".wma", ".mp4" };
    private readonly AppDataStore _store;
    private readonly AudioEngine _audio;
    private readonly Random _random = new();
    private readonly object _lock = new();
    private readonly List<MusicTrack> _tracks = new();
    private readonly string? _ffprobe;
    private int _currentIndex = -1;
    private bool _isPlaying;
    private string _playbackState = "Stopped";
    private int _scanGeneration;

    public IReadOnlyList<MusicTrack> Tracks
    {
        get { lock (_lock) return _tracks.ToList(); }
    }
    public MusicTrack? CurrentTrack
    {
        get { lock (_lock) return _currentIndex >= 0 && _currentIndex < _tracks.Count ? _tracks[_currentIndex] : null; }
    }
    public int CurrentIndex { get { lock (_lock) return _currentIndex; } }
    public bool IsPlaying => _isPlaying;
    public bool IsPaused => _isPlaying && _audio.IsMusicPaused;
    public RepeatMode Repeat { get; set; } = RepeatMode.All;
    public bool Shuffle { get; set; }
    public string StatusText => _playbackState;
    public bool IsLoading { get; private set; }

    public event Action? TracksChanged;
    public event Action? StateChanged;
    public Action<Action> PlaybackDispatcher { get; set; } = action => action();

    public MusicService(AppDataStore store, AudioEngine audio)
    {
        _store = store;
        _audio = audio;
        _ffprobe = FindProbe();
        _audio.MusicEnded += OnAudioEnded;
    }

    private static string? FindProbe()
    {
        var ffmpeg = AudioEngine.FindTool("ffmpeg");
        if (ffmpeg != null)
        {
            var probe = Path.Combine(Path.GetDirectoryName(ffmpeg)!, "ffprobe");
            if (File.Exists(probe)) return probe;
        }
        return LinuxShell.FindExecutable("ffprobe");
    }

    public async Task LoadInitialAsync()
    {
        var folder = _store.Settings.MusicFolder;
        if (string.IsNullOrWhiteSpace(folder))
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            folder = Path.Combine(home, "Music");
        }
        folder = AppPaths.ExpandHome(folder);
        if (Directory.Exists(folder)) await LoadFolderAsync(folder, persist: false);
        else { TracksChanged?.Invoke(); }
    }

    public async Task<int> LoadFolderAsync(string folder, bool persist = true)
    {
        folder = AppPaths.ExpandHome(folder);
        if (!Directory.Exists(folder)) return 0;
        int gen = Interlocked.Increment(ref _scanGeneration);
        IsLoading = true;
        StateChanged?.Invoke();
        List<string> files;
        try
        {
            files = await Task.Run(() => Directory.EnumerateFiles(folder, "*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, MaxRecursionDepth = 5 })
                .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .Take(500)
                .ToList());
        }
        catch (Exception ex)
        {
            AppLog.Error("Music scan", ex);
            IsLoading = false;
            StateChanged?.Invoke();
            return 0;
        }
        if (gen != _scanGeneration) return 0;
        var tracks = await BuildTracksAsync(files, gen);
        if (gen != _scanGeneration) return 0;

        bool wasPlaying = _isPlaying;
        var currentFile = CurrentTrack?.FilePath;
        lock (_lock)
        {
            _tracks.Clear();
            _tracks.AddRange(tracks);
            _currentIndex = currentFile != null ? _tracks.FindIndex(t => t.FilePath == currentFile) : (_tracks.Count > 0 ? 0 : -1);
        }
        if (wasPlaying && _currentIndex < 0) Stop(raise: true);
        if (persist)
        {
            _store.Settings.MusicFolder = folder;
            _store.SaveSettings();
        }
        IsLoading = false;
        if (_tracks.Count == 0) _playbackState = "No music found";
        else if (!wasPlaying) _playbackState = $"{_tracks.Count} track{(_tracks.Count == 1 ? "" : "s")}";
        TracksChanged?.Invoke();
        StateChanged?.Invoke();
        return tracks.Count;
    }

    public async Task<int> AddFilesAsync(IEnumerable<string> files)
    {
        var valid = files.Where(f => File.Exists(f) && Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase)).Distinct().ToList();
        if (valid.Count == 0) return 0;
        var newTracks = await BuildTracksAsync(valid, -1);
        int added = 0;
        lock (_lock)
        {
            foreach (var t in newTracks)
            {
                if (_tracks.Any(x => string.Equals(x.FilePath, t.FilePath, StringComparison.Ordinal))) continue;
                _tracks.Add(t); added++;
            }
            if (_currentIndex < 0 && _tracks.Count > 0) _currentIndex = 0;
        }
        if (added > 0)
        {
            if (!_isPlaying) _playbackState = $"{_tracks.Count} track{(_tracks.Count == 1 ? "" : "s")}";
            TracksChanged?.Invoke();
            StateChanged?.Invoke();
        }
        return added;
    }

    private async Task<List<MusicTrack>> BuildTracksAsync(List<string> files, int gen)
    {
        var result = new MusicTrack[files.Count];
        int next = -1;
        int workers = Math.Min(4, Math.Max(1, Environment.ProcessorCount / 2));
        var tasks = new List<Task>();
        for (int w = 0; w < workers; w++)
        {
            tasks.Add(Task.Run(() =>
            {
                while (true)
                {
                    int i = Interlocked.Increment(ref next);
                    if (i >= files.Count) break;
                    if (gen >= 0 && gen != _scanGeneration) break;
                    result[i] = CreateTrack(files[i]);
                }
            }));
        }
        await Task.WhenAll(tasks);
        return result.Where(t => t != null).ToList()!;
    }

    private MusicTrack CreateTrack(string path)
    {
        var track = new MusicTrack { FilePath = path };
        var name = Path.GetFileNameWithoutExtension(path);
        var folder = Path.GetDirectoryName(path) ?? "";
        track.Album = Path.GetFileName(folder);
        track.Artist = "Unknown Artist";
        track.Title = CleanTitle(name);
        var dash = track.Title.IndexOf(" - ", StringComparison.Ordinal);
        if (dash > 0)
        {
            track.Artist = track.Title[..dash].Trim();
            track.Title = track.Title[(dash + 3)..].Trim();
        }
        Probe(track);
        foreach (var coverName in new[] { "cover.jpg", "Cover.jpg", "folder.jpg", "Folder.jpg", "front.jpg", "albumart.jpg", "cover.png", "folder.png" })
        {
            var c = Path.Combine(folder, coverName);
            if (File.Exists(c)) { track.CoverPath = c; break; }
        }
        return track;
    }

    private static string CleanTitle(string name)
    {
        var s = name.Trim();
        int n = 0;
        while (n < s.Length && char.IsDigit(s[n])) n++;
        if (n > 0 && n < s.Length && (s[n] == '.' || s[n] == '-' || s[n] == ' '))
        {
            var rest = s[n..].TrimStart('.', '-', ' ');
            if (rest.Length > 0) s = rest;
        }
        return s;
    }

    private void Probe(MusicTrack track)
    {
        if (_ffprobe == null) return;
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _ffprobe,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var a in new[] { "-v", "error", "-show_entries", "format=duration:format_tags=title,artist,album", "-of", "default=noprint_wrappers=1", track.FilePath })
                psi.ArgumentList.Add(a);
            using var p = Process.Start(psi);
            if (p == null) return;
            var output = p.StandardOutput.ReadToEnd();
            if (!p.WaitForExit(2500)) { try { p.Kill(true); } catch { } return; }
            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var idx = line.IndexOf('=');
                if (idx <= 0) continue;
                var key = line[..idx].Trim().ToLowerInvariant();
                var val = line[(idx + 1)..].Trim();
                if (val.Length == 0) continue;
                switch (key)
                {
                    case "duration":
                        if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out var secs) && secs > 0)
                            track.Duration = TimeSpan.FromSeconds(secs);
                        break;
                    case "tag:title":
                    case "title": track.Title = val; break;
                    case "tag:artist":
                    case "artist":
                        if (track.Artist == "Unknown Artist") track.Artist = val; break;
                    case "tag:album":
                    case "album": track.Album = val; break;
                }
            }
        }
        catch { }
    }

    public void PlayIndex(int index, double startSeconds = 0)
    {
        MusicTrack? track;
        lock (_lock)
        {
            if (index < 0 || index >= _tracks.Count) return;
            _currentIndex = index;
            track = _tracks[index];
        }
        _isPlaying = _audio.PlayMusicFile(track.FilePath, startSeconds);
        _playbackState = _isPlaying ? "Playing" : "Unable to play this track";
        StateChanged?.Invoke();
    }

    public void PlayPause()
    {
        if (!_isPlaying)
        {
            int idx = CurrentIndex;
            if (idx < 0 && Tracks.Count > 0) idx = 0;
            if (idx >= 0) PlayIndex(idx);
            return;
        }
        _audio.ToggleMusicPause();
        _playbackState = _audio.IsMusicPaused ? "Paused" : "Playing";
        StateChanged?.Invoke();
    }

    public void Stop(bool raise = true)
    {
        _audio.StopMusic();
        _isPlaying = false;
        _playbackState = Tracks.Count > 0 ? "Stopped" : "No music found";
        if (raise) StateChanged?.Invoke();
    }

    public void Next(bool fromEnd = false)
    {
        var tracks = Tracks;
        if (tracks.Count == 0) return;
        int index = CurrentIndex;
        if (fromEnd && Repeat == RepeatMode.One && index >= 0)
        {
            _isPlaying = false;
            PlayIndex(index);
            return;
        }
        if (Shuffle && tracks.Count > 1)
        {
            int next;
            do { next = _random.Next(tracks.Count); } while (next == index);
            _isPlaying = false;
            PlayIndex(next);
            return;
        }
        int candidate = index + 1;
        if (candidate >= tracks.Count)
        {
            if (Repeat == RepeatMode.Off && fromEnd)
            {
                _isPlaying = false;
                _audio.StopMusic();
                _playbackState = "Stopped";
                StateChanged?.Invoke();
                return;
            }
            candidate = 0;
        }
        _isPlaying = false;
        PlayIndex(candidate);
    }

    public void Previous()
    {
        var tracks = Tracks;
        if (tracks.Count == 0) return;
        int index = CurrentIndex;
        if (index > 0) PlayIndex(index - 1);
        else PlayIndex(tracks.Count - 1);
    }

    public void ToggleShuffle()
    {
        Shuffle = !Shuffle;
        StateChanged?.Invoke();
    }

    public void CycleRepeat()
    {
        Repeat = Repeat switch { RepeatMode.Off => RepeatMode.All, RepeatMode.All => RepeatMode.One, _ => RepeatMode.Off };
        StateChanged?.Invoke();
    }

    public void SeekFraction(double fraction)
    {
        var track = CurrentTrack;
        if (track == null) return;
        double dur = track.Duration.TotalSeconds;
        if (dur <= 0.5) return;
        _audio.SetMusicPosition(Math.Clamp(fraction, 0, 0.995) * dur);
        if (_isPlaying) { _playbackState = _audio.IsMusicPaused ? "Paused" : "Playing"; }
        StateChanged?.Invoke();
    }

    public double PositionSeconds => _audio.MusicPositionSeconds;
    public double DurationSeconds => CurrentTrack?.Duration.TotalSeconds ?? 0;

    private void OnAudioEnded(bool decoded)
    {
        PlaybackDispatcher(() =>
        {
            if (!_isPlaying || _audio.MusicActive) return;
            if (decoded)
            {
                Next(fromEnd: true);
                return;
            }
            _isPlaying = false;
            _playbackState = "Unable to decode this track";
            StateChanged?.Invoke();
        });
    }

    public void Dispose()
    {
        _audio.MusicEnded -= OnAudioEnded;
        _audio.StopMusic();
    }
}
