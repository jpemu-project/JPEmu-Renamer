// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Diagnostics;
using System.IO;

namespace JPEmuRenamer.Emulation;

/// <summary>
/// コアが ROM の名前で作るセーブ（.sav・.dsv・メモリーカードなど）の引き継ぎ。
/// 日本語の名前の ROM は英数字の一時名（game_CRC）でコアに渡すので、起動の前に元の名前から写し、終わったら書き戻す
/// </summary>
public static class CoreSaves
{
    /// <summary>
    /// セーブフォルダの直下と、その1つ下のフォルダで、fromName のセーブを toName へ写す。
    /// 写し先のほうが新しければ触らない。アプリが作る .srm は名前が変わらないので対象にしない。
    /// keepSource が false なら、写したあと元を消す（一時ファイルの名前のセーブを残さない）
    /// </summary>
    /// <returns>写せなかった理由（すべて写せたら null）。起動の前に写せなかったのに始めると、空のセーブがあとで元のセーブを上書きする</returns>
    /// <param name="skip">セーブではないので触らないファイル（セーブを ROM と同じフォルダに置くとき、ROM 自身も名前が合ってしまう）</param>
    public static Exception? Sync(string saveDir, string fromName, string toName, bool keepSource, Func<string, bool>? skip = null)
    {
        if (string.Equals(fromName, toName, StringComparison.OrdinalIgnoreCase)) return null;
        Exception? failed = null;
        try
        {
            var dirs = new List<string> { saveDir };
            if (Directory.Exists(saveDir)) dirs.AddRange(Directory.GetDirectories(saveDir));
            foreach (var dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var src in Directory.GetFiles(dir, "*", SearchOption.TopDirectoryOnly))
                {
                    var name = Path.GetFileName(src);
                    if (!name.StartsWith(fromName + ".", StringComparison.OrdinalIgnoreCase)) continue;
                    if (name.EndsWith(".srm", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) continue;
                    if (skip?.Invoke(src) == true) continue;
                    var dst = Path.Combine(dir, toName + name[fromName.Length..]);
                    try
                    {
                        if (!File.Exists(dst) || File.GetLastWriteTimeUtc(src) > File.GetLastWriteTimeUtc(dst)) CopyFile(src, dst);
                        if (!keepSource) File.Delete(src);
                    }
                    catch (Exception ex) { Debug.WriteLine(ex); failed ??= ex; }
                }
            }
        }
        catch (Exception ex) { Debug.WriteLine(ex); failed ??= ex; }
        return failed;
    }

    /// <summary>途中で失敗しても、写し先に中途半端なセーブを残さない。ほかのソフトが使っていたら、少し待つ</summary>
    private static void CopyFile(string src, string dst)
    {
        var tmp = dst + ".tmp";
        for (int i = 1; ; i++)
        {
            try
            {
                File.Copy(src, tmp, true);
                File.Move(tmp, dst, true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                try { File.Delete(tmp); } catch { }
                if (i >= 20) throw;
                Thread.Sleep(100);
            }
        }
    }
}
