using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using DashX360.Linux.Core;
using DashX360.Linux.Services;

namespace DashX360.Linux.Controls;

public static class IconRenderer
{
    private static IPen P(IBrush b, double w) => new Pen(b, w, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);

    public static void Draw(DrawingContext ctx, string? kind, double cx, double cy, double size, IBrush brush, IBrush? cut = null)
    {
        if (string.IsNullOrWhiteSpace(kind)) return;
        cut ??= Brushes.Transparent;
        double s = size / 48.0;
        var pen = P(brush, 3.6 * s);
        var thin = P(brush, 2.6 * s);
        Point Pt(double x, double y) => new(cx + x * s, cy + y * s);
        Rect R(double x, double y, double w, double h) => new(cx + x * s, cy + y * s, w * s, h * s);
        void Line(double x1, double y1, double x2, double y2, IPen? p = null) => ctx.DrawLine(p ?? pen, Pt(x1, y1), Pt(x2, y2));
        void FillCircle(double x, double y, double r, IBrush? b = null) => ctx.DrawEllipse(b ?? brush, null, Pt(x, y), r * s, r * s);
        void Ring(double x, double y, double r, IPen? p = null) => ctx.DrawEllipse(null, p ?? pen, Pt(x, y), r * s, r * s);
        void FillRound(double x, double y, double w, double h, double r, IBrush? b = null) => ctx.DrawRectangle(b ?? brush, null, R(x, y, w, h), r * s, r * s);
        void RingRound(double x, double y, double w, double h, double r, IPen? p = null) => ctx.DrawRectangle(null, p ?? pen, R(x, y, w, h), r * s, r * s);
        void Poly(IBrush b, params (double x, double y)[] pts)
        {
            var g = new StreamGeometry();
            using (var gc = g.Open())
            {
                gc.BeginFigure(Pt(pts[0].x, pts[0].y), true);
                for (int i = 1; i < pts.Length; i++) gc.LineTo(Pt(pts[i].x, pts[i].y));
                gc.EndFigure(true);
            }
            ctx.DrawGeometry(b, null, g);
        }
        void StrokeP(IPen p, params (double x, double y)[] pts)
        {
            var g = new StreamGeometry();
            using (var gc = g.Open())
            {
                gc.BeginFigure(Pt(pts[0].x, pts[0].y), false);
                for (int i = 1; i < pts.Length; i++) gc.LineTo(Pt(pts[i].x, pts[i].y));
                gc.EndFigure(false);
            }
            ctx.DrawGeometry(null, p, g);
        }
        void Stroke(params (double x, double y)[] pts) => StrokeP(pen, pts);

        switch (kind)
        {
            case "tray":
                Ring(0, 0, 18, P(brush, 4.2 * s));
                FillCircle(0, 0, 7.5);
                break;
            case "pin":
                // Push-pin angled 45 degrees.
                {
                    var body = new StreamGeometry();
                    using (var gc = body.Open())
                    {
                        gc.BeginFigure(Pt(7, -22), true);
                        gc.LineTo(Pt(21, -8));
                        gc.LineTo(Pt(8, 5));
                        gc.LineTo(Pt(2, -1));
                        gc.EndFigure(true);
                    }
                    ctx.DrawGeometry(brush, null, body);
                    Poly(brush, (3, 4), (9, 10), (-4, 23));
                    Stroke((11, -18), (20, -9));
                    ctx.DrawGeometry(null, P(brush, 5 * s), new LineGeometry(Pt(-8, 18), Pt(14, -16)));
                }
                break;
            case "clock":
                Ring(0, 0, 19, P(brush, 4 * s));
                Line(0, 0, 0, -11);
                Line(0, 0, 8, 4);
                FillCircle(0, 0, 2.6);
                break;
            case "gamepad":
                RingRound(-24, -11, 48, 23, 11, P(brush, 3.8 * s));
                Stroke((-15, 11), (-18, 20));
                Stroke((15, 11), (18, 20));
                Line(-17, 0, -7, 0, thin);
                Line(-12, -5, -12, 5, thin);
                FillCircle(10, -2, 2.6);
                FillCircle(16, 3, 2.6);
                break;
            case "bag":
                RingRound(-17, -7, 34, 30, 4, P(brush, 3.6 * s));
                {
                    var g = new StreamGeometry();
                    using (var gc = g.Open())
                    {
                        gc.BeginFigure(Pt(-9, -7), false);
                        gc.QuadraticBezierTo(Pt(-9, -23), Pt(0, -23));
                        gc.QuadraticBezierTo(Pt(9, -23), Pt(9, -7));
                        gc.EndFigure(false);
                    }
                    ctx.DrawGeometry(null, pen, g);
                }
                Ring(0, 7, 6, thin);
                FillCircle(0, 7, 2.2);
                break;
            case "music":
                FillCircle(-11, 15, 6.5);
                FillCircle(14, 10, 6.5);
                Line(-5, 15, -5, -16, P(brush, 3.8 * s));
                Line(20, 10, 20, -20, P(brush, 3.8 * s));
                Stroke((-5, -16), (6, -21), (20, -20));
                break;
            case "video":
                FillRound(-23, -15, 46, 30, 6);
                Poly(cut, (-3, -8), (10, 0), (-3, 8));
                break;
            case "apps":
                RingRound(-22, -15, 28, 28, 4, P(brush, 3.4 * s));
                RingRound(-10, -23, 30, 28, 4, P(brush, 3.4 * s));
                RingRound(-2, -10, 28, 28, 4, P(brush, 3.4 * s));
                break;
            case "gear":
                Ring(0, 0, 11, P(brush, 3.6 * s));
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    Line((float)(Math.Cos(a) * 15), (float)(Math.Sin(a) * 15), (float)(Math.Cos(a) * 22), (float)(Math.Sin(a) * 22), P(brush, 5.2 * s));
                }
                break;
            case "friends":
                FillCircle(-9, -10, 8);
                FillCircle(12, -7, 6.5);
                {
                    var g = new StreamGeometry();
                    using (var gc = g.Open())
                    {
                        gc.BeginFigure(Pt(-24, 20), true);
                        gc.QuadraticBezierTo(Pt(-22, 0), Pt(-9, 0));
                        gc.QuadraticBezierTo(Pt(4, 0), Pt(6, 20));
                        gc.EndFigure(true);
                    }
                    ctx.DrawGeometry(brush, null, g);
                    var g2 = new StreamGeometry();
                    using (var gc = g2.Open())
                    {
                        gc.BeginFigure(Pt(7, 19), true);
                        gc.QuadraticBezierTo(Pt(8, 4), Pt(15, 3));
                        gc.QuadraticBezierTo(Pt(26, 4), Pt(26, 19));
                        gc.EndFigure(true);
                    }
                    ctx.DrawGeometry(brush, null, g2);
                }
                break;
            case "person":
                FillCircle(0, -11, 9.5);
                {
                    var g = new StreamGeometry();
                    using (var gc = g.Open())
                    {
                        gc.BeginFigure(Pt(-21, 22), true);
                        gc.QuadraticBezierTo(Pt(-19, 1), Pt(0, 1));
                        gc.QuadraticBezierTo(Pt(19, 1), Pt(21, 22));
                        gc.EndFigure(true);
                    }
                    ctx.DrawGeometry(brush, null, g);
                }
                break;
            case "power":
                ctx.DrawEllipse(null, P(brush, 4.2 * s), Pt(0, 2), 17 * s, 17 * s);
                ctx.DrawRectangle(cut, null, R(-8, -25, 16, 19));
                Line(0, -21, 0, -1, P(brush, 4.2 * s));
                break;
            case "search":
                Ring(-4, -4, 14, P(brush, 4 * s));
                Line(7, 7, 20, 20, P(brush, 4.6 * s));
                break;
            case "chat":
                RingRound(-20, -16, 40, 28, 5, P(brush, 3.4 * s));
                Stroke((-9, 12), (-12, 21), (-1, 12));
                FillCircle(-10, -2, 2.4);
                FillCircle(0, -2, 2.4);
                FillCircle(10, -2, 2.4);
                break;
            case "trophy":
                FillRound(-14, -20, 28, 20, 4);
                {
                    var g = new StreamGeometry();
                    using (var gc = g.Open())
                    {
                        gc.BeginFigure(Pt(-14, -16), false);
                        gc.LineTo(Pt(-24, -16));
                        gc.QuadraticBezierTo(Pt(-22, 0), Pt(-12, 0));
                        gc.EndFigure(false);
                        gc.BeginFigure(Pt(14, -16), false);
                        gc.LineTo(Pt(24, -16));
                        gc.QuadraticBezierTo(Pt(22, 0), Pt(12, 0));
                        gc.EndFigure(false);
                    }
                    ctx.DrawGeometry(null, P(brush, 3.4 * s), g);
                }
                FillRound(-3.5, 0, 7, 12, 1);
                FillRound(-12, 12, 24, 6, 2);
                break;
            case "star":
                {
                    var pts = new (double, double)[10];
                    for (int i = 0; i < 10; i++)
                    {
                        double r = i % 2 == 0 ? 21 : 9.5;
                        double a = -Math.PI / 2 + i * Math.PI / 5;
                        pts[i] = (Math.Cos(a) * r, Math.Sin(a) * r);
                    }
                    Poly(brush, pts);
                }
                break;
            case "play":
                Poly(brush, (-11, -18), (20, 0), (-11, 18));
                break;
            case "pause":
                FillRound(-14, -18, 9, 36, 2);
                FillRound(5, -18, 9, 36, 2);
                break;
            case "next":
                Poly(brush, (-20, -15), (1, 0), (-20, 15));
                Poly(brush, (0, -15), (21, 0), (0, 15));
                break;
            case "prev":
                Poly(brush, (20, -15), (-1, 0), (20, 15));
                Poly(brush, (0, -15), (-21, 0), (0, 15));
                break;
            case "shuffle":
                Stroke((-22, -11), (-12, -11), (12, 11), (22, 11));
                Stroke((-22, 11), (-12, 11), (12, -11), (22, -11));
                Poly(brush, (14, -20), (24, -11), (14, -2));
                Poly(brush, (14, 2), (24, 11), (14, 20));
                break;
            case "repeat":
                Stroke((-20, -4), (-20, -13), (16, -13));
                Poly(brush, (9, -21), (20, -13), (9, -5));
                Stroke((20, 4), (20, 13), (-16, 13));
                Poly(brush, (-9, 21), (-20, 13), (-9, 5));
                break;
            case "folder":
                Poly(brush, (-22, -14), (-6, -14), (-2, -9), (22, -9), (22, 17), (-22, 17));
                Poly(cut, (-19, -5), (19, -5), (19, 14), (-19, 14));
                break;
            case "photo":
                RingRound(-21, -16, 42, 32, 4, P(brush, 3.4 * s));
                FillCircle(-10, -6, 4);
                StrokeP(P(brush, 3.2 * s), (-17, 11), (-4, -1), (4, 7), (10, 2), (18, 11));
                break;
            case "download":
                Line(0, -21, 0, 7, P(brush, 3.8 * s));
                Poly(brush, (-10, -1), (0, 10), (10, -1));
                StrokeP(P(brush, 3.8 * s), (-18, 19), (18, 19));
                break;
            case "home":
                Poly(brush, (0, -22), (23, -2), (17, -2), (17, 19), (-17, 19), (-17, -2), (-23, -2));
                Poly(cut, (-5, 19), (-5, 4), (5, 4), (5, 19));
                break;
            case "check":
                StrokeP(P(brush, 4.6 * s), (-18, 1), (-5, 14), (19, -13));
                break;
            case "plus":
                Line(-17, 0, 17, 0, P(brush, 4.2 * s));
                Line(0, -17, 0, 17, P(brush, 4.2 * s));
                break;
            case "controller":
                RingRound(-24, -13, 48, 26, 13, P(brush, 3.8 * s));
                FillCircle(-11, 0, 4.5);
                FillCircle(0, 0, 4.5);
                FillCircle(11, 0, 4.5);
                break;
            case "disc":
                Ring(0, 0, 20, P(brush, 3.6 * s));
                FillCircle(0, 0, 5);
                break;
            case "market":
                RingRound(-19, -13, 38, 30, 4, P(brush, 3.4 * s));
                StrokeP(thin, (-19, -2), (0, 6), (19, -2));
                FillCircle(0, 12, 2.2);
                break;
            case "info":
                Ring(0, 0, 19, P(brush, 3.6 * s));
                FillCircle(0, -9, 2.8);
                Line(0, -2, 0, 12, P(brush, 4.2 * s));
                break;
            case "warning":
            case "error":
                {
                    var g = new StreamGeometry();
                    using (var gc = g.Open())
                    {
                        gc.BeginFigure(Pt(0, -21), false);
                        gc.LineTo(Pt(22, 19));
                        gc.LineTo(Pt(-22, 19));
                        gc.EndFigure(true);
                    }
                    ctx.DrawGeometry(null, P(brush, 3.8 * s), g);
                    Line(0, -7, 0, 7, P(brush, 4.2 * s));
                    FillCircle(0, 13.5, 2.6);
                }
                break;
            case "xbox":
                Ring(0, 0, 20, P(brush, 3.6 * s));
                Stroke((-11, -11), (11, 11));
                Stroke((11, -11), (-11, 11));
                break;
            case "close":
                Line(-14, -14, 14, 14, P(brush, 4.4 * s));
                Line(14, -14, -14, 14, P(brush, 4.4 * s));
                break;
            case "chevron":
                Line(6, -16, 20, 0, P(brush, 4.2 * s));
                Line(20, 0, 6, 16, P(brush, 4.2 * s));
                break;
            case "save":
                RingRound(-18, -18, 36, 36, 4, P(brush, 3.4 * s));
                FillRound(-7, -11, 14, 8, 1);
                RingRound(-10, 2, 20, 12, 2);
                break;
            case "grid":
                for (int gy = 0; gy < 2; gy++)
                    for (int gx = 0; gx < 3; gx++)
                        FillRound(-19 + gx * 14, -14 + gy * 16, 10, 11, 2);
                break;
            case "exit":
                RingRound(-21, -21, 42, 42, 8, P(brush, 3.6 * s));
                Line(-8, 0, 10, 0);
                Stroke((3, -7), (10, 0), (3, 7));
                break;
            default:
                Ring(0, 0, 18, pen);
                break;
        }
    }
}

public sealed class MetroTileVisual : Control
{
    public string Title { get; set; } = "";
    public string Subtitle { get; set; } = "";
    public string? ImagePath { get; set; }
    public Color TileColor { get; set; } = Color.FromRgb(2, 141, 2);
    public Color PlaceholderColor { get; set; } = Color.FromRgb(30, 36, 38);
    public string? Icon { get; set; }
    public string? BrandText { get; set; }
    public Color TitleColor { get; set; } = Colors.White;
    public bool IsImageOnly { get; set; }
    public double ImageZoom { get; set; } = 1.0;
    public double ImageOffsetX { get; set; }
    public double ImageOffsetY { get; set; }
    public bool IsGreen { get; set; }
    public double TitleSize { get; set; } = 18;

    public override void Render(DrawingContext ctx)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 1 || h <= 1) return;
        var area = new Rect(0, 0, w, h);
        ctx.FillRectangle(Brushes.Black, area);

        if (IsGreen)
        {
            var top = Ui.Blend(TileColor, Colors.White, 0.10);
            var bottom = Ui.Blend(TileColor, Colors.Black, 0.16);
            ctx.FillRectangle(Ui.VGradient(top, bottom), area);
            // Diagonal sheen
            var sheen = new StreamGeometry();
            using (var gc = sheen.Open())
            {
                gc.BeginFigure(new Point(0, 0), true);
                gc.LineTo(new Point(w * 0.72, 0));
                gc.LineTo(new Point(w * 0.26, h));
                gc.LineTo(new Point(0, h));
                gc.EndFigure(true);
            }
            using (ctx.PushOpacity(0.07))
                ctx.DrawGeometry(Brushes.White, null, sheen);
            if (!string.IsNullOrEmpty(Icon))
            {
                var iconSize = Math.Min(w, h) * 0.31;
                IconRenderer.Draw(ctx, Icon, w / 2, h * 0.40, iconSize, Brushes.White, Ui.BGradient(top, bottom));
            }
            DrawTitle(ctx, w, h, Brushes.White, true);
            return;
        }

        var bmp = BitmapCache.Get(ImagePath);
        if (bmp != null)
        {
            Draw.DrawImageCover(ctx, bmp, area, Math.Max(1.0, ImageZoom), ImageOffsetX, ImageOffsetY);
            if (!IsImageOnly)
            {
                var shadeTop = Color.FromArgb(0, 0, 0, 0);
                var shadeBottom = Color.FromArgb(205, 0, 0, 0);
                var shade = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0.32, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
                };
                shade.GradientStops.Add(new GradientStop(shadeTop, 0));
                shade.GradientStops.Add(new GradientStop(Color.FromArgb(90, 0, 0, 0), 0.45));
                shade.GradientStops.Add(new GradientStop(shadeBottom, 1));
                ctx.FillRectangle(shade, area);
                DrawTitle(ctx, w, h, Ui.B(Color.FromArgb(255, TitleColor.R, TitleColor.G, TitleColor.B)), false);
            }
            return;
        }

        // No artwork: stylized brand / title placeholder
        var pTop = Ui.Blend(PlaceholderColor, Colors.White, 0.18);
        var pBottom = Ui.Blend(PlaceholderColor, Colors.Black, 0.35);
        ctx.FillRectangle(Ui.VGradient(pTop, pBottom), area);
        if (!string.IsNullOrWhiteSpace(BrandText))
        {
            double size = Math.Min(h * 0.38, w * 0.24);
            var ft = Draw.Text(BrandText, size, Ui.B(TitleColor), FontWeight.Bold, w - 20, TextAlignment.Center);
            var x = (w - Math.Min(w - 20, ft.Width)) / 2;
            ctx.DrawText(ft, new Point(x, (h - ft.Height) / 2 - (string.IsNullOrEmpty(Title) ? 0 : h * 0.10)));
            if (!string.IsNullOrEmpty(Title))
                DrawTitle(ctx, w, h, Ui.B(TitleColor), false, smaller: true);
        }
        else if (!string.IsNullOrEmpty(Icon))
        {
            IconRenderer.Draw(ctx, Icon, w / 2, h * 0.42, Math.Min(w, h) * 0.3, Ui.B("#DDFFFFFF"));
            DrawTitle(ctx, w, h, Brushes.White, false);
        }
        else
        {
            // Generic cover with monogram
            var initials = Initials(Title);
            double fs = Math.Min(w * 0.34, h * 0.30);
            var ft = Draw.Text(initials, fs, Ui.B("#DDFFFFFF"), FontWeight.Bold, w - 10, TextAlignment.Center);
            ctx.DrawText(ft, new Point((w - ft.Width) / 2, h * 0.30));
            DrawTitle(ctx, w, h, Brushes.White, false, smaller: true);
        }
    }

    private static string Initials(string title)
    {
        if (string.IsNullOrWhiteSpace(title)) return "?";
        var words = title.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 1) return words[0].Length >= 2 ? words[0][..1].ToUpperInvariant() : words[0].ToUpperInvariant();
        return (words[0][..1] + words[1][..1]).ToUpperInvariant();
    }

    private void DrawTitle(DrawingContext ctx, double w, double h, IBrush color, bool wrap, bool smaller = false)
    {
        if (string.IsNullOrWhiteSpace(Title)) return;
        if (!string.IsNullOrWhiteSpace(Subtitle))
        {
            Draw.TextAt(ctx, Subtitle, 13, h - 31, smaller ? 14 : 16, Ui.B("#F2FFFFFF"), FontWeight.Normal, w - 26, shadow: true);
            Draw.TextAt(ctx, Title, 13, h - 58, smaller ? 17 : 21, color, FontWeight.Medium, w - 26, shadow: true);
            return;
        }
        double size = smaller ? Math.Min(TitleSize - 3, 16) : TitleSize;
        var brush = color;
        if (wrap)
        {
            var ft = Draw.Text(Title, size, brush, FontWeight.Medium, w - 26, wrap: true);
            if (ft.Height > size * 1.5)
            {
                ctx.DrawText(ft, new Point(13, h - 14 - ft.Height));
                return;
            }
        }
        Draw.TextAt(ctx, Title, 13, h - 15 - size * 1.25, size, brush, FontWeight.Medium, w - 26, shadow: !IsGreen);
    }
}

/// <summary>Renders full-screen background art/gradients for each Metro tab and custom themes.</summary>
public sealed class TabBackground : Control
{
    public int DashboardTab { get; set; }
    public string? ThemeBackground { get; set; }
    public bool HasCustomTheme { get; set; }

    public override void Render(DrawingContext ctx)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 1 || h <= 1) return;
        var area = new Rect(0, 0, w, h);

        if (HasCustomTheme && !string.IsNullOrWhiteSpace(ThemeBackground))
        {
            ctx.FillRectangle(Ui.VGradient(Color.Parse("#FF14181B"), Color.Parse("#FF30363A")), area);
            var tb = BitmapCache.Get(ThemeBackground);
            if (tb != null)
            {
                Draw.DrawImageCover(ctx, tb, area);
                ctx.FillRectangle(Ui.B("#38000000"), area);
                AddHaze(ctx, w, h, 0.45);
                return;
            }
        }

        switch (DashboardTab)
        {
            case 1: // Home
            {
                ctx.FillRectangle(Ui.VGradient(Color.Parse("#203858"), Color.Parse("#6599B5")), area);
                var bg = BitmapCache.Get("Assets/Generated/home-bg.jpg") ?? BitmapCache.Get("Assets/Tiles/dancecentralhome.jpg");
                if (bg != null) Draw.DrawImageCover(ctx, bg, area);
                else
                {
                    var haze = new RadialGradientBrush { Center = new RelativePoint(.56, 1, RelativeUnit.Relative) };
                    haze.GradientStops.Add(new GradientStop(Color.Parse("#C9C6E9EF"), 0));
                    haze.GradientStops.Add(new GradientStop(Color.Parse("#004F87B8"), 1));
                    ctx.FillRectangle(haze, area);
                }
                ctx.FillRectangle(Ui.VGradient(Color.FromArgb(26, 0, 10, 30), Color.FromArgb(46, 0, 8, 24)), area);
                break;
            }
            case 0: // Bing
            {
                ctx.FillRectangle(Ui.VGradient(Color.Parse("#FF2A2839"), Color.Parse("#FF0D1B2A")), area);
                var bg = BitmapCache.Get("Assets/References/penguin_bing_background.png") ?? BitmapCache.Get("Assets/References/binglayout.png");
                if (bg != null) Draw.DrawImageCover(ctx, bg, area);
                ctx.FillRectangle(Ui.B("#1E000000"), area);
                break;
            }
            case 2: // Social
                ctx.FillRectangle(Ui.VGradient(Color.Parse("#FF18222C"), Color.Parse("#FF3C505E")), area);
                SoftGlow(ctx, w, h, 0.5, 0.62, 0.65, 0.48, 44, 40, 20);
                break;
            case 3: // Video
                DrawMoody(ctx, area, w, h, "Assets/Tiles/thedarkkightvideo.jpg", 0.36, Color.Parse("#FF17191E"), Color.Parse("#FF2E343B"));
                break;
            case 4: // Games
                DrawMoody(ctx, area, w, h, "Assets/Tiles/forzahorizongames.jpg", 0.34, Color.Parse("#FF14191B"), Color.Parse("#FF343D3F"));
                break;
            case 5: // Music
                DrawMoody(ctx, area, w, h, "Assets/Tiles/overexposedmusic.jpg", 0.36, Color.Parse("#FF111A20"), Color.Parse("#FF1E4D5B"));
                break;
            case 6: // Apps
                DrawMoody(ctx, area, w, h, "Assets/Tiles/hbogoapps.jpg", 0.30, Color.Parse("#FF14171A"), Color.Parse("#FF353C40"));
                break;
            default: // Settings
                ctx.FillRectangle(Ui.VGradient(Color.Parse("#FF16241B"), Color.Parse("#FF0E1712")), area);
                SoftGlow(ctx, w, h, 0.5, 0.42, 0.62, 0.5, 30, 100, 45);
                break;
        }
    }

    private static void DrawMoody(DrawingContext ctx, Rect area, double w, double h, string hero, double opacity, Color top, Color bottom)
    {
        ctx.FillRectangle(Ui.VGradient(top, bottom), area);
        var bmp = BitmapCache.Get(hero);
        if (bmp != null)
        {
            Draw.DrawImageCover(ctx, bmp, area, 1.05, opacity: opacity);
        }
        var shade = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
        };
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(225, top.R, top.G, top.B), 0));
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(150, top.R, top.G, top.B), 0.45));
        shade.GradientStops.Add(new GradientStop(Color.FromArgb(205, bottom.R, bottom.G, bottom.B), 1));
        ctx.FillRectangle(shade, area);
        AddHaze(ctx, w, h, 0.30);
    }

    private static void AddHaze(DrawingContext ctx, double w, double h, double strength)
    {
        // Soft horizontal reflective glow below the tile shelf.
        var y = h * 0.78;
        for (int i = 0; i < 6; i++)
        {
            var alpha = (byte)Math.Clamp((int)(strength * 24 * (1 - i / 7.0)), 0, 255);
            var rect = new Rect(w * 0.16 - i * 22, y - i * 9, w * 0.68 + i * 44, h * 0.30 + i * 14);
            ctx.DrawRectangle(null, null, rect);
            var brush = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
            };
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 0));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, 255, 255, 255), 0.35));
            brush.GradientStops.Add(new GradientStop(Color.FromArgb(0, 255, 255, 255), 1));
            ctx.FillRectangle(brush, rect);
        }
    }

    private static void SoftGlow(DrawingContext ctx, double w, double h, double cx, double cy, double rx, double ry, int r, int g, int b)
    {
        for (int i = 5; i >= 1; i--)
        {
            double t = i / 5.0;
            var alpha = (byte)(26 * (1 - t) + 5);
            ctx.DrawEllipse(new SolidColorBrush(Color.FromArgb(alpha, (byte)r, (byte)g, (byte)b)), null,
                new Point(w * cx, h * cy), w * rx * t, h * ry * t);
        }
    }
}

/// <summary>Animated audio spectrum visualizer used by the music player.</summary>
public sealed class VisualizerControl : Control
{
    private readonly float[] _smoothed = new float[40];
    private readonly float[] _peaks = new float[40];
    private readonly double[] _idle = new double[40];
    private readonly Func<float[]>? _spectrumProvider;
    private readonly Func<bool>? _activeProvider;
    private long _lastTick;
    private double _time;

    public Color Accent { get; set; } = Color.FromRgb(46, 204, 64);
    public bool ShowMirror { get; set; } = true;

    public VisualizerControl() { }

    public VisualizerControl(Func<float[]> spectrum, Func<bool> active)
    {
        _spectrumProvider = spectrum;
        _activeProvider = active;
    }

    public void Tick()
    {
        var now = Environment.TickCount64;
        double dt = _lastTick == 0 ? 0.016 : Math.Clamp((now - _lastTick) / 1000.0, 0.001, 0.1);
        _lastTick = now;
        _time += dt;
        var raw = _spectrumProvider?.Invoke();
        bool active = _activeProvider?.Invoke() ?? false;
        for (int i = 0; i < _smoothed.Length; i++)
        {
            float target;
            if (raw != null && raw.Length > 0)
            {
                double p = i / (double)(_smoothed.Length - 1) * (raw.Length - 1);
                int a = (int)Math.Floor(p), b = Math.Min(raw.Length - 1, a + 1);
                double f = p - a;
                target = active ? (float)(raw[a] * (1 - f) + raw[b] * f) : 0;
            }
            else target = 0;
            if (!active || target < 0.015f)
            {
                double idle = 0.035 + 0.045 * (0.5 + 0.5 * Math.Sin(_time * 1.7 + i * 0.55)) * (0.5 + 0.5 * Math.Sin(_time * 0.9 - i * 0.21));
                target = (float)idle;
            }
            float speed = target > _smoothed[i] ? 0.42f : 0.14f;
            _smoothed[i] += (target - _smoothed[i]) * speed;
            _peaks[i] = Math.Max(_smoothed[i], _peaks[i] - (float)(dt * 0.42));
        }
        InvalidateVisual();
    }

    public override void Render(DrawingContext ctx)
    {
        var w = Bounds.Width;
        var h = Bounds.Height;
        if (w <= 1 || h <= 1) return;
        int n = _smoothed.Length;
        double gap = Math.Max(2, w * 0.004);
        double barW = (w - gap * (n - 1)) / n;
        double baseY = h * 0.80;
        var accent = Accent;
        for (int i = 0; i < n; i++)
        {
            double x = i * (barW + gap);
            double centerWeight = 1.0 - Math.Abs((i - (n - 1) / 2.0) / (n / 2.0)) * 0.35;
            double v = Math.Clamp(_smoothed[i] * 1.35 * centerWeight, 0, 1.25);
            double barH = Math.Max(5, v * h * 0.72);
            var top = Ui.Blend(accent, Colors.White, 0.55);
            var bottom = Ui.Blend(accent, Colors.Black, 0.25);
            var brush = Ui.VGradient(top, bottom);
            var rect = new Rect(x, baseY - barH, barW, barH);
            using (ctx.PushOpacity(0.94))
                ctx.DrawRectangle(brush, null, rect, Math.Min(barW * 0.42, 6), Math.Min(barW * 0.42, 6));
            // Peak cap
            double peakY = baseY - Math.Max(8, Math.Clamp(_peaks[i] * 1.35 * centerWeight, 0, 1.25) * h * 0.72);
            ctx.DrawRectangle(new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)), null, new Rect(x, peakY - 2.5, barW, 2.5), 1, 1);
            if (ShowMirror)
            {
                double reflH = Math.Min(barH * 0.36, h * 0.26);
                var reflBrush = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative)
                };
                reflBrush.GradientStops.Add(new GradientStop(Color.FromArgb(90, bottom.R, bottom.G, bottom.B), 0));
                reflBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, bottom.R, bottom.G, bottom.B), 1));
                using (ctx.PushOpacity(0.8))
                    ctx.DrawRectangle(reflBrush, null, new Rect(x, baseY + 2, barW, reflH), Math.Min(barW * 0.42, 6), Math.Min(barW * 0.42, 6));
            }
        }
        // Baseline
        var lineBrush = new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative)
        };
        lineBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, accent.R, accent.G, accent.B), 0));
        lineBrush.GradientStops.Add(new GradientStop(Color.FromArgb(180, accent.R, accent.G, accent.B), 0.5));
        lineBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0, accent.R, accent.G, accent.B), 1));
        ctx.DrawRectangle(lineBrush, null, new Rect(0, baseY - 1, w, 2));
    }
}
