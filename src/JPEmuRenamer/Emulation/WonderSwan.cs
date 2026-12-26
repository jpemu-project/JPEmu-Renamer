// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
namespace JPEmuRenamer.Emulation;

/// <summary>ワンダースワンのカートリッジの情報</summary>
public static class WonderSwan
{
    /// <summary>コアの画面の向きの設定（manual・landscape・portrait）</summary>
    public const string RotateOption = "wswan_rotate_display";

    /// <summary>
    /// 縦に持って遊ぶゲームか。ROM の終わりの16バイトがカートリッジの情報で、
    /// 先頭は起動の命令（0xEA）、後ろから4バイト目のいちばん下のビットが縦の印
    /// </summary>
    public static bool IsPortrait(string romPath)
    {
        try
        {
            using var fs = new FileStream(romPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (fs.Length < 16) return false;
            fs.Seek(-16, SeekOrigin.End);
            var b = new byte[16];
            fs.ReadExactly(b);
            return b[0] == 0xEA && (b[12] & 1) != 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
}
