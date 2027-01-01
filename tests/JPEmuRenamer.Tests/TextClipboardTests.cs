// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using JPEmuRenamer.Ui;

namespace JPEmuRenamer.Tests;

/// <summary>文字の切り取りとコピー。本物のクリップボードには触らない</summary>
public class TextClipboardTests
{
    /// <summary>TextBox に命令を出し、クリップボードに置こうとした文字を返す（置こうとしなければ null）</summary>
    private static string? Run(TextBox box, RoutedUICommand command, bool succeeds = true)
    {
        string? put = null;
        var before = TextClipboard.Writer;
        TextClipboard.Writer = (_, text) => { put = text; return succeeds; };
        try { command.Execute(null, box); }
        finally { TextClipboard.Writer = before; }
        return put;
    }

    private static void OnUi(Action body)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { TextClipboard.Install(); body(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) ExceptionDispatchInfo.Capture(error).Throw();
    }

    [Fact]
    public void 切り取りは選んだ文字だけを消し_元に戻せる() => OnUi(() =>
    {
        // 「元に戻す」は、画面に出ている欄でだけ働く（画面の外に出す）
        var box = new TextBox { Text = "one two" };
        var window = new Window { Content = box, Width = 200, Height = 90, Left = -5000, Top = -5000, ShowActivated = false, ShowInTaskbar = false };
        window.Show();
        box.Select(0, 4);
        Assert.Equal("one ", Run(box, ApplicationCommands.Cut));
        Assert.Equal("two", box.Text);
        Assert.True(box.Undo());
        Assert.Equal("one two", box.Text);
        window.Close();
    });

    [Fact]
    public void クリップボードに置けなかったら文字を消さない() => OnUi(() =>
    {
        var box = new TextBox { Text = "one two" };
        box.SelectAll();
        Assert.Equal("one two", Run(box, ApplicationCommands.Cut, succeeds: false));
        Assert.Equal("one two", box.Text);
    });

    [Fact]
    public void コピーは文字を残す_読むだけの欄からも写せる() => OnUi(() =>
    {
        var box = new TextBox { Text = "一行目\r\n二行目", AcceptsReturn = true, IsReadOnly = true };
        box.SelectAll();
        Assert.Equal("一行目\r\n二行目", Run(box, ApplicationCommands.Copy));
        Assert.Null(Run(box, ApplicationCommands.Cut));
        Assert.Equal("一行目\r\n二行目", box.Text);
    });

    [Fact]
    public void 何も選んでいなければ何も置かない() => OnUi(() =>
    {
        var box = new TextBox { Text = "one" };
        Assert.Null(Run(box, ApplicationCommands.Copy));
        Assert.Null(Run(box, ApplicationCommands.Cut));
        Assert.Equal("one", box.Text);
    });
}
