using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using DashX360.Linux.Core;

namespace DashX360.Linux.Controls;

public static class Ui
{
    public const double W = 1280;
    public const double H = 720;
    public static readonly FontFamily Font = new("avares://Avalonia.Fonts.Inter/Assets#Inter");
    public static readonly FontFamily SymbolFont = new("avares://Avalonia.Fonts.Inter/Assets#Inter");

    public static Color C(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return Colors.Transparent;
        try
        {
            hex = hex.Trim();
            if (hex.StartsWith("#FF") && hex.Length == 9) return Color.Parse(hex);
            return Color.Parse(hex.Length == 7 && hex[0] != '#' ? "#" + hex : hex);
        }
        catch { return Colors.Transparent; }
    }

    public static Color FromArgb(byte a, Color c) => Color.FromArgb(a, c.R, c.G, c.B);
    public static Color WithAlpha(Color c, byte alpha) => Color.FromArgb(alpha, c.R, c.G, c.B);
    public static Color Blend(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromArgb((byte)(a.A + (b.A - a.A) * t), (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
    }

    public static IBrush B(string hex) => new SolidColorBrush(C(hex));
    public static IBrush B(Color c) => new SolidColorBrush(c);
    public static IBrush B(string hex, double opacity) { var c = C(hex); return new SolidColorBrush(Color.FromArgb((byte)Math.Clamp((int)Math.Round(c.A * opacity), 0, 255), c.R, c.G, c.B)); }

    public static IBrush Linear((double, Color)[] stops, double angle = 90)
    {
        var b = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative)
        };
        foreach (var s in stops) b.GradientStops.Add(new GradientStop(s.Item2, s.Item1));
        return b;
    }

    public static IBrush BGradient(Color top, Color bottom) => VGradient(top, bottom);

    public static IBrush VGradient(Color top, Color bottom)
    {
        var b = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
        };
        b.GradientStops.Add(new GradientStop(top, 0));
        b.GradientStops.Add(new GradientStop(bottom, 1));
        return b;
    }

    public static IBrush HGradient(Color left, Color right)
    {
        var b = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative)
        };
        b.GradientStops.Add(new GradientStop(left, 0));
        b.GradientStops.Add(new GradientStop(right, 1));
        return b;
    }

    public static TextBlock Tx(string text, double size, IBrush? brush = null, FontWeight? weight = null, double? width = null, TextAlignment align = TextAlignment.Left, bool wrap = false)
    {
        var t = new TextBlock
        {
            Text = text,
            FontSize = size,
            FontFamily = Font,
            Foreground = brush ?? Brushes.White,
            FontWeight = weight ?? FontWeight.Normal,
            TextAlignment = align,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
            TextTrimming = wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (width.HasValue) t.Width = width.Value;
        return t;
    }

    public static TextBlock ShadowTx(string text, double size, IBrush? brush = null, FontWeight? weight = null, Color? shadow = null, double? width = null, TextAlignment align = TextAlignment.Left)
    {
        var t = Tx(text, size, brush, weight, width, align);
        t.Effect = new Avalonia.Media.DropShadowEffect
        {
            OffsetX = 0, OffsetY = 2, BlurRadius = 6,
            Color = shadow ?? Color.FromArgb(160, 0, 0, 0)
        };
        return t;
    }

    public static Border Box(Control? child, IBrush? background = null, double? width = null, double? height = null, double radius = 0, IBrush? border = null, double borderThickness = 0)
    {
        var b = new Border
        {
            Child = child,
            Background = background,
            Width = width ?? double.NaN,
            Height = height ?? double.NaN,
            CornerRadius = new CornerRadius(radius),
            BorderBrush = border,
            BorderThickness = new Thickness(borderThickness)
        };
        return b;
    }

    public static Canvas Panel(double x, double y, double w, double h)
    {
        var c = new Canvas { Width = w, Height = h, ClipToBounds = false };
        Avalonia.Controls.Canvas.SetLeft(c, x);
        Avalonia.Controls.Canvas.SetTop(c, y);
        return c;
    }

    public static void Place(Control c, double x, double y)
    {
        Canvas.SetLeft(c, x);
        Canvas.SetTop(c, y);
    }

    public static void Place(Control c, double x, double y, double w, double h)
    {
        Avalonia.Controls.Canvas.SetLeft(c, x);
        Avalonia.Controls.Canvas.SetTop(c, y);
        c.Width = w;
        c.Height = h;
    }

    public static Image Img(string? path, Stretch stretch = Stretch.Uniform)
    {
        var bmp = BitmapCache.Get(path);
        return new Image
        {
            Source = bmp,
            Stretch = stretch,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
    }

    public static Border Avatar(string? path, double size, double radius = 0, IBrush? border = null, double borderThickness = 0)
    {
        var result = new Border
        {
            Width = size,
            Height = size,
            CornerRadius = new CornerRadius(radius),
            ClipToBounds = true,
            Background = B("#FF2C6A2C"),
            BorderBrush = border,
            BorderThickness = new Thickness(borderThickness)
        };
        SetAvatar(result, path, size);
        return result;
    }

    public static void SetAvatar(Border border, string? path, double size)
    {
        var bmp = BitmapCache.Get(path);
        Control child;
        if (bmp != null)
        {
            child = new Image { Source = bmp, Stretch = Stretch.UniformToFill, Width = size, Height = size };
        }
        else
        {
            child = Box(Tx("?", size * 0.42, Brushes.White, FontWeight.Bold, null, TextAlignment.Center), B("#FF3A9A3A"), size, size);
        }
        border.Child = child;
    }

    public static Button Btn(string text, double width = 180, double height = 40, Action? click = null, double fontSize = 16)
    {
        var b = new Button
        {
            Content = text,
            Width = width,
            Height = height,
            FontSize = fontSize,
            FontFamily = Font,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center,
            Background = B("#CC1A1A1A"),
            Foreground = Brushes.White,
            BorderBrush = B("#66FFFFFF"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(3),
            Padding = new Thickness(10, 0),
            Cursor = new Cursor(StandardCursorType.Hand)
        };
        if (click != null) b.Click += (_, _) => click();
        return b;
    }

    public static void StyleButton(Button b)
    {
        b.Cursor = new Cursor(StandardCursorType.Hand);
        b.FontFamily = Font;
        b.Background = B("#CC141414");
        b.Foreground = Brushes.White;
        b.BorderBrush = B("#55FFFFFF");
        b.BorderThickness = new Thickness(1);
        b.CornerRadius = new CornerRadius(3);
        b.Padding = new Thickness(14, 6);
    }

    public static TextBox Input(string text = "", string placeholder = "", double? width = null, double fontSize = 20)
    {
        var tb = new TextBox
        {
            Text = text,
            Watermark = placeholder,
            FontFamily = Font,
            FontSize = fontSize,
            Foreground = Brushes.White,
            Background = B("#CC101010"),
            BorderBrush = B("#88FFFFFF"),
            BorderThickness = new Thickness(1),
            CaretBrush = Brushes.White,
            SelectionBrush = B("#AA0B8A0B"),
            CornerRadius = new CornerRadius(2),
            Padding = new Thickness(12, 8)
        };
        if (width.HasValue) tb.Width = width.Value;
        return tb;
    }

    public static string FormatTime(double seconds)
    {
        if (double.IsNaN(seconds) || seconds < 0) seconds = 0;
        var t = TimeSpan.FromSeconds(seconds);
        return t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{t.Minutes}:{t.Seconds:00}";
    }

    public static string FormatPlaytime(TimeSpan t)
    {
        if (t.TotalHours >= 1) return $"{(int)t.TotalHours}h {t.Minutes:00}m";
        return $"{t.Minutes}m";
    }

    public static string RelativeDate(DateTimeOffset? date)
    {
        if (date == null) return "Never";
        var delta = DateTimeOffset.Now - date.Value;
        if (delta.TotalMinutes < 1) return "Just now";
        if (delta.TotalMinutes < 60) return $"{(int)delta.TotalMinutes}m ago";
        if (delta.TotalHours < 24) return $"{(int)delta.TotalHours}h ago";
        if (delta.TotalDays < 7) return $"{(int)delta.TotalDays}d ago";
        return date.Value.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
    }

    public static Color AccentColor(string tileColorHex)
    {
        var c = C(tileColorHex);
        if (c.A == 0) c = Color.FromRgb(3, 141, 3);
        return Color.FromRgb(c.R, c.G, c.B);
    }
}

public static class BitmapCache
{
    private static readonly Dictionary<string, Bitmap?> Cache = new(StringComparer.Ordinal);
    private static readonly object Sync = new();

    public static Bitmap? Get(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (path.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return null;
        string? resolved;
        if (Path.IsPathRooted(path)) resolved = File.Exists(path) ? path : AppPaths.FindAsset(path);
        else resolved = AppPaths.FindAsset(path);
        if (string.IsNullOrWhiteSpace(resolved) || !File.Exists(resolved)) return null;
        lock (Sync)
        {
            if (Cache.TryGetValue(resolved, out var cached)) return cached;
            try
            {
                var bmp = new Bitmap(resolved);
                Cache[resolved] = bmp;
                return bmp;
            }
            catch (Exception ex)
            {
                AppLog.Write("WARN", $"Bitmap load failed {resolved}: {ex.Message}");
                Cache[resolved] = null;
                return null;
            }
        }
    }
}

public static class Draw
{
    public static void FillRectangle(this DrawingContext context, IBrush brush, Rect rect, double radiusX, double radiusY)
        => context.DrawRectangle(brush, null, rect, radiusX, radiusY);

    public static Typeface Face(FontWeight weight = FontWeight.Normal, FontStyle style = FontStyle.Normal) => new(Ui.Font, style, weight);

    public static FormattedText Text(string text, double size, IBrush brush, FontWeight weight = FontWeight.Normal, double maxWidth = double.PositiveInfinity, TextAlignment align = TextAlignment.Left, bool wrap = false, FontStyle style = FontStyle.Normal)
    {
        var ft = new FormattedText(text ?? string.Empty, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face(weight, style), size, brush)
        {
            MaxTextWidth = Math.Max(0, maxWidth),
            TextAlignment = align,
            Trimming = wrap ? TextTrimming.None : TextTrimming.CharacterEllipsis
        };
        return ft;
    }

    public static void TextAt(DrawingContext ctx, string text, double x, double y, double size, IBrush brush, FontWeight weight = FontWeight.Normal, double maxWidth = double.PositiveInfinity, TextAlignment align = TextAlignment.Left, bool shadow = false, bool wrap = false, FontStyle style = FontStyle.Normal)
    {
        var ft = Text(text, size, brush, weight, maxWidth, align, wrap, style);
        if (shadow)
        {
            var sh = Text(text, size, new SolidColorBrush(Color.FromArgb(160, 0, 0, 0)), weight, maxWidth, align, wrap, style);
            ctx.DrawText(sh, new Point(x, y + 2));
        }
        ctx.DrawText(ft, new Point(x, y));
    }

    public static void Rect(DrawingContext ctx, Rect rect, IBrush brush)
        => ctx.DrawRectangle(brush, null, rect);

    public static void RoundRect(DrawingContext ctx, Rect rect, double radius, IBrush? fill, IPen? pen = null)
        => ctx.DrawRectangle(fill, pen, rect, radius, radius);

    public static void DrawImageCover(DrawingContext ctx, Bitmap? bmp, Rect dest, double zoom = 1.0, double offsetX = 0, double offsetY = 0, double opacity = 1.0)
    {
        if (bmp == null) return;
        double sw = bmp.PixelSize.Width, sh = bmp.PixelSize.Height;
        if (sw <= 0 || sh <= 0) return;
        zoom = Math.Max(1.0, zoom);
        // Scale so the image covers the destination, then crop around center with zoom/offset.
        double scale = Math.Max(dest.Width / sw, dest.Height / sh) * zoom;
        double viewW = dest.Width / scale, viewH = dest.Height / scale;
        double cx = sw / 2 + offsetX * sw * 0.5;
        double cy = sh / 2 + offsetY * sh * 0.5;
        double sx = Math.Clamp(cx - viewW / 2, 0, Math.Max(0, sw - viewW));
        double sy = Math.Clamp(cy - viewH / 2, 0, Math.Max(0, sh - viewH));
        using (ctx.PushOpacity(Math.Clamp(opacity, 0, 1)))
        using (ctx.PushClip(dest))
            ctx.DrawImage(bmp, new Rect(sx, sy, viewW, viewH), dest);
    }

    public static void DrawImageContain(DrawingContext ctx, Bitmap? bmp, Rect dest, double opacity = 1.0)
    {
        if (bmp == null) return;
        double sw = bmp.PixelSize.Width, sh = bmp.PixelSize.Height;
        if (sw <= 0 || sh <= 0) return;
        double scale = Math.Min(dest.Width / sw, dest.Height / sh);
        double w = sw * scale, h = sh * scale;
        var target = new Rect(dest.X + (dest.Width - w) / 2, dest.Y + (dest.Height - h) / 2, w, h);
        using (ctx.PushOpacity(Math.Clamp(opacity, 0, 1)))
            ctx.DrawImage(bmp, new Rect(0, 0, sw, sh), target);
    }

    public static void Circle(DrawingContext ctx, double cx, double cy, double radius, IBrush? fill, IPen? pen = null)
        => ctx.DrawEllipse(fill, pen, new Point(cx, cy), radius, radius);
}

public static class Anim
{
    public static void Run(double ms, Action<double> step, Action? done = null, Func<double, double>? ease = null)
    {
        ease ??= EaseOutCubic;
        var sw = Stopwatch.StartNew();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
        timer.Tick += (_, _) =>
        {
            double t = Math.Clamp(sw.Elapsed.TotalMilliseconds / ms, 0, 1);
            try { step(ease(t)); } catch { }
            if (t >= 1)
            {
                timer.Stop();
                try { done?.Invoke(); } catch { }
            }
        };
        timer.Start();
    }

    public static double EaseOutCubic(double t) { t = Math.Clamp(t, 0, 1); double i = 1 - t; return 1 - i * i * i; }
    public static double EaseInOut(double t) { t = Math.Clamp(t, 0, 1); return t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2; }
    public static double EaseOutBack(double t) { t = Math.Clamp(t, 0, 1); const double c1 = 1.70158, c3 = c1 + 1; return 1 + c3 * Math.Pow(t - 1, 3) + c1 * Math.Pow(t - 1, 2); }
}

/// <summary>Clickable tile with a clear controller-focus outline and hover handling.</summary>
public sealed class TileButton : Border
{
    public Rect DesignBounds { get; set; }
    public Action? Activated { get; set; }
    public Action? DetailsAction { get; set; }
    public Action? SecondaryAction { get; set; }
    public Action? OnFocus { get; set; }
    public Action? OnSelected { get; set; }
    public void Activate() { OnFocus?.Invoke(); Activated?.Invoke(); }
    public void FireDetails() { DetailsAction?.Invoke(); }
    public void FireSecondary() { SecondaryAction?.Invoke(); }
    public Action<DashboardAction>? ActionHandler { get; set; }
    public Func<DashboardAction, bool>? ActionInterceptor { get; set; }
    public bool SoftFocus { get; set; }
    public string Key { get; set; } = string.Empty;
    public new bool Focusable { get; set; } = true;
    public new bool IsFocused { get; private set; }
    public Action<bool>? FocusVisualChanged { get; set; }
    private readonly Border _inner;
    private readonly IBrush? _normalBorder;
    private readonly Thickness _normalThickness;

    public TileButton(Control content, IBrush? background = null, double radius = 0, IBrush? border = null, double borderThickness = 0, bool clip = true)
    {
        Background = background;
        CornerRadius = new CornerRadius(radius);
        ClipToBounds = clip;
        BorderBrush = Brushes.Transparent;
        BorderThickness = new Thickness(0);
        _normalBorder = border;
        _normalThickness = new Thickness(borderThickness);
        _inner = new Border
        {
            Child = content,
            BorderBrush = border,
            BorderThickness = _normalThickness,
            CornerRadius = new CornerRadius(radius)
        };
        Child = _inner;
        Cursor = new Cursor(StandardCursorType.Hand);
        Focusable = true;
        IsTabStop = false;
        PointerEntered += (_, _) =>
        {
            OnFocus?.Invoke();
        };
        PointerPressed += (_, e) =>
        {
            if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            {
                OnFocus?.Invoke();
                Activated?.Invoke();
                e.Handled = true;
            }
        };
    }

    public Control? ContentControl { get => _inner.Child; set => _inner.Child = value; }

    public void SetFocusState(bool focused, string? focusStyle = null)
    {
        if (IsFocused == focused && focusStyle == null) return;
        IsFocused = focused;
        if (focused)
        {
            if (!SoftFocus)
            {
                BorderBrush = Brushes.White;
                BorderThickness = new Thickness(2.5);
                BoxShadow = new BoxShadows(new BoxShadow { Blur = 18, Spread = 1, Color = Color.FromArgb(130, 255, 255, 255), OffsetX = 0, OffsetY = 0 });
                _inner.Opacity = 0.88;
            }
            FocusVisualChanged?.Invoke(true);
        }
        else
        {
            BorderBrush = Brushes.Transparent;
            BorderThickness = new Thickness(0);
            BoxShadow = default;
            _inner.Opacity = 1;
            FocusVisualChanged?.Invoke(false);
        }
    }
}

/// <summary>Spatial focus navigation shared by Metro, overlays, and menus.</summary>
public sealed class FocusGroup
{
    public List<TileButton> Items { get; } = new();
    public int Index { get; private set; } = -1;
    public TileButton? Current => Index >= 0 && Index < Items.Count ? Items[Index] : null;
    public Action<string>? PlaySound { get; set; }
    public Action<TileButton>? SelectionChanged { get; set; }
    public string FocusSound { get; set; } = "focus";

    public void Add(TileButton item) => Items.Add(item);

    public void Clear()
    {
        foreach (var i in Items) i.SetFocusState(false);
        Items.Clear();
        Index = -1;
    }

    public void Focus(int index, bool silent = false)
    {
        if (index < 0 || index >= Items.Count) return;
        if (Index == index && Items[index].IsFocused) { SelectionChanged?.Invoke(Items[index]); return; }
        if (Index >= 0 && Index < Items.Count) Items[Index].SetFocusState(false);
        Index = index;
        var target = Items[Index];
        target.SetFocusState(true);
        if (!silent) PlaySound?.Invoke(FocusSound);
        target.OnSelected?.Invoke();
        SelectionChanged?.Invoke(target);
    }

    public void FocusItem(TileButton item, bool silent = false)
    {
        int i = Items.IndexOf(item);
        if (i >= 0) Focus(i, silent);
    }

    public bool Move(DashboardAction dir, bool wrap = false)
    {
        if (Items.Count == 0) return false;
        if (Index < 0 || Index >= Items.Count) { Focus(0); return true; }
        var cur = Items[Index].DesignBounds;
        var curC = new Point(cur.X + cur.Width / 2, cur.Y + cur.Height / 2);
        int best = -1;
        double bestScore = double.MaxValue;
        for (int i = 0; i < Items.Count; i++)
        {
            if (i == Index) continue;
            var b = Items[i].DesignBounds;
            if (b.Width <= 0 || b.Height <= 0) continue;
            var c = new Point(b.X + b.Width / 2, b.Y + b.Height / 2);
            double dx = c.X - curC.X, dy = c.Y - curC.Y;
            double primary, secondary;
            bool valid;
            switch (dir)
            {
                case DashboardAction.Up: primary = -dy; secondary = Math.Abs(dx); valid = dy < -4; break;
                case DashboardAction.Down: primary = dy; secondary = Math.Abs(dx); valid = dy > 4; break;
                case DashboardAction.Left: primary = -dx; secondary = Math.Abs(dy); valid = dx < -4; break;
                case DashboardAction.Right: primary = dx; secondary = Math.Abs(dy); valid = dx > 4; break;
                default: return false;
            }
            if (!valid) continue;
            // Reject candidates far outside the directional cone.
            if (secondary > primary * 2.6 + 140) continue;
            double overlap = 0;
            // Prefer items that align/overlap on the secondary axis.
            if (dir is DashboardAction.Up or DashboardAction.Down)
                overlap = Math.Max(0, Math.Min(cur.X + cur.Width, b.X + b.Width) - Math.Max(cur.X, b.X));
            else
                overlap = Math.Max(0, Math.Min(cur.Y + cur.Height, b.Y + b.Height) - Math.Max(cur.Y, b.Y));
            double score = primary + secondary * 2.4 - (overlap > 0 ? 45 : 0);
            if (score < bestScore) { bestScore = score; best = i; }
        }
        if (best < 0 && wrap && Items.Count > 1)
        {
            // Wrap around within the same row/column.
            var ordered = dir switch
            {
                DashboardAction.Right => Items.OrderBy(i => i.DesignBounds.X).ToList(),
                DashboardAction.Left => Items.OrderByDescending(i => i.DesignBounds.X).ToList(),
                DashboardAction.Down => Items.OrderBy(i => i.DesignBounds.Y).ToList(),
                _ => Items.OrderByDescending(i => i.DesignBounds.Y).ToList()
            };
            var pick = ordered.FirstOrDefault(i => i != Items[Index]);
            if (pick != null) best = Items.IndexOf(pick);
        }
        if (best >= 0) { Focus(best); return true; }
        return false;
    }
}

public static class PromptBadge
{
    public static Control Button(string letter, Color color, string label, double labelSize = 18)
    {
        var canvas = new Canvas { Width = 32 + 6 + MeasureLabel(label, labelSize), Height = 28 };
        var circle = new Border
        {
            Width = 24, Height = 24, CornerRadius = new CornerRadius(12),
            Background = Ui.BGradient(color, Ui.Blend(color, Colors.Black, 0.35)),
            BorderBrush = new SolidColorBrush(Color.FromArgb(180, 255, 255, 255)),
            BorderThickness = new Thickness(1.2),
            Child = new TextBlock { Text = letter, FontSize = 13, FontWeight = FontWeight.Bold, Foreground = Brushes.White, FontFamily = Ui.Font, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -1, 0, 0) }
        };
        Ui.Place(circle, 0, 2);
        var t = Ui.ShadowTx(label, labelSize, Brushes.White, FontWeight.Normal);
        Ui.Place(t, 32, 2);
        canvas.Children.Add(circle);
        canvas.Children.Add(t);
        return canvas;
    }

    private static double MeasureLabel(string label, double size)
    {
        var ft = Draw.Text(label, size, Brushes.White);
        return Math.Max(12, ft.Width + 3);
    }
}
