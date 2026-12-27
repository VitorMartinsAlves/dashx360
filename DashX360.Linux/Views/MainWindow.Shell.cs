using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using DashX360.Linux.Core;

namespace DashX360.Linux.Views;

public sealed partial class MainWindow
{
    public void RefreshTabContents()
    {
        for (int i = 0; i < 8; i++)
        {
            _tabSavedFocus[i] = Math.Max(0, _tabFocus[i].Index);
            _tabFocus[i].Clear();
        }
        _tabViews[0] = BuildBingTab(_tabFocus[0]);
        _tabViews[1] = BuildHomeTab(_tabFocus[1]);
        _tabViews[2] = BuildSocialTab(_tabFocus[2]);
        _tabViews[3] = BuildVideoTab(_tabFocus[3]);
        _tabViews[4] = BuildGamesTab(_tabFocus[4]);
        _tabViews[5] = BuildMusicTab(_tabFocus[5]);
        _tabViews[6] = BuildAppsTab(_tabFocus[6]);
        _tabViews[7] = BuildSettingsTab(_tabFocus[7]);
        _contentHost.Children.Clear();
        for (int i = 0; i < 8; i++)
        {
            _contentHost.Children.Add(_tabViews[i]);
        }
        _tabTransition++;
        LayoutMetroPreviews();
        if (_tabFocus[_tab].Items.Count > 0)
        {
            int idx = Math.Clamp(_tabSavedFocus[_tab], 0, _tabFocus[_tab].Items.Count - 1);
            _tabFocus[_tab].Focus(idx, silent: true);
        }
    }

    public void ApplyTileAccentColor()
    {
        RefreshTabContents();
        UpdateBackground();
    }

    public void ApplyWindowModeFromSettings()
    {
        if (_forceWindowed) return;
        WindowState = _store.Settings.StartFullscreen ? WindowState.FullScreen : WindowState.Normal;
    }

    public void ApplyImportedSettings()
    {
        _inBlades = WantsBlades;
        if (_inBlades) GetBladesView().SetBlade(_bladeIndex, animate: false);
        _bladesHost.IsVisible = _inBlades;
        _metroLayer.IsVisible = !_inBlades;
        ApplyTabChrome(_tab, silent: true);
        ApplyWindowModeFromSettings();
    }

    private void StartBootSequence()
    {
        _bootHost.IsVisible = true;
        _bootHost.Children.Clear();
        _boot = new BootOverlay(this, () =>
        {
            RevealDashboard(playStartup: true);
            ProcessDebugArgs();
        });
        _bootHost.Children.Add(_boot);
        _boot.Start();
    }
}
