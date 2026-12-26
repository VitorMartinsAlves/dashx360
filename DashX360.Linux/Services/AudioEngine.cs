using System.Diagnostics;
using System.Runtime.InteropServices;
using DashX360.Linux.Core;

namespace DashX360.Linux.Services;

/// <summary>
/// Native Linux audio: SDL2 output + ffmpeg decoding (PCM float32 @ 48 kHz stereo).
/// Also provides real-time FFT spectrum data for the music visualizer.
/// </summary>
public sealed class AudioEngine : IDisposable
{
    // ---------- SDL2 interop ----------
    private const uint SDL_INIT_AUDIO = 0x00000010;
    private const ushort AUDIO_F32SYS = 0x8120;
    private const int SDL_AUDIO_ALLOW_ANY_CHANGE = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct SDL_AudioSpec
    {
        public int freq;
        public ushort format;
        public byte channels;
        public byte silence;
        public ushort samples;
        public ushort padding;
        public int size;
        public IntPtr callback;
        public IntPtr userdata;
    }

    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_InitSubSystem(uint flags);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_QuitSubSystem(uint flags);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr SDL_GetError();
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern uint SDL_OpenAudioDevice(string? name, int iscapture, ref SDL_AudioSpec desired, out SDL_AudioSpec obtained, int allowed_changes);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_CloseAudioDevice(uint dev);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_PauseAudioDevice(uint dev, int pause_on);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_QueueAudio(uint dev, IntPtr data, uint len);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern uint SDL_GetQueuedAudioSize(uint dev);
    [DllImport(Native.SDL2, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_ClearQueuedAudio(uint dev);

    public const int SampleRate = 48000;
    public const int Channels = 2;
    public const int BytesPerSecond = SampleRate * Channels * 4;

    private readonly uint _sfxDevice;
    private readonly uint _musicDevice;
    private bool _sdlInitialized;
    private bool _disposed;

    private readonly Func<bool> _uiEnabled;
    private readonly Func<double> _uiVolume;
    private readonly Func<double> _musicVolume;
    private readonly Func<string> _soundTheme;

    private readonly Dictionary<string, byte[]> _pcmCache = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _decoding = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _cacheLock = new();
    private readonly Dictionary<string, DateTimeOffset> _lastPlay = new(StringComparer.OrdinalIgnoreCase);

    private readonly string? _ffmpeg;
    private readonly object _musicLock = new();
    private CancellationTokenSource? _musicCts;
    private Process? _musicProcess;
    private double _musicStartSeconds;
    private long _musicBytesFed;
    private volatile bool _musicPaused;
    private volatile bool _musicActive;
    private volatile float _musicVolumeSmoothed = 0.8f;
    private float[] _spectrum = new float[32];
    private float[] _peak = new float[32];
    private float _bass, _mid, _treble, _loudness;
    private double _spectrumTime;

    public bool AudioAvailable { get; private set; }
    public bool MusicActive => _musicActive;
    public bool IsMusicPaused => _musicPaused;
    public double MusicPositionSeconds
    {
        get
        {
            if (!_musicActive) return 0;
            uint queued = _musicDevice != 0 ? SDL_GetQueuedAudioSize(_musicDevice) : 0;
            long played = Math.Max(0, Interlocked.Read(ref _musicBytesFed) - queued);
            return _musicStartSeconds + played / (double)BytesPerSecond;
        }
    }
    public string? CurrentMusicFile { get; private set; }
    public event Action<bool>? MusicEnded;

    public float[] GetSpectrum()
    {
        // Return a snapshot; visualizer can scale for loudness.
        var src = _spectrum;
        var copy = new float[src.Length];
        Array.Copy(src, copy, src.Length);
        return copy;
    }
    public float Bass => _bass;
    public float Mid => _mid;
    public float Treble => _treble;
    public float Loudness => _loudness;

    public AudioEngine(Func<bool> uiEnabled, Func<double> uiVolume, Func<double> musicVolume, Func<string> soundTheme)
    {
        _uiEnabled = uiEnabled;
        _uiVolume = uiVolume;
        _musicVolume = musicVolume;
        _soundTheme = soundTheme;
        _ffmpeg = FindTool("ffmpeg");
        try
        {
            if (SDL_InitSubSystem(SDL_INIT_AUDIO) == 0)
            {
                _sdlInitialized = true;
                var want = new SDL_AudioSpec
                {
                    freq = SampleRate,
                    format = AUDIO_F32SYS,
                    channels = Channels,
                    samples = 1024
                };
                _sfxDevice = SDL_OpenAudioDevice(null, 0, ref want, out _, 0);
                want.samples = 2048;
                _musicDevice = SDL_OpenAudioDevice(null, 0, ref want, out _, 0);
                if (_sfxDevice != 0) SDL_PauseAudioDevice(_sfxDevice, 0);
                if (_musicDevice != 0) SDL_PauseAudioDevice(_musicDevice, 0);
                AudioAvailable = _sfxDevice != 0 && _musicDevice != 0;
                if (!AudioAvailable)
                    AppLog.Write("WARN", "SDL2 audio device unavailable: " + Marshal.PtrToStringAnsi(SDL_GetError()));
            }
            else
            {
                AppLog.Write("WARN", "SDL2 audio init failed: " + Marshal.PtrToStringAnsi(SDL_GetError()));
            }
        }
        catch (Exception ex)
        {
            AppLog.Error("AudioEngine SDL init", ex);
        }
        Task.Run(PreloadAllSounds);
    }

    public static string? FindTool(string name)
    {
        if (name == "ffmpeg")
        {
            var env = Environment.GetEnvironmentVariable("DASHX360_FFMPEG");
            if (!string.IsNullOrWhiteSpace(env) && File.Exists(env)) return env;
        }
        var local = Path.Combine(AppPaths.AppFolder, name);
        if (File.Exists(local)) return local;
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in path.Split(':', StringSplitOptions.RemoveEmptyEntries))
        {
            var c = Path.Combine(dir, name);
            if (File.Exists(c)) return c;
        }
        foreach (var c in new[] { "/usr/bin/" + name, "/bin/" + name, "/usr/local/bin/" + name })
            if (File.Exists(c)) return c;
        return null;
    }

    // ---------- UI sounds ----------
    private static readonly Dictionary<string, string[]> MetroSounds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["boot-intro"] = new[] { "02. Startup (2010).mp3" },
        ["startup"] = new[] { "startup-after-loading.wav", "startup.wav", "02. Startup (2010).mp3" },
        ["notify-popup"] = new[] { "notify-popup.wav" },
        ["page-left"] = new[] { "08. Page Left.mp3", "09. Page Right.mp3" },
        ["page-right"] = new[] { "09. Page Right.mp3", "08. Page Left.mp3" },
        ["tab"] = new[] { "09. Page Right.mp3" },
        ["select"] = new[] { "10. Select A.mp3", "13. Select.mp3" },
        ["settings-box"] = new[] { "11. Select A (Alt).mp3", "10. Select A.mp3" },
        ["menu-in"] = new[] { "select-into-menu.wav", "select-into-alt.wav", "10. Select A.mp3" },
        ["menu-out"] = new[] { "select-out-menu.wav", "14. Back.mp3" },
        ["activate"] = new[] { "10. Select A.mp3", "13. Select.mp3" },
        ["back"] = new[] { "14. Back.mp3", "15. Back 2.mp3" },
        ["focus"] = new[] { "tile-hover.wav", "13. Select.mp3" },
        ["hover"] = new[] { "tile-hover.wav", "13. Select.mp3" },
        ["guide-open"] = new[] { "hud-open.wav", "10. Select A.mp3" },
        ["guide-close"] = new[] { "hud-close.wav", "14. Back.mp3" },
        ["guide-blade-open"] = new[] { "blade-open.wav", "hud-open.wav" },
        ["guide-blade-switch-1"] = new[] { "blade-switch-1.wav", "09. Page Right.mp3" },
        ["guide-blade-switch-2"] = new[] { "blade-switch-2.wav", "09. Page Right.mp3" },
        ["guide-blade-switch-3"] = new[] { "blade-switch-3.wav", "09. Page Right.mp3" },
        ["guide-blade-switch-4"] = new[] { "blade-switch-4.wav", "09. Page Right.mp3" },
        ["guide-hover"] = new[] { "guide-hover.wav", "13. Select.mp3" },
        ["guide-select"] = new[] { "guide-select.wav", "10. Select A.mp3" },
        ["guide-type-1"] = new[] { "8 (xwb).wav" },
        ["guide-type-2"] = new[] { "29 (xwb).wav" },
        ["guide-type-3"] = new[] { "31 (xwb).wav" },
        ["guide-type-backspace"] = new[] { "7 (xwb).wav" },
        ["guide-back"] = new[] { "guide-back.wav", "14. Back.mp3" }
    };

    private static readonly Dictionary<string, string[]> BladesSounds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["page-left"] = new[] { "blades-switch-media-to-games.wav" },
        ["page-right"] = new[] { "blades-switch-games-to-media.wav" },
        ["tab"] = new[] { "blade-switch-1.wav" },
        ["tab-switch-0"] = new[] { "blades-switch-marketplace-to-live.wav" },
        ["tab-switch-1"] = new[] { "blades-switch-marketplace-to-live.wav" },
        ["tab-switch-2"] = new[] { "blades-switch-live-to-games.wav" },
        ["tab-switch-3"] = new[] { "blades-switch-games-to-media.wav" },
        ["tab-switch-4"] = new[] { "blades-switch-media-to-system.wav" },
        ["tab-switch-5"] = new[] { "blades-switch-media-to-system.wav" },
        ["tab-switch-6"] = new[] { "blades-switch-games-to-media.wav" },
        ["select"] = new[] { "blades-select.wav" },
        ["settings-box"] = new[] { "blades-select.wav" },
        ["menu-in"] = new[] { "blades-menu-open.wav" },
        ["menu-out"] = new[] { "blades-back.wav" },
        ["activate"] = new[] { "blades-select.wav" },
        ["back"] = new[] { "blades-back.wav" },
        ["focus"] = new[] { "blades-hover.wav" },
        ["hover"] = new[] { "blades-hover.wav" },
        ["guide-open"] = new[] { "blades-guide-open.wav" },
        ["guide-close"] = new[] { "blades-guide-close.wav" },
        ["guide-hover"] = new[] { "blades-hover.wav" },
        ["guide-select"] = new[] { "blades-select.wav" },
        ["guide-back"] = new[] { "blades-back.wav" },
        ["guide-blade-open"] = new[] { "blades-menu-open.wav" },
        ["guide-blade-switch-1"] = new[] { "blades-switch-marketplace-to-live.wav" },
        ["guide-blade-switch-2"] = new[] { "blades-switch-live-to-games.wav" },
        ["guide-blade-switch-3"] = new[] { "blades-switch-games-to-media.wav" },
        ["guide-blade-switch-4"] = new[] { "blades-switch-media-to-system.wav" }
    };

    private string? ResolveSoundFile(string name)
    {
        var map = string.Equals(_soundTheme(), "Blades", StringComparison.OrdinalIgnoreCase) ? BladesSounds : MetroSounds;
        if (!map.TryGetValue(name, out var files))
            files = new[] { name + ".mp3", name + ".wav" };
        var dir = AppPaths.FindAsset("Assets/Audio/Sounds");
        if (string.IsNullOrEmpty(dir)) return null;
        foreach (var f in files)
        {
            var p = Path.Combine(dir, f);
            if (File.Exists(p)) return p;
        }
        return null;
    }

    private IEnumerable<string> AllSoundFiles()
    {
        var dir = AppPaths.FindAsset("Assets/Audio/Sounds");
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return Array.Empty<string>();
        return Directory.EnumerateFiles(dir).Where(f => f.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase));
    }

    private void PreloadAllSounds()
    {
        foreach (var file in AllSoundFiles())
        {
            if (_disposed) return;
            EnsureDecoded(file);
        }
    }

    private byte[]? EnsureDecoded(string path)
    {
        lock (_cacheLock)
        {
            if (_pcmCache.TryGetValue(path, out var cached)) return cached;
            if (_decoding.Contains(path)) return null;
            _decoding.Add(path);
        }
        byte[]? data = null;
        try { data = DecodeFile(path); }
        catch (Exception ex) { AppLog.Write("WARN", "Sound decode " + Path.GetFileName(path) + ": " + ex.Message); }
        lock (_cacheLock)
        {
            _decoding.Remove(path);
            if (data != null && data.Length > 0) _pcmCache[path] = data;
        }
        return data;
    }

    private byte[]? DecodeFile(string path)
    {
        if (_ffmpeg == null) return null;
        var psi = new ProcessStartInfo
        {
            FileName = _ffmpeg,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var a in new[] { "-v", "error", "-i", path, "-f", "f32le", "-ac", "2", "-ar", SampleRate.ToString(), "-" })
            psi.ArgumentList.Add(a);
        using var p = Process.Start(psi);
        if (p == null) return null;
        var errTask = p.StandardError.ReadToEndAsync();
        using var ms = new MemoryStream();
        p.StandardOutput.BaseStream.CopyTo(ms);
        if (!p.WaitForExit(10000)) { try { p.Kill(true); } catch { } return null; }
        _ = errTask;
        return ms.Length > 0 ? ms.ToArray() : null;
    }

    private static readonly Dictionary<string, int> ThrottleMs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["select"] = 70, ["menu-in"] = 110, ["menu-out"] = 110,
        ["guide-open"] = 60, ["guide-close"] = 60, ["guide-select"] = 60, ["guide-back"] = 60,
        ["page-left"] = 130, ["page-right"] = 130, ["tab"] = 130,
        ["tab-switch-0"] = 130, ["tab-switch-1"] = 130, ["tab-switch-2"] = 130, ["tab-switch-3"] = 130,
        ["tab-switch-4"] = 130, ["tab-switch-5"] = 130, ["tab-switch-6"] = 130
    };

    public void Play(string soundName)
    {
        if (_disposed) return;
        try
        {
            if (!_uiEnabled()) return;
            if (ThrottleMs.TryGetValue(soundName, out var ms))
            {
                lock (_lastPlay)
                {
                    var now = DateTimeOffset.UtcNow;
                    if (_lastPlay.TryGetValue(soundName, out var last) && (now - last).TotalMilliseconds < ms) return;
                    _lastPlay[soundName] = now;
                }
            }
            var path = ResolveSoundFile(soundName);
            double vol = Math.Clamp(_uiVolume(), 0, 1);
            if (vol <= 0.001) return;

            if (_sfxDevice != 0)
            {
                var pcm = (path == null ? null : EnsureDecoded(path)) ?? GetOriginalCue(soundName);
                byte[] toQueue;
                if (Math.Abs(vol - 1.0) > 0.01)
                {
                    toQueue = new byte[pcm.Length];
                    int n = pcm.Length / 4;
                    for (int i = 0; i < n; i++)
                    {
                        float s = BitConverter.ToSingle(pcm, i * 4) * (float)vol;
                        BitConverter.TryWriteBytes(toQueue.AsSpan(i * 4, 4), s);
                    }
                }
                else toQueue = pcm;
                // Avoid runaway queuing on fast repeated hovers.
                if (SDL_GetQueuedAudioSize(_sfxDevice) > (uint)(BytesPerSecond * 0.25))
                    SDL_ClearQueuedAudio(_sfxDevice);
                var handle = GCHandle.Alloc(toQueue, GCHandleType.Pinned);
                try { SDL_QueueAudio(_sfxDevice, handle.AddrOfPinnedObject(), (uint)toQueue.Length); }
                finally { handle.Free(); }
            }
            else if (path != null)
            {
                // Last resort fallback if SDL audio could not open a device.
                var tool = FindTool("pw-play") ?? FindTool("paplay");
                if (tool == null) return;
                var psi = new ProcessStartInfo { FileName = tool, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
                if (Path.GetFileName(tool) == "pw-play")
                {
                    psi.ArgumentList.Add("--volume=" + vol.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
                    psi.ArgumentList.Add(path);
                }
                else
                {
                    psi.ArgumentList.Add("--volume=" + (int)(vol * 65536));
                    psi.ArgumentList.Add(path);
                }
                Process.Start(psi);
            }
        }
        catch (Exception ex) { AppLog.Error("PlaySound " + soundName, ex); }
    }

    private byte[] GetOriginalCue(string name)
    {
        bool blades = _soundTheme().Equals("Blades", StringComparison.OrdinalIgnoreCase);
        bool sweep = name.StartsWith("page-", StringComparison.Ordinal) ||
            name.Contains("switch", StringComparison.Ordinal) ||
            name is "startup" or "guide-open" or "guide-close";
        bool click = name is "focus" or "hover" or "guide-hover";
        string key = $"cue:{blades}:{sweep}:{click}";
        lock (_cacheLock)
        {
            if (_pcmCache.TryGetValue(key, out var cached)) return cached;
            int frames = (int)(SampleRate * (sweep ? .105 : click ? .026 : .055));
            var data = new byte[frames * 8];
            var noise = new Random(360);
            double filtered = 0;
            for (int i = 0; i < frames; i++)
            {
                double t = i / (double)frames;
                double cutoff = (blades ? .08 : .22) * (sweep ? 1.7 - t : 1);
                filtered += ((noise.NextDouble() * 2 - 1) - filtered) * cutoff;
                double envelope = Math.Min(1, t * 35) * Math.Pow(1 - t, sweep ? 1.5 : 3);
                float sample = (float)(filtered * envelope * (click ? .12 : .24));
                BitConverter.TryWriteBytes(data.AsSpan(i * 8, 4), sample);
                BitConverter.TryWriteBytes(data.AsSpan(i * 8 + 4, 4), sample);
            }
            _pcmCache[key] = data;
            return data;
        }
    }

    public async Task<string> GetOutputDescriptionAsync()
    {
        try
        {
            var tool = FindTool("wpctl");
            if (tool != null)
            {
                var psi = new ProcessStartInfo { FileName = tool, Arguments = "status", RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
                using var p = Process.Start(psi);
                if (p != null)
                {
                    var text = await p.StandardOutput.ReadToEndAsync();
                    var m = System.Text.RegularExpressions.Regex.Match(text, @"Audio\s*\r?\n\s*.*?├─\s*\d+\s+(.*?)\s+\[vol");
                    if (!m.Success) m = System.Text.RegularExpressions.Regex.Match(text, @"\.\s+(\d+)\s+(.*?)\s+\[vol");
                    if (m.Success) return "PipeWire · " + m.Groups[m.Groups.Count - 1].Value.Trim();
                }
            }
        }
        catch { }
        return AudioAvailable ? "SDL2 · Default output" : "Audio unavailable";
    }

    // ---------- Music streaming ----------
    public bool PlayMusicFile(string filePath, double startSeconds = 0)
    {
        if (_ffmpeg == null || _musicDevice == 0 || !File.Exists(filePath)) return false;
        StopMusicInternal(raiseEvent: false);
        lock (_musicLock)
        {
            if (_disposed) return false;
            var cts = new CancellationTokenSource();
            _musicCts = cts;
            CurrentMusicFile = filePath;
            _musicStartSeconds = Math.Max(0, startSeconds);
            Interlocked.Exchange(ref _musicBytesFed, 0);
            _musicPaused = false;
            _musicActive = true;
            _musicVolumeSmoothed = (float)Math.Clamp(_musicVolume(), 0, 1);
            Array.Clear(_spectrum); Array.Clear(_peak);
            _bass = _mid = _treble = _loudness = 0;

            var psi = new ProcessStartInfo
            {
                FileName = _ffmpeg,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var a in new[] { "-v", "error" })
                psi.ArgumentList.Add(a);
            if (startSeconds > 0.05)
            {
                psi.ArgumentList.Add("-ss");
                psi.ArgumentList.Add(startSeconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture));
            }
            foreach (var a in new[] { "-i", filePath, "-map", "0:a:0", "-f", "f32le", "-ac", "2", "-ar", SampleRate.ToString(), "-" })
                psi.ArgumentList.Add(a);
            Process? proc;
            try { proc = Process.Start(psi); }
            catch (Exception ex) { AppLog.Error("Music ffmpeg", ex); StopMusic(); return false; }
            if (proc == null) { StopMusic(); return false; }
            _musicProcess = proc;
            var token = cts.Token;
            _ = Task.Run(() => FeedLoop(proc, token));
            return true;
        }
    }

    private void FeedLoop(Process proc, CancellationToken ct)
    {
        var stderrTask = proc.StandardError.ReadToEndAsync();
        var buffer = new byte[16384];
        var analysisRing = new float[1024];
        int ringPos = 0;
        int chunksSinceAnalysis = 0;
        try
        {
            using var stream = proc.StandardOutput.BaseStream;
            while (!ct.IsCancellationRequested)
            {
                // Backpressure: keep ~0.25s queued.
                while (!ct.IsCancellationRequested && _musicDevice != 0 && SDL_GetQueuedAudioSize(_musicDevice) > BytesPerSecond / 4)
                    Thread.Sleep(8);
                int read = stream.Read(buffer, 0, buffer.Length);
                if (read <= 0) break;
                read -= read % 8; // whole stereo float frames
                if (read <= 0) continue;

                // Analyze PCM (unscaled) on a 1024-frame sliding window.
                int frames = read / 8;
                for (int f = 0; f < frames; f++)
                {
                    float l = BitConverter.ToSingle(buffer, f * 8);
                    float r = BitConverter.ToSingle(buffer, f * 8 + 4);
                    analysisRing[ringPos++] = (l + r) * 0.5f;
                    if (ringPos >= analysisRing.Length) ringPos = 0;
                }
                chunksSinceAnalysis += frames;
                if (chunksSinceAnalysis >= 2048)
                {
                    chunksSinceAnalysis = 0;
                    Analyze(ExtractInOrder(analysisRing, ringPos));
                }

                float targetVol = (float)Math.Clamp(_musicVolume(), 0, 1);
                _musicVolumeSmoothed += (targetVol - _musicVolumeSmoothed) * 0.35f;
                float vol = _musicVolumeSmoothed;
                // Scale float samples in place (copy).
                var scaled = new byte[read];
                for (int i = 0; i < read / 4; i++)
                {
                    float s = BitConverter.ToSingle(buffer, i * 4) * vol;
                    BitConverter.TryWriteBytes(scaled.AsSpan(i * 4, 4), s);
                }
                if (_musicDevice != 0)
                {
                    lock (_musicLock)
                    {
                        if (ct.IsCancellationRequested) return;
                        var h = GCHandle.Alloc(scaled, GCHandleType.Pinned);
                        try { SDL_QueueAudio(_musicDevice, h.AddrOfPinnedObject(), (uint)scaled.Length); }
                        finally { h.Free(); }
                        Interlocked.Add(ref _musicBytesFed, read);
                    }
                }
            }
            _ = stderrTask;
            if (ct.IsCancellationRequested) return;
            // Wait for queued audio to finish.
            while (!ct.IsCancellationRequested && _musicDevice != 0 && SDL_GetQueuedAudioSize(_musicDevice) > 64)
            {
                if (_musicPaused) { Thread.Sleep(40); continue; }
                DecaySpectrum();
                Thread.Sleep(35);
            }
            DecaySpectrum();
            bool decoded = proc.WaitForExit(250) && proc.ExitCode == 0;
            lock (_musicLock)
            {
                if (ct.IsCancellationRequested) return;
                _musicActive = false;
            }
            MusicEnded?.Invoke(decoded);
        }
        catch (Exception ex)
        {
            lock (_musicLock)
            {
                if (ct.IsCancellationRequested) return;
                AppLog.Write("WARN", "Music feed: " + ex.Message);
                _musicActive = false;
            }
            MusicEnded?.Invoke(false);
        }
        finally
        {
            try { if (!proc.HasExited) proc.Kill(true); } catch { }
            try { proc.Dispose(); } catch { }
        }
    }

    private static float[] ExtractInOrder(float[] ring, int pos)
    {
        var result = new float[ring.Length];
        int n = ring.Length - pos;
        Array.Copy(ring, pos, result, 0, n);
        Array.Copy(ring, 0, result, n, pos);
        return result;
    }

    private void DecaySpectrum()
    {
        lock (_spectrum)
        {
            for (int i = 0; i < _spectrum.Length; i++) _spectrum[i] *= 0.80f;
            _bass *= 0.8f; _mid *= 0.8f; _treble *= 0.8f; _loudness *= 0.8f;
        }
    }

    // 1024-point FFT spectrum analyzer aggregated into 32 log bands.
    private void Analyze(float[] samples)
    {
        const int N = 1024;
        var re = new double[N];
        var im = new double[N];
        double mean = 0;
        // Hann window
        for (int i = 0; i < N; i++)
        {
            mean += samples[i];
        }
        mean /= N;
        for (int i = 0; i < N; i++)
        {
            double w = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (N - 1));
            re[i] = (samples[i] - mean) * w;
        }
        // Bit reversal
        for (int i = 1, j = 0; i < N; i++)
        {
            int bit = N >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }
        for (int len = 2; len <= N; len <<= 1)
        {
            double ang = -2 * Math.PI / len;
            double wRe = Math.Cos(ang), wIm = Math.Sin(ang);
            for (int i = 0; i < N; i += len)
            {
                double curRe = 1, curIm = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int u = i + k, v = i + k + len / 2;
                    double vr = re[v] * curRe - im[v] * curIm;
                    double vi = re[v] * curIm + im[v] * curRe;
                    re[v] = re[u] - vr; im[v] = im[u] - vi;
                    re[u] += vr; im[u] += vi;
                    double nr = curRe * wRe - curIm * wIm;
                    curIm = curRe * wIm + curIm * wRe; curRe = nr;
                }
            }
        }
        var mag = new double[N / 2];
        for (int i = 0; i < N / 2; i++) mag[i] = Math.Sqrt(re[i] * re[i] + im[i] * im[i]) / (N / 4);

        var bands = new float[32];
        double minF = 35, maxF = 16000;
        double binHz = SampleRate / (double)N;
        for (int b = 0; b < 32; b++)
        {
            double f0 = minF * Math.Pow(maxF / minF, b / 32.0);
            double f1 = minF * Math.Pow(maxF / minF, (b + 1) / 32.0);
            int i0 = Math.Clamp((int)(f0 / binHz), 1, N / 2 - 1);
            int i1 = Math.Clamp((int)Math.Ceiling(f1 / binHz), i0 + 1, N / 2);
            double sum = 0; int count = 0;
            for (int i = i0; i < i1; i++) { sum += mag[i] * mag[i]; count++; }
            double rms = Math.Sqrt(sum / Math.Max(1, count));
            double db = 20 * Math.Log10(rms + 1e-6);
            double norm = Math.Clamp((db + 58) / 44.0, 0, 1);
            // Tilt higher bands slightly so treble remains visible.
            norm *= 1.0 + b * 0.035;
            bands[b] = (float)Math.Clamp(norm, 0, 1.25);
        }
        double bass = bands.Take(8).Average();
        double mid = bands.Skip(8).Take(12).Average();
        double treble = bands.Skip(20).Average();
        double loud = Math.Clamp((20 * Math.Log10(samples.Average(x => Math.Abs(x)) + 1e-6) + 60) / 50.0, 0, 1);
        lock (_spectrum)
        {
            for (int i = 0; i < 32; i++)
            {
                _spectrum[i] = _spectrum[i] * 0.55f + bands[i] * 0.45f;
                _peak[i] = Math.Max(_peak[i] * 0.94f, _spectrum[i]);
            }
            _bass = (float)bass; _mid = (float)mid; _treble = (float)treble; _loudness = (float)loud;
            _spectrumTime = DateTimeOffset.Now.ToUnixTimeMilliseconds() / 1000.0;
        }
    }

    public void PauseMusic(bool pause)
    {
        if (!_musicActive || _musicDevice == 0) return;
        _musicPaused = pause;
        SDL_PauseAudioDevice(_musicDevice, pause ? 1 : 0);
    }

    public void ToggleMusicPause()
    {
        if (_musicActive) PauseMusic(!_musicPaused);
    }

    public void SetMusicPosition(double seconds)
    {
        var file = CurrentMusicFile;
        if (string.IsNullOrEmpty(file)) return;
        bool wasPaused = _musicPaused;
        PlayMusicFile(file, Math.Max(0, seconds));
        if (wasPaused) PauseMusic(true);
    }

    private void StopMusicInternal(bool raiseEvent)
    {
        lock (_musicLock)
        {
            try { _musicCts?.Cancel(); } catch { }
            try
            {
                if (_musicProcess != null && !_musicProcess.HasExited)
                    _musicProcess.Kill(true);
            }
            catch { }
            _musicProcess = null;
            _musicCts?.Dispose();
            _musicCts = null;
            if (_musicDevice != 0)
            {
                SDL_ClearQueuedAudio(_musicDevice);
                SDL_PauseAudioDevice(_musicDevice, 0);
            }
            _musicActive = false;
            _musicPaused = false;
            Interlocked.Exchange(ref _musicBytesFed, 0);
            Array.Clear(_spectrum); Array.Clear(_peak);
            _bass = _mid = _treble = _loudness = 0;
        }
    }

    public void StopMusic()
    {
        StopMusicInternal(raiseEvent: false);
        CurrentMusicFile = null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        StopMusicInternal(false);
        try
        {
            if (_sfxDevice != 0) SDL_CloseAudioDevice(_sfxDevice);
            if (_musicDevice != 0) SDL_CloseAudioDevice(_musicDevice);
            if (_sdlInitialized) SDL_QuitSubSystem(SDL_INIT_AUDIO);
        }
        catch { }
    }
}
