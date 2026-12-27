using System;
using System.Threading.Tasks;
using System.Windows.Interop;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private void ToggleMagpieScaling() => _ = TriggerMagpieInternalAsync();

        private async Task TriggerMagpieInternalAsync()
        {
            bool ok = await MagpieInterop.TriggerMagpieAsync(_gameHwnd, msg => Dispatcher.BeginInvoke(() => AppLog.Write(msg)));
            if (!ok)
                Dispatcher.BeginInvoke(() => ShowToast("未找到 Magpie，请在设置中心配置路径"));
            else
                Dispatcher.BeginInvoke(() =>
                {
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                        MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
                });
        }

        private IntPtr OverlayWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            const int MA_NOACTIVATE = 3;

            if (msg == WM_MOUSEACTIVATE && _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }

            if (MagpieInterop.WM_MAGPIE_SCALINGCHANGED != 0 && (uint)msg == MagpieInterop.WM_MAGPIE_SCALINGCHANGED)
            {
                long state = wParam.ToInt64();
                if (state == 1 || state == 2 || state == 3)
                {
                    _magpieScalingActive = true;
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                    {
                        Topmost = true;
                        MagpieInterop.SetNoActivate(hwnd, true);
                        MagpieInterop.EnsureTopmostNoActivate(hwnd);
                        _ = Task.Delay(90).ContinueWith(_ => Dispatcher.BeginInvoke(() =>
                        {
                            if (!_exiting && IsVisible && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                                MagpieInterop.EnsureTopmostNoActivate(hwnd);
                        }));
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

            bool scalingNow = MagpieInterop.IsMagpieScaling();
            if (scalingNow && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                if (!_magpieScalingActive)
                {
                    _magpieScalingActive = true;
                    Topmost = true;
                    MagpieInterop.SetNoActivate(hwnd, true);
                }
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