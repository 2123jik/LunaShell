using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out POINT lpPoint);

        private static bool IsWindowAbove(IntPtr hwnd, IntPtr target)
        {
            if (hwnd == IntPtr.Zero || target == IntPtr.Zero) return true;
            IntPtr cur = hwnd;
            for (int i = 0; i < 64; i++)
            {
                cur = GetWindow(cur, 3); // GW_HWNDPREV
                if (cur == IntPtr.Zero) return true;
                if (cur == target) return false;
            }
            return true;
        }

        private bool IsCursorInSubtitleBox()
        {
            if (TextBoxBorder == null || !TextBoxBorder.IsVisible)
                return false;
            if (!GetCursorPos(out var pt)) return false;
            try
            {
                var local = TextBoxBorder.PointFromScreen(new Point(pt.X, pt.Y));
                return local.X >= 0 && local.Y >= 0 &&
                       local.X <= TextBoxBorder.ActualWidth &&
                       local.Y <= TextBoxBorder.ActualHeight;
            }
            catch
            {
                return false;
            }
        }

        private void ToggleMagpieScaling() => _ = TriggerMagpieInternalAsync();

        private async Task TriggerMagpieInternalAsync()
        {
            bool ok = await MagpieInterop.TriggerMagpieAsync(_gameHwnd, msg => _ = Dispatcher.BeginInvoke(() => AppLog.Write(msg)));
            if (!ok)
                _ = Dispatcher.BeginInvoke(() => ShowToast("未找到 Magpie，请在设置中心配置路径"));
            else
                _ = Dispatcher.BeginInvoke(() =>
                {
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                        MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
                });
        }

        private IntPtr OverlayWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            _wheelMonitor?.HandleWndProc(msg, lParam);
            const int WM_MOUSEACTIVATE = 0x0021;
            const int MA_ACTIVATE = 1;
            const int MA_NOACTIVATE = 3;
            const int VK_MENU = 0x12;

            if (msg == WM_MOUSEACTIVATE && _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                bool isAltDown = (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;
                if (!isAltDown && IsCursorInSubtitleBox())
                {
                    // 直接点击字幕区选词/复制：放行激活，并提前记住当前处于 Magpie 缩放态，方便查词 Esc 后自动恢复
                    _subtitleActivatedWhileMagpieAt = DateTime.UtcNow;
                    handled = true;
                    return new IntPtr(MA_ACTIVATE);
                }
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }

            if (MagpieInterop.WM_MAGPIE_SCALINGCHANGED != 0 && (uint)msg == MagpieInterop.WM_MAGPIE_SCALINGCHANGED)
            {
                long state = wParam.ToInt64();
                if (state == 1 || state == 2 || state == 3)
                {
                    _magpieScalingActive = true;
                    _subtitleActivatedWhileMagpieAt = DateTime.MinValue;
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                    {
                        Topmost = true;
                        // 不再加 WS_EX_NOACTIVATE，改由 WM_MOUSEACTIVATE 按点击区域精准分流
                        MagpieInterop.SetNoActivate(hwnd, false);
                        MagpieInterop.EnsureTopmostNoActivate(hwnd);
                        _ = Task.Delay(90).ContinueWith(delayTask =>
                        {
                            _ = Dispatcher.BeginInvoke(() =>
                            {
                                if (!_exiting && IsVisible && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                                    MagpieInterop.EnsureTopmostNoActivate(hwnd);
                            });
                        });
                    }
                }
                else if (state == 0)
                {
                    _magpieScalingActive = false;
                    MagpieInterop.SetNoActivate(hwnd, false);
                    Topmost = SharedWebViewEnv.Config.Topmost;
                }
            }
            return IntPtr.Zero;
        }

        private void SyncMagpieZOrderTick()
        {
            if (_exiting || !IsVisible) return;
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            IntPtr magpieHwnd = MagpieInterop.FindMagpieWindow();
            bool scalingNow = magpieHwnd != IntPtr.Zero;
            if (scalingNow && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                if (!_magpieScalingActive)
                {
                    _magpieScalingActive = true;
                    Topmost = true;
                    MagpieInterop.SetNoActivate(hwnd, false);
                }
                if (!IsWindowAbove(hwnd, magpieHwnd))
                    MagpieInterop.EnsureTopmostNoActivate(hwnd);
            }
            else if (_magpieScalingActive)
            {
                _magpieScalingActive = false;
                MagpieInterop.SetNoActivate(hwnd, false);
                Topmost = SharedWebViewEnv.Config.Topmost;
            }
        }
    }
}