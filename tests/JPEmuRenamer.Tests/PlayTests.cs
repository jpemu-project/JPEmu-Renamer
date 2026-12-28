// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Tests;

/// <summary>セーブの引き継ぎ（一時名 game_CRC との写し合い）と、クイックセーブのキーの移し替え</summary>
public class CoreSavesTests
{
    [Fact]
    public void Save_is_copied_to_the_temporary_name_and_the_original_is_kept()
    {
        using var t = new TempDir();
        var orig = t.File("ゼルダ.sav", new byte[] { 1, 2, 3 });

        CoreSaves.Sync(t.Path, "ゼルダ", "game_1234ABCD", keepSource: true);

        Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(t.Path, "game_1234ABCD.sav")));
        Assert.True(File.Exists(orig));
    }

    [Fact]
    public void Writing_back_replaces_the_original_and_removes_the_temporary_save()
    {
        using var t = new TempDir();
        var orig = t.File("ゼルダ.sav", new byte[] { 1 });
        File.SetLastWriteTimeUtc(orig, DateTime.UtcNow.AddMinutes(-10));
        var temp = t.File("game_1234ABCD.sav", new byte[] { 9, 9 });

        CoreSaves.Sync(t.Path, "game_1234ABCD", "ゼルダ", keepSource: false);

        Assert.Equal(new byte[] { 9, 9 }, File.ReadAllBytes(orig));
        Assert.False(File.Exists(temp));
    }

    [Fact]
    public void A_newer_destination_is_not_overwritten()
    {
        using var t = new TempDir();
        var src = t.File("game_1.sav", new byte[] { 1 });
        File.SetLastWriteTimeUtc(src, DateTime.UtcNow.AddHours(-1));
        var dst = t.File("ゲーム.sav", new byte[] { 2 });

        CoreSaves.Sync(t.Path, "game_1", "ゲーム", keepSource: true);

        Assert.Equal(new byte[] { 2 }, File.ReadAllBytes(dst));
    }

    [Fact]
    public void Srm_files_are_left_alone_and_subfolders_are_handled()
    {
        using var t = new TempDir();
        t.File("ゲーム.srm", new byte[] { 1 });
        t.File("melonDS\\ゲーム.dsv", new byte[] { 7 });

        CoreSaves.Sync(t.Path, "ゲーム", "game_X", keepSource: true);

        Assert.False(File.Exists(Path.Combine(t.Path, "game_X.srm")));
        Assert.Equal(new byte[] { 7 }, File.ReadAllBytes(Path.Combine(t.Path, "melonDS", "game_X.dsv")));
    }

    [Fact]
    public void Similar_names_are_not_touched()
    {
        using var t = new TempDir();
        t.File("ゲーム2.sav", new byte[] { 5 });

        CoreSaves.Sync(t.Path, "ゲーム", "game_X", keepSource: false);

        Assert.True(File.Exists(Path.Combine(t.Path, "ゲーム2.sav")));
        Assert.False(File.Exists(Path.Combine(t.Path, "game_X2.sav")));
    }

    [Fact]
    public void Missing_save_folder_does_not_throw()
    {
        CoreSaves.Sync(Path.Combine(Path.GetTempPath(), "jpemu-no-such-" + Guid.NewGuid()), "a", "b", keepSource: false);
    }
}

public class QuickKeysTests
{
    private const int F2 = 0x71, F3 = 0x72, F4 = 0x73, F5 = 0x74, Alt = 0x12;

    [Fact]
    public void Defaults_are_alt_f2_and_alt_f3()
    {
        var d = InputProfile.CreateDefault();
        var s = Assert.Single(d.Hotkeys["SaveState"]);
        var l = Assert.Single(d.Hotkeys["LoadState"]);
        Assert.Equal((F2, Alt), (s.Code, s.With));
        Assert.Equal((F3, Alt), (l.Code, l.With));
        Assert.False(d.MigrateQuickKeys());
    }

    [Fact]
    public void Old_defaults_move_to_the_new_keys()
    {
        var p = InputProfile.CreateDefault();
        p.Hotkeys["SaveState"] = new() { InputBinding.Key(F2) };
        p.Hotkeys["LoadState"] = new() { InputBinding.Key(F4) };

        Assert.True(p.MigrateQuickKeys());
        Assert.Equal((F2, Alt), (p.Hotkeys["SaveState"][0].Code, p.Hotkeys["SaveState"][0].With));
        Assert.Equal((F3, Alt), (p.Hotkeys["LoadState"][0].Code, p.Hotkeys["LoadState"][0].With));
    }

    [Fact]
    public void Keys_the_user_changed_are_kept()
    {
        var p = InputProfile.CreateDefault();
        p.Hotkeys["SaveState"] = new() { InputBinding.Key(F5) };
        p.Hotkeys["LoadState"] = new() { InputBinding.Key(F4), InputBinding.Button(InputProfile.PadY) };

        Assert.False(p.MigrateQuickKeys());
        Assert.Equal(F5, Assert.Single(p.Hotkeys["SaveState"]).Code);
        Assert.Equal(2, p.Hotkeys["LoadState"].Count);
    }
}

public class MenuButtonTests
{
    [Fact]
    public void Default_menu_uses_f1_and_back_plus_start_not_guide()
    {
        var d = InputProfile.CreateDefault();
        var menu = d.Hotkeys["Menu"];
        Assert.DoesNotContain(menu, b => b.Kind == "Button" && b.Code == InputProfile.PadGuide);
        var combo = Assert.Single(menu, b => b.Kind == "Button");
        Assert.Equal((InputProfile.PadStart, InputProfile.PadBack + 1), (combo.Code, combo.With));
        Assert.Equal("🎮 Back+Start", InputManager.Describe(combo));
        Assert.False(d.MigrateMenuButton());
    }

    [Fact]
    public void Guide_in_menu_is_replaced_and_other_bindings_are_kept()
    {
        var p = InputProfile.CreateDefault();
        p.Hotkeys["Menu"] = new() { InputBinding.Key(0x70), InputBinding.Button(InputProfile.PadGuide), InputBinding.Button(InputProfile.PadRStick) };

        Assert.True(p.MigrateMenuButton());

        var menu = p.Hotkeys["Menu"];
        Assert.Equal(3, menu.Count);
        Assert.Equal(0x70, menu[0].Code);
        Assert.Equal((InputProfile.PadStart, InputProfile.PadBack + 1), (menu[1].Code, menu[1].With));
        Assert.Equal(InputProfile.PadRStick, menu[2].Code);
        Assert.False(p.MigrateMenuButton());
    }

    [Fact]
    public void Menu_without_guide_is_left_alone()
    {
        var p = InputProfile.CreateDefault();
        p.Hotkeys["Menu"] = new() { InputBinding.Button(InputProfile.PadRStick) };
        Assert.False(p.MigrateMenuButton());
        Assert.Equal(InputProfile.PadRStick, Assert.Single(p.Hotkeys["Menu"]).Code);
    }
}

public class FastForwardTests
{
    private const int F8 = 0x77;

    private static InputProfile Old()
    {
        var p = InputProfile.CreateDefault();
        p.Hotkeys.Remove("FastForwardToggle"); // 2.1.3 までに保存した割り当て
        return p;
    }

    [Fact]
    public void Default_speed_is_double_and_the_toggle_is_f8_and_back_plus_r1()
    {
        var s = PlaySettings.Resolve(new PlaySettings());
        Assert.Equal(2, s.FastSpeed);
        var t = InputProfile.CreateDefault().Hotkeys["FastForwardToggle"];
        Assert.Equal(F8, Assert.Single(t, b => b.Kind == "Key").Code);
        Assert.Equal("🎮 Back+RB", InputManager.Describe(Assert.Single(t, b => b.Kind == "Button")));
    }

    [Fact]
    public void Old_profile_gets_the_toggle_when_resolved()
    {
        var s = PlaySettings.Resolve(new PlaySettings { Input = Old() });
        Assert.Equal(2, s.Input!.Hotkeys["FastForwardToggle"].Count);
    }

    [Fact]
    public void Keys_already_in_use_are_not_taken()
    {
        var p = Old();
        p.Hotkeys["Screenshot"] = new() { InputBinding.Key(F8) };
        p.AddMissingHotkeys();
        Assert.Equal("Button", Assert.Single(p.Hotkeys["FastForwardToggle"]).Kind);
    }

    [Fact]
    public void Cleared_toggle_stays_empty()
    {
        var p = InputProfile.CreateDefault();
        p.Hotkeys["FastForwardToggle"] = new();
        p.AddMissingHotkeys();
        Assert.Empty(p.Hotkeys["FastForwardToggle"]);
    }

    [Fact]
    public void Slow_motion_is_half_speed_on_f9_and_back_plus_l1_and_added_to_old_profiles()
    {
        var p = InputProfile.CreateDefault();
        p.Hotkeys.Remove("SlowMotion");
        p.Hotkeys.Remove("SlowMotionToggle");
        var s = PlaySettings.Resolve(new PlaySettings { Input = p });
        Assert.Equal(50, s.SlowSpeed);
        var t = s.Input!.Hotkeys["SlowMotionToggle"];
        Assert.Equal(0x78, Assert.Single(t, b => b.Kind == "Key").Code);
        Assert.Equal("🎮 Back+LB", InputManager.Describe(Assert.Single(t, b => b.Kind == "Button")));
        Assert.Empty(InputProfile.CreateDefault().Hotkeys["SlowMotion"]);
    }

    [Fact]
    public void Speed_can_be_changed_per_system_and_game()
    {
        var s = PlaySettings.Resolve(new PlaySettings { FastSpeed = 3 }, new PlaySettings { FastSpeed = 0 }, new PlaySettings());
        Assert.Equal(0, s.FastSpeed);
    }
}

public unsafe class FastForwardVideoTests
{
    private static EmulatorSession Session(string core) => new(new SessionRequest(core, @"C:\none\t.bin", null,
        new SystemConfig { Name = "t" }, "CAFE0001", "t", PlaySettings.Resolve(new PlaySettings()), @"C:\none", new PreviewOptions(1, 0, 0)));

    private static void Set(EmulatorSession s, string name, object v)
    {
        const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        var p = typeof(EmulatorSession).GetProperty(name, f);
        if (p != null) p.SetValue(s, v);
        else typeof(EmulatorSession).GetField(name, f)!.SetValue(s, v);
    }

    /// <summary>省くコマで絵を1枚送り、画面に届いたか</summary>
    private static bool Shown(bool emptyFirst)
    {
        var s = Session("x");
        s.OnPixelFormat(1); // XRGB8888
        Set(s, "publishFrames", true);
        if (emptyFirst) s.OnVideo(IntPtr.Zero, 4, 4, 16);
        Set(s, "skipVideo", true);
        var px = stackalloc int[16];
        s.OnVideo((IntPtr)px, 4, 4, 16);
        int[] buf = new int[16];
        var serial = 0L;
        return s.TryGetFrame(ref buf, out _, out _, ref serial);
    }

    [Fact]
    public void Skipped_frames_are_dropped_only_when_the_core_always_sends_a_picture()
    {
        Assert.False(Shown(emptyFirst: false));
        Assert.True(Shown(emptyFirst: true));
    }

    [Theory]
    [InlineData("dosbox_pure", false)]
    [InlineData("nestopia", true)]
    public void Dosbox_is_not_told_about_fast_forward(string core, bool told)
    {
        var s = Session(core);
        Set(s, "FastForwarding", true);
        Assert.Equal(told, ((IRetroHost)s).FastForwarding);
    }
}
