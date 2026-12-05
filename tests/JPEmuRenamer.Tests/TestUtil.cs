// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.IO.Compression;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

// 設定の保存先（Storage.DataDir）や持ち運びの基準フォルダは、プロセスで1つしかない。テストを同時に動かさない
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace JPEmuRenamer.Tests;

/// <summary>テストごとの作業フォルダ（終わったら消す）</summary>
public sealed class TempDir : IDisposable
{
    public string Path { get; }

    public TempDir(string? under = null)
    {
        Path = System.IO.Path.Combine(under ?? System.IO.Path.GetTempPath(), "jpemu-test-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(Path);
    }

    public string File(string name, byte[] content)
    {
        var p = System.IO.Path.Combine(Path, name);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(p)!);
        System.IO.File.WriteAllBytes(p, content);
        return p;
    }

    public string Zip(string name, string entryName, byte[] content)
    {
        var p = System.IO.Path.Combine(Path, name);
        using (var zip = ZipFile.Open(p, ZipArchiveMode.Create))
        {
            var e = zip.CreateEntry(entryName);
            using var s = e.Open();
            s.Write(content);
        }
        return p;
    }

    public void Dispose()
    {
        try { Directory.Delete(Path, true); } catch { }
    }
}

public static class Roms
{
    /// <summary>中身の違う ROM のデータ（seed ごとに違う CRC になる）</summary>
    public static byte[] Data(int seed, int size = 256)
    {
        var b = new byte[size];
        var r = new Random(seed);
        r.NextBytes(b);
        return b;
    }

    /// <summary>iNES ヘッダー（16バイト）を付けたファミコンの ROM</summary>
    public static byte[] WithNesHeader(byte[] body)
    {
        var h = new byte[16];
        h[0] = (byte)'N'; h[1] = (byte)'E'; h[2] = (byte)'S'; h[3] = 0x1A; h[4] = 1;
        return h.Concat(body).ToArray();
    }

    public static uint Crc(byte[] data) => System.IO.Hashing.Crc32.HashToUInt32(data);

    public static DatEntry Dat(string title, byte[] data, string ext = ".nes") => new() { Title = title, Crc = Crc(data), Extension = ext };

    public static SystemConfig Sys(params string[] folders) => new()
    {
        Name = "ファミコン",
        Extensions = new() { ".nes", ".zip" },
        RomFolders = folders.ToList()
    };

    /// <summary>ROM フォルダを読み込んで DAT と照合する（アプリと同じ流れ）</summary>
    public static List<GameItem> ScanAndMatch(SystemConfig sys, List<DatEntry> dat) =>
        Matcher.Match(dat, RomScanner.Scan(sys, false, new(), null, CancellationToken.None), sys);
}
