// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Services;
using Xunit;

namespace JPEmuRenamer.Tests;

/// <summary>一覧の検索。ひらがな・カタカナ・全角半角を区別せず、読みがなでも探せる</summary>
public class SearchTests
{
    [Theory]
    [InlineData("かえる", "カエルの為に鐘は鳴る", true)]
    [InlineData("カエル", "カエルの為に鐘は鳴る", true)]
    [InlineData("ｶｴﾙ", "カエルの為に鐘は鳴る", true)]
    [InlineData("  かえる　", "カエルの為に鐘は鳴る", true)]
    [InlineData("どらごんくえすと", "ドラゴンクエスト", true)]
    [InlineData("ドラゴン", "どらごんのぼうけん", true)]
    [InlineData("ff7", "ＦＦ７", true)]
    [InlineData("鐘は", "カエルの為に鐘は鳴る", true)]
    [InlineData("MARIO", "Super Mario Bros.", true)]
    [InlineData("いぬ", "カエルの為に鐘は鳴る", false)]
    public void Kana_width_and_case_do_not_matter(string query, string title, bool found) =>
        Assert.Equal(found, JapaneseReading.Matches(query, title, ""));

    [Fact]
    public void File_name_is_searched_the_same_way()
    {
        Assert.True(JapaneseReading.Matches("まりお", "", "マリオ.nes"));
        Assert.True(JapaneseReading.Matches(".NES", "", "マリオ.nes"));
    }

    /// <summary>そろえると空になる入力や、壊れた文字でも、全部が出たり落ちたりしない</summary>
    [Fact]
    public void Odd_input_neither_matches_everything_nor_throws()
    {
        Assert.False(JapaneseReading.Matches("\u309B", "ゼルダ", "zelda.nes"));
        Assert.False(JapaneseReading.Matches("\uD83D", "ゼルダ", "zelda.nes"));
        Assert.True(JapaneseReading.Matches("ABC", "", "abc\uD83D.nes"));
        Assert.False(JapaneseReading.Matches("かえる", "", "abc\uD83D.nes"));
    }

    /// <summary>まだ読みを調べていないタイトルでは IME を待たない。調べたあとは読みでも出る（IME が無い PC では、読みでは出ないだけ）</summary>
    [Fact]
    public void Kanji_titles_are_found_by_known_reading_only()
    {
        const string title = "検索の試験だけに使う伝説";
        if (JapaneseReading.KnownKey(title) == null) Assert.False(JapaneseReading.Matches("でんせつ", title, ""));
        bool hasIme = JapaneseReading.Key(title).Contains("でんせつ");
        Assert.Equal(hasIme, JapaneseReading.Matches("でんせつ", title, ""));
        Assert.Equal(hasIme, JapaneseReading.Matches("デンセツ", title, ""));
        Assert.True(JapaneseReading.Matches("伝説", title, ""));
    }

    /// <summary>本数の多い機種でも、1文字打つたびに待たされない</summary>
    [Fact]
    public void Many_titles_are_searched_quickly()
    {
        var titles = Enumerable.Range(0, 20000).Select(i => $"ドラゴンのぼうけん {i} ～とくべつばん～").ToArray();
        int Count(string q) => titles.Count(t => JapaneseReading.Matches(q, t, t + ".zip"));
        Count("ぼうけん"); // 1回目は、そろえた形を作って覚える
        var sw = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(20000, Count("どらごん"));
        Assert.Equal(0, Count("ぞんざいしない"));
        Assert.True(sw.ElapsedMilliseconds < 1000, $"{sw.ElapsedMilliseconds}ms");
    }
}
