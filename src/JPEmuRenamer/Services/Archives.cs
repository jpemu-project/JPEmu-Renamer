// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.IO.Compression;
using SharpCompress.Archives;

namespace JPEmuRenamer.Services;

/// <summary>
/// 圧縮ファイル（ZIP・7z・RAR）の中のファイルを読む。
/// ZIP は今までどおり System.IO.Compression（古い ZIP の Shift-JIS の名前に対応）、7z・RAR は SharpCompress で読む。
/// 7z・RAR は書き換えられないので、中の名前を変えるのは ZIP だけ
/// </summary>
public static class Archives
{
    /// <summary>中のファイル1つ。Crc は圧縮ファイルに記録されている値（無いときは null）</summary>
    public sealed record Entry(string FullName, long Length, uint? Crc);

    public static bool IsZip(string path) => Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase);

    /// <summary>SharpCompress で読む形式（7z・RAR）か</summary>
    public static bool IsOther(string path) => Path.GetExtension(path).ToLowerInvariant() is ".7z" or ".rar";

    public static bool IsArchive(string path) => IsZip(path) || IsOther(path);

    private static readonly System.Text.Encoding ShiftJis = CreateShiftJis();

    private static System.Text.Encoding CreateShiftJis()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        return System.Text.Encoding.GetEncoding(932);
    }

    /// <summary>扱わない圧縮ファイル（分割したもの・パスワード付き）。読めないものと同じく、一覧に出さずに数だけ知らせる</summary>
    public sealed class NotSupportedArchiveException(string message) : Exception(message);

    /// <summary>分割した RAR の名前（name.part1.rar など）</summary>
    public static bool IsSplitName(string path) =>
        System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(path), @"\.part\d+\.rar$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

    /// <summary>
    /// 中のファイル（フォルダは除く）。
    /// 分割した RAR と、中身がパスワードで守られているもの（記録された CRC が本当の値ではない）は NotSupportedArchiveException。
    /// 分割したものを1つだけリネームすると組がばらばらになって解凍できなくなり、パスワード付きを「DAT に無し」として移すのも困るので、どちらも対象にしない
    /// </summary>
    public static List<Entry> List(string path)
    {
        if (IsZip(path))
        {
            using var zip = ZipFile.Open(path, ZipArchiveMode.Read, ShiftJis);
            return zip.Entries.Where(e => !string.IsNullOrEmpty(e.Name))
                              .Select(e => new Entry(e.FullName, e.Length, e.Crc32)).ToList();
        }
        if (IsSplitName(path)) throw new NotSupportedArchiveException("split");
        using var a = ArchiveFactory.OpenArchive(path);
        var files = a.Entries.Where(e => !e.IsDirectory && e.Key != null).ToList();
        if (files.Any(e => e.IsSplitAfter)) throw new NotSupportedArchiveException("split");
        if (files.Any(e => e.IsEncrypted)) throw new NotSupportedArchiveException("encrypted");
        return files.Select(e => new Entry(Normalize(e.Key!), e.Size, e.Crc != 0 ? (uint)e.Crc : null)).ToList();
    }

    private static string Normalize(string key) => key.Replace('\\', '/');

    /// <summary>
    /// ROM として使うファイルを選ぶ：機種の拡張子のもの（中の圧縮ファイルは除く）の一番大きいもの。無ければ一番大きいもの。
    /// prefer があれば、同じ拡張子のものの中でその名前を先にする
    /// </summary>
    public static Entry? PickRom(IReadOnlyList<Entry> entries, Func<string, bool> isRomExt, string? prefer = null) =>
        entries.Where(e => isRomExt(Path.GetExtension(e.FullName)) && !IsArchive(e.FullName))
               .OrderByDescending(e => e.FullName == prefer).ThenByDescending(e => e.Length).FirstOrDefault()
        ?? entries.OrderByDescending(e => e.FullName == prefer).ThenByDescending(e => e.Length).FirstOrDefault();

    /// <summary>中のファイルを開いて、中身を読む</summary>
    public static void Read(string path, string entryName, Action<Stream> read)
    {
        if (IsZip(path))
        {
            using var zip = ZipFile.Open(path, ZipArchiveMode.Read, ShiftJis);
            var e = zip.GetEntry(entryName) ?? zip.Entries.First(x => x.FullName == entryName);
            using var s = e.Open();
            read(s);
            return;
        }
        using var a = ArchiveFactory.OpenArchive(path);
        var entry = a.Entries.First(x => !x.IsDirectory && x.Key != null && Normalize(x.Key) == entryName);
        using var es = entry.OpenEntryStream();
        read(es);
    }

    /// <summary>中のファイルを取り出して保存する</summary>
    public static void Extract(string path, string entryName, string destination)
    {
        var tmp = destination + ".part";
        Read(path, entryName, s =>
        {
            using var f = File.Create(tmp);
            s.CopyTo(f);
        });
        File.Move(tmp, destination, true);
    }
}
