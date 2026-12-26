// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Tests;

/// <summary>改造コード（形式の判定・コアへの渡し方・Dolphin の INI）</summary>
public class CheatTests
{
    [Theory]
    [InlineData("fceumm", "SXIOPO", "Game Genie")]
    [InlineData("mesen", "0075FF09", "Pro Action Replay")]
    [InlineData("nestopia", "0075:09", "Raw")]
    [InlineData("snes9x", "C2AB-6DA4", "Game Genie")]
    [InlineData("snes9x", "7E0DBE05", "Pro Action Replay")]
    [InlineData("gambatte", "00A-17B-C49", "Game Genie")]
    [InlineData("mupen64plus_next", "8009C6E4 03E7", "GameShark")]
    [InlineData("mgba", "32000123 00A5", "CodeBreaker")]
    [InlineData("melondsds", "0209F4C8 000003E7", "Action Replay")]
    [InlineData("ppsspp", "_L 0x2089F4C8 0x000003E7", "CWCheat")]
    [InlineData("genesis_plus_gx", "00C1-23A5", "Pro Action Replay")]
    [InlineData("genesis_plus_gx", "FFF4A3:0063", "Pro Action Replay")]
    [InlineData("snes9x", "hello", "Raw")]
    public void Format_is_detected_from_how_the_code_looks(string core, string code, string expected) =>
        Assert.Equal(expected, CheatSupport.Detect(core, code));

    [Fact]
    public void Unsupported_cores_have_no_formats()
    {
        Assert.False(CheatSupport.Supports("fbneo"));
        Assert.Empty(CheatSupport.FormatsFor("fbneo"));
        Assert.True(CheatSupport.Supports("snes9x"));
        Assert.Equal("Raw", CheatSupport.FormatsFor("snes9x")[^1]);
    }

    [Fact]
    public void Lines_are_joined_with_plus_or_sent_one_by_one()
    {
        var e = new CheatEntry { Code = "8009C6E4 03E7\r\n  D009C6E4  0001 \n\n8009C6E5 0063" };
        Assert.Equal(new[] { "8009C6E4 03E7+D009C6E4 0001+8009C6E5 0063" }, CheatSupport.ForCore("mupen64plus_next", e));
        Assert.Equal(3, CheatSupport.ForCore("mesen-s", e).Count());
        Assert.Empty(CheatSupport.ForCore("snes9x", new CheatEntry { Code = "  \n " }));
    }

    [Theory]
    [InlineData("snes9x", "7E3EA2 9F", "7E3EA29F")]
    [InlineData("snes9x", "7E3EA2:9F", "7E3EA29F")]
    [InlineData("snes9x", "7E3EA2 : 9F", "7E3EA29F")]
    [InlineData("fceumm", "0075 : 09", "0075:09")]
    [InlineData("snes9x", "７Ｅ３ＥＡ２　９Ｆ", "7E3EA29F")]
    [InlineData("snes9x", "7E3EA29F ※XOR26", "7E3EA29F")]
    [InlineData("snes9x", "7E3EA2 9F 所持金\n7E3EA3 86 (max)", "7E3EA29F+7E3EA386")]
    [InlineData("snes9x", "7E3EA2 9F 7E3EA3 86", "7E3EA29F+7E3EA386")]
    [InlineData("snes9x", "C2AB-6DA4", "C2AB-6DA4")]
    [InlineData("snes9x", "7E2351 XX(FF)\n7E2351 FF", "7E2351FF")]
    [InlineData("fceumm", "0075 09", "0075:09")]
    [InlineData("mesen", "0075FF 09", "0075FF09")]
    [InlineData("nestopia", "SXIOPO AEKPTZGA", "SXIOPO+AEKPTZGA")]
    [InlineData("fceumm", "0075?FF:09", "0075?FF:09")]
    [InlineData("gambatte", "01FF C2D0", "01FFC2D0")]
    [InlineData("gambatte", "01 FF C2D0", "01FFC2D0")]
    [InlineData("gambatte", "00A-17B-C49", "00A-17B-C49")]
    [InlineData("mgba", "32000123 00A5", "32000123 00A5")]
    [InlineData("mgba", "3200012300A5", "32000123 00A5")]
    [InlineData("mgba", "01FF C2D0", "01FFC2D0")]
    [InlineData("genesis_plus_gx", "FFF4A3 0063", "FFF4A3:0063")]
    [InlineData("genesis_plus_gx", "00C123 A5", "00C1-23A5")]
    [InlineData("picodrive", "AJBT AA4L", "AJBT-AA4L")]
    [InlineData("mednafen_pce_fast", "1F0045 09", "1F0045:09")]
    [InlineData("mednafen_wswan", "0A3C0 09", "0A3C0:09")]
    [InlineData("mupen64plus_next", "8009C6E4 03E7 残機\n8009C6E4 XXXX\n8009C6E5 0063", "8009C6E4 03E7+8009C6E5 0063")]
    [InlineData("pcsx_rearmed", "8009C6E4 03E7", "8009C6E4 03E7")]
    [InlineData("melondsds", "0209F4C8 000003E7", "0209F4C8 000003E7")]
    [InlineData("ppsspp", "_C0 無限 HP\n_L 0x2089F4C8 0x000003E7", "_C0 無限 HP+_L 0x2089F4C8 0x000003E7")]
    public void Codes_are_sent_in_the_form_the_core_reads(string core, string code, string expected) =>
        Assert.Equal(new[] { expected }, CheatSupport.ForCore(core, new CheatEntry { Code = code }));

    [Fact]
    public void Cores_that_take_one_code_at_a_time_get_them_split() =>
        Assert.Equal(new[] { "7E3EA29F", "7E3EA386" }, CheatSupport.ForCore("mesen-s", new CheatEntry { Code = "7E3EA2 9F 7E3EA3 86" }));

    // 256文字以上をまとめて渡すと、コアごと落ちる（snes9x・nestopia・picodrive）
    [Theory]
    [InlineData("snes9x", "7E10{0:X2} 11", 250)]
    [InlineData("nestopia", "03{0:X2}:11", 250)]
    [InlineData("picodrive", "FFF1{0:X2}:0011", 250)]
    [InlineData("melonds", "020000{0:X2} 00000011", 1000)]
    public void Long_cheats_are_sent_in_parts_the_core_can_hold(string core, string line, int max)
    {
        var code = string.Join("\n", Enumerable.Range(0, 200).Select(i => string.Format(line, i)));
        var parts = CheatSupport.ForCore(core, new CheatEntry { Code = code }).ToList();
        Assert.True(parts.Count > 1);
        Assert.All(parts, p => Assert.True(p.Length <= max));
        Assert.Equal(200, parts.Sum(p => p.Split('+').Length));
    }

    [Fact]
    public void Genesis_core_never_gets_more_codes_than_it_can_hold()
    {
        var code = string.Join("\n", Enumerable.Range(0, 100).Select(i => $"FFF1{i:X2}:0011"));
        var list = new[] { new CheatEntry { Enabled = true, Code = code }, new CheatEntry { Enabled = false, Code = code }, new CheatEntry { Enabled = true, Code = code } };
        Assert.Equal(149, CheatSupport.AllForCore("genesis_plus_gx", list).Sum(s => s.Split('+').Length));
        Assert.Equal(200, CheatSupport.AllForCore("picodrive", list).Sum(s => s.Split('+').Length));
    }

    [Fact]
    public void Conditional_lines_stay_with_the_line_they_guard()
    {
        var n64 = string.Join("\n", Enumerable.Range(0, 99).Select(_ => "8009C6E4 0001").Append("D009C6E4 0001").Append("8009C6E5 0063"));
        Assert.Equal("D009C6E4 0001+8009C6E5 0063", CheatSupport.ForCore("mupen64plus_next", new CheatEntry { Code = n64 }).Last());
        var ds = string.Join("\n", Enumerable.Range(0, 48).Select(_ => "02000000 00000001").Append("52000000 00000001").Append("02000004 00000001").Append("D2000000 00000000"));
        Assert.StartsWith("52000000", CheatSupport.ForCore("melonds", new CheatEntry { Code = ds }).Last());
    }

    [Fact]
    public void Lines_the_core_cannot_read_are_reported()
    {
        Assert.Equal(new[] { "7E2351 XX(FF)", "7E235 FF", "所持金 7E3EA29F" },
            CheatSupport.UnreadableLines("snes9x", "7E2351 XX(FF)\n7E3EA2 9F\n7E235 FF\n※戦闘中のみ\n所持金 7E3EA29F\n7E3EA29F ※XOR26"));
        Assert.Equal(new[] { "8009C6E4 03" }, CheatSupport.UnreadableLines("mupen64plus_next", "8009C6E4 03\n8009C6E4 03E7"));
        Assert.Empty(CheatSupport.UnreadableLines("ppsspp", "_C0 Name\n_L 0x2089F4C8 0x000003E7"));
        Assert.Equal("Pro Action Replay", CheatSupport.Detect("snes9x", "7E3EA2 9F"));
    }

    // 形式ごとの例は、自分で「読めない」と言わないこと
    [Fact]
    public void Examples_are_readable()
    {
        foreach (var core in new[] { "mesen", "snes9x", "bsnes", "gambatte", "mgba", "gpsp", "mupen64plus_next", "pcsx_rearmed", "melonds", "genesis_plus_gx", "mednafen_saturn", "kronos", "mednafen_pce_fast", "mednafen_wswan" })
            foreach (var f in CheatSupport.FormatsFor(core))
            {
                var ex = CheatSupport.Example(core, f);
                if (ex.Length > 0 && !ex.Contains("XXXX")) Assert.Empty(CheatSupport.UnreadableLines(core, ex));
            }
    }

    [Theory]
    [InlineData("マスターシステム", "3A1-0BF-E66", "00C0-DE05", "C0DE:05")]
    [InlineData("ゲームギア", "3A1-0BF-E66", "00C0-DE05", "C0DE:05")]
    [InlineData("SG-1000", "3A1-0BF-E66", "00C0-DE05", "C0DE:05")]
    [InlineData("SC-3000", "3A1-0BF-E66", "00C0-DE05", "C0DE:05")]
    [InlineData("メガドライブ", "AJBT-AA4L", "FFF4A3:0063", "")]
    public void Sega_examples_follow_the_system(string system, string gameGenie, string actionReplay, string raw)
    {
        Assert.Equal(system, CoreCatalog.SystemKeyOf(new SystemConfig { Name = system }));
        var expected = new[] { (CheatSupport.GameGenie, gameGenie), (CheatSupport.ProActionReplay, actionReplay), (CheatSupport.Raw, raw) };
        foreach (var (format, example) in expected)
        {
            Assert.Equal(example, CheatSupport.Example("genesis_plus_gx", format, system));
            if (example.Length == 0) continue;
            Assert.Empty(CheatSupport.UnreadableLines("genesis_plus_gx", example));
            Assert.Equal(format, CheatSupport.Detect("genesis_plus_gx", example));
            Assert.Equal(new[] { example }, CheatSupport.ForCore("genesis_plus_gx", new CheatEntry { Code = example }));
        }
    }

    [Fact]
    public void GoldFinger_is_gone_because_the_core_cannot_read_it()
    {
        Assert.DoesNotContain("GoldFinger", CheatSupport.FormatsFor("snes9x"));
        Assert.Single(CheatSupport.UnreadableLines("snes9x", "0123456789ABCD"));
    }

    [Fact]
    public void Dolphin_lines_are_normalised()
    {
        Assert.Equal("04123456 0000FFFF", CheatSupport.DolphinLine("04123456:0000ffff"));
        Assert.Equal("XYZ", CheatSupport.DolphinLine("XYZ"));
    }

    [Fact]
    public void Dolphin_ini_keeps_user_lines_and_does_not_duplicate_ours()
    {
        using var t = new TempDir();
        var ini = t.File("GameSettings\\GALJ01.ini", System.Text.Encoding.UTF8.GetBytes("[Core]\nCPUThread = False\n[Gecko]\n$Mine\n04000000 00000001\n[Gecko_Enabled]\n$Mine\n"));
        var list = new[]
        {
            new CheatEntry { Enabled = true, Name = "A", Format = "Gecko", Code = "04123456 0000ffff" },
            new CheatEntry { Enabled = true, Name = "A", Format = "Gecko", Code = "04123457 00000001" },
            new CheatEntry { Enabled = false, Name = "B", Format = "Action Replay", Code = "00000001 00000002" },
        };

        DolphinCheats.Write(t.Path, "GALJ01", list);
        DolphinCheats.Write(t.Path, "GALJ01", list);
        var text = File.ReadAllText(ini);

        Assert.Contains("CPUThread = False", text);
        Assert.Contains("$Mine", text);
        // 本文と ON の一覧に1回ずつ（2回書いても増えない）
        Assert.Equal(2, text.Replace("\r", "").Split('\n').Count(l => l == "$JPEmu: A"));
        Assert.Contains("$JPEmu: A (2)", text);
        Assert.Contains("[ActionReplay]", text);
        Assert.DoesNotContain("[ActionReplay_Enabled]", text);
    }

    [Fact]
    public void Dolphin_game_id_is_read_from_iso_and_rvz()
    {
        using var t = new TempDir();
        var iso = new byte[0x400];
        System.Text.Encoding.ASCII.GetBytes("GALJ01").CopyTo(iso, 0);
        Assert.Equal("GALJ01", DolphinCheats.GameId(t.File("a.iso", iso)));

        var rvz = new byte[0x400];
        rvz[0] = (byte)'R'; rvz[1] = (byte)'V'; rvz[2] = (byte)'Z'; rvz[3] = 1;
        System.Text.Encoding.ASCII.GetBytes("RMGJ01").CopyTo(rvz, 0x58);
        Assert.Equal("RMGJ01", DolphinCheats.GameId(t.File("a.rvz", rvz)));

        Assert.Null(DolphinCheats.GameId(t.File("a.bin", new byte[0x400])));
    }
}

/// <summary>64DD の IPL のバイトの並び</summary>
public class BiosTests
{
    private static byte[] Ipl()
    {
        var b = new byte[0x40];
        b[0] = 0x80; b[1] = 0x27; b[2] = 0x07; b[3] = 0x40;
        System.Text.Encoding.ASCII.GetBytes("64DD IPL").CopyTo(b, 0x20);
        return b;
    }

    [Fact]
    public void Ipl_byte_orders_are_recognised_and_converted_back()
    {
        var be = Ipl();
        Assert.Equal(1, BiosCatalog.IplOrder(be));

        var v64 = (byte[])be.Clone();
        for (int i = 0; i + 1 < v64.Length; i += 2) (v64[i], v64[i + 1]) = (v64[i + 1], v64[i]);
        Assert.Equal(2, BiosCatalog.IplOrder(v64));
        Assert.Equal(be, BiosCatalog.ToBigEndian(v64, 2));

        var le = (byte[])be.Clone();
        for (int i = 0; i + 3 < le.Length; i += 4) Array.Reverse(le, i, 4);
        Assert.Equal(3, BiosCatalog.IplOrder(le));
        Assert.Equal(be, BiosCatalog.ToBigEndian(le, 3));

        Assert.Equal(0, BiosCatalog.IplOrder(new byte[0x40]));
        Assert.Equal(0, BiosCatalog.IplOrder(new byte[4]));
    }
}
