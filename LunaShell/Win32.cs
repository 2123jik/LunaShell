using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using LunaHookCore;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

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
        private const long WS_EX_TRANSPARENT = 0x00000020L;
        private const long WS_EX_LAYERED = 0x00080000L;
        private const uint LWA_ALPHA = 0x00000002;

        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);
        private const byte VK_MENU = 0x12;
        private const byte VK_CONTROL = 0x11;
        private const byte VK_SHIFT = 0x10;
        private const byte VK_LWIN = 0x5B;

        public static bool IsWindow(IntPtr hWnd) => PInvoke.IsWindow(new HWND(hWnd));
        public static bool IsIconic(IntPtr hWnd) => PInvoke.IsIconic(new HWND(hWnd));

        public static void Minimize(long hwnd)
        {
            var h = new HWND(new IntPtr(hwnd));
            if (hwnd != 0 && PInvoke.IsWindow(h))
                PInvoke.ShowWindow(h, SHOW_WINDOW_CMD.SW_MINIMIZE);
        }

        public static void Restore(long hwnd)
        {
            var h = new HWND(new IntPtr(hwnd));
            if (hwnd == 0 || !PInvoke.IsWindow(h)) return;
            if (PInvoke.IsIconic(h)) PInvoke.ShowWindow(h, SHOW_WINDOW_CMD.SW_RESTORE);
            PInvoke.BringWindowToTop(h);
            PInvoke.SetForegroundWindow(h);
        }

        public static void SetClickThrough(IntPtr hwnd, bool enable)
        {
            var h = new HWND(hwnd);
            if (h.IsNull || !PInvoke.IsWindow(h)) return;
            long style = PInvoke.GetWindowLongPtr(h, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
            if (enable)
            {
                style |= WS_EX_TRANSPARENT | WS_EX_LAYERED;
                PInvoke.SetWindowLongPtr(h, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (nint)style);
                SetLayeredWindowAttributes(hwnd, 0, 255, LWA_ALPHA);
            }
            else
            {
                style &= ~(WS_EX_TRANSPARENT | WS_EX_LAYERED);
                PInvoke.SetWindowLongPtr(h, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (nint)style);
            }
        }

        public static unsafe long FindWindowByPid(uint targetPid)
        {
            long titled = 0, untitled = 0;
            PInvoke.EnumWindows((hwnd, _) =>
            {
                if (!PInvoke.IsWindowVisible(hwnd)) return true;
                uint pid = 0;
                PInvoke.GetWindowThreadProcessId(hwnd, &pid);
                if (pid != targetPid) return true;
                if (PInvoke.GetWindowTextLength(hwnd) > 0) { titled = ((IntPtr)hwnd.Value).ToInt64(); return false; }
                if (untitled == 0) untitled = ((IntPtr)hwnd.Value).ToInt64();
                return true;
            }, 0);
            return titled != 0 ? titled : untitled;
        }

        public static void SendShortcut(string shortcut) => Task.Run(() => SendShortcutSync(shortcut, 50));

        private static bool IsExtendedKey(uint vk) =>
            vk is 0x21 or 0x22 or 0x23 or 0x24 or 0x25 or 0x26 or 0x27 or 0x28 or 0x2C or 0x2D or 0x2E or 0x5B or 0x5C or 0xA3 or 0xA5;

        private static void SendKeyVk(byte vk, bool up)
        {
            byte scan = (byte)PInvoke.MapVirtualKey(vk, MAP_VIRTUAL_KEY_TYPE.MAPVK_VK_TO_VSC);
            KEYBD_EVENT_FLAGS flags = (IsExtendedKey(vk) ? KEYBD_EVENT_FLAGS.KEYEVENTF_EXTENDEDKEY : 0) |
                                      (up ? KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP : 0);
            PInvoke.keybd_event(vk, scan, flags, 0);
        }

        public static void SendShortcutSync(string shortcut, int holdMs = 60)
        {
            if (!GlobalHotkeyHelper.TryParseShortcut(shortcut, out uint mods, out uint vk))
                return;

            if ((mods & 2) == 0 && (PInvoke.GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0) SendKeyVk(VK_CONTROL, true);
            if ((mods & 1) == 0 && (PInvoke.GetAsyncKeyState(VK_MENU) & 0x8000) != 0) SendKeyVk(VK_MENU, true);
            if ((mods & 4) == 0 && (PInvoke.GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0) SendKeyVk(VK_SHIFT, true);
            if ((mods & 8) == 0 && (PInvoke.GetAsyncKeyState(VK_LWIN) & 0x8000) != 0) SendKeyVk(VK_LWIN, true);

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

        public static unsafe List<WindowProcessInfo> ListWindowedProcesses()
        {
            uint myPid = (uint)Environment.ProcessId;
            var seen = new HashSet<uint>();
            var list = new List<WindowProcessInfo>();
            PInvoke.EnumWindows((hwnd, _) =>
            {
                if (!PInvoke.IsWindowVisible(hwnd)) return true;
                int len = PInvoke.GetWindowTextLength(hwnd);
                if (len <= 0) return true;
                uint pid = 0;
                PInvoke.GetWindowThreadProcessId(hwnd, &pid);
                if (pid == 0 || pid == myPid || !seen.Add(pid)) return true;
                Span<char> buf = len <= 256 ? stackalloc char[len + 1] : new char[len + 1];
                int copied = PInvoke.GetWindowText(hwnd, buf);
                if (copied <= 0) return true;
                string title = new string(buf[..copied]);
                if (string.IsNullOrWhiteSpace(title)) return true;
                string exePath = NativeInjector.GetProcessExePath(pid);
                string exeName = string.IsNullOrEmpty(exePath) ? $"pid_{pid}" : Path.GetFileName(exePath);
                list.Add(new WindowProcessInfo
                {
                    Pid = pid,
                    Hwnd = ((IntPtr)hwnd.Value).ToInt64(),
                    Is64Bit = NativeInjector.IsProcess64Bit(pid),
                    ExeName = exeName,
                    ExePath = exePath,
                    Title = title
                });
                return true;
            }, 0);
            return list;
        }
    }
}