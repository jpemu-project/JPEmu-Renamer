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
