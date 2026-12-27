using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace LunaHookCore
{
    public static class NativeInjector
    {
        private const uint PROCESS_CREATE_THREAD = 0x0002;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint PROCESS_VM_OPERATION = 0x0008;
        private const uint PROCESS_VM_WRITE = 0x0020;
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_READWRITE = 0x04;
        private const uint WAIT_OBJECT_0 = 0;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool IsWow64Process(IntPtr hProc, out bool isWow64);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProc, IntPtr addr, UIntPtr size, uint allocType, uint protect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(IntPtr hProc, IntPtr addr, UIntPtr size, uint freeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProc, IntPtr addr, byte[] buffer, UIntPtr size, out UIntPtr written);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandleW(string moduleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hMod, string procName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateRemoteThread(IntPtr hProc, IntPtr attr, UIntPtr stack, IntPtr start, IntPtr param, uint flags, IntPtr tid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr h, uint ms);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageNameW(IntPtr hProc, uint flags, StringBuilder exeName, ref uint size);

        public static bool IsProcess64Bit(uint pid)
        {
            if (!Environment.Is64BitOperatingSystem) return false;
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return false;
            try
            {
                return IsWow64Process(h, out bool isWow64) && !isWow64;
            }
            finally { CloseHandle(h); }
        }

        public static string GetProcessExePath(uint pid)
        {
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return "";
            try
            {
                uint cap = 1024;
                var sb = new StringBuilder((int)cap);
                return QueryFullProcessImageNameW(h, 0, sb, ref cap) ? sb.ToString() : "";
            }
            finally { CloseHandle(h); }
        }

        public static (bool ok, string msg) InjectDll(uint pid, string dllPath)
        {
            if (!File.Exists(dllPath))
                return (false, $"找不到 DLL: {dllPath}");

            IntPtr hProc = OpenProcess(
                PROCESS_CREATE_THREAD | PROCESS_QUERY_INFORMATION | PROCESS_VM_OPERATION | PROCESS_VM_WRITE | PROCESS_VM_READ,
                false, pid);
            if (hProc == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                return (false, err == 5 ? "权限不足，请以管理员身份运行 LunaShell.exe" : $"OpenProcess 失败 (err={err})");
            }

            IntPtr mem = IntPtr.Zero;
            bool safeToFree = true;
            try
            {
                byte[] bytes = Encoding.Unicode.GetBytes(dllPath + "\0");
                mem = VirtualAllocEx(hProc, IntPtr.Zero, (UIntPtr)bytes.Length, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (mem == IntPtr.Zero)
                    return (false, $"VirtualAllocEx 失败 (err={Marshal.GetLastWin32Error()})");

                if (!WriteProcessMemory(hProc, mem, bytes, (UIntPtr)bytes.Length, out _))
                    return (false, $"WriteProcessMemory 失败 (err={Marshal.GetLastWin32Error()})");

                IntPtr pLoadLib = GetProcAddress(GetModuleHandleW("kernel32.dll"), "LoadLibraryW");
                if (pLoadLib == IntPtr.Zero)
                    return (false, "获取 LoadLibraryW 地址失败");

                IntPtr hThread = CreateRemoteThread(hProc, IntPtr.Zero, UIntPtr.Zero, pLoadLib, mem, 0, IntPtr.Zero);
                if (hThread == IntPtr.Zero)
                    return (false, $"CreateRemoteThread 失败 (err={Marshal.GetLastWin32Error()})");

                uint wait = WaitForSingleObject(hThread, 5000);
                CloseHandle(hThread);
                safeToFree = wait == WAIT_OBJECT_0;
                return (true, safeToFree ? "DLL 注入完成" : "DLL 注入等待超时（可能被杀软拦截）");
            }
            finally
            {
                if (mem != IntPtr.Zero && safeToFree)
                    VirtualFreeEx(hProc, mem, UIntPtr.Zero, MEM_RELEASE);
                CloseHandle(hProc);
            }
        }
    }
}