// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;
using JPEmuRenamer.ViewModels;

namespace JPEmuRenamer.Tests;

/// <summary>通しデバッグ（2027-01-01）で見つかったもの</summary>
public class DebugRoundTests
{
    private static string Name(TempDir t, string n) => Path.Combine(t.Path, n);

    /// <summary>セーブは ROM と同じフォルダに置く設定で、名前を変える</summary>
    private static SaveCarrier Beside(SystemConfig sys)
    {
        var app = new AppSettings();
        app.Play.SaveNextToRom = true;
        return new SaveCarrier(app, sys);
    }

    [Fact]
    public void 互いに入れ替わった名前を直して_セーブも付いていき_元に戻せる()
    {
        using var t = new TempDir();
        byte[] a = Roms.Data(1), b = Roms.Data(2);
        t.File("A.nes", b); t.File("B.nes", a);
        t.File("A.srm", new byte[] { 2 }); t.File("B.srm", new byte[] { 1 });
        var sys = Roms.Sys(t.Path);
        var dat = new List<DatEntry> { Roms.Dat("A", a), Roms.Dat("B", b) };
        var items = Roms.ScanAndMatch(sys, dat);
        Assert.All(items, i => Assert.Equal(MatchStatus.NameDiff, i.Status));

        var r = Renamer.Execute(items, sys, false, Beside(sys));

        Assert.Empty(r.Errors);
        Assert.Equal(2, r.Run.FileCount);
        Assert.Equal(a, File.ReadAllBytes(Name(t, "A.nes")));
        Assert.Equal(b, File.ReadAllBytes(Name(t, "B.nes")));
        Assert.Equal(new byte[] { 1 }, File.ReadAllBytes(Name(t, "A.srm")));
        Assert.Equal(new byte[] { 2 }, File.ReadAllBytes(Name(t, "B.srm")));
        Assert.Equal(4, Directory.GetFiles(t.Path).Length);

        Assert.Equal(2, Renamer.Undo(r.Run, new List<string>(), Beside(sys)));
        Assert.Equal(b, File.ReadAllBytes(Name(t, "A.nes")));
        Assert.Equal(new byte[] { 2 }, File.ReadAllBytes(Name(t, "A.srm")));
        Assert.Equal(new byte[] { 1 }, File.ReadAllBytes(Name(t, "B.srm")));
        Assert.Equal(4, Directory.GetFiles(t.Path).Length);
        Assert.Empty(r.Run.Records);
    }

    [Theory]
    [InlineData("B.nes")]
    [InlineData("C.nes")]
    [InlineData("B.srm")]
    [InlineData("C.srm")]
    public void 三本の輪は全部直るか_途中で失敗したら全部元のまま(string locked)
    {
        using var t = new TempDir();
        byte[] a = Roms.Data(1), b = Roms.Data(2), c = Roms.Data(3);
        var before = new Dictionary<string, byte[]> { ["A.nes"] = b, ["B.nes"] = c, ["C.nes"] = a, ["A.srm"] = new byte[] { 2 }, ["B.srm"] = new byte[] { 3 }, ["C.srm"] = new byte[] { 1 } };
        foreach (var (n, d) in before) t.File(n, d);
        var sys = Roms.Sys(t.Path);
        var dat = new List<DatEntry> { Roms.Dat("A", a), Roms.Dat("B", b), Roms.Dat("C", c) };
        var items = Roms.ScanAndMatch(sys, dat);

        using (File.Open(Name(t, locked), FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var r = Renamer.Execute(items, sys, false, Beside(sys));
            Assert.NotEmpty(r.Errors);
            Assert.Equal(3, r.Skipped);
            Assert.Empty(r.Run.Records);
        }
        Assert.Equal(before.Keys.Order(), Directory.GetFiles(t.Path).Select(f => Path.GetFileName(f)).Order());
        foreach (var (n, d) in before) Assert.Equal(d, File.ReadAllBytes(Name(t, n)));

        var ok = Renamer.Execute(Roms.ScanAndMatch(sys, dat), sys, false, Beside(sys));
        Assert.Empty(ok.Errors);
        Assert.Equal(3, ok.Run.FileCount);
        foreach (var (n, d, s) in new[] { ("A", a, 1), ("B", b, 2), ("C", c, 3) })
        {
            Assert.Equal(d, File.ReadAllBytes(Name(t, n + ".nes")));
            Assert.Equal(new[] { (byte)s }, File.ReadAllBytes(Name(t, n + ".srm")));
        }
    }

    [Fact]
    public void 順に空く名前は一度で直り_片方だけ選んだときは上書きしない()
    {
        using var t = new TempDir();
        byte[] a = Roms.Data(1), b = Roms.Data(2);
        t.File("B.nes", a); t.File("X.nes", new byte[] { 9 });
        // B.nes（中身 A）→ A.nes、 A という名前を待つものは無い。C.nes（中身 B）→ B.nes は、B.nes が空くのを待つ
        t.File("C.nes", b);
        var sys = Roms.Sys(t.Path);
        var dat = new List<DatEntry> { Roms.Dat("A", a), Roms.Dat("B", b) };

        var items = Roms.ScanAndMatch(sys, dat);
        items.Single(i => i.Title == "A").IsChecked = false;
        var part = Renamer.Execute(items, sys, false);
        Assert.Equal(1, part.Skipped);
        Assert.Equal(a, File.ReadAllBytes(Name(t, "B.nes")));

        var r = Renamer.Execute(Roms.ScanAndMatch(sys, dat), sys, false);
        Assert.Empty(r.Errors);
        Assert.Equal(a, File.ReadAllBytes(Name(t, "A.nes")));
        Assert.Equal(b, File.ReadAllBytes(Name(t, "B.nes")));
    }

    [Fact]
    public void 動かない_ROM_が使っている名前は今までどおり重複()
    {
        using var t = new TempDir();
        byte[] a = Roms.Data(1);
        t.File("A.nes", Roms.Data(5)); t.File("old.nes", a);
        var items = Roms.ScanAndMatch(Roms.Sys(t.Path), new() { Roms.Dat("A", a) });
        Assert.Equal(MatchStatus.Duplicate, items.Single(i => i.Dat != null).Status);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 大きさも日時も同じ二本を入れ替えたあと_前の_CRC_を使わない(bool undo)
    {
        using var t = new TempDir();
        byte[] a = Roms.Data(1), b = Roms.Data(2);
        Assert.Equal(a.Length, b.Length);
        var time = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (var (n, d) in new[] { ("A.nes", b), ("B.nes", a) }) File.SetLastWriteTimeUtc(t.File(n, d), time);
        var sys = Roms.Sys(t.Path);
        sys.Id = "swap-cache-test";
        sys.DatPath = t.File("d.dat", System.Text.Encoding.UTF8.GetBytes(
            $"clrmamepro ( name x ) game ( name A rom ( name A.nes crc {System.IO.Hashing.Crc32.HashToUInt32(a):X8} ) ) game ( name B rom ( name B.nes crc {System.IO.Hashing.Crc32.HashToUInt32(b):X8} ) )"));
        var vm = new MainViewModel(new AppSettings { Systems = { sys } }) { Confirm = _ => true, Info = _ => { } };
        try
        {
            vm.SelectedSystem = vm.Systems[0];
            vm.ReloadAsync().GetAwaiter().GetResult();
            Assert.Equal(2, vm.Items.Count(i => i.Status == MatchStatus.NameDiff));
            vm.RunRenameCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Assert.Equal(a, File.ReadAllBytes(Name(t, "A.nes")));
            Assert.Equal(2, vm.Items.Count(i => i.Status == MatchStatus.Match));
            if (!undo) return;
            vm.UndoCommand.ExecuteAsync(null).GetAwaiter().GetResult();
            Assert.Equal(b, File.ReadAllBytes(Name(t, "A.nes")));
            Assert.Equal(2, vm.Items.Count(i => i.Status == MatchStatus.NameDiff));
        }
        finally { Storage.DeleteCache(sys.Id); }
    }

    [Fact]
    public void 壊れた_ZIP_は解凍せず元も残す()
    {
        using var t = new TempDir();
        var data = Enumerable.Range(0, 4096).Select(i => (byte)(i * 7)).ToArray();
        var zip = Name(t, "g.zip");
        using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
        using (var s = z.CreateEntry("g.nes", System.IO.Compression.CompressionLevel.NoCompression).Open()) s.Write(data);
        var raw = File.ReadAllBytes(zip);
        raw[2000] ^= 0xFF;
        File.WriteAllBytes(zip, raw);

        Assert.Null(RomArchiver.Extract(zip));
        Assert.Equal(new[] { zip }, Directory.GetFiles(t.Path));
    }

    [Fact]
    public void 使用中の_ROM_を圧縮できなくても作りかけを残さない()
    {
        using var t = new TempDir();
        var rom = t.File("g.nes", Roms.Data(1));
        using (File.Open(rom, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.ThrowsAny<IOException>(() => RomArchiver.Compress(rom));
        Assert.Equal(new[] { rom }, Directory.GetFiles(t.Path));
    }

    [Theory]
    [InlineData("")]
    [InlineData("これは買い物のメモです。牛乳 (2本) と卵")]
    [InlineData("<html><body>404</body></html>")]
    [InlineData("\0\u0001\u0002PNG\u0003(\u0004)")]
    public void DAT_ではないファイルは知らせる(string text)
    {
        using var t = new TempDir();
        var p = t.File("x.dat", System.Text.Encoding.UTF8.GetBytes(text));
        Assert.ThrowsAny<Exception>(() => DatParser.Parse(p));
    }

    [Theory]
    [InlineData("<?xml version=\"1.0\"?><datafile><header><name>x</name></header></datafile>")]
    [InlineData("clrmamepro ( name \"x\" )")]
    public void ゲームが無くても_DAT_なら受け取る(string text)
    {
        using var t = new TempDir();
        Assert.Empty(DatParser.Parse(t.File("x.dat", System.Text.Encoding.UTF8.GetBytes(text))));
    }

    [Fact]
    public void 同じゲームの設定を二つの画面で変えても_どちらも残る()
    {
        const string key = "0DEB0601";
        try
        {
            var play = new PlayContext(new AppSettings(), null, key, "g", () => { });
            var main = new PlayContext(new AppSettings(), null, key, "g", () => { });
            play.Game!.Play.FastSpeed = 4;
            play.Save();
            main.Game!.Play.StateSlots = 3;
            main.Save();
            play.Game.Play.SlowSpeed = 25;
            play.Save();
            var saved = Storage.LoadGame(key).Play;
            Assert.Equal((4, 3, 25), (saved.FastSpeed, saved.StateSlots, saved.SlowSpeed));
            GC.KeepAlive(main);
        }
        finally { Storage.SaveGame(key, new GameOverrides()); }
    }

    [Fact]
    public void サイズは大きさの順に並び_手元に無いものは最後()
    {
        GameItem Item(long size) => new(size < 0 ? MatchStatus.Missing : MatchStatus.Match, "t" + size, null, size < 0 ? null : new RomFile { Path = "a.nes", Size = size, RomSize = size }, "");
        var list = new long[] { 1_500_000, 2048, -1, 40_000, 1024 }.Select(Item).ToList();
        long[] Sorted(bool desc)
        {
            var copy = new System.Collections.ArrayList(list);
            copy.Sort(new MainViewModel.ColumnSorter(new("SizeText", desc)));
            return copy.Cast<GameItem>().Select(i => i.Rom?.Size ?? -1).ToArray();
        }
        Assert.Equal(new long[] { 1024, 2048, 40_000, 1_500_000, -1 }, Sorted(false));
        Assert.Equal(new long[] { 1_500_000, 40_000, 2048, 1024, -1 }, Sorted(true));
    }
}
