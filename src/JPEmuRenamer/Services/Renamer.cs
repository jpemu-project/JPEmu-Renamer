// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Diagnostics;
using System.IO.Compression;
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Services;

/// <summary>リネームの実行と取り消し</summary>
public static class Renamer
{
    public record Result(RenameRun Run, int Skipped, List<string> Errors)
    {
        /// <summary>移動したDATに無いファイル（移動先のパス）</summary>
        public List<string> Moved { get; } = new();
    }

    /// <param name="saves">セーブの名前も合わせる（null なら、保存先の設定が初期値のときの場所で行う）</param>
    public static Result Execute(IEnumerable<GameItem> items, SystemConfig sys, bool renameInsideZip, SaveCarrier? saves = null)
    {
        saves ??= new SaveCarrier(new AppSettings(), sys);
        var run = new RenameRun { SystemId = sys.Id };
        var errors = new List<string>();
        int skipped = 0;

        foreach (var item in items.Where(i => i.IsChecked && i.CanRename && i.Rom != null && i.Dat != null))
        {
            var from = item.Rom!.Path;
            var dir = System.IO.Path.GetDirectoryName(from) ?? "";
            var to = System.IO.Path.Combine(dir, item.TargetFileName);
            try
            {
                if (Emulation.EmulatorSession.IsPlaying(from))
                {
                    skipped++;
                    errors.Add(System.IO.Path.GetFileName(from) + "：" + Loc.T("RenameWhilePlaying"));
                    continue;
                }
                bool caseOnly = string.Equals(from, to, StringComparison.OrdinalIgnoreCase);
                if (!File.Exists(from) || (!caseOnly && File.Exists(to)))
                {
                    skipped++;
                    errors.Add(System.IO.Path.GetFileName(from) + "：" + Loc.T("AlreadyExists"));
                    continue;
                }

                var record = new RenameRecord { From = from, To = to, GameKey = item.Rom.Crc.ToString("X8") };
                File.Move(from, to);
                // ファイルの名前は変わったので、このあとで何かに失敗しても、元に戻せるように記録する
                run.Records.Add(record);
                DiscKeys.Carry(from, to, errors);
                saves.Carry(from, to, record.GameKey, errors);

                if (renameInsideZip && item.Rom.InnerName != null &&
                    System.IO.Path.GetExtension(to).Equals(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    var newInner = Matcher.SafeFileName(item.Dat!.Title) + System.IO.Path.GetExtension(item.Rom.InnerName);
                    if (!string.Equals(newInner, item.Rom.InnerName, StringComparison.Ordinal) &&
                        RenameZipEntry(to, item.Rom.InnerName, newInner))
                    {
                        record.InnerFrom = item.Rom.InnerName;
                        record.InnerTo = newInner;
                    }
                }
            }
            catch (Exception ex)
            {
                skipped++;
                errors.Add(System.IO.Path.GetFileName(from) + "：" + Loc.Error(ex));
            }
        }
        return new Result(run, skipped, errors);
    }

    /// <summary>
    /// ファイルをフォルダへ移動し、同じ実行の記録に足す（取り消しで元の場所に戻せる）。
    /// 移動先に同じ名前があるものは飛ばす
    /// </summary>
    public static void MoveFiles(IEnumerable<string> paths, string folder, Result result, SaveCarrier? saves = null)
    {
        try { Directory.CreateDirectory(folder); }
        catch (Exception ex)
        {
            result.Errors.Add(folder + "：" + Loc.Error(ex));
            return;
        }
        foreach (var from in paths)
        {
            var to = System.IO.Path.Combine(folder, System.IO.Path.GetFileName(from));
            try
            {
                if (!File.Exists(from) || Emulation.EmulatorSession.IsPlaying(from)) continue;
                // もう移動先にあるものは動かさない（動かすと、そのたびに「 (2)」が増えていく）
                if (Storage.IsInside(folder, from) && string.Equals(System.IO.Path.GetFullPath(System.IO.Path.GetDirectoryName(from)!).TrimEnd('\\'),
                        System.IO.Path.GetFullPath(folder).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)) continue;
                // 移動先に同じ名前があるとき（別の機種で同じファイル名を移動済みなど）は、
                // 「名前 (2).zip」のように番号を付けて移動する
                if (File.Exists(to))
                {
                    var stem = System.IO.Path.GetFileNameWithoutExtension(from);
                    var ext = System.IO.Path.GetExtension(from);
                    for (int n = 2; File.Exists(to); n++)
                        to = System.IO.Path.Combine(folder, $"{stem} ({n}){ext}");
                }
                File.Move(from, to);
                result.Run.Records.Add(new RenameRecord { From = from, To = to });
                result.Moved.Add(to);
                DiscKeys.Carry(from, to, result.Errors);
                saves?.Carry(from, to, null, result.Errors);
            }
            catch (Exception ex)
            {
                result.Errors.Add(System.IO.Path.GetFileName(from) + "：" + Loc.Error(ex));
            }
        }
    }

    /// <summary>この回のうち、いま戻せるファイルが1つでもあるか</summary>
    public static bool CanUndoAny(RenameRun run) => run.Records.Any(r =>
    {
        var (from, to) = Storage.ResolveRecord(r);
        return CanUndo(from, to);
    });

    private static bool CanUndo(string from, string to) =>
        File.Exists(to) && (!File.Exists(from) || string.Equals(from, to, StringComparison.OrdinalIgnoreCase));

    /// <summary>元に戻す。戻せたものだけを記録から除き、戻せなかったものは残す</summary>
    public static int Undo(RenameRun run, List<string> errors, SaveCarrier? saves = null)
    {
        var done = new HashSet<RenameRecord>();
        foreach (var r in Enumerable.Reverse(run.Records))
        {
            try
            {
                var (from, to) = Storage.ResolveRecord(r);
                if (!CanUndo(from, to))
                {
                    errors.Add(System.IO.Path.GetFileName(to));
                    continue;
                }
                if (Emulation.EmulatorSession.IsPlaying(to))
                {
                    errors.Add(System.IO.Path.GetFileName(to) + "：" + Loc.T("RenameWhilePlaying"));
                    continue;
                }
                File.Move(to, from);
                DiscKeys.Carry(to, from, errors);
                if (!string.Equals(from, to, StringComparison.Ordinal)) saves?.Carry(to, from, r.GameKey, errors);
                if (r.InnerFrom != null && r.InnerTo != null && !RestoreZipEntry(from, r.InnerTo, r.InnerFrom))
                {
                    // ファイル名は戻ったので、ZIPの中の名前の分だけを記録に残す
                    r.To = r.From;
                    errors.Add(System.IO.Path.GetFileName(from) + " > " + r.InnerTo);
                    continue;
                }
                done.Add(r);
            }
            catch (Exception ex)
            {
                errors.Add(System.IO.Path.GetFileName(r.To) + "：" + Loc.Error(ex));
            }
        }
        run.Records.RemoveAll(done.Contains);
        return done.Count;
    }

    private static bool RestoreZipEntry(string zipPath, string oldName, string newName)
    {
        if (RenameZipEntry(zipPath, oldName, newName)) return true;
        try
        {
            // 直す相手がもう無ければ、残しても戻しようがない
            using var zip = Archives.OpenZip(zipPath);
            return zip.GetEntry(oldName) == null;
        }
        catch { return false; }
    }

    /// <summary>
    /// ZIP内のエントリ名を変える。新しい ZIP に少しずつ写し、中身を確かめてから元と入れ替える
    /// （ZIP をその場で書き換える方法は中身を全部メモリに載せるので、2GB を超えると失敗し、空のエントリが残る）
    /// </summary>
    private static bool RenameZipEntry(string zipPath, string oldName, string newName)
    {
        var tmp = zipPath + ".jpemu-tmp";
        try
        {
            using (var zip = Archives.OpenZip(zipPath))
            {
                var old = zip.GetEntry(oldName);
                if (old == null || zip.GetEntry(newName) != null || zip.Entries.Any(e => e.IsEncrypted)) return false;
                using (var made = ZipFile.Open(tmp, ZipArchiveMode.Create))
                {
                    made.Comment = zip.Comment;
                    foreach (var e in zip.Entries)
                    {
                        // もともと圧縮していないものは、そのまま入れる
                        var level = e.CompressedLength >= e.Length ? CompressionLevel.NoCompression : CompressionLevel.Optimal;
                        var created = made.CreateEntry(e == old ? newName : e.FullName, level);
                        created.LastWriteTime = e.LastWriteTime;
                        created.ExternalAttributes = e.ExternalAttributes;
                        if (e.Comment.Length > 0) created.Comment = e.Comment;
                        using var src = e.Open();
                        using var dst = created.Open();
                        src.CopyTo(dst, 1 << 20);
                    }
                }
                using var check = Archives.OpenZip(tmp);
                if (check.Entries.Count != zip.Entries.Count
                    || !check.Entries.Zip(zip.Entries).All(x => x.First.Length == x.Second.Length && x.First.Crc32 == x.Second.Crc32))
                    throw new InvalidDataException(zipPath);
            }
            File.Move(tmp, zipPath, true);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(ex);
            try { File.Delete(tmp); } catch { }
            return false;
        }
    }
}

/// <summary>外部exe（エミュレーター）の起動</summary>
public static class Launcher
{
    public static void LaunchExternal(SystemConfig sys, string romPath)
    {
        // 外部の RPCS3 には、しるしのファイルではなく、ゲームのフォルダを渡す
        if (Ps3Folder.IsMarker(romPath)) romPath = Ps3Folder.GameDir(romPath);
        var args = (sys.EmulatorArgs ?? "\"{rom}\"")
            .Replace("{rom}", romPath)
            .Replace("{romdir}", System.IO.Path.GetDirectoryName(romPath) ?? "")
            .Replace("{romname}", System.IO.Path.GetFileNameWithoutExtension(romPath));
        var workDir = !string.IsNullOrWhiteSpace(sys.EmulatorWorkDir)
            ? sys.EmulatorWorkDir
            : System.IO.Path.GetDirectoryName(sys.EmulatorPath) ?? "";
        Process.Start(new ProcessStartInfo
        {
            FileName = sys.EmulatorPath,
            Arguments = args,
            WorkingDirectory = workDir,
            UseShellExecute = false
        });
    }

    /// <summary>公式サイト（アプリから案内する。GitHub から直接ダウンロードして、サイトを見ない人が多いため）</summary>
    public const string OfficialSite = "https://jpemu-project.github.io/";

    /// <summary>ブラウザでページを開く</summary>
    public static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); }
        catch (Exception ex) { Debug.WriteLine(ex); }
    }

    public static void OpenFolder(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = "/select,\"" + path + "\"",
            UseShellExecute = true
        });
    }
}
