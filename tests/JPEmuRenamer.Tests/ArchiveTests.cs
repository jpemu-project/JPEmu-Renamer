// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Diagnostics;
using System.Security.Cryptography;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Tests;

/// <summary>
/// 7z の読み込み・照合・リネーム・解凍。7z は Windows に入っている tar.exe（bsdtar）で作る。
/// RAR は作る道具が無いので、ここでは確かめない（中身に触らないことは 7z と同じ作り）
/// </summary>
public class ArchiveTests
{
    private static readonly string Tar = Path.Combine(Environment.SystemDirectory, "tar.exe");

    /// <summary>tar.exe で 7z を作る（中のファイル名と中身を指定）</summary>
    private static string Make7z(TempDir t, string name, string entry, byte[] data)
    {
        var src = Path.Combine(t.Path, "src-" + Guid.NewGuid().ToString("N")[..6]);
        Directory.CreateDirectory(src);
        File.WriteAllBytes(Path.Combine(src, entry), data);
        var dst = Path.Combine(t.Path, name);
        var psi = new ProcessStartInfo(Tar, $"--format=7zip -cf \"{dst}\" -C \"{src}\" \"{entry}\"")
        { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        using var p = Process.Start(psi)!;
        p.WaitForExit();
        Assert.True(p.ExitCode == 0, p.StandardError.ReadToEnd());
        Directory.Delete(src, true);
        return dst;
    }

    private static byte[] Hash(string path) => SHA256.HashData(File.ReadAllBytes(path));

    [Fact]
    public void Seven_zip_is_listed_with_the_recorded_crc()
    {
        using var t = new TempDir();
        var data = Roms.Data(40);
        var a = Make7z(t, "g.7z", "game.sfc", data);

        var e = Assert.Single(Archives.List(a));
        Assert.Equal("game.sfc", e.FullName);
        Assert.Equal(data.Length, e.Length);
        Assert.Equal(Roms.Crc(data), e.Crc);
    }

    [Fact]
    public void Seven_zip_rom_is_matched_and_renaming_changes_only_the_file_name()
    {
        using var t = new TempDir();
        var data = Roms.Data(41);
        var a = Make7z(t, "old name.7z", "old.nes", data);
        var before = Hash(a);
        var sys = Roms.Sys(t.Path);
        sys.Extensions.Add(".7z");

        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("新しい名前", data) });
        var hit = Assert.Single(items, i => i.Status == MatchStatus.NameDiff);
        Assert.Equal("old.nes", hit.Rom!.InnerName);
        Assert.Equal("新しい名前.7z", hit.TargetFileName);

        // 「ZIP の中の名前も変える」を ON にしても、7z の中身には触らない
        var r = Renamer.Execute(items, sys, renameInsideZip: true);

        var renamed = Path.Combine(t.Path, "新しい名前.7z");
        Assert.Empty(r.Errors);
        Assert.Equal(before, Hash(renamed));
        Assert.Null(r.Run.Records[0].InnerTo);
        Assert.Equal(1, Renamer.Undo(r.Run, new List<string>()));
        Assert.Equal(before, Hash(a));
    }

    [Fact]
    public void Seven_zip_nes_rom_also_gets_the_headerless_crc()
    {
        using var t = new TempDir();
        var body = Roms.Data(42);
        Make7z(t, "h.7z", "h.nes", Roms.WithNesHeader(body));
        var sys = Roms.Sys(t.Path);
        sys.Extensions.Add(".7z");

        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("Headerless", body) });

        Assert.Single(items, i => i.Rom != null && i.Dat != null);
    }

    [Fact]
    public void Broken_archive_is_skipped_and_other_files_are_still_read()
    {
        using var t = new TempDir();
        t.File("broken.7z", new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C, 1, 2, 3 });
        t.File("broken.rar", System.Text.Encoding.ASCII.GetBytes("Rar!\u001a\u0007\u0000garbage"));
        var good = Roms.Data(43);
        t.File("good.nes", good);
        var sys = Roms.Sys(t.Path);
        sys.Extensions.AddRange(new[] { ".7z", ".rar" });

        var unreadable = new List<string>();
        var roms = RomScanner.Scan(sys, false, new(), null, CancellationToken.None, unreadable);

        Assert.Contains(roms, r => r.Crc == Roms.Crc(good));
        Assert.Equal(new[] { "broken.7z", "broken.rar" }, unreadable.Select(Path.GetFileName).OrderBy(x => x));
    }

    [Fact]
    public void Extract_all_unpacks_a_single_file_seven_zip_and_checks_the_crc()
    {
        using var t = new TempDir();
        var data = Roms.Data(44);
        var a = Make7z(t, "pack.7z", "inner.gb", data);

        Assert.True(RomArchiver.CanExtract(a));
        var made = RomArchiver.Extract(a);

        Assert.Equal(Path.Combine(t.Path, "pack.gb"), made);
        Assert.Equal(data, File.ReadAllBytes(made!));
        Assert.False(File.Exists(a));   // 中身を確かめてから、元はごみ箱へ
    }

    [Fact]
    public void Extract_all_does_not_overwrite_an_existing_file()
    {
        using var t = new TempDir();
        var a = Make7z(t, "pack.7z", "inner.gb", Roms.Data(45));
        var existing = t.File("pack.gb", Roms.Data(46));

        Assert.Null(RomArchiver.Extract(a));
        Assert.True(File.Exists(a));
        Assert.Equal(Roms.Data(46), File.ReadAllBytes(existing));
    }

    [Theory]
    [InlineData("game.part1.rar", true)]
    [InlineData("game.PART12.RAR", true)]
    [InlineData("game.rar", false)]
    [InlineData("part1.rar", false)]
    [InlineData("game.part1.7z", false)]
    public void Split_rar_names_are_recognised(string name, bool split) =>
        Assert.Equal(split, Archives.IsSplitName(name));

    [Fact]
    public void Split_rar_is_not_renamed_moved_or_extracted()
    {
        using var t = new TempDir();
        var data = Roms.Data(47);
        var a = Make7z(t, "tmp.7z", "game.nes", data);
        var part1 = Path.Combine(t.Path, "game.part1.rar");
        File.Move(a, part1);   // 名前だけ分割 RAR の形にする（中身が読めても対象にしない）
        var sys = Roms.Sys(t.Path);
        sys.Extensions.Add(".rar");

        var unreadable = new List<string>();
        var roms = RomScanner.Scan(sys, false, new(), null, CancellationToken.None, unreadable);

        Assert.Empty(roms);
        Assert.Equal("game.part1.rar", Path.GetFileName(Assert.Single(unreadable)));
        Assert.False(RomArchiver.CanExtract(part1));
    }

    [Fact]
    public void Pick_rom_prefers_the_system_extension_and_skips_archives_inside()
    {
        var entries = new List<Archives.Entry>
        {
            new("readme.txt", 5000, 1), new("nested.zip", 9000, 2), new("game.sfc", 100, 3)
        };
        Assert.Equal("game.sfc", Archives.PickRom(entries, e => e is ".sfc" or ".zip")!.FullName);
        Assert.Equal("nested.zip", Archives.PickRom(entries, _ => false)!.FullName);   // 合うものが無ければ一番大きいもの
    }
}

/// <summary>一括圧縮で、圧縮すると遊べなくなるファイルを対象にしないこと</summary>
public class CompressTargetTests
{
    [Theory]
    [InlineData("RPG_RT.ldb", false)]
    [InlineData("rpg_rt.LDB", false)]
    [InlineData("game.nes", true)]
    public void Rpg_maker_data_is_never_compressed(string name, bool expected) =>
        Assert.Equal(expected, RomArchiver.CanCompress(Path.Combine(Path.GetTempPath(), name)));
}
