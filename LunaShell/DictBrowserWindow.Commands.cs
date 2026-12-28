using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace LunaShell
{
    public partial class DictBrowserWindow
    {
        private void Dict_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                ReturnToGame();
            }
            else if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                SearchBox.Focus();
                SearchBox.SelectAll();
            }
            else if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                _onOpenPalette?.Invoke();
            }
            else if (e.Key == Key.F5 || (e.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Control))
            {
                e.Handled = true;
                WebPane.CoreWebView2?.Reload();
            }
            else if (e.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (WebPane.CoreWebView2?.CanGoBack == true) WebPane.CoreWebView2.GoBack();
            }
            else if (e.Key == Key.Right && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (WebPane.CoreWebView2?.CanGoForward == true) WebPane.CoreWebView2.GoForward();
            }
            else if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                YomitanView.Focus();
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                string eng = e.Key switch
                {
                    Key.D1 => "google",
                    Key.D2 => "kotobank",
                    Key.D3 => "weblio",
                    Key.D4 => "pixiv",
                    Key.D5 => "wiki",
                    Key.D6 => "custom",
                    _ => null
                };
                if (eng != null)
                {
                    e.Handled = true;
                    SelectEngine(eng);
                }
            }
        }

        private void UpdateEngineHighlight()
        {
            var accent = (Brush)FindResource("JbAccent");
            var def = new SolidColorBrush(Color.FromRgb(49, 51, 56));
            Button[] btns = { EngGoogle, EngKotobank, EngWeblio, EngPixiv, EngWiki, EngCustom };
            foreach (var b in btns)
                b.Background = (b.Tag?.ToString() == _currentEngine) ? accent : def;
        }

        private void ShowYomitanHint()
        {
            YomitanView.CoreWebView2.NavigateToString(@"
<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>body{background:#1e1f22;color:#dfe1e5;font-family:'Yu Gothic UI',sans-serif;padding:22px;line-height:1.75}
code{background:#2b2d30;padding:2px 6px;border-radius:4px;color:#548af7}</style></head>
<body><h3>尚未加载 Yomitan</h3>
<p>点上方 <b>「重选拓展」</b> 选择你解压后的 Edge Yomitan 文件夹里的 <code>manifest.json</code>，或运行 <code>patch.ps1</code> 绑定。</p>
<p>加载一次后永久保存在 <code>webview_data</code> 中。</p></body></html>");
        }

        private static string BuildEngineUrl(string engine, string word)
        {
            string q = Uri.EscapeDataString(word);
            return engine switch
            {
                "kotobank" => $"https://kotobank.jp/word/{q}",
                "weblio" => $"https://www.weblio.jp/content/{q}",
                "pixiv" => $"https://dic.pixiv.net/a/{q}",
                "wiki" => $"https://ja.wikipedia.org/wiki/{q}",
                "custom" => WebContentFilter.BuildSearchUrl("custom", word),
                _ => WebContentFilter.BuildSearchUrl("google", word),
            };
        }

        private async void SelectEngine(string eng)
        {
            _currentEngine = eng;
            SharedWebViewEnv.Config.DefaultEngine = eng;
            SharedWebViewEnv.SaveConfig();
            UpdateEngineHighlight();
            if (!string.IsNullOrEmpty(_currentWord))
            {
                try
                {
                    await EnsureWebPaneAsync();
                    WebPane.CoreWebView2?.Navigate(BuildEngineUrl(eng, _currentWord));
                }
                catch (Exception ex) { AppLog.Write($"[WebPaneInitError] {ex.Message}"); }
            }
        }

        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void BackGameBtn_Click(object sender, RoutedEventArgs e) => ReturnToGame();
        private void NavBack_Click(object sender, RoutedEventArgs e) { if (WebPane.CoreWebView2?.CanGoBack == true) WebPane.CoreWebView2.GoBack(); }
        private void NavFwd_Click(object sender, RoutedEventArgs e) { if (WebPane.CoreWebView2?.CanGoForward == true) WebPane.CoreWebView2.GoForward(); }
        private void NavReload_Click(object sender, RoutedEventArgs e) => WebPane.CoreWebView2?.Reload();
        private void Palette_Click(object sender, RoutedEventArgs e) => _onOpenPalette?.Invoke();

        private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            try { await LookupAsync(SearchBox.Text, _lastGameHwnd); }
            catch (Exception ex) { AppLog.Write($"[LookupError] {ex.Message}"); }
        }

        private void EngineBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string eng)
                SelectEngine(eng);
        }

        private void OpenVndbHome_Click(object sender, RoutedEventArgs e)
        {
            string url = string.IsNullOrEmpty(_currentWord) || _currentWord.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? "https://vndb.org/"
                : $"https://vndb.org/v?sq={Uri.EscapeDataString(_currentWord)}";
            WebBrowserWindow.OpenUrl(url);
        }

        private void YomiSearch_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_yomitanId) && YomitanView.CoreWebView2 != null)
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(_currentWord)}");
        }

        private void YomiSettings_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_yomitanId) && YomitanView.CoreWebView2 != null)
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/settings.html");
        }

        private async void LoadYomitanBtn_Click(object sender, RoutedEventArgs e) => await PromptLoadYomitanAsync();
    }
}