// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using JPEmuRenamer.Emulation;

namespace JPEmuRenamer.Tests;

/// <summary>コアが別のスタックから呼んできても、アプリの処理は元のスタックで動くこと（N64 が途中で落ちる不具合）</summary>
public unsafe class CallbackBridgeTests
{
    [DllImport("kernel32.dll")] private static extern IntPtr VirtualAlloc(IntPtr address, nuint size, uint type, uint protect);
    [DllImport("kernel32.dll")] private static extern void GetCurrentThreadStackLimits(out ulong low, out ulong high);

    private static ulong seenAt;
    private static bool caught;

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
    private static ulong Callback(ulong a, ulong b, ulong c, ulong d)
    {
        byte here;
        seenAt = (ulong)&here;
        GC.Collect();
        try { throw new InvalidOperationException(); }
        catch (InvalidOperationException) { caught = true; }
        return a * 1000 + b * 100 + c * 10 + d;
    }

    /// <summary>別のスタック（rcx の上端）に移って rdx の関数を (1, 2, 3, 4) で呼ぶ、コルーチンの代わり</summary>
    private static ulong CallOnOtherStack(IntPtr function, out ulong low, out ulong high)
    {
        const int size = 0x40000;
        low = (ulong)VirtualAlloc(IntPtr.Zero, size, 0x3000, 0x04);
        high = low + size;
        byte[] code =
        {
            0x53,                         // push rbx
            0x48, 0x89, 0xE3,             // mov rbx, rsp
            0x48, 0x89, 0xCC,             // mov rsp, rcx
            0x48, 0x83, 0xEC, 0x20,       // sub rsp, 20h
            0x48, 0x89, 0xD0,             // mov rax, rdx
            0xB9, 1, 0, 0, 0,             // mov ecx, 1
            0xBA, 2, 0, 0, 0,             // mov edx, 2
            0x41, 0xB8, 3, 0, 0, 0,       // mov r8d, 3
            0x41, 0xB9, 4, 0, 0, 0,       // mov r9d, 4
            0xFF, 0xD0,                   // call rax
            0x48, 0x89, 0xDC, 0x5B, 0xC3  // mov rsp, rbx / pop rbx / ret
        };
        var mem = VirtualAlloc(IntPtr.Zero, (nuint)code.Length, 0x3000, 0x40);
        Marshal.Copy(code, 0, mem, code.Length);
        return ((delegate* unmanaged[Cdecl]<ulong, IntPtr, ulong>)mem)(high, function);
    }

    private static void OnEmulationThread(Action action)
    {
        Exception? error = null;
        var t = new Thread(() => { try { action(); } catch (Exception ex) { error = ex; } }, CallbackBridge.StackSize);
        t.Start();
        t.Join();
        if (error != null) throw new Exception(error.Message, error);
    }

    private static IntPtr Bridge => CallbackBridge.Wrap((delegate* unmanaged[Cdecl]<ulong, ulong, ulong, ulong, ulong>)&Callback);

    [Fact]
    public void Callback_from_another_stack_runs_on_the_thread_stack() => OnEmulationThread(() =>
    {
        CallbackBridge.Attach();
        try
        {
            GetCurrentThreadStackLimits(out var low, out var high);
            for (int i = 0; i < 50; i++)
            {
                (seenAt, caught) = (0, false);
                Assert.Equal(1234ul, CallOnOtherStack(Bridge, out _, out _));
                Assert.InRange(seenAt, low, high);
                Assert.True(caught);
            }
            // 元のスタックからなら、そのまま（移らずに）呼ばれる
            byte here;
            Assert.Equal(1234ul, ((delegate* unmanaged[Cdecl]<ulong, ulong, ulong, ulong, ulong>)Bridge)(1, 2, 3, 4));
            Assert.InRange(seenAt, (ulong)&here - 0x20000, (ulong)&here);
        }
        finally { CallbackBridge.Detach(); }
    });

    [Fact]
    public void Bridge_still_works_after_the_core_is_gone()
    {
        IntPtr bridge = IntPtr.Zero;
        OnEmulationThread(() => { CallbackBridge.Attach(); bridge = Bridge; CallbackBridge.Detach(); });

        // 片付けたあとや、ほかのスレッドからの呼び出しは素通し。橋は同じものを使い回す
        Assert.Equal(1234ul, ((delegate* unmanaged[Cdecl]<ulong, ulong, ulong, ulong, ulong>)bridge)(1, 2, 3, 4));
        Assert.Equal(bridge, Bridge);
    }
}
