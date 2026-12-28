// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using JPEmuRenamer.Services;

namespace JPEmuRenamer.Views;

/// <summary>お知らせ・確認の小さな画面。Windows標準の MessageBox にはテーマの色が付かないので、同じ使い方で置き換える。
/// テーマを読み込む前（App.xaml.cs）は、標準のものを使う</summary>
public sealed class MessageWindow : Window
{
    private MessageBoxResult result;
    private readonly Button defaultButton;

    public static MessageBoxResult Show(string message, string title, MessageBoxButton buttons, MessageBoxImage image) =>
        Show(null, message, title, buttons, image);

    public static MessageBoxResult Show(Window? owner, string message, string title, MessageBoxButton buttons, MessageBoxImage image,
        MessageBoxResult defaultResult = MessageBoxResult.None)
    {
        var app = Application.Current;
        if (app == null || app.Dispatcher.HasShutdownStarted || app.TryFindResource("DialogBrush") == null)
            return MessageBox.Show(message, title, buttons, image, defaultResult);
        if (!app.Dispatcher.CheckAccess())
            return app.Dispatcher.Invoke(() => Show(owner, message, title, buttons, image, defaultResult));

        var windows = app.Windows.OfType<Window>().ToList();
        if (!CanOwn(owner)) owner = windows.FirstOrDefault(w => w.IsActive && CanOwn(w));
        if (owner == null && CanOwn(app.MainWindow)) owner = app.MainWindow;

        var box = new MessageWindow(message, title, buttons, image, defaultResult);
        if (owner != null)
        {
            box.Owner = owner;
            if (owner.WindowState != WindowState.Minimized) box.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        // 開いている間はほかの画面を操作できないので、全画面のゲーム（いちばん手前に出る）の後ろに隠れないようにする
        box.Topmost = windows.Any(w => w.IsVisible && w.Topmost);
        (image switch
        {
            MessageBoxImage.Error => SystemSounds.Hand,
            MessageBoxImage.Warning => SystemSounds.Exclamation,
            MessageBoxImage.Information => SystemSounds.Asterisk,
            _ => null
        })?.Play();
        // 開いている間に親が閉じるとき（ゲームが終わって、設定の画面ごと閉じるときなど）は、先にこちらを閉じる。
        // 親といっしょに消えると、ShowDialog が終わらずに待ち続けてしまう
        void OnOwnerClosing(object? s, System.ComponentModel.CancelEventArgs e) { if (!e.Cancel) box.Close(); }
        var parents = new List<Window>();
        for (var w = owner; w != null; w = w.Owner) parents.Add(w);
        foreach (var w in parents) w.Closing += OnOwnerClosing;
        try { box.ShowDialog(); }
        finally { foreach (var w in parents) w.Closing -= OnOwnerClosing; }

        // Esc や × で閉じたときは、何もしない方の答えにする
        return box.result != MessageBoxResult.None ? box.result : buttons switch
        {
            MessageBoxButton.YesNo => MessageBoxResult.No,
            MessageBoxButton.OKCancel => MessageBoxResult.Cancel,
            _ => MessageBoxResult.OK
        };
    }

    /// <summary>まだ表示していない画面や、もう閉じた画面は親にできない</summary>
    private static bool CanOwn(Window? w) => w is { IsVisible: true } && new WindowInteropHelper(w).Handle != IntPtr.Zero;

    private MessageWindow(string message, string title, MessageBoxButton buttons, MessageBoxImage image, MessageBoxResult defaultResult)
    {
        Title = title;
        SizeToContent = SizeToContent.WidthAndHeight;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;
        UseLayoutRounding = true;
        MinWidth = 340;
        MaxWidth = 580;
        FontSize = 14;
        SetResourceReference(BackgroundProperty, "DialogBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        SetResourceReference(FontFamilyProperty, "UiFont");

        var (mark, back, fore) = image switch
        {
            MessageBoxImage.Error => ("!", "ErrBgBrush", "ErrFgBrush"),
            MessageBoxImage.Warning => ("!", "WarnBgBrush", "WarnFgBrush"),
            MessageBoxImage.Question => ("?", "Panel3Brush", "AccentTextBrush"),
            _ => ("i", "Panel3Brush", "AccentTextBrush")
        };
        var markText = new TextBlock
        {
            Text = mark, FontSize = 18, FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
        markText.SetResourceReference(TextBlock.ForegroundProperty, fore);
        var badge = new Border
        {
            Width = 36, Height = 36, CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(2),
            VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 0, 16, 0), Child = markText
        };
        badge.SetResourceReference(Border.BackgroundProperty, back);
        badge.SetResourceReference(Border.BorderBrushProperty, fore);
        DockPanel.SetDock(badge, Dock.Left);

        var body = new DockPanel();
        body.Children.Add(badge);
        body.Children.Add(new ScrollViewer
        {
            // 長いお知らせでも、ボタンが画面の外に出ないようにする
            MaxHeight = Math.Max(120, Math.Min(460, SystemParameters.WorkArea.Height - 180)),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalAlignment = VerticalAlignment.Center,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, LineHeight = 22 }
        });

        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 22, 0, 0) };
        Button Add(string key, MessageBoxResult r, bool isDefault, bool isCancel)
        {
            var b = new Button { Content = Loc.T(key), MinWidth = 100, IsDefault = isDefault, IsCancel = isCancel, Margin = new Thickness(row.Children.Count > 0 ? 12 : 0, 0, 0, 0) };
            if (isDefault) b.SetResourceReference(StyleProperty, "AccentButton");
            b.Click += (_, _) => { result = r; Close(); };
            row.Children.Add(b);
            return b;
        }
        // ボタンの並びは、標準のものと同じ（はい・いいえ／OK・キャンセル）
        if (buttons == MessageBoxButton.YesNo)
        {
            bool no = defaultResult == MessageBoxResult.No;
            var yesButton = Add("Yes", MessageBoxResult.Yes, !no, false);
            var noButton = Add("No", MessageBoxResult.No, no, true);
            defaultButton = no ? noButton : yesButton;
        }
        else if (buttons == MessageBoxButton.OKCancel)
        {
            bool cancel = defaultResult == MessageBoxResult.Cancel;
            var okButton = Add("Ok", MessageBoxResult.OK, !cancel, false);
            var cancelButton = Add("Cancel", MessageBoxResult.Cancel, cancel, true);
            defaultButton = cancel ? cancelButton : okButton;
        }
        else defaultButton = Add("Ok", MessageBoxResult.OK, true, true);

        var panel = new StackPanel { Margin = new Thickness(24, 22, 24, 20) };
        panel.Children.Add(body);
        panel.Children.Add(row);
        Content = panel;

        // 前の画面で押したままの Enter で、読む前に答えてしまわないように、離すまで受け付けない
        bool held = false;
        Loaded += (_, _) =>
        {
            held = Keyboard.IsKeyDown(Key.Enter);
            defaultButton.Focus();
        };
        PreviewKeyUp += (_, e) => { if (e.Key == Key.Enter) held = false; };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter && held && e.IsRepeat) e.Handled = true;
            // 標準のものと同じく、Ctrl+C で文を写せる
            else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control)
            {
                try { Clipboard.SetText(message); } catch (System.Runtime.InteropServices.ExternalException) { /* ほかのソフトがクリップボードを使っている */ }
                e.Handled = true;
            }
        };
    }
}
