// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Text.RegularExpressions;
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Services;

/// <summary>
/// 機種の名前を変えたときに、機種の名前のフォルダ（セーブ・クイックセーブ・スクリーンショット・スナップショット）も合わせる。
/// 新しい名前のフォルダに同じ名前のファイルがあるときは、上書きせずに元の場所へ残す
/// </summary>
public static class SystemFolders
{
    private static readonly StringComparison NoCase = StringComparison.OrdinalIgnoreCase;

    /// <param name="sys">名前を変える前の設定</param>
    /// <param name="gameKeys">この機種のゲームの設定のキー（CRC）。ゲームごとに保存先を変えているものも移すため</param>
    /// <param name="problems">移せなかったもの</param>
    /// <returns>移した（元のフォルダ, 新しいフォルダ）</returns>
    public static List<(string From, string To)> Rename(AppSettings app, SystemConfig sys, string newName, IEnumerable<string> gameKeys, List<string> problems)
    {
        var moved = new List<(string, string)>();
        string oldFolder = Matcher.SafeFileName(sys.Name), newFolder = Matcher.SafeFileName(newName);
        if (string.Equals(oldFolder, newFolder, NoCase) || oldFolder.Length == 0 || newFolder.Length == 0) return moved;

        var settings = new List<PlaySettings> { PlaySettings.Resolve(app.Play, sys.Play) };
        settings.AddRange(gameKeys.Distinct().Select(k => PlaySettings.Resolve(app.Play, sys.Play, Storage.LoadGame(k).Play)));
        var dirs = settings.SelectMany(s => SaveFolders.SystemDirs(s, sys.Name))
            .Append(Path.Combine(Snapshots.Dir, oldFolder))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        // 同じ名前の機種がほかにもあれば、そちらも同じフォルダを使っているので、移さずに写す
        bool copy = app.Systems.Any(s => s.Id != sys.Id && string.Equals(Matcher.SafeFileName(s.Name), oldFolder, NoCase));
        foreach (var from in dirs)
        {
            var to = Path.Combine(Path.GetDirectoryName(from)!, newFolder);
            try
            {
                if (!Directory.Exists(from)) continue;
                // 保存先を ROM のフォルダの中にしていると、機種の名前のフォルダに ROM も入っていることがある。そのときはセーブだけを動かす
                bool hasRoms = app.Systems.Append(sys).Any(s => HasRomsOf(s, from));
                if (!copy && !hasRoms && !Directory.Exists(to)) Directory.Move(from, to);
                else Merge(from, to, copy, hasRoms, problems);
                moved.Add((from, to));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                problems.Add(from + "：" + Loc.Error(ex));
            }
        }
        return moved;
    }

    private static bool HasRomsOf(SystemConfig s, string dir)
    {
        var folders = s.RomFolders.Append(s.UnknownFolder).Where(f => !string.IsNullOrWhiteSpace(f)).ToList();
        if (folders.Any(f => Storage.IsInside(dir, f))) return true;
        return folders.Any(f => Storage.IsInside(f, dir))
            && Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)
                .Any(f => s.Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase) && !SaveCarrier.IsSaveName(f));
    }

    private static void Merge(string from, string to, bool copy, bool savesOnly, List<string> problems)
    {
        var files = Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories)
            .Where(f => !savesOnly || SaveCarrier.IsSaveName(f) || SaveCarrier.IsState(f) || IsScreenshot(f)).ToList();
        string Target(string f) => Path.Combine(to, Path.GetRelativePath(from, f));
        // .srm と時計（.rtc）のように組になるファイルは、片方だけを移すと中身がずれるので、1つでもぶつかれば組ごと残す
        string Group(string f) => Path.Combine(Path.GetDirectoryName(f)!, Path.GetFileNameWithoutExtension(f));
        var kept = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var f in files.Where(f => File.Exists(Target(f)) && !SaveCarrier.SameContent(f, Target(f))))
        {
            kept.Add(Group(f));
            problems.Add(f + "：" + Loc.T("AlreadyExists"));
        }
        foreach (var f in files.Where(f => !kept.Contains(Group(f))))
        {
            try
            {
                var dst = Target(f);
                if (File.Exists(dst))
                {
                    if (!copy) File.Delete(f);
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                if (copy) File.Copy(f, dst); else File.Move(f, dst);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problems.Add(f + "：" + Loc.Error(ex));
            }
        }
        if (!copy && !savesOnly) SaveCarrier.DeleteEmpty(from);
    }

    /// <summary>このアプリが撮ったスクリーンショットか（ROM名_日付_時刻.png）</summary>
    private static bool IsScreenshot(string file) => Regex.IsMatch(file, @"_\d{8}_\d{6}(_\d+)?\.png$", RegexOptions.IgnoreCase);
}
