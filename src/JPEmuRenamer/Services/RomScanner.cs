// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.IO.Compression;
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Services;

/// <summary>ROMフォルダを走査し、CRC32を計算する（前回から変わっていないファイルはキャッシュを使う）</summary>
public static class RomScanner
{
    public static List<RomFile> Scan(SystemConfig sys, bool subfolders, Dictionary<string, RomFile> cache,
        IProgress<(int done, int total)>? progress, CancellationToken ct, List<string>? unreadable = null, List<string>? unavailable = null)
    {
        var exts = new HashSet<string>(sys.Extensions, StringComparer.OrdinalIgnoreCase);
        var files = new List<string>();
        foreach (var folder in sys.RomFolders)
        {
            if (!Directory.Exists(folder))
            {
                if (!string.IsNullOrWhiteSpace(folder)) unavailable?.Add(folder);
                continue;
            }
            try
            {
                files.AddRange(Directory.EnumerateFiles(folder, "*", new EnumerationOptions
                {
                    RecurseSubdirectories = subfolders,
                    IgnoreInaccessible = true
                }).Where(f => exts.Contains(System.IO.Path.GetExtension(f)) && !SaveCarrier.IsSaveArchive(f) && Ps3Folder.IsListed(f)));
            }
            catch (IOException) { unavailable?.Add(folder); }
            catch (UnauthorizedAccessException) { unavailable?.Add(folder); }
        }
        files = files.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        var result = new List<RomFile>(files.Count);
        for (int i = 0; i < files.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var path = files[i];
            try
            {
                var fi = new FileInfo(path);
                if (cache.TryGetValue(path, out var cached) && cached.Size == fi.Length && SameTime(cached.LastWriteTicks, fi.LastWriteTimeUtc.Ticks)
                    // 2.0.1 までは、Shift-JIS の名前が読めずに「�」になっていた。それは読み直す
                    && cached.InnerName?.Contains('\uFFFD') != true)
                {
                    cached.LastWriteTicks = fi.LastWriteTimeUtc.Ticks;
                    result.Add(cached);
                }
                else
                {
                    var rom = sys.DisplayRenameOnly ? ComputeArcade(fi, exts) : Compute(fi, exts);
                    if (rom != null) result.Add(rom);
                }
            }
            catch (IOException) { unavailable?.Add(path); }
            catch (UnauthorizedAccessException) { unavailable?.Add(path); }
            catch (InvalidDataException) { if (Archives.IsArchive(path)) unreadable?.Add(path); }
            // 壊れた・パスワード付きの 7z・RAR は飛ばす（ほかのファイルの読み込みは続ける）
            catch (Exception ex) when (Archives.IsOther(path) && ex is not OperationCanceledException) { unreadable?.Add(path); }

            if (i % 8 == 0 || i == files.Count - 1) progress?.Report((i + 1, files.Count));
        }
        return result;
    }

    /// <summary>
    /// 読み込みの記録（キャッシュ）に残すもの。いま見えない場所（外したドライブなど）の分は、前の記録を残す
    /// （消すと、つなぎ直したときに全部読み直しになる）
    /// </summary>
    public static List<RomFile> ForCache(List<RomFile> roms, Dictionary<string, RomFile> cache, List<string> unavailable)
    {
        if (unavailable.Count == 0) return roms;
        var paths = roms.Select(r => r.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return roms.Concat(cache.Where(kv => !paths.Contains(kv.Key) && unavailable.Any(u => Storage.IsInside(u, kv.Key))).Select(kv => kv.Value)).ToList();
    }

    /// <summary>
    /// 同じ更新日時か。USBメモリにコピーすると日時が丸められる（FAT32 は2秒、exFAT は10ミリ秒の単位）ので、その分は同じとみなす
    /// </summary>
    private static bool SameTime(long cached, long actual)
    {
        var diff = Math.Abs(cached - actual);
        return diff == 0
            || (actual % (2 * TimeSpan.TicksPerSecond) == 0 && diff < 2 * TimeSpan.TicksPerSecond)
            || (actual % (10 * TimeSpan.TicksPerMillisecond) == 0 && diff < 10 * TimeSpan.TicksPerMillisecond);
    }

    /// <summary>
    /// アーケードのROMセット。照合はファイル名で行うので展開しない（数百MBのセットもあるため）。
    /// ZIP は記録されているCRC（いままでと同じ選び方の1ファイル）を、7z などはファイル名から作った値を、ゲームごとの設定の目印に使う
    /// </summary>
    private static RomFile? ComputeArcade(FileInfo fi, HashSet<string> exts)
    {
        var rom = new RomFile { Path = fi.FullName, Size = fi.Length, LastWriteTicks = fi.LastWriteTimeUtc.Ticks, RomSize = fi.Length };
        if (fi.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            using var zip = Archives.OpenZip(fi.FullName);
            var entries = zip.Entries.Where(e => !string.IsNullOrEmpty(e.Name)).ToList();
            if (entries.Count == 0) return null;
            var entry = entries.Where(e => exts.Contains(System.IO.Path.GetExtension(e.Name))
                                            && !System.IO.Path.GetExtension(e.Name).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                               .OrderByDescending(e => e.Length).FirstOrDefault()
                        ?? entries.OrderByDescending(e => e.Length).First();
            rom.Crc = entry.Crc32;
            rom.InnerName = entry.FullName;
            rom.RomSize = entries.Sum(e => e.Length);
        }
        else
        {
            rom.Crc = System.IO.Hashing.Crc32.HashToUInt32(System.Text.Encoding.UTF8.GetBytes(fi.Name.ToLowerInvariant()));
        }
        return rom;
    }

    private static RomFile? Compute(FileInfo fi, HashSet<string> exts)
    {
        var rom = new RomFile
        {
            Path = fi.FullName,
            Size = fi.Length,
            LastWriteTicks = fi.LastWriteTimeUtc.Ticks
        };

        if (fi.Extension.Equals(".zip", StringComparison.OrdinalIgnoreCase))
        {
            using var zip = Archives.OpenZip(fi.FullName);
            var entries = zip.Entries.Where(e => !string.IsNullOrEmpty(e.Name)).ToList();
            if (entries.Count == 0) return null;
            // 対象拡張子のROMを優先し、無ければ一番大きいファイル
            var entry = entries.Where(e => !Archives.IsArchive(e.Name) && exts.Contains(System.IO.Path.GetExtension(e.Name)))
                               .OrderByDescending(e => e.Length).FirstOrDefault()
                        ?? entries.OrderByDescending(e => e.Length).First();
            using var s = entry.Open();
            (rom.Crc, rom.CrcNoHeader) = Crc(s);
            rom.InnerName = entry.FullName;
            rom.RomSize = entry.Length;
        }
        else if (Archives.IsOther(fi.FullName))
        {
            // 7z・RAR：中のファイルの CRC が記録されているので、ふつうは解かずに使う（7z は全体を解くと時間がかかる）。
            // ヘッダーを除いた CRC が要る形式（ファミコンの .nes・.fds）と、CRC が記録されていないときだけ中身を読む
            var entries = Archives.List(fi.FullName);
            var entry = Archives.PickRom(entries, exts.Contains);
            if (entry == null) return null;
            var ext = System.IO.Path.GetExtension(entry.FullName).ToLowerInvariant();
            if (entry.Crc is uint crc && ext is not (".nes" or ".fds"))
                rom.Crc = crc;
            else
                Archives.Read(fi.FullName, entry.FullName, s => (rom.Crc, rom.CrcNoHeader) = Crc(s));
            rom.InnerName = entry.FullName;
            rom.RomSize = entry.Length;
        }
        else
        {
            using var s = new FileStream(fi.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
            (rom.Crc, rom.CrcNoHeader) = Crc(s);
            // PS3_DISC.SFB は中身が同じゲームがあるので、ゲームの情報（PARAM.SFO）で区別する（設定・評価・セーブを混ぜない）
            if (fi.Extension.Equals(".sfb", StringComparison.OrdinalIgnoreCase) && Ps3Folder.SfoOf(fi.FullName) is string sfo)
            {
                using var info = new FileStream(sfo, FileMode.Open, FileAccess.Read, FileShare.Read);
                (rom.Crc, rom.CrcNoHeader) = Crc(info);
            }
            rom.RomSize = fi.Length;
        }
        return rom;
    }

    /// <summary>
    /// ファイル全体のCRC32と、16バイトのヘッダー（iNES "NES\x1A"、FDS "FDS\x1A"）を除いたCRC32を同時に計算する。
    /// </summary>
    public static (uint full, uint? noHeader) Crc(Stream s)
    {
        var full = new System.IO.Hashing.Crc32();
        System.IO.Hashing.Crc32? noHeader = null;
        var buf = new byte[1 << 16];

        int n = s.ReadAtLeast(buf, 16, throwOnEndOfStream: false);
        if (n > 0)
        {
            var span = buf.AsSpan(0, n);
            full.Append(span);
            if (n >= 16 && buf[3] == 0x1A &&
                ((buf[0] == (byte)'N' && buf[1] == (byte)'E' && buf[2] == (byte)'S') ||
                 (buf[0] == (byte)'F' && buf[1] == (byte)'D' && buf[2] == (byte)'S')))
            {
                noHeader = new System.IO.Hashing.Crc32();
                noHeader.Append(span[16..]);
            }
        }
        while ((n = s.Read(buf, 0, buf.Length)) > 0)
        {
            var span = buf.AsSpan(0, n);
            full.Append(span);
            noHeader?.Append(span);
        }
        return (full.GetCurrentHashAsUInt32(), noHeader?.GetCurrentHashAsUInt32());
    }
}
