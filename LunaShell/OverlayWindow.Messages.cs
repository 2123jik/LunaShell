using System;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public partial class OverlayWindow
    {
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
                    case "exit": ExitApp(); break;
                }
            }
            catch { }
        }
    }
}