# テーマの地に重ねる小さな模様画像（つなぎ目なく並べられるタイル）を作る。
# 出力先：src/JPEmuRenamer/Assets/Themes/
#   aqua-caustics.png … 水面のゆらぎ（白の透過）
#   aqua-bubbles.png  … 小さな泡（白の透過、まばら）
#   metal-hairline.png … 横向きのヘアライン（白と黒の透過）
#   chic-walnut.png   … 縦に流れるウォルナットの木目（茶と黒の透過）
# 使い方：powershell -ExecutionPolicy Bypass -File tools\make-theme-textures.ps1
$ErrorActionPreference = 'Stop'
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

public static class TexGen
{
    // 周期つきの値ノイズ（格子を period で折り返すので、タイルの端がつながる）
    static double Hash(int x, int y, int seed)
    {
        unchecked
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h = h ^ (h >> 16);
            return (h & 0x7fffffff) / (double)0x7fffffff;
        }
    }
    static double Smooth(double t) { return t * t * (3 - 2 * t); }
    static int Mod(int a, int m) { int r = a % m; return r < 0 ? r + m : r; }

    // x, y は格子の単位。px, py は周期（格子の数）
    static double Noise(double x, double y, int px, int py, int seed)
    {
        int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
        double fx = Smooth(x - x0), fy = Smooth(y - y0);
        int xa = Mod(x0, px), xb = Mod(x0 + 1, px), ya = Mod(y0, py), yb = Mod(y0 + 1, py);
        double a = Hash(xa, ya, seed), b = Hash(xb, ya, seed), c = Hash(xa, yb, seed), d = Hash(xb, yb, seed);
        return (a + (b - a) * fx) + ((c + (d - c) * fx) - (a + (b - a) * fx)) * fy;
    }

    // 何段か重ねたノイズ（0〜1）。u, v はタイル内の位置（0〜1）
    static double Fbm(double u, double v, int cx, int cy, int octaves, int seed)
    {
        double sum = 0, amp = 0.5, norm = 0;
        for (int i = 0; i < octaves; i++)
        {
            sum += amp * Noise(u * cx, v * cy, cx, cy, seed + i * 17);
            norm += amp; amp *= 0.5; cx *= 2; cy *= 2;
        }
        return sum / norm;
    }

    static void Save(Bitmap bmp, string path)
    {
        bmp.SetResolution(96, 96);
        bmp.Save(path, ImageFormat.Png);
    }

    static int B(double v) { return Math.Max(0, Math.Min(255, (int)Math.Round(v))); }

    public static void Caustics(string path, int size)
    {
        using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    double u = x / (double)size, v = y / (double)size;
                    // ゆがませた位置で、ノイズの「0.5 をまたぐところ」を細い明るい線にする（水面の光の網目）
                    double wu = u + 0.08 * (Fbm(u, v, 3, 3, 2, 91) - 0.5);
                    double wv = v + 0.08 * (Fbm(u, v, 3, 3, 2, 37) - 0.5);
                    double n1 = Fbm(wu, wv, 5, 4, 3, 4);
                    double n2 = Fbm(wu, wv, 7, 6, 2, 12);
                    double r1 = 1 - Math.Abs(n1 * 2 - 1); r1 = Math.Pow(r1, 9);
                    double r2 = 1 - Math.Abs(n2 * 2 - 1); r2 = Math.Pow(r2, 12);
                    double a = Math.Min(1, r1 * 0.9 + r2 * 0.5);
                    bmp.SetPixel(x, y, Color.FromArgb(B(a * 150), 255, 255, 255));
                }
            Save(bmp, path);
        }
    }

    public static void Bubbles(string path, int size)
    {
        using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            // (x, y, 半径) タイルの端にかからない位置に置く
            double[,] list = {
                { 60, 300, 7 }, { 82, 330, 4 }, { 70, 352, 2.5 },
                { 300, 120, 5 }, { 318, 96, 3 },
                { 200, 420, 9 }, { 226, 450, 4.5 },
                { 420, 250, 6 }, { 440, 228, 3 }, { 410, 210, 2 },
                { 150, 60, 3.5 }, { 460, 470, 5 }
            };
            for (int i = 0; i < list.GetLength(0); i++)
            {
                float cx = (float)list[i, 0], cy = (float)list[i, 1], r = (float)list[i, 2];
                // うすい膜（ふちが少し明るい）
                using (var path2 = new GraphicsPath())
                {
                    path2.AddEllipse(cx - r, cy - r, r * 2, r * 2);
                    using (var pg = new PathGradientBrush(path2))
                    {
                        pg.CenterPoint = new PointF(cx, cy);
                        pg.CenterColor = Color.FromArgb(18, 255, 255, 255);
                        pg.SurroundColors = new[] { Color.FromArgb(110, 255, 255, 255) };
                        g.FillEllipse(pg, cx - r, cy - r, r * 2, r * 2);
                    }
                }
                using (var pen = new Pen(Color.FromArgb(150, 255, 255, 255), Math.Max(0.8f, r * 0.12f)))
                    g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
                // 左上の光
                float hr = Math.Max(1f, r * 0.32f);
                using (var hb = new SolidBrush(Color.FromArgb(230, 255, 255, 255)))
                    g.FillEllipse(hb, cx - r * 0.45f - hr / 2, cy - r * 0.45f - hr / 2, hr, hr);
            }
            Save(bmp, path);
        }
    }

    public static void Hairline(string path, int w, int h)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double u = x / (double)w, v = y / (double)h;
                    // 横にはゆっくり、縦には細かく変わる → 横向きの細い筋
                    double n = Fbm(u, v, 3, h / 2, 3, 2) - 0.5;
                    double fine = Noise(u * 6, y, 6, h, 77) - 0.5;
                    double s = n * 1.6 + fine * 0.35;
                    Color c = s > 0
                        ? Color.FromArgb(B(s * 170), 255, 255, 255)
                        : Color.FromArgb(B(-s * 120), 40, 44, 52);
                    bmp.SetPixel(x, y, c);
                }
            Save(bmp, path);
        }
    }

    public static void Walnut(string path, int w, int h)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            const int Rings = 13; // タイルの幅に入る木目の本数（整数にして端をつなぐ）
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    double u = x / (double)w, v = y / (double)h;
                    // 縦にゆるく波打つ木目。横方向の位置をノイズでずらす
                    double warp = (Fbm(u, v, 2, 2, 3, 9) - 0.5) * 2.2 + (Fbm(u, v, 5, 1, 2, 5) - 0.5) * 0.5;
                    double t = (u + warp / Rings) * Rings;
                    int idx = (int)Math.Floor(t);
                    double ring = t - idx;
                    // 年輪ごとに、晩材（暗い帯）の幅と濃さを変える
                    double width = 0.04 + 0.07 * Hash(Mod(idx, Rings), 0, 3);
                    double depth = 0.35 + 0.45 * Hash(Mod(idx, Rings), 1, 3);
                    double late = Math.Exp(-Math.Pow((ring - 0.2) / width, 2)) * depth;
                    double soft = Math.Sin(ring * Math.PI * 2 + 1.3) * 0.5;
                    // 縦に伸びた細い繊維の筋と、導管の点
                    double fiber = Fbm(u, v, 96, 2, 2, 21) - 0.5;
                    double pore = Fbm(u, v, 128, 10, 1, 31);
                    pore = pore < 0.22 ? (0.22 - pore) * 4 : 0;
                    double dark = late + Math.Max(0, -fiber) * 0.35 + pore * 0.35 + Math.Max(0, -soft) * 0.18;
                    double light = Math.Max(0, fiber) * 0.25 + Math.Max(0, soft) * 0.22;
                    dark = Math.Min(1, dark);
                    Color c = dark > light
                        ? Color.FromArgb(B(dark * 150), 30, 13, 4)
                        : Color.FromArgb(B(light * 90), 222, 164, 104);
                    bmp.SetPixel(x, y, c);
                }
            Save(bmp, path);
        }
    }
}
'@

$out = Join-Path $PSScriptRoot '..\src\JPEmuRenamer\Assets\Themes'
New-Item -ItemType Directory -Force $out | Out-Null
$out = (Resolve-Path $out).Path
[TexGen]::Caustics((Join-Path $out 'aqua-caustics.png'), 256)
[TexGen]::Bubbles((Join-Path $out 'aqua-bubbles.png'), 512)
[TexGen]::Hairline((Join-Path $out 'metal-hairline.png'), 512, 256)
[TexGen]::Walnut((Join-Path $out 'chic-walnut.png'), 384, 512)
Get-ChildItem $out | Select-Object Name, Length
