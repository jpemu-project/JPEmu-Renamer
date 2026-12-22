// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;
using JPEmuRenamer.ViewModels;

namespace JPEmuRenamer.Tests;

/// <summary>ゲームの評価（星 1〜3）の保存と、評価順の並び替え</summary>
public sealed class RatingTests : IDisposable
{
    private readonly string path = Path.Combine(Storage.DataDir, "ratings.json");
    private readonly string? before;

    public RatingTests()
    {
        Directory.CreateDirectory(Storage.DataDir);
        before = File.Exists(path) ? File.ReadAllText(path) : null;
        if (File.Exists(path)) File.Delete(path);
    }

    public void Dispose()
    {
        if (before != null) File.WriteAllText(path, before);
        else if (File.Exists(path)) File.Delete(path);
        if (File.Exists(path + ".broken")) File.Delete(path + ".broken");
    }

    [Fact]
    public void Ratings_round_trip_and_drop_bad_values()
    {
        Storage.SaveRatings(new Dictionary<string, int> { ["1A2B3C4D"] = 3, ["00000001"] = 1, ["DEADBEEF"] = 0, ["CAFEBABE"] = 7 });

        var back = Storage.LoadRatings();

        Assert.Equal(2, back.Count);
        Assert.Equal(3, back["1a2b3c4d"]);   // 大文字・小文字は区別しない
        Assert.Equal(1, back["00000001"]);
        Assert.False(back.ContainsKey("DEADBEEF"));
        Assert.False(back.ContainsKey("CAFEBABE"));
    }

    [Fact]
    public void Missing_file_gives_empty_and_broken_file_is_backed_up()
    {
        Assert.Empty(Storage.LoadRatings());

        File.WriteAllText(path, "{ this is not json");
        Assert.Empty(Storage.LoadRatings());
        Assert.True(File.Exists(path + ".broken"));
    }

    [Fact]
    public void Rating_sort_puts_most_stars_first_then_title()
    {
        GameItem Item(string title, int stars, MatchStatus status = MatchStatus.Missing) => new(status, title, null, null, "") { Rating = stars };
        var list = new List<GameItem> { Item("ア", 0), Item("イ", 3), Item("ウ", 1), Item("エ", 3), Item("オ", 0, MatchStatus.NotInDat), Item("カ", 2, MatchStatus.NotInDat) };

        list.Sort((a, b) => new MainViewModel.ItemSorter("Rating").Compare(a, b));

        Assert.Equal(new[] { "イ", "エ", "カ", "ウ", "ア", "オ" }, list.Select(i => i.Title));
    }
}
