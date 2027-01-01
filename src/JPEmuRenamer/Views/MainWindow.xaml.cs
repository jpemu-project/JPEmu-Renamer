// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;
using JPEmuRenamer.Ui;
using JPEmuRenamer.ViewModels;

namespace JPEmuRenamer.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel vm;

    /// <summary>一覧の上の機種名と本数は、全部が収まるときだけ出す（途中で切れた表示は出さない）</summary>
    private void OnSystemTitleSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // SystemTitle は列の幅いっぱいに置かれるので、その幅（余白を除く）に本来の幅が入るかで決める
        double room = SystemTitle.ActualWidth;
        SystemTitle.Visibility = SystemTitleFull.ActualWidth <= room + 0.5 ? Visibility.Visible : Visibility.Hidden;
    }

    public MainWindow(MainViewModel vm)
    {
        InitializeComponent();
        this.vm = vm;
        DataContext = vm;

        vm.Confirm = msg => MessageWindow.Show(this, msg, "JPEmu Renamer", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        vm.Info = msg => MessageWindow.Show(this, msg, "JPEmu Renamer", MessageBoxButton.OK, MessageBoxImage.Information);
        vm.EditSystemDialog = config => WithoutPreview(() => EditSystem(config));
        vm.OpenAppSettingsDialog = () => WithoutPreview(() =>
        {
            new AppSettingsWindow(vm) { Owner = this }.ShowDialog();
            return true;
        });
        vm.OpenPlayWindow = OpenPlayWindow;
        vm.OpenPlaySettingsDialog = (ctx, scope) => WithoutPreview(() => new PlaySettingsWindow(ctx, scope) { Owner = this }.ShowDialog());
        vm.OpenCheatsDialog = (ctx, core) => WithoutPreview(() => new CheatWindow(ctx, core) { Owner = (Window?)playWindow ?? this }.ShowDialog());
        vm.OpenSnapshotBatch = (sys, items) => WithoutPreview(() =>
            new SnapshotBatchWindow(vm.Settings, sys, items, vm.Save) { Owner = this }.ShowDialog());

        vm.SaveListDialog = name =>
        {
            var dlg = new Microsoft.Win32.SaveFileDialog { FileName = name, Filter = "Text (*.txt)|*.txt|All files (*.*)|*.*" };
            return dlg.ShowDialog(this) == true ? dlg.FileName : null;
        };

        preview = new PreviewController(PreviewImage, PreviewText, PreviewSaveButton, () => vm.Settings, vm.Save);
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.SelectedItem) or nameof(MainViewModel.SelectedSystem) or nameof(MainViewModel.IsManageMode))
                preview.Select(vm.SelectedSystem?.Config, vm.SelectedItem, !vm.IsManageMode);
            if (e.PropertyName == nameof(MainViewModel.IsManageMode)) UpdateColumns();
            if (e.PropertyName == nameof(MainViewModel.UiScale)) UpdateScale();
            if (e.PropertyName is nameof(MainViewModel.ItemsView) or nameof(MainViewModel.ColumnSort)) ShowSortArrow();
            if (e.PropertyName == nameof(MainViewModel.PreviewDisplay)) preview.SetDisplay(vm.PreviewDisplay);
            if (e.PropertyName == nameof(MainViewModel.StatusColumnWidth)) UpdateRenameStatusWidth();
        };
        RootScale.ScaleX = RootScale.ScaleY = vm.UiScale;
        UpdateRenameStatusWidth();
        Activated += (_, _) => preview.SetActive(true);
        Deactivated += (_, _) => preview.SetActive(false);

        RestoreWindowPlacement(vm.Settings);
    }

    /// <summary>これより狭い・低い大きさ（表示倍率を掛ける前）では並べきれないので、表示倍率のほうを下げる</summary>
    public const double MinLayoutWidth = 880, MinLayoutHeight = 460;

    /// <summary>実際に使う表示倍率。選んだ倍率では窓に入りきらないとき、全部が入る大きさまで下げる（右の欄や起動ボタンが窓の外に出ないように）</summary>
    public static double EffectiveScale(double wanted, double width, double height, double needWidth) =>
        Math.Max(0.5, Math.Min(wanted, Math.Min(width / Math.Max(MinLayoutWidth, needWidth), height / MinLayoutHeight)));

    /// <summary>いちばん上の段（ロゴ・ボタン・検索欄）を並べるのに要る幅。言語とフォントで変わる</summary>
    private double headerNeed;

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs e) => UpdateScale();

    private void UpdateScale()
    {
        if (RootArea.ActualWidth < 1 || RootArea.ActualHeight < 1) return;
        double scale = EffectiveScale(vm.UiScale, RootArea.ActualWidth, RootArea.ActualHeight, headerNeed);
        if (Math.Abs(RootScale.ScaleX - scale) < 0.0005) return;
        RootScale.ScaleX = RootScale.ScaleY = scale;
    }

    /// <summary>
    /// 本体の左（機種）と右（詳細）の列の幅。真ん中の一覧に 440 残すように、狭いときは右の欄（320 まで）、次に機種の欄（200 まで）を縮める
    /// </summary>
    public static (double system, double detail) ColumnWidths(double body, double wantedDetail)
    {
        double system = SystemColumnWidth(body);
        double detail = Math.Clamp(body - system - 440, Math.Min(320, wantedDetail), wantedDetail);
        return (Math.Clamp(body - 440 - detail, 200, system), detail);
    }

    /// <summary>
    /// 右の欄のテレビの高さ。欄が狭いときは形を保って小さくし、窓が低いときは、下の起動ボタンなど（210）が隠れないように低くする
    /// </summary>
    public static double TvHeight(double detail, double body) =>
        Math.Round(Math.Clamp(Math.Min((detail - 30) * 320 / 426, body - 18 - 210), 120, 320));

    private void UpdateColumns()
    {
        // 本体の大きさは窓から求める（本体の ActualWidth は、入りきらないとき、中身に押し広げられた値になる）
        if (RootArea.ActualWidth < 1 || BodyRow.ActualHeight < 1) return;
        double body = RootArea.ActualWidth / RootScale.ScaleX;
        // プレイ画面ではテレビ風のプレビューを大きく見せるため広く、リネーム画面では一覧のファイル名が読めるよう狭くする
        var (system, detail) = ColumnWidths(body, vm.IsManageMode ? 360 : 456);
        SystemColumn.Width = new GridLength(system);
        DetailColumn.Width = new GridLength(detail);
        TvBox.Height = TvHeight(detail, BodyRow.ActualHeight);

        // リネームの表が狭いときは、ファイル名が読めるように、CRC・形式・サイズの順に列を隠す（CRC は「プレイ」の右の欄でも見られる）
        double table = body - system - detail - 38 - RenameStatusColumn.Width.Value - 44;
        int shown = table >= 90 + 80 + 64 + 200 ? 3 : table >= 80 + 64 + 200 ? 2 : table >= 80 + 200 ? 1 : 0;
        if (shown == renameColumns) return;
        renameColumns = shown;
        static Visibility When(bool on) => on ? Visibility.Visible : Visibility.Collapsed;
        RenameCrcColumn.Visibility = When(shown >= 3);
        RenameFormatColumn.Visibility = When(shown >= 2);
        RenameSizeColumn.Visibility = When(shown >= 1);
        FitRenameNames();
    }

    /// <summary>リネームの表に出している、大事でない列の数（サイズ・形式・CRC の順に増える。-1 はまだ決めていない）</summary>
    private int renameColumns = -1;

    /// <summary>リネームの表の、名前の2列の幅。残りを share（現在のファイル名の割合）で分ける。どちらも 45 より狭くしない</summary>
    public static (double current, double target) NameColumnWidths(double room, double others, double share)
    {
        double rest = Math.Max(90, Math.Floor(room - others));
        double current = Math.Clamp(Math.Floor(rest * share), 45, rest - 45);
        return (current, rest - current);
    }

    /// <summary>リネームの表の、行を並べられる幅と、最後に使ったほかの列の幅の合計</summary>
    private double renameRoom, renameOthers;
    /// <summary>名前の2列のうち「現在のファイル名」の割合（見出しの境目を動かすと変わる）と、最後に決めた2列の幅</summary>
    private double renameShare = 0.5;
    private (double current, double target) renameNames;

    private double OtherRenameColumns() => RenameGrid.Columns
        .Where(c => c != RenameCurrentColumn && c != RenameTargetColumn && c.Visibility == Visibility.Visible).Sum(c => c.Width.Value);

    private void OnRenameGridScrollChanged(object sender, System.Windows.Controls.ScrollChangedEventArgs e)
    {
        if (e.ViewportWidth < 1) return;
        bool moved = renameNames.current > 0
            && (RenameCurrentColumn.Width.Value != renameNames.current || RenameTargetColumn.Width.Value != renameNames.target);
        if (!moved && e.ViewportWidth == renameRoom && OtherRenameColumns() == renameOthers) return;
        if (moved)
        {
            // 見出しの境目で名前の列を動かした：もう片方がその分を受け持つ。割合を覚えて、絞り込みや窓の幅で分け直すときにも使う
            double rest = Math.Max(90, renameRoom - renameOthers);
            renameShare = Math.Clamp((RenameCurrentColumn.Width.Value != renameNames.current
                ? RenameCurrentColumn.Width.Value : rest - RenameTargetColumn.Width.Value) / rest, 0, 1);
        }
        renameRoom = e.ViewportWidth;
        FitRenameNames();
    }

    /// <summary>
    /// 名前の2列を、表の残りの幅に合わせる。列の幅に「*」を使うと、窓を狭めてすぐ「リネーム」に切り替えたときなどに、
    /// 表が全部の列を最小の幅に縮めたまま戻さないことがあるので、こちらで計算する
    /// </summary>
    private void FitRenameNames()
    {
        if (renameRoom < 1) return;
        renameOthers = OtherRenameColumns();
        renameNames = NameColumnWidths(renameRoom, renameOthers, renameShare);
        RenameCurrentColumn.Width = new System.Windows.Controls.DataGridLength(renameNames.current);
        RenameTargetColumn.Width = new System.Windows.Controls.DataGridLength(renameNames.target);
    }

    /// <summary>機種の欄の幅。窓が狭いときは 250 のまま、広い窓では機種名が入りやすいように 330 まで広げる（真ん中の一覧は 510 以上残す）</summary>
    public static double SystemColumnWidth(double body) => Math.Clamp(body - 456 - 534, 250, 330);

    /// <summary>下の欄の飾りに、左右の文字の間の空いている所を伝える（同じ値なら描き直さない）</summary>
    private void OnFooterLayout(object? sender, EventArgs e)
    {
        double left = 0, right = 0;
        foreach (UIElement child in FooterGrid.Children)
        {
            if (child.Visibility != Visibility.Visible) continue;
            if (child == FooterLeft) left = child.DesiredSize.Width;
            else right += child.DesiredSize.Width;
        }
        FooterArt.FreeFrom = Math.Round(24 + left);
        FooterArt.FreeTo = Math.Round(FooterArt.ActualWidth - 24 - right);

        // 機種の一覧の下が大きく空いていれば、その高さを粒に渡す
        double used = 0;
        if (SystemList.Items.Count > 0 && SystemList.ItemContainerGenerator.ContainerFromIndex(SystemList.Items.Count - 1) is FrameworkElement last && last.IsVisible)
            used = last.TranslatePoint(new Point(0, last.ActualHeight), SystemList).Y;
        double rest = SystemList.ActualHeight - used - 6;
        rest = used > 0 && rest >= 56 ? Math.Round(rest) : 0;
        if (SideFiller.Height != rest) SideFiller.Height = rest;
    }

    /// <summary>
    /// ロゴを置く枠の幅。機種の欄の面は左に 18、右に 8 空けてあるので、ヘッダーの左の余白 20 から測って
    /// 「欄の幅 - 30」にすると、その真ん中にロゴが来る。検索欄に 240 残せないときは、ロゴの幅まで左へ詰める
    /// </summary>
    public static double LogoBoxWidth(double systemColumn, double logo, double room) =>
        Math.Round(Math.Max(logo + 4, Math.Min(systemColumn - 30, room - 240)));

    private void OnHeaderLayout(object? sender, EventArgs e)
    {
        if (HeaderGrid.ActualWidth < 1) return;
        UpdateColumns();
        double room = HeaderGrid.ActualWidth - LogoBox.Margin.Right - SearchArea.Margin.Left - SearchArea.Margin.Right;
        foreach (UIElement child in HeaderGrid.Children)
            if (child != LogoBox && child != SearchArea) room -= child.DesiredSize.Width;
        // この段を並べるのに要る幅：ロゴは詰めた幅、検索欄は 130 まで縮めてよいとして数える（40 は左右の余白）
        double need = Math.Ceiling(HeaderGrid.ActualWidth - room + Logo.DesiredSize.Width + 4 + 130 + 40);
        if (need != headerNeed)
        {
            headerNeed = need;
            Dispatcher.BeginInvoke(UpdateScale);
        }
        double width = LogoBoxWidth(SystemColumn.Width.Value, Logo.DesiredSize.Width, room);
        if (LogoBox.Width != width) LogoBox.Width = width;
    }

    private PlayWindow? playWindow;
    private HelpWindow? helpWindow;
    private readonly PreviewController preview;

    /// <summary>
    /// リネーム画面の表の「状態」の列も、遊ぶ画面と同じく、いちばん長い状態の言葉が収まる幅にする（最低 100）。
    /// 表の列は画面の木の外にあってバインドが効かないので、ここで直接変える
    /// </summary>
    private void UpdateRenameStatusWidth()
    {
        RenameStatusColumn.Width = new System.Windows.Controls.DataGridLength(Math.Max(100, vm.StatusColumnWidth.Value + 12));
        FitRenameNames();
    }

    /// <summary>
    /// 自動プレビューを止めてから処理する（同時に動かせるコアは1つで、コアの更新中はファイルも使えないため）
    /// </summary>
    private T WithoutPreview<T>(Func<T> action)
    {
        preview.Suspend();
        try { return action(); }
        finally { preview.Resume(); }
    }

    private void WithoutPreview(Action action) => WithoutPreview(() => { action(); return true; });

    private void OnPreviewSave(object sender, RoutedEventArgs e)
    {
        try
        {
            if (preview.SaveCurrentFrame()) vm.StatusText = Loc.T("PreviewSaved");
        }
        catch (Exception ex)
        {
            vm.Info?.Invoke(ex.Message);
        }
    }

    /// <summary>DATに無いファイルの移動先を選ぶ</summary>
    private void OnBrowseUnknown(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFolderDialog();
        if (System.IO.Directory.Exists(vm.UnknownFolder)) dlg.InitialDirectory = vm.UnknownFolder;
        if (dlg.ShowDialog(this) == true) vm.UnknownFolder = dlg.FolderName;
    }

    /// <summary>「ツール」：ボタンの下にメニューを開く</summary>
    private void OnTools(object sender, RoutedEventArgs e)
    {
        var menu = ToolsButton.ContextMenu;
        menu.PlacementTarget = ToolsButton;
        menu.DataContext = vm;
        menu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        menu.IsOpen = true;
    }

    /// <summary>「並び替え」：ボタンの下に並び順の一覧を開く（いまの並び順にチェック）</summary>
    private void OnSortClick(object sender, RoutedEventArgs e)
    {
        var button = (System.Windows.Controls.Button)sender;
        var menu = new System.Windows.Controls.ContextMenu
        {
            PlacementTarget = button,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom
        };
        foreach (var (key, label) in MainViewModel.SortOptions)
        {
            var item = new System.Windows.Controls.MenuItem { Header = Loc.T(label), IsCheckable = true, IsChecked = vm.ColumnSort == null && vm.Sort == key };
            item.Click += (_, _) => vm.ChooseSort(key);
            menu.Items.Add(item);
        }
        menu.IsOpen = true;
    }

    /// <summary>リネームの表の見出しを押した：その列で並べ替える（もう一度押すと逆の順）。「並び替え」を選ぶと元に戻る</summary>
    private void OnRenameGridSorting(object sender, System.Windows.Controls.DataGridSortingEventArgs e)
    {
        // 表に任せると、サイズが文字の順になり、「並び替え」の表示ともずれ、読み直すと戻ってしまう
        e.Handled = true;
        var key = e.Column.SortMemberPath;
        if (string.IsNullOrEmpty(key)) return;
        vm.SortByColumn(key);
    }

    /// <summary>並べ替えている列の見出しに矢印を出す。表は中身が入れ替わると矢印を消すので、そのあとで付ける</summary>
    private void ShowSortArrow() => Dispatcher.BeginInvoke(() =>
    {
        foreach (var c in RenameGrid.Columns)
            c.SortDirection = vm.ColumnSort is { } s && c.SortMemberPath == s.Key
                ? s.Descending ? ListSortDirection.Descending : ListSortDirection.Ascending : null;
    });

    /// <summary>「表示」：一覧に出す列のオン・オフ。続けて選べるように、押しても閉じない</summary>
    private void OnColumnsClick(object sender, RoutedEventArgs e)
    {
        var menu = new System.Windows.Controls.ContextMenu
        {
            PlacementTarget = (System.Windows.Controls.Button)sender,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom
        };
        System.Windows.Controls.MenuItem? publisher = null, rating = null, status = null;
        System.Windows.Controls.MenuItem Add(string label, Action<bool> set)
        {
            var item = new System.Windows.Controls.MenuItem { Header = Loc.T(label), IsCheckable = true, StaysOpenOnClick = true };
            item.Click += (_, _) => { set(item.IsChecked); Refresh(); };
            menu.Items.Add(item);
            return item;
        }
        publisher = Add("ColPublisher", on => vm.ShowPublisherColumn = on);
        rating = Add("ColRating", on => vm.ShowRatingColumn = on);
        status = Add("ColStatus", on => vm.ShowStatusColumn = on);
        // 評価や状態を消すと、メーカーを出せる幅ができることがある
        void Refresh()
        {
            publisher!.IsEnabled = vm.HasRoomForPublisher;
            publisher.IsChecked = vm.ShowPublisherColumn;
            rating!.IsChecked = vm.ShowRatingColumn;
            status!.IsChecked = vm.ShowStatusColumn;
        }
        Refresh();
        menu.IsOpen = true;
    }

    /// <summary>テレビの画面をクリック：自分のスクショと自動プレビューを切り替える</summary>
    private void OnPreviewClick(object sender, MouseButtonEventArgs e) => preview.ToggleOwnShot();

    /// <summary>マニュアルを開く。いま開いているタブ（プレイ／リネーム）に合わせた内容を表示する</summary>
    private void OnHelp(object sender, RoutedEventArgs e) => ShowHelp();

    private void ShowHelp()
    {
        var tab = vm.IsManageMode ? "Rename" : "Play";
        if (helpWindow != null)
        {
            helpWindow.ShowTab(tab);
            helpWindow.Activate();
            return;
        }
        helpWindow = new HelpWindow(tab) { Owner = this };
        helpWindow.Closed += (_, _) => helpWindow = null;
        helpWindow.Show();
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        // F1でマニュアル（プレイ中のF1はプレイ画面のメニュー）
        if (e.Key == Key.F1)
        {
            ShowHelp();
            e.Handled = true;
            return;
        }
        base.OnPreviewKeyDown(e);
    }

    /// <summary>内蔵コアのプレイ画面を開く。同時に動かせるコアは1つなので、開いていれば前に出すだけ</summary>
    private bool OpenPlayWindow(PlayContext context, SessionRequest request)
    {
        if (playWindow != null)
        {
            playWindow.Activate();
            return false;
        }
        // プレビューのコアを止めてから遊ぶ（同時に動かせるコアは1つ）
        preview.Suspend();
        playWindow = new PlayWindow(context, request);
        playWindow.Closed += (_, _) =>
        {
            playWindow = null;
            preview.Resume();
            Activate();
        };
        playWindow.Show();
        return true;
    }

    public void ShowWelcomeIfNeeded()
    {
        if (vm.Settings.FirstRunDone) return;
        vm.Settings.FirstRunDone = true;
        vm.Save();
        // 機種は最初は空なので、最初の1つを好きな名前で作ってもらう
        if (vm.HasNoSystems && vm.Confirm?.Invoke(Loc.T("Welcome")) == true)
            vm.AddSystemCommand.Execute(null);
    }

    private (SystemConfig? config, bool deleted) EditSystem(SystemConfig? config)
    {
        var dlg = new SystemEditWindow(config, BiosCatalog.DirOf(vm.Settings)) { Owner = this };
        var ok = dlg.ShowDialog() == true;
        if (dlg.Deleted) return (null, true);
        return ok ? (dlg.Result, false) : (null, false);
    }

    private void OnPreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
        vm.ChangeScale(e.Delta);
        e.Handled = true;
    }

    // ---------- 機種一覧のドラッグ＆ドロップ ----------

    private Point systemDragStart;
    private SystemItem? systemDragItem;

    private void OnSystemMouseDown(object sender, MouseButtonEventArgs e)
    {
        systemDragStart = e.GetPosition(SystemList);
        systemDragItem = SystemAt(e.OriginalSource);
    }

    private void OnSystemMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || systemDragItem == null) return;
        var d = e.GetPosition(SystemList) - systemDragStart;
        if (Math.Abs(d.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(d.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        var item = systemDragItem;
        systemDragItem = null;
        DragDrop.DoDragDrop(SystemList, item, DragDropEffects.Move);
        // 一覧の外で離しても、動かした並びのまま保存する
        vm.SaveSystemOrder();
    }

    /// <summary>ドラッグ中は、重ねた機種の位置へその場で動かして見せる</summary>
    private void OnSystemDragOver(object sender, DragEventArgs e)
    {
        e.Effects = DragDropEffects.None;
        if (e.Data.GetData(typeof(SystemItem)) is not SystemItem dragged) return;
        e.Effects = DragDropEffects.Move;
        e.Handled = true;
        var target = SystemAt(e.OriginalSource);
        if (target == null || target == dragged) return;
        var selected = vm.SelectedSystem;
        vm.MoveSystem(dragged, vm.Systems.IndexOf(target));
        if (vm.SelectedSystem != selected) vm.SelectedSystem = selected;
    }

    private void OnSystemDrop(object sender, DragEventArgs e) => e.Handled = true;

    private static SystemItem? SystemAt(object source)
    {
        for (var o = source as DependencyObject; o != null;
             o = o is System.Windows.Media.Visual ? System.Windows.Media.VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o))
            if (o is System.Windows.Controls.ListBoxItem li) return li.DataContext as SystemItem;
        return null;
    }

    /// <summary>一覧の幅が変わった：狭いときはメーカーの列を隠す（MainViewModel.ShowPublisherColumn）</summary>
    private void OnGameListSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged) vm.ListWidth = e.NewSize.Width;
    }

    /// <summary>評価の星を押した：その数にする。同じ数をもう一度押すと消す</summary>
    private void OnRatingStarClick(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button b || b.DataContext is not GameItem g) return;
        if (!int.TryParse(b.CommandParameter?.ToString(), out var n)) return;
        vm.SetRating(g, g.Rating == n ? 0 : n);
        e.Handled = true;
    }

    private void OnGameDoubleClick(object sender, MouseButtonEventArgs e)
    {
        // 行の上で押したときだけ起動する（スクロールの棒や、行の無い所では起動しない）。評価の星を続けて押したときも起動しない
        for (var o = e.OriginalSource as DependencyObject; o != null && o != sender; o = o is System.Windows.Media.Visual or System.Windows.Media.Media3D.Visual3D ? System.Windows.Media.VisualTreeHelper.GetParent(o) : LogicalTreeHelper.GetParent(o))
        {
            if (o is System.Windows.Controls.Button) return;
            if (o is not System.Windows.Controls.ListBoxItem) continue;
            if (vm.SelectedItem != null) vm.LaunchCommand.Execute(null);
            return;
        }
    }

    private void OnOfficialSite(object sender, RoutedEventArgs e) => Launcher.OpenUrl(Launcher.OfficialSite);

    private void OnGameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && vm.SelectedItem != null)
        {
            vm.LaunchCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void RestoreWindowPlacement(AppSettings s)
    {
        if (s.WindowWidth is > 300) Width = s.WindowWidth.Value;
        if (s.WindowHeight is > 200) Height = s.WindowHeight.Value;
        if (s.WindowLeft.HasValue && s.WindowTop.HasValue)
        {
            var left = s.WindowLeft.Value;
            var top = s.WindowTop.Value;
            // 画面外に出ていたら位置は復元しない
            if (left >= SystemParameters.VirtualScreenLeft - 50 && top >= SystemParameters.VirtualScreenTop - 50 &&
                left < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 100 &&
                top < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 100)
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = left;
                Top = top;
            }
        }
        else
        {
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
        if (s.WindowMaximized) WindowState = WindowState.Maximized;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        preview.Shutdown();
        playWindow?.Close();
        var s = vm.Settings;
        var bounds = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        if (!bounds.IsEmpty && double.IsFinite(bounds.Left) && double.IsFinite(bounds.Width))
        {
            s.WindowLeft = bounds.Left;
            s.WindowTop = bounds.Top;
            s.WindowWidth = bounds.Width;
            s.WindowHeight = bounds.Height;
        }
        s.WindowMaximized = WindowState == WindowState.Maximized;
        vm.Save();
    }
}
