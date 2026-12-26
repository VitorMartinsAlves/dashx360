using Avalonia.Threading;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Views;

public sealed partial class MainWindow
{
    private Avalonia.Controls.WindowState _stateBeforeGame = Avalonia.Controls.WindowState.Normal;
    private bool _minimizedForGame;

    public string ControllerSummary
    {
        get
        {
            if (!_controller.SdlReady) return "SDL2 unavailable";
            return _controller.IsConnected
                ? (_controller.ControllerName.Length > 0 ? _controller.ControllerName : "Controller connected")
                : "No controller";
        }
    }

    public string ResolveProfilePicturePath()
    {
        return _store.ResolveGamerPicture(_store.Profile.GamerPicturePath) ?? string.Empty;
    }

    private void HookLauncherEvents()
    {
        _launcher.GameStarted += game => Dispatcher.UIThread.Post(() => OnGameStarted(game));
        _launcher.GameExited += (game, elapsed) => Dispatcher.UIThread.Post(() => OnGameExited(game, elapsed));
    }

    private void OnGameStarted(GameMetadata game)
    {
        if (!_revealed) return;
        ShowToast("Launching " + game.Title, game.IsSteamGame ? "Steam · " + game.SteamAppId : "Game started", "play");
        if (_store.Settings.MinimizeOnGameLaunch && !_forceWindowed && WindowState != Avalonia.Controls.WindowState.Minimized)
        {
            _stateBeforeGame = WindowState;
            _minimizedForGame = true;
            DispatcherTimer.RunOnce(() =>
            {
                try { if (_minimizedForGame) WindowState = Avalonia.Controls.WindowState.Minimized; } catch { }
            }, TimeSpan.FromMilliseconds(900));
        }
    }

    private void OnGameExited(GameMetadata game, TimeSpan elapsed)
    {
        if (!_revealed) return;
        string played = elapsed.TotalSeconds > 3 ? " · Played " + Ui.FormatPlaytime(elapsed) : "";
        ShowToast("Game closed", game.Title + played, "gamepad");
        if (_minimizedForGame)
        {
            _minimizedForGame = false;
            try
            {
                WindowState = _store.Settings.StartFullscreen && !_forceWindowed
                    ? Avalonia.Controls.WindowState.FullScreen
                    : Avalonia.Controls.WindowState.Normal;
                Activate();
            }
            catch { }
        }
        _overlay?.RefreshData();
    }

    private void ClearMinimizedFlag()
    {
        _minimizedForGame = false;
    }

    public bool LaunchGame(GameMetadata game, bool closeOverlays = false)
    {
        MarkActivity();
        _audio.Play("select");
        var result = _launcher.Launch(game);
        if (!result.Ok)
        {
            _audio.Play("back");
            ShowToast("Launch failed", result.Message, "warning");
            return false;
        }
        if (closeOverlays) CloseAllOverlays();
        return true;
    }

    public void OpenTrayFromAnywhere() => OpenTray();

    public void ToggleFavorite(GameMetadata game)
    {
        game.IsFavorite = !game.IsFavorite;
        _store.SaveLibrary();
        _audio.Play(game.IsFavorite ? "select" : "back");
        ShowToast(game.IsFavorite ? "Pinned to favorites" : "Removed from favorites", game.Title, "pin");
        _overlay?.RefreshData();
        RefreshBladesVisual();
    }

    public void PinToTray(GameMetadata game)
    {
        bool already = string.Equals(_store.Settings.OpenTrayGameId, game.Id, StringComparison.Ordinal);
        _store.Settings.OpenTrayGameId = already ? string.Empty : game.Id;
        _store.SaveSettings();
        _audio.Play("select");
        ShowToast(already ? "Removed from Open Tray" : "Placed in Open Tray",
            already ? game.Title + " is no longer in the disc tray." : game.Title + " will launch from Open Tray.", "disc");
        _overlay?.RefreshData();
    }

    public bool IsInTray(GameMetadata game) =>
        string.Equals(_store.Settings.OpenTrayGameId, game.Id, StringComparison.Ordinal);

    public void RemoveGame(GameMetadata game)
    {
        _store.Library.Games.Remove(game);
        if (string.Equals(_store.Settings.OpenTrayGameId, game.Id, StringComparison.Ordinal))
        {
            _store.Settings.OpenTrayGameId = string.Empty;
            _store.SaveSettings();
        }
        _store.SaveLibrary();
        _audio.Play("back");
        ShowToast("Game removed", game.Title + " was removed from your library.", "check");
        RefreshTabContentsPublic();
        _overlay?.RefreshData();
        RefreshBladesVisual();
    }

    public void RefreshTabContentsPublic()
    {
        try { RefreshTabContents(); } catch (Exception ex) { AppLog.Error("RefreshTabContents", ex); }
    }

    public void RefreshBladesVisual()
    {
        try { _blades?.RefreshProfile(); } catch { }
    }

    public void OpenBladeTarget(string target)
    {
        switch (target)
        {
            case "My Games": OpenMyGames("all"); break;
            case "Achievements": OpenGuide("achievements"); break;
            case "Played Games": OpenMyGames("recent"); break;
            default: OpenMyGames("all"); break;
        }
    }

    private void OnWindowKeyDownOverride()
    {
        // Placeholder for future key customization.
    }
}
