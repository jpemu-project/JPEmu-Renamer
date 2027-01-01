// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using CommunityToolkit.Mvvm.ComponentModel;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Models;

public enum MatchStatus
{
    /// <summary>CRC一致・名前も同じ</summary>
    Match,
    /// <summary>CRC一致・名前が違う（リネーム候補）</summary>
    NameDiff,
    /// <summary>同じタイトルのファイルが既にある</summary>
    Duplicate,
    /// <summary>DATに無い</summary>
    NotInDat,
    /// <summary>DATにあるが手元に無い</summary>
    Missing
}

/// <summary>一覧の1行</summary>
public partial class GameItem : ObservableObject
{
    /// <summary>DATに無いファイル（ファイル名をそのまま表示する行）で、拡張子を表示しない</summary>
    public static bool HideExtensions { get; set; }
    /// <summary>タイトルの前に発売地域の国旗を出す</summary>
    public static bool ShowFlags { get; set; } = true;

    private readonly string title;

    /// <param name="usedBy">このファイルを使っているシート（.m3u など）。あれば名前を変えない</param>
    /// <param name="keepInPlace">ほかのファイルと組なので、別のフォルダへ移したり圧縮したりしない</param>
    public GameItem(MatchStatus status, string title, DatEntry? dat, RomFile? rom, string targetFileName, string? usedBy = null, bool keepInPlace = false)
    {
        UsedBy = usedBy;
        KeepInPlace = keepInPlace || usedBy != null;
        Status = status;
        this.title = title;
        Dat = dat;
        Rom = rom;
        TargetFileName = targetFileName;
        isChecked = CanRename;
    }

    public string? UsedBy { get; }
    public bool KeepInPlace { get; }

    public MatchStatus Status { get; }
    /// <summary>表示名（照合済みはDATの名前、未照合はファイル名）</summary>
    public string Title => HideExtensions && Status == MatchStatus.NotInDat ? System.IO.Path.GetFileNameWithoutExtension(title) : title;
    /// <summary>
    /// タイトル一覧に出す名前。「拡張子を表示しない」をオフにしているときは、
    /// 照合済みのゲームにも手元のファイルの拡張子（.zip など）を付ける
    /// </summary>
    public string ListTitle => !HideExtensions && Rom != null && Status != MatchStatus.NotInDat
        ? title + System.IO.Path.GetExtension(Rom.Path)
        : Title;
    public DatEntry? Dat { get; }
    public RomFile? Rom { get; }
    /// <summary>リネーム後のファイル名</summary>
    public string TargetFileName { get; }

    [ObservableProperty]
    private bool isChecked;

    /// <summary>評価の星の数（0＝なし、1〜3）。data\ratings.json に CRC ごとに保存する</summary>
    [ObservableProperty]
    private int rating;

    /// <summary>評価を保存するときのキー（CRC32。リネームしても変わらない）。CRC が分からない行は空で、評価を付けられない</summary>
    public string RatingKey => CrcText;
    public bool CanRate => RatingKey.Length > 0;

    public bool IsOwned => Rom != null;
    public bool CanRename => Status == MatchStatus.NameDiff && UsedBy == null;

    public string Publisher => Dat?.Publisher ?? "";
    public string Genre => Dat?.Genre ?? "";
    public string ReleaseDate => Dat?.ReleaseDate ?? "";
    public string Price => Dat?.Price ?? "";
    public string Comment => Dat?.Comment ?? "";
    /// <summary>発売地域の国旗（DATに地域が無いときや、表示しない設定のときは null）</summary>
    public System.Windows.Media.ImageSource? FlagImage => ShowFlags ? Ui.FlagFactory.Get(Dat?.Location) : null;
    public string CurrentFileName => Rom != null ? System.IO.Path.GetFileName(Rom.Path) : "";
    public string CrcText => Rom != null ? Rom.Crc.ToString("X8") : (Dat?.Crc?.ToString("X8") ?? "");
    public long SizeBytes => Rom == null ? 0 : Rom.RomSize > 0 ? Rom.RomSize : Rom.Size;
    public string SizeText => Rom != null ? FormatSize(SizeBytes) : "";
    public string FormatText => Rom != null ? System.IO.Path.GetExtension(Rom.Path).TrimStart('.').ToUpperInvariant() : "";
    public string TargetText => Status switch
    {
        MatchStatus.NameDiff => UsedBy == null ? TargetFileName : Loc.F("KeptForSheet", UsedBy),
        MatchStatus.Match => Loc.T("NoChange"),
        MatchStatus.Duplicate => TargetFileName + " " + Loc.T("AlreadyExists"),
        // 手元に無いタイトルは、どのタイトルかが分かるようにDATの名前を出す
        MatchStatus.Missing => title,
        _ => "―"
    };

    public string StatusText => Status switch
    {
        MatchStatus.Match => Loc.T("StMatch"),
        MatchStatus.NameDiff => Loc.T("StNameDiff"),
        MatchStatus.Duplicate => Loc.T("StDuplicate"),
        MatchStatus.NotInDat => Loc.T("StNotInDat"),
        _ => Loc.T("StMissing")
    };

    /// <summary>状態バッジの種類（XAMLのトリガーで色分け）</summary>
    public string StatusKey => Status.ToString();

    private static string FormatSize(long bytes)
    {
        if (bytes >= 1024L * 1024 * 1024) return (bytes / 1024d / 1024 / 1024).ToString("0.0") + "GB";
        if (bytes >= 1024L * 1024) return (bytes / 1024d / 1024).ToString("0.0") + "MB";
        return Math.Max(1, bytes / 1024) + "KB";
    }
}
