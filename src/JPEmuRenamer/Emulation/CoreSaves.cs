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
    public static void Sync(string saveDir, string fromName, string toName, bool keepSource)
    {
        if (string.Equals(fromName, toName, StringComparison.OrdinalIgnoreCase)) return;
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
                    if (name.EndsWith(".srm", StringComparison.OrdinalIgnoreCase)) continue;
                    var dst = Path.Combine(dir, toName + name[fromName.Length..]);
                    try
                    {
                        if (!File.Exists(dst) || File.GetLastWriteTimeUtc(src) > File.GetLastWriteTimeUtc(dst)) File.Copy(src, dst, true);
                        if (!keepSource) File.Delete(src);
                    }
                    catch (Exception ex) { Debug.WriteLine(ex); }
                }
            }
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
    }
}
