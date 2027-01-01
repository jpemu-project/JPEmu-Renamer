// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Text.Encodings.Web;
using System.Text.Json;
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Services;

/// <summary>
/// 設定・走査キャッシュ・リネーム履歴の保存先と読み書き。
/// exe と同じフォルダの data\ に保存する（フォルダごとUSBメモリなどに入れて持ち運べる）。
/// exe のフォルダに書き込めないとき（Program Files など）だけ %APPDATA%\JPEmuRenamer を使う。
/// </summary>
public static class Storage
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>exe のあるフォルダ（末尾の区切りなし）</summary>
    public static string AppDir { get; } = System.IO.Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

    private static string LegacyDataDir =>
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JPEmuRenamer");

    public static string DataDir { get; } = ResolveDataDir();

    private static string ResolveDataDir()
    {
        var portable = System.IO.Path.Combine(AppDir, "data");
        if (CanWrite(portable))
        {
            // 1.1.0 までの %APPDATA% の設定を、初めて起動したときに一度だけ引き継ぐ（元は消さない）
            if (!File.Exists(System.IO.Path.Combine(portable, "settings.json"))
                && File.Exists(System.IO.Path.Combine(LegacyDataDir, "settings.json")))
            {
                try { CopyDir(LegacyDataDir, portable); } catch { }
            }
            return portable;
        }
        Directory.CreateDirectory(LegacyDataDir);
        return LegacyDataDir;
    }

    private static bool CanWrite(string dir)
    {
        try
        {
            Directory.CreateDirectory(dir);
            var probe = System.IO.Path.Combine(dir, ".write-test");
            File.WriteAllText(probe, "");
            File.Delete(probe);
            return true;
        }
        catch { return false; }
    }

    private static void CopyDir(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var f in Directory.GetFiles(from))
        {
            var dest = System.IO.Path.Combine(to, System.IO.Path.GetFileName(f));
            if (!File.Exists(dest)) File.Copy(f, dest);
        }
        foreach (var d in Directory.GetDirectories(from))
            CopyDir(d, System.IO.Path.Combine(to, System.IO.Path.GetFileName(d)));
    }

    // ---------- 持ち運び用のパス変換 ----------
    // 保存するとき：exe のフォルダの中のパスは相対パス（"roms\nes" など）にする。
    // 読み込むとき：相対パスは exe のフォルダから組み立てる。見つからない絶対パスは、
    //   ドライブ文字だけを exe のドライブに替えてあれば、そちらを使う（USBメモリのドライブ文字が変わったとき）。
    //   読み替えは推測なので、利用者が変えないかぎり、保存するときは元の書き方のまま残す（外付けを外していただけのことがある）。
    //   exe が Windows のドライブにあるときは、USBメモリではないので読み替えない。

    /// <summary>exe のあるドライブに読み替えてよいか</summary>
    private static readonly bool CanRemapDrive = AppDir.Length >= 2 && AppDir[1] == ':'
        && char.ToUpperInvariant(AppDir[0]) != char.ToUpperInvariant(Environment.SystemDirectory[0]);

    /// <summary>持ち運びの基準フォルダ（絶対パス。決めていない・使えないなら null）</summary>
    public static string? PortableRootFull { get; private set; }

    /// <summary>
    /// 持ち運びの基準フォルダを決める（設定の書き方のまま。空なら外す）。exe のフォルダを含むフォルダでなければ使わない。
    /// 決めたフォルダの中は、exe のフォルダからの相対パス（..\ を含む）で保存する
    /// </summary>
    public static void SetPortableRoot(string? stored)
    {
        PortableRootFull = null;
        if (string.IsNullOrWhiteSpace(stored)) return;
        try
        {
            var full = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(FromInput(stored.Trim())));
            if (IsInside(full, AppDir)) PortableRootFull = full;
        }
        catch { }
    }

    /// <summary>path が folder そのものか、その中にあるか</summary>
    public static bool IsInside(string folder, string path)
    {
        try
        {
            var rel = System.IO.Path.GetRelativePath(folder, path);
            return rel == "." || (!System.IO.Path.IsPathRooted(rel) && rel != ".." && !rel.StartsWith(@"..\", StringComparison.Ordinal));
        }
        catch { return false; }
    }

    /// <summary>基準フォルダとして書く形（exe のフォルダからの相対）。exe のフォルダを含まないフォルダなら null</summary>
    public static string? PortableRootStoredForm(string folder)
    {
        try
        {
            var full = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(folder));
            return IsInside(full, AppDir) ? System.IO.Path.GetRelativePath(AppDir, full) : null;
        }
        catch { return null; }
    }

    /// <summary>保存用の形にする（exe のフォルダの中と、持ち運びの基準フォルダの中は、exe のフォルダからの相対）</summary>
    public static string ToStoredPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !System.IO.Path.IsPathFullyQualified(path)) return path;
        try
        {
            var rel = System.IO.Path.GetRelativePath(AppDir, path);
            if (rel == ".") return ".";
            if (!System.IO.Path.IsPathRooted(rel) && rel != ".." && !rel.StartsWith(@"..\", StringComparison.Ordinal)) return rel;
            if (PortableRootFull != null && !System.IO.Path.IsPathRooted(rel) && IsInside(PortableRootFull, path)) return rel;
        }
        catch { }
        return path;
    }

    /// <summary>保存された形から、いまの場所での絶対パスにする</summary>
    public static string ResolvePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return path;
        try
        {
            var full = FromInput(path);
            if (OnAppDrive(full) is string moved && !File.Exists(full) && !Directory.Exists(full)
                && (File.Exists(moved) || Directory.Exists(moved)))
                return moved;
            return full;
        }
        catch { }
        return path;
    }

    /// <summary>入力されたパスを絶対パスにする（相対パスは exe のフォルダから。ドライブの読み替えはしない）</summary>
    public static string FromInput(string path)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(path) && !System.IO.Path.IsPathRooted(path))
                return System.IO.Path.GetFullPath(System.IO.Path.Combine(AppDir, path));
        }
        catch { }
        return path;
    }

    /// <summary>ドライブ文字を exe のドライブに替えたパス（替える必要が無い・替えてはいけないなら null）</summary>
    private static string? OnAppDrive(string path) =>
        CanRemapDrive && path.Length >= 3 && path[1] == ':' && (path[2] == '\\' || path[2] == '/')
        && char.ToUpperInvariant(path[0]) != char.ToUpperInvariant(AppDir[0])
            ? AppDir[0] + path[1..] : null;

    /// <summary>フォルダごと持ち運んでも、そのまま使えるパスか（exe のフォルダの中にある）</summary>
    public static bool IsPortable(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        if (System.IO.Path.IsPathRooted(ToStoredPath(DataDir))) return false; // 設定が %APPDATA% にあるときは持ち運べない
        try { return !System.IO.Path.IsPathRooted(ToStoredPath(System.IO.Path.GetFullPath(FromInput(path)))); }
        catch { return false; }
    }

    /// <summary>項目の名前と、その項目のパス（1つ以上）を受け取り、変換したものを返す</summary>
    private delegate List<string> PathMapper(string key, List<string> paths);

    /// <summary>読み込んだときのパス（項目の名前 → 読み替えた後と、保存されていた書き方）</summary>
    private static readonly Dictionary<string, List<(string resolved, string stored)>> LoadedPaths = new();

    private static List<string> MapLoaded(string key, List<string> stored)
    {
        var plain = stored.Select(FromInput).ToList();
        var resolved = stored.Select((p, i) =>
        {
            var r = ResolvePath(p);
            // 読み替え先も同じ一覧に登録されているなら、別々のフォルダなので読み替えない
            return r != plain[i] && plain.Contains(r, StringComparer.OrdinalIgnoreCase) ? plain[i] : r;
        }).ToList();
        lock (LoadedPaths) LoadedPaths[key] = resolved.Select((r, i) => (r, stored[i])).ToList();
        return resolved;
    }

    private static List<string> MapStored(string key, List<string> paths)
    {
        List<(string resolved, string stored)>? loaded;
        lock (LoadedPaths) LoadedPaths.TryGetValue(key, out loaded);
        return paths.Select(p =>
        {
            // 読み込んだときから変わっていなければ、読み替える前の書き方で残す
            var original = loaded?.FirstOrDefault(x => x.resolved == p).stored;
            if (original == null) return ToStoredPath(p);
            if (System.IO.Path.IsPathRooted(original)) return ToStoredPath(original);
            // 相対で書いてあったものは、そのままの形で残す（..\ で始まるものは、基準フォルダの中に今もあるときだけ）
            if (!original.StartsWith("..", StringComparison.Ordinal)) return original;
            return System.IO.Path.IsPathRooted(ToStoredPath(p)) ? ToStoredPath(p) : original;
        }).ToList();
    }

    private static string MapOne(PathMapper f, string key, string path) => f(key, new List<string> { path })[0];

    private static void MapPaths(PlaySettings p, string scope, PathMapper f)
    {
        if (p.SaveDir != null) p.SaveDir = MapOne(f, scope + "SaveDir", p.SaveDir);
        if (p.StateDir != null) p.StateDir = MapOne(f, scope + "StateDir", p.StateDir);
        if (p.ScreenshotDir != null) p.ScreenshotDir = MapOne(f, scope + "ScreenshotDir", p.ScreenshotDir);
    }

    private static void MapPaths(AppSettings s, PathMapper f)
    {
        s.BiosDir = MapOne(f, "app|BiosDir", s.BiosDir);
        s.Preview.OwnShotFolder = MapOne(f, "app|OwnShotFolder", s.Preview.OwnShotFolder);
        MapPaths(s.Play, "app|", f);
        foreach (var c in s.Systems)
        {
            var scope = "sys:" + c.Id + "|";
            c.CustomIconPath = MapOne(f, scope + "CustomIconPath", c.CustomIconPath);
            c.RomFolders = f(scope + "RomFolders", c.RomFolders);
            c.DatPath = MapOne(f, scope + "DatPath", c.DatPath);
            c.UnknownFolder = MapOne(f, scope + "UnknownFolder", c.UnknownFolder);
            c.OwnShotFolder = MapOne(f, scope + "OwnShotFolder", c.OwnShotFolder);
            c.EmulatorPath = MapOne(f, scope + "EmulatorPath", c.EmulatorPath);
            c.EmulatorWorkDir = MapOne(f, scope + "EmulatorWorkDir", c.EmulatorWorkDir);
            MapPaths(c.Play, scope, f);
        }
    }

    /// <summary>JSONを経由した複製に、保存用のパス変換をかけて書き出す（使用中の設定は変えない）</summary>
    private static string SerializeStored<T>(T value, Action<T> map)
    {
        var copy = JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Json), Json)!;
        map(copy);
        return JsonSerializer.Serialize(copy, Json);
    }

    private static string SettingsPath => System.IO.Path.Combine(DataDir, "settings.json");
    private static string HistoryPath => System.IO.Path.Combine(DataDir, "history.json");
    private static string CacheDir => System.IO.Path.Combine(DataDir, "cache");
    public static string IconDir => System.IO.Path.Combine(DataDir, "icons");
    public static string CoresDir => System.IO.Path.Combine(DataDir, "cores");
    /// <summary>
    /// BIOSフォルダの既定。exe の隣の bios（見つけやすいように data の外に置く）。
    /// exe のフォルダに書き込めず %APPDATA% を使っているときは、その中の system
    /// </summary>
    public static string DefaultBiosDir => IsPortableData
        ? System.IO.Path.Combine(AppDir, "bios")
        : System.IO.Path.Combine(DataDir, "system");

    private static bool IsPortableData => string.Equals(DataDir, System.IO.Path.Combine(AppDir, "data"), StringComparison.OrdinalIgnoreCase);

    /// <summary>1.6 までの既定の場所（data\system）</summary>
    private static string OldBiosDir => System.IO.Path.Combine(DataDir, "system");

    /// <summary>
    /// 1.6 までの既定の場所（data\system）にあるBIOSを、新しい既定の場所（exe の隣の bios）へ移す。
    /// BIOSフォルダを自分で決めていないときだけ行う。移し先に同じ名前があるものは触らず、元に残す
    /// </summary>
    public static void MoveOldBiosDir()
    {
        if (!IsPortableData) return;
        try
        {
            if (!Directory.Exists(OldBiosDir)) return;
            Directory.CreateDirectory(DefaultBiosDir);
            MoveInto(OldBiosDir, DefaultBiosDir);
            if (!Directory.EnumerateFileSystemEntries(OldBiosDir).Any()) Directory.Delete(OldBiosDir);
        }
        catch { }
    }

    private static void MoveInto(string from, string to)
    {
        foreach (var f in Directory.GetFiles(from))
        {
            var dest = System.IO.Path.Combine(to, System.IO.Path.GetFileName(f));
            try { if (!File.Exists(dest)) File.Move(f, dest); } catch { }
        }
        foreach (var d in Directory.GetDirectories(from))
        {
            var dest = System.IO.Path.Combine(to, System.IO.Path.GetFileName(d));
            try
            {
                if (!Directory.Exists(dest) && !File.Exists(dest)) Directory.Move(d, dest);
                else if (Directory.Exists(dest))
                {
                    MoveInto(d, dest);
                    if (!Directory.EnumerateFileSystemEntries(d).Any()) Directory.Delete(d);
                }
            }
            catch { }
        }
    }
    public static string DefaultSaveDir => System.IO.Path.Combine(DataDir, "saves");
    public static string DefaultStateDir => System.IO.Path.Combine(DataDir, "states");
    public static string DefaultScreenshotDir => System.IO.Path.Combine(DataDir, "screenshots");
    private static string GamesDir => System.IO.Path.Combine(DataDir, "games");

    /// <summary>ゲーム単位の上書き設定（キーはROMのCRC32。リネームしても変わらない）</summary>
    public static GameOverrides LoadGame(string gameKey)
    {
        var p = System.IO.Path.Combine(GamesDir, gameKey + ".json");
        try
        {
            return LoadJson<GameOverrides>(p, 3, g =>
            {
                Require(g.Cheats);
                foreach (var c in g.Cheats) Require(c?.Name, c?.Code, c?.Format);
                MapPaths(g.Play, "game:" + gameKey + "|", MapLoaded);
            }) ?? new();
        }
        catch (FileUnavailableException)
        {
            // 中身が分からないまま保存すると、設定と改造コードが消えるので、このあとの保存はしない
            return new() { LoadFailed = true };
        }
    }

    public static void SaveGame(string gameKey, GameOverrides game)
    {
        if (game.LoadFailed) return;
        var p = System.IO.Path.Combine(GamesDir, gameKey + ".json");
        if (game.IsEmpty)
        {
            try { File.Delete(p); } catch { }
            return;
        }
        Directory.CreateDirectory(GamesDir);
        WriteAtomic(p, SerializeStored(game, g => MapPaths(g.Play, "game:" + gameKey + "|", MapStored)));
    }

    /// <summary>コアが宣言した設定項目の控え（一度起動したコアの設定を、起動していなくても編集できるように）</summary>
    public static List<Emulation.CoreOption> LoadCoreOptions(string coreName)
    {
        try
        {
            var p = System.IO.Path.Combine(CoresDir, coreName + ".options.json");
            if (File.Exists(p))
                return JsonSerializer.Deserialize<List<Emulation.CoreOption>>(File.ReadAllText(p), Json) ?? new();
        }
        catch { }
        return new();
    }

    public static void SaveCoreOptions(string coreName, IEnumerable<Emulation.CoreOption> options)
    {
        try
        {
            Directory.CreateDirectory(CoresDir);
            WriteAtomic(System.IO.Path.Combine(CoresDir, coreName + ".options.json"), JsonSerializer.Serialize(options.ToList(), Json));
        }
        catch { }
    }

    /// <summary>ファイルはあるが、いまは読めない（ほかのソフトが使っているなど）。壊れているのとは違うので、空として扱ってはいけない</summary>
    public sealed class FileUnavailableException(string path, Exception inner) : IOException(inner.Message, inner)
    {
        public string Path { get; } = path;
    }

    /// <summary>
    /// JSON を読む。無ければ null。壊れていれば .broken に控えを取って null。
    /// ほかのソフト（同期ソフトなど）が使っていて読めないときは、少し待って試し直し、それでも読めなければ FileUnavailableException
    /// </summary>
    /// <param name="prepare">読んだあとの仕上げ。ここでの失敗も、壊れているものとして扱う（JSON としては正しくても、要る所が null のことがある）</param>
    private static T? LoadJson<T>(string path, int tries = 10, Action<T>? prepare = null) where T : class
    {
        string text;
        for (int i = 1; ; i++)
        {
            try
            {
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(fs);
                text = reader.ReadToEnd();
                break;
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException) { return null; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (i >= tries) throw new FileUnavailableException(path, ex);
                Thread.Sleep(100);
            }
        }
        try
        {
            if (JsonSerializer.Deserialize<T>(text, Json) is T value)
            {
                prepare?.Invoke(value);
                return value;
            }
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException or NullReferenceException or ArgumentException or InvalidDataException) { }
        // 壊れているものは、次の保存で上書きされる前に控えを取る。控えを取れないうちは、空として扱わない
        try { File.WriteAllText(path + ".broken", text); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { throw new FileUnavailableException(path, ex); }
        return null;
    }

    /// <summary>設定を読む。ほかのソフトが使っていて読めないときは FileUnavailableException（空の設定で始めると、次の保存で消えてしまうため）</summary>
    public static AppSettings LoadSettings()
    {
        // 機種は最初は空。利用者が好きな名前で作る
        var loaded = LoadJson<AppSettings>(SettingsPath, prepare: s =>
        {
            foreach (var c in s.Systems)
            {
                Require(c?.Id, c?.Name, c?.Extensions, c?.RomFolders);
                SystemPresets.FillPreset(c!);
            }
            SetPortableRoot(s.PortableRoot);
            MapPaths(s, MapLoaded);
        });
        if (loaded != null) return loaded;
        SetPortableRoot(null);
        return new AppSettings();
    }

    /// <summary>無くてはならない値が null なら、壊れているものとする</summary>
    private static void Require(params object?[] values)
    {
        if (values.Contains(null)) throw new InvalidDataException();
    }

    private static void CheckHistory(List<RenameRun> runs)
    {
        foreach (var r in runs)
        {
            Require(r?.Records);
            foreach (var x in r!.Records) Require(x?.From, x?.To);
        }
    }

    public static void SaveSettings(AppSettings settings) => WriteAtomic(SettingsPath, SerializeStored(settings, s => MapPaths(s, MapStored)));

    public static Dictionary<string, RomFile> LoadCache(string systemId)
    {
        var result = new Dictionary<string, RomFile>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var p = System.IO.Path.Combine(CacheDir, systemId + ".json");
            if (!File.Exists(p)) return result;
            var list = JsonSerializer.Deserialize<List<RomFile>>(File.ReadAllText(p), Json) ?? new();
            foreach (var r in list)
            {
                r.Path = FromInput(r.Path);
                result.TryAdd(r.Path, r);
            }
            // ドライブ文字が変わっていても使えるようにする。使う前に大きさと日時を比べるので、ここではファイルを見ない
            foreach (var r in list)
                if (OnAppDrive(r.Path) is string moved)
                    result.TryAdd(moved, r.WithPath(moved));
        }
        catch { }
        return result;
    }

    public static void SaveCache(string systemId, IEnumerable<RomFile> roms)
    {
        Directory.CreateDirectory(CacheDir);
        var stored = roms.Select(r => r.WithPath(ToStoredPath(r.Path))).ToList();
        WriteAtomic(System.IO.Path.Combine(CacheDir, systemId + ".json"), JsonSerializer.Serialize(stored, Json));
    }

    /// <summary>
    /// 名前を変えたファイルの、読み込みの記録を消す。記録は大きさと日時で同じファイルか決めるので、
    /// 大きさも日時も同じ2本を入れ替えると、前の CRC がそのまま使われてしまう
    /// </summary>
    public static void ForgetCache(string systemId, IEnumerable<string> paths)
    {
        var gone = paths.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var cache = LoadCache(systemId);
        var keep = cache.Where(kv => !gone.Contains(kv.Key)).Select(kv => kv.Value).ToList();
        if (keep.Count != cache.Count) SaveCache(systemId, keep);
    }

    public static void DeleteCache(string systemId)
    {
        try { File.Delete(System.IO.Path.Combine(CacheDir, systemId + ".json")); } catch { }
    }

    // history.json に書けなかった記録。次に書けたときに合わせる（元に戻せなくならないように、別のファイルにも残す）
    private static readonly List<RenameRun> PendingRuns = new();
    private static bool pendingLoaded;
    private static string PendingPath => System.IO.Path.Combine(DataDir, "history.pending.json");

    /// <summary>
    /// リネームの記録。パスは保存されたままの形で返す（使う直前に ResolveRecord で今の場所にする）。
    /// ほかのソフトが使っていて読めないときは FileUnavailableException
    /// </summary>
    public static List<RenameRun> LoadHistory()
    {
        var list = LoadJson<List<RenameRun>>(HistoryPath, prepare: CheckHistory) ?? new();
        lock (PendingRuns)
        {
            LoadPending();
            list.AddRange(PendingRuns);
        }
        return list;
    }

    private static void LoadPending()
    {
        if (pendingLoaded) return;
        PendingRuns.InsertRange(0, LoadJson<List<RenameRun>>(PendingPath, prepare: CheckHistory) ?? new());
        pendingLoaded = true;
    }

    public static void SaveHistory(List<RenameRun> runs)
    {
        // 直近50回分だけ残す
        var keep = runs.Count > 50 ? runs.Skip(runs.Count - 50).ToList() : runs;
        WriteHistory(HistoryPath, keep);
        // LoadHistory で合わせた分も書けたので、別に残していたものは要らない
        lock (PendingRuns)
        {
            PendingRuns.Clear();
            try { File.Delete(PendingPath); } catch { }
        }
    }

    private static void WriteHistory(string path, List<RenameRun> runs) =>
        WriteAtomic(path, SerializeStored(runs, list =>
        {
            foreach (var r in list.SelectMany(run => run.Records))
            {
                r.From = ToStoredPath(r.From);
                r.To = ToStoredPath(r.To);
            }
        }));

    /// <summary>
    /// 記録を1回分足す。history.json に書けなければ、別のファイルに残して次の機会に合わせる。
    /// どちらにも書けなかったとき（元に戻せるのは、アプリを閉じるまで）だけ false
    /// </summary>
    public static bool AddHistory(RenameRun run)
    {
        try
        {
            var all = LoadHistory();
            all.Add(run);
            SaveHistory(all);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            lock (PendingRuns)
            {
                PendingRuns.Add(run);
                try
                {
                    LoadPending();
                    WriteHistory(PendingPath, PendingRuns);
                    return true;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
            }
        }
    }

    /// <summary>
    /// 持ち運びの基準フォルダを変えたとき、読み込みの記録（キャッシュ）・リネームの記録・ゲームごとの設定を、新しい形で書き直す
    /// （そうしないと、USB メモリに移したあとで読み込みのやり直しになる）
    /// </summary>
    public static void ResaveForPortableRoot(AppSettings settings)
    {
        foreach (var sys in settings.Systems)
        {
            try
            {
                var cache = LoadCache(sys.Id);
                if (cache.Count > 0) SaveCache(sys.Id, cache.Values);
            }
            catch { }
        }
        try { var h = LoadHistory(); if (h.Count > 0) SaveHistory(h); } catch { }
        try
        {
            if (Directory.Exists(GamesDir))
                foreach (var f in Directory.GetFiles(GamesDir, "*.json"))
                {
                    var key = System.IO.Path.GetFileNameWithoutExtension(f);
                    SaveGame(key, LoadGame(key));
                }
        }
        catch { }
    }

    /// <summary>記録された「元の場所」と「いまの場所」を、現在の絶対パスにする</summary>
    public static (string from, string to) ResolveRecord(RenameRecord r)
    {
        var plainTo = FromInput(r.To);
        var to = ResolvePath(r.To);
        var from = FromInput(r.From);
        // 元の名前のファイルはもう無いので存在では確かめられない。いまの場所と同じドライブだったなら、同じように読み替える
        if (to != plainTo && from.Length >= 3 && from[1] == ':'
            && char.ToUpperInvariant(from[0]) == char.ToUpperInvariant(plainTo[0]))
            from = to[0] + from[1..];
        return (from, to);
    }

    private static string RatingsPath => System.IO.Path.Combine(DataDir, "ratings.json");

    /// <summary>
    /// ゲームの評価（キーは CRC32、値は星の数 1〜3）。全機種で1つのファイル。
    /// ほかのソフトが使っていて読めないときは FileUnavailableException（空のまま保存すると、付けた評価が消えるため）
    /// </summary>
    public static Dictionary<string, int> LoadRatings()
    {
        var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, stars) in LoadJson<Dictionary<string, int>>(RatingsPath, 3) ?? new())
            if (stars is >= 1 and <= 3) result[key.ToUpperInvariant()] = stars;
        return result;
    }

    public static void SaveRatings(IReadOnlyDictionary<string, int> ratings)
    {
        Directory.CreateDirectory(DataDir);
        var sorted = new SortedDictionary<string, int>(ratings.Where(kv => kv.Value is >= 1 and <= 3).ToDictionary(kv => kv.Key, kv => kv.Value), StringComparer.Ordinal);
        WriteAtomic(RatingsPath, JsonSerializer.Serialize(sorted, Json));
    }

    private static void WriteAtomic(string path, string content)
    {
        var tmp = path + ".tmp";
        // 同期ソフトなどが一瞬だけつかんでいることがあるので、少し待って試し直す
        for (int i = 1; ; i++)
        {
            try
            {
                File.WriteAllText(tmp, content);
                File.Move(tmp, path, true);
                return;
            }
            catch (Exception ex) when (i < 4 && (ex is IOException or UnauthorizedAccessException))
            {
                Thread.Sleep(50);
            }
        }
    }
}
