// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Windows;
using System.Windows.Threading;
using JPEmuRenamer.Services;
using JPEmuRenamer.ViewModels;
using JPEmuRenamer.Views;

namespace JPEmuRenamer;

public partial class App : Application
{
    // 二重起動を防ぐ印（アプリが終わるまで持ち続ける）
    private static Mutex? singleInstance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandled;
        Ui.TextClipboard.Install();

        // 同じexeがすでに起動しているときは、新しく開かずにそのウィンドウを前に出す
        // （別の場所に置いたexe＝ポータブルのコピーなどは、それぞれ別に起動できる）
        singleInstance = new Mutex(true, @"Local\JPEmuRenamer." + ExePathKey(), out bool isFirst);
        if (!isFirst)
        {
            BringExistingToFront();
            Shutdown();
            return;
        }

        // どの画面も、開いたときにタスクバーを除いた画面の中に収める（表示倍率が大きい PC で下が隠れないように。#25）。
        // 遊ぶ画面は自分で大きさと全画面を決めるので除く。確認の画面は、親のある画面（2台目のモニターなど）の中央に出すので除く
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, _) =>
        {
            if (s is Window w && s is not (PlayWindow or MessageWindow)) FitToWorkArea(w);
        }));

        // 設定をほかのソフト（同期ソフトなど）が使っていて読めないとき、空の設定で始めると、次の保存で元の設定が消える。
        // 読めるまで待つか、何もせずに終わる
        Models.AppSettings? settings = null;
        while (settings == null)
        {
            try { settings = Storage.LoadSettings(); }
            catch (Storage.FileUnavailableException ex)
            {
                Loc.Instance.Language = "";
                if (MessageBox.Show(Loc.F("SettingsLocked", ex.Path), "JPEmu Renamer", MessageBoxButton.OKCancel, MessageBoxImage.Warning) == MessageBoxResult.OK) continue;
                Shutdown();
                return;
            }
        }
        settings.Theme = Ui.ThemeManager.Normalize(settings.Theme);
        Ui.ThemeManager.Apply(settings.Theme);
        Ui.FontManager.Apply(settings.UiFont);
        var vm = new MainViewModel(settings);
        var window = new MainWindow(vm);
        MainWindow = window;
        window.Show();
        vm.Start();
        window.ShowWelcomeIfNeeded();
    }

    /// <summary>ウィンドウが作業領域（タスクバーを除いた画面）からはみ出すなら、高さ・幅を縮めて中に入れる</summary>
    internal static void FitToWorkArea(Window w)
    {
        if (w.WindowState != WindowState.Normal) return;
        var work = WorkAreaOf(w);
        if (w.ActualHeight > work.Height) { w.SizeToContent = w.SizeToContent == SizeToContent.WidthAndHeight ? SizeToContent.Width : w.SizeToContent == SizeToContent.Height ? SizeToContent.Manual : w.SizeToContent; w.Height = work.Height; }
        if (w.ActualWidth > work.Width) w.Width = work.Width;
        double h = Math.Min(w.ActualHeight, work.Height), wd = Math.Min(w.ActualWidth, work.Width);
        if (w.Top + h > work.Bottom) w.Top = work.Bottom - h;
        if (w.Top < work.Top) w.Top = work.Top;
        if (w.Left + wd > work.Right) w.Left = work.Right - wd;
        if (w.Left < work.Left) w.Left = work.Left;
    }

    /// <summary>ウィンドウのある画面（モニター）の作業領域。SystemParameters.WorkArea は、いつも1台目の画面の値になる</summary>
    internal static Rect WorkAreaOf(Window w)
    {
        var hwnd = new System.Windows.Interop.WindowInteropHelper(w).Handle;
        var info = new MonitorInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<MonitorInfo>() };
        if (hwnd == IntPtr.Zero || PresentationSource.FromVisual(w)?.CompositionTarget is not { } target
            || !GetMonitorInfo(MonitorFromWindow(hwnd, MonitorDefaultToNearest), ref info)) return SystemParameters.WorkArea;
        var m = target.TransformFromDevice;
        return new Rect(m.Transform(new Point(info.Work.Left, info.Work.Top)), m.Transform(new Point(info.Work.Right, info.Work.Bottom)));
    }

    private const uint MonitorDefaultToNearest = 2;
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    /// <summary>exeの場所ごとの印（パスの区切りはMutex名に使えないのでハッシュにする）</summary>
    private static string ExePathKey()
    {
        var path = (Environment.ProcessPath ?? "").ToUpperInvariant();
        var hash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(path));
        return Convert.ToHexString(hash, 0, 8);
    }

    private static void BringExistingToFront()
    {
        var me = System.Diagnostics.Process.GetCurrentProcess();
        foreach (var p in System.Diagnostics.Process.GetProcessesByName(me.ProcessName))
        {
            if (p.Id == me.Id || p.MainWindowHandle == IntPtr.Zero) continue;
            string? path;
            try { path = p.MainModule?.FileName; } catch { continue; }
            if (!string.Equals(path, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) continue;
            if (IsIconic(p.MainWindowHandle)) ShowWindow(p.MainWindowHandle, SwRestore);
            SetForegroundWindow(p.MainWindowHandle);
            return;
        }
    }

    private const int SwRestore = 9;
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);

    private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(e.Exception.Message, "JPEmu Renamer", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
