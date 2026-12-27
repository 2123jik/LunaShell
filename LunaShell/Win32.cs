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
        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TRANSPARENT = 0x00000020L;
        private const long WS_EX_LAYERED = 0x00080000L;
        private const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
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
        [DllImport("user32.dll")]
        private static extern uint MapVirtualKeyW(uint uCode, uint uMapType);
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        internal static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        internal static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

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
            long titled = 0, untitled = 0;
            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;
                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid != targetPid) return true;
                if (GetWindowTextLengthW(hwnd) > 0) { titled = hwnd.ToInt64(); return false; }
                if (untitled == 0) untitled = hwnd.ToInt64();
                return true;
            }, IntPtr.Zero);
            return titled != 0 ? titled : untitled;
        }

        public static void SendShortcut(string shortcut) => Task.Run(() => SendShortcutSync(shortcut, 50));

        private static bool IsExtendedKey(uint vk) =>
            vk is 0x21 or 0x22 or 0x23 or 0x24 or 0x25 or 0x26 or 0x27 or 0x28 or 0x2C or 0x2D or 0x2E or 0x5B or 0x5C or 0xA3 or 0xA5;

        private static void SendKeyVk(byte vk, bool up)
        {
            byte scan = (byte)MapVirtualKeyW(vk, 0);
            uint flags = (IsExtendedKey(vk) ? KEYEVENTF_EXTENDEDKEY : 0u) | (up ? KEYEVENTF_KEYUP : 0u);
            keybd_event(vk, scan, flags, UIntPtr.Zero);
        }

        public static void SendShortcutSync(string shortcut, int holdMs = 60)
        {
            if (!GlobalHotkeyHelper.TryParseShortcut(shortcut, out uint mods, out uint vk))
                return;

            if ((mods & 2) == 0 && (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0) SendKeyVk(VK_CONTROL, true);
            if ((mods & 1) == 0 && (GetAsyncKeyState(VK_MENU) & 0x8000) != 0) SendKeyVk(VK_MENU, true);
            if ((mods & 4) == 0 && (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0) SendKeyVk(VK_SHIFT, true);
            if ((mods & 8) == 0 && (GetAsyncKeyState(VK_LWIN) & 0x8000) != 0) SendKeyVk(VK_LWIN, true);

            var pressed = new List<byte>();
            if ((mods & 2) != 0) pressed.Add(VK_CONTROL);
            if ((mods & 1) != 0) pressed.Add(VK_MENU);
            if ((mods & 4) != 0) pressed.Add(VK_SHIFT);
            if ((mods & 8) != 0) pressed.Add(VK_LWIN);

            foreach (byte b in pressed) SendKeyVk(b, false);
            SendKeyVk((byte)vk, false);
            Thread.Sleep(holdMs);
            SendKeyVk((byte)vk, true);
            for (int i = pressed.Count - 1; i >= 0; i--)
                SendKeyVk(pressed[i], true);
        }

        public static void SendAltShiftS() => SendShortcut(SharedWebViewEnv.Config.ScreenshotSendKey);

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