using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Web.WebView2.Wpf;

namespace LunaShell
{
    public partial class WebBrowserWindow
    {
        public async Task OpenTabAsync(string url)
        {
            await WaitLoadedAsync();
            if (_isClosed) return;

            string target = string.IsNullOrWhiteSpace(url) ? "https://vndb.org/" : url.Trim();
            var wv = new WebView2
            {
                Visibility = Visibility.Hidden,
                IsHitTestVisible = false
            };
            BrowserHost.Children.Add(wv);

            var tab = new BrowserTab(wv) { Title = target };
            var readyTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            tab.InitTask = readyTcs.Task;
            _tabs.Add(tab);
            SelectTab(tab);

            try
            {
                await SharedWebViewEnv.EnsureAppViewAsync(
                    wv,
                    shouldShow: () => !_isClosed && _tabs.Contains(tab) && ReferenceEquals(_activeTab, tab),
                    onRevealed: () => tab.IsReady = true);
                readyTcs.TrySetResult(true);
                if (_isClosed || !_tabs.Contains(tab)) return;

                await WebViewBrowserHelpers.ConfigureCommonWebViewAsync(wv.CoreWebView2);

                wv.CoreWebView2.NewWindowRequested += (_, e) =>
                {
                    e.Handled = true;
                    _ = OpenTabAsync(e.Uri);
                };
                wv.CoreWebView2.DocumentTitleChanged += (_, __) =>
                {
                    tab.Title = wv.CoreWebView2.DocumentTitle;
                    if (ReferenceEquals(_activeTab, tab))
                        Title = $"{tab.Title} - LunaShell 浏览器";
                };
                wv.CoreWebView2.SourceChanged += (_, __) =>
                {
                    if (ReferenceEquals(_activeTab, tab) && !AddressBox.IsKeyboardFocused)
                        AddressBox.Text = wv.CoreWebView2.Source;
                };
                wv.CoreWebView2.NavigationCompleted += (_, __) =>
                {
                    if (string.IsNullOrWhiteSpace(wv.CoreWebView2.DocumentTitle) && wv.Source != null)
                        tab.Title = wv.Source.Host;
                    if (ReferenceEquals(_activeTab, tab) && !AddressBox.IsKeyboardFocused)
                        AddressBox.Text = wv.CoreWebView2.Source;
                };

                wv.CoreWebView2.Navigate(target);
            }
            catch (Exception ex)
            {
                readyTcs.TrySetResult(false);
                AppLog.Write($"[BrowserTabError] {ex.Message}");
                tab.Title = "加载失败";
            }
        }

        private void SelectTab(BrowserTab tab)
        {
            if (tab == null || !_tabs.Contains(tab)) return;
            _activeTab = tab;
            foreach (var t in _tabs)
            {
                bool active = ReferenceEquals(t, tab);
                t.IsActive = active;
                bool show = active && t.IsReady;
                t.WebView.Visibility = show ? Visibility.Visible : Visibility.Hidden;
                t.WebView.IsHitTestVisible = show;
            }
            Title = $"{tab.Title} - LunaShell 浏览器";
            if (!AddressBox.IsKeyboardFocused)
                AddressBox.Text = tab.WebView.CoreWebView2?.Source ?? tab.WebView.Source?.AbsoluteUri ?? "";
        }

        private void CloseTab(BrowserTab tab)
        {
            if (tab == null) return;
            int idx = _tabs.IndexOf(tab);
            if (idx < 0) return;

            _tabs.RemoveAt(idx);
            BrowserHost.Children.Remove(tab.WebView);
            try { tab.WebView.Dispose(); } catch { }

            if (_tabs.Count == 0)
            {
                Close();
                return;
            }

            if (ReferenceEquals(_activeTab, tab))
                SelectTab(_tabs[Math.Clamp(idx, 0, _tabs.Count - 1)]);
        }

        private static string NormalizeInputToUrl(string input)
        {
            input = (input ?? "").Trim();
            if (string.IsNullOrEmpty(input)) return "https://vndb.org/";
            if (input.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("chrome-extension://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("extension://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("about:", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("edge://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                return input;
            if (!input.Contains(' ') && input.Contains('.'))
                return "https://" + input;
            return WebContentFilter.BuildSearchUrl(SharedWebViewEnv.Config.BrowserSearchEngine ?? "google", input);
        }

        private void EngineBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_uiReady) return;
            if (EngineBox.SelectedItem is ComboBoxItem item && item.Tag is string eng)
            {
                SharedWebViewEnv.Config.BrowserSearchEngine = eng;
                SharedWebViewEnv.SaveConfig();
            }
        }

        private async void PurifyToggleBtn_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.WebBlockAdsAndAi = !SharedWebViewEnv.Config.WebBlockAdsAndAi;
            SharedWebViewEnv.SaveConfig();
            UpdatePurifyButtonVisual();
            foreach (var t in _tabs)
            {
                if (t.WebView.CoreWebView2 != null)
                    await WebContentFilter.PushSettingsToPageAsync(t.WebView.CoreWebView2);
            }
        }

        private void Browser_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (e.Key == Key.T) { e.Handled = true; _ = OpenTabAsync("https://vndb.org/"); }
                else if (e.Key == Key.W) { e.Handled = true; CloseTab(_activeTab); }
                else if (e.Key == Key.N) { e.Handled = true; OpenUrl(_activeTab?.WebView?.CoreWebView2?.Source ?? "https://vndb.org/", true); }
                else if (e.Key == Key.L) { e.Handled = true; AddressBox.Focus(); AddressBox.SelectAll(); }
                else if (e.Key == Key.R) { e.Handled = true; _activeTab?.WebView?.CoreWebView2?.Reload(); }
                else if (e.Key == Key.Tab && _tabs.Count > 1)
                {
                    e.Handled = true;
                    int next = (_tabs.IndexOf(_activeTab) + 1) % _tabs.Count;
                    SelectTab(_tabs[next]);
                }
            }
            else if (e.Key == Key.F5)
            {
                e.Handled = true;
                _activeTab?.WebView?.CoreWebView2?.Reload();
            }
            else if (e.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (_activeTab?.WebView?.CoreWebView2?.CanGoBack == true) _activeTab.WebView.CoreWebView2.GoBack();
            }
            else if (e.Key == Key.Right && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (_activeTab?.WebView?.CoreWebView2?.CanGoForward == true) _activeTab.WebView.CoreWebView2.GoForward();
            }
        }

        private void TabItem_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is BrowserTab tab)
                SelectTab(tab);
        }

        private void TabItem_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Middle && sender is FrameworkElement fe && fe.DataContext is BrowserTab tab)
            {
                e.Handled = true;
                CloseTab(tab);
            }
        }

        private void CloseTabBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is BrowserTab tab)
                CloseTab(tab);
        }

        private void NewTabBtn_Click(object sender, RoutedEventArgs e) => _ = OpenTabAsync("https://vndb.org/");
        private void NewWindowBtn_Click(object sender, RoutedEventArgs e) => OpenUrl(_activeTab?.WebView?.CoreWebView2?.Source ?? "https://vndb.org/", true);
        private void OpenVndbTab_Click(object sender, RoutedEventArgs e) => _ = OpenTabAsync("https://vndb.org/");
        private void OpenBangumiTab_Click(object sender, RoutedEventArgs e) => _ = OpenTabAsync("https://bgm.tv/");
        private void NavBack_Click(object sender, RoutedEventArgs e) { if (_activeTab?.WebView?.CoreWebView2?.CanGoBack == true) _activeTab.WebView.CoreWebView2.GoBack(); }
        private void NavFwd_Click(object sender, RoutedEventArgs e) { if (_activeTab?.WebView?.CoreWebView2?.CanGoForward == true) _activeTab.WebView.CoreWebView2.GoForward(); }
        private void NavReload_Click(object sender, RoutedEventArgs e) => _activeTab?.WebView?.CoreWebView2?.Reload();
        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void CloseWin_Click(object sender, RoutedEventArgs e) => Close();

        private void AddressBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            string url = NormalizeInputToUrl(AddressBox.Text);
            if (_activeTab?.WebView?.CoreWebView2 != null)
                _activeTab.WebView.CoreWebView2.Navigate(url);
            else
                _ = OpenTabAsync(url);
        }
    }
}