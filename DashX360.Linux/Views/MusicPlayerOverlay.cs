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
    private readonly TextBlock _title = Ui.Tx("", 21, Ui.B("#55595C"));
    private readonly TextBlock _subtitle = Ui.Tx("", 15, Ui.B("#55595C"));
    private readonly TextBlock _status = Ui.Tx("", 15, Ui.B("#55595C"));
    private readonly TextBlock _time = Ui.Tx("", 16, Ui.B("#55595C"), align: TextAlignment.Right);
    private readonly ProgressBar _progress = new() { Maximum = 1, Foreground = Ui.B("#6D7173"), Background = Ui.B("#B5BABB") };
    private readonly VisualizerControl _visualizer;
    private readonly ScrollViewer _queue = new() { VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Top };
    private readonly DispatcherTimer _animation = new() { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly List<TileButton> _controls;
    private MusicTrack[]? _tracks;
    private readonly TextBlock _play;
    private readonly TextBlock _shuffle;
    private readonly TextBlock _repeat;
    private Canvas? _fullVisualizer;
    private readonly List<RowVisual> _trackRows = new();
    private int _playingIndex = -1;

    public MusicPlayerOverlay(MainWindow shell) : base(shell)
    {
        OverlayKit.AddBackdrop(this, .76, radial: false);
        Add(Ui.Tx("Music Player", 32, Ui.B("#F2FFFFFF"), FontWeight.Light), 148, 52, 380, 42);
        Add(Ui.Box(null, Ui.B("#EEF0F2F1")), 200, 119, 440, 482);
        Add(Ui.Box(null, Ui.B("#D9AEB4B7")), 640, 119, 440, 482);
        _play = AddButton("Play", Shell.Music.PlayPause, 226, 137, 65);
        AddButton("Prev", Shell.Music.Previous, 296, 137, 62);
        AddButton("Stop", () => Shell.Music.Stop(), 363, 137, 62);
        AddButton("Next", () => Shell.Music.Next(), 430, 137, 62);
        _shuffle = AddButton("Shuffle", Shell.Music.ToggleShuffle, 497, 137, 117);
        _repeat = AddButton("Repeat", Shell.Music.CycleRepeat, 226, 185, 117);
        AddButton("Choose folder", ChooseFolder, 350, 185, 132);
        AddButton("Add files", AddFiles, 489, 185, 125);
        var placeholder = new IconTile { Icon = "music", Color = Color.Parse("#617D68"), IconScale = .40 };
        Add(placeholder, 226, 239, 68, 68);
        Add(_cover, 226, 239, 68, 68);
        Add(_title, 309, 247, 303, 30);
        Add(_subtitle, 309, 279, 303, 22);
        _visualizer = new VisualizerControl(shell.Audio.GetSpectrum, () => shell.Audio.MusicActive && !shell.Music.IsPaused);
        Add(Ui.Box(null, Ui.B("#253234")), 226, 364, 388, 128);
        Add(_visualizer, 226, 364, 388, 128);
        _animation.Tick += (_, _) => _visualizer.Tick();
        Add(_progress, 226, 319, 388, 8);
        _progress.PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(_progress).Properties.IsLeftButtonPressed)
                shell.Music.SeekFraction(e.GetPosition(_progress).X / _progress.Bounds.Width);
        };
        Add(_time, 420, 333, 194, 20);
        Add(Ui.Box(null, Ui.B("#E2E5E4")), 226, 500, 388, 81);
        Add(_status, 244, 530, 183, 22);
        AddButton("Vol −", () => AdjustVolume(-.05), 435, 521, 70);
        AddButton("Vol +", () => AdjustVolume(.05), 514, 521, 70);
        _controls = Focus.Items.ToList();
        Add(Ui.Tx("Play queue", 22, Ui.B("#55595C"), FontWeight.Light), 670, 131, 380, 35);
        _queue.HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled;
        Add(_queue, 650, 176, 421, 411);
        OverlayKit.AddFooter(this, ("A", Colors.ForestGreen, "Select"), ("B", Colors.IndianRed, "Back"),
            ("X", Colors.SteelBlue, "Visualizer"), ("LT", Colors.ForestGreen, "Seek −10s"), ("RT", Colors.ForestGreen, "Seek +10s"));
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
        if (_fullVisualizer != null) ToggleVisualizer();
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
            case DashboardAction.Details: ToggleVisualizer(); break;
            default:
                if (_fullVisualizer == null) base.Handle(action);
                break;
        }
    }

    public override bool HandleBack()
    {
        if (_fullVisualizer == null) return false;
        ToggleVisualizer();
        return true;
    }

    private void ToggleVisualizer()
    {
        if (_fullVisualizer == null)
        {
            _fullVisualizer = new Canvas { Background = Ui.B("#101816") };
            Children.Remove(_visualizer);
            Ui.Place(_visualizer, 80, 122, 1120, 480);
            _fullVisualizer.Children.Add(_visualizer);
            OverlayKit.AddFooter(_fullVisualizer, ("B", Colors.IndianRed, "Back"));
            Add(_fullVisualizer, 0, 0, 1280, 720);
            return;
        }
        _fullVisualizer.Children.Remove(_visualizer);
        Children.Remove(_fullVisualizer);
        _fullVisualizer = null;
        Add(_visualizer, 226, 364, 388, 128);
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
            var queue = new ListColumn(Focus, 410, Shell.PlaySound) { DesignX = 650, DesignY = 176, Spacing = 0 };
            for (int i = 0; i < tracks.Count; i++)
            {
                int index = i;
                var item = tracks[i];
                queue.AddRow(item.Title, item.Artist, "music", () => music.PlayIndex(index),
                    value: Ui.FormatTime(item.Duration.TotalSeconds), height: 48,
                    configure: row => { row.ClassicGuide = true; _trackRows.Add(row); });
            }
            _queue.Content = tracks.Count > 0 ? queue.Canvas :
                Ui.Tx("Choose a folder or add files to build your play queue.", 17, Ui.B("#55595C"), width: 365, wrap: true);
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
        _play.Text = playing ? "Pause" : "Play";
        _shuffle.Text = music.Shuffle ? "Shuffle on" : "Shuffle off";
        _repeat.Text = "Repeat: " + music.Repeat;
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

    private void AdjustVolume(double delta)
    {
        Shell.Store.Settings.MusicVolume = Math.Clamp(Shell.Store.Settings.MusicVolume + delta, 0, 1);
        Shell.Store.SaveSettings();
        RefreshData();
    }

    private TextBlock AddButton(string title, Action activate, double x, double y, double width)
    {
        var label = Ui.Tx(title, 16, Ui.B("#333333"), FontWeight.SemiBold, align: TextAlignment.Center);
        var button = new TileButton(label, Ui.B("#E8ECEC"), 1)
        {
            SoftFocus = true,
            DesignBounds = new Rect(x, y, width, 38)
        };
        button.OnFocus = () => Focus.FocusItem(button);
        button.Activated = activate;
        button.FocusVisualChanged = focused =>
        {
            button.Background = focused ? Ui.B(Ui.AccentColor(Shell.Store.Settings.DashboardTileColor)) : Ui.B("#E8ECEC");
            label.Foreground = focused ? Brushes.White : Ui.B("#333333");
        };
        Add(button, x, y, width, 38);
        Focus.Add(button);
        return label;
    }

    private void Add(Control control, double x, double y, double width, double height)
    {
        Ui.Place(control, x, y, width, height);
        Children.Add(control);
    }
}
