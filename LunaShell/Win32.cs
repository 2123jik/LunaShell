using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
        public const string MagpieWindowClass = "Window_Magpie_967EB565-6F73-4E94-AE53-00CC42592A22";
        public static readonly uint WM_MAGPIE_SCALINGCHANGED = RegisterWindowMessageW("MagpieScalingChanged");
        public const string MagpieWindowClass = "Window_Magpie_967EB565-6F73-4E94-AE53-00CC42592A22";
        public static readonly uint WM_MAGPIE_SCALINGCHANGED = RegisterWindowMessageW("MagpieScalingChanged");
        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TRANSPARENT = 0x00000020L;
        private const long WS_EX_LAYERED = 0x00080000L;
        private const long WS_EX_NOACTIVATE = 0x08000000L;
        private const uint MSGFLT_ADD = 1;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const long WS_EX_NOACTIVATE = 0x08000000L;
        private const uint MSGFLT_ADD = 1;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const byte VK_MENU = 0x12;
        private const byte VK_CONTROL = 0x11;
        private const byte VK_SHIFT = 0x10;
        private const byte VK_LWIN = 0x5B;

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

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint RegisterWindowMessageW(string lpString);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr FindWindowW(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool ChangeWindowMessageFilterEx(IntPtr hWnd, uint message, uint action, IntPtr pChangeFilterStruct);

        public static void AllowMagpieMessages(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || WM_MAGPIE_SCALINGCHANGED == 0) return;
            try { ChangeWindowMessageFilterEx(hwnd, WM_MAGPIE_SCALINGCHANGED, MSGFLT_ADD, IntPtr.Zero); } catch { }
        }

        public static IntPtr FindMagpieWindow() => FindWindowW(MagpieWindowClass, null);

        public static bool IsMagpieScaling() => FindMagpieWindow() != IntPtr.Zero;

        public static void EnsureTopmostNoActivate(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        public static void SetNoActivate(IntPtr hwnd, bool enable)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            if (enable)
                style |= WS_EX_NOACTIVATE;
            else
                style &= ~WS_EX_NOACTIVATE;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
        }

        public static string DetectMagpiePath()
        {
            var cfg = SharedWebViewEnv.Config.MagpiePath;
            if (!string.IsNullOrWhiteSpace(cfg) && File.Exists(cfg))
                return cfg;

            try
            {
                foreach (var p in Process.GetProcessesByName("Magpie"))
                {
                    string exe = NativeInjector.GetProcessExePath((uint)p.Id);
                    if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
                        return exe;
                }
            }
            catch { }

            string[] candidates =
            {
                Path.Combine(AppContext.BaseDirectory, "Magpie", "Magpie.exe"),
                Path.Combine(AppContext.BaseDirectory, "Magpie.exe"),
                @"C:\tool\Magpie\Magpie.exe",
                @"C:\Tools\Magpie\Magpie.exe",
                @"C:\Program Files\Magpie\Magpie.exe",
                @"C:\Program Files (x86)\Magpie\Magpie.exe"
            };
            return candidates.FirstOrDefault(File.Exists) ?? "";
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint RegisterWindowMessageW(string lpString);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr FindWindowW(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool ChangeWindowMessageFilterEx(IntPtr hWnd, uint message, uint action, IntPtr pChangeFilterStruct);

        public static void AllowMagpieMessages(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || WM_MAGPIE_SCALINGCHANGED == 0) return;
            try { ChangeWindowMessageFilterEx(hwnd, WM_MAGPIE_SCALINGCHANGED, MSGFLT_ADD, IntPtr.Zero); } catch { }
        }

        public static IntPtr FindMagpieWindow() => FindWindowW(MagpieWindowClass, null);

        public static bool IsMagpieScaling() => FindMagpieWindow() != IntPtr.Zero;

        public static void EnsureTopmostNoActivate(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        public static void SetNoActivate(IntPtr hwnd, bool enable)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            if (enable)
                style |= WS_EX_NOACTIVATE;
            else
                style &= ~WS_EX_NOACTIVATE;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
        }

        public static string DetectMagpiePath()
        {
            var cfg = SharedWebViewEnv.Config.MagpiePath;
            if (!string.IsNullOrWhiteSpace(cfg) && File.Exists(cfg))
                return cfg;

            try
            {
                foreach (var p in Process.GetProcessesByName("Magpie"))
                {
                    string exe = NativeInjector.GetProcessExePath((uint)p.Id);
                    if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
                        return exe;
                }
            }
            catch { }

            string[] candidates =
            {
                Path.Combine(AppContext.BaseDirectory, "Magpie", "Magpie.exe"),
                Path.Combine(AppContext.BaseDirectory, "Magpie.exe"),
                @"C:\tool\Magpie\Magpie.exe",
                @"C:\Tools\Magpie\Magpie.exe",
                @"C:\Program Files\Magpie\Magpie.exe",
                @"C:\Program Files (x86)\Magpie\Magpie.exe"
            };
            return candidates.FirstOrDefault(File.Exists) ?? "";
        }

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

        public static void SetClickThrough(IntPtr hwnd, bool enable)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            if (enable)
                style |= WS_EX_TRANSPARENT | WS_EX_LAYERED;
            else
                style &= ~WS_EX_TRANSPARENT;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
        }

        public static long FindWindowByPid(uint targetPid)
        {
            long titled = 0;
            long untitled = 0;
            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;
                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid != targetPid) return true;
                if (GetWindowTextLengthW(hwnd) > 0)
                {
                    titled = hwnd.ToInt64();
                    return false;
                }
                if (untitled == 0) untitled = hwnd.ToInt64();
                return true;
            }, IntPtr.Zero);
            return titled != 0 ? titled : untitled;
        }

        public static void SendShortcut(string shortcut)
        {
            if (!GlobalHotkeyHelper.TryParseShortcut(shortcut, out uint mods, out uint vk))
                return;
            Task.Run(() =>
            {
                var pressed = new List<byte>();
                if ((mods & 2) != 0) pressed.Add(VK_CONTROL);
                if ((mods & 1) != 0) pressed.Add(VK_MENU);
                if ((mods & 4) != 0) pressed.Add(VK_SHIFT);
                if ((mods & 8) != 0) pressed.Add(VK_LWIN);

                foreach (byte b in pressed) keybd_event(b, 0, 0, UIntPtr.Zero);
                keybd_event((byte)vk, 0, 0, UIntPtr.Zero);
                Thread.Sleep(50);
                keybd_event((byte)vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                for (int i = pressed.Count - 1; i >= 0; i--)
                    keybd_event(pressed[i], 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            });
        }

        public static void SendAltShiftS() => SendShortcut(SharedWebViewEnv.Config.ScreenshotSendKey);

        public static void SendShortcutSync(string shortcut)
        {
            if (!GlobalHotkeyHelper.TryParseShortcut(shortcut, out uint mods, out uint vk))
                return;
            var pressed = new List<byte>();
            if ((mods & 2) != 0) pressed.Add(VK_CONTROL);
            if ((mods & 1) != 0) pressed.Add(VK_MENU);
            if ((mods & 4) != 0) pressed.Add(VK_SHIFT);
            if ((mods & 8) != 0) pressed.Add(VK_LWIN);

            foreach (byte b in pressed) keybd_event(b, 0, 0, UIntPtr.Zero);
            keybd_event((byte)vk, 0, 0, UIntPtr.Zero);
            Thread.Sleep(60);
            keybd_event((byte)vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            for (int i = pressed.Count - 1; i >= 0; i--)
                keybd_event(pressed[i], 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static async Task<bool> TriggerMagpieAsync(long gameHwnd, Action<string> log = null)
        {
            string hotkey = SharedWebViewEnv.Config.MagpieHotkey;
            if (string.IsNullOrWhiteSpace(hotkey)) hotkey = "Win+Shift+A";

            bool magpieRunning = Process.GetProcessesByName("Magpie").Length > 0;
            if (!magpieRunning)
            {
                string path = DetectMagpiePath();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    log?.Invoke("[Magpie] 未检测到运行中的 Magpie，且未配置 Magpie.exe 路径");
                    return false;
                }
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = path,
                        WorkingDirectory = Path.GetDirectoryName(path) ?? AppContext.BaseDirectory,
                        WindowStyle = ProcessWindowStyle.Minimized,
                        UseShellExecute = true
                    });
                    log?.Invoke($"[Magpie] 已启动 {path}");
                    await Task.Delay(900);
                }
                catch (Exception ex)
                {
                    log?.Invoke($"[Magpie] 启动失败: {ex.Message}");
                    return false;
                }
            }

            if (gameHwnd != 0 && IsWindow(new IntPtr(gameHwnd)))
            {
                Restore(gameHwnd);
                await Task.Delay(140);
            }

            await Task.Run(() => SendShortcutSync(hotkey));
            log?.Invoke($"[Magpie] 已发送缩放热键: {hotkey}");
            return true;
        }

        public static void SendShortcutSync(string shortcut)
        {
            if (!GlobalHotkeyHelper.TryParseShortcut(shortcut, out uint mods, out uint vk))
                return;
            var pressed = new List<byte>();
            if ((mods & 2) != 0) pressed.Add(VK_CONTROL);
            if ((mods & 1) != 0) pressed.Add(VK_MENU);
            if ((mods & 4) != 0) pressed.Add(VK_SHIFT);
            if ((mods & 8) != 0) pressed.Add(VK_LWIN);

            foreach (byte b in pressed) keybd_event(b, 0, 0, UIntPtr.Zero);
            keybd_event((byte)vk, 0, 0, UIntPtr.Zero);
            Thread.Sleep(60);
            keybd_event((byte)vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            for (int i = pressed.Count - 1; i >= 0; i--)
                keybd_event(pressed[i], 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static async Task<bool> TriggerMagpieAsync(long gameHwnd, Action<string> log = null)
        {
            string hotkey = SharedWebViewEnv.Config.MagpieHotkey;
            if (string.IsNullOrWhiteSpace(hotkey)) hotkey = "Win+Shift+A";

            bool magpieRunning = Process.GetProcessesByName("Magpie").Length > 0;
            if (!magpieRunning)
            {
                string path = DetectMagpiePath();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    log?.Invoke("[Magpie] 未检测到运行中的 Magpie，且未配置 Magpie.exe 路径");
                    return false;
                }
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = path,
                        WorkingDirectory = Path.GetDirectoryName(path) ?? AppContext.BaseDirectory,
                        WindowStyle = ProcessWindowStyle.Minimized,
                        UseShellExecute = true
                    });
                    log?.Invoke($"[Magpie] 已启动 {path}");
                    await Task.Delay(900);
                }
                catch (Exception ex)
                {
                    log?.Invoke($"[Magpie] 启动失败: {ex.Message}");
                    return false;
                }
            }

            if (gameHwnd != 0 && IsWindow(new IntPtr(gameHwnd)))
            {
                Restore(gameHwnd);
                await Task.Delay(140);
            }

            await Task.Run(() => SendShortcutSync(hotkey));
            log?.Invoke($"[Magpie] 已发送缩放热键: {hotkey}");
            return true;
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