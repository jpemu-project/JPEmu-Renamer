// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JPEmuRenamer.Ui;

/// <summary>
/// テーマの部品の絵1枚（ボタン・一覧の枠など。Colors.*.xaml に置く）。
/// 絵は2倍の細かさで描いてあり、部品の外に出る影のぶん（Pad）だけ、まわりに余白がある。
/// 角の形を保ったまま、必要な大きさの絵を1枚に作り直して返す（継ぎ目が出ない）。作った絵は覚えておく。
/// </summary>
public class SkinSlice
{
    private const double SourceScale = 2;

    /// <summary>絵のファイル（Assets/Themes からの場所）。空なら何も描かない</summary>
    public string Source { get; set; } = "";
    /// <summary>左右の、伸ばさない幅</summary>
    public double CapX { get; set; } = 20;
    /// <summary>上下の、伸ばさない高さ。0 なら、高さに合わせて全体を縮め、横だけ伸ばす（ボタンなど）</summary>
    public double CapY { get; set; }
    /// <summary>部品の外に出る影のための余白</summary>
    public double Pad { get; set; }
    /// <summary>部品の枠より外へ広げて描く量（切り替えのボタンを、溝いっぱいに見せるなど）</summary>
    public Thickness Grow { get; set; }
    /// <summary>角の丸み（マウスを乗せたときの色を重ねる範囲）</summary>
    public double Radius { get; set; } = 8;
    /// <summary>マウスを乗せたときの色を重ねる範囲を、内側へ寄せる量</summary>
    public double Inset { get; set; }
    /// <summary>上に重ねる細かい模様（金属の磨き目）</summary>
    public Brush? Texture { get; set; }
    /// <summary>真ん中に置く絵（China Red の「福」）</summary>
    public ImageSource? Emblem { get; set; }

    /// <summary>選んだしるしの赤いランプ："Bar"（上の真ん中に横線）・"Dot"（右上に点）・空（なし）</summary>
    public string Lamp { get; set; } = "";

    public bool IsEmpty => Source.Length == 0;

    private sealed record Pixels(int Width, int Height, byte[] Data);
    private static readonly Dictionary<string, Pixels> Sources = new();
    private static readonly Dictionary<(string, int, int, int), (BitmapSource image, LinkedListNode<(string, int, int, int)> node)> Made = new();
    private static readonly LinkedList<(string, int, int, int)> Order = new();
    private static long madeBytes;
    private const long MaxBytes = 64L << 20;

    /// <summary>テーマを変えたとき、前のテーマの絵を捨てる</summary>
    public static void ClearCache()
    {
        Sources.Clear(); Made.Clear(); Order.Clear(); madeBytes = 0;
    }

    private static Pixels Load(string source)
    {
        if (Sources.TryGetValue(source, out var p)) return p;
        var image = new BitmapImage();
        image.BeginInit();
        image.UriSource = new Uri("pack://application:,,,/JPEmuRenamer;component/Assets/Themes/" + source);
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.EndInit();
        var c = new FormatConvertedBitmap(image, PixelFormats.Pbgra32, null, 0);
        var data = new byte[c.PixelWidth * c.PixelHeight * 4];
        c.CopyPixels(data, c.PixelWidth * 4, 0);
        return Sources[source] = new Pixels(c.PixelWidth, c.PixelHeight, data);
    }

    /// <summary>幅 w・高さ h（画面の拡大前の大きさ）の部品に貼る絵と、置く場所</summary>
    /// <param name="scale">画面の拡大率（1.25 など）</param>
    public (BitmapSource image, Rect place)? Compose(double w, double h, double scale)
    {
        if (IsEmpty || w < 1 || h < 1) return null;
        var src = Load(Source);
        double nominalW = src.Width / SourceScale - 2 * Pad, nominalH = src.Height / SourceScale - 2 * Pad;
        double k = CapY > 0 ? 1 : h / nominalH;
        int padPx = (int)Math.Ceiling(Pad * k * scale);
        int pw = Math.Max(1, (int)Math.Round(w * scale)), ph = Math.Max(1, (int)Math.Round(h * scale));
        int tw = pw + 2 * padPx, th = ph + 2 * padPx;
        var place = new Rect(-padPx / scale, -padPx / scale, tw * w / pw, th * h / ph);
        place = new Rect(-padPx * w / pw, -padPx * h / ph, place.Width, place.Height);

        var key = (Source, tw, th, (int)Math.Round(k * scale * 1000));
        if (Made.TryGetValue(key, out var hit))
        {
            Order.Remove(hit.node);
            Order.AddFirst(hit.node);
            return (hit.image, place);
        }

        var xs = Weights(tw, padPx, pw, scale, k, Math.Min(CapX * k, w / 2), CapX, nominalW, src.Width);
        double capY = CapY > 0 ? Math.Min(CapY, h / 2) : h / 2;
        var ys = Weights(th, padPx, ph, scale, k, capY, CapY > 0 ? CapY : nominalH / 2, nominalH, src.Height);
        var image = BitmapSource.Create(tw, th, 96, 96, PixelFormats.Pbgra32, null, Resample(src, xs, ys), tw * 4);
        image.Freeze();
        var node = Order.AddFirst(key);
        Made[key] = (image, node);
        madeBytes += (long)tw * th * 4;
        while (madeBytes > MaxBytes && Order.Count > 1)
        {
            var old = Order.Last!.Value;
            Order.RemoveLast();
            madeBytes -= (long)old.Item2 * old.Item3 * 4;
            Made.Remove(old);
        }
        return (image, place);
    }

    /// <summary>できあがりの1列ごとに、元の絵のどこからどこまでを平均するか</summary>
    private (int start, float[] weight)[] Weights(int total, int padPx, int size, double scale, double k, double cap, double srcCap, double nominal, int srcSize)
    {
        double w = size / scale;
        double Map(double px)
        {
            double d = (px - padPx) / scale, s;
            if (d < cap) s = d < 0 ? d / k : d * srcCap / cap;
            else if (d > w - cap) s = d > w ? nominal + (d - w) / k : nominal - (w - d) * srcCap / cap;
            else s = srcCap + (d - cap) / Math.Max(w - 2 * cap, 1e-6) * (nominal - 2 * srcCap);
            return (s + Pad) * SourceScale;
        }
        var r = new (int, float[])[total];
        for (int i = 0; i < total; i++)
        {
            double a = Map(i), b = Map(i + 1), mid = (a + b) / 2, half = Math.Max((b - a) / 2, 0.5);
            a = mid - half; b = mid + half;
            int from = (int)Math.Floor(a), to = Math.Max(from + 1, (int)Math.Ceiling(b));
            var ws = new float[to - from];
            for (int j = from; j < to; j++) ws[j - from] = (float)((Math.Min(b, j + 1) - Math.Max(a, j)) / (b - a));
            r[i] = (from, ws);
        }
        return r;
    }

    private static byte[] Resample(Pixels src, (int start, float[] weight)[] xs, (int start, float[] weight)[] ys)
    {
        int tw = xs.Length, th = ys.Length, sw = src.Width, sh = src.Height;
        // 絵の外は、透明として扱う
        var result = new byte[tw * th * 4];
        Parallel.For(0, th, () => new float[sw * 4], (y, _, row) =>
        {
            Array.Clear(row);
            var (y0, wy) = ys[y];
            for (int j = 0; j < wy.Length; j++)
            {
                int sy = y0 + j;
                if (sy < 0 || sy >= sh) continue;
                float f = wy[j];
                int o = sy * sw * 4;
                for (int i = 0; i < row.Length; i++) row[i] += src.Data[o + i] * f;
            }
            int d = y * tw * 4;
            for (int x = 0; x < tw; x++, d += 4)
            {
                var (x0, wx) = xs[x];
                float b = 0.5f, g = 0.5f, r = 0.5f, a = 0.5f;
                for (int j = 0; j < wx.Length; j++)
                {
                    int s = (x0 + j) * 4;
                    if (s < 0 || s >= row.Length) continue;
                    float f = wx[j];
                    b += row[s] * f; g += row[s + 1] * f; r += row[s + 2] * f; a += row[s + 3] * f;
                }
                result[d] = (byte)b; result[d + 1] = (byte)g; result[d + 2] = (byte)r; result[d + 3] = (byte)a;
            }
            return row;
        }, _ => { });
        return result;
    }
}
