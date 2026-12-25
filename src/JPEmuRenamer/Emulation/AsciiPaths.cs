// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Emulation;

/// <summary>
/// 日本語などを含むパスを開けないコアのために、英数字だけのパスを用意する。
/// 1. そのままで英数字だけなら、そのまま使う
/// 2. Windows の短い名前（8.3 形式）が英数字だけなら、それを使う
/// 3. それも無理なら、英数字だけの場所に「ジャンクション」（フォルダの別名。管理者の権限は要らない）を作り、そこを渡す。
///    ファイルは、同じドライブならハードリンク、違うドライブならコピーを、英数字だけの名前で一時フォルダに置く。
/// 別名やリンクを消しても、元のフォルダやファイルは消えない（ジャンクションは中身を残したまま外す）
/// </summary>
public static class AsciiPaths
{
    public static bool IsAscii(string s) => s.All(c => c < 0x7F);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetShortPathNameW(string longPath, StringBuilder shortPath, uint size);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateHardLinkW(string newFile, string existingFile, IntPtr security);

    /// <summary>短い名前（8.3 形式）。取れなければ null</summary>
    public static string? ShortPath(string path)
    {
        try
        {
            var sb = new StringBuilder(1024);
            uint n = GetShortPathNameW(path, sb, (uint)sb.Capacity);
            return n > 0 && n < sb.Capacity ? sb.ToString() : null;
        }
        catch { return null; }
    }

    private static readonly Lazy<string?> RootValue = new(FindRoot);

    /// <summary>
    /// 英数字だけの作業場所。クラウドの同期フォルダの中に別名を作ると中身が二重に送られるおそれがあるので、
    /// ProgramData を先に使う（だめなら、英数字だけならアプリの data、最後にドライブの直下）
    /// </summary>
    public static string? Root => RootValue.Value;

    private static string? FindRoot()
    {
        var candidates = new[]
        {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "JPEmuRenamer"),
            Path.Combine(Storage.DataDir, "ascii"),
            Path.Combine(Path.GetPathRoot(Storage.DataDir) ?? "C:\\", "JPEmuRenamerTemp"),
        };
        foreach (var c in candidates)
        {
            if (!IsAscii(c)) continue;
            try
            {
                Directory.CreateDirectory(c);
                var probe = Path.Combine(c, ".write-test");
                System.IO.File.WriteAllText(probe, "");
                System.IO.File.Delete(probe);
                return c;
            }
            catch { }
        }
        return null;
    }

    /// <summary>コアに渡すフォルダ（BIOS・セーブなど）を、英数字だけのパスにする。どうしても無理なら元のまま</summary>
    public static string Dir(string dir, string purpose)
    {
        if (IsAscii(dir)) return dir;
        try { Directory.CreateDirectory(dir); } catch { return dir; }
        if (ShortPath(dir) is string s && IsAscii(s)) return s;
        if (Root == null) return dir;
        var link = Path.Combine(Root, "links", purpose + "-" + Hash(Path.GetFullPath(dir)));
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(link)!);
            var info = new DirectoryInfo(link);
            if (info.Exists)
            {
                if (string.Equals(info.LinkTarget?.TrimEnd('\\'), Path.GetFullPath(dir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) return link;
                // 別の場所を指している別名は外す（中身は消さない。ジャンクションでないものには触らない）
                if (info.LinkTarget == null) return dir;
                info.Delete();
            }
            return MakeJunction(link, dir) ? link : dir;
        }
        catch { return dir; }
    }

    private static bool MakeJunction(string link, string target)
    {
        var psi = new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{Path.GetFullPath(target)}\"")
        {
            CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
        };
        using var p = Process.Start(psi);
        if (p == null) return false;
        p.WaitForExit(10000);
        return Directory.Exists(link) && new DirectoryInfo(link).LinkTarget != null;
    }

    /// <summary>
    /// ROM ファイルを、英数字だけのパスで用意する（ファイル名は name。拡張子は元のまま）。
    /// 短い名前が使えればそれを、だめなら workDir にハードリンクかコピーを置く
    /// </summary>
    public static string File(string src, string workDir, string name)
    {
        // 短い名前（8.3）は使わない：コアが ROM の名前でセーブを作るので、名前はいつも name（game_CRC）にそろえる
        Directory.CreateDirectory(workDir);
        var dst = Path.Combine(workDir, name + SafeExt(Path.GetExtension(src)));
        LinkOrCopy(src, dst);
        return dst;
    }

    /// <summary>
    /// ほかのファイルと同じフォルダにあることが大事なファイル（RPGツクール・Quake・ScummVM・Doom）を、フォルダごと英数字だけのパスにする。
    /// levels は、名前を変えずに残す上のフォルダの数（Quake は id1 という名前が要るので 1）。できなければ null
    /// </summary>
    public static string? InFolder(string src, int levels)
    {
        var parts = new List<string> { Path.GetFileName(src) };
        var dir = Path.GetDirectoryName(Path.GetFullPath(src));
        for (int i = 0; i < levels && dir != null; i++)
        {
            parts.Insert(0, Path.GetFileName(dir));
            dir = Path.GetDirectoryName(dir);
        }
        if (dir == null) return null;
        var root = Dir(dir, "game");
        if (!IsAscii(root)) return null;
        var path = Path.Combine(parts.Prepend(root).ToArray());
        if (IsAscii(path)) return path;
        return ShortPath(path) is string s && IsAscii(s) ? s : null;
    }

    /// <summary>同じドライブならハードリンク（すぐ終わり、容量も使わない）、だめならコピー</summary>
    public static void LinkOrCopy(string src, string dst)
    {
        if (System.IO.File.Exists(dst)) System.IO.File.Delete(dst);
        if (!CreateHardLinkW(dst, src, IntPtr.Zero)) System.IO.File.Copy(src, dst, true);
    }

    /// <summary>
    /// CD のシート（.cue / .gdi）は、中に書かれたトラックのファイルも英数字の名前で並べ、シートを書き直す。
    /// 書き直せないものは null（そのときはシートだけを用意する）
    /// </summary>
    public static string? Sheet(string sheet, string workDir, string name)
    {
        try
        {
            var ext = Path.GetExtension(sheet).ToLowerInvariant();
            if (ext is not (".cue" or ".gdi")) return null;
            var dir = Path.GetDirectoryName(sheet) ?? "";
            var raw = System.IO.File.ReadAllBytes(sheet);
            // 日本語のファイル名を書いた古いシートは Shift-JIS のことがある
            var text = DecodeSheet(raw, out var enc);
            Directory.CreateDirectory(workDir);
            int n = 0;
            string Replace(string file)
            {
                var src = Path.IsPathRooted(file) ? file : Path.Combine(dir, file);
                if (!System.IO.File.Exists(src)) return file;
                var dstName = $"{name}-{++n:D2}{SafeExt(Path.GetExtension(file))}";
                LinkOrCopy(src, Path.Combine(workDir, dstName));
                return dstName;
            }
            string result;
            if (ext == ".cue")
            {
                result = System.Text.RegularExpressions.Regex.Replace(text, "(?im)^(\\s*FILE\\s+)(\"([^\"]+)\"|(\\S+))(.*)$",
                    m => m.Groups[1].Value + "\"" + Replace(m.Groups[3].Success ? m.Groups[3].Value : m.Groups[4].Value) + "\"" + m.Groups[5].Value);
            }
            else
            {
                // gdi：1行目はトラック数、以降は「番号 開始 種類 大きさ ファイル名 オフセット」
                var lines = text.Replace("\r\n", "\n").Split('\n');
                for (int i = 1; i < lines.Length; i++)
                {
                    var m = System.Text.RegularExpressions.Regex.Match(lines[i], "^(\\s*\\d+\\s+\\d+\\s+\\d+\\s+\\d+\\s+)(\"([^\"]+)\"|(\\S+))(.*)$");
                    if (!m.Success) continue;
                    lines[i] = m.Groups[1].Value + Replace(m.Groups[3].Success ? m.Groups[3].Value : m.Groups[4].Value) + m.Groups[5].Value;
                }
                result = string.Join("\r\n", lines);
            }
            var outPath = Path.Combine(workDir, name + ext);
            System.IO.File.WriteAllBytes(outPath, enc.GetBytes(result));
            return outPath;
        }
        catch { return null; }
    }

    private static string DecodeSheet(byte[] raw, out Encoding enc)
    {
        try
        {
            enc = new UTF8Encoding(false, true);
            return enc.GetString(raw);
        }
        catch
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            enc = Encoding.GetEncoding(932);
            return enc.GetString(raw);
        }
    }

    public static string SafeExt(string ext) =>
        new string(ext.Where(c => c < 0x7F && (char.IsLetterOrDigit(c) || c == '.')).ToArray()).ToLowerInvariant();

    private static string Hash(string s) =>
        Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(Encoding.UTF8.GetBytes(s.ToLowerInvariant())))[..10].ToLowerInvariant();
}
