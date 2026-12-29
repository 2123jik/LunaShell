using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Memory;
using Windows.Win32.System.Threading;

namespace LunaHookCore
{
    public static class NativeInjector
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetExitCodeThread(HANDLE hThread, out uint lpExitCode);

        public static bool IsProcess64Bit(uint pid)
        {
            if (!Environment.Is64BitOperatingSystem) return false;
            HANDLE h = PInvoke.OpenProcess(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h.IsNull) return false;
            try
            {
                return PInvoke.IsWow64Process(h, out BOOL isWow64) && !isWow64;
            }
            finally { PInvoke.CloseHandle(h); }
        }

        public static string GetProcessExePath(uint pid)
        {
            HANDLE h = PInvoke.OpenProcess(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h.IsNull) return "";
            try
            {
                Span<char> buf = stackalloc char[1024];
                uint cap = (uint)buf.Length;
                return PInvoke.QueryFullProcessImageName(h, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buf, ref cap)
                    ? new string(buf[..(int)cap])
                    : "";
            }
            finally { PInvoke.CloseHandle(h); }
        }

        public static unsafe (bool ok, string msg) InjectDll(uint pid, string dllPath)
        {
            if (!File.Exists(dllPath))
                return (false, $"找不到 DLL: {dllPath}");

            HANDLE hProc = PInvoke.OpenProcess(
                PROCESS_ACCESS_RIGHTS.PROCESS_CREATE_THREAD |
                PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_INFORMATION |
                PROCESS_ACCESS_RIGHTS.PROCESS_VM_OPERATION |
                PROCESS_ACCESS_RIGHTS.PROCESS_VM_WRITE |
                PROCESS_ACCESS_RIGHTS.PROCESS_VM_READ,
                false, pid);
            if (hProc.IsNull)
            {
                int err = Marshal.GetLastWin32Error();
                return (false, err == 5 ? "权限不足，请以管理员身份运行 LunaShell.exe" : $"OpenProcess 失败 (err={err})");
            }

            void* mem = null;
            bool safeToFree = true;
            try
            {
                byte[] bytes = Encoding.Unicode.GetBytes(dllPath + "\0");
                mem = PInvoke.VirtualAllocEx(
                    hProc, null, (nuint)bytes.Length,
                    VIRTUAL_ALLOCATION_TYPE.MEM_COMMIT | VIRTUAL_ALLOCATION_TYPE.MEM_RESERVE,
                    PAGE_PROTECTION_FLAGS.PAGE_READWRITE);
                if (mem == null)
                    return (false, $"VirtualAllocEx 失败 (err={Marshal.GetLastWin32Error()})");

                fixed (byte* pBytes = bytes)
                {
                    if (!PInvoke.WriteProcessMemory(hProc, mem, pBytes, (nuint)bytes.Length, null))
                        return (false, $"WriteProcessMemory 失败 (err={Marshal.GetLastWin32Error()})");
                }

                HMODULE hKernel = PInvoke.GetModuleHandle("kernel32.dll");
                FARPROC pLoadLib = PInvoke.GetProcAddress(hKernel, "LoadLibraryW");
                if (pLoadLib.IsNull)
                    return (false, "获取 LoadLibraryW 地址失败");

                var startAddr = pLoadLib.CreateDelegate<LPTHREAD_START_ROUTINE>();
                HANDLE hThread = PInvoke.CreateRemoteThread(hProc, null, 0, startAddr, mem, 0, null);
                if (hThread.IsNull)
                    return (false, $"CreateRemoteThread 失败 (err={Marshal.GetLastWin32Error()})");

                WAIT_EVENT wait = PInvoke.WaitForSingleObject(hThread, 5000);
                safeToFree = wait == WAIT_EVENT.WAIT_OBJECT_0;
                uint exitCode = 0;
                bool gotExit = safeToFree && GetExitCodeThread(hThread, out exitCode);
                PInvoke.CloseHandle(hThread);

                if (!safeToFree)
                    return (true, "DLL 注入等待超时（可能被杀软拦截）");
                if (gotExit && exitCode == 0)
                {
                    if (!IsProcess64Bit(pid))
                        return (false, "目标进程 LoadLibraryW 返回 0，DLL 注入失败（请检查杀软拦截或运行库）");
                    return (true, "DLL 注入线程返回 0（若 Hook 未连接，请检查杀软拦截或运行库）");
                }
                return (true, "DLL 注入完成");
            }
            finally
            {
                if (mem != null && safeToFree)
                    PInvoke.VirtualFreeEx(hProc, mem, 0, VIRTUAL_FREE_TYPE.MEM_RELEASE);
                PInvoke.CloseHandle(hProc);
            }
        }
    }
}