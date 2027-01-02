// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Views;

/// <summary>マニュアル。「ゲームの遊び方」と「リネーム」を切り替え、左の目次から各項目へ移動できる</summary>
public partial class HelpWindow : Window
{
    /// <summary>
    /// 「開発支援」で開く寄付ページ（Ko-fi。支払いは Stripe）。空にするとボタンを押せなくなる。
    /// GitHub Sponsors（https://github.com/sponsors/jpemu-project）は承認待ちの間、ログインしていない人には
    /// プロフィールへ転送されて寄付できないため、承認されるまでは Ko-fi にする
    /// </summary>
    private const string SupportUrl = "https://ko-fi.com/jpemu";

    /// <summary>今の版（例：2.2.3）。csproj の Version から入る</summary>
    public static string AppVersion { get; } = typeof(HelpWindow).Assembly.GetName().Version?.ToString(3) ?? "";

    public HelpWindow(string tab = "Play")
    {
        InitializeComponent();
        SupportButton.IsEnabled = SupportUrl.Length > 0;
        if (tab == "Rename") RenameTab.IsChecked = true;
        else PlayTab.IsChecked = true;
    }

    /// <summary>開いている画面に合わせて、遊び方かリネームのどちらかを表示する</summary>
    public void ShowTab(string tab)
    {
        if (tab == "Rename") RenameTab.IsChecked = true;
        else PlayTab.IsChecked = true;
    }

    private void OnTabChecked(object sender, RoutedEventArgs e)
    {
        var lang = Loc.Instance.Language;
        VersionRun.Text = Loc.F("HelpVersion", AppVersion);
        Render(RenameTab.IsChecked == true ? HelpContent.Rename(lang) : HelpContent.Play(lang));
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private void OnOfficialSite(object sender, RoutedEventArgs e) => Launcher.OpenUrl(Launcher.OfficialSite);

    private void OnSupport(object sender, RoutedEventArgs e)
    {
        if (SupportUrl.Length == 0) return;
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(SupportUrl) { UseShellExecute = true }); }
        catch (Exception ex) { MessageWindow.Show(this, ex.Message, Title, MessageBoxButton.OK, MessageBoxImage.Warning); }
    }

    // ---------- 表示 ----------

    /// <summary>色はテーマのキーで結ぶ（開いたままテーマを変えても、その場で変わる）</summary>
    private static T Paint<T>(T e, params (DependencyProperty property, string key)[] colors) where T : DependencyObject
    {
        foreach (var (property, key) in colors)
        {
            if (e is FrameworkElement f) f.SetResourceReference(property, key);
            else if (e is FrameworkContentElement c) c.SetResourceReference(property, key);
        }
        return e;
    }

    private void Render(string source)
    {
        var doc = new FlowDocument
        {
            FontSize = 14.5,
            PagePadding = new Thickness(36, 24, 36, 40),
            LineHeight = 25,
            TextAlignment = TextAlignment.Left,
            MaxPageWidth = 900,
            ColumnWidth = double.PositiveInfinity
        };
        Paint(doc, (FlowDocument.ForegroundProperty, "TextBrush"), (FlowDocument.BackgroundProperty, "BgBrush"));
        doc.SetResourceReference(FlowDocument.FontFamilyProperty, "UiFont");
        TocPanel.Children.Clear();

        var lines = source.Replace("\r\n", "\n").Split('\n');
        List? list = null;
        Table? table = null;
        TableRowGroup? rows = null;

        void EndBlocks()
        {
            list = null;
            table = null;
            rows = null;
        }

        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();
            if (line.Length == 0)
            {
                EndBlocks();
                continue;
            }

            if (line.StartsWith("# "))
            {
                EndBlocks();
                var p = new Paragraph(new Run(line[2..]))
                {
                    FontSize = 23,
                    FontWeight = FontWeights.Bold,
                    Margin = new Thickness(0, doc.Blocks.Count == 0 ? 0 : 30, 0, 8),
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(0, 0, 0, 6)
                };
                Paint(p, (Block.BorderBrushProperty, "LineBrush"));
                doc.Blocks.Add(p);
                AddToc(line[2..], p, false);
            }
            else if (line.StartsWith("## "))
            {
                EndBlocks();
                var p = new Paragraph(new Run(line[3..]))
                {
                    FontSize = 17.5,
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 18, 0, 4)
                };
                doc.Blocks.Add(p);
                AddToc(line[3..], p, true);
            }
            else if (line.StartsWith("- "))
            {
                table = null;
                rows = null;
                if (list == null)
                {
                    list = new List { MarkerStyle = TextMarkerStyle.Disc, Margin = new Thickness(0, 4, 0, 8), Padding = new Thickness(22, 0, 0, 0) };
                    doc.Blocks.Add(list);
                }
                var p = new Paragraph { Margin = new Thickness(0, 2, 0, 2) };
                AddInlines(p.Inlines, line[2..]);
                list.ListItems.Add(new ListItem(p));
            }
            else if (line.StartsWith("|"))
            {
                list = null;
                var cells = line.Trim('|').Split('|').Select(c => c.Trim()).ToList();
                bool header = table == null;
                if (table == null)
                {
                    table = new Table
                    {
                        CellSpacing = 0,
                        Margin = new Thickness(0, 8, 0, 12),
                        BorderThickness = new Thickness(1)
                    };
                    Paint(table, (Block.BorderBrushProperty, "LineBrush"));
                    // 最後の列（説明）を広く、最初の列（項目名）は狭めにする
                    for (int i = 0; i < cells.Count; i++)
                    {
                        double w = i == cells.Count - 1 ? (cells.Count == 2 ? 1.6 : 1.2) : (i == 0 ? 0.8 : 0.6);
                        table.Columns.Add(new TableColumn { Width = new GridLength(w, GridUnitType.Star) });
                    }
                    rows = new TableRowGroup();
                    table.RowGroups.Add(rows);
                    doc.Blocks.Add(table);
                }
                var row = Paint(new TableRow(), (TextElement.BackgroundProperty, header ? "Panel3Brush" : rows!.Rows.Count % 2 == 0 ? "Panel2Brush" : "PanelBrush"));
                foreach (var c in cells)
                {
                    var p = new Paragraph { Margin = new Thickness(0), FontWeight = header ? FontWeights.SemiBold : FontWeights.Normal };
                    AddInlines(p.Inlines, c);
                    row.Cells.Add(Paint(new TableCell(p)
                    {
                        Padding = new Thickness(10, 6, 10, 6),
                        BorderThickness = new Thickness(0, 0, 1, 1)
                    }, (TableCell.BorderBrushProperty, "LineBrush")));
                }
                rows!.Rows.Add(row);
            }
            else if (line.StartsWith("> "))
            {
                EndBlocks();
                var p = new Paragraph
                {
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    Padding = new Thickness(14, 8, 14, 8),
                    Margin = new Thickness(0, 8, 0, 10)
                };
                Paint(p, (TextElement.BackgroundProperty, "Panel2Brush"), (Block.BorderBrushProperty, "AccentBrush"), (TextElement.ForegroundProperty, "SubBrush"));
                AddInlines(p.Inlines, line[2..]);
                doc.Blocks.Add(p);
            }
            else
            {
                EndBlocks();
                var p = new Paragraph { Margin = new Thickness(0, 4, 0, 6) };
                AddInlines(p.Inlines, line);
                doc.Blocks.Add(p);
            }
        }

        Viewer.Document = doc;
    }

    /// <summary>**太字** と `キー` を読み取って文字を並べる</summary>
    private void AddInlines(InlineCollection target, string text)
    {
        foreach (var part in Regex.Split(text, @"(\*\*[^*]+\*\*|`[^`]+`)"))
        {
            if (part.Length == 0) continue;
            if (part.StartsWith("**") && part.EndsWith("**") && part.Length > 4)
            {
                target.Add(new Bold(new Run(part[2..^2])));
            }
            else if (part.StartsWith('`') && part.EndsWith('`') && part.Length > 2)
            {
                // キーやファイル名は枠で囲んで目立たせる
                var tb = new TextBlock(new Run(part[1..^1]))
                {
                    FontFamily = new FontFamily("Consolas, Yu Gothic UI"),
                    FontSize = 13
                };
                Paint(tb, (TextBlock.ForegroundProperty, "TextBrush"));
                var box = new Border
                {
                    Child = tb,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 0, 5, 1),
                    Margin = new Thickness(1, 0, 1, 0)
                };
                Paint(box, (Border.BackgroundProperty, "Panel3Brush"), (Border.BorderBrushProperty, "Line2Brush"));
                target.Add(new InlineUIContainer(box) { BaselineAlignment = BaselineAlignment.Center });
            }
            else
            {
                target.Add(new Run(part));
            }
        }
    }

    private void AddToc(string text, Block target, bool sub)
    {
        // 目次は左寄せで並べる（ボタンの見た目は中央寄せなので、文字と枠で作る）
        var item = new Border
        {
            Child = Paint(new TextBlock
            {
                Text = text,
                TextWrapping = TextWrapping.Wrap,
                FontSize = sub ? 13 : 14,
                FontWeight = sub ? FontWeights.Normal : FontWeights.SemiBold
            }, (TextBlock.ForegroundProperty, sub ? "SubBrush" : "TextBrush")),
            Background = Brushes.Transparent,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(sub ? 22 : 10, 5, 8, 5),
            Margin = new Thickness(0, sub ? 0 : 8, 0, 0),
            Cursor = System.Windows.Input.Cursors.Hand
        };
        item.MouseEnter += (_, _) => Paint(item, (Border.BackgroundProperty, "Panel3Brush"));
        item.MouseLeave += (_, _) => item.Background = Brushes.Transparent;
        item.MouseLeftButtonUp += (_, _) => target.BringIntoView();
        TocPanel.Children.Add(item);
    }
}
