// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JPEmuRenamer.Ui;

/// <summary>下の欄の飾りの種類と絵（Colors.*.xaml に置く）</summary>
public class FooterSkin
{
    /// <summary>"Melt"（溶けたチョコ）・"Meander"（中華模様の帯と「福」）・空（飾りなし）</summary>
    public string Kind { get; set; } = "";
    /// <summary>絵のフォルダ（Assets/Themes の中）</summary>
    public string Folder { get; set; } = "";
    public Brush? Ground { get; set; }
}

/// <summary>
/// メイン画面の下の欄の飾り。左右の文字の長さを見て、文字と重ならない所にだけ置く。入る場所が無ければ置かない。
/// 絵は伸び縮みさせず（間をつなぐ縁だけ伸ばす）、窓の大きさを変えても形がゆがまないようにする。
/// </summary>
public class FooterDecor : FrameworkElement
{
    public static readonly DependencyProperty SkinProperty = DependencyProperty.Register(
        nameof(Skin), typeof(FooterSkin), typeof(FooterDecor), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public FooterSkin? Skin { get => (FooterSkin?)GetValue(SkinProperty); set => SetValue(SkinProperty, value); }

    /// <summary>左の文字が終わる位置と、右の文字が始まる位置（この飾りの中の座標）</summary>
    public static readonly DependencyProperty FreeFromProperty = DependencyProperty.Register(
        nameof(FreeFrom), typeof(double), typeof(FooterDecor), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FreeToProperty = DependencyProperty.Register(
        nameof(FreeTo), typeof(double), typeof(FooterDecor), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public double FreeFrom { get => (double)GetValue(FreeFromProperty); set => SetValue(FreeFromProperty, value); }
    public double FreeTo { get => (double)GetValue(FreeToProperty); set => SetValue(FreeToProperty, value); }

    /// <summary>一覧の下の端から、下の欄の上の端までのすき間</summary>
    private const double Gap = 10;
    private const double MeltTop = 16;

    public FooterDecor()
    {
        IsHitTestVisible = false;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    private readonly Dictionary<string, BitmapImage> images = new();
    private BitmapImage Load(string name)
    {
        if (images.TryGetValue(name, out var i)) return i;
        i = new BitmapImage();
        i.BeginInit();
        i.UriSource = new Uri("pack://application:,,,/JPEmuRenamer;component/Assets/Themes/" + name);
        i.CacheOption = BitmapCacheOption.OnLoad;
        i.EndInit();
        i.Freeze();
        return images[name] = i;
    }

    /// <summary>溶けたかたまりを、空いている所（from〜to）のどこに置くか。入りきらなければ数を減らす。左右対称にはしない</summary>
    public static List<(int part, double x)> PlaceLobes(double[] widths, double from, double to)
    {
        var r = new List<(int, double)>();
        foreach (var set in new[] { new[] { 0, 1, 2 }, new[] { 0, 1 }, new[] { 1, 2 }, new[] { 0 }, new[] { 2 }, new[] { 1 } })
        {
            double rest = to - from - set.Sum(i => widths[i]);
            if (rest < 0) continue;
            double[] share = set.Length switch { 3 => new[] { .10, .36, .44 }, 2 => new[] { .18, .52 }, _ => new[] { .3 } };
            double x = from;
            for (int i = 0; i < set.Length; i++)
            {
                x += rest * share[i];
                r.Add((set[i], x));
                x += widths[set[i]];
            }
            return r;
        }
        return r;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (Skin is not { Kind.Length: > 0 } skin || ActualWidth < 1) return;
        double w = ActualWidth, h = ActualHeight, scale = SkinBorder.DeviceScale(this);
        double Snap(double v) => Math.Round(v * scale) / scale;
        double from = FreeFrom + 14, to = FreeTo - 14;

        if (skin.Kind == "Melt")
        {
            if (skin.Ground != null) dc.DrawRectangle(skin.Ground, null, new Rect(0, Snap(4 - Gap), w, Math.Max(0, h + Gap - 4)));
            // 影が窓の下へはみ出さないよう、欄の中で切る
            dc.PushClip(new RectangleGeometry(new Rect(0, -Gap - MeltTop, w, h + Gap + MeltTop)));
            var parts = Enumerable.Range(1, 3).Select(i => Load($"{skin.Folder}/melt-{i}.png")).ToArray();
            var edge = Load($"{skin.Folder}/melt-edge.png");
            double top = Snap(-Gap - MeltTop), x = 0;
            void Fill(double until)
            {
                double gap = until - x;
                if (gap < 0.5) return;
                // せまいすき間に縁の絵を縮めて入れると、波が詰まって傷のように見える。端の平らな所だけを伸ばしてつなぐ
                if (gap < 75)
                {
                    dc.DrawImage(new CroppedBitmap(edge, new Int32Rect(0, 0, 4, edge.PixelHeight)), new Rect(x, top, gap, edge.PixelHeight / 2.0));
                    return;
                }
                int n = Math.Max(1, (int)Math.Round(gap / (edge.PixelWidth / 2.0)));
                double start = x;
                for (int i = 1; i <= n; i++)
                {
                    double next = i == n ? until : Snap(start + gap * i / n);
                    dc.DrawImage(edge, new Rect(x, top, next - x, edge.PixelHeight / 2.0));
                    x = next;
                }
            }
            foreach (var (part, px) in PlaceLobes(parts.Select(p => p.PixelWidth / 2.0).ToArray(), from, to))
            {
                double at = Snap(px), end = Snap(px + parts[part].PixelWidth / 2.0);
                Fill(at);
                dc.DrawImage(parts[part], new Rect(at, top, end - at, parts[part].PixelHeight / 2.0));
                x = end;
            }
            Fill(w);
            dc.Pop();
        }
        else if (skin.Kind == "Meander")
        {
            const double cell = 16, half = 18.5, pad = 10;
            double cy = h / 2 - 5, cx = Snap((from + to) / 2);
            if (to - from < 2 * half) return;
            var medal = Load($"{skin.Folder}/medal.png");
            int n = Math.Min(24, (int)((to - from) / 2 - 34) / (int)cell);
            var band = Load($"{skin.Folder}/meander.png");
            double y = Snap(cy - cell / 2);
            for (int i = 0; i < n; i++)
            {
                dc.DrawImage(band, new Rect(cx + 34 + i * cell, y, cell, cell));
                // 左の帯は、向きを逆にして左右をそろえる
                dc.PushTransform(new ScaleTransform(-1, 1, cx, 0));
                dc.DrawImage(band, new Rect(cx + 34 + i * cell, y, cell, cell));
                dc.Pop();
            }
            dc.DrawImage(medal, new Rect(cx - half - pad, cy - half - pad, (half + pad) * 2, (half + pad) * 2));
        }
    }
}
