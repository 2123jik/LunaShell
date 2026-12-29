using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;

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
        private static readonly List<WebBrowserWindow> _openWindows = new List<WebBrowserWindow>();

        private readonly ObservableCollection<BrowserTab> _tabs = new ObservableCollection<BrowserTab>();
        private BrowserTab _activeTab;
        private bool _isClosed;
        private bool _tempTopmostForMagpie;
        private bool _uiReady;

        public WebBrowserWindow()
        {
            InitializeComponent();
            TabsStrip.ItemsSource = _tabs;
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

        public static void OpenExtensionsManager()
        {
            var disp = Application.Current?.Dispatcher;
            if (disp == null) return;
            disp.BeginInvoke(async () =>
            {
                WebBrowserWindow win;
                bool created = false;
                if (_shared != null && !_shared._isClosed)
                {
                    win = _shared;
                }
                else
                {
                    win = new WebBrowserWindow();
                    _shared = win;
                    created = true;
                }
                win.ShowAndFocus();
                if (created || win._tabs.Count == 0)
                    await win.OpenTabAsync("https://vndb.org/");
                else if (win._activeTab?.InitTask != null)
                    await win._activeTab.InitTask;
                if (!win._isClosed)
                    await win.ShowExtensionsMenuAsync(win.ExtensionsBtn);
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

                wv.CoreWebView2.Settings.IsPasswordAutosaveEnabled = true;
                wv.CoreWebView2.Settings.IsGeneralAutofillEnabled = true;
                await wv.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(VndbFullSizeCoversScript);
                await WebContentFilter.AttachAsync(wv.CoreWebView2);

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

        private async void ExtensionsBtn_Click(object sender, RoutedEventArgs e)
            => await ShowExtensionsMenuAsync(ExtensionsBtn);

        private async Task<CoreWebView2Profile> GetProfileAsync()
        {
            if (_activeTab?.InitTask != null)
                await _activeTab.InitTask;
            return _activeTab?.WebView?.CoreWebView2?.Profile;
        }

        private async Task ShowExtensionsMenuAsync(FrameworkElement anchor)
        {
            var profile = await GetProfileAsync();
            if (profile == null)
            {
                MessageBox.Show("浏览器内核仍在初始化，请稍后再试。", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            IReadOnlyList<CoreWebView2BrowserExtension> exts;
            try { exts = await profile.GetBrowserExtensionsAsync(); }
            catch (Exception ex)
            {
                MessageBox.Show($"读取拓展列表失败: {ex.Message}", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var menu = new ContextMenu();

            var miInstallFile = new MenuItem { Header = "➕ 安装拓展 (.crx / .zip / manifest.json)..." };
            miInstallFile.Click += async (_, __) => await InstallExtensionFromFileAsync(profile);
            menu.Items.Add(miInstallFile);

            var miInstallFolder = new MenuItem { Header = "📁 从已解压文件夹安装拓展..." };
            miInstallFolder.Click += async (_, __) => await InstallExtensionFromFolderAsync(profile);
            menu.Items.Add(miInstallFolder);

            menu.Items.Add(new Separator());

            if (exts.Count == 0)
            {
                menu.Items.Add(new MenuItem { Header = "（当前尚未安装任何浏览器拓展）", IsEnabled = false });
            }
            else
            {
                foreach (var ext in exts)
                {
                    string state = ext.IsEnabled ? "已启用" : "已禁用";
                    var miOpen = new MenuItem { Header = $"⚙ 打开「{ext.Name}」设置/管理面板 ({state})" };
                    miOpen.Click += (_, __) =>
                    {
                        string url = SharedWebViewEnv.GetExtensionEntryUrl(ext);
                        if (!string.IsNullOrEmpty(url))
                            _ = OpenTabAsync(url);
                    };
                    menu.Items.Add(miOpen);

                    var miToggle = new MenuItem { Header = ext.IsEnabled ? $"⏸ 禁用「{ext.Name}」" : $"▶ 启用「{ext.Name}」" };
                    miToggle.Click += async (_, __) =>
                    {
                        try { await ext.EnableAsync(!ext.IsEnabled); }
                        catch (Exception ex) { MessageBox.Show(ex.Message, "切换拓展状态失败", MessageBoxButton.OK, MessageBoxImage.Error); }
                    };
                    menu.Items.Add(miToggle);

                    var miRemove = new MenuItem { Header = $"🗑 卸载「{ext.Name}」" };
                    miRemove.Click += async (_, __) =>
                    {
                        if (MessageBox.Show($"确定要卸载拓展「{ext.Name}」吗？", "LunaShell 拓展", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                            return;
                        try { await SharedWebViewEnv.RemoveExtensionAsync(profile, ext); }
                        catch (Exception ex) { MessageBox.Show(ex.Message, "卸载拓展失败", MessageBoxButton.OK, MessageBoxImage.Error); }
                    };
                    menu.Items.Add(miRemove);

                    menu.Items.Add(new Separator());
                }
            }

            var miHelp = new MenuItem { Header = "❓ 如何获取并安装油猴 (Tampermonkey)？" };
            miHelp.Click += (_, __) => MessageBox.Show(
                "安装油猴 (Tampermonkey) 任意一种方式即可：\n\n" +
                "方式 1（最简单，直接从 Edge 复制）：\n" +
                "  1. 在 Edge 浏览器安装好 Tampermonkey。\n" +
                "  2. 点「📁 从已解压文件夹安装拓展...」，选择：\n" +
                "     %LocalAppData%\\Microsoft\\Edge\\User Data\\Default\\Extensions\\iikmkjmpaadaobahmlepeloendndfphd\\<版本号>\n" +
                "     （或 Chrome 版 ID dhdgffkkebhmkfjojejmpbldmpobfkfo）\n\n" +
                "方式 2（安装包导入）：\n" +
                "  下载 Tampermonkey 的 .crx 或 .zip，点「➕ 安装拓展...」直接选中即可，程序会自动解压并打开油猴管理面板。",
                "安装油猴拓展说明",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            menu.Items.Add(miHelp);

            menu.PlacementTarget = anchor;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private async Task InstallExtensionFromFileAsync(CoreWebView2Profile profile)
        {
            var dlg = new OpenFileDialog
            {
                Title = "选择拓展包或 manifest.json（支持 Tampermonkey .crx / .zip）",
                Filter = "拓展文件 (*.crx;*.zip;manifest.json)|*.crx;*.zip;manifest.json|所有文件 (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;
            await RunInstallExtensionAsync(profile, dlg.FileName);
        }

        private async Task InstallExtensionFromFolderAsync(CoreWebView2Profile profile)
        {
            var dlg = new OpenFolderDialog { Title = "选择包含 manifest.json 的拓展文件夹" };
            if (dlg.ShowDialog(this) != true) return;
            await RunInstallExtensionAsync(profile, dlg.FolderName);
        }

        private async Task RunInstallExtensionAsync(CoreWebView2Profile profile, string path)
        {
            try
            {
                var (ext, entryUrl) = await SharedWebViewEnv.InstallExtensionAsync(profile, path);
                if (!string.IsNullOrEmpty(entryUrl))
                    await OpenTabAsync(entryUrl);
                MessageBox.Show($"已安装拓展：{ext.Name}\n（已自动打开管理/设置页面）", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[安装拓展失败] {ex.Message}");
                MessageBox.Show($"安装拓展失败：\n{ex.Message}", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Error);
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