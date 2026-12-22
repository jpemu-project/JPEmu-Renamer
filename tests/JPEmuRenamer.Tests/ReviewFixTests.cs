// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.IO.Compression;
using System.Text;
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Tests;

/// <summary>リネームしたとき、セーブが失われず、ほかのゲームのセーブにも触れないこと</summary>
public class SaveCarryTests
{
    private readonly AppSettings app = new();

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private (SystemConfig sys, byte[] data, string from) Setup(TempDir t, string mode = "PerSystem", string rom = "roms/old.nes")
    {
        var data = Roms.Data(1);
        var from = t.File(rom, data);
        app.Play.SaveDir = Path.Combine(t.Path, "saves");
        app.Play.StateDir = Path.Combine(t.Path, "states");
        app.Play.ScreenshotDir = Path.Combine(t.Path, "shots");
        app.Play.FolderMode = mode;
        return (Roms.Sys(Path.Combine(t.Path, "roms")), data, Path.GetFullPath(from));
    }

    private SaveFolders Folders(SystemConfig sys, string rom) => SaveFolders.Resolve(PlaySettings.Resolve(app.Play, sys.Play), sys.Name, rom);

    private Renamer.Result Rename(SystemConfig sys, byte[] data, string title = "New") =>
        Renamer.Execute(Roms.ScanAndMatch(sys, new() { Roms.Dat(title, data) }), sys, false, new SaveCarrier(app, sys));

    [Theory]
    [InlineData("PerSystem")]
    [InlineData("PerGame")]
    [InlineData("Shared")]
    public void Saves_and_states_follow_the_rename_and_the_undo(string mode)
    {
        using var t = new TempDir();
        var (sys, data, from) = Setup(t, mode);
        var a = Folders(sys, from);
        Write(Path.Combine(a.SaveDir, "old.srm"), "srm");
        Write(Path.Combine(a.SaveDir, "core", "old.0.mcr"), "card");
        Write(Path.Combine(a.StateDir, "old.state"), "s0");
        Write(Path.Combine(a.StateDir, "old.state3"), "s3");

        var r = Rename(sys, data);

        Assert.Empty(r.Errors);
        var to = r.Run.Records[0].To;
        var b = Folders(sys, to);
        Assert.Equal("srm", File.ReadAllText(Path.Combine(b.SaveDir, "New.srm")));
        Assert.Equal("card", File.ReadAllText(Path.Combine(b.SaveDir, "core", "New.0.mcr")));
        Assert.Equal("s0", File.ReadAllText(Path.Combine(b.StateDir, "New.state")));
        Assert.Equal("s3", File.ReadAllText(Path.Combine(b.StateDir, "New.state3")));
        Assert.False(File.Exists(Path.Combine(a.SaveDir, "old.srm")));

        // リネームのあとに遊んで増えた分も、元に戻すときに付いてくる
        Write(Path.Combine(b.SaveDir, "New.srm"), "srm2");
        Write(Path.Combine(b.StateDir, "New.state5"), "s5");
        var errors = new List<string>();
        Assert.Equal(1, Renamer.Undo(r.Run, errors, new SaveCarrier(app, sys)));
        Assert.Empty(errors);
        Assert.Equal("srm2", File.ReadAllText(Path.Combine(a.SaveDir, "old.srm")));
        Assert.Equal("s5", File.ReadAllText(Path.Combine(a.StateDir, "old.state5")));
        Assert.False(File.Exists(Path.Combine(b.SaveDir, "New.srm")));
    }

    [Fact]
    public void An_existing_save_is_never_overwritten()
    {
        using var t = new TempDir();
        var (sys, data, from) = Setup(t);
        var d = Folders(sys, from).SaveDir;
        Write(Path.Combine(d, "old.srm"), "mine");
        Write(Path.Combine(d, "New.srm"), "other");

        var r = Rename(sys, data);

        Assert.Single(r.Errors);
        Assert.Equal("mine", File.ReadAllText(Path.Combine(d, "old.srm")));
        Assert.Equal("other", File.ReadAllText(Path.Combine(d, "New.srm")));
        Assert.Single(r.Run.Records);
    }

    [Fact]
    public void Another_rom_with_the_same_name_keeps_its_save()
    {
        using var t = new TempDir();
        var (sys, data, from) = Setup(t);
        t.File("roms/sub/old.nes", Roms.Data(2));
        var d = Folders(sys, from).SaveDir;
        Write(Path.Combine(d, "old.srm"), "x");

        Rename(sys, data);

        Assert.True(File.Exists(Path.Combine(d, "old.srm")));
        Assert.True(File.Exists(Path.Combine(d, "New.srm")));
    }

    [Fact]
    public void Saves_of_a_game_with_a_longer_name_are_left_alone()
    {
        using var t = new TempDir();
        var (sys, data, from) = Setup(t);
        t.File("roms/old.v2.nes", Roms.Data(2));
        var d = Folders(sys, from).SaveDir;
        Write(Path.Combine(d, "old.srm"), "1");
        Write(Path.Combine(d, "old.v2.srm"), "2");

        Rename(sys, data);

        Assert.True(File.Exists(Path.Combine(d, "New.srm")));
        Assert.True(File.Exists(Path.Combine(d, "old.v2.srm")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Dosbox_saves_are_carried_and_not_listed_as_games(bool nextToRom)
    {
        using var t = new TempDir();
        var (sys, data, from) = Setup(t);
        sys.Extensions.Add(".zip");
        app.Play.SaveNextToRom = nextToRom;
        var d = Folders(sys, from).SaveDir;
        Write(Path.Combine(d, "old.pure.zip"), "x");
        Write(Path.Combine(d, "old.pure.sav"), "y");

        Assert.Single(RomScanner.Scan(sys, true, new(), null, default));
        Rename(sys, data);

        Assert.Equal("x", File.ReadAllText(Path.Combine(d, "New.pure.zip")));
        Assert.False(File.Exists(Path.Combine(d, "old.pure.zip")));
    }

    [Fact]
    public void Next_to_the_rom_only_save_files_are_renamed()
    {
        using var t = new TempDir();
        var (sys, data, from) = Setup(t);
        app.Play.SaveNextToRom = true;
        t.File("roms/old.srm", Roms.Data(5));
        t.File("roms/old.txt", Roms.Data(6));
        t.File("roms/old.bin", Roms.Data(7));

        Rename(sys, data);

        var dir = Path.GetDirectoryName(from)!;
        Assert.True(File.Exists(Path.Combine(dir, "New.srm")));
        Assert.True(File.Exists(Path.Combine(dir, "old.txt")));
        Assert.True(File.Exists(Path.Combine(dir, "old.bin")));
    }
}

/// <summary>ほかのソフトが使っていて読めないファイルを、空として扱わないこと</summary>
public class LockedFileTests
{
    private static string Data(string name) => Path.Combine(Storage.DataDir, name);
    private static FileStream Lock(string name) => File.Open(Data(name), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

    [Fact]
    public void Locked_settings_and_ratings_are_not_replaced_by_empty_ones()
    {
        var s = new AppSettings();
        s.Systems.Add(new SystemConfig { Name = "A" });
        Storage.SaveSettings(s);
        Storage.SaveRatings(new Dictionary<string, int> { ["AAAAAAAA"] = 3 });
        using (Lock("settings.json")) Assert.Throws<Storage.FileUnavailableException>(() => Storage.LoadSettings());
        using (Lock("ratings.json")) Assert.Throws<Storage.FileUnavailableException>(() => Storage.LoadRatings());
        Assert.Single(Storage.LoadSettings().Systems);
        Assert.Single(Storage.LoadRatings());
    }

    [Theory]
    [InlineData("{\"Systems\":null}")]
    [InlineData("{\"Play\":null}")]
    [InlineData("{\"Systems\":[null]}")]
    [InlineData("{\"Systems\":[{\"Id\":\"a\",\"Name\":\"A\",\"Extensions\":null}]}")]
    [InlineData("null")]
    [InlineData("{")]
    public void Broken_settings_are_kept_aside_and_the_app_can_start(string json)
    {
        File.Delete(Data("settings.json.broken"));
        File.WriteAllText(Data("settings.json"), json);
        Assert.Empty(Storage.LoadSettings().Systems);
        Assert.Equal(json, File.ReadAllText(Data("settings.json.broken")));
        File.WriteAllText(Data("history.json"), "[{\"Records\":null}]");
        Assert.Empty(Storage.LoadHistory());
        Storage.SaveHistory(new());
        Storage.SaveSettings(new AppSettings());
    }

    [Fact]
    public void Changes_that_cannot_be_saved_are_reported_once()
    {
        var g = new GameOverrides();
        g.Cheats.Add(new CheatEntry { Name = "x", Code = "1" });
        Storage.SaveGame("LOCKED02", g);
        PlayContext c;
        using (Lock(Path.Combine("games", "LOCKED02.json"))) c = new PlayContext(new AppSettings(), Roms.Sys("x"), "LOCKED02", "t", () => { });
        int warned = 0;
        c.Warn = _ => warned++;
        c.Save();
        Assert.Equal(0, warned);
        c.Game!.Cheats.Add(new CheatEntry { Name = "y", Code = "2" });
        c.Save();
        c.Save();
        Assert.Equal(1, warned);
        Assert.Equal("x", Assert.Single(Storage.LoadGame("LOCKED02").Cheats).Name);
        Storage.SaveGame("LOCKED02", new GameOverrides());
    }

    [Fact]
    public void Common_errors_are_not_shown_in_raw_english()
    {
        Storage.SaveSettings(new AppSettings());
        using (Lock("settings.json"))
        {
            var ex = Record.Exception(() => File.ReadAllText(Data("settings.json")))!;
            Assert.Equal(Loc.T("ErrInUse"), Loc.Error(ex));
        }
        Assert.Equal(Loc.T("ErrDenied"), Loc.Error(new UnauthorizedAccessException()));
    }

    [Fact]
    public void A_short_lock_is_waited_out()
    {
        Storage.SaveSettings(new AppSettings { Theme = "Dark" });
        var fs = Lock("settings.json");
        var release = Task.Run(async () => { await Task.Delay(300); fs.Dispose(); });
        Assert.Equal("Dark", Storage.LoadSettings().Theme);
        release.Wait();
    }

    [Fact]
    public void Saving_a_game_that_could_not_be_read_does_not_delete_it()
    {
        var g = new GameOverrides();
        g.Cheats.Add(new CheatEntry { Name = "x", Code = "1" });
        Storage.SaveGame("LOCKED01", g);
        GameOverrides read;
        using (Lock(Path.Combine("games", "LOCKED01.json"))) read = Storage.LoadGame("LOCKED01");
        Assert.Empty(read.Cheats);
        Storage.SaveGame("LOCKED01", read);
        Assert.Single(Storage.LoadGame("LOCKED01").Cheats);
        Storage.SaveGame("LOCKED01", new GameOverrides());
    }

    [Fact]
    public void An_undo_record_survives_a_locked_history_file()
    {
        Storage.SaveHistory(new() { new RenameRun { SystemId = "first" } });
        using (Lock("history.json")) Assert.True(Storage.AddHistory(new RenameRun { SystemId = "second" }));
        Assert.True(File.Exists(Data("history.pending.json")));
        Assert.Equal(new[] { "first", "second" }, Storage.LoadHistory().Select(r => r.SystemId));
        Assert.True(Storage.AddHistory(new RenameRun { SystemId = "third" }));
        Assert.False(File.Exists(Data("history.pending.json")));
        Assert.Equal(new[] { "first", "second", "third" }, Storage.LoadHistory().Select(r => r.SystemId));
        Storage.SaveHistory(new());
    }
}

/// <summary>複数のファイルで1本になるゲームの組を崩さないこと</summary>
public class SheetTests
{
    private static SystemConfig Ps2(string folder) => new() { Name = "プレイステーション2", Extensions = new() { ".iso", ".chd", ".cue", ".bin", ".m3u" }, RomFolders = new() { folder } };
    private static byte[] Text(string s) => Encoding.UTF8.GetBytes(s);

    [Fact]
    public void Cue_and_tracks_are_one_game_and_only_the_cue_is_renamed()
    {
        using var t = new TempDir();
        var track = Roms.Data(4);
        t.File("g.cue", Text("FILE \"g (Track 1).bin\" BINARY\r\n  TRACK 01 MODE2/2352\r\nFILE \"g (Track 2).bin\" BINARY\r\n"));
        t.File("g (Track 1).bin", track);
        t.File("g (Track 2).bin", Roms.Data(5));
        var sys = Ps2(t.Path);

        // .cue の CRC は DAT に無く、トラックだけが合う
        var item = Assert.Single(Roms.ScanAndMatch(sys, new() { Roms.Dat("Game (Japan)", track, ".bin") }));
        Assert.Equal(MatchStatus.NameDiff, item.Status);
        Assert.True(item.KeepInPlace);
        Renamer.Execute(new[] { item }, sys, false);

        Assert.True(File.Exists(Path.Combine(t.Path, "Game (Japan).cue")));
        Assert.True(File.Exists(Path.Combine(t.Path, "g (Track 1).bin")));
        Assert.All(SheetFiles.References(Path.Combine(t.Path, "Game (Japan).cue")), f => Assert.True(File.Exists(f)));
    }

    [Fact]
    public void Cue_is_preferred_over_ccd_for_the_same_image()
    {
        using var t = new TempDir();
        var img = Roms.Data(9);
        t.File("g.ccd", Text("[CloneCD]"));
        t.File("g.cue", Text("FILE \"g.img\" BINARY"));
        t.File("g.img", img);
        var sys = Ps2(t.Path);
        sys.Extensions.AddRange(new[] { ".ccd", ".img" });

        var item = Assert.Single(Roms.ScanAndMatch(sys, new() { Roms.Dat("Game", img, ".img") }));
        Assert.Equal("g.cue", item.CurrentFileName);
        Assert.True(item.CanRename);
    }

    [Fact]
    public void Disks_of_a_playlist_are_not_renamed_or_moved()
    {
        using var t = new TempDir();
        var disk = Roms.Data(6);
        t.File("d1.chd", disk);
        t.File("game.m3u", Text("# comment\nd1.chd\n"));

        var items = Roms.ScanAndMatch(Ps2(t.Path), new() { Roms.Dat("Game", disk, ".chd") });

        var d1 = items.Single(i => i.CurrentFileName == "d1.chd");
        Assert.False(d1.CanRename);
        Assert.False(d1.IsChecked);
        Assert.Contains("game.m3u", d1.TargetText);
        Assert.All(items, i => Assert.True(i.KeepInPlace));
    }

    [Fact]
    public void Tracks_stay_listed_when_the_cue_is_not_a_target()
    {
        using var t = new TempDir();
        var data = Roms.Data(7);
        t.File("g.cue", Text("FILE g.bin BINARY"));
        t.File("g.bin", data);
        var sys = Ps2(t.Path);
        sys.Extensions.Remove(".cue");

        var item = Assert.Single(Roms.ScanAndMatch(sys, new() { Roms.Dat("Game", data, ".bin") }));
        Assert.True(item.IsOwned);
        Assert.False(item.CanRename);
    }

    [Fact]
    public void A_bin_without_a_cue_is_renamed_as_before()
    {
        using var t = new TempDir();
        var data = Roms.Data(8);
        t.File("g.bin", data);
        var item = Assert.Single(Roms.ScanAndMatch(Ps2(t.Path), new() { Roms.Dat("Game", data, ".bin") }));
        Assert.True(item.CanRename);
        Assert.False(item.KeepInPlace);
    }
}

public class ScanAndMoveTests
{
    [Fact]
    public void Cache_of_a_disconnected_folder_is_kept()
    {
        using var t = new TempDir();
        t.File("a/a.nes", Roms.Data(1));
        t.File("b/b.nes", Roms.Data(2));
        var (a, b) = (Path.Combine(t.Path, "a"), Path.Combine(t.Path, "b"));
        var sys = Roms.Sys(a, b);
        List<RomFile> Scan(Dictionary<string, RomFile> cache)
        {
            var off = new List<string>();
            var roms = RomScanner.Scan(sys, false, cache, null, default, null, off);
            return RomScanner.ForCache(roms, cache, off);
        }
        var cache = Scan(new()).ToDictionary(r => r.Path, StringComparer.OrdinalIgnoreCase);
        Directory.Move(b, b + "-off");
        File.Delete(Path.Combine(a, "a.nes"));
        // 外したフォルダの分は残り、つながっているフォルダで消したものは消える
        Assert.Equal("b.nes", Path.GetFileName(Assert.Single(Scan(cache)).Path));
    }

    [Fact]
    public void Files_already_in_the_unknown_folder_are_not_moved_again()
    {
        using var t = new TempDir();
        t.File("u.nes", Roms.Data(3));
        var sys = Roms.Sys(t.Path);
        sys.UnknownFolder = Path.Combine(t.Path, "unknown");
        for (int i = 0; i < 3; i++)
        {
            var paths = RomScanner.Scan(sys, true, new(), null, default).Select(r => r.Path).ToList();
            Assert.Equal(i > 0, paths.All(p => Matcher.IsInUnknownFolder(sys, p)));
            Renamer.MoveFiles(paths, sys.UnknownFolder, new Renamer.Result(new RenameRun(), 0, new()));
        }
        Assert.Equal("u.nes", Path.GetFileName(Assert.Single(Directory.GetFiles(sys.UnknownFolder))));
    }

    [Fact]
    public void A_moved_duplicate_does_not_take_the_place_of_the_real_file()
    {
        using var t = new TempDir();
        var data = Roms.Data(4);
        t.File("Zelda.nes", data);
        t.File("moved/Zelda.nes", data);
        var sys = Roms.Sys(t.Path);
        sys.UnknownFolder = Path.Combine(t.Path, "moved");
        var items = Matcher.Match(new() { Roms.Dat("Zelda", data) }, RomScanner.Scan(sys, true, new(), null, default), sys);
        Assert.Equal(Path.Combine(t.Path, "Zelda.nes"), items.Single(i => i.Status == MatchStatus.Match).Rom!.Path);
    }

    [Theory]
    [InlineData("ゲーム.nes", 932)]
    [InlineData("ゲーム.nes", 65001)]
    [InlineData("Pokémon.nes", 65001)]
    public void Inner_name_is_read_and_restored(string inner, int codePage)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        using var t = new TempDir();
        var data = Roms.Data(5);
        var p = Path.Combine(t.Path, "x.zip");
        using (var z = ZipFile.Open(p, ZipArchiveMode.Create, Encoding.GetEncoding(codePage)))
        {
            using (var s = z.CreateEntry(inner).Open()) s.Write(data);
            using (var s = z.CreateEntry("説明.txt").Open()) s.Write(new byte[] { 1 });
        }
        var sys = Roms.Sys(t.Path);
        var items = Roms.ScanAndMatch(sys, new() { Roms.Dat("New é", data) });
        Assert.Equal(inner, items[0].Rom!.InnerName);

        var r = Renamer.Execute(items, sys, true);
        using (var z = Archives.OpenZip(r.Run.Records[0].To))
            Assert.Equal(new[] { "New é.nes", "説明.txt" }, z.Entries.Select(e => e.FullName));
        Assert.Equal(1, Renamer.Undo(r.Run, new()));
        // ふつうの読み方（ほかのソフト）でも、同じ名前に見える
        using (var z = ZipFile.OpenRead(p))
            Assert.Equal(new[] { inner, "説明.txt" }, z.Entries.Select(e => e.FullName));
        using (var z = Archives.OpenZip(p))
        {
            Assert.Equal(new[] { inner, "説明.txt" }, z.Entries.Select(e => e.FullName));
            using var ms = new MemoryStream();
            using (var s = z.Entries[0].Open()) s.CopyTo(ms);
            Assert.Equal(data, ms.ToArray());
        }
        Assert.Single(Directory.GetFiles(t.Path));
    }

    [Fact]
    public void Editing_a_system_keeps_the_same_object()
    {
        var a = new SystemConfig { Name = "A", RomFolders = new() { "x" } };
        var b = a.Clone();
        b.Name = "B";
        b.RomFolders.Add("y");
        a.CopyFrom(b);
        Assert.Equal("B", a.Name);
        Assert.Equal(b.Id, a.Id);
        Assert.Equal(2, a.RomFolders.Count);
    }
}

/// <summary>読めなかったセーブを、空のセーブで上書きしないこと</summary>
public class SaveMemoryTests
{
    [Fact]
    public void Nothing_is_written_until_the_save_was_applied()
    {
        using var t = new TempDir();
        var p = t.File("g.srm", new byte[] { 1, 2, 3 });
        var m = new SaveMemory(false);
        using (File.Open(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.ThrowsAny<IOException>(() => m.Read(p));
        Assert.True(m.Write(p, new byte[] { 9, 9, 9 }, true));
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(p));

        // 読めたあとは、今までどおり書く
        m.Read(p);
        var mem = new byte[4];
        m.Apply(mem);
        Assert.Equal(new byte[] { 1, 2, 3, 0 }, mem);
        mem[0] = 7;
        Assert.True(m.Write(p, mem, false));
        Assert.Equal(mem, File.ReadAllBytes(p));
        Assert.Single(Directory.GetFiles(t.Path));
    }

    [Fact]
    public void A_failed_write_is_tried_again()
    {
        using var t = new TempDir();
        var p = t.File("g.srm", new byte[] { 1 });
        var m = new SaveMemory(false);
        m.Read(p);
        m.Apply(new byte[1]);
        using (File.Open(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) Assert.False(m.Write(p, new byte[] { 2 }, false));
        Assert.True(m.Write(p, new byte[] { 2 }, false));
        Assert.Equal(new byte[] { 2 }, File.ReadAllBytes(p));
    }

    [Fact]
    public void Progress_that_cannot_be_written_at_the_end_is_kept_aside()
    {
        using var t = new TempDir();
        var p = t.File("g.srm", new byte[] { 1 });
        var m = new SaveMemory(false);
        m.Read(p);
        m.Apply(new byte[1]);
        using (File.Open(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            // 変わっていなければ、控えは増やさない
            Assert.False(m.Write(p, new byte[] { 1 }, true));
            Assert.Empty(Directory.GetFiles(t.Path, "*.bak"));
            Assert.False(m.Write(p, new byte[] { 2 }, true));
        }
        Assert.Equal(new byte[] { 1 }, File.ReadAllBytes(p));
        Assert.Equal(new byte[] { 2 }, File.ReadAllBytes(Assert.Single(Directory.GetFiles(t.Path, "g.srm.*.bak"))));
    }

    [Fact]
    public void Roms_next_to_the_saves_are_not_copied()
    {
        using var t = new TempDir();
        var sys = Roms.Sys(t.Path);
        var rom = t.File("ゲーム.zip", new byte[] { 1 });
        foreach (var n in new[] { "ゲーム.nes", "ゲーム.cue", "ゲーム.bin", "ゲーム.txt", "ゲーム.state1", "ゲーム.sav", "ゲーム.0.mcr", "ゲーム.xyz", "ゲーム.pure.zip", "ゲーム.7z" }) t.File(n, new byte[] { 2 });
        Assert.Null(CoreSaves.Sync(t.Path, "ゲーム", "game_1", true, f => SaveCarrier.IsNotCoreSave(f, "ゲーム", rom, sys)));
        Assert.Equal(new[] { "game_1.0.mcr", "game_1.pure.zip", "game_1.sav", "game_1.xyz" }, Directory.GetFiles(t.Path, "game_1*").Select(Path.GetFileName).Order(StringComparer.Ordinal));
        // ROM を使えなくても、写すセーブが無ければ失敗にならない
        using (File.Open(rom, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.Null(CoreSaves.Sync(t.Path, "ゲーム", "game_2", true, f => SaveCarrier.IsNotCoreSave(f, "ゲーム", rom, sys)));
    }

    [Fact]
    public void A_clock_of_another_size_is_not_used()
    {
        using var t = new TempDir();
        var p = t.File("g.rtc", new byte[] { 1, 2, 3 });
        var m = new SaveMemory(true);
        m.Read(p);
        var mem = new byte[8];
        m.Apply(mem);
        Assert.All(mem, b => Assert.Equal(0, b));
        mem[0] = 5;
        Assert.True(m.Write(p, mem, false));
        Assert.Equal(mem, File.ReadAllBytes(p));
        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Assert.Single(Directory.GetFiles(t.Path, "*.bak"))));
    }

    [Fact]
    public void A_core_save_that_cannot_be_copied_is_reported()
    {
        using var t = new TempDir();
        var p = t.File("ゲーム.sav", new byte[] { 1 });
        using (File.Open(p, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            Assert.NotNull(CoreSaves.Sync(t.Path, "ゲーム", "game_1", true));
        Assert.Single(Directory.GetFiles(t.Path));
        Assert.Null(CoreSaves.Sync(t.Path, "ゲーム", "game_1", true));
        Assert.Equal(2, Directory.GetFiles(t.Path).Length);
    }
}
