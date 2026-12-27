// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Media;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Ui;

/// <summary>
/// 機種のアイコン：テーマの色の水玉の中に、実機の絵（MachineIcons）か線画（IconFactory）を入れる。
/// 48×48 の絵で、どの大きさでもぼやけない。
/// </summary>
public static class OrbIcon
{
    private const double BallRadius = 23.4;
    /// <summary>絵が収まる半径（水玉のふちに少し余白を残す）</summary>
    private const double ArtRadius = 20.8;
    private static readonly Point Center = new(24, 24);

    private static readonly Dictionary<(string art, Color from, Color to, string style), ImageSource> Cache = new();

    public static ImageSource For(SystemConfig c) => Get(SystemPresets.KeyOf(c), c.IconKind, c.AutoIcon);

    /// <param name="preset">どの機種か（候補の日本語名。SystemPresets.KeyOf）</param>
    /// <param name="auto">機種に合う実機の絵があれば、それを使う</param>
    public static ImageSource Get(string? preset, string? kind, bool auto)
    {
        var machine = auto ? preset : null;
        var parts = MachineIcons.Get(machine);
        var (from, to) = ThemeManager.AccentColors;
        var style = ThemeManager.OrbStyle;
        var key = (parts != null ? "m:" + machine : "k:" + kind, from, to, style);
        if (Cache.TryGetValue(key, out var cached)) return cached;

        var image = new DrawingImage(Draw(from, to, parts, kind, style == "Chrome"));
        image.Freeze();
        Cache[key] = image;
        return image;
    }

    private static Color Mix(Color a, Color b, double t) =>
        Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));

    private static Color Alpha(Color c, double a) => Color.FromArgb((byte)(a * 255), c.R, c.G, c.B);
    private static Color White(double a) => Alpha(Colors.White, a);

    /// <summary>色相を保ったまま濃くする（黒を混ぜると黄色がオリーブ色に濁るため）</summary>
    private static Color Deep(Color c)
    {
        static byte F(byte v) => (byte)(255 * Math.Pow(v / 255.0, 1.8) * .92);
        return Color.FromRgb(F(c.R), F(c.G), F(c.B));
    }

    private static LinearGradientBrush Vertical(params (double at, Color color)[] stops)
    {
        var b = new LinearGradientBrush { StartPoint = new Point(.5, 0), EndPoint = new Point(.5, 1) };
        foreach (var (at, color) in stops) b.GradientStops.Add(new GradientStop(color, at));
        return b;
    }

    private static Pen Line(Color c, double width) => new(new SolidColorBrush(c), width)
    {
        LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round
    };

    /// <param name="chrome">メタルのテーマ：水玉のふちに、光が回り込むクロームのリングを付ける</param>
    private static Drawing Draw(Color from, Color to, IconPart[]? parts, string? kind, bool chrome)
    {
        var color = Mix(from, to, .5);
        var all = new DrawingGroup();
        using (var dc = all.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 48, 48)); // 絵の大きさを 48×48 にそろえる

            // 水玉：選んだボタンと同じグラデーションに、ふちの濃さと下に集まる光を重ねる
            dc.DrawEllipse(new LinearGradientBrush(from, to, new Point(0, 0), new Point(1, 1)), null, Center, BallRadius, BallRadius);
            var shade = new RadialGradientBrush { Center = new Point(.5, .8), GradientOrigin = new Point(.5, .92), RadiusX = .8, RadiusY = .88 };
            shade.GradientStops.Add(new GradientStop(White(.78), 0));
            shade.GradientStops.Add(new GradientStop(White(.14), .38));
            shade.GradientStops.Add(new GradientStop(Alpha(color, 0), .62));
            shade.GradientStops.Add(new GradientStop(Alpha(Deep(color), .55), 1));
            dc.DrawEllipse(shade, Line(Alpha(Deep(color), .8), .8), Center, BallRadius, BallRadius);

            // 奥の照り返し
            dc.DrawEllipse(Vertical((0, White(.75)), (.5, White(.22)), (1, White(0))), null, new Point(24, 11.5), 16.5, 10.2);
            dc.DrawEllipse(new RadialGradientBrush(White(.7), White(0)), null, new Point(24, 42.5), 13, 4.4);

            dc.PushClip(new EllipseGeometry(Center, BallRadius, BallRadius));
            if (parts != null) DrawMachine(dc, parts);
            else DrawLineArt(dc, color, kind);
            dc.Pop();

            // 手前のつや
            dc.DrawEllipse(Vertical((0, White(.55)), (.55, White(.08)), (1, White(0))), null, new Point(24, 8.2), 13.5, 6.6);
            dc.DrawEllipse(null, Line(White(.42), .8), Center, BallRadius - 1, BallRadius - 1);
            if (chrome) DrawChromeRing(dc);
        }
        all.ClipGeometry = new RectangleGeometry(new Rect(0, 0, 48, 48));
        return all;
    }

    /// <summary>クロームのリング：明暗を斜めに何度も繰り返して、光が回り込んで見えるようにする</summary>
    private static void DrawChromeRing(DrawingContext dc)
    {
        var ring = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 1) };
        Color[] stops =
        {
            Color.FromRgb(0x6F, 0x75, 0x7D), Colors.White, Color.FromRgb(0x8A, 0x90, 0x98), Color.FromRgb(0xF2, 0xF4, 0xF6),
            Color.FromRgb(0x5D, 0x63, 0x6B), Color.FromRgb(0xE9, 0xEC, 0xEF), Color.FromRgb(0x7D, 0x83, 0x8B),
        };
        for (int i = 0; i < stops.Length; i++) ring.GradientStops.Add(new GradientStop(stops[i], i / (double)(stops.Length - 1)));
        var edge = Color.FromRgb(0x4A, 0x50, 0x58);
        dc.DrawEllipse(null, new Pen(ring, 3.2), Center, BallRadius - 1.6, BallRadius - 1.6);
        dc.DrawEllipse(null, Line(edge, .7), Center, BallRadius, BallRadius);
        dc.DrawEllipse(null, Line(Alpha(edge, .6), .5), Center, BallRadius - 3.3, BallRadius - 3.3);
    }

    /// <summary>絵を水玉に収まる最大の大きさにして、中央に置く</summary>
    internal static Matrix Fit(IReadOnlyCollection<IconPart> parts)
    {
        var bounds = Rect.Empty;
        foreach (var p in parts) bounds.Union(p.Shape.Bounds);
        var mid = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);

        double far = 1;
        foreach (var p in parts)
            foreach (var figure in p.Shape.GetFlattenedPathGeometry(.1, ToleranceType.Absolute).Figures)
            {
                far = Math.Max(far, (figure.StartPoint - mid).Length);
                foreach (var segment in figure.Segments)
                {
                    if (segment is PolyLineSegment poly)
                        foreach (var q in poly.Points) far = Math.Max(far, (q - mid).Length);
                    else if (segment is LineSegment line)
                        far = Math.Max(far, (line.Point - mid).Length);
                }
            }
        var k = ArtRadius / far;
        return new Matrix(k, 0, 0, k, Center.X - k * mid.X, Center.Y - k * mid.Y);
    }

    private static void DrawMachine(DrawingContext dc, IconPart[] parts)
    {
        dc.PushTransform(new MatrixTransform(Fit(parts)));

        // 水玉の中に落ちる影
        dc.PushTransform(new TranslateTransform(0, 1.2));
        var shadow = new SolidColorBrush(Alpha(Color.FromRgb(8, 24, 48), .22));
        foreach (var p in parts.Where(p => p.Body)) dc.DrawGeometry(shadow, Line(Alpha(Color.FromRgb(8, 24, 48), .12), 1.6), p.Shape);
        dc.Pop();

        foreach (var p in parts)
        {
            var c = p.Color;
            if (p.Body)
            {
                // 黒い本体は青みのある黒にして、つぶれないようにする
                if (.299 * c.R + .587 * c.G + .114 * c.B < 85) c = Mix(c, Color.FromRgb(0x52, 0x68, 0x88), .25);
                var fill = Vertical((0, Mix(c, Colors.White, .4)), (.32, c), (.66, Mix(c, Colors.Black, .14)), (.9, Mix(c, Colors.White, .1)), (1, Mix(c, Colors.White, .4)));
                dc.DrawGeometry(fill, Line(Mix(c, Colors.Black, .45), 1), p.Shape);
                dc.PushClip(p.Shape);
                dc.DrawGeometry(null, Line(White(.5), 2.4), p.Shape);
                dc.Pop();
            }
            else
            {
                var fill = Vertical((0, Mix(c, Colors.White, .22)), (.55, c), (1, Mix(c, Colors.White, .1)));
                dc.DrawGeometry(fill, Line(Alpha(Mix(c, Colors.Black, .5), .5), .35), p.Shape);
            }
        }

        // 本体のつや（部品の色が分かる程度に薄く）
        foreach (var p in parts.Where(p => p.Body))
        {
            var r = p.Shape.Bounds;
            dc.PushClip(p.Shape);
            dc.DrawEllipse(Vertical((0, White(.45)), (.65, White(.12)), (1, White(.02))), null,
                new Point(r.X + r.Width * .45, r.Y - r.Height * .04), r.Width * .78, r.Height * .4);
            dc.Pop();
        }

        // 画面の斜めの映り込み
        foreach (var p in parts.Where(p => p.Screen))
        {
            var r = p.Shape.Bounds;
            var glint = new StreamGeometry();
            using (var g = glint.Open())
            {
                g.BeginFigure(r.TopLeft, true, true);
                g.LineTo(new Point(r.X + r.Width * .7, r.Y), true, false);
                g.LineTo(new Point(r.X, r.Y + r.Height * .8), true, false);
            }
            dc.PushClip(p.Shape);
            dc.DrawGeometry(new SolidColorBrush(White(.3)), null, glint);
            dc.Pop();
        }
        dc.Pop();
    }

    private static void DrawLineArt(DrawingContext dc, Color color, string? kind)
    {
        const double k = .7;
        var g = IconFactory.Get(kind);
        dc.PushTransform(new MatrixTransform(new Matrix(k, 0, 0, k, 24 * (1 - k), 24 * (1 - k))));
        dc.DrawGeometry(null, Line(Alpha(Deep(Deep(color)), .55), 4.8), g);
        dc.DrawGeometry(null, Line(Colors.White, 3), g);
        dc.Pop();
    }
}
