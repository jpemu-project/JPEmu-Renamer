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
