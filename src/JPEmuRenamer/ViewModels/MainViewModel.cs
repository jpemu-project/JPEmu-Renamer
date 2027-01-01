// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly AppSettings settings;
    private CancellationTokenSource? loadCts;

    // 画面側（MainWindow）が受け持つダイアログ
    public Func<string, bool>? Confirm { get; set; }
    public Action<string>? Info { get; set; }
    public Func<SystemConfig?, (SystemConfig? config, bool deleted)>? EditSystemDialog { get; set; }
    public Action? OpenAppSettingsDialog { get; set; }
    /// <summary>内蔵コアのプレイ画面を開く（既に開いていれば false）</summary>
    public Func<PlayContext, SessionRequest, bool>? OpenPlayWindow { get; set; }
    public Action<PlayContext, string>? OpenPlaySettingsDialog { get; set; }
    public Action<SystemConfig, List<GameItem>>? OpenSnapshotBatch { get; set; }

    public MainViewModel(AppSettings settings)
    {
        this.settings = settings;
        Loc.Instance.Language = settings.Language;
        uiScale = Math.Clamp(settings.UiScale, 0.75, 2.0);
        fontSize = Math.Clamp(settings.FontSize, 11, 28);
        filter = settings.ListFilter is "Owned" or "Missing" ? settings.ListFilter : "All";
        previewDisplay = settings.Preview.Display is "Boxart" or "Title" or "Snap" ? settings.Preview.Display : "Preview";
        // 並び替えを選んでいなければ、あいうえお順にする
        sort = SortOptions.Any(o => o.key == settings.ListSort) ? settings.ListSort : "Kana";
        GameItem.HideExtensions = settings.HideExtensions;
        GameItem.ShowFlags = settings.ShowFlags;
        statusText = Loc.T("Ready");
        // BIOSを入れる場所が分かるように、BIOSフォルダを先に作っておく
        if (string.IsNullOrWhiteSpace(settings.BiosDir)) Storage.MoveOldBiosDir();
        BiosCatalog.EnsureDir(BiosCatalog.DirOf(settings));

        // 移動先を決めていない機種には、ほかの機種と同じ移動先を一度だけ当てはめる
        // （まだどの機種にも移動先が無ければ、決めた後の起動で行う）
        if (!settings.MoveDefaultsApplied && settings.Systems.Any(s => s.MoveUnknown && !string.IsNullOrWhiteSpace(s.UnknownFolder)))
        {
            foreach (var s in settings.Systems) ApplyDefaultMove(s);
            settings.MoveDefaultsApplied = true;
            Storage.SaveSettings(settings);
        }
        // クイックセーブ・ロードの初期キーを、F2・F4 から Alt+F2・Alt+F3 に替える（自分で変えたキーはそのまま）
        if (!settings.QuickKeysMigrated)
        {
            bool changed = settings.Play.Input?.MigrateQuickKeys() == true;
            foreach (var s in settings.Systems) changed |= s.Play.Input?.MigrateQuickKeys() == true;
            settings.QuickKeysMigrated = true;
            if (changed) Storage.SaveSettings(settings);
        }
        // メニューのパッドの割り当てを、Xbox（Guide）ボタンから Back＋Start の同時押しに替える
        if (!settings.MenuButtonMigrated)
        {
            bool changed = settings.Play.Input?.MigrateMenuButton() == true;
            foreach (var s in settings.Systems) changed |= s.Play.Input?.MigrateMenuButton() == true;
            settings.MenuButtonMigrated = true;
            if (changed) Storage.SaveSettings(settings);
        }
        foreach (var s in settings.Systems) Systems.Add(new SystemItem(s));
        Systems.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasNoSystems));
        itemsView = CollectionViewSource.GetDefaultView(items);

        Ui.ThemeManager.Changed += () =>
        {
            foreach (var s in Systems) s.RefreshIcon();
        };
        Ui.FontManager.Changed += TextWidthChanged;
        Loc.Instance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(Loc.Language)) return;
            foreach (var s in Systems) s.RefreshTexts();
            OnPropertyChanged(nameof(SelectedCountText));
            OnPropertyChanged(nameof(LaunchButtonText));
            OnPropertyChanged(nameof(SortButtonText));
            OnPropertyChanged(nameof(SortTip));
            TextWidthChanged();
            _ = ReloadAsync();
        };
    }

    public AppSettings Settings => settings;
    public ObservableCollection<SystemItem> Systems { get; } = new();

    /// <summary>機種が1つも無い（最初の起動時など）</summary>
    public bool HasNoSystems => Systems.Count == 0;

    [ObservableProperty]
    private ObservableCollection<GameItem> items = new();

    [ObservableProperty]
    private ICollectionView itemsView;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LaunchButtonText))]
    private SystemItem? selectedSystem;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyPropertyChangedFor(nameof(CheatMenuReason))]
    [NotifyCanExecuteChangedFor(nameof(OpenCheatsCommand))]
    private GameItem? selectedItem;

    [ObservableProperty]
    private string searchText = "";

    [ObservableProperty]
    private string filter;

    /// <summary>一覧の幅（画面から知らせる）。狭いときはメーカーの列を隠して、題名を広く見せる（メーカーは右の詳しい情報にも出ている）</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowPublisherColumn))]
    [NotifyPropertyChangedFor(nameof(PublisherColumnWidth))]
    [NotifyPropertyChangedFor(nameof(PublisherColumnMinWidth))]
    [NotifyPropertyChangedFor(nameof(ListStatusColumnWidth))]
    [NotifyPropertyChangedFor(nameof(SortButtonText))]
    private double listWidth;

    /// <summary>この幅より狭い一覧では、メーカーの列を隠す</summary>
    public const double NarrowListWidth = 720;
    /// <summary>メーカーの列を出すか。「表示」で選んでいればそのとおり、選んでいなければ一覧の幅で決める</summary>
    public bool ShowPublisherColumn
    {
        get => HasRoomForPublisher && (settings.ShowPublisher ?? (ListWidth <= 0 || ListWidth >= NarrowListWidth));
        set { settings.ShowPublisher = value; ColumnsChanged(); }
    }
    /// <summary>メーカーの列（最低 96）を出しても、タイトルに 160 以上残るか。残らないときは、選んでいても出さない（タイトルが消えてしまう）</summary>
    public bool HasRoomForPublisher =>
        ListWidth <= 0 || ListWidth - 70 - RatingColumnWidth.Value - ListStatusColumnWidth.Value - 96 >= 160;

    public bool ShowRatingColumn
    {
        get => settings.ShowRating;
        set { settings.ShowRating = value; ColumnsChanged(); }
    }
    public bool ShowStatusColumn
    {
        get => settings.ShowStatus;
        set { settings.ShowStatus = value; ColumnsChanged(); }
    }

    private void ColumnsChanged()
    {
        Save();
        NotifyColumns();
    }

    /// <summary>フォントや言語が変わった：文字の幅から決めている列の幅と、メーカーを出せるかを計算し直す</summary>
    private void TextWidthChanged()
    {
        OnPropertyChanged(nameof(StatusColumnWidth));
        NotifyColumns();
    }

    private void NotifyColumns()
    {
        foreach (var name in new[] { nameof(ShowPublisherColumn), nameof(PublisherColumnWidth), nameof(PublisherColumnMinWidth),
                     nameof(ShowRatingColumn), nameof(RatingColumnWidth), nameof(ShowStatusColumn), nameof(ListStatusColumnWidth) })
            OnPropertyChanged(name);
    }

    public System.Windows.GridLength RatingColumnWidth => new(ShowRatingColumn ? 84 : 0);
    /// <summary>「プレイ」の一覧の状態の列（隠しているときは 0。「リネーム」の表は StatusColumnWidth のまま）</summary>
    public System.Windows.GridLength ListStatusColumnWidth =>
        new(ShowStatusColumn ? StatusWidthFor(ListWidth, RatingColumnWidth.Value, StatusColumnWidth.Value) : 0);
    /// <summary>
    /// 状態の列の幅。一覧が狭くて題名に 92（文字の分は 80）残らないときは、88 まで狭める（入らない言葉は札の中で縮める）。
    /// 70 は、行の余白と左端の印の分
    /// </summary>
    public static double StatusWidthFor(double list, double rating, double wanted) =>
        list <= 0 ? wanted : Math.Min(wanted, Math.Max(88, Math.Floor(list - 70 - rating - 92)));
    public System.Windows.GridLength PublisherColumnWidth => ShowPublisherColumn ? new(0.3, System.Windows.GridUnitType.Star) : new(0);
    public double PublisherColumnMinWidth => ShowPublisherColumn ? 96 : 0;

    /// <summary>
    /// 遊ぶ画面の一覧の「状態」の列の幅。言語によって状態の言葉の長さが違うので、いちばん長い言葉が収まる幅にする（最低 88）
    /// </summary>
    public System.Windows.GridLength StatusColumnWidth
    {
        get
        {
            double widest = 0;
            try
            {
                var face = new System.Windows.Media.Typeface(Ui.FontManager.Current, System.Windows.FontStyles.Normal,
                    System.Windows.FontWeights.Normal, System.Windows.FontStretches.Normal);
                foreach (var key in new[] { "StMatch", "StNameDiff", "StDuplicate", "StNotInDat", "StMissing" })
                {
                    var ft = new System.Windows.Media.FormattedText(Loc.T(key), System.Globalization.CultureInfo.CurrentUICulture,
                        System.Windows.FlowDirection.LeftToRight, face, 12, System.Windows.Media.Brushes.Black, 1.0);
                    widest = Math.Max(widest, ft.WidthIncludingTrailingWhitespace);
                }
            }
            catch { }
            // バッジの左右の余白（10 ずつ）と、列の間のすき間
            return new System.Windows.GridLength(Math.Max(88, Math.Ceiling(widest + 28)));
        }
    }

    /// <summary>TV に出すもの（Preview / Boxart / Title / Snap）。設定への保存はプレビューの側で行う</summary>
    [ObservableProperty]
    private string previewDisplay = "Preview";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPlayMode))]
    private bool isManageMode;

    /// <summary>「遊ぶ」側のラジオボタン用（IsManageMode の反対）</summary>
    public bool IsPlayMode
    {
        get => !IsManageMode;
        set => IsManageMode = !value;
    }

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private bool needsSetup;

    [ObservableProperty]
    private string statusText;

    [ObservableProperty]
    private double uiScale;

    [ObservableProperty]
    private double fontSize;

    [ObservableProperty]
    private int ownedCount;

    [ObservableProperty]
    private int missingCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedCountText))]
    private int selectedCount;

    public bool HasSelection => SelectedItem != null;
    public string SelectedCountText => Loc.F("SelectedCount", SelectedCount);
    public string LaunchButtonText =>
        SelectedSystem != null && UsesExternal(SelectedSystem.Config) ? Loc.T("LaunchExternal") : Loc.T("LaunchCore");

    /// <summary>既定の起動方法が外部exeか（exeが未設定なら内蔵コア）</summary>
    private static bool UsesExternal(SystemConfig sys) =>
        sys.LaunchMode == "External" && !string.IsNullOrWhiteSpace(sys.EmulatorPath);

    // ---------- 初期化・読み込み ----------

    public void Start()
    {
        var first = Systems.FirstOrDefault(s => s.Config.Id == settings.LastSystemId) ?? Systems.FirstOrDefault();
        SelectedSystem = first;
        _ = CountOtherSystemsAsync();
    }

    /// <summary>同じ機種のスキャンとキャッシュ保存が重ならないようにする</summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, object> scanLocks = new();
    private static object ScanLock(string id) => scanLocks.GetOrAdd(id, _ => new object());

    /// <summary>起動時に、選んでいない機種も所有／未所有の数を数えて左の一覧に出す</summary>
    private async Task CountOtherSystemsAsync()
    {
        foreach (var item in Systems.ToList())
        {
            if (item.Counted || item == SelectedSystem) continue;
            await CountAsync(item);
        }
    }

    /// <summary>
    /// リネームや取り消しをした機種が、いま選んでいる機種と違うときに、その機種の本数を数え直す
    /// （選んでいる機種は読み直すが、ほかの機種の本数と王冠は、前のまま残ってしまうため）
    /// </summary>
    private async Task RecountAsync(string systemId)
    {
        var item = Systems.FirstOrDefault(s => s.Config.Id == systemId);
        if (item == null || item == SelectedSystem) return;
        item.Counted = false;
        await CountAsync(item);
    }

    /// <summary>選んでいない機種の、所有／未所有の数を裏で数える</summary>
    private async Task CountAsync(SystemItem item)
    {
        bool subfolders = settings.ScanSubfolders;
        var sys = item.Config.Clone();
        if (string.IsNullOrWhiteSpace(sys.DatPath) && sys.RomFolders.Count == 0) return;
        var progress = ScanProgress(item);
        try
        {
            var list = await Task.Run(() =>
            {
                var dat = string.IsNullOrWhiteSpace(sys.DatPath) ? new List<DatEntry>() : DatParser.Parse(sys.DatPath);
                List<RomFile> roms;
                lock (ScanLock(sys.Id))
                {
                    var cache = Storage.LoadCache(sys.Id);
                    var unavailable = new List<string>();
                    roms = RomScanner.Scan(sys, subfolders, cache, progress, CancellationToken.None, null, unavailable);
                    Storage.SaveCache(sys.Id, RomScanner.ForCache(roms, cache, unavailable));
                }
                var matched = Matcher.Match(dat, roms, sys);
                // あいうえお順の読みを、画面に出す前に裏で求めておく
                JapaneseReading.Prefetch(matched.Select(i => i.Title));
                return matched;
            });
            // 数えている間にその機種を開いた場合は、そちらの結果を使う
            if (item.Counted) return;
            item.SetCounts(list, sys.DatPath);
        }
        catch { /* DATが読めないなどは、その機種を開いたときに表示する */ }
    }

    /// <summary>
    /// 読み込みの進み具合を下の欄に出す。その機種を選んで読み込みを待っている間だけ出すので、
    /// 裏で続いている読み込み（起動時の数え・切り替える前の読み込み）の進み具合も、その機種を選べば見える。
    /// </summary>
    private IProgress<(int done, int total)> ScanProgress(SystemItem item) =>
        new Progress<(int done, int total)>(p =>
        {
            if (SelectedSystem == item && IsBusy) StatusText = Loc.F("Scanning", p.done, p.total);
        });

    partial void OnSelectedSystemChanged(SystemItem? value)
    {
        if (value == null) return;
        // 前の機種で選んでいたゲームを外す（読み込みが終わるまでの間にそのデモが流れないように）
        SelectedItem = null;
        settings.LastSystemId = value.Config.Id;
        Save();
        OnPropertyChanged(nameof(MoveUnknown));
        OnPropertyChanged(nameof(UnknownFolder));
        _ = LoadAsync(value);
    }

    public Task ReloadAsync() => SelectedSystem != null ? LoadAsync(SelectedSystem) : Task.CompletedTask;

    private async Task LoadAsync(SystemItem sysItem)
    {
        loadCts?.Cancel();
        var cts = new CancellationTokenSource();
        loadCts = cts;
        var ct = cts.Token;

        var sys = sysItem.Config.Clone();
        bool subfolders = settings.ScanSubfolders;
        NeedsSetup = string.IsNullOrWhiteSpace(sys.DatPath) && sys.RomFolders.Count == 0;
        if (NeedsSetup)
        {
            // 前の機種の読み込みは、切り替えたあとは戻さないので、ここで戻す
            SetLoading(false);
            SetItems(new List<GameItem>());
            sysItem.Counted = false; // DATもROMフォルダも外したとき、前の本数を残さない
            StatusText = Loc.T("Ready");
            return;
        }

        SetLoading(true);
        var progress = ScanProgress(sysItem);

        try
        {
            string? datError = null;
            var unreadable = new List<string>();
            var list = await Task.Run(() =>
            {
                var dat = new List<DatEntry>();
                if (!string.IsNullOrWhiteSpace(sys.DatPath))
                {
                    try { dat = DatParser.Parse(sys.DatPath); }
                    catch (Exception ex) { datError = Loc.Error(ex); }
                }
                List<RomFile> roms;
                lock (ScanLock(sys.Id))
                {
                    var cache = Storage.LoadCache(sys.Id);
                    // 別の機種に切り替えても読み込みは最後まで続け、キャッシュと左の一覧の本数を更新する
                    // （途中で捨てると、本数が空のままになり、次に開いたときに最初から読み直しになる）
                    var unavailable = new List<string>();
                    roms = RomScanner.Scan(sys, subfolders, cache, progress, CancellationToken.None, unreadable, unavailable);
                    Storage.SaveCache(sys.Id, RomScanner.ForCache(roms, cache, unavailable));
                }
                var matched = Matcher.Match(dat, roms, sys);
                // あいうえお順の読みを、画面に出す前に裏で求めておく
                JapaneseReading.Prefetch(matched.Select(i => i.Title));
                return matched;
            });

            if (ct.IsCancellationRequested)
            {
                // 切り替え後に終わった分は、一覧には出さず本数だけ更新する
                if (datError == null) sysItem.SetCounts(list, sys.DatPath);
                return;
            }
            SetItems(list, sys.Id);
            sysItem.SetCounts(list, sys.DatPath);

            StatusText = datError != null
                ? Loc.F("DatError", datError)
                : !sysItem.HasDat ? Loc.T("Ready") // DATが無いと所有を決められないので、本数は出さない
                : Loc.F("Loaded", sys.Name, OwnedCount, list.Count(i => i.CanRename), MissingCount);
            // 壊れた・パスワード付きなどで読めなかった圧縮ファイルは一覧に出ないので、数だけ知らせる
            if (datError == null && unreadable.Count > 0)
                StatusText += "　" + Loc.F("ArchivesUnreadable", unreadable.Count, string.Join(" / ", unreadable.Take(3).Select(System.IO.Path.GetFileName)) + (unreadable.Count > 3 ? " …" : ""));
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            StatusText = Loc.Error(ex);
        }
        finally
        {
            if (loadCts == cts) SetLoading(false);
        }
    }

    // 読み込みと、リネームなどの作業は重なることがある（作業の途中で機種を切り替えたとき）。
    // 片方が終わっただけで「作業中」を外すと、作業の途中でもう一度リネームできてしまうので、別々に数える
    private bool loading;
    private int working;

    private void SetLoading(bool on)
    {
        loading = on;
        IsBusy = loading || working > 0;
    }

    private void SetWorking(bool on)
    {
        working += on ? 1 : -1;
        IsBusy = loading || working > 0;
    }

    /// <summary>今の一覧がどの機種のものか（同じ機種の読み直しのときだけ選択を引き継ぐ）</summary>
    private string? listSystemId;

    private void SetItems(List<GameItem> list, string? systemId = null)
    {
        // 同じ機種の読み直し（リネーム後など）なら、選んでいたゲームを選び直す
        var prev = systemId != null && systemId == listSystemId ? SelectedItem : null;
        listSystemId = systemId;
        foreach (var old in Items) old.PropertyChanged -= OnItemPropertyChanged;
        ApplyRatings(list);
        foreach (var it in list) it.PropertyChanged += OnItemPropertyChanged;

        Items = new ObservableCollection<GameItem>(list);
        var view = CollectionViewSource.GetDefaultView(Items);
        view.Filter = FilterItem;
        ItemsView = view;
        ApplySort();

        (OwnedCount, MissingCount) = SystemItem.Count(list);
        // 起動直後や機種を切り替えたときは何も選ばない（選んでいないゲームの自動プレビューが始まらないように）
        SelectedItem = prev == null ? null
            : list.FirstOrDefault(i => FilterItem(i) && i.Title == prev.Title &&
                                       string.Equals(i.Rom?.Path, prev.Rom?.Path, StringComparison.OrdinalIgnoreCase))
              ?? list.FirstOrDefault(i => FilterItem(i) && i.Title == prev.Title);
        UpdateSelectedCount();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(GameItem.IsChecked)) UpdateSelectedCount();
    }

    // ---------- 評価（星 1〜3） ----------

    /// <summary>ゲームの評価（キーは CRC）。初めて使うときに読み込む</summary>
    private Dictionary<string, int>? ratings;

    /// <summary>評価を読み込んであるか（無ければ読む）。ほかのソフトが使っていて読めないときは false（次の機会に読み直す）</summary>
    private bool TryLoadRatings()
    {
        if (ratings != null) return true;
        try { ratings = Storage.LoadRatings(); }
        catch (Storage.FileUnavailableException) { return false; }
        // 読めなかった間に出した行にも入れる
        foreach (var it in Items) ApplyRating(it);
        return true;
    }

    private void ApplyRating(GameItem it) =>
        it.Rating = ratings != null && it.CanRate && ratings.TryGetValue(it.RatingKey, out var n) ? n : 0;

    /// <summary>一覧の各行に、保存してある評価を入れる</summary>
    private void ApplyRatings(IEnumerable<GameItem> list)
    {
        TryLoadRatings();
        foreach (var it in list) ApplyRating(it);
    }

    /// <summary>評価を付ける（0 で消す）。同じ CRC の行（同じゲームの複製など）もそろえて、すぐ保存する</summary>
    public void SetRating(GameItem item, int stars)
    {
        if (!item.CanRate) return;
        // 前の評価を読めないまま保存すると、付けてあった評価が消えてしまう
        if (!TryLoadRatings())
        {
            StatusText = Loc.T("RatingsLocked");
            return;
        }
        stars = Math.Clamp(stars, 0, 3);
        if (stars == 0) ratings!.Remove(item.RatingKey);
        else ratings![item.RatingKey] = stars;
        foreach (var it in Items)
            if (it.CanRate && string.Equals(it.RatingKey, item.RatingKey, StringComparison.OrdinalIgnoreCase)) it.Rating = stars;
        try { Storage.SaveRatings(ratings); }
        catch (Exception ex) { StatusText = Loc.Error(ex); }
    }

    /// <summary>右クリックのメニューから評価を付ける（引数は星の数。"0" で消す）</summary>
    [RelayCommand]
    private void SetRatingFromMenu(string? stars)
    {
        if (SelectedItem != null && int.TryParse(stars, out var n)) SetRating(SelectedItem, n);
    }

    private void UpdateSelectedCount()
    {
        SelectedCount = Items.Count(i => i.IsChecked && i.CanRename);
        NotifySelection();
    }

    private bool FilterItem(object o)
    {
        if (o is not GameItem g) return false;
        if (Filter == "Owned" && !g.IsOwned) return false;
        if (Filter == "Missing" && g.IsOwned) return false;
        if (string.IsNullOrWhiteSpace(SearchText)) return true;
        return JapaneseReading.Matches(SearchText, g.Title, g.CurrentFileName);
    }

    // ---------- 並び替え ----------

    /// <summary>並び替えの選択肢（キー、文言のキー）</summary>
    public static readonly (string key, string label)[] SortOptions =
    {
        ("DateOld", "SortDateOld"), ("DateNew", "SortDateNew"), ("Kana", "SortKana"), ("Rating", "SortRating"),
        ("Publisher", "SortPublisher"), ("Genre", "SortGenre"), ("Price", "SortPrice"), ("Status", "SortStatus")
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SortButtonText))]
    [NotifyPropertyChangedFor(nameof(SortTip))]
    private string sort = "";

    /// <summary>ボタンの文言（並べ替えていれば、いまの並び順も出す）</summary>
    public string SortButtonText
    {
        get => SortLabel is not { } label || ListWidth is > 0 and < ShortSortWidth ? Loc.T("Sort") : Loc.T("Sort") + "：" + label;
    }

    /// <summary>この幅より狭い一覧では、並び替えのボタンに並び順を書かない（ToolTip で見せる）</summary>
    public const double ShortSortWidth = 640;
    public string? SortTip => SortLabel;

    partial void OnSortChanged(string value)
    {
        settings.ListSort = value;
        Save();
        ApplySort();
    }

    /// <summary>リネームの表の見出しで選んだ並び順（列の名前と、逆の順か）。「並び替え」を選ぶと null に戻る。起動し直しても戻る</summary>
    public sealed record ColumnOrder(string Key, bool Descending);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SortButtonText))]
    [NotifyPropertyChangedFor(nameof(SortTip))]
    private ColumnOrder? columnSort;

    partial void OnColumnSortChanged(ColumnOrder? value) => ApplySort();

    /// <summary>見出しを押した：その列の小さい順。同じ列をもう一度押すと逆の順</summary>
    public void SortByColumn(string key) => ColumnSort = new(key, ColumnSort?.Key == key && !ColumnSort.Descending);

    /// <summary>「並び替え」の一覧から選んだ</summary>
    public void ChooseSort(string key)
    {
        ColumnSort = null;
        Sort = key;
    }

    /// <summary>いまの並び順の名前（選んでいなければ null）</summary>
    private string? SortLabel => ColumnSort != null
        ? Loc.T(ColumnSort.Key switch { nameof(GameItem.SizeText) => "ColSize", nameof(GameItem.CrcText) => "ColCrc", nameof(GameItem.FormatText) => "ColFormat", _ => "ColCurrent" })
        : SortOptions.FirstOrDefault(o => o.key == Sort) is { key: not null } opt ? Loc.T(opt.label) : null;

    private void ApplySort()
    {
        if (ItemsView is not ListCollectionView view) return;
        view.CustomSort = ColumnSort != null ? new ColumnSorter(ColumnSort) : string.IsNullOrEmpty(Sort) ? null : new ItemSorter(Sort);
        JapaneseReading.Save();
    }

    /// <summary>リネームの表の見出しでの並び順。サイズは本当の大きさで比べる。手元に無いもの（値が空）は、逆の順でも最後</summary>
    public sealed class ColumnSorter(ColumnOrder order) : System.Collections.IComparer
    {
        public int Compare(object? x, object? y)
        {
            if (x is not GameItem a || y is not GameItem b) return 0;
            string ta = Text(a), tb = Text(b);
            if (ta.Length == 0 || tb.Length == 0)
            {
                if (ta.Length != tb.Length) return ta.Length == 0 ? 1 : -1;
            }
            else
            {
                int c = order.Key switch
                {
                    nameof(GameItem.SizeText) => a.SizeBytes.CompareTo(b.SizeBytes),
                    nameof(GameItem.CurrentFileName) => JapaneseReading.Compare.Compare(ta, tb, JapaneseReading.Options),
                    _ => string.CompareOrdinal(ta, tb)
                };
                if (c != 0) return order.Descending ? -c : c;
            }
            return string.CompareOrdinal(JapaneseReading.Key(a.Title), JapaneseReading.Key(b.Title));
        }

        private string Text(GameItem g) => order.Key switch
        {
            nameof(GameItem.SizeText) => g.SizeText,
            nameof(GameItem.CrcText) => g.CrcText,
            nameof(GameItem.FormatText) => g.FormatText,
            _ => g.CurrentFileName
        };
    }

    /// <summary>
    /// 一覧の並び順。値が無いもの（発売日不明など）は最後。同じ値どうしはタイトルのあいうえお順。
    /// DATに無いファイルは、どの並び順でも最後にまとめる（評価順だけは、評価を付けたものを先に出す）。
    /// </summary>
    public sealed class ItemSorter : System.Collections.IComparer
    {
        private readonly string key;
        public ItemSorter(string key) => this.key = key;

        public int Compare(object? x, object? y)
        {
            if (x is not GameItem a || y is not GameItem b) return 0;
            int c = key == "Rating" ? b.Rating.CompareTo(a.Rating) : 0;
            if (c != 0) return c;
            c = (a.Status == MatchStatus.NotInDat).CompareTo(b.Status == MatchStatus.NotInDat);
            if (c != 0) return c;
            c = key switch
            {
                "DateOld" => CompareNullable(DateOf(a), DateOf(b), false),
                "DateNew" => CompareNullable(DateOf(a), DateOf(b), true),
                "Publisher" => CompareText(a.Publisher, b.Publisher),
                "Genre" => CompareText(a.Genre, b.Genre),
                "Price" => CompareNullable(PriceOf(a), PriceOf(b), false),
                "Status" => StatusRank(a.Status).CompareTo(StatusRank(b.Status)),
                _ => 0
            };
            if (c != 0) return c;
            return string.CompareOrdinal(JapaneseReading.Key(a.Title), JapaneseReading.Key(b.Title));
        }

        /// <summary>空の値は最後</summary>
        private static int CompareText(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return string.IsNullOrWhiteSpace(a).CompareTo(string.IsNullOrWhiteSpace(b));
            return JapaneseReading.Compare.Compare(a, b, JapaneseReading.Options);
        }

        private static int CompareNullable<T>(T? a, T? b, bool descending) where T : struct, IComparable<T>
        {
            if (a == null || b == null) return (a == null).CompareTo(b == null);
            int c = a.Value.CompareTo(b.Value);
            return descending ? -c : c;
        }

        private static int StatusRank(MatchStatus s) => s switch
        {
            MatchStatus.NameDiff => 0,
            MatchStatus.Duplicate => 1,
            MatchStatus.NotInDat => 2,
            MatchStatus.Match => 3,
            _ => 4
        };

        /// <summary>「1985年9月13日」「1985年9月」「1985年」を日付に（日・月が無ければ月初・年初）</summary>
        private static DateTime? DateOf(GameItem g)
        {
            var m = System.Text.RegularExpressions.Regex.Match(g.ReleaseDate, @"(\d{4})\s*年(?:\s*(\d{1,2})\s*月)?(?:\s*(\d{1,2})\s*日)?");
            if (!m.Success)
            {
                if (DateTime.TryParse(g.ReleaseDate, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)) return d;
                return null;
            }
            int y = int.Parse(m.Groups[1].Value), mo = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : 1, da = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 1;
            try { return new DateTime(y, Math.Clamp(mo, 1, 12), Math.Clamp(da, 1, DateTime.DaysInMonth(y, Math.Clamp(mo, 1, 12)))); }
            catch { return null; }
        }

        /// <summary>「4,900円」などから数字だけを取り出す</summary>
        private static int? PriceOf(GameItem g)
        {
            var digits = new string(g.Price.Normalize(System.Text.NormalizationForm.FormKC).TakeWhile(ch => ch != '(' && ch != '（').Where(char.IsDigit).ToArray());
            return digits.Length > 0 && digits.Length < 9 ? int.Parse(digits) : null;
        }
    }

    partial void OnSearchTextChanged(string value)
    {
        ItemsView.Refresh();
        NotifySelection();
    }

    partial void OnFilterChanged(string value)
    {
        settings.ListFilter = value;
        Save();
        ItemsView.Refresh();
        NotifySelection();
    }

    partial void OnUiScaleChanged(double value)
    {
        settings.UiScale = value;
        Save();
    }

    partial void OnFontSizeChanged(double value)
    {
        settings.FontSize = value;
        Save();
    }

    public void ChangeScale(int wheelDelta)
    {
        var next = Math.Round(UiScale + (wheelDelta > 0 ? 0.05 : -0.05), 2);
        UiScale = Math.Clamp(next, 0.75, 2.0);
    }

    // ---------- コマンド ----------

    [RelayCommand]
    private Task Launch()
    {
        var sys = SelectedSystem?.Config;
        if (sys == null) return Task.CompletedTask;
        return LaunchWith(UsesExternal(sys) ? "External" : "Core");
    }

    /// <summary>起動方法を指定して起動する（右クリックの「別の方法で起動」）</summary>
    [RelayCommand]
    private async Task LaunchWith(string mode)
    {
        var item = SelectedItem;
        var sys = SelectedSystem?.Config;
        if (item == null || sys == null) return;
        if (item.Rom == null)
        {
            Info?.Invoke(Loc.T("MissingCannotLaunch"));
            return;
        }

        if (mode == "External")
        {
            if (string.IsNullOrWhiteSpace(sys.EmulatorPath))
            {
                Info?.Invoke(Loc.T("NoEmulator"));
                return;
            }
            try
            {
                Launcher.LaunchExternal(sys, item.Rom.Path);
            }
            catch (Exception ex)
            {
                Info?.Invoke(Loc.F("LaunchFailed", ex.Message));
            }
            return;
        }

        var coreName = CoreCatalog.CoreNameFor(sys);
        if (string.IsNullOrEmpty(coreName))
        {
            Info?.Invoke(Loc.T("NoCoreForSystem"));
            return;
        }
        if (!CoreCatalog.IsInstalled(coreName))
        {
            var display = CoreCatalog.Get(coreName)?.DisplayName ?? coreName;
            if (Confirm?.Invoke(Loc.F("ConfirmDownloadCore", display)) != true) return;
            if (!await DownloadCoreAsync(coreName)) return;
        }

        var context = new PlayContext(settings, sys, item.Rom.Crc.ToString("X8"), item.Title, Save);
        if (CoreCatalog.MissingBios(sys, context.BiosDir) is string bios)
        {
            Info?.Invoke(Loc.F("BiosMissingLaunch", bios, context.BiosDir));
            return;
        }
        var request = new SessionRequest(coreName, item.Rom.Path, item.Rom.InnerName, sys, context.GameKey!, item.Title,
            context.Resolve(), context.BiosDir, Cheats: context.Game?.Cheats);
        if (OpenPlayWindow?.Invoke(context, request) == false)
            Info?.Invoke(Loc.T("AlreadyPlaying"));
    }

    /// <summary>コアをダウンロードする（進み具合は下の状態表示に出す）</summary>
    public async Task<bool> DownloadCoreAsync(string coreName)
    {
        var display = CoreCatalog.Get(coreName)?.DisplayName ?? coreName;
        var before = StatusText;
        SetWorking(true);
        try
        {
            var progress = new Progress<double>(p => StatusText = Loc.F("CoreDownloading", display, (int)(p * 100)));
            StatusText = Loc.F("CoreDownloading", display, 0);
            await CoreCatalog.DownloadAsync(coreName, progress, CancellationToken.None);
            StatusText = Loc.F("CoreDownloaded", display);
            return true;
        }
        catch (Exception ex)
        {
            StatusText = before;
            Info?.Invoke(Loc.F("CoreDownloadFailed", display, ex.Message));
            return false;
        }
        finally
        {
            SetWorking(false);
        }
    }

    /// <summary>プレイ設定を開く（"Global" / "System" / "Game"）</summary>
    [RelayCommand]
    private void OpenPlaySettings(string scope)
    {
        var sys = SelectedSystem?.Config;
        var item = scope == "Game" ? SelectedItem : null;
        var key = item?.Rom != null ? item.Rom.Crc.ToString("X8") : null;
        var context = new PlayContext(settings, scope == "Global" && sys == null ? null : sys, key, key != null ? item!.Title : null, Save);
        OpenPlaySettingsDialog?.Invoke(context, key != null ? "Game" : scope == "Global" ? "Global" : "System");
    }

    public Action<PlayContext, string>? OpenCheatsDialog { get; set; }

    /// <summary>改造コードの画面を開けないときの理由（右クリックのメニューの説明に出す）。開けるなら空</summary>
    public string CheatMenuReason
    {
        get
        {
            var sys = SelectedSystem?.Config;
            if (sys == null || SelectedItem?.Rom == null) return Loc.T("CheatNeedRom");
            if (UsesExternal(sys)) return Loc.T("CheatNeedCore");
            var core = CoreCatalog.CoreNameFor(sys);
            if (CheatSupport.Supports(core)) return "";
            var text = Loc.F("CheatNoCore", CoreCatalog.Get(core)?.DisplayName ?? (core.Length > 0 ? core : "-"));
            var others = CheatSupport.SupportedAlternatives(sys).Select(n => CoreCatalog.Get(n)?.DisplayName ?? n).ToList();
            return others.Count > 0 ? text + " " + Loc.F("CheatOtherCores", string.Join(" / ", others)) : text;
        }
    }

    private bool CanOpenCheats() => CheatMenuReason.Length == 0;

    /// <summary>選んでいるゲームの改造コードの画面を開く</summary>
    [RelayCommand(CanExecute = nameof(CanOpenCheats))]
    private void OpenCheats()
    {
        var sys = SelectedSystem?.Config;
        var item = SelectedItem;
        if (sys == null || item?.Rom == null) return;
        var context = new PlayContext(settings, sys, item.Rom.Crc.ToString("X8"), item.Title, Save);
        OpenCheatsDialog?.Invoke(context, CoreCatalog.CoreNameFor(sys));
    }

    /// <summary>この機種の所有ROMのスナップショットを一括作成する</summary>
    [RelayCommand]
    private void CreateSnapshots()
    {
        var sys = SelectedSystem?.Config;
        if (sys == null) return;
        OpenSnapshotBatch?.Invoke(sys, Items.Where(i => i.Rom != null).ToList());
    }

    [RelayCommand]
    private void OpenFolder()
    {
        var rom = SelectedItem?.Rom;
        if (rom == null) return;
        try { Launcher.OpenFolder(rom.Path); } catch { }
    }

    [RelayCommand]
    private Task Rescan() => ReloadAsync();

    /// <summary>いま表示されているリネーム候補（名前違い）。見出しのチェックはこれをまとめて選ぶ</summary>
    private IEnumerable<GameItem> VisibleCandidates => ItemsView.Cast<GameItem>().Where(i => i.CanRename);

    public bool HasRenameCandidates => VisibleCandidates.Any();

    /// <summary>見出しのチェックの状態（すべて選択＝true、一部＝null、なし＝false）</summary>
    public bool? AllChecked
    {
        get
        {
            var list = VisibleCandidates.ToList();
            if (list.Count == 0) return false;
            int on = list.Count(i => i.IsChecked);
            return on == list.Count ? true : on == 0 ? false : null;
        }
        // 見出しのチェックを押すと、一部選択・未選択からは「すべて選択」、すべて選択からは「すべて解除」になる
        set
        {
            bool check = value == true;
            foreach (var i in VisibleCandidates.ToList()) i.IsChecked = check;
            NotifySelection();
        }
    }

    private void NotifySelection()
    {
        OnPropertyChanged(nameof(AllChecked));
        OnPropertyChanged(nameof(HasRenameCandidates));
    }

    private static void ForgetScans(string systemId, IEnumerable<string> paths)
    {
        try { lock (ScanLock(systemId)) Storage.ForgetCache(systemId, paths); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    [RelayCommand]
    private async Task RunRename()
    {
        var sys = SelectedSystem?.Config;
        if (sys == null || IsBusy) return;
        var targets = Items.Where(i => i.IsChecked && i.CanRename).ToList();
        // DATに無いファイルと重複ファイル（同じタイトルのファイルが既にあるもの）を移動する設定なら、
        // それも一緒に行う（取り消しで元の場所に戻る）
        bool move = sys.MoveUnknown && !string.IsNullOrWhiteSpace(sys.UnknownFolder);
        List<string> Paths(MatchStatus st) => move
            ? Items.Where(i => i.Status == st && i.Rom != null && !i.KeepInPlace && !Matcher.IsBoundToFolder(i.Rom.Path)
                               && !Matcher.IsInUnknownFolder(sys, i.Rom.Path)).Select(i => i.Rom!.Path).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
            : new List<string>();
        var notInDat = Paths(MatchStatus.NotInDat);
        var duplicates = Paths(MatchStatus.Duplicate);
        var unknown = notInDat.Concat(duplicates).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (targets.Count == 0 && unknown.Count == 0) return;
        var question = unknown.Count > 0
            ? Loc.F("ConfirmRenameMove", targets.Count, notInDat.Count, sys.UnknownFolder, duplicates.Count)
            : Loc.F("ConfirmRename", targets.Count);
        if (Confirm?.Invoke(question) != true) return;

        bool insideZip = settings.RenameInsideZip;
        Renamer.Result result;
        bool recorded = true;
        SetWorking(true);
        try
        {
            (result, recorded) = await Task.Run(() =>
            {
                var saves = new SaveCarrier(settings, sys);
                var r = Renamer.Execute(targets, sys, insideZip, saves);
                if (unknown.Count > 0) Renamer.MoveFiles(unknown, sys.UnknownFolder, r, saves);
                ForgetScans(sys.Id, r.Run.Records.SelectMany(x => new[] { x.From, x.To }));
                return (r, r.Run.Records.Count == 0 || Storage.AddHistory(r.Run));
            });
        }
        catch (Exception ex)
        {
            Info?.Invoke(Loc.Error(ex));
            return;
        }
        finally { SetWorking(false); }

        var msg = Loc.F("RenameDone", result.Run.FileCount - result.Moved.Count, result.Skipped);
        if (result.Moved.Count > 0) msg += "\n" + Loc.F("UnknownMoved", result.Moved.Count);
        if (!recorded) msg += "\n" + Loc.T("HistoryNotSaved");
        if (result.Errors.Count > 0) msg += "\n\n" + string.Join("\n", result.Errors.Take(10));
        Info?.Invoke(msg);
        await ReloadAsync();
        await RecountAsync(sys.Id);
    }

    /// <summary>リネームのときに、DATに無いファイルを移動する（機種ごと）</summary>
    public bool MoveUnknown
    {
        get => SelectedSystem?.Config.MoveUnknown ?? false;
        set
        {
            if (SelectedSystem == null || SelectedSystem.Config.MoveUnknown == value) return;
            SelectedSystem.Config.MoveUnknown = value;
            Save();
            OnPropertyChanged();
        }
    }

    /// <summary>DATに無いファイルの移動先（機種ごと）</summary>
    public string UnknownFolder
    {
        get => SelectedSystem?.Config.UnknownFolder ?? "";
        set
        {
            value = Storage.FromInput((value ?? "").Trim().Trim('"'));
            if (SelectedSystem == null || SelectedSystem.Config.UnknownFolder == value) return;
            SelectedSystem.Config.UnknownFolder = value;
            Save();
            OnPropertyChanged();
        }
    }

    [RelayCommand]
    private async Task Undo()
    {
        if (IsBusy) return;
        List<RenameRun> history;
        try { history = Storage.LoadHistory(); }
        catch (Storage.FileUnavailableException ex)
        {
            Info?.Invoke(Loc.F("FileLocked", System.IO.Path.GetFileName(ex.Path)));
            return;
        }
        if (history.Count == 0)
        {
            Info?.Invoke(Loc.T("NothingToUndo"));
            return;
        }
        // いちばん新しい回から、いま戻せるものを選ぶ（外したドライブの記録が残っていても、ほかの回は戻せるように）
        SetWorking(true);
        RenameRun last;
        try { last = await Task.Run(() => history.LastOrDefault(Renamer.CanUndoAny)) ?? history[^1]; }
        finally { SetWorking(false); }
        if (Confirm?.Invoke(Loc.F("ConfirmUndo", last.At.ToString("yyyy/MM/dd HH:mm"), last.FileCount)) != true) return;

        var errors = new List<string>();
        int count = 0;
        var system = settings.Systems.FirstOrDefault(s => s.Id == last.SystemId);
        SetWorking(true);
        try
        {
            count = await Task.Run(() =>
            {
                // 戻せた記録は Undo が外すので、先に場所を控えておく
                var paths = last.Records.Select(Storage.ResolveRecord).SelectMany(x => new[] { x.from, x.to }).ToList();
                var n = Renamer.Undo(last, errors, system != null ? new SaveCarrier(settings, system) : null);
                ForgetScans(last.SystemId, paths);
                return n;
            });
            if (last.Records.Count == 0) history.Remove(last);
            await Task.Run(() => Storage.SaveHistory(history));
        }
        // 記録を書き直せなくても、ファイルはもう戻っている。残った記録は、次に「戻せないもの」として飛ばされるだけ
        catch (Exception ex) { errors.Add(Loc.Error(ex)); }
        finally { SetWorking(false); }

        var msg = Loc.F("UndoDone", count);
        if (last.Records.Count > 0) msg += "\n" + Loc.F("UndoKept", last.FileCount);
        if (errors.Count > 0) msg += "\n\n" + string.Join("\n", errors.Take(10));
        Info?.Invoke(msg);
        await ReloadAsync();
        await RecountAsync(last.SystemId);
    }

    /// <summary>
    /// 移動先が未設定の機種を、ほかの機種と同じ移動先で「DATに無いファイルと重複ファイルを移動する」をオンにする。
    /// どの機種も移動先を決めていなければ何もしない。
    /// </summary>
    private void ApplyDefaultMove(SystemConfig sys)
    {
        if (!string.IsNullOrWhiteSpace(sys.UnknownFolder)) return;
        var folder = settings.Systems
            .Where(s => s != sys && s.MoveUnknown && !string.IsNullOrWhiteSpace(s.UnknownFolder))
            .Select(s => s.UnknownFolder).FirstOrDefault();
        if (folder == null) return;
        sys.UnknownFolder = folder;
        sys.MoveUnknown = true;
    }

    [RelayCommand]
    private void AddSystem()
    {
        var result = EditSystemDialog?.Invoke(null);
        if (result?.config == null) return;
        ApplyDefaultMove(result.Value.config);
        settings.Systems.Add(result.Value.config);
        Save();
        var item = new SystemItem(result.Value.config);
        Systems.Add(item);
        SelectedSystem = item;
    }

    /// <summary>機種の並び順を変える（ドラッグ＆ドロップ）。保存は SaveSystemOrder でまとめて行う</summary>
    public void MoveSystem(SystemItem item, int newIndex)
    {
        int oldIndex = Systems.IndexOf(item);
        if (oldIndex < 0 || newIndex < 0 || newIndex >= Systems.Count || oldIndex == newIndex) return;
        Systems.Move(oldIndex, newIndex);
    }

    /// <summary>画面の並び順を設定に書き戻して保存する</summary>
    public void SaveSystemOrder()
    {
        var order = Systems.Select(s => s.Config.Id).ToList();
        settings.Systems.Sort((a, b) => order.IndexOf(a.Id).CompareTo(order.IndexOf(b.Id)));
        Save();
    }

    [RelayCommand]
    private async Task EditSystem()
    {
        var current = SelectedSystem;
        if (current == null) return;
        var result = EditSystemDialog?.Invoke(current.Config.Clone());
        if (result == null) return;

        if (result.Value.deleted)
        {
            settings.Systems.RemoveAll(s => s.Id == current.Config.Id);
            Storage.DeleteCache(current.Config.Id);
            Save();
            Systems.Remove(current);
            SelectedSystem = Systems.FirstOrDefault();
            if (SelectedSystem == null) SetItems(new List<GameItem>());
            return;
        }
        if (result.Value.config == null) return;

        var updated = result.Value.config;
        var idx = settings.Systems.FindIndex(s => s.Id == updated.Id);
        string? message = null;
        if (updated.Name != current.Config.Name)
        {
            // 遊んでいるゲームは、終わるときに元の場所へセーブを書くので、その間は名前を変えない
            if (EmulatorSession.AnyPlaying)
            {
                message = updated.Name + "：" + Loc.T("RenameWhilePlaying");
                updated.Name = current.Config.Name;
                updated.Preset = current.Config.Preset;
            }
            else message = await RenameSystemFolders(current.Config, updated);
        }
        // 遊ぶ画面が同じ設定を持っているので、入れ替えずに中身を替える（入れ替えると、遊びながら変えた設定が保存されない）
        if (idx >= 0) settings.Systems[idx].CopyFrom(updated);
        Save();
        current.Update(idx >= 0 ? settings.Systems[idx] : updated);
        OnPropertyChanged(nameof(LaunchButtonText));
        if (message != null) Info?.Invoke(message);
        _ = LoadAsync(current);
    }

    /// <summary>機種の名前のフォルダ（セーブなど）を、新しい名前に合わせる。知らせることがあれば返す</summary>
    private async Task<string?> RenameSystemFolders(SystemConfig old, SystemConfig updated)
    {
        var problems = new List<string>();
        var keys = Items.Where(i => i.Rom != null).Select(i => i.Rom!.Crc.ToString("X8")).ToList();
        SetWorking(true);
        try
        {
            var moved = await Task.Run(() => SystemFolders.Rename(settings, old, updated.Name, keys, problems));
            // 「自分で撮ったスクリーンショット」に、移したフォルダを選んでいたとき
            foreach (var (from, to) in moved)
                if (!string.IsNullOrWhiteSpace(updated.OwnShotFolder) && !Directory.Exists(updated.OwnShotFolder) && Storage.IsInside(from, updated.OwnShotFolder))
                    updated.OwnShotFolder = System.IO.Path.GetFullPath(System.IO.Path.Combine(to, System.IO.Path.GetRelativePath(from, updated.OwnShotFolder)));
            // 共通フォルダの「機種名」フォルダは、自分で集めた画像なので動かさず、この機種のフォルダとして覚えておく
            var common = settings.Preview.OwnShotFolder;
            if (string.IsNullOrWhiteSpace(updated.OwnShotFolder) && !string.IsNullOrWhiteSpace(common)
                && !string.Equals(Matcher.SafeFileName(old.Name), Matcher.SafeFileName(updated.Name), StringComparison.OrdinalIgnoreCase)
                && System.IO.Path.Combine(common, Matcher.SafeFileName(old.Name)) is var own && Directory.Exists(own))
                updated.OwnShotFolder = own;
        }
        catch (Exception ex) { problems.Add(Loc.Error(ex)); }
        finally { SetWorking(false); }
        return problems.Count == 0 ? null
            : Loc.T("SystemFilesKept") + "\n\n" + string.Join("\n", problems.Take(10)) + (problems.Count > 10 ? "\n…" : "");
    }

    [RelayCommand]
    private void OpenAppSettings() => OpenAppSettingsDialog?.Invoke();

    public void ApplyLanguage(string lang)
    {
        settings.Language = lang;
        Save();
        Loc.Instance.Language = lang;
    }

    public void Save()
    {
        try { Storage.SaveSettings(settings); } catch { }
    }
}
