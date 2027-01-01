// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using JPEmuRenamer.Models;

namespace JPEmuRenamer.Services;

/// <summary>ROMのCRC32をDATと照合して一覧の行を作る</summary>
public static class Matcher
{
    /// <summary>RPGツクールのゲームのデータ（ゲームのフォルダにある RPG_RT.ldb）か。名前を変えたり動かしたりすると遊べなくなる</summary>
    public static bool IsRpgMakerData(string path) =>
        string.Equals(System.IO.Path.GetFileName(path), "RPG_RT.ldb", StringComparison.OrdinalIgnoreCase);

    /// <summary>Quake のデータ（id1\pak0.pak など）か。コアはフォルダの名前とファイルの名前で探す</summary>
    public static bool IsQuakeData(string path) => path.EndsWith(".pak", StringComparison.OrdinalIgnoreCase);

    /// <summary>Wii U のプログラム（code\*.rpx）か。隣の content・meta フォルダと一緒に使う</summary>
    public static bool IsWiiUProgram(string path) => path.EndsWith(".rpx", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// 同じフォルダにあるほかのファイルと一緒でないと遊べないファイルか（RPGツクール・Quake・ScummVM・Wii U の rpx・PS3 のフォルダ）。
    /// 圧縮したり、「DATに無いファイル」として別のフォルダへ移したりしない
    /// </summary>
    public static bool IsBoundToFolder(string path) =>
        IsRpgMakerData(path) || IsQuakeData(path) || IsWiiUProgram(path) || Ps3Folder.IsMarker(path) || path.EndsWith(".scummvm", StringComparison.OrdinalIgnoreCase);

    /// <summary>DATに無いファイルの、一覧に出す名前</summary>
    public static string NameInList(string path)
    {
        var file = System.IO.Path.GetFileName(path);
        var dir = System.IO.Path.GetFileName(System.IO.Path.GetDirectoryName(path)) ?? "";
        // RPGツクールのゲームはフォルダごとに RPG_RT.ldb があるので、フォルダの名前を出す
        if (IsRpgMakerData(path)) return dir.Length > 0 ? dir : file;
        if (Ps3Folder.IsMarker(path)) return Ps3Folder.Name(path);
        // Quake はどのゲームも pak0.pak なので、フォルダの名前（id1・hipnotic など）も出す
        return IsQuakeData(path) && dir.Length > 0 ? dir + " - " + file : file;
    }

    public static List<GameItem> Match(List<DatEntry> dat, List<RomFile> roms, SystemConfig sys)
    {
        // アーケード（ファイル名を変えない機種）は、ZIPの名前とDATのセット名で照合する
        if (sys.DisplayRenameOnly && dat.Any(d => d.SetName.Length > 0)) return ArcadeMatcher.Match(dat, roms, sys);

        var byCrc = new Dictionary<uint, DatEntry>();
        foreach (var d in dat.Where(d => d.Crc.HasValue))
            byCrc.TryAdd(d.Crc!.Value, d);

        var items = new List<GameItem>();
        var matchedTitles = new HashSet<string>(StringComparer.Ordinal);
        var takenTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 複数のファイルで1本になるゲーム：.cue などと、その中で使っているトラック（.bin など）が両方あるときは、
        // 1つのゲームとして .cue の行だけを出す（トラックの名前を変えたり動かしたりすると、読み込めなくなる）
        var sheets = SheetFiles.For(roms.Select(r => r.Path));
        var romByPath = new Dictionary<string, RomFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in roms) romByPath.TryAdd(r.Path, r);
        bool IsHiddenTrack(RomFile r) => sheets.SheetsOf(r.Path).Any(s => !SheetFiles.IsPlaylist(s) && romByPath.ContainsKey(s))
            // .ccd と .cue が同じ .img を使うときは、名前を変えられる .cue のほうを出す
            || IsCcd(r.Path) && sheets.PartsOf(r.Path).SelectMany(sheets.SheetsOf).Any(s => !IsCcd(s) && !SheetFiles.IsPlaylist(s) && romByPath.ContainsKey(s));
        static bool IsCcd(string path) => System.IO.Path.GetExtension(path).Equals(".ccd", StringComparison.OrdinalIgnoreCase);
        // .cue 自体が DAT と合わなくても（書き直してあることが多い）、中のトラックが合えばそのゲームとする
        DatEntry? FindWithTracks(RomFile r) => Find(r, byCrc, sys.HeaderMode)
            ?? (SheetFiles.IsPlaylist(r.Path) ? null : sheets.PartsOf(r.Path)
                .Select(p => romByPath.TryGetValue(p, out var part) ? Find(part, byCrc, sys.HeaderMode) : null)
                .FirstOrDefault(d => d != null));
        // 移動先のフォルダが ROM フォルダの中にあるとき、移したもののほうを重複とみなす（本物と入れ替わらないように）
        bool IsMovedAway(RomFile r) => IsInUnknownFolder(sys, r.Path);

        // 既に正しい名前になっているファイルを先に確定させ、重複判定で優先する
        var ordered = roms
            .Where(r => !IsHiddenTrack(r))
            .Select(r => (rom: r, dat: FindWithTracks(r)))
            .OrderBy(x => IsMovedAway(x.rom) ? 1 : 0)
            .ThenBy(x => x.dat != null && IsAlreadyNamed(x.rom, x.dat) ? 0 : 1)
            // 組のファイルが DAT の同じゲームに合うときは、シートのほうをそのゲームとする
            .ThenBy(x => sheets.PartsOf(x.rom.Path).Count > 0 ? 0 : 1)
            .ThenBy(x => x.rom.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        // 付けたい名前を、一覧のほかの ROM が使っているもの（行の番号と、その名前のパス）
        var blocked = new Dictionary<int, string>();

        foreach (var (rom, d) in ordered)
        {
            // .m3u の中のディスクや、一覧に出ない .cue が使っているファイルは、名前を変えない。
            // .ccd は同じ名前の .img を使うので、.ccd だけの名前も変えられない
            var usedBy = sheets.SheetsOf(rom.Path).FirstOrDefault()
                ?? (IsCcd(rom.Path) ? sheets.PartsOf(rom.Path).FirstOrDefault() : null);
            if (usedBy != null) usedBy = System.IO.Path.GetFileName(usedBy);
            bool keep = sheets.PartsOf(rom.Path).Count > 0;
            if (d == null)
            {
                items.Add(new GameItem(MatchStatus.NotInDat, NameInList(rom.Path), null, rom, "", usedBy, keep));
                continue;
            }

            var dir = System.IO.Path.GetDirectoryName(rom.Path) ?? "";
            var target = SafeFileName(d.Title) + System.IO.Path.GetExtension(rom.Path);
            var targetFull = System.IO.Path.Combine(dir, target);
            bool firstForTitle = matchedTitles.Add(d.Title);

            if (sys.DisplayRenameOnly)
            {
                items.Add(new GameItem(MatchStatus.Match, d.Title, d, rom, target, usedBy, keep));
            }
            else if (IsAlreadyNamed(rom, d))
            {
                takenTargets.Add(targetFull);
                items.Add(new GameItem(firstForTitle ? MatchStatus.Match : MatchStatus.Duplicate, d.Title, d, rom, target, usedBy, keep));
            }
            else if (!firstForTitle || takenTargets.Contains(targetFull))
            {
                items.Add(new GameItem(MatchStatus.Duplicate, d.Title, d, rom, target, usedBy, keep));
            }
            else if (File.Exists(targetFull) && !SamePath(targetFull, rom.Path))
            {
                takenTargets.Add(targetFull);
                blocked[items.Count] = targetFull;
                items.Add(new GameItem(MatchStatus.Duplicate, d.Title, d, rom, target, usedBy, keep));
            }
            else
            {
                takenTargets.Add(targetFull);
                items.Add(new GameItem(MatchStatus.NameDiff, d.Title, d, rom, target, usedBy, keep));
            }
        }

        AllowWhenVacated(items, blocked);

        // DATにあるが手元に無いタイトル（タイトル単位で1行）
        foreach (var d in dat.GroupBy(d => d.Title).Select(g => g.First()))
        {
            if (!matchedTitles.Contains(d.Title))
                items.Add(new GameItem(MatchStatus.Missing, d.Title, d, null, ""));
        }

        // DATの収録順（なければタイトル順）に並べ、DATに無いファイルは最後
        var order = new Dictionary<string, int>();
        for (int i = 0; i < dat.Count; i++) order.TryAdd(dat[i].Title, i);
        return items
            .OrderBy(i => i.Status == MatchStatus.NotInDat ? 1 : 0)
            .ThenBy(i => i.Dat != null && order.TryGetValue(i.Dat.Title, out var o) ? o : int.MaxValue)
            .ThenBy(i => i.Title, StringComparer.CurrentCulture)
            .ToList();
    }

    /// <summary>
    /// 付けたい名前をほかの ROM が使っていても、その ROM も別の名前に変わるなら、リネームできる。
    /// 2本の名前が互いに入れ替わっているとき（輪になっているとき）も同じ。動かす順番は Renamer が決める
    /// </summary>
    private static void AllowWhenVacated(List<GameItem> items, Dictionary<int, string> blocked)
    {
        if (blocked.Count == 0) return;
        var byPath = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < items.Count; i++)
            if (items[i].Rom != null) byPath.TryAdd(System.IO.Path.GetFullPath(items[i].Rom!.Path), i);

        bool WillMove(int start)
        {
            var seen = new HashSet<int>();
            for (int i = start; ;)
            {
                // 輪になって戻ってきたら、全部が入れ替わる
                if (!seen.Add(i)) return true;
                if (items[i].UsedBy != null) return false;
                if (!blocked.TryGetValue(i, out var target)) return items[i].CanRename;
                if (!byPath.TryGetValue(System.IO.Path.GetFullPath(target), out i)) return false;
            }
        }
        foreach (var i in blocked.Keys.Where(WillMove).ToList())
        {
            var x = items[i];
            items[i] = new GameItem(MatchStatus.NameDiff, x.Title, x.Dat, x.Rom, x.TargetFileName, x.UsedBy, x.KeepInPlace);
        }
    }

    /// <summary>
    /// 「DATに無いファイル」の移動先が ROM フォルダの中にあり、もうそこへ移してあるファイルか。
    /// （ROM フォルダのほうが移動先の中にあるときは、まだ移していないので false）
    /// </summary>
    public static bool IsInUnknownFolder(SystemConfig sys, string path) =>
        !string.IsNullOrWhiteSpace(sys.UnknownFolder) && Storage.IsInside(sys.UnknownFolder, path)
        && sys.RomFolders.Any(f => Storage.IsInside(f, sys.UnknownFolder));

    private static DatEntry? Find(RomFile rom, Dictionary<uint, DatEntry> byCrc, string headerMode)
    {
        switch (headerMode)
        {
            case "Include":
                return byCrc.GetValueOrDefault(rom.Crc);
            case "Exclude":
                return byCrc.GetValueOrDefault(rom.CrcNoHeader ?? rom.Crc);
            default:
                if (byCrc.TryGetValue(rom.Crc, out var a)) return a;
                if (rom.CrcNoHeader.HasValue && byCrc.TryGetValue(rom.CrcNoHeader.Value, out var b)) return b;
                return null;
        }
    }

    private static bool IsAlreadyNamed(RomFile rom, DatEntry d) =>
        string.Equals(System.IO.Path.GetFileNameWithoutExtension(rom.Path), SafeFileName(d.Title), StringComparison.Ordinal);

    private static bool SamePath(string a, string b) =>
        string.Equals(System.IO.Path.GetFullPath(a), System.IO.Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    /// <summary>Windowsで使えない文字を全角に置き換える</summary>
    public static string SafeFileName(string title)
    {
        var sb = new System.Text.StringBuilder(title.Length);
        foreach (var ch in title)
        {
            sb.Append(ch switch
            {
                '\\' => '＼',
                '/' => '／',
                ':' => '：',
                '*' => '＊',
                '?' => '？',
                '"' => '”',
                '<' => '＜',
                '>' => '＞',
                '|' => '｜',
                _ when ch < 0x20 => ' ',
                _ => ch
            });
        }
        var s = sb.ToString().Trim().TrimEnd('.');
        return s.Length == 0 ? "_" : s;
    }
}
