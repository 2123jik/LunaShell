using System;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int HTCAPTION = 2;
        private const int VK_LBUTTON = 0x01;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        private void PushTextToOverlay(string speaker, string text, string badge = "")
        {
            _currentSpeaker = speaker ?? "";
            _currentText = text ?? "";
            PostJson(new { type = "text", speaker = _currentSpeaker, text = _currentText, badge });
            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && MagpieInterop.IsMagpieScaling())
                MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
        }

        private async Task DoLookupAsync(string word)
        {
            word = (word ?? "").Trim();
            if (!_dictWin.IsVisible)
                _wasMagpieScalingBeforeLookup = MagpieInterop.IsMagpieScaling();
            else
                _wasMagpieScalingBeforeLookup |= MagpieInterop.IsMagpieScaling();
            bool isUrl = word.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                         word.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(word) && !isUrl)
            {
                try { Clipboard.SetText(word); } catch { }
                if (SharedWebViewEnv.Config.AutoMinimizeOnLookup && !_wasMagpieScalingBeforeLookup)
                    Win32.Minimize(_gameHwnd);
            }
            try
            {
                await _dictWin.LookupAsync(word, _gameHwnd);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[LookupError] {ex}");
                MessageBox.Show(ex.Message, "LunaShell Dict Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                var root = doc.RootElement;
                switch (root.GetProperty("action").GetString())
                {
                    case "resize":
                        double w = root.GetProperty("w").GetDouble();
                        double h = root.GetProperty("h").GetDouble();
                        if (double.IsFinite(w) && double.IsFinite(h))
                        {
                            Width = Math.Max(120, Math.Min(w, SystemParameters.VirtualScreenWidth));
                            Height = Math.Max(48, Math.Min(h, SystemParameters.VirtualScreenHeight));
                        }
                        break;
                    case "drag_start":
                        Dispatcher.BeginInvoke(() =>
                        {
                            if ((GetAsyncKeyState(VK_LBUTTON) & 0x8000) == 0) return;
                            var hwnd = new WindowInteropHelper(this).Handle;
                            if (hwnd == IntPtr.Zero) return;
                            ReleaseCapture();
                            SendMessageW(hwnd, WM_NCLBUTTONDOWN, new IntPtr(HTCAPTION), IntPtr.Zero);
                            SharedWebViewEnv.Config.OverlayLeft = Left;
                            SharedWebViewEnv.Config.OverlayTop = Top;
                            SharedWebViewEnv.SaveConfig();
                        });
                        break;
                    case "open_palette": _palette.Open(); break;
                    case "open_wb": _wbWin.Show(); _wbWin.Activate(); break;
                    case "toggle_magpie": ToggleMagpieScaling(); break;
                    case "screenshot": SendScreenshotSafe(); break;
                    case "open_dict": _ = DoLookupAsync(""); break;
                    case "copy_line": CopyCurrentLine(); break;
                    case "wheel": StepBacklog(root.GetProperty("delta").GetInt32()); break;
                    case "latest_line": JumpToLatestLine(); break;
                    case "skip_anim": SkipAnimation(); break;
                    case "lookup": _ = DoLookupAsync(root.GetProperty("word").GetString() ?? ""); break;
                    case "hide_overlay": Hide(); break;
                    case "exit": ExitApp(); break;
                }
            }
            catch { }
        }

        private static void OnOverlayContextMenuRequested(object sender, CoreWebView2ContextMenuRequestedEventArgs e)
        {
            var items = e.MenuItems;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                string name = items[i].Name;
                if (string.Equals(name, "print", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(name, "inspectElement", StringComparison.OrdinalIgnoreCase))
                {
                    items.RemoveAt(i);
                }
            }

            // 清理因删除菜单项而残留的首尾或连续分隔线
            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (items[i].Kind != CoreWebView2ContextMenuItemKind.Separator) continue;
                bool isFirst = i == 0;
                bool isLast = i == items.Count - 1;
                bool nextIsSep = !isLast && items[i + 1].Kind == CoreWebView2ContextMenuItemKind.Separator;
                if (isFirst || isLast || nextIsSep)
                    items.RemoveAt(i);
            }

            if (items.Count == 0)
                e.Handled = true;
        }
    }
}