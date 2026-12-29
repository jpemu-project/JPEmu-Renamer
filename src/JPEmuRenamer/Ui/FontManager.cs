// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Media;

namespace JPEmuRenamer.Ui;

/// <summary>
/// 画面の文字のフォントを切り替える。画面は DynamicResource（UiFont）で参照しているので、開いている画面もその場で変わる。
/// 標準のほかは exe に入れたフォント（どれも SIL OFL。ライセンスは Assets/Fonts/OFL-*.txt）
/// </summary>
public static class FontManager
{
    /// <summary>選べるフォント（設定に残すキー、フォントの名前、見せる名前の文言のキー）。先頭が標準</summary>
    public static readonly (string key, string family, string label)[] Fonts =
    {
        ("", "", "FontStandard"),
        ("ZenMaru", "Zen Maru Gothic", "FontSoft"),
        ("MPlusRounded", Rounded, "FontClean"),
        ("HachiMaru", "Hachi Maru Pop", "FontCute"),
        ("DotGothic", "DotGothic16", "FontPixel")
    };

    private const string Rounded = "Rounded Mplus 1c";
    private const string Standard = "Yu Gothic UI, Meiryo UI, Segoe UI";

    /// <summary>フォントが変わった（文字の幅から決めている列の幅を計算し直すため）</summary>
    public static event Action? Changed;

    /// <summary>
    /// キーに合うフォント。知らないキーは標準。
    /// 入っていない文字は、M PLUS Rounded（ヨーロッパの言語やベトナム語の文字も持っている）、標準の順で補う
    /// </summary>
    public static FontFamily Get(string? key)
    {
        var name = Fonts.FirstOrDefault(f => f.key == key).family;
        if (string.IsNullOrEmpty(name)) return new FontFamily(Standard);
        var list = "./#" + name + (name == Rounded ? "" : ", ./#" + Rounded) + ", " + Standard;
        return new FontFamily(new Uri("pack://application:,,,/JPEmuRenamer;component/Assets/Fonts/"), list);
    }

    /// <summary>いまの画面のフォント</summary>
    public static FontFamily Current => Application.Current?.TryFindResource("UiFont") as FontFamily ?? Get("");

    public static void Apply(string? key)
    {
        Application.Current.Resources["UiFont"] = Get(key);
        Changed?.Invoke();
    }
}
