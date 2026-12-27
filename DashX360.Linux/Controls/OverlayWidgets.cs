using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace DashX360.Linux.Controls;

/// <summary>Generic list row with Xbox-style white highlight when focused.</summary>
public sealed class RowVisual : Control
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? AvatarPath { get; set; }
    public bool IsHighlighted { get; set; }
    public bool ShowChevron { get; set; }
    public bool ShowSeparator { get; set; } = true;
    public double Progress { get; set; } = -1;
    public bool? ToggleState { get; set; }
    public Color Accent { get; set; } = Color.FromRgb(4, 150, 34);
    public double TitleSize { get; set; } = 20;
    public double Inset { get; set; } = 0;
    public bool Dimmed { get; set; }
    public string? Badge { get; set; }
    public bool ClassicGuide { get; set; }
    public bool GoldenGuide { get; set; }

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 2 || h <= 2) return;
        if (ClassicGuide || GoldenGuide)
        {
            var foreground = IsHighlighted && !GoldenGuide ? Brushes.White : Ui.B("#333638");
            var surface = GoldenGuide
                ? (IsHighlighted ? Ui.HGradient(Color.Parse("#FFF7F8CE"), Color.Parse("#B5FFFFD7")) : Ui.B("#18FFFFFF"))
                : (IsHighlighted ? Ui.B(Accent) : Ui.B("#E5EAEB"));
            ctx.FillRectangle(surface, new Rect(0, 0, w, h));
            ctx.DrawLine(new Pen(Ui.B(GoldenGuide ? "#6A7E6123" : "#C0C8CA"), 1), new Point(0, h - .5), new Point(w, h - .5));
            Draw.TextAt(ctx, Title, 18, (h - 24) / 2, 20, foreground, FontWeight.SemiBold, w - 106);
            if (Icon != null) IconRenderer.Draw(ctx, Icon, w - 25, h / 2, 18, foreground);
            if (Value.Length > 0) Draw.TextAt(ctx, Value, w - 110, (h - 24) / 2, 19, foreground, maxWidth: 61, align: TextAlignment.Right);
            return;
        }

        if (IsHighlighted)
        {
            ctx.FillRectangle(Ui.VGradient(Color.Parse("#FAFFFFFF"), Color.Parse("#E8F6F6F6")), new Rect(0, 0, w, h), 5, 5);
            var accentStrip = new Rect(0, 5, 3.5, h - 10);
            ctx.FillRectangle(Ui.B(Accent), accentStrip, 1.5, 1.5);
        }
        else
        {
            ctx.FillRectangle(Ui.B("#2E0B0E10"), new Rect(0, 0, w, h), 4, 4);
            if (ShowSeparator)
                ctx.DrawLine(new Pen(Ui.B("#22FFFFFF"), 1), new Point(12, h - 0.5), new Point(w - 12, h - 0.5));
        }

        var titleColor = IsHighlighted ? Color.Parse("#FF111416") : Color.Parse("#FFF2F4F5");
        var subColor = IsHighlighted ? Color.Parse("#B0111416") : Color.Parse("#B8FFFFFF");
        var valueColor = IsHighlighted ? Color.Parse("#FF1D3E24") : Color.Parse("#DDFFFFFF");
        bool hasGraphic = !string.IsNullOrEmpty(Icon) || !string.IsNullOrEmpty(AvatarPath);
        double textX = Inset + (hasGraphic ? 68 : 26);
        double rightReserve = 22;
        if (ShowChevron) rightReserve += 34;

        IBrush valueBrush = new SolidColorBrush(valueColor);
        if (!string.IsNullOrEmpty(Value))
        {
            var vft = Draw.Text(Value, 16.5, valueBrush, FontWeight.SemiBold);
            double vx = w - 20 - (ShowChevron ? 30 : 0) - vft.Width;
            ctx.DrawText(vft, new Point(Math.Max(textX + 80, vx), (h - vft.Height) / 2));
        }
        if (ToggleState.HasValue)
        {
            bool on = ToggleState.Value;
            double tw = 44, th = 24;
            double tx = w - 26 - tw - (ShowChevron ? 30 : 0);
            double ty = (h - th) / 2;
            var trackBrush = on
                ? (IsHighlighted ? Ui.B(Accent) : Ui.B(Accent))
                : (IsHighlighted ? Ui.B("#FFB9C0C3") : Ui.B("#66FFFFFF"));
            ctx.FillRectangle(trackBrush, new Rect(tx, ty, tw, th), th / 2, th / 2);
            double kx = on ? tx + tw - th + 2 : tx + 2;
            ctx.DrawEllipse(Brushes.White, null, new Point(kx + (th - 4) / 2, ty + th / 2 - 1), (th - 4) / 2, (th - 4) / 2 + 0.5);
        }
        if (!string.IsNullOrEmpty(Badge))
        {
            var bft = Draw.Text(Badge, 14, IsHighlighted ? Ui.B("#FF101214") : Brushes.White, FontWeight.Bold);
            double bw = Math.Max(26, bft.Width + 14);
            double bx = w - 22 - bw - (ShowChevron ? 28 : 0);
            var pill = new Rect(bx, (h - 24) / 2, bw, 24);
            ctx.FillRectangle(IsHighlighted ? Ui.B("#1C1F22") : Ui.B("#55FFFFFF"), pill, 12, 12);
            ctx.DrawText(bft, new Point(bx + (bw - bft.Width) / 2, (h - bft.Height) / 2));
        }
        if (ShowChevron)
        {
            var pen = new Pen(new SolidColorBrush(IsHighlighted ? Color.Parse("#FF111416") : Color.Parse("#CCFFFFFF")), 2.4, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
            var cx = w - 30;
            var cy = h / 2;
            var g = new StreamGeometry();
            using (var gc = g.Open())
            {
                gc.BeginFigure(new Point(cx - 4, cy - 7), false);
                gc.LineTo(new Point(cx + 3, cy));
                gc.LineTo(new Point(cx - 4, cy + 7));
                gc.EndFigure(false);
            }
            ctx.DrawGeometry(null, pen, g);
        }

        if (!string.IsNullOrEmpty(AvatarPath))
        {
            var bmp = BitmapCache.Get(AvatarPath);
            var cx = Inset + 37;
            var cy = h / 2;
            ctx.DrawEllipse(Ui.B("#FF2C6A2C"), new Pen(IsHighlighted ? Ui.B("#FF111416") : Ui.B("#66FFFFFF"), 1.5), new Point(cx, cy), 21, 21);
            if (bmp != null)
            {
                using (ctx.PushClip(new RoundedRect(new Rect(cx - 19, cy - 19, 38, 38), 19)))
                    Draw.DrawImageCover(ctx, bmp, new Rect(cx - 19, cy - 19, 38, 38));
            }
            else
            {
                IconRenderer.Draw(ctx, "person", cx, cy, 22, IsHighlighted ? Ui.B("#FF14181B") : Brushes.White);
            }
        }
        else if (!string.IsNullOrEmpty(Icon))
        {
            var iconBrush = IsHighlighted ? new SolidColorBrush(Color.Parse("#FF14181B")) : new SolidColorBrush(Color.FromArgb(Dimmed ? (byte)90 : (byte)255, 255, 255, 255));
            IconRenderer.Draw(ctx, Icon, Inset + 37, h / 2, 28, iconBrush, IsHighlighted ? Ui.B("#F8F9F9") : Ui.B("#202426"));
        }

        double avail = Math.Max(40, w - textX - rightReserve - (string.IsNullOrEmpty(Value) && !ToggleState.HasValue && string.IsNullOrEmpty(Badge) ? 0 : 120));
        double ts = TitleSize;
        var tft = Draw.Text(Title, ts, new SolidColorBrush(titleColor), FontWeight.Medium, avail + 120);
        if (string.IsNullOrEmpty(Subtitle))
        {
            ctx.DrawText(tft, new Point(textX, (h - tft.Height) / 2));
        }
        else
        {
            ctx.DrawText(tft, new Point(textX, h / 2 - tft.Height - 2));
            var sft = Draw.Text(Subtitle, 14.5, new SolidColorBrush(subColor), FontWeight.Normal, avail + 120);
            ctx.DrawText(sft, new Point(textX, h / 2 + 2));
        }

        if (Progress >= 0)
        {
            double bx = textX, by = h - 15, bw = Math.Max(60, w - textX - 110), bh = 4.5;
            ctx.FillRectangle(new SolidColorBrush(IsHighlighted ? Color.FromArgb(46, 0, 0, 0) : Color.FromArgb(64, 255, 255, 255)), new Rect(bx, by, bw, bh), 2.25, 2.25);
            ctx.FillRectangle(new SolidColorBrush(Accent), new Rect(bx, by, bw * Math.Clamp(Progress, 0, 1), bh), 2.25, 2.25);
        }
    }
}

/// <summary>Plain custom-drawn control with a render callback (for badges, chrome, etc.).</summary>
public sealed class CustomControl : Control
{
    public Action<DrawingContext, double, double>? RenderAction { get; set; }
    public Action<double>? TickAction { get; set; }
    public void Tick() => TickAction?.Invoke(Bounds.Width);
    public override void Render(DrawingContext ctx)
    {
        RenderAction?.Invoke(ctx, Bounds.Width, Bounds.Height);
    }
}

/// <summary>Rounded gradient icon tile used in toasts and headers.</summary>
public sealed class IconTile : Control
{
    public string? Icon { get; set; }
    public Color Color { get; set; } = Color.FromRgb(4, 150, 34);
    public double Radius { get; set; } = 10;
    public double IconScale { get; set; } = 0.5;
    public bool Circle { get; set; }
    public bool DrawBackground { get; set; } = true;

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 1 || h <= 1) return;
        var top = Ui.Blend(Color, Colors.White, 0.16);
        var bottom = Ui.Blend(Color, Colors.Black, 0.28);
        if (DrawBackground)
        {
            var r = Circle ? Math.Min(w, h) / 2 : Radius;
            ctx.DrawRectangle(Ui.VGradient(top, bottom), new Pen(new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), 1), new Rect(0.5, 0.5, w - 1, h - 1), r, r);
        }
        if (!string.IsNullOrEmpty(Icon))
            IconRenderer.Draw(ctx, Icon, w / 2, h / 2, Math.Min(w, h) * IconScale, Brushes.White, Ui.B(bottom));
    }
}

/// <summary>Full-screen dark backdrop with a subtle Xbox green ambience.</summary>
public sealed class OverlayBackdrop : Control
{
    public double Darkness { get; set; } = 0.78;
    public string Tint { get; set; } = "#0B7A1E";
    public bool Radial { get; set; } = true;

    public override void Render(DrawingContext ctx)
    {
        double w = Bounds.Width, h = Bounds.Height;
        if (w <= 1 || h <= 1) return;
        var area = new Rect(0, 0, w, h);
        ctx.FillRectangle(new SolidColorBrush(Color.FromArgb((byte)(Darkness * 255), 8, 10, 12)), area);
        if (Radial)
        {
            var tint = Ui.C(Tint);
            for (int i = 4; i >= 1; i--)
            {
                double t = i / 4.0;
                var c = Color.FromArgb((byte)(16 * (1 - t) * Darkness + 3), tint.R, tint.G, tint.B);
                ctx.DrawEllipse(new SolidColorBrush(c), null, new Point(w * 0.32, h * 0.28), w * 0.55 * t, h * 0.55 * t);
            }
        }
        // Bottom vignette
        var g = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0.55, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
        };
        g.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0));
        g.GradientStops.Add(new GradientStop(Color.FromArgb(150, 0, 0, 0), 1));
        ctx.FillRectangle(g, area);
    }
}

/// <summary>Vertical list of focusable rows placed inside an optional ScrollViewer.</summary>
public sealed class ListColumn
{
    private readonly FocusGroup _group;
    private readonly Action<string>? _playSound;
    public Canvas Canvas { get; }
    public double Width { get; }
    public double Cursor { get; private set; }
    public double Spacing { get; set; } = 6;
    public double RowWidth { get; set; }
    public double DesignX { get; set; }
    public double DesignY { get; set; }

    public ListColumn(FocusGroup group, double width, Action<string>? playSound = null, double cursor = 0)
    {
        _group = group;
        _playSound = playSound;
        Width = width;
        RowWidth = width;
        Cursor = cursor;
        Canvas = new Canvas { Width = width };
    }

    public void Clear()
    {
        _group.Clear();
        Canvas.Children.Clear();
        Cursor = 0;
        Canvas.Height = 0;
    }

    public TileButton AddRow(string title, string? subtitle = null, string? icon = null, Action? activate = null,
        string? value = null, bool chevron = false, Action? details = null, Action? secondary = null,
        double height = 64, Action<RowVisual>? configure = null, Action? onFocus = null, bool guideSound = true,
        bool wrapTitle = false)
    {
        var visual = new RowVisual
        {
            Title = title,
            Subtitle = subtitle ?? string.Empty,
            Value = value ?? string.Empty,
            Icon = icon,
            ShowChevron = chevron
        };
        configure?.Invoke(visual);
        visual.Width = RowWidth;
        visual.Height = height;
        visual.IsHitTestVisible = false;
        var button = new TileButton(visual, Brushes.Transparent, 4, null, 0, true)
        {
            SoftFocus = true,
            DesignBounds = new Rect(DesignX, DesignY + Cursor, RowWidth, height),
            Width = RowWidth,
            Height = height
        };
        button.FocusVisualChanged = focused =>
        {
            visual.IsHighlighted = focused;
            visual.InvalidateVisual();
        };
        button.OnFocus = () =>
        {
            onFocus?.Invoke();
            _group.FocusItem(button);
        };
        button.Activated = () =>
        {
            if (guideSound) _playSound?.Invoke("guide-select");
            activate?.Invoke();
        };
        button.DetailsAction = details;
        button.SecondaryAction = secondary;
        Ui.Place(button, 0, Cursor);
        Canvas.Children.Add(button);
        _group.Add(button);
        Cursor += height + Spacing;
        Canvas.Height = Math.Max(0, Cursor - Spacing);
        return button;
    }

    public TileButton AddCustom(Control content, double height, Action? activate = null, Action? details = null, Action? secondary = null,
        Action<RowVisual>? configure = null, Action? onFocus = null, bool guideSound = true)
    {
        var button = new TileButton(content, Brushes.Transparent, 4, null, 0, true)
        {
            DesignBounds = new Rect(DesignX, DesignY + Cursor, RowWidth, height),
            Width = RowWidth,
            Height = height
        };
        button.OnFocus = () =>
        {
            onFocus?.Invoke();
            _group.FocusItem(button);
        };
        button.Activated = () =>
        {
            if (guideSound) _playSound?.Invoke("guide-select");
            activate?.Invoke();
        };
        button.DetailsAction = details;
        button.SecondaryAction = secondary;
        Ui.Place(button, 0, Cursor);
        Canvas.Children.Add(button);
        _group.Add(button);
        Cursor += height + Spacing;
        Canvas.Height = Math.Max(0, Cursor - Spacing);
        return button;
    }

    public ScrollViewer InScroll(double width, double height, bool hiddenBar = true)
    {
        var sv = new ScrollViewer
        {
            Width = width,
            Height = height,
            Content = Canvas,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = hiddenBar ? Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden : Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Background = Brushes.Transparent
        };
        return sv;
    }
}

public static class OverlayKit
{
    public static Color Green => Color.FromRgb(4, 150, 34);

    public static void AddBackdrop(Canvas overlay, double darkness = 0.80, string tint = "#0B7A1E", bool radial = true)
    {
        var bg = new OverlayBackdrop
        {
            Width = 1280, Height = 720, Darkness = darkness, Tint = tint, Radial = radial, IsHitTestVisible = false
        };
        Ui.Place(bg, 0, 0);
        overlay.Children.Add(bg);
    }

    public static Canvas AddTopBar(Canvas overlay, string title, string? subtitle = null, string? kicker = null, string? rightText = null, double y = 28)
    {
        double x = 66;
        double titleY = y;
        if (!string.IsNullOrWhiteSpace(kicker))
        {
            var k = Ui.ShadowTx(kicker.ToUpperInvariant(), 12.5, Ui.B("#B8FFFFFF"), FontWeight.SemiBold);
            k.LetterSpacing = 2.2;
            Ui.Place(k, x + 2, y);
            overlay.Children.Add(k);
            titleY += 20;
        }
        var t = Ui.ShadowTx(title, 34, Brushes.White, FontWeight.Light);
        Ui.Place(t, x, titleY);
        overlay.Children.Add(t);
        if (!string.IsNullOrWhiteSpace(subtitle))
        {
            var st = Ui.ShadowTx(subtitle, 15.5, Ui.B("#C4FFFFFF"));
            Ui.Place(st, x + 2, titleY + 46);
            overlay.Children.Add(st);
        }
        if (!string.IsNullOrWhiteSpace(rightText))
        {
            var rt = Ui.ShadowTx(rightText, 15, Ui.B("#B8FFFFFF"), FontWeight.Normal, null, 360, TextAlignment.Right);
            Ui.Place(rt, 850, titleY + 12, 360, 26);
            overlay.Children.Add(rt);
        }
        var line = new Border
        {
            Width = 1148,
            Height = 1,
            Background = Ui.HGradient(Color.FromArgb(120, 255, 255, 255), Color.FromArgb(0, 255, 255, 255)),
            IsHitTestVisible = false
        };
        Ui.Place(line, x, titleY + (string.IsNullOrWhiteSpace(subtitle) ? 50 : 76));
        overlay.Children.Add(line);
        return overlay;
    }

    public static void AddFooter(Canvas overlay, params (string letter, Color color, string label)[] prompts)
    {
        double x = 66;
        foreach (var p in prompts)
        {
            var badge = PromptBadge.Button(p.letter, p.color, p.label, 16.5);
            Ui.Place(badge, x, 674);
            overlay.Children.Add(badge);
            x += 32 + Draw.Text(p.label, 16.5, Brushes.White).Width + 26;
        }
    }

    public static Border Card(Control? child, double radius = 8, double alpha = 0.62)
    {
        return new Border
        {
            Background = new SolidColorBrush(Color.FromArgb((byte)(alpha * 255), 16, 18, 21)),
            BorderBrush = Ui.B("#26FFFFFF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(radius),
            Child = child,
            BoxShadow = new BoxShadows(new BoxShadow { Blur = 28, OffsetY = 8, Color = Color.FromArgb(90, 0, 0, 0) })
        };
    }

    public static TextBlock Label(string text, double size = 14, string color = "#CCFFFFFF") =>
        Ui.Tx(text, size, Ui.B(color), FontWeight.Medium);

    public static StackPanel FieldStack(string label, Control input, double width)
    {
        var sp = new StackPanel { Spacing = 4, Width = width };
        sp.Children.Add(Label(label, 13.5, "#CCFFFFFF"));
        if (input.Width == double.NaN || double.IsNaN(input.Width)) input.Width = width;
        sp.Children.Add(input);
        return sp;
    }

    public static Button PrimaryButton(string text, Action click, double width = 170, double height = 44)
    {
        var b = new Button
        {
            Content = text,
            Width = width,
            Height = height,
            FontFamily = Ui.Font,
            FontSize = 16,
            FontWeight = FontWeight.SemiBold,
            Foreground = Brushes.White,
            Background = Ui.VGradient(Color.Parse("#FF12A63B"), Color.Parse("#FF057A1E")),
            BorderBrush = Ui.B("#66FFFFFF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
        };
        b.Click += (_, _) => click();
        return b;
    }

    public static Button SecondaryButton(string text, Action click, double width = 170, double height = 44)
    {
        var b = new Button
        {
            Content = text,
            Width = width,
            Height = height,
            FontFamily = Ui.Font,
            FontSize = 16,
            FontWeight = FontWeight.Medium,
            Foreground = Brushes.White,
            Background = Ui.B("#33FFFFFF"),
            BorderBrush = Ui.B("#55FFFFFF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand)
        };
        b.Click += (_, _) => click();
        return b;
    }
}

public sealed class FieldHandle
{
    public TileButton Button = null!;
    public TextBox Box = null!;
    public RowVisual Visual = null!;
    internal bool Suppress;
    public string Text => Box.Text ?? string.Empty;
    public void SetText(string value)
    {
        Suppress = true;
        Box.Text = value;
        Suppress = false;
    }
}

/// <summary>Form/list builder that mixes editable text fields with focusable rows.</summary>
public sealed class FormList
{
    private readonly FocusGroup _group;
    private readonly Action<string>? _playSound;
    public Canvas Canvas { get; }
    public double Width { get; }
    public double Cursor { get; private set; }
    public double Spacing { get; set; } = 6;
    public double DesignX { get; set; }
    public double CursorX { get; set; }

    public FormList(FocusGroup group, double width, Action<string>? playSound = null)
    {
        _group = group;
        _playSound = playSound;
        Width = width;
        Canvas = new Canvas { Width = width };
    }

    private void Advance(double height)
    {
        Cursor += height + Spacing;
        Canvas.Height = Math.Max(0, Cursor - Spacing);
    }

    private TileButton Wrap(Control content, double height, Action? activate, Action? details, Action? secondary, bool guideSound)
    {
        var button = new TileButton(content, Brushes.Transparent, 4, null, 0, true)
        {
            SoftFocus = true,
            Width = Width,
            Height = height,
            DesignBounds = new Rect(DesignX + CursorX, Cursor, Width, height)
        };
        Ui.Place(button, CursorX, Cursor);
        Canvas.Children.Add(button);
        _group.Add(button);
        button.Activated = () =>
        {
            if (guideSound) _playSound?.Invoke("guide-select");
            activate?.Invoke();
        };
        button.DetailsAction = details;
        button.SecondaryAction = secondary;
        Advance(height);
        return button;
    }

    public FieldHandle AddField(string label, string value, string placeholder, Action<string> onChanged, Action? onSubmit = null,
        double height = 62, bool multiline = false, double labelFraction = 0.36, string? hint = null)
    {
        var handle = new FieldHandle();
        var visual = new RowVisual
        {
            Title = label,
            Subtitle = hint ?? string.Empty,
            TitleSize = 17.5,
            ShowSeparator = false,
            Width = Width,
            Height = height,
            IsHitTestVisible = false
        };
        handle.Visual = visual;
        double boxX = Math.Max(180, Math.Round(Width * labelFraction));
        double boxW = Width - boxX - 16;
        var box = Ui.Input(value, placeholder, boxW, 17);
        box.Padding = new Thickness(10, multiline ? 8 : 4);
        box.Height = multiline ? height - 16 : 38;
        if (multiline)
        {
            box.AcceptsReturn = true;
            box.TextWrapping = TextWrapping.Wrap;
            box.VerticalContentAlignment = VerticalAlignment.Top;
        }
        else
        {
            box.VerticalContentAlignment = VerticalAlignment.Center;
        }
        handle.Box = box;
        var canvas = new Canvas { Width = Width, Height = height };
        canvas.Children.Add(visual);
        Ui.Place(box, boxX, multiline ? 8 : (height - 38) / 2);
        canvas.Children.Add(box);
        var button = Wrap(canvas, height, onSubmit, null, null, guideSound: false);
        button.SoftFocus = true;
        visual.IsHighlighted = false;
        button.FocusVisualChanged = focused =>
        {
            visual.IsHighlighted = focused;
            visual.InvalidateVisual();
            box.BorderBrush = focused ? Ui.B("#CCFFFFFF") : Ui.B("#66FFFFFF");
        };
        button.OnFocus = () => _group.FocusItem(button);
        button.OnSelected = () =>
        {
            if (!box.IsFocused)
            {
                box.Focus();
            }
        };
        box.GotFocus += (_, _) =>
        {
            if (!ReferenceEquals(_group.Current, button))
            {
                visual.IsHighlighted = true;
                visual.InvalidateVisual();
                _group.FocusItem(button, silent: true);
            }
        };
        box.TextChanged += (_, _) =>
        {
            if (!handle.Suppress) onChanged(box.Text ?? string.Empty);
        };
        handle.Button = button;
        return handle;
    }

    public TileButton AddButton(string title, string? icon = null, Action? activate = null, string? subtitle = null,
        string? value = null, bool chevron = false, double height = 58, Action<RowVisual>? configure = null, bool guideSound = true)
    {
        var visual = new RowVisual
        {
            Title = title,
            Subtitle = subtitle ?? string.Empty,
            Icon = icon,
            Value = value ?? string.Empty,
            ShowChevron = chevron,
            ShowSeparator = false,
            Width = Width,
            Height = height,
            IsHitTestVisible = false
        };
        configure?.Invoke(visual);
        var button = Wrap(visual, height, activate, null, null, guideSound);
        button.FocusVisualChanged = focused =>
        {
            visual.IsHighlighted = focused;
            visual.InvalidateVisual();
        };
        button.OnFocus = () => _group.FocusItem(button);
        return button;
    }

    public TileButton AddChoice(string title, string[] options, Func<string> get, Action<string> set, string? icon = null,
        string? subtitle = null, double height = 62, bool guideSound = true)
    {
        string current = get();
        int pos = Array.FindIndex(options, o => string.Equals(o, current, StringComparison.OrdinalIgnoreCase));
        if (pos < 0) pos = 0;
        TileButton? button = null;
        RowVisual? visual = null;
        button = AddButton(title, icon, () =>
        {
            pos = (pos + 1) % options.Length;
            string next = options[pos];
            set(next);
            if (visual != null)
            {
                visual.Value = next;
                visual.InvalidateVisual();
            }
        }, subtitle: subtitle, value: options[pos], chevron: true, height: height, guideSound: guideSound,
        configure: v => visual = v);
        return button;
    }

    public TileButton AddToggle(string title, bool value, Action<bool> set, string? icon = null, string? subtitle = null,
        double height = 62, bool guideSound = true)
    {
        TileButton? button = null;
        RowVisual? visual = null;
        button = AddButton(title, icon, () =>
        {
            value = !value;
            set(value);
            if (visual != null)
            {
                visual.ToggleState = value;
                visual.InvalidateVisual();
            }
        }, subtitle: subtitle, height: height, guideSound: guideSound, configure: v =>
        {
            v.ToggleState = value;
            visual = v;
        });
        return button;
    }

    public ScrollViewer InScroll(double width, double height, bool hiddenBar = true)
    {
        return new ScrollViewer
        {
            Width = width,
            Height = height,
            Content = Canvas,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = hiddenBar ? Avalonia.Controls.Primitives.ScrollBarVisibility.Hidden : Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            Background = Brushes.Transparent
        };
    }
}
