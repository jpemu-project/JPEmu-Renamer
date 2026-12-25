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
    [NotifyPropertyChangedFor(nameof(CountText), nameof(IsComplete))]
    private int ownedCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText), nameof(IsComplete))]
    private int missingCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText), nameof(IsComplete))]
    private bool counted;

    /// <summary>まだDATの名前に直していない（リネームできる）本数</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsComplete))]
    private int renameCount;

    public string CountText => Counted ? Loc.F("OwnedMissing", OwnedCount, MissingCount) : "";

    /// <summary>未所有も未リネームも0本（1本以上持っている）＝コンプリート。左の一覧で王冠を出す</summary>
    public bool IsComplete => Counted && MissingCount == 0 && RenameCount == 0 && OwnedCount > 0;

    /// <summary>照合の結果から、一覧に出す本数を入れる</summary>
    public void SetCounts(IReadOnlyCollection<GameItem> list)
    {
        // 王冠が一瞬だけ出ることがないように、未リネームの本数を先に入れる
        RenameCount = list.Count(i => i.CanRename);
        (OwnedCount, MissingCount) = Count(list);
        Counted = true;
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
    }

    /// <summary>テーマが変わったので、水玉の色を替える</summary>
    public void RefreshIcon() => OnPropertyChanged(nameof(Icon));

    public void RefreshTexts() => OnPropertyChanged(nameof(CountText));
}
