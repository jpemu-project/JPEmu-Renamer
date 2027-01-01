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

        static string TargetOf(GameItem i) => System.IO.Path.Combine(System.IO.Path.GetDirectoryName(i.Rom!.Path) ?? "", i.TargetFileName);
        static string NameOf(GameItem i) => System.IO.Path.GetFileName(i.Rom!.Path);
        void Skip(GameItem i, string reason)
        {
            skipped++;
            errors.Add(NameOf(i) + "：" + reason);
        }

        var waiting = items.Where(i => i.IsChecked && i.CanRename && i.Rom != null && i.Dat != null).ToList();
        // セーブを引き継げなかった名前。そこへ別の ROM を入れると、残ったセーブを使って上書きしてしまう
        var leftSaves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void RenameOne(GameItem item)
        {
            var from = item.Rom!.Path;
            var to = TargetOf(item);
            try
            {
                if (Emulation.EmulatorSession.IsPlaying(from))
                {
                    Skip(item, Loc.T("RenameWhilePlaying"));
                    return;
                }
                bool caseOnly = string.Equals(from, to, StringComparison.OrdinalIgnoreCase);
                if (!File.Exists(from) || (!caseOnly && File.Exists(to)) || leftSaves.Contains(to))
                {
                    Skip(item, Loc.T("AlreadyExists"));
                    return;
                }

                var record = new RenameRecord { From = from, To = to, GameKey = item.Rom.Crc.ToString("X8") };
                File.Move(from, to);
                // ファイルの名前は変わったので、このあとで何かに失敗しても、元に戻せるように記録する
                run.Records.Add(record);
                int before = errors.Count;
                DiscKeys.Carry(from, to, errors);
                saves.Carry(from, to, record.GameKey, errors);
                if (errors.Count > before) leftSaves.Add(from);
                RenameInner(item, record);
            }
            catch (Exception ex) { Skip(item, Loc.Error(ex)); }
        }

        void RenameInner(GameItem item, RenameRecord record)
        {
            if (!renameInsideZip || item.Rom!.InnerName == null ||
                !System.IO.Path.GetExtension(record.To).Equals(".zip", StringComparison.OrdinalIgnoreCase)) return;
            var newInner = Matcher.SafeFileName(item.Dat!.Title) + System.IO.Path.GetExtension(item.Rom.InnerName);
            if (!string.Equals(newInner, item.Rom.InnerName, StringComparison.Ordinal) &&
                RenameZipEntry(record.To, item.Rom.InnerName, newInner))
            {
                record.InnerFrom = item.Rom.InnerName;
                record.InnerTo = newInner;
            }
        }

        // 名前が輪になって入れ替わっているもの：最初の1本を一時の名前にして場所を空け、残りを順に動かす。
        // 1つでもうまくいかなければ、その輪は全部元に戻す（ROM とセーブの組み合わせが食い違わないように）
        void RenameRing(List<GameItem> ring)
        {
            if (ring.FirstOrDefault(i => Emulation.EmulatorSession.IsPlaying(i.Rom!.Path)) != null)
            {
                foreach (var i in ring) Skip(i, Loc.T("RenameWhilePlaying"));
                return;
            }
            // 同じ名前の ROM がほかにもあると、セーブを分け合っていて入れ替えられない。1本ずつ、できるものだけ変える
            if (ring.Any(i => !File.Exists(i.Rom!.Path) || saves.IsShared(i.Rom.Path)))
            {
                foreach (var i in ring) RenameOne(i);
                return;
            }
            var part = new RenameRun { SystemId = sys.Id };
            var problems = new List<string>();
            var finals = new List<(GameItem item, RenameRecord record)>();
            RenameRecord Step(GameItem item, string from, string to, bool isStep)
            {
                var r = new RenameRecord { From = from, To = to, GameKey = item.Rom!.Crc.ToString("X8"), IsStep = isStep };
                File.Move(from, to);
                part.Records.Add(r);
                DiscKeys.Carry(from, to, problems);
                saves.Carry(from, to, r.GameKey, problems);
                if (problems.Count > 0) throw new IOException(problems[0]);
                return r;
            }
            try
            {
                var first = ring[0];
                var start = first.Rom!.Path;
                var temp = TempName(start);
                Step(first, start, temp, true);
                // ring[i] は ring[i + 1] の名前になりたいので、最後（最初の1本の名前になりたいもの）から動かす
                for (int i = ring.Count - 1; i > 0; i--)
                    finals.Add((ring[i], Step(ring[i], ring[i].Rom!.Path, TargetOf(ring[i]), false)));
                finals.Add((first, Step(first, temp, TargetOf(first), false)));
            }
            catch (Exception ex)
            {
                var kept = new List<string>();
                Undo(part, kept, saves);
                foreach (var i in ring) Skip(i, Loc.Error(ex));
                // 戻せなかったものがあれば、あとで「取り消し」で戻せるように記録に残す
                if (part.Records.Count > 0)
                {
                    errors.AddRange(kept);
                    run.Records.AddRange(part.Records);
                }
                return;
            }
            run.Records.AddRange(part.Records);
            foreach (var (item, record) in finals) RenameInner(item, record);
        }

        // 付けたい名前を、まだ名前を変えていない ROM が使っているときは、そちらを先に変える
        while (waiting.Count > 0)
        {
            var byPath = new Dictionary<string, GameItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in waiting) byPath.TryAdd(i.Rom!.Path, i);
            // 拡張子だけが違うときも、セーブの名前は同じなので、先に空けてもらう
            var byName = new Dictionary<string, GameItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var i in waiting) byName.TryAdd(System.IO.Path.GetFileNameWithoutExtension(i.Rom!.Path), i);
            GameItem? Occupant(GameItem i)
            {
                var to = TargetOf(i);
                if (!byPath.TryGetValue(to, out var o)) byName.TryGetValue(System.IO.Path.GetFileNameWithoutExtension(to), out o);
                return o != i ? o : null;
            }

            var free = waiting.Where(i => Occupant(i) == null).ToList();
            if (free.Count > 0)
            {
                foreach (var i in free) RenameOne(i);
                waiting.RemoveAll(free.Contains);
                continue;
            }
            // 残りは全部、別の ROM の名前を待っている：たどっていくと必ず輪に入る
            var path = new List<GameItem>();
            var next = waiting[0];
            while (!path.Contains(next))
            {
                path.Add(next);
                next = Occupant(next)!;
            }
            var ring = path.Skip(path.IndexOf(next)).ToList();
            RenameRing(ring);
            waiting.RemoveAll(ring.Contains);
        }
        return new Result(run, skipped, errors);
    }

    /// <summary>入れ替えるときの一時の名前。何のファイルか分かるように、元の名前を残す</summary>
    private static string TempName(string path)
    {
        var dir = System.IO.Path.GetDirectoryName(path) ?? "";
        var stem = System.IO.Path.GetFileNameWithoutExtension(path);
        for (int n = 1; ; n++)
        {
            var p = System.IO.Path.Combine(dir, $"{stem}~jpemu{n}{System.IO.Path.GetExtension(path)}");
            if (!File.Exists(p)) return p;
        }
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
        return done.Count(r => !r.IsStep);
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
