// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace JPEmuRenamer.Services;

/// <summary>
/// PS3 のフォルダ形式のゲーム。ディスクのゲームは PS3_DISC.SFB、ダウンロード版のゲームは PARAM.SFO を、その1本のしるしにする
/// </summary>
public static class Ps3Folder
{
    /// <summary>PS3 のゲームのフォルダのしるし（PS3_DISC.SFB か PARAM.SFO）か</summary>
    public static bool IsMarker(string path) =>
        Path.GetFileName(path) is var n && (n.Equals("PS3_DISC.SFB", StringComparison.OrdinalIgnoreCase) || n.Equals("PARAM.SFO", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// 一覧に出すファイルか。PARAM.SFO はセーブデータや追加データにもあるので、プログラム（USRDIR\EBOOT.BIN）が隣にあるものだけ。
    /// ディスクのゲームの中（PS3_GAME）の PARAM.SFO は、PS3_DISC.SFB があればそちらを出す
    /// </summary>
    public static bool IsListed(string path)
    {
        if (!Path.GetFileName(path).Equals("PARAM.SFO", StringComparison.OrdinalIgnoreCase)) return true;
        var dir = Path.GetDirectoryName(path);
        if (dir == null || !File.Exists(Path.Combine(dir, "USRDIR", "EBOOT.BIN"))) return false;
        return Path.GetDirectoryName(dir) is not string parent || !File.Exists(Path.Combine(parent, "PS3_DISC.SFB"));
    }

    /// <summary>このゲームの情報が入った PARAM.SFO の場所（無ければ null）</summary>
    public static string? SfoOf(string marker)
    {
        if (!marker.EndsWith(".sfb", StringComparison.OrdinalIgnoreCase)) return marker;
        var sfo = Path.Combine(Path.GetDirectoryName(marker) ?? "", "PS3_GAME", "PARAM.SFO");
        return File.Exists(sfo) ? sfo : null;
    }

    /// <summary>ゲームのフォルダ（外部の RPCS3 に渡すもの）</summary>
    public static string GameDir(string marker) => Path.GetDirectoryName(marker) ?? marker;

    /// <summary>一覧に出す名前。PARAM.SFO のゲームの名前、読めなければフォルダの名前</summary>
    public static string Name(string marker)
    {
        try
        {
            if (SfoOf(marker) is string sfo && ReadTitle(File.ReadAllBytes(sfo)) is string title) return title;
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        var dir = Path.GetFileName(GameDir(marker));
        return dir.Length > 0 ? dir : Path.GetFileName(marker);
    }

    /// <summary>PARAM.SFO の TITLE（改行は空白にする）。読めなければ null</summary>
    public static string? ReadTitle(byte[] sfo)
    {
        if (sfo.Length < 20 || sfo[0] != 0 || sfo[1] != 'P' || sfo[2] != 'S' || sfo[3] != 'F') return null;
        try
        {
            uint U32(uint at) => BinaryPrimitives.ReadUInt32LittleEndian(sfo.AsSpan(checked((int)at), 4));
            uint keys = U32(8), data = U32(12), count = U32(16);
            for (uint i = 0; i < count && i < 256; i++)
            {
                uint entry = 20 + i * 16;
                int key = checked((int)(keys + BinaryPrimitives.ReadUInt16LittleEndian(sfo.AsSpan((int)entry, 2))));
                int end = Array.IndexOf(sfo, (byte)0, key);
                if (end < 0 || Encoding.ASCII.GetString(sfo, key, end - key) != "TITLE") continue;
                var text = Encoding.UTF8.GetString(sfo, checked((int)(data + U32(entry + 12))), checked((int)U32(entry + 4)));
                text = string.Join(' ', text.Split('\0')[0].Split(new[] { '\r', '\n', ' ' }, StringSplitOptions.RemoveEmptyEntries));
                return text.Length > 0 ? text : null;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or OverflowException) { }
        return null;
    }
}

/// <summary>暗号化されたディスクの鍵（ゲームと同じ名前の .dkey・.key）。ゲームの名前や場所が変わったら、いっしょに動かす</summary>
public static class DiscKeys
{
    private static readonly string[] Extensions = { ".dkey", ".key" };

    private static bool IsDisc(string path) => Path.GetExtension(path).ToLowerInvariant() is ".iso" or ".wud" or ".wux";

    public static IEnumerable<string> Of(string rom) =>
        IsDisc(rom) ? Extensions.Select(e => Path.ChangeExtension(rom, e)).Where(File.Exists) : Array.Empty<string>();

    /// <summary>鍵を動かす。移動先に同じ名前があれば触らない</summary>
    public static void Carry(string from, string to, List<string> errors)
    {
        foreach (var key in Of(from).ToList())
        {
            var target = Path.ChangeExtension(to, Path.GetExtension(key));
            try
            {
                if (!File.Exists(target) || string.Equals(key, target, StringComparison.OrdinalIgnoreCase)) File.Move(key, target);
                else errors.Add(Path.GetFileName(key) + "：" + Loc.T("AlreadyExists"));
            }
            catch (Exception ex) { errors.Add(Path.GetFileName(key) + "：" + Loc.Error(ex)); }
        }
    }
}
