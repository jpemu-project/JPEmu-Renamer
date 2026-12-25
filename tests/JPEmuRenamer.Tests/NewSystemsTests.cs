// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;
using JPEmuRenamer.Ui;

namespace JPEmuRenamer.Tests;

/// <summary>機種の登録もれと、フォルダごと扱うゲーム（ScummVM・Quake・Doom）</summary>
public class NewSystemsTests
{
    [Fact]
    public void Every_preset_has_a_picture_and_a_known_core()
    {
        Assert.Empty(SystemPresets.All.Where(p => MachineIcons.Get(p.Name) == null).Select(p => p.Name));
        Assert.Empty(SystemPresets.All.GroupBy(p => p.Name).Where(g => g.Count() > 1).Select(g => g.Key));
    }

    [Theory]
    [InlineData("ScummVM", "scummvm")]
    [InlineData("Doom", "prboom")]
    [InlineData("Quake", "tyrquake")]
    [InlineData("TIC-80", "tic80")]
    [InlineData("WASM-4", "wasm4")]
    [InlineData("Vircon32", "vircon32")]
    [InlineData("LowRes NX", "lowresnx")]
    [InlineData("セガ Hikaru", "odin")]
    [InlineData("DICE（初期のアーケード）", "dice")]
    [InlineData("Super A'Can", "funacan")]
    public void New_system_starts_with_its_core(string name, string core)
    {
        var p = Assert.Single(SystemPresets.All, x => x.Name == name);
        foreach (var shown in new[] { p.Name, p.NameEn })
        {
            var sys = new SystemConfig { Name = shown, Extensions = p.Extensions.Split(';').ToList() };
            Assert.Equal(core, CoreCatalog.CoreNameFor(sys));
        }
        Assert.NotNull(CoreCatalog.Get(core));
    }

    [Theory]
    [InlineData(@"C:\g\id1\pak0.pak", true, "id1 - pak0.pak")]
    [InlineData(@"C:\g\Monkey\monkey.scummvm", true, "monkey.scummvm")]
    [InlineData(@"C:\g\ゆめ\RPG_RT.ldb", true, "ゆめ")]
    [InlineData(@"C:\g\doom2.wad", false, "doom2.wad")]
    [InlineData(@"C:\g\Game\code\game.rpx", true, "game.rpx")]
    public void Files_that_need_their_folder_are_not_compressed(string path, bool bound, string shown)
    {
        Assert.Equal(bound, Matcher.IsBoundToFolder(path));
        Assert.Equal(!bound, RomArchiver.CanCompress(path));
        Assert.Equal(shown, Matcher.NameInList(path));
    }

    [Fact]
    public void Folder_games_in_a_japanese_folder_keep_their_names_and_neighbours()
    {
        using var t = new TempDir();
        var pak = t.File(@"クエイク\id1\pak0.pak", Roms.Data(1));
        t.File(@"クエイク\id1\pak1.pak", Roms.Data(2));

        var path = AsciiPaths.InFolder(pak, 1);

        Assert.NotNull(path);
        Assert.True(AsciiPaths.IsAscii(path!));
        Assert.EndsWith(@"\id1\pak0.pak", path);
        Assert.Equal(Roms.Data(1), File.ReadAllBytes(path!));
        Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(path)!, "pak1.pak")));
    }

    [Fact]
    public void Empty_scummvm_file_passes_a_game_file_so_that_the_core_detects_the_game()
    {
        using var t = new TempDir();
        var empty = t.File(@"a\game.scummvm", Array.Empty<byte>());
        Assert.Equal(empty, EmulatorSession.ScummVmContent(empty)); // ほかに何も無い
        var disk = t.File(@"a\MYSTHOUS.DSK", Roms.Data(1));
        t.File(@"a\あ.txt", Roms.Data(2));
        Assert.Equal(disk, EmulatorSession.ScummVmContent(empty));

        var withId = t.File(@"a\id.scummvm", "hires1\n"u8.ToArray());
        Assert.Equal(withId, EmulatorSession.ScummVmContent(withId));

        // 日本語の名前の .scummvm は、番号が書いてあっても自動の見分けにまかせる
        var japanese = t.File(@"a\ゲーム.scummvm", "hires1\n"u8.ToArray());
        Assert.Equal(disk, EmulatorSession.ScummVmContent(japanese));
    }

    [Fact]
    public void Wii_u_uses_the_built_in_core_with_opengl_and_the_others_stay_external()
    {
        var sys = new SystemConfig { Name = "Wii U", Extensions = new() { ".wua" } };
        Assert.Equal("cemu", CoreCatalog.CoreNameFor(sys));
        Assert.Equal("OpenGL", CoreCatalog.DefaultCoreOption(sys, "cemu", "cemu_gpu_api"));
        Assert.Equal("Japanese", CoreCatalog.CemuLanguage("ja"));
        Assert.Equal("English", CoreCatalog.CemuLanguage("pl"));

        // 外部のエミュレーターで起動する設定になるのは、内蔵コアが無い機種だけ
        var external = SystemPresets.All.Where(p => p.ExternalArgs != null && !CoreCatalog.HasCoreFor(p.Name)).Select(p => p.Name);
        Assert.Equal(new[] { "PS Vita", "Xbox", "Xbox 360" }, external.OrderBy(n => n, StringComparer.Ordinal));
    }

    [Fact]
    public void Wii_u_game_folder_in_a_japanese_path_keeps_its_content_folder()
    {
        using var t = new TempDir();
        var rpx = t.File(@"ゲーム\code\game.rpx", Roms.Data(1));
        t.File(@"ゲーム\content\data.bin", Roms.Data(2));

        var path = AsciiPaths.InFolder(rpx, 1);

        Assert.True(AsciiPaths.IsAscii(path!));
        Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(path)!, "..", "content", "data.bin")));
    }

    /// <summary>TITLE だけが入った PARAM.SFO</summary>
    private static byte[] Sfo(string title)
    {
        var text = System.Text.Encoding.UTF8.GetBytes(title + "\0");
        var b = new List<byte> { 0, (byte)'P', (byte)'S', (byte)'F', 1, 1, 0, 0 };
        void U32(int v) => b.AddRange(BitConverter.GetBytes(v));
        U32(36); U32(44); U32(1);
        b.AddRange(new byte[] { 0, 0, 4, 2 }); U32(text.Length); U32(text.Length); U32(0);
        b.AddRange(System.Text.Encoding.ASCII.GetBytes("TITLE\0\0\0"));
        b.AddRange(text);
        return b.ToArray();
    }

    [Fact]
    public void Ps3_folder_games_are_listed_once_each_with_their_title()
    {
        using var t = new TempDir();
        foreach (var (dir, title) in new[] { ("ディスク1", "ゲーム\nその1"), ("ディスク2", "ゲームその2") })
        {
            t.File(dir + @"\PS3_DISC.SFB", Roms.Data(1));
            t.File(dir + @"\PS3_GAME\PARAM.SFO", Sfo(title));
            t.File(dir + @"\PS3_GAME\USRDIR\EBOOT.BIN", Roms.Data(2));
        }
        t.File(@"NPJB00001\PARAM.SFO", Sfo("ダウンロード版"));
        t.File(@"NPJB00001\USRDIR\EBOOT.BIN", Roms.Data(3));
        t.File(@"セーブ\PARAM.SFO", Sfo("セーブデータ"));
        t.File(@"壊れた\PARAM.SFO", Roms.Data(4));
        t.File(@"壊れた\USRDIR\EBOOT.BIN", Roms.Data(4));

        var sys = new SystemConfig { Name = "プレイステーション3", Extensions = new() { ".iso", ".sfb", ".sfo", ".pkg" }, RomFolders = new() { t.Path } };
        var roms = RomScanner.Scan(sys, true, new(), null, CancellationToken.None);

        Assert.Equal(4, roms.Select(r => r.Crc).Distinct().Count());
        Assert.Equal(new[] { "ゲーム その1", "ゲームその2", "ダウンロード版", "壊れた" },
            Matcher.Match(new(), roms, sys).Select(i => i.Title).OrderBy(x => x, StringComparer.Ordinal));
        Assert.All(roms, r => Assert.False(RomArchiver.CanCompress(r.Path)));
    }

    [Fact]
    public void Ps3_system_software_is_needed_until_it_is_installed()
    {
        using var t = new TempDir();
        var sys = new SystemConfig { Name = "プレイステーション3", Extensions = new() { ".iso" } };
        Assert.Equal("rpcs3", CoreCatalog.CoreNameFor(sys));
        Assert.Equal("opengl", CoreCatalog.DefaultCoreOption(sys, "rpcs3", "rpcs3_renderer"));
        Assert.Equal("PS3UPDAT.PUP", CoreCatalog.MissingBios(sys, t.Path));

        t.File(@"rpcs3\dev_flash\vsh\etc\version.txt", Roms.Data(1));
        Assert.Null(CoreCatalog.MissingBios(sys, t.Path));
    }

    [Fact]
    public void Disc_keys_follow_the_game_and_never_overwrite()
    {
        using var t = new TempDir();
        var iso = t.File("a.iso", Roms.Data(1));
        t.File("a.dkey", Roms.Data(2));
        t.File("a.key", Roms.Data(3));
        var other = t.File("b.key", Roms.Data(4));
        var before = File.ReadAllBytes(other);
        var errors = new List<string>();

        DiscKeys.Carry(iso, Path.Combine(t.Path, "b.iso"), errors);

        Assert.True(File.Exists(Path.Combine(t.Path, "b.dkey")));
        Assert.True(File.Exists(Path.Combine(t.Path, "a.key")));
        Assert.Equal(before, File.ReadAllBytes(other));
        Assert.Single(errors);
    }
}
