using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;

namespace DashX360.Linux.Views;

public sealed class MusicPlayerOverlay : OverlayBase
{
    private readonly Image _cover = new() { Stretch = Stretch.UniformToFill };
    private readonly TextBlock _title = Ui.Tx("", 29);
    private readonly TextBlock _subtitle = Ui.Tx("", 16, Ui.B("#C6FFFFFF"));
    private readonly TextBlock _status = Ui.Tx("", 14, Ui.B("#C6FFFFFF"));
    private readonly TextBlock _time = Ui.Tx("", 14, Ui.B("#C6FFFFFF"), align: TextAlignment.Right);
    private readonly ProgressBar _progress = new() { Maximum = 1, Foreground = Ui.B("#64CB4B") };
    private readonly VisualizerControl _visualizer;
    private readonly ScrollViewer _queue = new();
    private readonly DispatcherTimer _animation = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly List<TileButton> _controls;
    private MusicTrack[]? _tracks;
    private RowVisual _play = null!, _shuffle = null!, _repeat = null!;
    private readonly List<RowVisual> _trackRows = new();
    private int _playingIndex = -1;

    public MusicPlayerOverlay(MainWindow shell) : base(shell)
    {
        OverlayKit.AddBackdrop(this, .94);
        OverlayKit.AddTopBar(this, "Music Player", "Play your local music library.", kicker: "Media");
        var placeholder = new IconTile { Icon = "music", Color = Color.Parse("#255337"), IconScale = .36 };
        Add(placeholder, 66, 143, 222, 222);
        Add(_cover, 66, 143, 222, 222);
        Add(_title, 310, 151, 373, 40);
        Add(_subtitle, 310, 192, 373, 27);
        _visualizer = new VisualizerControl(shell.Audio.GetSpectrum, () => shell.Audio.MusicActive && !shell.Music.IsPaused);
        Add(_visualizer, 310, 232, 363, 122);
        _animation.Tick += (_, _) => _visualizer.Tick();
        Add(_progress, 66, 389, 607, 8);
        _progress.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(_progress).Properties.IsLeftButtonPressed)
                shell.Music.SeekFraction(e.GetPosition(_progress).X / _progress.Bounds.Width);
        };
        Add(_status, 66, 405, 395, 20);
        Add(_time, 479, 405, 194, 20);
        AddButton("Previous", "prev", shell.Music.Previous, 66, 449, 145);
        _play = AddButton("Play", "play", shell.Music.PlayPause, 220, 449, 145);
        AddButton("Next", "next", () => shell.Music.Next(), 374, 449, 145);
        AddButton("Stop", "close", () => shell.Music.Stop(), 528, 449, 145);
        _shuffle = AddButton("Shuffle", "shuffle", shell.Music.ToggleShuffle, 66, 509, 294);
        _repeat = AddButton("Repeat", "repeat", shell.Music.CycleRepeat, 374, 509, 299);
        AddButton("Choose folder", "folder", ChooseFolder, 66, 569, 294);
        AddButton("Add files", "plus", AddFiles, 374, 569, 299);
        _controls = Focus.Items.ToList();
        Add(Ui.Tx("Play queue", 22, weight: FontWeight.Light), 720, 143, 474, 35);
        _queue.HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
        Add(_queue, 720, 186, 485, 439);
        OverlayKit.AddFooter(this, ("A", Colors.ForestGreen, "Select"), ("B", Colors.IndianRed, "Back"),
            ("LB", Colors.ForestGreen, "Previous track"), ("RB", Colors.ForestGreen, "Next track"), ("LT", Colors.ForestGreen, "Seek −10s"), ("RT", Colors.ForestGreen, "Seek +10s"));
        RefreshData();
    }

    public override void OnOpened()
    {
        base.OnOpened();
        _animation.Start();
    }

    public override void OnClosed()
    {
        _animation.Stop();
        base.OnClosed();
    }

    public override void Handle(DashboardAction action)
    {
        switch (action)
        {
            case DashboardAction.PreviousTab: Shell.Music.Previous(); break;
            case DashboardAction.NextTab: Shell.Music.Next(); break;
            case DashboardAction.LeftTrigger: Seek(-10); break;
            case DashboardAction.RightTrigger: Seek(10); break;
            default: base.Handle(action); break;
        }
    }

    private void Seek(double offset)
    {
        if (Shell.Music.IsPlaying && Shell.Music.DurationSeconds > 0)
            Shell.Music.SeekFraction((Shell.Music.PositionSeconds + offset) / Shell.Music.DurationSeconds);
    }

    public void Tick()
    {
        double elapsed = Shell.Music.PositionSeconds, duration = Shell.Music.DurationSeconds;
        _progress.Value = duration > 0 ? Math.Clamp(elapsed / duration, 0, 1) : 0;
        _time.Text = $"{Ui.FormatTime(elapsed)} / {Ui.FormatTime(duration)}";
    }

    public override void RefreshData()
    {
        var music = Shell.Music;
        var tracks = music.Tracks;
        if (_tracks == null || !_tracks.SequenceEqual(tracks))
        {
            int focus = Math.Max(0, Focus.Index);
            _tracks = tracks.ToArray();
            Focus.Clear();
            _trackRows.Clear();
            foreach (var control in _controls) Focus.Add(control);
            var queue = new ListColumn(Focus, 465, Shell.PlaySound) { DesignX = 720, DesignY = 186 };
            for (int i = 0; i < tracks.Count; i++)
            {
                int index = i;
                var item = tracks[i];
                queue.AddRow(item.Title, item.Artist, "music", () => music.PlayIndex(index),
                    value: Ui.FormatTime(item.Duration.TotalSeconds), height: 54,
                    configure: row => { row.TitleSize = 16; _trackRows.Add(row); });
            }
            _queue.Content = tracks.Count > 0 ? queue.Canvas :
                Ui.Tx("Choose a folder or add files to build your play queue.", 17, Ui.B("#C6FFFFFF"), width: 450, wrap: true);
            if (IsLoaded) Focus.Focus(Math.Min(focus, Focus.Items.Count - 1), silent: true);
            _playingIndex = -1;
        }

        if (_playingIndex >= 0 && _playingIndex < _trackRows.Count)
        {
            _trackRows[_playingIndex].Icon = "music";
            _trackRows[_playingIndex].InvalidateVisual();
        }
        _playingIndex = music.IsPlaying ? music.CurrentIndex : -1;
        if (_playingIndex >= 0 && _playingIndex < _trackRows.Count)
        {
            _trackRows[_playingIndex].Icon = music.IsPaused ? "pause" : "play";
            _trackRows[_playingIndex].InvalidateVisual();
        }
        var track = music.CurrentTrack;
        _cover.Source = BitmapCache.Get(track?.CoverPath);
        _title.Text = track?.Title ?? "No track selected";
        _subtitle.Text = track == null ? "Your library is empty" : $"{track.Artist} · {track.Album}";
        _status.Text = music.IsLoading ? "Scanning for music…" : $"{music.StatusText}  ·  Volume {Shell.Store.Settings.MusicVolume:P0}";
        bool playing = music.IsPlaying && !music.IsPaused;
        _play.Title = playing ? "Pause" : "Play";
        _play.Icon = playing ? "pause" : "play";
        _shuffle.Value = music.Shuffle ? "On" : "Off";
        _repeat.Value = music.Repeat.ToString();
        _play.InvalidateVisual();
        _shuffle.InvalidateVisual();
        _repeat.InvalidateVisual();
        Tick();
    }

    private async void ChooseFolder()
    {
        var folder = await Shell.PickFolderAsync("Choose a music folder");
        if (folder != null) await Shell.Music.LoadFolderAsync(folder);
    }

    private async void AddFiles()
    {
        var paths = await Shell.PickFilesAsync("Add music files", "*.mp3", "*.flac", "*.wav", "*.ogg", "*.oga", "*.opus", "*.m4a", "*.aac", "*.wma", "*.mp4");
        if (paths.Count > 0) await Shell.Music.AddFilesAsync(paths);
    }

    private RowVisual AddButton(string title, string icon, Action activate, double x, double y, double width)
    {
        var list = new ListColumn(Focus, width, Shell.PlaySound) { DesignX = x, DesignY = y };
        RowVisual visual = null!;
        list.AddRow(title, icon: icon, activate: activate, height: 49,
            configure: row => { row.TitleSize = 15; visual = row; });
        Add(list.Canvas, x, y, width, 49);
        return visual;
    }

    private void Add(Control control, double x, double y, double width, double height)
    {
        Ui.Place(control, x, y, width, height);
        Children.Add(control);
    }
}
