// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Media;

namespace JPEmuRenamer.Ui;

/// <summary>テーマ（ライト／ダーク／アクア／メタル／ピンク／シック／クラシック）の色を切り替える。色は DynamicResource で参照しているので、開いている画面もその場で変わる</summary>
public static class ThemeManager
{
    public const string Light = "Light";
    public const string Dark = "Dark";
    public const string Aqua = "Aqua";
    public const string Metal = "Metal";
    public const string Pink = "Pink";
    public const string Chic = "Chic";
    public const string Classic = "Classic";

    /// <summary>テーマが変わった（DynamicResource で追えない、描いた絵を作り直すため）</summary>
    public static event Action? Changed;

    /// <summary>いまのテーマの、機種アイコンの水玉の色。
    /// OrbFromColor・OrbToColor があればそれを使い（アクセントが光沢のある多段のグラデーションのテーマ）、
    /// 無ければ選んだボタンのグラデーションの、始まりと終わり</summary>
    public static (Color from, Color to) AccentColors
    {
        get
        {
            var app = Application.Current;
            if (app?.TryFindResource("OrbFromColor") is Color f && app.TryFindResource("OrbToColor") is Color t)
                return (f, t);
            if (app?.TryFindResource("AccentBrush") is GradientBrush { GradientStops.Count: > 0 } b)
                return (b.GradientStops[0].Color, b.GradientStops[b.GradientStops.Count - 1].Color);
            return (Color.FromRgb(0x22, 0xB8, 0xCF), Color.FromRgb(0x3D, 0xD6, 0xA0));
        }
    }

    /// <summary>機種アイコンの水玉の仕上げ（"Chrome" ならクロームのリングを付ける。無ければふつうの水玉）</summary>
    public static string OrbStyle => Application.Current?.TryFindResource("OrbStyle") as string ?? "";

    public static void Apply(string theme)
    {
        var name = theme is Dark or Aqua or Metal or Pink or Chic or Classic ? theme : Light;
        var colors = new ResourceDictionary { Source = new Uri($"pack://application:,,,/Ui/Colors.{name}.xaml") };
        // App.xaml の MergedDictionaries の先頭が色の辞書
        Application.Current.Resources.MergedDictionaries[0] = colors;
        Changed?.Invoke();
    }
}
