// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;

namespace JPEmuRenamer.Ui;

/// <summary>
/// 文字のコピーと切り取り。WPF の標準の処理は、あとで中身を渡す約束だけを先に置き、続けて中身を確定する。
/// その間にほかのアプリがクリップボードを開くと、約1秒固まったうえに確定に失敗し、切り取りでは文字が残る。
/// ここでは、中身を最初から直接置く
/// </summary>
public static class TextClipboard
{
    private static bool installed;

    /// <summary>文字を置く処理（テストでは、本物のクリップボードに触らないように差し替える）</summary>
    public static Func<IntPtr, string, bool> Writer { get; set; } = Write;

    /// <summary>すべての TextBox のコピーと切り取り（キーと右クリックのメニュー）を、ここの処理にする</summary>
    public static void Install()
    {
        if (installed) return;
        installed = true;
        EventManager.RegisterClassHandler(typeof(TextBox), CommandManager.PreviewExecutedEvent, new ExecutedRoutedEventHandler(OnPreviewExecuted));
    }

    /// <summary>文字をクリップボードに置く。ほかのアプリが使い続けていて置けないときは false</summary>
    public static bool SetText(Window? owner, string text)
        => Writer(owner == null ? IntPtr.Zero : new WindowInteropHelper(owner).Handle, text);

    private static void OnPreviewExecuted(object sender, ExecutedRoutedEventArgs e)
    {
        bool cut = e.Command == ApplicationCommands.Cut;
        if ((!cut && e.Command != ApplicationCommands.Copy) || sender is not TextBox box) return;
        if (box.SelectionLength == 0 || (cut && (box.IsReadOnly || !box.IsEnabled))) return;
        e.Handled = true;
        // 置けなかったときは文字を消さない（どこにも残らなくなるため）
        if (SetText(Window.GetWindow(box), box.SelectedText) && cut) box.SelectedText = "";
    }

    private static bool Write(IntPtr owner, string text)
    {
        // ほかのアプリが開いている間は少し待つ（ふつうは数ミリ秒で閉じる）
        for (int i = 0; !OpenClipboard(owner); i++)
        {
            if (i == 20) return false;
            Thread.Sleep(20);
        }
        try
        {
            var chars = (text + "\0").ToCharArray();
            var memory = GlobalAlloc(GmemMoveable, (nuint)(chars.Length * sizeof(char)));
            if (memory == IntPtr.Zero) return false;
            var target = GlobalLock(memory);
            if (target == IntPtr.Zero) { GlobalFree(memory); return false; }
            Marshal.Copy(chars, 0, target, chars.Length);
            GlobalUnlock(memory);
            // 置けたあとのメモリは Windows のものになるので、解放するのは置けなかったときだけ
            if (EmptyClipboard() && SetClipboardData(CfUnicodeText, memory) != IntPtr.Zero) return true;
            GlobalFree(memory);
            return false;
        }
        finally { CloseClipboard(); }
    }

    private const uint CfUnicodeText = 13, GmemMoveable = 2;
    [DllImport("user32.dll", SetLastError = true)] private static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")] private static extern bool CloseClipboard();
    [DllImport("user32.dll")] private static extern bool EmptyClipboard();
    [DllImport("user32.dll")] private static extern IntPtr SetClipboardData(uint format, IntPtr memory);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalAlloc(uint flags, nuint bytes);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalLock(IntPtr memory);
    [DllImport("kernel32.dll")] private static extern bool GlobalUnlock(IntPtr memory);
    [DllImport("kernel32.dll")] private static extern IntPtr GlobalFree(IntPtr memory);
}
