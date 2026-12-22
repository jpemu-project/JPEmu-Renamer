// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Diagnostics;
using System.IO;

namespace JPEmuRenamer.Emulation;

/// <summary>
/// コアのメモリーにあるセーブ1つ分（バッテリーバックアップの .srm、時計の .rtc）と、そのファイル。
/// 中身はコアのメモリーをそのまま書いたもの（RetroArch や Android 版と同じ形）。
/// ファイルを読めないまま始めると、次の保存で元のセーブを消してしまうので、読めたとき（か、無いと分かったとき）だけ書く
/// </summary>
public sealed class SaveMemory(bool exactSize)
{
    private byte[]? file;
    private byte[]? last;
    private bool ready;

    /// <summary>ファイルを読んでおく（ゲームを読み込む前）。ほかのソフトが使っていて読めなければ、少し待ってから IOException など</summary>
    public void Read(string path)
    {
        for (int i = 1; ; i++)
        {
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                var data = new byte[fs.Length];
                fs.ReadExactly(data);
                file = data;
                return;
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { file = null; return; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (i >= 20) throw;
                Thread.Sleep(100);
            }
        }
    }

    /// <summary>読んでおいた中身を、コアのメモリーに入れる（ゲームを読み込んだあと）。これより前は Write しても何もしない</summary>
    public void Apply(Span<byte> mem)
    {
        ready = true;
        if (file == null || mem.IsEmpty) return;
        // 時計の形はコアによって違うので、大きさが違えば使わない
        if (exactSize && file.Length != mem.Length) return;
        file.AsSpan(0, Math.Min(file.Length, mem.Length)).CopyTo(mem);
        last = mem.ToArray();
    }

    /// <summary>変わっていれば書く。書けなかったときだけ false（次の機会にまた書く）</summary>
    public bool Write(string path, ReadOnlySpan<byte> mem, bool force)
    {
        if (!ready || mem.IsEmpty) return true;
        if (!force && last != null && mem.SequenceEqual(last)) return true;
        // まだ一度も書き込まれていない（全部0）ならファイルを作らない
        if (last == null && !File.Exists(path) && mem.IndexOfAnyExcept((byte)0) < 0) return true;
        var data = mem.ToArray();
        // 終わるときは次の機会が無いので、ほかのソフトが使っていたら少し待つ
        for (int i = force ? 20 : 1; ; i--)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var tmp = path + ".tmp";
                File.WriteAllBytes(tmp, data);
                File.Move(tmp, path, true);
                last = data;
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine(ex);
                if (i <= 1) return false;
                Thread.Sleep(100);
            }
        }
    }
}
