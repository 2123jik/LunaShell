using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace LunaHookCore
{
    [StructLayout(LayoutKind.Sequential)]
    public struct ThreadParam
    {
        public uint processId;
        public ulong addr;
        public ulong ctx;
        public ulong ctx2;

        public string ToKey(string hookCode) =>
            $"{processId}:{addr:X}:{ctx:X}:{ctx2:X}|{hookCode}";
    }

    public static class LunaHostNative
    {
        private const string DllAlias = "LunaHostNativeDll";
        private static bool _resolverSet;

        public static void EnsureResolver(string lunaHookDir)
        {
            if (_resolverSet) return;
            _resolverSet = true;
            string dllName = Environment.Is64BitProcess ? "LunaHost64.dll" : "LunaHost32.dll";
            string fullPath = Path.Combine(lunaHookDir, dllName);
            NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), (name, asm, path) =>
            {
                if (name == DllAlias && File.Exists(fullPath))
                    return NativeLibrary.Load(fullPath);
                return IntPtr.Zero;
            });
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ProcessEvent(uint pid);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ThreadEventMaybeEmbed(IntPtr hookcode, IntPtr hookname, ThreadParam tp, [MarshalAs(UnmanagedType.I1)] bool isEmbedable);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ThreadEvent(IntPtr hookcode, IntPtr hookname, ThreadParam tp);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void OutputCallback(IntPtr hookcode, IntPtr hookname, ThreadParam tp, IntPtr text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void HostInfoHandler(int type, IntPtr log);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void HookInsertHandler(uint pid, ulong address, IntPtr hookcode);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void EmbedCallback(IntPtr text, ThreadParam tp);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr I18NQueryCallback(IntPtr text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void EmuGameInfoCallback(IntPtr id, IntPtr title, IntPtr version);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_Start(
            ProcessEvent connect,
            ProcessEvent disconnect,
            ThreadEventMaybeEmbed create,
            ThreadEvent destroy,
            OutputCallback output,
            HostInfoHandler hostInfo,
            HookInsertHandler hookInsert,
            EmbedCallback embed,
            I18NQueryCallback i18nQuery,
            EmuGameInfoCallback emuGameInfo);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool Luna_CheckIfNeedInject(uint pid);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_ConnectProcess(uint pid);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_DetachProcess(uint pid);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_Settings(
            int flushDelay,
            int defaultCodepage,
            int maxBufferSize,
            int maxHistorySize,
            [MarshalAs(UnmanagedType.I1)] bool enablePCHooks);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_InsertPCHooks(uint pid, int which);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        public static extern void Luna_InsertHookCode(uint pid, string hookcode);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_RemoveHook(uint pid, ulong addr);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_SyncThread(ThreadParam tp, [MarshalAs(UnmanagedType.I1)] bool sync);

        public static string Uni(IntPtr p) => p == IntPtr.Zero ? "" : (Marshal.PtrToStringUni(p) ?? "");
        public static string Utf8(IntPtr p) => p == IntPtr.Zero ? "" : (Marshal.PtrToStringUTF8(p) ?? "");
    }
}