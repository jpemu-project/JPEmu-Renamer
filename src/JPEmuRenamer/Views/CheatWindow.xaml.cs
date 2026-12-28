// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using JPEmuRenamer.Emulation;
using JPEmuRenamer.Models;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Views;

/// <summary>
/// ゲームごとの改造コード。ゲーム一覧の右クリックと、遊んでいる最中のメニューの両方から開く。
/// 変えたらすぐ data\games\{CRC}.json に保存し、遊んでいる最中ならその場でコアに渡し直す。
/// コード集は入っていない（ユーザーが自分で入力するだけ）
/// </summary>
public partial class CheatWindow : Window
{
    /// <summary>改造コードが変わった（ゲームのキー, 新しい一覧）。遊んでいる画面がこれを受けてコアに渡す</summary>
    public static event Action<string, IReadOnlyList<CheatEntry>>? CheatsChanged;

    public sealed class Row : INotifyPropertyChanged
    {
        public CheatEntry Entry { get; }
        public Row(CheatEntry e) { Entry = e; }
        public bool Enabled { get => Entry.Enabled; set { Entry.Enabled = value; Changed(); } }
        public string DisplayName => string.IsNullOrWhiteSpace(Entry.Name) ? Loc.T("CheatUnnamed") : Entry.Name;
        public string Format => Entry.Format == CheatSupport.Raw ? Loc.T("CheatRaw") : Entry.Format;
        public string Code => Entry.Code;
        public string CodePreview => string.Join("  ", CheatSupport.Lines(Entry.Code));
        public void Refresh() { Changed(nameof(DisplayName)); Changed(nameof(Format)); Changed(nameof(Code)); Changed(nameof(CodePreview)); Changed(nameof(Enabled)); }
        public event PropertyChangedEventHandler? PropertyChanged;
        private void Changed([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }

    private readonly PlayContext context;
    private readonly string coreName;
    private readonly ObservableCollection<Row> rows = new();
    private Row? editing;
    private bool formatPickedByHand, settingFormat;

    public CheatWindow(PlayContext context, string coreName)
    {
        InitializeComponent();
        this.context = context;
        this.coreName = coreName;
        Title = Loc.F("CheatTitle", context.GameTitle ?? "");
        var display = CoreCatalog.Get(coreName)?.DisplayName ?? coreName;
        CoreText.Text = Loc.F("CheatCoreInfo", display, string.Join(" / ", CheatSupport.FormatsFor(coreName).Select(FormatLabel)));
        NoteText.Text = Loc.T("CheatNote") + (coreName.Equals("dolphin", StringComparison.OrdinalIgnoreCase) ? "\n" + Loc.T("CheatDolphinNote") : "");
        HeadUse.Text = Loc.T("CheatColUse");
        HeadName.Text = Loc.T("CheatColName");
        HeadCode.Text = Loc.T("CheatColCode");
        LabelName.Text = Loc.T("CheatName");
        LabelFormat.Text = Loc.T("CheatFormat");
        LabelCode.Text = Loc.T("CheatCode");
        EmptyText.Text = Loc.T("CheatEmpty");
        CancelEditButton.Content = Loc.T("CheatCancelEdit");
        CloseButton.Content = Loc.T("Close");
        foreach (var f in CheatSupport.FormatsFor(coreName)) FormatBox.Items.Add(new ComboBoxItem { Content = FormatLabel(f), Tag = f });
        foreach (var c in context.Game?.Cheats ?? new List<CheatEntry>()) rows.Add(new Row(c));
        CheatList.ItemsSource = rows;
        ResetEditor();
        UpdateEmpty();
    }

    private static string FormatLabel(string f) => f == CheatSupport.Raw ? Loc.T("CheatRaw") : f;

    private string SelectedFormat => (FormatBox.SelectedItem as ComboBoxItem)?.Tag as string ?? CheatSupport.Raw;

    private void SelectFormat(string format)
    {
        settingFormat = true;
        FormatBox.SelectedItem = FormatBox.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == format)
                                 ?? FormatBox.Items.OfType<ComboBoxItem>().LastOrDefault();
        settingFormat = false;
        UpdateExample();
    }

    private void UpdateExample()
    {
        var ex = CheatSupport.Example(coreName, SelectedFormat, context.System != null ? CoreCatalog.SystemKeyOf(context.System) : null);
        ExampleText.Text = ex.Length > 0 ? Loc.F("CheatExample", ex) : "";
    }

    private void UpdateEmpty() => EmptyText.Visibility = rows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

    private void OnFormatPicked(object sender, SelectionChangedEventArgs e)
    {
        if (settingFormat) return;
        formatPickedByHand = true;
        UpdateExample();
    }

    /// <summary>形式はコードの見た目から自動で選ぶ（自分で選んだあとは変えない）</summary>
    private void OnCodeChanged(object sender, TextChangedEventArgs e)
    {
        ErrorText.Text = "";
        if (formatPickedByHand) return;
        SelectFormat(CheatSupport.Detect(coreName, CodeBox.Text));
    }

    private void ResetEditor()
    {
        editing = null;
        NameBox.Text = "";
        CodeBox.Text = "";
        formatPickedByHand = false;
        SelectFormat(CheatSupport.Detect(coreName, ""));
        AddButton.Content = Loc.T("CheatAdd");
        CancelEditButton.Visibility = Visibility.Collapsed;
        ErrorText.Text = "";
    }

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        var lines = CheatSupport.Lines(CodeBox.Text);
        if (lines.Count == 0)
        {
            ErrorText.Text = Loc.T("CheatNeedCode");
            return;
        }
        // 読めない行（XX が残っている・桁が足りないなど）は効かないので、入れる前に知らせる
        var bad = CheatSupport.UnreadableLines(coreName, CodeBox.Text);
        if (bad.Count > 0)
        {
            var shown = string.Join("\n", bad.Take(8)) + (bad.Count > 8 ? "\n…" : "");
            if (MessageWindow.Show(this, Loc.F("CheatUnreadable", shown), "JPEmu Renamer", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes)
            {
                CodeBox.Focus();
                return;
            }
        }
        var code = string.Join(Environment.NewLine, lines);
        if (editing != null)
        {
            editing.Entry.Name = NameBox.Text.Trim();
            editing.Entry.Format = SelectedFormat;
            editing.Entry.Code = code;
            editing.Refresh();
        }
        else
        {
            rows.Add(new Row(new CheatEntry { Enabled = true, Name = NameBox.Text.Trim(), Format = SelectedFormat, Code = code }));
        }
        ResetEditor();
        UpdateEmpty();
        Commit();
    }

    private void OnEdit(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Row row) return;
        editing = row;
        NameBox.Text = row.Entry.Name;
        CodeBox.Text = row.Entry.Code;
        formatPickedByHand = true;
        SelectFormat(row.Entry.Format);
        AddButton.Content = Loc.T("CheatUpdate");
        CancelEditButton.Visibility = Visibility.Visible;
        CodeBox.Focus();
    }

    private void OnCancelEdit(object sender, RoutedEventArgs e) => ResetEditor();

    private void OnDelete(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is not Row row) return;
        if (MessageWindow.Show(this, Loc.F("CheatConfirmDelete", row.DisplayName), "JPEmu Renamer", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
            return;
        if (editing == row) ResetEditor();
        rows.Remove(row);
        UpdateEmpty();
        Commit();
    }

    private void OnToggle(object sender, RoutedEventArgs e) => Commit();

    /// <summary>保存して、遊んでいる画面に知らせる</summary>
    private void Commit()
    {
        if (context.Game == null || context.GameKey == null) return;
        context.Game.Cheats = rows.Select(r => r.Entry).ToList();
        context.Save();
        CheatsChanged?.Invoke(context.GameKey, context.Game.Cheats.ToList());
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
