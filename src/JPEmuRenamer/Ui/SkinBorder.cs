// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace JPEmuRenamer.Ui;

/// <summary>
/// 地に、テーマの部品の絵（SkinSlice）を描く枠。大きさや余白はふつうの Border と同じなので、
/// どのテーマでも部品の位置と大きさは変わらない。影は枠の外にはみ出して描く（マウスには反応しない）。
/// </summary>
public class SkinBorder : Border
{
    public static readonly DependencyProperty SkinProperty = DependencyProperty.Register(
        nameof(Skin), typeof(SkinSlice), typeof(SkinBorder), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>絵の上に重ねる色（マウスを乗せたとき・押したとき）</summary>
    public static readonly DependencyProperty ShadeProperty = DependencyProperty.Register(
        nameof(Shade), typeof(Brush), typeof(SkinBorder), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    /// <summary>まわりとすき間が無い所（折り返して2段になる切り替えなど）では true にして、枠の外へ広げずに描く。中の部品にも伝わる</summary>
    public static readonly DependencyProperty TightProperty = DependencyProperty.RegisterAttached(
        "Tight", typeof(bool), typeof(SkinBorder),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public static bool GetTight(DependencyObject d) => (bool)d.GetValue(TightProperty);
    public static void SetTight(DependencyObject d, bool value) => d.SetValue(TightProperty, value);

    public SkinSlice? Skin { get => (SkinSlice?)GetValue(SkinProperty); set => SetValue(SkinProperty, value); }
    public Brush? Shade { get => (Brush?)GetValue(ShadeProperty); set => SetValue(ShadeProperty, value); }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var skin = Skin;
        if (skin == null || skin.IsEmpty) return;
        var grow = GetTight(this) ? new Thickness(-1) : skin.Grow;
        double w = ActualWidth + grow.Left + grow.Right, h = ActualHeight + grow.Top + grow.Bottom;
        if (w < 1 || h < 1 || skin.Compose(w, h, DeviceScale(this)) is not var (image, place)) return;

        dc.PushTransform(new TranslateTransform(-grow.Left, -grow.Top));
        dc.DrawImage(image, place);
        double i = skin.Inset;
        var face = new Rect(i, i, Math.Max(0, w - 2 * i), Math.Max(0, h - 2 * i));
        double r = Math.Min(skin.Radius, face.Height / 2);
        if (skin.Texture != null) dc.DrawRoundedRectangle(skin.Texture, null, face, r, r);
        if (skin.Emblem is { } emblem)
        {
            double size = Math.Min(540, Math.Min(w * 0.7, h * 0.78));
            if (size > 120) dc.DrawImage(emblem, new Rect((w - size) / 2, (h - size) / 2 + h * 0.02, size, size));
        }
        if (skin.Lamp.Length > 0)
        {
            var lamp = skin.Lamp == "Bar" ? new Rect(w / 2 - 8, 3, 16, 2) : new Rect(w - 12.5, 5.5, 6, 6);
            for (int g = 3; g >= 1; g--)
            {
                var glow = Rect.Inflate(lamp, g, g);
                dc.DrawRoundedRectangle(LampGlow, null, glow, glow.Height / 2, glow.Height / 2);
            }
            dc.DrawRoundedRectangle(LampCore, null, lamp, lamp.Height / 2, lamp.Height / 2);
        }
        if (Shade != null) dc.DrawRoundedRectangle(Shade, null, face, r, r);
        dc.Pop();
    }

    private static readonly Brush LampCore = Frozen(Color.FromRgb(0xFF, 0x4A, 0x44)), LampGlow = Frozen(Color.FromArgb(0x30, 0xFF, 0x30, 0x28));
    private static Brush Frozen(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

    /// <summary>画面の拡大率（Windows の設定と、アプリの表示倍率を掛けたもの）</summary>
    internal static double DeviceScale(Visual v)
    {
        double s = VisualTreeHelper.GetDpi(v).DpiScaleX;
        if (Window.GetWindow(v) is { } window && window.IsAncestorOf(v) && v.TransformToAncestor(window) is MatrixTransform m)
            s *= Math.Sqrt(Math.Abs(m.Matrix.M11 * m.Matrix.M22));
        return Math.Clamp(s, 0.5, 4);
    }

    /// <summary>影の上を押しても反応しないよう、枠の中だけを部品とみなす</summary>
    protected override HitTestResult? HitTestCore(PointHitTestParameters p) =>
        new Rect(RenderSize).Contains(p.HitPoint) && (Skin is { IsEmpty: false } || Background != null) ? new PointHitTestResult(this, p.HitPoint) : null;
}
