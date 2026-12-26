using Avalonia.Input;
using DashX360.Linux.Core;

namespace DashX360.Linux.Views;

/// <summary>Overlay base that lets Up/Down leave a focused text field.</summary>
public abstract class FieldOverlayBase : OverlayBase
{
    protected FieldOverlayBase(MainWindow shell) : base(shell) { }

    public override bool HandleKey(KeyEventArgs e)
    {
        if (e.Source is Avalonia.Controls.TextBox && (e.Key == Key.Up || e.Key == Key.Down))
        {
            Handle(e.Key == Key.Up ? DashboardAction.Up : DashboardAction.Down);
            return true;
        }
        return false;
    }
}
