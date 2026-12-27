using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Web.WebView2.Wpf;

namespace LunaShell
{
    public sealed partial class BrowserTab : ObservableObject
    {
        [ObservableProperty]
        private string _title = "加载中...";

        [ObservableProperty]
        private bool _isActive;

        public WebView2 WebView { get; }
        public Task InitTask { get; set; }
        public bool IsReady { get; set; }

        public BrowserTab(WebView2 webView) => WebView = webView;

        partial void OnTitleChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                _title = "新标签页";
                OnPropertyChanged(nameof(Title));
            }
        }
    }

    public partial class WebBrowserWindow : Window
    {
        private const string VndbFullSizeCoversScript = """
            (function () {
                'use strict';
                if (location.hostname !== 'vndb.org' && !location.hostname.endsWith('.vndb.org')) return;

                const THUMB_RE = /((?:https?:)?\/\/t\.vndb\.org\/)(cv)\.t(\/)/g;
                const SELECTOR = 'img[src*="cv.t/"], img[srcset*="cv.t/"], [style*="cv.t/"]';

                function upgradeUrl(str) {
                    return str.replace(THUMB_RE, '$1$2$3');
                }

                function upgradeImg(img) {
                    const attrSrc = img.getAttribute('src');
                    if (attrSrc) {
                        if (!(img.dataset.vndbFallback && attrSrc === img.dataset.vndbOrigSrc)) {
                            const nextSrc = upgradeUrl(attrSrc);
                            if (nextSrc !== attrSrc) {
                                delete img.dataset.vndbFallback;
                                img.dataset.vndbOrigSrc = attrSrc;
                                if (!img.dataset.vndbErrBound) {
                                    img.dataset.vndbErrBound = '1';
                                    img.addEventListener('error', () => {
                                        if (img.dataset.vndbOrigSrc && img.getAttribute('src') !== img.dataset.vndbOrigSrc) {
                                            img.dataset.vndbFallback = '1';
                                            img.setAttribute('src', img.dataset.vndbOrigSrc);
                                        }
                                    });
                                }
                                img.setAttribute('src', nextSrc);
                            }
                        }
                    }

                    const attrSrcset = img.getAttribute('srcset');
                    if (attrSrcset) {
                        const nextSrcset = upgradeUrl(attrSrcset);
                        if (nextSrcset !== attrSrcset) {
                            img.setAttribute('srcset', nextSrcset);
                        }
                    }
                }

                function upgradeStyleBg(el) {
                    const bg = el.style && el.style.backgroundImage;
                    if (!bg) return;
                    const nextBg = upgradeUrl(bg);
                    if (nextBg !== bg) {
                        el.style.backgroundImage = nextBg;
                    }
                }

                function processElement(el) {
                    if (!(el instanceof Element)) return;
                    if (el.tagName === 'IMG') {
                        upgradeImg(el);
                    }
                    upgradeStyleBg(el);
                }

                function processTree(root) {
                    if (!(root instanceof Element)) return;
                    processElement(root);
                    const targets = root.querySelectorAll(SELECTOR);
                    for (const el of targets) {
                        processElement(el);
                    }
                }

                const observer = new MutationObserver((mutations) => {
                    for (const m of mutations) {
                        if (m.type === 'attributes') {
                            processElement(m.target);
                        } else if (m.type === 'childList') {
                            for (const node of m.addedNodes) {
                                if (node.nodeType === Node.ELEMENT_NODE) {
                                    processTree(node);
                                }
                            }
                        }
                    }
                });

                observer.observe(document, {
                    childList: true,
                    subtree: true,
                    attributes: true,
                    attributeFilter: ['src', 'srcset', 'style']
                });

                if (document.documentElement) {
                    processTree(document.documentElement);
                }

                document.addEventListener('DOMContentLoaded', () => {
                    processTree(document.documentElement);
                }, { once: true });
            })();
            """;

        private static WebBrowserWindow _shared;
        private static readonly System.Collections.Generic.List<WebBrowserWindow> _openWindows = new System.Collections.Generic.List<WebBrowserWindow>();

        private readonly ObservableCollection<BrowserTab> _tabs = new ObservableCollection<BrowserTab>();
        private BrowserTab _activeTab;
        private bool _isClosed;
        private bool _tempTopmostForMagpie;
        private bool _uiReady;

        public WebBrowserWindow()
        {
            InitializeComponent();
            TabsStrip.ItemsSource = _tabs;
            SourceInitialized += (_, __) =>
            {
                var src = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
                if (src?.CompositionTarget != null)
                    src.CompositionTarget.BackgroundColor = System.Windows.Media.Color.FromRgb(30, 31, 34);
            };
            ApplyAdaptiveWindowSize();
            LoadToolbarState();
            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += Browser_PreviewKeyDown;
            KeyDown += Browser_PreviewKeyDown;
            _openWindows.Add(this);
            _uiReady = true;
        }

        public static void SyncPurifyAll()
        {
            var disp = Application.Current?.Dispatcher;
            if (disp == null) return;
            disp.BeginInvoke(async () =>
            {
                foreach (var w in _openWindows.ToArray())
                {
                    w.UpdatePurifyButtonVisual();
                    foreach (var t in w._tabs.ToArray())
                    {
                        if (t.WebView.CoreWebView2 != null)
                            await WebContentFilter.PushSettingsToPageAsync(t.WebView.CoreWebView2);
                    }
                }
            });
        }

        private void ApplyAdaptiveWindowSize()
        {
            var wa = SystemParameters.WorkArea;
            var cfg = SharedWebViewEnv.Config;
            double targetW = cfg.BrowserWidth >= 680 ? cfg.BrowserWidth : Math.Round(Math.Clamp(wa.Width * 0.80, 680, 1260));
            double targetH = cfg.BrowserHeight >= 420 ? cfg.BrowserHeight : Math.Round(Math.Clamp(wa.Height * 0.84, 420, 780));
            Width = Math.Min(targetW, Math.Max(MinWidth, wa.Width - 24));
            Height = Math.Min(targetH, Math.Max(MinHeight, wa.Height - 24));
            Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2);
            Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2);
            if (cfg.BrowserMaximized)
                WindowState = WindowState.Maximized;
        }

        private void LoadToolbarState()
        {
            string eng = SharedWebViewEnv.Config.BrowserSearchEngine ?? "google";
            foreach (ComboBoxItem item in EngineBox.Items)
            {
                if (item.Tag?.ToString() == eng) { EngineBox.SelectedItem = item; break; }
            }
            if (EngineBox.SelectedItem == null && EngineBox.Items.Count > 0)
                EngineBox.SelectedIndex = 0;
            UpdatePurifyButtonVisual();
        }

        private void UpdatePurifyButtonVisual()
        {
            bool on = SharedWebViewEnv.Config.WebBlockAdsAndAi;
            PurifyToggleBtn.Content = on ? "🛡 净化:开" : "🛡 净化:关";
            PurifyToggleBtn.Opacity = on ? 1.0 : 0.65;
        }

        private void SaveWindowMetrics()
        {
            var cfg = SharedWebViewEnv.Config;
            cfg.BrowserMaximized = WindowState == WindowState.Maximized;
            if (WindowState == WindowState.Normal)
            {
                cfg.BrowserWidth = Width;
                cfg.BrowserHeight = Height;
            }
            SharedWebViewEnv.SaveConfig();
        }

        public static void OpenUrl(string url, bool newWindow = false)
        {
            var disp = Application.Current?.Dispatcher;
            if (disp == null) return;
            disp.BeginInvoke(() =>
            {
                WebBrowserWindow win;
                if (!newWindow && _shared != null && !_shared._isClosed)
                {
                    win = _shared;
                }
                else
                {
                    win = new WebBrowserWindow();
                    if (!newWindow || _shared == null) _shared = win;
                }
                win.ShowAndFocus();
                _ = win.OpenTabAsync(url);
            });
        }

        public void ShowAndFocus()
        {
            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && MagpieInterop.IsMagpieScaling())
            {
                _tempTopmostForMagpie = true;
                Topmost = true;
            }
            else if (_tempTopmostForMagpie)
            {
                _tempTopmostForMagpie = false;
                Topmost = false;
            }
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            if (_tempTopmostForMagpie)
                MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
        }

        private Task WaitLoadedAsync()
        {
            if (IsLoaded) return Task.CompletedTask;
            var tcs = new TaskCompletionSource<bool>();
            RoutedEventHandler h = null;
            h = (_, __) => { Loaded -= h; tcs.TrySetResult(true); };
            Loaded += h;
            return tcs.Task;
        }

        public async Task OpenTabAsync(string url)
        {
            await WaitLoadedAsync();
            if (_isClosed) return;

            string target = string.IsNullOrWhiteSpace(url) ? "https://vndb.org/" : url.Trim();
            var wv = new WebView2
            {
                DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 30, 31, 34),
                Visibility = Visibility.Hidden,
                IsHitTestVisible = false
            };
            BrowserHost.Children.Add(wv);

            var tab = new BrowserTab(wv) { Title = target };
            _tabs.Add(tab);
            SelectTab(tab);

            try
            {
                var env = await SharedWebViewEnv.GetAsync();
                await wv.EnsureCoreWebView2Async(env);
                if (_isClosed || !_tabs.Contains(tab)) return;

                wv.CoreWebView2.Settings.IsPasswordAutosaveEnabled = true;
                wv.CoreWebView2.Settings.IsGeneralAutofillEnabled = true;
                await wv.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(VndbFullSizeCoversScript);
                await WebContentFilter.AttachAsync(wv.CoreWebView2);

                void RevealTab()
                {
                    if (tab.IsReady || _isClosed || !_tabs.Contains(tab)) return;
                    tab.IsReady = true;
                    bool isActive = ReferenceEquals(_activeTab, tab);
                    tab.WebView.Visibility = isActive ? Visibility.Visible : Visibility.Hidden;
                    tab.WebView.IsHitTestVisible = isActive;
                }

                EventHandler<Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs> firstNav = null;
                firstNav = (_, __) =>
                {
                    wv.CoreWebView2.NavigationCompleted -= firstNav;
                    RevealTab();
                };
                wv.CoreWebView2.NavigationCompleted += firstNav;
                _ = Task.Delay(450).ContinueWith(_ => Dispatcher.BeginInvoke(RevealTab));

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
                input.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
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

        protected override void OnClosing(CancelEventArgs e)
        {
            SaveWindowMetrics();
            _isClosed = true;
            _openWindows.Remove(this);
            if (ReferenceEquals(_shared, this)) _shared = null;
            foreach (var t in _tabs.ToList())
            {
                BrowserHost.Children.Remove(t.WebView);
                try { t.WebView.Dispose(); } catch { }
            }
            _tabs.Clear();
            base.OnClosing(e);
        }
    }
}