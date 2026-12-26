using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public sealed class BootOverlay : Canvas
{
    private const int FrameWidth = 640;
    private const int FrameHeight = 360;
    private readonly MainWindow _shell;
    private readonly Action _onComplete;
    private readonly CancellationTokenSource _cancellation = new(TimeSpan.FromSeconds(15));
    private readonly Image _video = new() { Stretch = Stretch.Fill };
    private readonly Control _mark;
    private bool _finished;

    public BootOverlay(MainWindow shell, Action onComplete)
    {
        _shell = shell;
        _onComplete = onComplete;
        Width = Ui.W;
        Height = Ui.H;
        Background = Brushes.Black;
        var orb = Ui.Img("Assets/Misc/SignIn/xbox-orb.png");
        _mark = orb.Source != null ? orb : new IconTile { Icon = "gamepad", Color = Color.Parse("#3E8656"), Circle = true };
        Ui.Place(_mark, 558, 230, 164, 164);
        Children.Add(_mark);
        var label = Ui.Tx("DashX360", 36, Brushes.White, FontWeight.Light, 360, TextAlignment.Center);
        Ui.Place(label, 460, 420);
        Children.Add(label);
        Ui.Place(_video, 0, 0, Ui.W, Ui.H);
        Children.Add(_video);
        var prompt = PromptBadge.Button("A", Colors.ForestGreen, "Skip");
        Ui.Place(prompt, 1100, 646);
        Children.Add(prompt);
        PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) Skip();
        };
    }

    public async void Start()
    {
        var token = _cancellation.Token;
        try
        {
            if (!_shell.Store.Settings.EnableFakeLoading) return;
            bool blades = _shell.Store.Settings.DashboardStartup.Equals("Blades", StringComparison.OrdinalIgnoreCase);
            var path = AppPaths.FindAsset(blades ? "Assets/Boot/Blades Startup.mp4" : "Assets/Boot/Boot Screen.mp4");
            var ffmpeg = AudioEngine.FindTool("ffmpeg");
            if (path == null || ffmpeg == null)
            {
                var scale = new ScaleTransform(.75, .75);
                _mark.RenderTransform = scale;
                Anim.Run(620, progress =>
                {
                    _mark.Opacity = progress;
                    scale.ScaleX = scale.ScaleY = .75 + .25 * progress;
                });
                await Task.Delay(900, token);
                return;
            }

            var start = new ProcessStartInfo(ffmpeg) { RedirectStandardOutput = true };
            foreach (var argument in new[] { "-nostdin", "-loglevel", "error", "-re", "-i", path,
                "-an", "-vf", $"fps=24,scale={FrameWidth}:{FrameHeight}", "-pix_fmt", "bgra",
                "-threads", "1", "-f", "rawvideo", "pipe:1" })
                start.ArgumentList.Add(argument);

            using var process = Process.Start(start) ?? throw new InvalidOperationException("FFmpeg did not start.");
            using var frame = new WriteableBitmap(new PixelSize(FrameWidth, FrameHeight), new Vector(96, 96),
                PixelFormat.Bgra8888, AlphaFormat.Opaque);
            var pixels = new byte[FrameWidth * FrameHeight * 4];
            try
            {
                while (true)
                {
                    await process.StandardOutput.BaseStream.ReadExactlyAsync(pixels, token);
                    token.ThrowIfCancellationRequested();
                    using (var buffer = frame.Lock())
                    {
                        for (int row = 0; row < FrameHeight; row++)
                            Marshal.Copy(pixels, row * FrameWidth * 4, buffer.Address + row * buffer.RowBytes, FrameWidth * 4);
                    }
                    _video.Source = frame;
                    _video.InvalidateVisual();
                }
            }
            catch (EndOfStreamException)
            {
                await process.WaitForExitAsync(token);
                if (process.ExitCode != 0) throw new InvalidOperationException($"FFmpeg exited with code {process.ExitCode}.");
            }
            finally
            {
                _video.Source = null;
                if (!process.HasExited) process.Kill();
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { AppLog.Error("Boot playback", ex); }
        finally
        {
            Finish(reveal: true);
            _cancellation.Dispose();
        }
    }

    public void Skip() => Finish(reveal: true);
    public void Cancel() => Finish(reveal: false);

    private void Finish(bool reveal)
    {
        if (_finished) return;
        _finished = true;
        _cancellation.Cancel();
        if (reveal) _onComplete();
    }
}
