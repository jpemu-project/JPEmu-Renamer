// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Tests;

/// <summary>照合（CRC・ヘッダー・重複・未所有）と、ROM の読み込み</summary>
public class MatcherTests
{
    [Fact]
    public void Crc_with_ines_header_also_gives_the_headerless_crc()
    {
        var body = Roms.Data(20);
        var (full, noHeader) = RomScanner.Crc(new MemoryStream(Roms.WithNesHeader(body)));
        Assert.Equal(Roms.Crc(Roms.WithNesHeader(body)), full);
        Assert.Equal(Roms.Crc(body), noHeader);
    }

    [Fact]
    public void Crc_with_fds_header_also_gives_the_headerless_crc()
    {
        var body = Roms.Data(21);
        var h = new byte[16];
        h[0] = (byte)'F'; h[1] = (byte)'D'; h[2] = (byte)'S'; h[3] = 0x1A;
        var (_, noHeader) = RomScanner.Crc(new MemoryStream(h.Concat(body).ToArray()));
        Assert.Equal(Roms.Crc(body), noHeader);
    }

    [Fact]
    public void Crc_without_header_has_no_headerless_crc()
    {
        var data = Roms.Data(22);
        var (full, noHeader) = RomScanner.Crc(new MemoryStream(data));
        Assert.Equal(Roms.Crc(data), full);
        Assert.Null(noHeader);
    }

    [Fact]
    public void Crc_of_a_large_file_matches()
    {
        var data = Roms.Data(23, 300_000);   // 読み込みの区切り（64KB）をまたぐ
        Assert.Equal(Roms.Crc(data), RomScanner.Crc(new MemoryStream(data)).full);
    }

    [Theory]
    [InlineData("Auto", true, true)]
    [InlineData("Include", true, false)]
    [InlineData("Exclude", false, true)]
    public void Header_mode_decides_which_crc_matches(string mode, bool matchesWithHeaderDat, bool matchesHeaderlessDat)
    {
        using var t = new TempDir();
        var body = Roms.Data(24);
        var withHeader = Roms.WithNesHeader(body);
        t.File("x.nes", withHeader);
        var sys = Roms.Sys(t.Path);
        sys.HeaderMode = mode;

        var a = Roms.ScanAndMatch(sys, new() { Roms.Dat("WithHeader", withHeader) });
        var b = Roms.ScanAndMatch(sys, new() { Roms.Dat("Headerless", body) });

        Assert.Equal(matchesWithHeaderDat, a.Any(i => i.Rom != null && i.Dat != null));
        Assert.Equal(matchesHeaderlessDat, b.Any(i => i.Rom != null && i.Dat != null));
    }

    [Fact]
    public void Zip_rom_is_matched_by_the_entry_inside()
    {
        using var t = new TempDir();
        var data = Roms.Data(25);
        t.Zip("pack.zip", "readme.txt", new byte[10]);
        t.Zip("game.zip", "game.nes", data);
        var sys = Roms.Sys(t.Path);

        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("Game", data) });

        var hit = Assert.Single(items, i => i.Dat != null && i.Rom != null);
        Assert.Equal("game.nes", hit.Rom!.InnerName);
        Assert.Equal("Game.zip", hit.TargetFileName);
    }

    [Fact]
    public void Two_copies_of_the_same_game_give_one_rename_and_one_duplicate()
    {
        using var t = new TempDir();
        var data = Roms.Data(26);
        t.File("copy1.nes", data);
        t.File("copy2.nes", data);
        var sys = Roms.Sys(t.Path);

        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("Game", data) });

        Assert.Single(items, i => i.Status == MatchStatus.NameDiff);
        Assert.Single(items, i => i.Status == MatchStatus.Duplicate);
    }

    [Fact]
    public void Already_named_file_wins_over_a_copy()
    {
        using var t = new TempDir();
        var data = Roms.Data(27);
        t.File("Game.nes", data);
        t.File("aaa.nes", data);
        var sys = Roms.Sys(t.Path);

        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("Game", data) });

        Assert.Equal("Game.nes", Path.GetFileName(Assert.Single(items, i => i.Status == MatchStatus.Match).Rom!.Path));
        Assert.Equal("aaa.nes", Path.GetFileName(Assert.Single(items, i => i.Status == MatchStatus.Duplicate).Rom!.Path));
        Assert.DoesNotContain(items, i => i.CanRename);
    }

    [Fact]
    public void Target_name_taken_by_another_file_is_not_offered_for_rename()
    {
        using var t = new TempDir();
        var data = Roms.Data(28);
        t.File("a.nes", data);
        t.File("Game.nes", Roms.Data(29));   // DAT に無い別のファイルが、目標の名前を使っている
        var sys = Roms.Sys(t.Path);

        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("Game", data) });

        Assert.Equal(MatchStatus.Duplicate, Assert.Single(items, i => i.Dat != null && i.Rom != null).Status);
        Assert.DoesNotContain(items, i => i.CanRename);
    }

    [Fact]
    public void Missing_and_unknown_files_are_listed()
    {
        using var t = new TempDir();
        t.File("unknown.nes", Roms.Data(30));
        var sys = Roms.Sys(t.Path);

        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("Not Owned", Roms.Data(31)) });

        Assert.Equal(MatchStatus.Missing, Assert.Single(items, i => i.Title == "Not Owned").Status);
        Assert.Equal(MatchStatus.NotInDat, items.Last().Status);
    }

    [Fact]
    public void Rpg_maker_data_shows_the_folder_name()
    {
        Assert.True(Matcher.IsRpgMakerData(@"C:\games\My Game\RPG_RT.ldb"));
        var items = Matcher.Match(new(), new() { new RomFile { Path = @"C:\games\My Game\RPG_RT.ldb", Crc = 1 } }, Roms.Sys());
        Assert.Equal("My Game", Assert.Single(items).Title);
    }

    [Theory]
    [InlineData("A:B", "A：B")]
    [InlineData("What?", "What？")]
    [InlineData("a/b\\c", "a／b＼c")]
    [InlineData("<x|y>", "＜x｜y＞")]
    [InlineData("Dots...", "Dots")]
    [InlineData("  Space  ", "Space")]
    public void Safe_file_name_replaces_characters_windows_cannot_use(string title, string expected) =>
        Assert.Equal(expected, Matcher.SafeFileName(title));

    [Fact]
    public void Scan_reuses_the_cache_when_size_and_time_match()
    {
        using var t = new TempDir();
        var path = t.File("a.nes", Roms.Data(32));
        var sys = Roms.Sys(t.Path);
        var ticks = File.GetLastWriteTimeUtc(path).Ticks;
        var cache = new Dictionary<string, RomFile>(StringComparer.OrdinalIgnoreCase)
        {
            [path] = new RomFile { Path = path, Size = 256, LastWriteTicks = ticks, Crc = 0xDEADBEEF }
        };

        var r = RomScanner.Scan(sys, false, cache, null, CancellationToken.None);

        Assert.Equal(0xDEADBEEFu, Assert.Single(r).Crc);   // 読み直していない
    }

    [Fact]
    public void Scan_reads_again_when_the_size_changed()
    {
        using var t = new TempDir();
        var data = Roms.Data(33);
        var path = t.File("a.nes", data);
        var sys = Roms.Sys(t.Path);
        var cache = new Dictionary<string, RomFile>(StringComparer.OrdinalIgnoreCase)
        {
            [path] = new RomFile { Path = path, Size = 1, LastWriteTicks = File.GetLastWriteTimeUtc(path).Ticks, Crc = 0xDEADBEEF }
        };

        Assert.Equal(Roms.Crc(data), Assert.Single(RomScanner.Scan(sys, false, cache, null, CancellationToken.None)).Crc);
    }

    [Fact]
    public void Scan_accepts_fat_two_second_rounding_after_copying_to_usb()
    {
        using var t = new TempDir();
        var path = t.File("a.nes", Roms.Data(34));
        // コピー先（FAT32）では日時が2秒単位に丸められる
        var rounded = new DateTime(2026, 1, 1, 10, 0, 2, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(path, rounded);
        var cache = new Dictionary<string, RomFile>(StringComparer.OrdinalIgnoreCase)
        {
            [path] = new RomFile { Path = path, Size = 256, LastWriteTicks = rounded.Ticks - TimeSpan.TicksPerSecond, Crc = 0xDEADBEEF }
        };

        Assert.Equal(0xDEADBEEFu, Assert.Single(RomScanner.Scan(Roms.Sys(t.Path), false, cache, null, CancellationToken.None)).Crc);
    }
}
