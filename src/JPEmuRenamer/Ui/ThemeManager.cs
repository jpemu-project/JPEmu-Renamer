// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Media;

namespace JPEmuRenamer.Ui;

/// <summary>テーマの色と部品の絵を切り替える。色は DynamicResource で参照しているので、開いている画面もその場で変わる</summary>
public static class ThemeManager
{
    // 設定ファイルに書く名前。Light・Dark・Aqua・Metal は、前の版から変えない
    public const string Light = "Light";
    public const string Dark = "Dark";
    public const string Aqua = "Aqua";
    public const string Metal = "Metal";
    public const string BitterChoco = "BitterChoco";
    public const string StrawberryChoco = "StrawberryChoco";
    public const string ChinaRed = "ChinaRed";

    /// <summary>設定に書いてある名前を、いまのテーマに直す。無くなったテーマは近いものへ、知らない名前は Light へ</summary>
    public static string Normalize(string? theme) => theme switch
    {
        Dark or Aqua or Metal or BitterChoco or StrawberryChoco or ChinaRed => theme,
        "Chic" or "Classic" => BitterChoco,
        "Pink" => StrawberryChoco,
        _ => Light
    };

    /// <summary>テーマが変わった（DynamicResource で追えない、描いた絵を作り直すため）</summary>
    public static event Action? Changed;

    /// <summary>いまのテーマの、機種アイコンの水玉の色</summary>
    public static (Color from, Color to) AccentColors =>
        Application.Current?.TryFindResource("OrbFromColor") is Color f && Application.Current.TryFindResource("OrbToColor") is Color t
            ? (f, t) : (Color.FromRgb(0xFF, 0xFF, 0xFF), Color.FromRgb(0xC9, 0xCE, 0xD6));

    public static void Apply(string theme)
    {
        var colors = new ResourceDictionary { Source = new Uri($"pack://application:,,,/JPEmuRenamer;component/Ui/Colors.{Normalize(theme)}.xaml") };
        SkinSlice.ClearCache();
        // App.xaml の MergedDictionaries の先頭が色の辞書
        Application.Current.Resources.MergedDictionaries[0] = colors;
        Changed?.Invoke();
    }
}
