using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using LunaHookCore;

namespace LunaShell
{
    public static class MagpieInterop
    {
        public const string MagpieWindowClass = "Window_Magpie_967EB565-6F73-4E94-AE53-00CC42592A22";
        public static readonly uint WM_MAGPIE_SCALINGCHANGED = RegisterWindowMessageW("MagpieScalingChanged");

        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_NOACTIVATE = 0x08000000L;
        private const uint MSGFLT_ADD = 1;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;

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
            if (hwnd == IntPtr.Zero || !Win32.IsWindow(hwnd)) return;
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        public static void SetNoActivate(IntPtr hwnd, bool enable)
        {
            if (hwnd == IntPtr.Zero || !Win32.IsWindow(hwnd)) return;
            long style = Win32.GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            if (enable) style |= WS_EX_NOACTIVATE;
            else style &= ~WS_EX_NOACTIVATE;
            Win32.SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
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

        public static async Task<bool> TriggerMagpieAsync(long gameHwnd, Action<string> log = null)
        {
            string hotkey = SharedWebViewEnv.Config.MagpieHotkey;
            if (string.IsNullOrWhiteSpace(hotkey)) hotkey = "Win+Shift+A";

            if (Process.GetProcessesByName("Magpie").Length == 0)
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

            if (gameHwnd != 0 && Win32.IsWindow(new IntPtr(gameHwnd)))
            {
                Win32.Restore(gameHwnd);
                await Task.Delay(140);
            }

            await Task.Run(() => Win32.SendShortcutSync(hotkey));
            log?.Invoke($"[Magpie] 已发送缩放热键: {hotkey}");
            return true;
        }
    }
}