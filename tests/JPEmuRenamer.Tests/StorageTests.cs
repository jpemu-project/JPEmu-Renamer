// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Tests;

/// <summary>
/// 設定・読み込みの記録・リネームの記録・ゲームごとの設定の読み書き。
/// テストの間は本物の data フォルダ（テストの exe の横）を使うので、前の中身を退避して、終わったら戻す
/// </summary>
public sealed class StorageTests : IDisposable
{
    private readonly string backup = Path.Combine(Path.GetTempPath(), "jpemu-test-data-" + Guid.NewGuid().ToString("N")[..8]);

    public StorageTests()
    {
        if (Directory.Exists(Storage.DataDir)) CopyDir(Storage.DataDir, backup);
        foreach (var f in Directory.GetFiles(Storage.DataDir, "*", SearchOption.AllDirectories)) File.Delete(f);
        Storage.SetPortableRoot("");
    }

    public void Dispose()
    {
        Storage.SetPortableRoot("");
        foreach (var f in Directory.GetFiles(Storage.DataDir, "*", SearchOption.AllDirectories)) File.Delete(f);
        if (Directory.Exists(backup)) { CopyDir(backup, Storage.DataDir); Directory.Delete(backup, true); }
    }

    private static void CopyDir(string from, string to)
    {
        foreach (var f in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
        {
            var d = Path.Combine(to, Path.GetRelativePath(from, f));
            Directory.CreateDirectory(Path.GetDirectoryName(d)!);
            File.Copy(f, d, true);
        }
    }

    private static string SettingsJson => File.ReadAllText(Path.Combine(Storage.DataDir, "settings.json"));

    [Fact]
    public void Settings_round_trip()
    {
        using var t = new TempDir();
        var sys = new SystemConfig { Name = "ファミコン", Extensions = new() { ".nes" }, RomFolders = new() { t.Path }, HeaderMode = "Exclude" };
        Storage.SaveSettings(new AppSettings { Language = "ja", Systems = new() { sys }, QuickKeysMigrated = true });

        var back = Storage.LoadSettings();

        var s = Assert.Single(back.Systems);
        Assert.Equal("ファミコン", s.Name);
        Assert.Equal(t.Path, Assert.Single(s.RomFolders));
        Assert.Equal("Exclude", s.HeaderMode);
        Assert.Equal(sys.Id, s.Id);
        Assert.True(back.QuickKeysMigrated);
    }

    [Fact]
    public void Broken_settings_are_kept_as_a_backup_and_defaults_are_used()
    {
        File.WriteAllText(Path.Combine(Storage.DataDir, "settings.json"), "{ this is not json");

        var s = Storage.LoadSettings();

        Assert.Empty(s.Systems);
        Assert.True(File.Exists(Path.Combine(Storage.DataDir, "settings.json.broken")));
    }

    [Fact]
    public void Paths_inside_the_exe_folder_are_stored_relative()
    {
        var inside = Path.Combine(Storage.AppDir, "roms", "nes");
        Assert.True(Storage.IsPortable(inside));
        Assert.False(Path.IsPathRooted(Storage.ToStoredPath(inside)));
        Assert.Equal(inside, Storage.ResolvePath(Storage.ToStoredPath(inside)));
    }

    [Fact]
    public void Portable_root_stores_paths_inside_it_relative_and_others_absolute()
    {
        var root = Path.GetFullPath(Path.Combine(Storage.AppDir, ".."));
        var rom = Path.Combine(root, "_jpemu_test_rom", "nes");
        Assert.True(Path.IsPathRooted(Storage.ToStoredPath(rom)));   // 基準フォルダが無いときは絶対パス

        var stored = Storage.PortableRootStoredForm(root);
        Assert.NotNull(stored);
        Storage.SetPortableRoot(stored);

        Assert.Equal(root, Storage.PortableRootFull);
        Assert.Equal(@"..\_jpemu_test_rom\nes", Storage.ToStoredPath(rom));
        Assert.True(Storage.IsPortable(rom));
        Assert.True(Path.IsPathRooted(Storage.ToStoredPath(@"C:\Windows")));
    }

    [Fact]
    public void Portable_root_must_contain_the_exe_folder()
    {
        using var t = new TempDir();
        Assert.Null(Storage.PortableRootStoredForm(t.Path));
    }

    [Fact]
    public void Settings_keep_relative_paths_under_the_portable_root_and_load_them_back()
    {
        var root = Path.GetFullPath(Path.Combine(Storage.AppDir, ".."));
        var rom = Path.Combine(root, "_jpemu_test_rom", "nes");
        var stored = Storage.PortableRootStoredForm(root)!;
        Storage.SetPortableRoot(stored);
        var sys = new SystemConfig { Name = "ファミコン", RomFolders = new() { rom } };
        Storage.SaveSettings(new AppSettings { PortableRoot = stored, Systems = new() { sys } });

        Assert.Contains(@"..\\_jpemu_test_rom\\nes", SettingsJson);
        var back = Storage.LoadSettings();
        Assert.Equal(rom, back.Systems[0].RomFolders[0]);
        // 読み込んで保存し直しても、相対パスのまま
        Storage.SaveSettings(back);
        Assert.Contains(@"..\\_jpemu_test_rom\\nes", SettingsJson);
    }

    [Fact]
    public void Cache_round_trip()
    {
        using var t = new TempDir();
        var path = Path.Combine(t.Path, "a.nes");
        Storage.SaveCache("sys1", new[] { new RomFile { Path = path, Crc = 0x1234, CrcNoHeader = 0x5678, Size = 10, LastWriteTicks = 99 } });

        var c = Storage.LoadCache("sys1");

        // exe と別のドライブのパスは、ドライブ文字が変わったとき用の項目も足される（GitHub ではリポジトリが D:、一時フォルダが C:）
        var r = c[path];
        Assert.Equal(path, r.Path);
        Assert.All(c.Values, v => Assert.Equal(0x1234u, v.Crc));
        Assert.Equal(0x1234u, r.Crc);
        Assert.Equal(0x5678u, r.CrcNoHeader);
        Assert.True(c.ContainsKey(path.ToUpperInvariant()));   // パスの大文字小文字は区別しない
        Storage.DeleteCache("sys1");
        Assert.Empty(Storage.LoadCache("sys1"));
    }

    [Fact]
    public void Cache_on_another_drive_is_also_found_on_the_exe_drive()
    {
        // 例：USB メモリが E: から F: に変わっても、読み込みの記録を使えるように
        var other = (char.ToUpperInvariant(Storage.AppDir[0]) == 'Q' ? 'R' : 'Q') + @":\roms\a.nes";
        Storage.SaveCache("sys2", new[] { new RomFile { Path = other, Crc = 7, Size = 1 } });

        var c = Storage.LoadCache("sys2");

        Assert.True(c.ContainsKey(other));
        var moved = Storage.AppDir[0] + other[1..];
        if (char.ToUpperInvariant(Storage.AppDir[0]) != char.ToUpperInvariant(Environment.SystemDirectory[0]))
            Assert.Equal(moved, c[moved].Path);   // システムのドライブ以外で動かしているときだけ読み替える
        Storage.DeleteCache("sys2");
    }

    [Fact]
    public void History_round_trip_and_keeps_the_last_50_runs()
    {
        var runs = Enumerable.Range(0, 60).Select(i => new RenameRun
        {
            SystemId = "s" + i,
            Records = { new RenameRecord { From = $@"C:\r\{i}.nes", To = $@"C:\r\new{i}.nes", InnerFrom = "a", InnerTo = "b" } }
        }).ToList();

        Storage.SaveHistory(runs);
        var back = Storage.LoadHistory();

        Assert.Equal(50, back.Count);
        Assert.Equal("s10", back[0].SystemId);
        var rec = back[^1].Records[0];
        Assert.Equal(@"C:\r\59.nes", Storage.ResolveRecord(rec).from);
        Assert.Equal("b", rec.InnerTo);
    }

    [Fact]
    public void Game_overrides_with_cheats_round_trip_and_empty_removes_the_file()
    {
        var g = new GameOverrides { Cheats = { new CheatEntry { Enabled = true, Name = "無敵", Format = "GameShark", Code = "8009C6E4 03E7\r\nD009C6E4 0001" } } };
        Storage.SaveGame("ABCD1234", g);
        var file = Path.Combine(Storage.DataDir, "games", "ABCD1234.json");
        Assert.True(File.Exists(file));
        Assert.DoesNotContain("IsEmpty", File.ReadAllText(file));

        var back = Storage.LoadGame("ABCD1234");
        var c = Assert.Single(back.Cheats);
        Assert.Equal("無敵", c.Name);
        Assert.True(c.Enabled);
        Assert.Equal(g.Cheats[0].Code, c.Code);

        Storage.SaveGame("ABCD1234", new GameOverrides());
        Assert.False(File.Exists(file));
    }

    [Fact]
    public void Unknown_game_gives_empty_overrides()
    {
        var g = Storage.LoadGame("00000000");
        Assert.True(g.IsEmpty);
    }
}
