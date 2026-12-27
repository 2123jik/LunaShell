using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LunaHookCore;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LunaShell
{
    public static class MagpieInterop
    {
        public const string MagpieWindowClass = "Window_Magpie_967EB565-6F73-4E94-AE53-00CC42592A22";
        public static readonly uint WM_MAGPIE_SCALINGCHANGED = PInvoke.RegisterWindowMessage("MagpieScalingChanged");

        private const long WS_EX_NOACTIVATE = 0x08000000L;

        public static unsafe void AllowMagpieMessages(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || WM_MAGPIE_SCALINGCHANGED == 0) return;
            try
            {
                PInvoke.ChangeWindowMessageFilterEx(
                    new HWND(hwnd),
                    WM_MAGPIE_SCALINGCHANGED,
                    WINDOW_MESSAGE_FILTER_ACTION.MSGFLT_ALLOW,
                    null);
            }
            catch { }
        }

        public static unsafe IntPtr FindMagpieWindow() => (IntPtr)PInvoke.FindWindow(MagpieWindowClass, null).Value;

        public static bool IsMagpieScaling() => !PInvoke.FindWindow(MagpieWindowClass, null).IsNull;

        public static void EnsureTopmostNoActivate(IntPtr hwnd)
        {
            var h = new HWND(hwnd);
            if (h.IsNull || !PInvoke.IsWindow(h)) return;
            PInvoke.SetWindowPos(
                h, new HWND(new IntPtr(-1)), 0, 0, 0, 0,
                SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
        }

        public static void SetNoActivate(IntPtr hwnd, bool enable)
        {
            var h = new HWND(hwnd);
            if (h.IsNull || !PInvoke.IsWindow(h)) return;
            long style = PInvoke.GetWindowLongPtr(h, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
            if (enable) style |= WS_EX_NOACTIVATE;
            else style &= ~WS_EX_NOACTIVATE;
            PInvoke.SetWindowLongPtr(h, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (nint)style);
        }

        public static string DetectMagpiePath()
        {
            var cfg = SharedWebViewEnv.Config.MagpiePath;
            if (!string.IsNullOrWhiteSpace(cfg) && File.Exists(cfg))
                return cfg;
            try
            {
                var procs = Process.GetProcessesByName("Magpie");
                try
                {
                    foreach (var p in procs)
                    {
                        string exe = NativeInjector.GetProcessExePath((uint)p.Id);
                        if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
                            return exe;
                    }
                }
                finally
                {
                    foreach (var p in procs) p.Dispose();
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

            var runningMagpie = Process.GetProcessesByName("Magpie");
            bool magpieRunning = runningMagpie.Length > 0;
            foreach (var p in runningMagpie) p.Dispose();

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
                    using var _ = Process.Start(new ProcessStartInfo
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