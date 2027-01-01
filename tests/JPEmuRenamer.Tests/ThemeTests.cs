// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Text.RegularExpressions;
using JPEmuRenamer.Ui;
using Xunit;

namespace JPEmuRenamer.Tests;

public class ThemeTests
{
    private static string UiFolder()
    {
        var dir = AppContext.BaseDirectory;
        while (dir != null && !Directory.Exists(Path.Combine(dir, "src", "JPEmuRenamer", "Ui"))) dir = Path.GetDirectoryName(dir);
        return Path.Combine(dir!, "src", "JPEmuRenamer", "Ui");
    }

    [Theory]
    [InlineData("Light", "Light")]
    [InlineData("Dark", "Dark")]
    [InlineData("Aqua", "Aqua")]
    [InlineData("Metal", "Metal")]
    [InlineData("Chic", "BitterChoco")]
    [InlineData("Classic", "BitterChoco")]
    [InlineData("Pink", "StrawberryChoco")]
    [InlineData("ChinaRed", "ChinaRed")]
    [InlineData("知らない名前", "Light")]
    [InlineData("", "Light")]
    [InlineData(null, "Light")]
    public void 前の版のテーマの名前を直す(string? saved, string expected) => Assert.Equal(expected, ThemeManager.Normalize(saved));

    [Fact]
    public void どのテーマにも同じキーがあり_絵もそろっている()
    {
        var files = Directory.GetFiles(UiFolder(), "Colors.*.xaml");
        Assert.Equal(7, files.Length);
        string[] Keys(string file) => Regex.Matches(File.ReadAllText(file), "x:Key=\"([^\"]+)\"").Select(m => m.Groups[1].Value).Order().ToArray();
        var first = Keys(files[0]);
        foreach (var file in files)
        {
            Assert.Equal(first, Keys(file));
            var text = File.ReadAllText(file);
            foreach (Match m in Regex.Matches(text, "(?: Source=\"|Assets/Themes/)([A-Za-z]+/[^\"]+\\.png)\""))
                Assert.True(File.Exists(Path.Combine(UiFolder(), "..", "Assets", "Themes", m.Groups[1].Value)), $"{Path.GetFileName(file)}: {m.Groups[1].Value}");
        }
    }

    [Theory]
    [InlineData(0, 84, 150, 150)]     // まだ幅が分からない
    [InlineData(700, 84, 150, 150)]   // 広ければ、いちばん長い言葉の幅
    [InlineData(350, 84, 150, 104)]   // 題名に 92 残す
    [InlineData(300, 84, 150, 88)]    // 88 より狭くはしない
    [InlineData(300, 84, 88, 88)]
    public void 状態の列は_題名の分を残して狭める(double list, double rating, double wanted, double width) =>
        Assert.Equal(width, JPEmuRenamer.ViewModels.MainViewModel.StatusWidthFor(list, rating, wanted));

    [Theory]
    [InlineData(578, 378, 0.5, 100, 100)]
    [InlineData(577, 378, 0.5, 99, 100)]
    [InlineData(200, 180, 0.5, 45, 45)]    // せまくても消えない
    [InlineData(578, 378, 0.7, 140, 60)]   // 境目を動かした割合で分ける
    [InlineData(578, 378, 1, 155, 45)]
    [InlineData(578, 378, 0, 45, 155)]
    public void リネームの表の名前の列は_残りを割合で分ける(double room, double others, double share, double current, double target) =>
        Assert.Equal((current, target), JPEmuRenamer.Views.MainWindow.NameColumnWidths(room, others, share));

    [Fact]
    public void 切り替えボタンは全部入るなら同じ幅_入らなければ文字の長さで分ける()
    {
        Assert.Equal(new double[] { 100, 100, 100 }, JPEmuRenamer.Ui.FitRow.Split(300, new double[] { 98, 40, 60 }));
        Assert.Equal(new double[] { 150, 100, 50 }, JPEmuRenamer.Ui.FitRow.Split(300, new double[] { 120, 80, 40 }));
        Assert.Equal(new double[] { 180, 60, 60 }, JPEmuRenamer.Ui.FitRow.Split(300, new double[] { 360, 120, 120 }));
    }

    [Theory]
    [InlineData(1900, 330, 456)]
    [InlineData(1280, 290, 456)]   // 今までの既定の幅では変わらない
    [InlineData(1080, 250, 390)]
    [InlineData(960, 200, 320)]
    [InlineData(880, 200, 320)]
    public void 狭い窓では左右の欄を縮めて右の欄を窓の中に残す(double body, double system, double detail)
    {
        Assert.Equal((system, detail), JPEmuRenamer.Views.MainWindow.ColumnWidths(body, 456));
        Assert.True(body - system - detail >= 360);
    }

    [Theory]
    [InlineData(1.0, 1280, 760, 1.0)]
    [InlineData(2.0, 1900, 1000, 1900 / 880.0)]
    [InlineData(1.0, 760, 480, 760 / 880.0)]
    [InlineData(1.5, 1900, 460, 1.0)]
    public void 表示倍率は窓に入りきる大きさまで下げる(double wanted, double w, double h, double expected) =>
        Assert.Equal(Math.Min(wanted, expected), JPEmuRenamer.Views.MainWindow.EffectiveScale(wanted, w, h, 800), 6);

    [Theory]
    [InlineData(330, 900, 300)]   // 広い窓：機種の欄の真ん中（20 + 300 / 2 = 18 + (330 - 26) / 2）
    [InlineData(250, 470, 220)]
    [InlineData(250, 440, 200)]   // 少しせまい：検索欄の 240 を残して左へ
    [InlineData(250, 100, 181)]   // とてもせまい：ロゴの幅まで
    public void ロゴは機種の欄の真ん中に置き_せまいときは左へ詰める(double column, double room, double expected) =>
        Assert.Equal(expected, JPEmuRenamer.Views.MainWindow.LogoBoxWidth(column, 177, room));

    [Theory]
    [InlineData(300, 1250)]
    [InlineData(300, 900)]
    [InlineData(300, 640)]
    [InlineData(300, 480)]
    [InlineData(300, 350)]
    [InlineData(300, 100)]
    public void 溶けたチョコは文字の間に収まり重ならない(double from, double to)
    {
        double[] widths = { 288, 104, 182 };
        double x = from;
        var placed = FooterDecor.PlaceLobes(widths, from, to);
        foreach (var (part, at) in placed)
        {
            Assert.True(at >= x);
            x = at + widths[part];
        }
        Assert.True(x <= to || placed.Count == 0);
        Assert.Equal(to - from >= 104, placed.Count > 0);
    }
}
