using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class DictBrowserWindow
    {
        private void ExitPrewarmVisualState()
        {
            if (!_prewarming) return;
            _prewarming = false;
            Opacity = 1;
            ShowInTaskbar = true;
            ShowActivated = true;
            Left = _prewarmSavedLeft;
            Top = _prewarmSavedTop;
        }

        public async Task PrewarmAsync()
        {
            if (_initTask != null || _lookupActive) return;
            _prewarmSavedLeft = Left;
            _prewarmSavedTop = Top;
            _prewarming = true;
            try
            {
                ShowActivated = false;
                ShowInTaskbar = false;
                Opacity = 0;
                Left = -32000;
                Top = -32000;
                Show();
                await EnsureInitializedAsync();
            }
            catch (Exception ex)
            {
                AppLog.Write($"[DictPrewarm] 后台预热失败: {ex.Message}");
            }
            finally
            {
                if (_prewarming)
                {
                    if (!_lookupActive) Hide();
                    ExitPrewarmVisualState();
                }
            }
        }

        private async Task QueryYomitanAsync(string word)
        {
            if (string.IsNullOrEmpty(_yomitanId) || YomitanView.CoreWebView2 == null)
            {
                ShowYomitanHint();
                return;
            }

            string targetUrl = $"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(word)}";
            string cur = YomitanView.CoreWebView2.Source ?? "";
            string prefix = $"chrome-extension://{_yomitanId}/search.html";
            if (cur.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                string wordJson = JsonSerializer.Serialize(word);
                string js = $$"""
                    (function(q) {
                        const input = document.querySelector('#search-textbox');
                        if (!input) return false;
                        const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')?.set
                                    || Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype, 'value')?.set;
                        if (setter) setter.call(input, q);
                        else input.value = q;
                        input.dispatchEvent(new Event('input', { bubbles: true }));
                        try { history.replaceState(null, '', '?query=' + encodeURIComponent(q)); } catch {}
                        const btn = document.querySelector('#search-button') || document.querySelector('.search-button');
                        if (btn) btn.click();
                        else input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', code: 'Enter', keyCode: 13, bubbles: true }));
                        return true;
                    })({{wordJson}})
                    """;
                try
                {
                    string res = await YomitanView.CoreWebView2.ExecuteScriptAsync(js);
                    if (string.Equals(res, "true", StringComparison.OrdinalIgnoreCase))
                        return;
                }
                catch { }
            }
            YomitanView.CoreWebView2.Navigate(targetUrl);
        }

        public async Task LookupAsync(string word, long gameHwnd, string displayBadgeHint = null)
        {
            if (gameHwnd != 0) _lastGameHwnd = gameHwnd;
            word = (word ?? "").Trim();
            _currentWord = word;
            _lookupActive = true;
            ExitPrewarmVisualState();

            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && MagpieInterop.IsMagpieScaling())
            {
                _tempTopmostForMagpie = true;
                Topmost = true;
            }
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            var dictHwnd = new WindowInteropHelper(this).Handle;
            if (dictHwnd != IntPtr.Zero)
                Win32.Restore(dictHwnd.ToInt64());
            Activate();
            if (_tempTopmostForMagpie && dictHwnd != IntPtr.Zero)
                MagpieInterop.EnsureTopmostNoActivate(dictHwnd);
            await EnsureInitializedAsync();
            if (string.IsNullOrEmpty(word))
            {
                DictWordBadge.Text = "";
                if (!string.IsNullOrEmpty(_yomitanId) &&
                    (YomitanView.Source == null || YomitanView.Source.AbsoluteUri == "about:blank"))
                {
                    YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html");
                }
                return;
            }

            SearchBox.Text = word;
            if (word.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                word.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                await EnsureWebPaneAsync();
                WebPane.CoreWebView2.Navigate(word);
                return;
            }

            DictWordBadge.Text = string.IsNullOrWhiteSpace(displayBadgeHint) ? $"查词: {word}" : $"查词: {displayBadgeHint}";
            await QueryYomitanAsync(word);

            if (SharedWebViewEnv.Config.AutoWebSearchOnLookup)
            {
                await EnsureWebPaneAsync();
                WebPane.CoreWebView2.Navigate(BuildEngineUrl(_currentEngine, word));
            }
        }

        public async Task PromptLoadYomitanAsync()
        {
            Show(); Activate();
            await EnsureInitializedAsync();
            var dlg = new OpenFileDialog { Title = "选择 Yomitan 目录下的 manifest.json", Filter = "manifest.json|manifest.json" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                string prevId = _yomitanId;
                _yomitanId = await SharedWebViewEnv.LoadYomitanFromDirAsync(YomitanView.CoreWebView2.Profile, Path.GetDirectoryName(dlg.FileName));
                if (!string.IsNullOrEmpty(prevId) && prevId != _yomitanId)
                {
                    try
                    {
                        var exts = await YomitanView.CoreWebView2.Profile.GetBrowserExtensionsAsync();
                        foreach (var ext in exts)
                        {
                            if (ext.Id == prevId) await ext.RemoveAsync();
                        }
                    }
                    catch { }
                }
                OnYomitanChanged?.Invoke();
                AppLog.Write($"已加载 Yomitan 拓展: {_yomitanId}");
                string url = string.IsNullOrEmpty(_currentWord)
                    ? $"chrome-extension://{_yomitanId}/search.html"
                    : $"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(_currentWord)}";
                YomitanView.CoreWebView2.Navigate(url);
            }
            catch (Exception ex)
            {
                AppLog.Write($"加载 Yomitan 失败: {ex.Message}");
                MessageBox.Show(ex.Message, "加载 Yomitan 失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void ReturnToGame()
        {
            _lookupActive = false;
            SaveWindowMetrics();
            if (_tempTopmostForMagpie)
            {
                _tempTopmostForMagpie = false;
                Topmost = false;
            }
            Hide();
            if (_lastGameHwnd != 0) Win32.Restore(_lastGameHwnd);
            OnReturnedToGame?.Invoke();
        }
    }
}