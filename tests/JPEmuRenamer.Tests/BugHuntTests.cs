// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows.Media;
using System.Windows.Media.Imaging;
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;
using JPEmuRenamer.Ui;

namespace JPEmuRenamer.Tests;

/// <summary>機種の名前を変えても、セーブなどが見つかり、何も失われないこと</summary>
public class SystemRenameTests
{
    private readonly AppSettings app = new();
    private readonly List<string> problems = new();

    private static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    private SystemConfig Setup(TempDir t, string mode = "PerSystem", string name = "旧")
    {
        app.Play.SaveDir = Path.Combine(t.Path, "saves");
        app.Play.StateDir = Path.Combine(t.Path, "states");
        app.Play.ScreenshotDir = Path.Combine(t.Path, "shots");
        app.Play.FolderMode = mode;
        var sys = new SystemConfig { Name = name, Extensions = { ".nes" }, RomFolders = { Path.Combine(t.Path, "roms") } };
        app.Systems.Add(sys);
        return sys;
    }

    private void Rename(SystemConfig sys, string name, params string[] keys) => SystemFolders.Rename(app, sys, name, keys, problems);

    [Theory]
    [InlineData("PerSystem")]
    [InlineData("PerGame")]
    public void Saves_states_and_screenshots_are_found_after_renaming_the_system(string mode)
    {
        using var t = new TempDir();
        var sys = Setup(t, mode);
        var play = PlaySettings.Resolve(app.Play, sys.Play);
        var rom = Path.Combine(t.Path, "roms", "g.nes");
        var before = SaveFolders.Resolve(play, "旧", rom);
        Write(Path.Combine(before.SaveDir, "g.srm"), "s");
        Write(Path.Combine(before.SaveDir, "User", "card.raw"), "c");
        Write(Path.Combine(before.StateDir, "g.state1"), "q");
        Write(Path.Combine(before.ScreenshotDir, "g_20260101_000000.png"), "p");
        Rename(sys, "新");
        var after = SaveFolders.Resolve(play, "新", rom);
        Assert.Equal("s", File.ReadAllText(Path.Combine(after.SaveDir, "g.srm")));
        Assert.Equal("c", File.ReadAllText(Path.Combine(after.SaveDir, "User", "card.raw")));
        Assert.Equal("q", File.ReadAllText(Path.Combine(after.StateDir, "g.state1")));
        Assert.True(File.Exists(Path.Combine(after.ScreenshotDir, "g_20260101_000000.png")));
        Assert.False(Directory.Exists(Path.Combine(t.Path, "saves", "旧")));
        Assert.Empty(problems);
    }

    [Fact]
    public void Existing_files_are_never_overwritten_and_pairs_stay_together()
    {
        using var t = new TempDir();
        var sys = Setup(t);
        string S(string n, string f) => Path.Combine(t.Path, "saves", n, f);
        Write(S("旧", "a.srm"), "old"); Write(S("旧", "a.rtc"), "oldclock"); Write(S("旧", "b.srm"), "b"); Write(S("旧", "same.srm"), "x");
        Write(S("新", "a.srm"), "new"); Write(S("新", "same.srm"), "x");
        Rename(sys, "新");
        Assert.Equal("new", File.ReadAllText(S("新", "a.srm")));
        Assert.Equal("old", File.ReadAllText(S("旧", "a.srm")));
        Assert.Equal("oldclock", File.ReadAllText(S("旧", "a.rtc")));
        Assert.False(File.Exists(S("新", "a.rtc")));
        Assert.Equal("b", File.ReadAllText(S("新", "b.srm")));
        Assert.False(File.Exists(S("旧", "same.srm")));
        Assert.Contains(S("旧", "a.srm"), Assert.Single(problems));
    }

    [Fact]
    public void Another_system_with_the_same_name_keeps_its_saves()
    {
        using var t = new TempDir();
        var sys = Setup(t);
        app.Systems.Add(new SystemConfig { Name = "旧" });
        Write(Path.Combine(t.Path, "saves", "旧", "a.srm"), "a");
        Rename(sys, "新");
        Assert.True(File.Exists(Path.Combine(t.Path, "saves", "旧", "a.srm")));
        Assert.True(File.Exists(Path.Combine(t.Path, "saves", "新", "a.srm")));
    }

    [Fact]
    public void Roms_are_not_moved_when_the_save_folder_is_the_rom_folder()
    {
        using var t = new TempDir();
        var sys = Setup(t);
        app.Play.SaveDir = Path.Combine(t.Path, "roms");
        Write(Path.Combine(t.Path, "roms", "旧", "a.nes"), "rom"); Write(Path.Combine(t.Path, "roms", "旧", "a.srm"), "s");
        Rename(sys, "新");
        Assert.True(File.Exists(Path.Combine(t.Path, "roms", "旧", "a.nes")));
        Assert.False(File.Exists(Path.Combine(t.Path, "roms", "新", "a.nes")));
        Assert.True(File.Exists(Path.Combine(t.Path, "roms", "新", "a.srm")));
    }

    [Fact]
    public void Shared_folders_stay_and_renaming_back_brings_older_saves_back()
    {
        using var t = new TempDir();
        var sys = Setup(t, "Shared");
        Write(Path.Combine(t.Path, "saves", "a.srm"), "a"); Write(Path.Combine(t.Path, "saves", "旧", "x.srm"), "x");
        Rename(sys, "新");
        Assert.True(File.Exists(Path.Combine(t.Path, "saves", "a.srm")));
        Assert.True(File.Exists(Path.Combine(t.Path, "saves", "旧", "x.srm")));
        // 前の版で名前を変えた人：元の名前に戻してから、もう一度変えると、両方のセーブが新しい名前に集まる
        app.Play.FolderMode = "PerSystem"; sys.Name = "新";
        Write(Path.Combine(t.Path, "saves", "新", "y.srm"), "y");
        Rename(sys, "旧"); sys.Name = "旧"; Rename(sys, "新");
        Assert.True(File.Exists(Path.Combine(t.Path, "saves", "新", "x.srm")));
        Assert.True(File.Exists(Path.Combine(t.Path, "saves", "新", "y.srm")));
    }
}

public class SmallBugTests
{
    [Fact]
    public void Replacing_an_icon_file_shows_the_new_picture()
    {
        using var t = new TempDir();
        var p = Path.Combine(t.Path, "icon.png");
        Color Load(Color c)
        {
            var px = new byte[] { c.B, c.G, c.R, 255 };
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, px, 4)));
            using (var fs = File.Create(p)) enc.Save(fs);
            var img = new FormatConvertedBitmap((BitmapSource)Converters_LoadImage(p)!, PixelFormats.Bgra32, null, 0);
            var got = new byte[img.PixelWidth * img.PixelHeight * 4];
            img.CopyPixels(got, img.PixelWidth * 4, 0);
            return Color.FromRgb(got[2], got[1], got[0]);
        }
        Assert.Equal(Colors.Red, Load(Colors.Red));
        Assert.Equal(Colors.Blue, Load(Colors.Blue));
    }

    private static ImageSource? Converters_LoadImage(string p) => BrushUtil.LoadImage(p);

    [Fact]
    public void Playstation_gets_a_dualshock_and_ps3_is_not_stopped_early()
    {
        Assert.Equal(517u, CoreCatalog.PadDevice("pcsx_rearmed"));
        Assert.Equal(261u, CoreCatalog.PadDevice("swanstation"));
        Assert.Equal(Retro.DeviceJoypad, CoreCatalog.PadDevice("snes9x"));
        Assert.False(CoreCatalog.CanStopEarly("rpcs3"));
        Assert.True(CoreCatalog.CanStopEarly("swanstation"));
    }
}

public class ScreenshotTests
{
    [Fact]
    public void Pictures_are_turned_upright_like_the_play_window()
    {
        // 1 2 3
        // 4 5 6
        var src = new[] { 1, 2, 3, 4, 5, 6 };
        var (p1, w1, h1) = Snapshots.Upright(src, 3, 2, 1);
        Assert.Equal((2, 3), (w1, h1));
        Assert.Equal(new[] { 3, 6, 2, 5, 1, 4 }, p1);
        Assert.Equal(new[] { 6, 5, 4, 3, 2, 1 }, Snapshots.Upright(src, 3, 2, 2).Pixels);
        Assert.Equal(new[] { 4, 1, 5, 2, 6, 3 }, Snapshots.Upright(src, 3, 2, 3).Pixels);
        Assert.Same(src, Snapshots.Upright(src, 3, 2, 0).Pixels);
    }

    [Fact]
    public void Saved_picture_keeps_its_pixels_and_shows_in_the_right_shape()
    {
        using var t = new TempDir();
        var p = Path.Combine(t.Path, "a.png");
        Snapshots.Save(p, new int[256 * 224], 256, 224, 0, 4.0 / 3.0);
        var img = (BitmapSource)Snapshots.Load(p)!;
        Assert.Equal((256, 224), (img.PixelWidth, img.PixelHeight));
        Assert.Equal(4.0 / 3.0, img.Width / img.Height, 2);
        Assert.Equal(96, Snapshots.DpiX(224, 144, 224.0 / 144));
    }

    [Fact]
    public void Newest_screenshot_of_the_game_is_shown_unless_a_named_picture_exists()
    {
        using var t = new TempDir();
        var sys = new SystemConfig { Name = "S" };
        var item = new GameItem(MatchStatus.NotInDat, "Game", null, new RomFile { Path = Path.Combine(t.Path, "Game.nes") }, "", null, false);
        string Put(string n) => t.File("S/" + n, new byte[] { 1 });
        Put("Game_20260101_000000.png");
        var second = Put("Game_20260102_000000_2.png");
        Put("Game_20260102_000000.png"); Put("Game_2_20270101_000000.png"); Put("Game_note.png");
        Assert.Equal(Path.GetFullPath(second), Path.GetFullPath(Snapshots.OwnShotFor(t.Path, sys, item)!));
        var own = Put("Game.png");
        Assert.Equal(Path.GetFullPath(own), Path.GetFullPath(Snapshots.OwnShotFor(t.Path, sys, item)!));
    }

    [Fact]
    public void Screenshots_in_the_same_second_get_different_names()
    {
        using var t = new TempDir();
        var names = Enumerable.Range(0, 4).Select(_ => { var p = Snapshots.NewScreenshotPath(t.Path, "g"); File.WriteAllText(p, ""); return p; }).ToList();
        Assert.Equal(4, names.Distinct().Count());
    }

    [Fact]
    public void Vertical_wonderswan_games_are_recognized()
    {
        using var t = new TempDir();
        bool Portrait(byte first, byte flags, int size = 64)
        {
            var b = new byte[size];
            if (size >= 16) { b[^16] = first; b[^4] = flags; }
            return WonderSwan.IsPortrait(t.File("a.ws", b));
        }
        Assert.True(Portrait(0xEA, 0x05));
        Assert.False(Portrait(0xEA, 0x04));
        Assert.False(Portrait(0x00, 0x05));
        Assert.False(Portrait(0, 0, 8));
        Assert.False(WonderSwan.IsPortrait(Path.Combine(t.Path, "none.ws")));
    }
}

/// <summary>機種の名前を変えても、どの機種かを忘れない</summary>
public class RenamedSystemTests
{
    private static SystemConfig Make(SystemPreset p, string? name = null, bool remember = true) => new()
    {
        Name = name ?? p.Name, Preset = remember ? p.Name : "", IconKind = p.Icon, Extensions = SystemPresets.ParseExtensions(p.Extensions)
    };

    [Fact]
    public void Renaming_keeps_machine_core_and_box_art_for_every_preset()
    {
        foreach (var p in SystemPresets.All)
        {
            SystemConfig before = Make(p), after = Make(p, "わたしの" + p.Name + "改");
            Assert.Equal(p.Name, SystemPresets.KeyOf(after));
            Assert.Equal(CoreCatalog.SystemKeyOf(before), CoreCatalog.SystemKeyOf(after));
            Assert.Equal(CoreCatalog.CoreNameFor(before), CoreCatalog.CoreNameFor(after));
            Assert.Equal(CoreCatalog.CandidatesFor(before).Select(c => c.Name), CoreCatalog.CandidatesFor(after).Select(c => c.Name));
            Assert.Equal(CoreCatalog.OnlineCoreFor(before), CoreCatalog.OnlineCoreFor(after));
            Assert.Equal(CoreCatalog.BiosHintFor(before), CoreCatalog.BiosHintFor(after));
        }
    }

    [Fact]
    public void Another_preset_name_or_unrelated_extensions_switch_the_machine()
    {
        var sys = Make(SystemPresets.All.First(p => p.Name == "ファミコン"), "スーパーファミコン");
        Assert.Equal("スーパーファミコン", SystemPresets.KeyOf(sys));
        sys.Name = "遊ぶ用";
        Assert.Equal("ファミコン", SystemPresets.KeyOf(sys));
        sys.Extensions = new() { ".sfc", ".zip" };
        Assert.Null(SystemPresets.KeyOf(sys));
        Assert.Equal("スーパーファミコン", CoreCatalog.SystemKeyOf(sys));
    }

    [Fact]
    public void Old_settings_are_filled_only_when_the_extensions_leave_one_choice()
    {
        var sgx = new SystemConfig { Name = "PCエンジンSG", Extensions = new() { ".sgx", ".pce", ".zip" } };
        SystemPresets.FillPreset(sgx);
        Assert.Equal("PCエンジン スーパーグラフィックス", sgx.Preset);
        Assert.Equal("mednafen_supergrafx", CoreCatalog.CoreNameFor(sgx));
        foreach (var p in SystemPresets.All)
        {
            var old = Make(p, "わたしの" + p.Name + "改", remember: false);
            SystemPresets.FillPreset(old);
            Assert.True(old.Preset == "" || old.Preset == p.Name, p.Name + " → " + old.Preset);
        }
        var arcade = new SystemConfig { Name = "基板いろいろ", Extensions = new() { ".zip" } };
        SystemPresets.FillPreset(arcade);
        Assert.Equal("", arcade.Preset);
    }
}
