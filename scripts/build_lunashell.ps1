$ErrorActionPreference = "Stop"

# 1. 检测 .NET SDK
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "未检测到 .NET SDK，请先安装：winget install Microsoft.DotNet.SDK.8" -ForegroundColor Red
    exit 1
}
$majors = @()
foreach ($line in (dotnet --list-sdks)) {
    if ($line -match '^(\d+)\.') { $majors += [int]$Matches[1] }
}
$majors = $majors | Where-Object { $_ -ge 6 } | Sort-Object -Descending
if (-not $majors -or $majors.Count -eq 0) {
    Write-Host "需要 .NET 6+ SDK，请执行：winget install Microsoft.DotNet.SDK.8" -ForegroundColor Red
    exit 1
}
$sdkMajor = $majors[0]
$tfm = "net$sdkMajor.0-windows"
Write-Host "检测到 .NET SDK: $sdkMajor -> $tfm" -ForegroundColor Cyan

$baseDir = if ($PSScriptRoot) { $PSScriptRoot } else { (Get-Location).Path }
$bridgeDir = Join-Path $baseDir "LunaHookBridge32"
$appDir = Join-Path $baseDir "LunaShell"
$outDir = Join-Path $baseDir "out"
$hookOutDir = Join-Path $outDir "LunaHook"
New-Item -ItemType Directory -Force -Path $bridgeDir, $appDir, $hookOutDir | Out-Null

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
function Write-File($dir, $name, $content) {
    [System.IO.File]::WriteAllText((Join-Path $dir $name), $content, $utf8NoBom)
}

# ==================== 共享核心：LunaHostNative.cs + Injector.cs ====================
$lunaHostNativeCs = @'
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
'@

$injectorCs = @'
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
'@

Write-File $bridgeDir "LunaHookNative.cs" $lunaHostNativeCs
Write-File $bridgeDir "NativeInjector.cs" $injectorCs
Write-File $appDir "LunaHookNative.cs" $lunaHostNativeCs
Write-File $appDir "NativeInjector.cs" $injectorCs

# ==================== 项目 1: LunaHookBridge32 (x86 桥接进程) ====================
Write-File $bridgeDir "LunaHookBridge32.csproj" @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>$tfm</TargetFramework>
    <PlatformTarget>x86</PlatformTarget>
    <Nullable>disable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <AssemblyName>LunaHookBridge32</AssemblyName>
  </PropertyGroup>
</Project>
"@

Write-File $bridgeDir "Program.cs" @'
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using LunaHookCore;

namespace LunaHookBridge32
{
    class Program
    {
        private static readonly object _writeLock = new object();
        private static LunaHostNative.ProcessEvent _onConn;
        private static LunaHostNative.ProcessEvent _onDisc;
        private static LunaHostNative.ThreadEventMaybeEmbed _onCreate;
        private static LunaHostNative.ThreadEvent _onDestroy;
        private static LunaHostNative.OutputCallback _onOutput;
        private static LunaHostNative.HostInfoHandler _onInfo;
        private static LunaHostNative.HookInsertHandler _onHookInsert;
        private static LunaHostNative.EmbedCallback _onEmbed;
        private static LunaHostNative.I18NQueryCallback _onI18n;
        private static LunaHostNative.EmuGameInfoCallback _onEmu;

        static void Emit(object obj)
        {
            string json = JsonSerializer.Serialize(obj);
            lock (_writeLock)
            {
                Console.Out.WriteLine(json);
                Console.Out.Flush();
            }
        }

        static void Main()
        {
            var utf8 = new UTF8Encoding(false);
            Console.InputEncoding = utf8;
            Console.OutputEncoding = utf8;

            string hookDir = Path.Combine(AppContext.BaseDirectory, "LunaHook");
            string hostDll = Path.Combine(hookDir, "LunaHost32.dll");
            string hookDll = Path.Combine(hookDir, "LunaHook32.dll");

            if (!File.Exists(hostDll))
            {
                Emit(new { type = "info", level = 1, text = $"缺少 {hostDll}" });
                return;
            }

            LunaHostNative.EnsureResolver(hookDir);

            _onConn = pid => Emit(new { type = "connect", pid });
            _onDisc = pid => Emit(new { type = "disconnect", pid });
            _onCreate = (hc, hn, tp, emb) => Emit(new
            {
                type = "create",
                hc = LunaHostNative.Uni(hc),
                hn = LunaHostNative.Utf8(hn),
                pid = tp.processId,
                addr = tp.addr,
                ctx = tp.ctx,
                ctx2 = tp.ctx2,
                emb
            });
            _onDestroy = (hc, hn, tp) => Emit(new
            {
                type = "destroy",
                hc = LunaHostNative.Uni(hc),
                hn = LunaHostNative.Utf8(hn),
                pid = tp.processId,
                addr = tp.addr,
                ctx = tp.ctx,
                ctx2 = tp.ctx2
            });
            _onOutput = (hc, hn, tp, text) => Emit(new
            {
                type = "output",
                hc = LunaHostNative.Uni(hc),
                hn = LunaHostNative.Utf8(hn),
                pid = tp.processId,
                addr = tp.addr,
                ctx = tp.ctx,
                ctx2 = tp.ctx2,
                text = LunaHostNative.Uni(text)
            });
            _onInfo = (lvl, log) => Emit(new { type = "info", level = lvl, text = LunaHostNative.Uni(log) });
            _onHookInsert = (pid, addr, hc) => Emit(new { type = "info", level = 0, text = $"[HookInsert] pid={pid} addr={addr:X} {LunaHostNative.Uni(hc)}" });
            _onEmbed = (_, __) => { };
            _onI18n = _ => IntPtr.Zero;
            _onEmu = (_, __, ___) => { };

            try
            {
                LunaHostNative.Luna_Start(_onConn, _onDisc, _onCreate, _onDestroy, _onOutput, _onInfo, _onHookInsert, _onEmbed, _onI18n, _onEmu);
                LunaHostNative.Luna_Settings(300, 932, 3000, 1000000, false);
                Emit(new { type = "ready" });
            }
            catch (Exception ex)
            {
                Emit(new { type = "info", level = 1, text = $"LunaHost32 初始化失败: {ex.Message}" });
                return;
            }

            string line;
            while ((line = Console.In.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    using var doc = JsonDocument.Parse(line);
                    var r = doc.RootElement;
                    string cmd = r.GetProperty("cmd").GetString();
                    switch (cmd)
                    {
                        case "settings":
                            LunaHostNative.Luna_Settings(
                                r.GetProperty("delay").GetInt32(),
                                r.GetProperty("cp").GetInt32(),
                                3000, 1000000, false);
                            break;
                        case "attach":
                        {
                            uint pid = r.GetProperty("pid").GetUInt32();
                            LunaHostNative.Luna_ConnectProcess(pid);
                            if (LunaHostNative.Luna_CheckIfNeedInject(pid))
                            {
                                var (ok, msg) = NativeInjector.InjectDll(pid, hookDll);
                                Emit(new { type = "info", level = ok ? 0 : 1, text = $"[x86注入] {msg}" });
                            }
                            break;
                        }
                        case "detach":
                            LunaHostNative.Luna_DetachProcess(r.GetProperty("pid").GetUInt32());
                            break;
                        case "insert_hook":
                            LunaHostNative.Luna_InsertHookCode(r.GetProperty("pid").GetUInt32(), r.GetProperty("code").GetString() ?? "");
                            break;
                        case "sync":
                        {
                            var tp = new ThreadParam
                            {
                                processId = r.GetProperty("pid").GetUInt32(),
                                addr = r.GetProperty("addr").GetUInt64(),
                                ctx = r.GetProperty("ctx").GetUInt64(),
                                ctx2 = r.GetProperty("ctx2").GetUInt64()
                            };
                            LunaHostNative.Luna_SyncThread(tp, r.GetProperty("sync").GetBoolean());
                            break;
                        }
                        case "quit":
                            return;
                    }
                }
                catch (Exception ex)
                {
                    Emit(new { type = "info", level = 1, text = $"[Bridge32] {ex.Message}" });
                }
            }
        }
    }
}
'@

# ==================== 项目 2: LunaShell (x64 WPF + WebView2) ====================
Write-File $appDir "LunaShell.csproj" @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>$tfm</TargetFramework>
    <UseWPF>true</UseWPF>
    <PlatformTarget>x64</PlatformTarget>
    <Nullable>disable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <AssemblyName>LunaShell</AssemblyName>
  </PropertyGroup>
</Project>
"@

Write-File $appDir "App.xaml" @'
<Application x:Class="LunaShell.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="OverlayWindow.xaml">
    <Application.Resources />
</Application>
'@

Write-File $appDir "App.xaml.cs" @'
using System.Windows;
using System.Windows.Threading;

namespace LunaShell
{
    public partial class App : Application
    {
        public App()
        {
            DispatcherUnhandledException += OnUnhandled;
        }

        private void OnUnhandled(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(e.Exception.ToString(), "LunaShell Error", MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
'@

Write-File $appDir "Win32.cs" @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LunaHookCore;

namespace LunaShell
{
    public class WindowProcessInfo
    {
        public uint Pid { get; set; }
        public long Hwnd { get; set; }
        public bool Is64Bit { get; set; }
        public string Arch => Is64Bit ? "x64" : "x86";
        public string ExeName { get; set; } = "";
        public string ExePath { get; set; } = "";
        public string Title { get; set; } = "";
        public string Display => $"[{Arch}] {ExeName} ({Pid}) - {Title}";
    }

    public static class Win32
    {
        public const int SW_MINIMIZE = 6;
        public const int SW_RESTORE = 9;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const byte VK_MENU = 0x12;
        private const byte VK_SHIFT = 0x10;
        private const byte VK_S = 0x53;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextW(IntPtr hWnd, StringBuilder sb, int max);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLengthW(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        public static void Minimize(long hwnd)
        {
            var h = new IntPtr(hwnd);
            if (hwnd != 0 && IsWindow(h))
                ShowWindow(h, SW_MINIMIZE);
        }

        public static void Restore(long hwnd)
        {
            var h = new IntPtr(hwnd);
            if (hwnd == 0 || !IsWindow(h)) return;
            if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
            BringWindowToTop(h);
            SetForegroundWindow(h);
        }

        public static void SendAltShiftS()
        {
            Task.Run(() =>
            {
                keybd_event(VK_MENU, 0, 0, UIntPtr.Zero);
                keybd_event(VK_SHIFT, 0, 0, UIntPtr.Zero);
                keybd_event(VK_S, 0, 0, UIntPtr.Zero);
                Thread.Sleep(50);
                keybd_event(VK_S, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                keybd_event(VK_SHIFT, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                keybd_event(VK_MENU, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            });
        }

        public static List<WindowProcessInfo> ListWindowedProcesses()
        {
            uint myPid = (uint)Environment.ProcessId;
            var seen = new HashSet<uint>();
            var list = new List<WindowProcessInfo>();
            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;
                int len = GetWindowTextLengthW(hwnd);
                if (len <= 0) return true;
                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid == 0 || pid == myPid || !seen.Add(pid)) return true;
                var sb = new StringBuilder(len + 1);
                GetWindowTextW(hwnd, sb, sb.Capacity);
                string title = sb.ToString();
                if (string.IsNullOrWhiteSpace(title)) return true;
                string exePath = NativeInjector.GetProcessExePath(pid);
                string exeName = string.IsNullOrEmpty(exePath) ? $"pid_{pid}" : Path.GetFileName(exePath);
                list.Add(new WindowProcessInfo
                {
                    Pid = pid,
                    Hwnd = hwnd.ToInt64(),
                    Is64Bit = NativeInjector.IsProcess64Bit(pid),
                    ExeName = exeName,
                    ExePath = exePath,
                    Title = title
                });
                return true;
            }, IntPtr.Zero);
            return list;
        }
    }
}
'@

Write-File $appDir "SharedWebViewEnv.cs" @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public class AppConfig
    {
        public string YomitanDir { get; set; } = "";
        public string YomitanId { get; set; } = "";
        public string DefaultEngine { get; set; } = "google";
        public int Codepage { get; set; } = 932;
        public int FlushDelay { get; set; } = 300;
        public double OverlayLeft { get; set; } = 120;
        public double OverlayTop { get; set; } = 600;
        public Dictionary<string, List<string>> SavedHooksByExe { get; set; } = new Dictionary<string, List<string>>();
    }

    public static class SharedWebViewEnv
    {
        private static CoreWebView2Environment _env;
        private static AppConfig _cfg;

        public static string ConfigPath => Path.Combine(AppContext.BaseDirectory, "config.json");
        public static string UserDataFolder => Path.Combine(AppContext.BaseDirectory, "webview_data");

        public static AppConfig Config
        {
            get
            {
                if (_cfg != null) return _cfg;
                try
                {
                    if (File.Exists(ConfigPath))
                        _cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigPath));
                }
                catch { }
                _cfg ??= new AppConfig();
                _cfg.SavedHooksByExe ??= new Dictionary<string, List<string>>();
                return _cfg;
            }
        }

        public static void SaveConfig()
        {
            try
            {
                File.WriteAllText(
                    ConfigPath,
                    JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true })
                );
            }
            catch { }
        }

        public static async Task<CoreWebView2Environment> GetAsync()
        {
            if (_env != null) return _env;
            Directory.CreateDirectory(UserDataFolder);
            var options = new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true };
            _env = await CoreWebView2Environment.CreateAsync(null, UserDataFolder, options);
            return _env;
        }

        public static async Task<string> EnsureYomitanAsync(CoreWebView2Profile profile)
        {
            var exts = await profile.GetBrowserExtensionsAsync();
            var existing = exts.FirstOrDefault(e =>
                (!string.IsNullOrEmpty(Config.YomitanId) && e.Id == Config.YomitanId) ||
                (e.Name != null && e.Name.IndexOf("Yomitan", StringComparison.OrdinalIgnoreCase) >= 0));
            if (existing != null)
            {
                if (Config.YomitanId != existing.Id)
                {
                    Config.YomitanId = existing.Id;
                    SaveConfig();
                }
                return existing.Id;
            }

            string autoDir = Path.Combine(AppContext.BaseDirectory, "yomitan");
            string tryDir = !string.IsNullOrWhiteSpace(Config.YomitanDir) && File.Exists(Path.Combine(Config.YomitanDir, "manifest.json"))
                ? Config.YomitanDir
                : (File.Exists(Path.Combine(autoDir, "manifest.json")) ? autoDir : null);
            if (tryDir != null)
                return await LoadYomitanFromDirAsync(profile, tryDir);
            return "";
        }

        public static async Task<string> LoadYomitanFromDirAsync(CoreWebView2Profile profile, string dir)
        {
            if (!File.Exists(Path.Combine(dir, "manifest.json")))
                throw new FileNotFoundException("该目录中未找到 manifest.json");
            var added = await profile.AddBrowserExtensionAsync(dir);
            Config.YomitanDir = dir;
            Config.YomitanId = added.Id;
            SaveConfig();
            return added.Id;
        }
    }
}
'@

Write-File $appDir "HookManager.cs" @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using LunaHookCore;

namespace LunaShell
{
    public class HookThreadEventArgs
    {
        public bool Is64Bit { get; set; }
        public string HookCode { get; set; } = "";
        public string HookName { get; set; } = "";
        public ThreadParam Tp { get; set; }
        public string Key => Tp.ToKey(HookCode);
    }

    public class HookManager : IDisposable
    {
        private readonly string _hookDir = Path.Combine(AppContext.BaseDirectory, "LunaHook");
        private bool _host64Ready;
        private Process _bridge32;
        private readonly object _bridgeWriteLock = new object();
        private readonly HashSet<uint> _pids64 = new HashSet<uint>();
        private readonly HashSet<uint> _pids32 = new HashSet<uint>();

        private LunaHostNative.ProcessEvent _onConn64;
        private LunaHostNative.ProcessEvent _onDisc64;
        private LunaHostNative.ThreadEventMaybeEmbed _onCreate64;
        private LunaHostNative.ThreadEvent _onDestroy64;
        private LunaHostNative.OutputCallback _onOutput64;
        private LunaHostNative.HostInfoHandler _onInfo64;
        private LunaHostNative.HookInsertHandler _onHookInsert64;
        private LunaHostNative.EmbedCallback _onEmbed64;
        private LunaHostNative.I18NQueryCallback _onI18n64;
        private LunaHostNative.EmuGameInfoCallback _onEmu64;

        public event Action<string> OnLog;
        public event Action<uint> OnConnected;
        public event Action<uint> OnDisconnected;
        public event Action<HookThreadEventArgs> OnThreadCreated;
        public event Action<HookThreadEventArgs> OnThreadRemoved;
        public event Action<HookThreadEventArgs, string> OnOutput;

        private void Log(string s) => OnLog?.Invoke(s);

        public void InitHost64()
        {
            if (_host64Ready) return;
            string host64 = Path.Combine(_hookDir, "LunaHost64.dll");
            if (!File.Exists(host64))
            {
                Log($"[警告] 缺少 {host64}，64位游戏将无法 Hook");
                return;
            }
            try
            {
                LunaHostNative.EnsureResolver(_hookDir);
                _onConn64 = pid => { lock (_pids64) _pids64.Add(pid); Log($"[x64] 进程 {pid} 已连接"); OnConnected?.Invoke(pid); };
                _onDisc64 = pid => { lock (_pids64) _pids64.Remove(pid); Log($"[x64] 进程 {pid} 已断开"); OnDisconnected?.Invoke(pid); };
                _onCreate64 = (hc, hn, tp, _) => OnThreadCreated?.Invoke(new HookThreadEventArgs
                {
                    Is64Bit = true, HookCode = LunaHostNative.Uni(hc), HookName = LunaHostNative.Utf8(hn), Tp = tp
                });
                _onDestroy64 = (hc, hn, tp) => OnThreadRemoved?.Invoke(new HookThreadEventArgs
                {
                    Is64Bit = true, HookCode = LunaHostNative.Uni(hc), HookName = LunaHostNative.Utf8(hn), Tp = tp
                });
                _onOutput64 = (hc, hn, tp, text) => OnOutput?.Invoke(new HookThreadEventArgs
                {
                    Is64Bit = true, HookCode = LunaHostNative.Uni(hc), HookName = LunaHostNative.Utf8(hn), Tp = tp
                }, LunaHostNative.Uni(text));
                _onInfo64 = (_, log) => Log($"[x64] {LunaHostNative.Uni(log)}");
                _onHookInsert64 = (pid, addr, hc) => Log($"[x64 HookInsert] pid={pid} {addr:X} {LunaHostNative.Uni(hc)}");
                _onEmbed64 = (_, __) => { };
                _onI18n64 = _ => IntPtr.Zero;
                _onEmu64 = (_, __, ___) => { };

                LunaHostNative.Luna_Start(_onConn64, _onDisc64, _onCreate64, _onDestroy64, _onOutput64, _onInfo64, _onHookInsert64, _onEmbed64, _onI18n64, _onEmu64);
                LunaHostNative.Luna_Settings(SharedWebViewEnv.Config.FlushDelay, SharedWebViewEnv.Config.Codepage, 3000, 1000000, false);
                _host64Ready = true;
                Log("[x64] LunaHost64 已就绪");
            }
            catch (Exception ex)
            {
                Log($"[x64] LunaHost64 初始化失败: {ex.Message}");
            }
        }

        private void EnsureBridge32()
        {
            if (_bridge32 != null && !_bridge32.HasExited) return;
            string bridgeExe = Path.Combine(AppContext.BaseDirectory, "LunaHookBridge32.exe");
            if (!File.Exists(bridgeExe))
            {
                Log($"[错误] 找不到 {bridgeExe}");
                return;
            }
            var utf8 = new UTF8Encoding(false);
            var psi = new ProcessStartInfo
            {
                FileName = bridgeExe,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                StandardInputEncoding = utf8,
                StandardOutputEncoding = utf8
            };
            _bridge32 = Process.Start(psi);
            Log("[x86] 已启动 LunaHookBridge32");

            var proc = _bridge32;
            Task.Run(async () =>
            {
                try
                {
                    while (!proc.HasExited)
                    {
                        string line = await proc.StandardOutput.ReadLineAsync();
                        if (line == null) break;
                        HandleBridgeLine(line);
                    }
                }
                catch { }
            });
            SendBridge(new { cmd = "settings", delay = SharedWebViewEnv.Config.FlushDelay, cp = SharedWebViewEnv.Config.Codepage });
        }

        private void HandleBridgeLine(string line)
        {
            try
            {
                using var doc = JsonDocument.Parse(line);
                var r = doc.RootElement;
                string type = r.GetProperty("type").GetString();
                switch (type)
                {
                    case "ready":
                        Log("[x86] LunaHost32 已就绪");
                        break;
                    case "info":
                        Log($"[x86] {r.GetProperty("text").GetString()}");
                        break;
                    case "connect":
                    {
                        uint pid = r.GetProperty("pid").GetUInt32();
                        lock (_pids32) _pids32.Add(pid);
                        Log($"[x86] 进程 {pid} 已连接");
                        OnConnected?.Invoke(pid);
                        break;
                    }
                    case "disconnect":
                    {
                        uint pid = r.GetProperty("pid").GetUInt32();
                        lock (_pids32) _pids32.Remove(pid);
                        Log($"[x86] 进程 {pid} 已断开");
                        OnDisconnected?.Invoke(pid);
                        break;
                    }
                    case "create":
                        OnThreadCreated?.Invoke(ReadBridgeThread(r));
                        break;
                    case "destroy":
                        OnThreadRemoved?.Invoke(ReadBridgeThread(r));
                        break;
                    case "output":
                        OnOutput?.Invoke(ReadBridgeThread(r), r.GetProperty("text").GetString() ?? "");
                        break;
                }
            }
            catch { }
        }

        private static HookThreadEventArgs ReadBridgeThread(JsonElement r) => new HookThreadEventArgs
        {
            Is64Bit = false,
            HookCode = r.GetProperty("hc").GetString() ?? "",
            HookName = r.GetProperty("hn").GetString() ?? "",
            Tp = new ThreadParam
            {
                processId = r.GetProperty("pid").GetUInt32(),
                addr = r.GetProperty("addr").GetUInt64(),
                ctx = r.GetProperty("ctx").GetUInt64(),
                ctx2 = r.GetProperty("ctx2").GetUInt64()
            }
        };

        private void SendBridge(object obj)
        {
            if (_bridge32 == null || _bridge32.HasExited) return;
            string json = JsonSerializer.Serialize(obj);
            lock (_bridgeWriteLock)
            {
                try
                {
                    _bridge32.StandardInput.WriteLine(json);
                    _bridge32.StandardInput.Flush();
                }
                catch { }
            }
        }

        public void ApplySettings(int codepage, int flushDelay)
        {
            SharedWebViewEnv.Config.Codepage = codepage;
            SharedWebViewEnv.Config.FlushDelay = flushDelay;
            SharedWebViewEnv.SaveConfig();
            if (_host64Ready)
                LunaHostNative.Luna_Settings(flushDelay, codepage, 3000, 1000000, false);
            if (_bridge32 != null && !_bridge32.HasExited)
                SendBridge(new { cmd = "settings", delay = flushDelay, cp = codepage });
        }

        public void Attach(uint pid, bool is64Bit)
        {
            if (is64Bit)
            {
                InitHost64();
                if (!_host64Ready) return;
                Task.Run(() =>
                {
                    LunaHostNative.Luna_ConnectProcess(pid);
                    if (LunaHostNative.Luna_CheckIfNeedInject(pid))
                    {
                        string dll = Path.Combine(_hookDir, "LunaHook64.dll");
                        var (ok, msg) = NativeInjector.InjectDll(pid, dll);
                        Log($"[x64注入] {msg}");
                    }
                });
            }
            else
            {
                EnsureBridge32();
                SendBridge(new { cmd = "attach", pid });
            }
        }

        public void InsertHookCode(uint pid, bool is64Bit, string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return;
            if (is64Bit)
            {
                if (_host64Ready) LunaHostNative.Luna_InsertHookCode(pid, code);
            }
            else
            {
                SendBridge(new { cmd = "insert_hook", pid, code });
            }
            Log($"已发送 HookCode: {code} (pid={pid})");
        }

        public void SyncThread(HookThreadEventArgs t, bool sync)
        {
            if (t.Is64Bit)
            {
                if (_host64Ready) LunaHostNative.Luna_SyncThread(t.Tp, sync);
            }
            else
            {
                SendBridge(new
                {
                    cmd = "sync",
                    pid = t.Tp.processId,
                    addr = t.Tp.addr,
                    ctx = t.Tp.ctx,
                    ctx2 = t.Tp.ctx2,
                    sync
                });
            }
        }

        public void DetachAll()
        {
            uint[] p64, p32;
            lock (_pids64) p64 = _pids64.ToArray();
            lock (_pids32) p32 = _pids32.ToArray();
            foreach (var p in p64) if (_host64Ready) LunaHostNative.Luna_DetachProcess(p);
            foreach (var p in p32) SendBridge(new { cmd = "detach", pid = p });
        }

        public void Dispose()
        {
            try { DetachAll(); } catch { }
            try
            {
                if (_bridge32 != null && !_bridge32.HasExited)
                {
                    SendBridge(new { cmd = "quit" });
                    if (!_bridge32.WaitForExit(500)) _bridge32.Kill();
                }
            }
            catch { }
        }
    }
}
'@

Write-File $appDir "HookSelectWindow.xaml" @'
<Window x:Class="LunaShell.HookSelectWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="LunaHook 选择进程与文本线程"
        Width="980" Height="640"
        Background="#1E1F22"
        Foreground="#E6E8EB"
        WindowStartupLocation="CenterScreen">
    <Grid Margin="10">
        <Grid.ColumnDefinitions>
            <ColumnDefinition Width="320" MinWidth="220" />
            <ColumnDefinition Width="6" />
            <ColumnDefinition Width="*" MinWidth="400" />
        </Grid.ColumnDefinitions>

        <!-- 左侧：进程列表 -->
        <DockPanel Grid.Column="0">
            <StackPanel DockPanel.Dock="Top" Orientation="Horizontal" Margin="0,0,0,6">
                <Button Content="刷新进程" Padding="10,5" Margin="0,0,6,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="RefreshProc_Click" />
                <Button Content="附加游戏" Padding="12,5" Margin="0,0,6,0" Background="#1A73E8" Foreground="#FFF" BorderThickness="0" Click="AttachProc_Click" />
                <Button Content="断开" Padding="10,5" Background="#3A282B" Foreground="#FFB4BA" BorderThickness="0" Click="DetachAll_Click" />
            </StackPanel>
            <TextBox x:Name="ProcFilterBox" DockPanel.Dock="Top" Margin="0,0,0,6" Padding="6,4"
                     Background="#111214" Foreground="#FFF" CaretBrush="#FFF" BorderBrush="#3F4147"
                     TextChanged="ProcFilterBox_TextChanged" />
            <ListBox x:Name="ProcList" Background="#16171A" Foreground="#E6E8EB" BorderBrush="#33353A"
                     DisplayMemberPath="Display" MouseDoubleClick="ProcList_MouseDoubleClick" />
        </DockPanel>

        <GridSplitter Grid.Column="1" Width="6" HorizontalAlignment="Stretch" Background="Transparent" />

        <!-- 右侧：Hook 线程 + HookCode + 日志 -->
        <Grid Grid.Column="2">
            <Grid.RowDefinitions>
                <RowDefinition Height="*" MinHeight="180" />
                <RowDefinition Height="Auto" />
                <RowDefinition Height="150" MinHeight="80" />
            </Grid.RowDefinitions>

            <ListView x:Name="ThreadList" Grid.Row="0" Background="#16171A" Foreground="#E6E8EB" BorderBrush="#33353A">
                <ListView.View>
                    <GridView>
                        <GridViewColumn Header="显示" Width="46">
                            <GridViewColumn.CellTemplate>
                                <DataTemplate>
                                    <CheckBox IsChecked="{Binding Selected, Mode=TwoWay}" HorizontalAlignment="Center" />
                                </DataTemplate>
                            </GridViewColumn.CellTemplate>
                        </GridViewColumn>
                        <GridViewColumn Header="HOOK" Width="105" DisplayMemberBinding="{Binding HookName}" />
                        <GridViewColumn Header="代码" Width="110" DisplayMemberBinding="{Binding HookCode}" />
                        <GridViewColumn Header="最新文本" Width="340" DisplayMemberBinding="{Binding LatestText}" />
                    </GridView>
                </ListView.View>
            </ListView>

            <StackPanel Grid.Row="1" Orientation="Horizontal" Margin="0,8,0,8">
                <TextBlock Text="HookCode:" VerticalAlignment="Center" Margin="0,0,6,0" />
                <TextBox x:Name="HookCodeBox" Width="220" Padding="6,4" Background="#111214" Foreground="#FFF" CaretBrush="#FFF" BorderBrush="#3F4147" Margin="0,0,6,0" />
                <Button Content="插入" Padding="10,4" Margin="0,0,14,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="InsertHook_Click" />
                <TextBlock Text="代码页:" VerticalAlignment="Center" Margin="0,0,6,0" />
                <ComboBox x:Name="CodepageBox" Width="125" SelectedIndex="0" SelectionChanged="CodepageBox_SelectionChanged">
                    <ComboBoxItem Content="932 Shift-JIS" Tag="932" />
                    <ComboBoxItem Content="65001 UTF-8" Tag="65001" />
                    <ComboBoxItem Content="936 GBK" Tag="936" />
                    <ComboBoxItem Content="950 Big5" Tag="950" />
                    <ComboBoxItem Content="1252 Latin1" Tag="1252" />
                </ComboBox>
            </StackPanel>

            <TextBox x:Name="LogBox" Grid.Row="2" IsReadOnly="True" VerticalScrollBarVisibility="Auto"
                     FontFamily="Consolas" FontSize="12" TextWrapping="Wrap"
                     Background="#111214" Foreground="#A8B0BC" BorderBrush="#33353A" />
        </Grid>
    </Grid>
</Window>
'@

Write-File $appDir "HookSelectWindow.xaml.cs" @'
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LunaShell
{
    public class HookThreadItem : INotifyPropertyChanged
    {
        private bool _selected;
        private string _latestText = "";
        private readonly Action<HookThreadItem, bool> _onToggle;

        public HookThreadEventArgs Info { get; }
        public string Key => Info.Key;
        public string HookName => Info.HookName;
        public string HookCode => Info.HookCode;

        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
                _onToggle?.Invoke(this, value);
            }
        }

        public string LatestText
        {
            get => _latestText;
            set
            {
                if (_latestText == value) return;
                _latestText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LatestText)));
            }
        }

        public HookThreadItem(HookThreadEventArgs info, Action<HookThreadItem, bool> onToggle)
        {
            Info = info;
            _onToggle = onToggle;
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public partial class HookSelectWindow : Window
    {
        private readonly HookManager _hook;
        private readonly Action<string, long> _onSelectedText;
        private readonly Action<long> _onGameBound;
        private List<WindowProcessInfo> _allProcs = new List<WindowProcessInfo>();
        private readonly ObservableCollection<HookThreadItem> _threads = new ObservableCollection<HookThreadItem>();
        private readonly Dictionary<string, HookThreadItem> _threadMap = new Dictionary<string, HookThreadItem>();
        private WindowProcessInfo _currentGame;
        private bool _allowClose;

        public HookSelectWindow(HookManager hook, Action<string, long> onSelectedText, Action<long> onGameBound)
        {
            InitializeComponent();
            _hook = hook;
            _onSelectedText = onSelectedText;
            _onGameBound = onGameBound;
            ThreadList.ItemsSource = _threads;

            _hook.OnLog += msg => Dispatcher.BeginInvoke(() => AppendLog(msg));
            _hook.OnThreadCreated += info => Dispatcher.BeginInvoke(() => AddOrGetThread(info));
            _hook.OnThreadRemoved += info => Dispatcher.BeginInvoke(() => RemoveThread(info));
            _hook.OnOutput += (info, text) => Dispatcher.BeginInvoke(() => HandleOutput(info, text));

            RefreshProcesses();
        }

        public void ForceClose()
        {
            _allowClose = true;
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_allowClose)
            {
                e.Cancel = true;
                Hide();
                return;
            }
            base.OnClosing(e);
        }

        private void AppendLog(string msg)
        {
            LogBox.AppendText($"[{DateTime.Now:HH:mm:ss.fff}] {msg}\n");
            LogBox.ScrollToEnd();
        }

        private void RefreshProcesses()
        {
            _allProcs = Win32.ListWindowedProcesses()
                .OrderBy(p => p.ExeName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            ApplyProcFilter();
        }

        private void ApplyProcFilter()
        {
            string f = (ProcFilterBox.Text ?? "").Trim();
            ProcList.ItemsSource = string.IsNullOrEmpty(f)
                ? _allProcs
                : _allProcs.Where(p =>
                    p.Display.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }

        private string MakeSig(HookThreadEventArgs info) =>
            $"{info.HookCode}|{info.Tp.ctx & 0xFFFF:X}|{info.Tp.ctx2 & 0xFFFF:X}";

        private HookThreadItem AddOrGetThread(HookThreadEventArgs info)
        {
            if (_threadMap.TryGetValue(info.Key, out var existing))
                return existing;
            var item = new HookThreadItem(info, OnThreadToggled);
            _threadMap[info.Key] = item;
            _threads.Add(item);

            // 自动恢复该游戏上次勾选的线程
            if (_currentGame != null &&
                SharedWebViewEnv.Config.SavedHooksByExe.TryGetValue(_currentGame.ExeName.ToLowerInvariant(), out var saved) &&
                saved.Contains(MakeSig(info)))
            {
                item.Selected = true;
            }
            return item;
        }

        private void RemoveThread(HookThreadEventArgs info)
        {
            if (_threadMap.Remove(info.Key, out var item))
                _threads.Remove(item);
        }

        private void OnThreadToggled(HookThreadItem item, bool selected)
        {
            _hook.SyncThread(item.Info, selected);
            if (_currentGame != null)
            {
                string exeKey = _currentGame.ExeName.ToLowerInvariant();
                var sigs = _threads.Where(t => t.Selected).Select(t => MakeSig(t.Info)).Distinct().ToList();
                SharedWebViewEnv.Config.SavedHooksByExe[exeKey] = sigs;
                SharedWebViewEnv.SaveConfig();
            }
        }

        private void HandleOutput(HookThreadEventArgs info, string text)
        {
            var item = AddOrGetThread(info);
            item.LatestText = text.Replace("\r", "").Replace("\n", " ");
            if (item.Selected)
                _onSelectedText?.Invoke(text, _currentGame?.Hwnd ?? 0);
        }

        private void AttachSelected()
        {
            if (ProcList.SelectedItem is not WindowProcessInfo proc) return;
            _currentGame = proc;
            _onGameBound?.Invoke(proc.Hwnd);
            _threads.Clear();
            _threadMap.Clear();
            AppendLog($"正在附加 {proc.Display} ...");
            _hook.Attach(proc.Pid, proc.Is64Bit);
        }

        private void RefreshProc_Click(object sender, RoutedEventArgs e) => RefreshProcesses();
        private void AttachProc_Click(object sender, RoutedEventArgs e) => AttachSelected();
        private void ProcList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => AttachSelected();
        private void ProcFilterBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyProcFilter();

        private void DetachAll_Click(object sender, RoutedEventArgs e)
        {
            _hook.DetachAll();
            _threads.Clear();
            _threadMap.Clear();
            _currentGame = null;
            AppendLog("已断开所有连接");
        }

        private void InsertHook_Click(object sender, RoutedEventArgs e)
        {
            if (_currentGame == null) { AppendLog("请先附加游戏"); return; }
            _hook.InsertHookCode(_currentGame.Pid, _currentGame.Is64Bit, HookCodeBox.Text.Trim());
        }

        private void CodepageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_hook == null) return;
            if (CodepageBox.SelectedItem is ComboBoxItem cbi && int.TryParse(cbi.Tag?.ToString(), out int cp))
                _hook.ApplySettings(cp, SharedWebViewEnv.Config.FlushDelay);
        }
    }
}
'@

Write-File $appDir "DictBrowserWindow.xaml" @'
<Window x:Class="LunaShell.DictBrowserWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:wv2="clr-namespace:Microsoft.Web.WebView2.Wpf;assembly=Microsoft.Web.WebView2.Wpf"
        Title="Luna 零AI查词浏览器"
        Width="1280" Height="780"
        Background="#1E1F22"
        WindowStartupLocation="CenterScreen">
    <Grid>
        <Grid.RowDefinitions>
            <RowDefinition Height="42" />
            <RowDefinition Height="*" />
        </Grid.RowDefinitions>

        <DockPanel Grid.Row="0" Margin="6,4" LastChildFill="True">
            <Button Content="返回游戏 (Esc)" Padding="10,4" Margin="0,0,6,0"
                    Background="#2F3B52" Foreground="#FFFFFF" BorderThickness="0" Click="BackGameBtn_Click" />
            <Button Content="←" Width="28" Margin="0,0,2,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="NavBack_Click" />
            <Button Content="→" Width="28" Margin="0,0,2,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="NavFwd_Click" />
            <Button Content="↻" Width="28" Margin="0,0,6,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="NavReload_Click" />

            <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" Margin="6,0,0,0">
                <Button Content="Google纯网页" Tag="google" Padding="8,4" Margin="0,0,4,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="EngineBtn_Click" />
                <Button Content="Kotobank" Tag="kotobank" Padding="8,4" Margin="0,0,4,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="EngineBtn_Click" />
                <Button Content="Weblio" Tag="weblio" Padding="8,4" Margin="0,0,4,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="EngineBtn_Click" />
                <Button Content="Pixiv百科" Tag="pixiv" Padding="8,4" Margin="0,0,4,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="EngineBtn_Click" />
                <Button Content="Wiki" Tag="wiki" Padding="8,4" Margin="0,0,8,0" Background="#2B2D31" Foreground="#EEE" BorderThickness="0" Click="EngineBtn_Click" />
                <Button Content="加载Yomitan" Padding="8,4" Background="#3B3D42" Foreground="#8AB4F8" BorderThickness="0" Click="LoadYomitanBtn_Click" />
            </StackPanel>

            <TextBox x:Name="SearchBox" VerticalContentAlignment="Center" Padding="8,0"
                     Background="#111214" Foreground="#FFFFFF" CaretBrush="#FFFFFF"
                     BorderBrush="#3F4147" BorderThickness="1" FontSize="14"
                     KeyDown="SearchBox_KeyDown" />
        </DockPanel>

        <Grid Grid.Row="1">
            <Grid.ColumnDefinitions>
                <ColumnDefinition Width="460" MinWidth="260" />
                <ColumnDefinition Width="4" />
                <ColumnDefinition Width="*" MinWidth="300" />
            </Grid.ColumnDefinitions>
            <wv2:WebView2 x:Name="YomitanView" Grid.Column="0" />
            <GridSplitter Grid.Column="1" Width="4" HorizontalAlignment="Stretch" Background="#33353A" />
            <wv2:WebView2 x:Name="WebPane" Grid.Column="2" />
        </Grid>
    </Grid>
</Window>
'@

Write-File $appDir "DictBrowserWindow.xaml.cs" @'
using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class DictBrowserWindow : Window
    {
        private Task _initTask;
        private string _yomitanId = "";
        private string _currentWord = "";
        private string _currentEngine = "google";
        private long _lastGameHwnd;
        private bool _allowClose;

        public DictBrowserWindow()
        {
            InitializeComponent();
            _currentEngine = SharedWebViewEnv.Config.DefaultEngine ?? "google";
            PreviewKeyDown += (s, e) =>
            {
                if (e.Key == Key.Escape) { e.Handled = true; ReturnToGame(); }
            };
        }

        public void ForceClose() { _allowClose = true; Close(); }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_allowClose) { e.Cancel = true; ReturnToGame(); return; }
            base.OnClosing(e);
        }

        public async Task EnsureInitializedAsync()
        {
            _initTask ??= InitAsync();
            await _initTask;
        }

        private async Task InitAsync()
        {
            var env = await SharedWebViewEnv.GetAsync();
            await YomitanView.EnsureCoreWebView2Async(env);
            await WebPane.EnsureCoreWebView2Async(env);
            WebPane.CoreWebView2.NewWindowRequested += (s, e) => { e.Handled = true; WebPane.CoreWebView2.Navigate(e.Uri); };
            _yomitanId = await SharedWebViewEnv.EnsureYomitanAsync(YomitanView.CoreWebView2.Profile);
            if (string.IsNullOrEmpty(_yomitanId)) ShowYomitanHint();
        }

        private void ShowYomitanHint()
        {
            YomitanView.CoreWebView2.NavigateToString(@"
<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>body{background:#1e1f22;color:#d0d4da;font-family:'Yu Gothic UI',sans-serif;padding:20px;line-height:1.7}
code{background:#2b2d31;padding:2px 6px;border-radius:4px;color:#8ab4f8}</style></head>
<body><h3>尚未加载 Yomitan</h3>
<p>把解压后的 Yomitan 文件夹放到 <code>yomitan</code> 目录，或点右上角 <b>「加载Yomitan」</b> 选择 <code>manifest.json</code>。</p></body></html>");
        }

        private string BuildEngineUrl(string engine, string word)
        {
            string q = Uri.EscapeDataString(word);
            return engine switch
            {
                "kotobank" => $"https://kotobank.jp/word/{q}",
                "weblio" => $"https://www.weblio.jp/content/{q}",
                "pixiv" => $"https://dic.pixiv.net/a/{q}",
                "wiki" => $"https://ja.wikipedia.org/wiki/{q}",
                _ => $"https://www.google.co.jp/search?q={q}&udm=14",
            };
        }

        public async Task LookupAsync(string word, long gameHwnd)
        {
            if (gameHwnd != 0) _lastGameHwnd = gameHwnd;
            word = (word ?? "").Trim();
            _currentWord = word;
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            await EnsureInitializedAsync();
            if (string.IsNullOrEmpty(word)) return;
            SearchBox.Text = word;
            if (!string.IsNullOrEmpty(_yomitanId))
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(word)}");
            else
                ShowYomitanHint();
            WebPane.CoreWebView2.Navigate(BuildEngineUrl(_currentEngine, word));
        }

        public async Task PromptLoadYomitanAsync()
        {
            Show(); Activate();
            await EnsureInitializedAsync();
            var dlg = new OpenFileDialog { Title = "选择 Yomitan 目录下的 manifest.json", Filter = "manifest.json|manifest.json" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                _yomitanId = await SharedWebViewEnv.LoadYomitanFromDirAsync(YomitanView.CoreWebView2.Profile, Path.GetDirectoryName(dlg.FileName));
                string url = string.IsNullOrEmpty(_currentWord)
                    ? $"chrome-extension://{_yomitanId}/search.html"
                    : $"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(_currentWord)}";
                YomitanView.CoreWebView2.Navigate(url);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "加载 Yomitan 失败", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void ReturnToGame() { Hide(); if (_lastGameHwnd != 0) Win32.Restore(_lastGameHwnd); }
        private void BackGameBtn_Click(object sender, RoutedEventArgs e) => ReturnToGame();
        private void NavBack_Click(object sender, RoutedEventArgs e) { if (WebPane.CoreWebView2?.CanGoBack == true) WebPane.CoreWebView2.GoBack(); }
        private void NavFwd_Click(object sender, RoutedEventArgs e) { if (WebPane.CoreWebView2?.CanGoForward == true) WebPane.CoreWebView2.GoForward(); }
        private void NavReload_Click(object sender, RoutedEventArgs e) => WebPane.CoreWebView2?.Reload();
        private void SearchBox_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; _ = LookupAsync(SearchBox.Text, _lastGameHwnd); } }
        private void EngineBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string eng)
            {
                _currentEngine = eng;
                SharedWebViewEnv.Config.DefaultEngine = eng;
                SharedWebViewEnv.SaveConfig();
                if (!string.IsNullOrEmpty(_currentWord) && WebPane.CoreWebView2 != null)
                    WebPane.CoreWebView2.Navigate(BuildEngineUrl(eng, _currentWord));
            }
        }
        private async void LoadYomitanBtn_Click(object sender, RoutedEventArgs e) => await PromptLoadYomitanAsync();
    }
}
'@

Write-File $appDir "OverlayWindow.xaml" @'
<Window x:Class="LunaShell.OverlayWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:wv2="clr-namespace:Microsoft.Web.WebView2.Wpf;assembly=Microsoft.Web.WebView2.Wpf"
        Title="LunaShell Overlay"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        Topmost="True"
        ShowInTaskbar="False"
        ResizeMode="NoResize"
        Width="520" Height="100">
    <Grid Background="Transparent">
        <wv2:WebView2CompositionControl x:Name="OverlayView" />
    </Grid>
</Window>
'@

Write-File $appDir "OverlayWindow.xaml.cs" @'
using System;
using System.Drawing;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public partial class OverlayWindow : Window
    {
        private HookManager _hook;
        private HookSelectWindow _hookWin;
        private DictBrowserWindow _dictWin;
        private long _gameHwnd;
        private double _dragStartLeft;
        private double _dragStartTop;

        private const string OverlayHtml = @"
<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>
  * { box-sizing: border-box; }
  html, body { margin: 0; padding: 0; background: transparent; overflow: hidden; font-family: 'Yu Gothic UI', 'Meiryo', 'Noto Sans JP', sans-serif; }
  #root { display: inline-flex; align-items: flex-start; gap: 4px; padding: 2px; }
  #bar { display: flex; flex-direction: column; gap: 2px; width: 28px; padding: 3px 2px; background: rgba(20,22,26,0.72); border-radius: 6px; flex-shrink: 0; user-select: none; }
  .btn { width: 24px; height: 24px; display: flex; align-items: center; justify-content: center; font-size: 13px; color: #dbe4ff; border-radius: 4px; cursor: pointer; }
  .btn:hover { background: rgba(255,255,255,0.18); }
  #drag { cursor: move; }
  #close:hover { background: rgba(220,53,69,0.85); color: #fff; }
  #text-wrap { position: relative; }
  #text { display: inline-block; min-width: 140px; max-width: 960px; padding: 6px 12px; border-radius: 6px; background: rgba(68,66,52,0.78); color: #fff; font-size: 28px; font-weight: 700; line-height: 1.35; white-space: pre-wrap; word-break: break-word; -webkit-text-stroke: 1.2px #000; paint-order: stroke fill; user-select: text; }
  #bubble { display: none; position: absolute; right: 6px; bottom: 6px; padding: 2px 8px; font-size: 13px; border-radius: 99px; background: #1a73e8; color: #fff; cursor: pointer; user-select: none; box-shadow: 0 2px 8px rgba(0,0,0,0.4); }
</style></head>
<body>
<div id='root'>
  <div id='bar'>
    <div id='drag' class='btn' title='拖动窗口'>⠿</div>
    <div id='hook' class='btn' title='选择游戏 / Hook线程'>🔌</div>
    <div id='shot' class='btn' title='截图 (Alt+Shift+S)'>📷</div>
    <div id='dict' class='btn' title='打开查词浏览器'>📖</div>
    <div id='yomi' class='btn' title='加载 Yomitan'>⚙</div>
    <div id='close' class='btn' title='退出'>✕</div>
  </div>
  <div id='text-wrap'>
    <div id='text'>点左侧 🔌 附加游戏</div>
    <div id='bubble'>查</div>
  </div>
</div>
<script>
  const send = obj => window.chrome.webview.postMessage(obj);
  const textEl = document.getElementById('text');
  const rootEl = document.getElementById('root');
  const bubble = document.getElementById('bubble');

  let dragging = false, sx = 0, sy = 0;
  document.getElementById('drag').addEventListener('mousedown', e => { dragging = true; sx = e.screenX; sy = e.screenY; send({ action: 'drag_start' }); e.preventDefault(); });
  window.addEventListener('mousemove', e => { if (dragging) send({ action: 'drag_move', dx: e.screenX - sx, dy: e.screenY - sy }); });
  window.addEventListener('mouseup', () => { if (!dragging) return; dragging = false; send({ action: 'drag_end' }); });

  document.getElementById('hook').onclick = () => send({ action: 'open_hook' });
  document.getElementById('shot').onclick = () => send({ action: 'screenshot' });
  document.getElementById('dict').onclick = () => send({ action: 'open_dict' });
  document.getElementById('yomi').onclick = () => send({ action: 'load_yomitan' });
  document.getElementById('close').onclick = () => send({ action: 'exit' });

  const currentSel = () => (window.getSelection()?.toString() || '').trim();
  document.addEventListener('mouseup', () => { bubble.style.display = currentSel() ? 'block' : 'none'; });
  bubble.addEventListener('click', e => { e.stopPropagation(); const sel = currentSel(); if (!sel) return; bubble.style.display = 'none'; send({ action: 'lookup', word: sel }); });
  document.addEventListener('keydown', e => { if (e.ctrlKey && e.key.toLowerCase() === 'c') { const sel = currentSel(); if (sel) send({ action: 'lookup', word: sel }); } });

  let lastW = 0, lastH = 0;
  new ResizeObserver(() => {
    const r = rootEl.getBoundingClientRect();
    const w = Math.ceil(r.width) + 6, h = Math.ceil(r.height) + 6;
    if (w !== lastW || h !== lastH) { lastW = w; lastH = h; send({ action: 'resize', w, h }); }
  }).observe(rootEl);

  window.chrome.webview.addEventListener('message', e => {
    if (e.data && e.data.type === 'text') { textEl.textContent = e.data.text; bubble.style.display = 'none'; }
  });
</script>
</body></html>";

        public OverlayWindow()
        {
            InitializeComponent();
            Left = SharedWebViewEnv.Config.OverlayLeft;
            Top = SharedWebViewEnv.Config.OverlayTop;
            Loaded += async (_, __) => await InitAsync();
            Closed += (_, __) =>
            {
                _hookWin?.ForceClose();
                _dictWin?.ForceClose();
                _hook?.Dispose();
                SharedWebViewEnv.Config.OverlayLeft = Left;
                SharedWebViewEnv.Config.OverlayTop = Top;
                SharedWebViewEnv.SaveConfig();
            };
        }

        private async Task InitAsync()
        {
            OverlayView.DefaultBackgroundColor = Color.Transparent;
            var env = await SharedWebViewEnv.GetAsync();
            await OverlayView.EnsureCoreWebView2Async(env);
            await SharedWebViewEnv.EnsureYomitanAsync(OverlayView.CoreWebView2.Profile);
            OverlayView.CoreWebView2.WebMessageReceived += OnWebMessage;
            OverlayView.CoreWebView2.NavigateToString(OverlayHtml);

            _dictWin = new DictBrowserWindow();
            _hook = new HookManager();
            _hookWin = new HookSelectWindow(
                _hook,
                (text, hwnd) =>
                {
                    if (hwnd != 0) _gameHwnd = hwnd;
                    if (OverlayView.CoreWebView2 != null)
                        OverlayView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "text", text }));
                },
                hwnd => { if (hwnd != 0) _gameHwnd = hwnd; }
            );
            _hook.InitHost64();
        }

        private async void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                var root = doc.RootElement;
                switch (root.GetProperty("action").GetString())
                {
                    case "resize":
                        Width = Math.Max(120, Math.Min(root.GetProperty("w").GetDouble(), SystemParameters.VirtualScreenWidth));
                        Height = Math.Max(48, Math.Min(root.GetProperty("h").GetDouble(), SystemParameters.VirtualScreenHeight));
                        break;
                    case "drag_start": _dragStartLeft = Left; _dragStartTop = Top; break;
                    case "drag_move":
                        Left = _dragStartLeft + root.GetProperty("dx").GetDouble();
                        Top = _dragStartTop + root.GetProperty("dy").GetDouble();
                        break;
                    case "drag_end":
                        SharedWebViewEnv.Config.OverlayLeft = Left;
                        SharedWebViewEnv.Config.OverlayTop = Top;
                        SharedWebViewEnv.SaveConfig();
                        break;
                    case "open_hook": _hookWin.Show(); _hookWin.Activate(); break;
                    case "screenshot": Win32.SendAltShiftS(); break;
                    case "open_dict": await _dictWin.LookupAsync("", _gameHwnd); break;
                    case "load_yomitan": await _dictWin.PromptLoadYomitanAsync(); break;
                    case "lookup":
                        string word = root.GetProperty("word").GetString() ?? "";
                        if (!string.IsNullOrWhiteSpace(word))
                        {
                            try { Clipboard.SetText(word); } catch { }
                            Win32.Minimize(_gameHwnd);
                            await _dictWin.LookupAsync(word, _gameHwnd);
                        }
                        break;
                    case "exit": Application.Current.Shutdown(); break;
                }
            }
            catch { }
        }
    }
}
'@

# ==================== 编译发布 ====================
$hasX86Rt = Test-Path "C:\Program Files (x86)\dotnet\shared\Microsoft.NETCore.App"
$bridgeSC = if ($hasX86Rt) { "false" } else { "true" }
Write-Host "编译 LunaHookBridge32.exe (x86, self-contained=$bridgeSC)..." -ForegroundColor Cyan
dotnet publish (Join-Path $bridgeDir "LunaHookBridge32.csproj") -c Release -r win-x86 --self-contained $bridgeSC -o $outDir

$appCsproj = Join-Path $appDir "LunaShell.csproj"
Write-Host "安装 Microsoft.Web.WebView2..." -ForegroundColor Cyan
dotnet add $appCsproj package Microsoft.Web.WebView2

Write-Host "编译 LunaShell.exe (x64 WPF + WebView2)..." -ForegroundColor Cyan
dotnet publish $appCsproj -c Release -r win-x64 --self-contained false -o $outDir

# 自动尝试复制现有的 LunaHook 4 个核心 DLL
$dllCandidates = @(
    (Join-Path $baseDir "LunaHook"),
    "C:\tool\LunaTranslator_x64_win10\files\LunaHook"
)
$copied = $false
foreach ($src in $dllCandidates) {
    if (Test-Path (Join-Path $src "LunaHost32.dll")) {
        Copy-Item -Path (Join-Path $src "LunaHost*.dll") -Destination $hookOutDir -Force
        Copy-Item -Path (Join-Path $src "LunaHook*.dll") -Destination $hookOutDir -Force
        $copied = $true
        Write-Host "已自动复制 LunaHost/LunaHook DLL 自: $src" -ForegroundColor Green
        break
    }
}

Write-Host ""
Write-Host "完成！直接运行: $(Join-Path $outDir 'LunaShell.exe')" -ForegroundColor Green
if (-not $copied) {
    Write-Host "请把 LunaHost32.dll、LunaHost64.dll、LunaHook32.dll、LunaHook64.dll 放入: $hookOutDir" -ForegroundColor Yellow
}
Write-Host "把解压后的 Yomitan 文件夹放到 $outDir\yomitan\ 即可自动加载。" -ForegroundColor Yellow