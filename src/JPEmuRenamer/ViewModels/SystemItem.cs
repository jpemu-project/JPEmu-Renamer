// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;
using JPEmuRenamer.Ui;

namespace JPEmuRenamer.ViewModels;

/// <summary>左の機種一覧の1行</summary>
public partial class SystemItem : ObservableObject
{
    public SystemItem(SystemConfig config)
    {
        Config = config;
    }

    public SystemConfig Config { get; private set; }

    public string Name => Config.Name;
    public ImageSource Icon => OrbIcon.For(Config);
    public ImageSource? CustomIcon => BrushUtil.LoadImage(Config.CustomIconPath);
    public bool HasCustomIcon => CustomIcon != null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText), nameof(CountOwned), nameof(CountMissing), nameof(IsComplete))]
    private int ownedCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText), nameof(CountOwned), nameof(CountMissing), nameof(IsComplete))]
    private int missingCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText), nameof(CountOwned), nameof(CountMissing), nameof(IsComplete))]
    private bool counted;

    /// <summary>まだDATの名前に直していない（リネームできる）本数</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsComplete))]
    private int renameCount;

    /// <summary>DATを登録しているか。登録していない機種は、所有しているかを決められないので本数を出さない</summary>
    public bool HasDat => !string.IsNullOrWhiteSpace(Config.DatPath);

    /// <summary>今の本数が、DATと照合して数えたものか（DATを登録した直後に、登録する前の「0本」を出さないため）</summary>
    private bool countedWithDat;

    public string CountText => Counted && HasDat && countedWithDat ? Loc.F("OwnedMissing", OwnedCount, MissingCount) : "";

    /// <summary>未所有も未リネームも0本（1本以上持っている）＝コンプリート。左の一覧で王冠を出す</summary>
    public bool IsComplete => Counted && MissingCount == 0 && RenameCount == 0 && OwnedCount > 0;

    /// <summary>照合の結果から、一覧に出す本数を入れる</summary>
    /// <param name="datPath">照合に使ったDAT。読んでいる間に登録が変わっていたら、古い結果なので使わない</param>
    public void SetCounts(IReadOnlyCollection<GameItem> list, string? datPath = null)
    {
        if (datPath != null && datPath != Config.DatPath) return;
        countedWithDat = HasDat;
        // 王冠が一瞬だけ出ることがないように、未リネームの本数を先に入れる
        RenameCount = list.Count(i => i.CanRename);
        (OwnedCount, MissingCount) = Count(list);
        Counted = true;
        RefreshTexts();
    }

    /// <summary>所有（DATにあるゲームの数）と未所有の本数</summary>
    public static (int owned, int missing) Count(IReadOnlyCollection<GameItem> list) =>
        (list.Where(i => i.IsOwned && i.Dat != null).Select(i => i.Dat!.Title).Distinct().Count(),
         list.Count(i => i.Status == MatchStatus.Missing));

    public void Update(SystemConfig config)
    {
        Config = config;
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Icon));
        OnPropertyChanged(nameof(CustomIcon));
        OnPropertyChanged(nameof(HasCustomIcon));
        OnPropertyChanged(nameof(HasDat));
        RefreshTexts();
    }

    /// <summary>テーマが変わったので、水玉の色を替える</summary>
    public void RefreshIcon() => OnPropertyChanged(nameof(Icon));

    public void RefreshTexts()
    {
        OnPropertyChanged(nameof(CountText));
        OnPropertyChanged(nameof(CountOwned));
        OnPropertyChanged(nameof(CountMissing));
    }

    /// <summary>本数を「所有 ○本 ／」と「未所有 ○本」に分けたもの。幅が足りないとき、言葉の途中ではなくこの間で折り返す</summary>
    public string CountOwned => CountText[..CountSplit].TrimEnd();
    public string CountMissing => CountText[CountSplit..].TrimStart();
    private int CountSplit => CountText.IndexOfAny(new[] { '／', '/' }) + 1;
}
