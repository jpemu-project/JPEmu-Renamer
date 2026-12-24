// JPEmu Renamer - SPDX-License-Identifier: GPL-3.0-or-later
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace JPEmuRenamer.Emulation;

/// <summary>
/// コア → アプリの呼び出しを、いつもエミュレーションのスレッドのスタックで受けるための橋。
/// Mupen64Plus-Next などは、処理を自前のスタック（コルーチン）で動かし、その上からアプリを呼び返してくる。
/// .NET のメモリ掃除（GC）は、スタックの番地の順番を頼りに呼び出し元をたどるので、
/// 別のスタックにいる間に掃除が始まると、たどり方を誤って止まったり落ちたりする。
/// そこで、別のスタックから呼ばれたときだけ、元のスタックの空いている所に移ってからアプリの処理を呼び、終わったら戻す。
/// 元のスタックにいるときと、ほかのスレッドから呼ばれたときは、そのまま呼ぶ。
///
/// 橋（小さなプログラム）は、アプリの処理1つにつき1つだけ作り、最後まで消さない。
/// 片付けたあとのコアが、残ったスレッドなどから呼んできても落ちないようにするため。
/// ゲームごとに変わる値は info に置き、同時に動くコアは1つなので使い回す。
/// </summary>
public static unsafe class CallbackBridge
{
    /// <summary>エミュレーションのスレッドのスタックの大きさ</summary>
    public const int StackSize = 16 * 1024 * 1024;

    // Windows はスレッドの情報（TEB）にスタックの範囲（StackBase・StackLimit・DeallocationStack）を持ち、
    // コルーチンはこれも書き替える。スタックだけを戻すと食い違って例外の処理ができなくなるので、いっしょに戻す
    private static readonly int[] TebOffsets = { 0x08, 0x10, 0x1478 };

    // info の中身：スレッド（TEB の番地。0 なら橋は素通し）、スタックの下端、上端、移る先、TebOffsets の3つの値
    private const int Thread = 0, Low = 1, High = 2, Target = 3, Teb = 4, InfoCount = 7;
    private static readonly ulong* info = (ulong*)NativeMemory.AllocZeroed(InfoCount, sizeof(ulong));

    private static readonly Dictionary<IntPtr, IntPtr> bridges = new();

    [DllImport("kernel32.dll")] private static extern void GetCurrentThreadStackLimits(out ulong low, out ulong high);
    [DllImport("kernel32.dll")] private static extern IntPtr VirtualAlloc(IntPtr address, nuint size, uint type, uint protect);
    [DllImport("kernel32.dll")] private static extern bool VirtualProtect(IntPtr address, nuint size, uint protect, out uint old);
    [DllImport("kernel32.dll")] private static extern bool VirtualFree(IntPtr address, nuint size, uint type);

    // 橋の命令は x64 用（配布しているのは win-x64 だけ）
    private static bool Supported => RuntimeInformation.ProcessArchitecture == Architecture.X64;

    /// <summary>このスレッドのスタックで受けるようにする。StackSize の大きさで始めたスレッドで、コアを動かす前に呼ぶ</summary>
    public static void Attach()
    {
        Detach();
        if (!Supported) return;
        GetCurrentThreadStackLimits(out var low, out var high);
        // 小さいスタックでは、移る先に空きがあると言い切れないので、橋を使わない
        if (high - low < StackSize) return;
        // コルーチンが動いている間、元のスタックは浅いところで止まっているので、半分より下は必ず空いている
        var target = (low + (high - low) / 2) & ~15ul;
        Touch(target - 0x100000);
        for (int i = 0; i < TebOffsets.Length; i++) info[Teb + i] = ReadTeb(TebOffsets[i]);
        info[Low] = low;
        info[High] = high;
        info[Target] = target;
        Volatile.Write(ref info[Thread], ReadTeb(0x30));
    }

    /// <summary>コアを片付けたあとに呼ぶ。橋は残り、素通しになる</summary>
    public static void Detach() => Volatile.Write(ref info[Thread], 0);

    /// <summary>コアに渡す関数を、橋を通るものに替える（作れなければ、そのままの関数を返す）。関数の引数は4つまで</summary>
    public static IntPtr Wrap(void* function)
    {
        if (!Supported) return (IntPtr)function;
        lock (bridges)
        {
            if (bridges.TryGetValue((IntPtr)function, out var p)) return p;
            p = Place(BridgeCode((ulong)function));
            if (p == IntPtr.Zero) return (IntPtr)function;
            return bridges[(IntPtr)function] = p;
        }
    }

    /// <summary>Windows のスタックは上から順に使わないと使えるようにならないので、bottom まで先に触っておく</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Touch(ulong bottom)
    {
        byte here;
        var size = (int)((ulong)&here - bottom);
        var p = stackalloc byte[size];
        for (int i = size - 1; i >= 0; i -= 4096) Volatile.Write(ref p[i], 0);
    }

    private static ulong ReadTeb(int offset)
    {
        // mov rax, gs:[offset] / ret
        var code = new List<byte> { 0x65, 0x48, 0x8B, 0x04, 0x25 };
        code.AddRange(BitConverter.GetBytes(offset));
        code.Add(0xC3);
        var mem = Place(code.ToArray());
        if (mem == IntPtr.Zero) throw new OutOfMemoryException();
        try { return ((delegate* unmanaged[Cdecl]<ulong>)mem)(); }
        finally { VirtualFree(mem, 0, 0x8000 /* MEM_RELEASE */); }
    }

    /// <summary>命令を置いて、「動かせる・書けない」に切り替える。できなければ 0</summary>
    private static IntPtr Place(byte[] code)
    {
        var mem = VirtualAlloc(IntPtr.Zero, (nuint)code.Length, 0x3000 /* 予約と確保 */, 0x04 /* 読み書き */);
        if (mem == IntPtr.Zero) return IntPtr.Zero;
        Marshal.Copy(code, 0, mem, code.Length);
        if (VirtualProtect(mem, (nuint)code.Length, 0x20 /* 読む・動かす */, out _)) return mem;
        VirtualFree(mem, 0, 0x8000);
        return IntPtr.Zero;
    }

    private static byte[] BridgeCode(ulong function)
    {
        var c = new List<byte>();
        void B(params byte[] b) => c.AddRange(b);
        void D(int v) => c.AddRange(BitConverter.GetBytes(v));
        void Q(ulong v) => c.AddRange(BitConverter.GetBytes(v));
        int Jump(byte condition) { B(0x0F, condition); D(0); return c.Count; }
        void Here(int from) { var d = BitConverter.GetBytes(c.Count - from); for (int i = 0; i < 4; i++) c[from - 4 + i] = d[i]; }
        static byte At(int index) => (byte)(index * sizeof(ulong));

        // 引数の rcx・rdx・r8・r9 には触らない。使うのは rax・r10 と、しまっておく rbx
        B(0x53);                                                // push rbx
        B(0x49, 0xBA); Q((ulong)info);                          // mov r10, info
        B(0x65, 0x48, 0x8B, 0x04, 0x25); D(0x30);               // mov rax, gs:[30h]
        B(0x49, 0x3B, 0x42, At(Thread));                        // cmp rax, [r10+Thread]
        int otherThread = Jump(0x85);                           // jne direct
        B(0x49, 0x3B, 0x62, At(Low));                           // cmp rsp, [r10+Low]
        int below = Jump(0x82);                                 // jb switch
        B(0x49, 0x3B, 0x62, At(High));                          // cmp rsp, [r10+High]
        int inside = Jump(0x82);                                // jb direct

        Here(below);                                            // switch:
        B(0x48, 0x89, 0xE3);                                    // mov rbx, rsp
        B(0x49, 0x8B, 0x62, At(Target));                        // mov rsp, [r10+Target]
        foreach (var o in TebOffsets) { B(0x65, 0xFF, 0x34, 0x25); D(o); }              // push gs:[o]
        for (int i = 0; i < TebOffsets.Length; i++)
        {
            B(0x49, 0x8B, 0x42, At(Teb + i));                   // mov rax, [r10+Teb+i]
            B(0x65, 0x48, 0x89, 0x04, 0x25); D(TebOffsets[i]);  // mov gs:[o], rax
        }
        B(0x48, 0x83, 0xEC, 0x28);                              // sub rsp, 28h
        B(0x48, 0xB8); Q(function); B(0xFF, 0xD0);              // mov rax, function / call rax
        B(0x48, 0x83, 0xC4, 0x28);                              // add rsp, 28h
        foreach (var o in TebOffsets.Reverse()) { B(0x65, 0x8F, 0x04, 0x25); D(o); }    // pop gs:[o]
        B(0x48, 0x89, 0xDC, 0x5B, 0xC3);                        // mov rsp, rbx / pop rbx / ret

        Here(otherThread);                                      // direct:
        Here(inside);
        B(0x48, 0x83, 0xEC, 0x20);                              // sub rsp, 20h
        B(0x48, 0xB8); Q(function); B(0xFF, 0xD0);              // mov rax, function / call rax
        B(0x48, 0x83, 0xC4, 0x20, 0x5B, 0xC3);                  // add rsp, 20h / pop rbx / ret
        return c.ToArray();
    }
}
