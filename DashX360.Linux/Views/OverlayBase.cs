using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using DashX360.Linux.Controls;
using DashX360.Linux.Core;

namespace DashX360.Linux.Views;

/// <summary>Base class for full-screen Metro overlays (My Games, Guide, Details, Music, etc.).</summary>
public abstract class OverlayBase : Canvas
{
    protected MainWindow Shell { get; }
    public new FocusGroup Focus { get; } = new();
    public int SavedFocus { get; private set; }
    public virtual bool WrapNavigation => true;
    public virtual bool CloseOnBack => true;
    public virtual bool PlayFocusSound => true;
    public virtual string SoundScope => "guide";

    protected OverlayBase(MainWindow shell)
    {
        Shell = shell;
        Width = 1280;
        Height = 720;
        ClipToBounds = true;
        Background = Brushes.Transparent;
        Focus.PlaySound = name => { if (PlayFocusSound) Shell.PlaySound(SoundScope == "guide" ? "guide-hover" : "focus"); };
        Focus.SelectionChanged = item =>
        {
            try { item.BringIntoView(); } catch { }
            if (item.OnSelected == null)
            {
                try { Avalonia.Controls.TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus(); } catch { }
            }
        };
    }

    public virtual void OnOpened()
    {
        if (Focus.Items.Count > 0)
        {
            var idx = Math.Clamp(SavedFocus, 0, Focus.Items.Count - 1);
            Focus.Focus(idx, silent: true);
        }
    }

    public virtual void OnClosed()
    {
        SavedFocus = Math.Max(0, Focus.Index);
    }

    public virtual void Handle(DashboardAction action)
    {
        switch (action)
        {
            case DashboardAction.Up:
            case DashboardAction.Down:
            case DashboardAction.Left:
            case DashboardAction.Right:
                if (Focus.Current?.ActionInterceptor?.Invoke(action) == true) return;
                Focus.Move(action, WrapNavigation);
                break;
            case DashboardAction.Accept:
                if (Focus.Current?.ActionInterceptor?.Invoke(action) == true) return;
                Focus.Current?.Activate();
                break;
            case DashboardAction.Details:
                Focus.Current?.FireDetails();
                break;
            case DashboardAction.Secondary:
                Focus.Current?.FireSecondary();
                break;
        }
    }

    /// <summary>Return true to consume Back (e.g. navigating to a parent screen inside the overlay).</summary>
    public virtual bool HandleBack() => false;

    /// <summary>Return true when the overlay consumed the key (e.g. Enter in a TextBox).</summary>
    public virtual bool HandleKey(KeyEventArgs e) => false;

    public virtual void RefreshData() { }
}

public static class OverlayVisuals
{
    public static Color Green => Color.FromRgb(4, 150, 34);
    public static Color DeepGreen => Color.FromRgb(2, 106, 22);

    public static IBrush AccentGradient => Ui.VGradient(Color.Parse("#FF13A538"), Color.Parse("#FF047A1E"));

    public static Control PromptStrip(params (string letter, Color color, string label)[] items)
    {
        var panel = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 22 };
        foreach (var item in items)
        {
            panel.Children.Add(PromptBadge.Button(item.letter, item.color, item.label, 17));
        }
        return panel;
    }

    public static Control PromptDot(string letter, Color color, string label)
    {
        return PromptBadge.Button(letter, color, label, 17);
    }
}
