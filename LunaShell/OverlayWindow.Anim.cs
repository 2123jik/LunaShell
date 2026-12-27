using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private static void EnsureDefaultAnimScript()
        {
            if (!File.Exists(AnimScriptPath))
                File.WriteAllText(AnimScriptPath, OverlayDefaultAnim.Js, new UTF8Encoding(false));
        }

        private async Task LoadAnimScriptAsync(bool notify)
        {
            try
            {
                EnsureDefaultAnimScript();
                if (OverlayView.CoreWebView2 == null) return;
                string js = File.ReadAllText(AnimScriptPath, new UTF8Encoding(false));
                var res = await OverlayView.CoreWebView2.ExecuteScriptWithResultAsync(js);
                if (!res.Succeeded)
                {
                    AppLog.Write($"[overlay_anim.js] {res.Exception?.Message ?? "Script error"}");
                    if (notify) ShowToast("overlay_anim.js 语法错误");
                    return;
                }
                if (notify) ShowToast("已热重载 overlay_anim.js");
            }
            catch (Exception ex) { AppLog.Write($"[overlay_anim.js] {ex.Message}"); }
        }

        private void WatchAnimScript()
        {
            try
            {
                EnsureDefaultAnimScript();
                _animWatcher = new FileSystemWatcher(AppContext.BaseDirectory, "overlay_anim.js")
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                FileSystemEventHandler onChanged = (_, __) =>
                {
                    if (_exiting) return;
                    var old = System.Threading.Interlocked.Exchange(
                        ref _animReloadTimer,
                        new System.Threading.Timer(_ =>
                        {
                            if (!_exiting)
                                Dispatcher.BeginInvoke(async () => await LoadAnimScriptAsync(true));
                        }, null, 180, System.Threading.Timeout.Infinite));
                    try { old?.Dispose(); } catch { }
                };
                _animWatcher.Changed += onChanged;
                _animWatcher.Created += onChanged;
                _animWatcher.Renamed += (_, __) => onChanged(null, null);
            }
            catch { }
        }

        private void RestorePositionSafe()
        {
            double l = SharedWebViewEnv.Config.OverlayLeft;
            double t = SharedWebViewEnv.Config.OverlayTop;
            double vx = SystemParameters.VirtualScreenLeft;
            double vy = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (l < vx - 20 || l > vx + vw - 60 || t < vy - 20 || t > vy + vh - 40) { ResetPosition(); return; }
            Left = l; Top = t;
        }

        private void ResetPosition()
        {
            Left = Math.Max(40, (SystemParameters.PrimaryScreenWidth - Width) / 2);
            Top = Math.Max(40, SystemParameters.PrimaryScreenHeight - 200);
            SharedWebViewEnv.Config.OverlayLeft = Left;
            SharedWebViewEnv.Config.OverlayTop = Top;
            SharedWebViewEnv.SaveConfig();
            bool noAct = _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove;
            ShowActivated = !noAct;
            Show();
            if (!noAct) Activate();
            else MagpieInterop.EnsureTopmostNoActivate(new System.Windows.Interop.WindowInteropHelper(this).Handle);
            ShowActivated = true;
            ShowToast("已重置悬浮窗位置");
        }

        private void PostJson(object obj)
        {
            if (_exiting) return;
            try
            {
                if (OverlayView.CoreWebView2 != null)
                    OverlayView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(obj));
            }
            catch (Exception ex)
            {
                AppLog.Write($"[Overlay PostJson异常] {ex.Message}");
            }
        }

        private void ShowToast(string msg) => PostJson(new { type = "toast", msg });

        private void ApplyStyleToOverlay()
        {
            var c = SharedWebViewEnv.Config;
            Topmost = c.Topmost || (_magpieScalingActive && c.MagpieKeepOverlayAbove);
            PostJson(new
            {
                type = "style",
                fontFamily = c.FontFamily,
                fontWeight = c.FontWeight,
                textColor = c.TextColor,
                strokeColor = c.StrokeColor,
                speakerColor = c.SpeakerColor,
                speakerBgColor = c.SpeakerBgColor,
                lineHeight = c.LineHeight,
                textShadow = c.TextShadow,
                fontSize = c.FontSize,
                strokeWidth = c.StrokeWidth,
                maxWidth = c.MaxWidth,
                bgOpacity = c.BgOpacity,
                autoHideBar = c.AutoHideToolbar,
                typewriterEnabled = c.TypewriterEnabled,
                typewriterSpeedMs = c.TypewriterSpeedMs,
                typewriterFade = c.TypewriterFade,
                typewriterIncremental = c.TypewriterIncremental
            });
            SyncMagpieZOrderTick();
        }
    }
}