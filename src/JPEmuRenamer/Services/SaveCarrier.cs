// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Text.RegularExpressions;
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Services;

/// <summary>
/// ROM の名前を変えたときに、セーブとクイックセーブの名前も合わせる（セーブは ROM のファイル名で探すため）。
/// 新しい名前のセーブが既にあるときは、上書きせずにどちらも残す。
/// 元の名前の ROM がほかにもあるとき（別のフォルダの同じ名前など）は、そちらのセーブが無くならないように、移さずに写す
/// </summary>
public sealed class SaveCarrier
{
    private static readonly StringComparison NoCase = StringComparison.OrdinalIgnoreCase;

    /// <summary>コアとアプリが作るセーブの拡張子。ROM と同じフォルダでは、ほかのファイルに触れないように、これだけを対象にする</summary>
    private static readonly HashSet<string> SaveExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".srm", ".sav", ".dsv", ".rtc", ".eep", ".eeprom", ".fla", ".flash", ".sra", ".mpk", ".mcr", ".mcd", ".mc",
        ".brm", ".bkr", ".bcr", ".bup", ".smpc", ".nv", ".nvram", ".ram", ".hi"
    };

    /// <summary>セーブではないもの（セーブフォルダに一緒に入っていても動かさない）</summary>
    private static readonly HashSet<string> RomExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".zip", ".7z", ".rar", ".cue", ".bin", ".img", ".sub", ".ccd", ".iso", ".gdi", ".m3u", ".chd", ".cso", ".pbp", ".raw", ".wav", ".tmp"
    };

    /// <summary>ROM と一緒に置いてあることが多い、セーブではないもの</summary>
    private static readonly HashSet<string> OtherExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".txt", ".nfo", ".htm", ".html", ".pdf", ".cht", ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".mp4", ".ips", ".bps", ".ups"
    };

    /// <summary>圧縮ファイルや ROM と同じ拡張子でも、セーブと分かる名前か（DOSBox Pure は「名前.pure.zip」に保存する）</summary>
    public static bool IsSaveName(string file) =>
        SaveExtensions.Contains(Path.GetExtension(file)) || IsSaveArchive(file);

    /// <summary>ZIP の形をしたセーブか（ROM として一覧に出したり、移したりしない）</summary>
    public static bool IsSaveArchive(string file) => file.EndsWith(".pure.zip", NoCase);

    /// <summary>
    /// セーブを ROM と同じフォルダに置いているとき、ROM やその付属のファイルなど、セーブではないものか。
    /// クイックセーブもアプリが ROM の名前で扱うので、コアには渡さない。
    /// 迷うものはセーブとして扱う（写さないと、前のセーブが消えたように見えるため）
    /// </summary>
    /// <param name="name">ROM の名前（拡張子なし）か、コアに渡している一時の名前</param>
    public static bool IsNotCoreSave(string file, string name, string romPath, SystemConfig sys)
    {
        if (string.Equals(file, romPath, NoCase) || IsState(file)) return true;
        var dir = Path.GetDirectoryName(file) ?? "";
        if (IsSaveName(file) || !string.Equals(dir, Path.GetDirectoryName(romPath), NoCase)) return false;
        var ext = Path.GetExtension(file);
        // 「名前.0.bin」のように間に何か入るものは、コアが作ったもの
        if (!string.Equals(Path.GetFileName(file), name + ext, NoCase)) return false;
        if (OtherExtensions.Contains(ext) || sys.Extensions.Contains(ext, StringComparer.OrdinalIgnoreCase)) return true;
        // .bin や .raw などは、シート（.cue など）と組のときだけトラックとみなす
        return RomExtensions.Contains(ext)
            && (!TrackExtensions.Contains(ext) || new[] { ".cue", ".ccd", ".gdi" }.Any(e => File.Exists(Path.Combine(dir, name + e))));
    }

    private static readonly HashSet<string> TrackExtensions = new(StringComparer.OrdinalIgnoreCase) { ".bin", ".img", ".sub", ".raw", ".wav" };

    private readonly AppSettings app;
    private readonly SystemConfig sys;
    private readonly HashSet<string> sysExtensions;
    /// <summary>ROM の名前（拡張子なし）ごとの本数</summary>
    private readonly Dictionary<string, int> names = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>名前を変える前に作る（そのときの ROM の名前を数えておく）</summary>
    public SaveCarrier(AppSettings app, SystemConfig sys)
    {
        this.app = app;
        this.sys = sys;
        sysExtensions = new(sys.Extensions, StringComparer.OrdinalIgnoreCase);
        // 保存先を機種で分けていなければ、ほかの機種の同じ名前の ROM ともセーブを分け合っている
        bool shared = PlaySettings.Resolve(app.Play, sys.Play).FolderMode == "Shared";
        foreach (var s in shared ? app.Systems.Append(sys).DistinctBy(x => x.Id) : new[] { sys })
            CountNames(s);
    }

    /// <summary>この名前（拡張子なし）の ROM が2本以上あって、セーブを分け合っているか</summary>
    public bool IsShared(string rom) => names.GetValueOrDefault(Path.GetFileNameWithoutExtension(rom)) > 1;

    private void CountNames(SystemConfig s)
    {
        var exts = new HashSet<string>(s.Extensions, StringComparer.OrdinalIgnoreCase);
        foreach (var folder in s.RomFolders.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                if (!Directory.Exists(folder)) continue;
                var files = Directory.EnumerateFiles(folder, "*", new EnumerationOptions { RecurseSubdirectories = app.ScanSubfolders, IgnoreInaccessible = true })
                    .Where(f => exts.Contains(Path.GetExtension(f)) && !IsSaveArchive(f)).ToList();
                var sheets = files.Where(f => Path.GetExtension(f).ToLowerInvariant() is ".cue" or ".gdi" or ".ccd")
                    .Select(f => Path.ChangeExtension(f, null)).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var f in files)
                {
                    // 「Game.cue」と組の「Game.bin」は、別のゲームとして数えない
                    if (Path.GetExtension(f).ToLowerInvariant() is ".bin" or ".img" or ".iso" && sheets.Contains(Path.ChangeExtension(f, null))) continue;
                    var n = Path.GetFileNameWithoutExtension(f);
                    names[n] = names.GetValueOrDefault(n) + 1;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>
    /// ROM の名前を fromRom から toRom に変えた（動かした）あとに呼ぶ。引き継げなかったものを problems に足す
    /// </summary>
    /// <param name="gameKey">ゲームごとの設定のキー（CRC）。分からなければ null（機種の設定だけを見る）</param>
    public void Carry(string fromRom, string toRom, string? gameKey, List<string> problems)
    {
        try
        {
            var oldName = Path.GetFileNameWithoutExtension(fromRom);
            var newName = Path.GetFileNameWithoutExtension(toRom);
            if (names.TryGetValue(oldName, out var count)) names[oldName] = count - 1;
            names[newName] = names.GetValueOrDefault(newName) + 1;

            var play = PlaySettings.Resolve(app.Play, sys.Play, gameKey != null ? Storage.LoadGame(gameKey).Play : null);
            var from = SaveFolders.Resolve(play, sys.Name, fromRom);
            var to = SaveFolders.Resolve(play, sys.Name, toRom);
            bool copy = names.GetValueOrDefault(oldName) > 0;
            bool perGame = play.FolderMode == "PerGame";
            bool besideRom = play.SaveNextToRom == true || sys.RomFolders.Any(f => Storage.IsInside(f, from.SaveDir));

            bool IsSave(string file)
            {
                var ext = Path.GetExtension(file);
                return IsState(file) || IsSaveArchive(file) || (!sysExtensions.Contains(ext) && (besideRom ? SaveExtensions.Contains(ext) : !RomExtensions.Contains(ext)));
            }
            CarryDir(from.SaveDir, to.SaveDir, perGame && !besideRom, IsSave);
            CarryDir(from.StateDir, to.StateDir, perGame, IsState);
            if (perGame) CarryDir(from.ScreenshotDir, to.ScreenshotDir, true, _ => true);

            void CarryDir(string a, string b, bool wholeFolder, Func<string, bool> wanted)
            {
                if (!Directory.Exists(a) || (string.Equals(a, b, NoCase) && string.Equals(oldName, newName, NoCase))) return;
                List<string> files;
                if (wholeFolder)
                    // ゲームごとのフォルダは、中身がすべてこのゲームのもの
                    files = Directory.EnumerateFiles(a, "*", SearchOption.AllDirectories).ToList();
                else
                {
                    files = Matching(a);
                    // コアが作る1つ下のフォルダも見る（ROM と同じフォルダのときは、ほかの ROM のフォルダかもしれないので見ない）
                    if (!besideRom) foreach (var d in Directory.GetDirectories(a)) files.AddRange(Matching(d));
                    files = files.Where(wanted).ToList();
                }
                foreach (var f in files)
                {
                    var rel = Path.GetRelativePath(a, f);
                    var name = Path.GetFileName(f);
                    if (name.StartsWith(oldName + ".", NoCase) || (wholeFolder && name.StartsWith(oldName + "_", NoCase)))
                        name = newName + name[oldName.Length..];
                    CarryFile(f, Path.Combine(b, Path.GetDirectoryName(rel) ?? "", name));
                }
                if (wholeFolder && !copy && !string.Equals(a, b, NoCase)) DeleteEmpty(a);
            }

            List<string> Matching(string dir) => Directory.EnumerateFiles(dir, oldName + ".*")
                .Where(f => Path.GetFileName(f).StartsWith(oldName + ".", NoCase) && !BelongsToLongerName(Path.GetFileName(f))).ToList();

            // 「Game」のセーブを探すとき、別の ROM「Game.v2」の「Game.v2.srm」は含めない
            bool BelongsToLongerName(string file)
            {
                for (int i = file.IndexOf('.', oldName.Length + 1); i > 0; i = file.IndexOf('.', i + 1))
                    if (names.GetValueOrDefault(file[..i]) > 0) return true;
                return false;
            }

            void CarryFile(string src, string dst)
            {
                if (string.Equals(src, dst, NoCase)) return;
                try
                {
                    if (File.Exists(dst))
                    {
                        if (!SameContent(src, dst)) problems.Add(Path.GetFileName(src) + " → " + Path.GetFileName(dst) + "：" + Loc.T("AlreadyExists"));
                        else if (!copy) File.Delete(src);
                        return;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                    if (copy) File.Copy(src, dst); else File.Move(src, dst);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    problems.Add(Path.GetFileName(src) + "：" + Loc.Error(ex));
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            problems.Add(Path.GetFileName(fromRom) + "：" + Loc.Error(ex));
        }
    }

    internal static bool IsState(string file) => Regex.IsMatch(file, @"\.state\d*$", RegexOptions.IgnoreCase);

    internal static bool SameContent(string a, string b)
    {
        if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
        return File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b));
    }

    internal static void DeleteEmpty(string dir)
    {
        try
        {
            foreach (var d in Directory.GetDirectories(dir)) DeleteEmpty(d);
            if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }
}
