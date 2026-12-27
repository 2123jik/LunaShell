using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class DictBrowserWindow : Window
    {
        private Task _initTask;
        private string _yomitanId = "";
        private string _currentWord = "";
        private string _currentEngine = "google";
        private long _lastGameHwnd;
        private bool _allowClose;
        private bool _tempTopmostForMagpie;
        private readonly Action _onOpenPalette;

        public bool IsYomitanReady => !string.IsNullOrEmpty(_yomitanId);
        public event Action OnYomitanChanged;
        public event Action OnReturnedToGame;

        public DictBrowserWindow(Action onOpenPalette)
        {
            InitializeComponent();
            var bg = System.Drawing.Color.FromArgb(255, 30, 31, 34);
            YomitanView.DefaultBackgroundColor = bg;
            WebPane.DefaultBackgroundColor = bg;
            SourceInitialized += (_, __) =>
            {
                var src = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
                if (src?.CompositionTarget != null)
                    src.CompositionTarget.BackgroundColor = System.Windows.Media.Color.FromRgb(30, 31, 34);
            };
            _onOpenPalette = onOpenPalette;
            _currentEngine = SharedWebViewEnv.Config.DefaultEngine ?? "google";
            var wa = SystemParameters.WorkArea;
            double cfgW = SharedWebViewEnv.Config.DictWidth;
            double cfgH = SharedWebViewEnv.Config.DictHeight;
            double targetW = (cfgW >= 680 && cfgW != 1280) ? cfgW : Math.Round(Math.Clamp(wa.Width * 0.80, 680, 1200));
            double targetH = (cfgH >= 420 && cfgH != 780) ? cfgH : Math.Round(Math.Clamp(wa.Height * 0.82, 420, 760));
            Width = Math.Min(targetW, Math.Max(MinWidth, wa.Width - 24));
            Height = Math.Min(targetH, Math.Max(MinHeight, wa.Height - 24));

            double cfgL = SharedWebViewEnv.Config.DictLeft;
            double cfgT = SharedWebViewEnv.Config.DictTop;
            double vx = SystemParameters.VirtualScreenLeft;
            double vy = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (double.IsFinite(cfgL) && double.IsFinite(cfgT) &&
                cfgL >= vx - 40 && cfgL <= vx + vw - 120 &&
                cfgT >= vy - 40 && cfgT <= vy + vh - 80)
            {
                Left = cfgL;
                Top = cfgT;
            }
            else
            {
                Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2);
                Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2);
            }

            if (SharedWebViewEnv.Config.DictSplitWidth >= 240)
                LeftCol.Width = new GridLength(Math.Min(SharedWebViewEnv.Config.DictSplitWidth, Width * 0.55));
            UpdateEngineHighlight();

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += Dict_PreviewKeyDown;
            KeyDown += Dict_PreviewKeyDown;
        }

        public void ForceClose()
        {
            SaveWindowMetrics();
            _allowClose = true;
            Close();
        }

        private void SaveWindowMetrics()
        {
            if (WindowState == WindowState.Normal)
            {
                SharedWebViewEnv.Config.DictWidth = Width;
                SharedWebViewEnv.Config.DictHeight = Height;
                SharedWebViewEnv.Config.DictLeft = Left;
                SharedWebViewEnv.Config.DictTop = Top;
            }
            if (LeftCol.ActualWidth >= 260)
                SharedWebViewEnv.Config.DictSplitWidth = LeftCol.ActualWidth;
            SharedWebViewEnv.SaveConfig();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SaveWindowMetrics();
            if (!_allowClose) { e.Cancel = true; ReturnToGame(); return; }
            base.OnClosing(e);
        }

        public async Task EnsureInitializedAsync()
        {
            _initTask ??= InitAsync();
            try { await _initTask; }
            catch { _initTask = null; throw; }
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

        private async Task InitAsync()
        {
            await WaitLoadedAsync();
            var bg = System.Drawing.Color.FromArgb(255, 30, 31, 34);
            YomitanView.DefaultBackgroundColor = bg;
            WebPane.DefaultBackgroundColor = bg;
            var env = await SharedWebViewEnv.GetAsync();
            await YomitanView.EnsureCoreWebView2Async(env);
            await WebPane.EnsureCoreWebView2Async(env);

            try
            {
                YomitanView.CoreWebView2.Profile.PreferredColorScheme = Microsoft.Web.WebView2.Core.CoreWebView2PreferredColorScheme.Dark;
            }
            catch { }

            WebPane.CoreWebView2.Settings.IsPasswordAutosaveEnabled = true;
            WebPane.CoreWebView2.Settings.IsGeneralAutofillEnabled = true;
            YomitanView.CoreWebView2.Settings.IsPasswordAutosaveEnabled = true;
            YomitanView.CoreWebView2.Settings.IsGeneralAutofillEnabled = true;
            await YomitanView.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(WebContentFilter.NoWhiteFlashScript);
            await WebPane.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(VndbFullSizeCoversScript);

            await WebContentFilter.AttachAsync(WebPane.CoreWebView2);
            WebPane.CoreWebView2.NewWindowRequested += (s, e) => { e.Handled = true; WebBrowserWindow.OpenUrl(e.Uri); };
            WebPane.CoreWebView2.NavigationCompleted += (s, e) =>
            {
                if (WebPane.Source != null && !SearchBox.IsKeyboardFocused)
                {
                    string host = WebPane.Source.Host;
                    if (!string.IsNullOrEmpty(host))
                    {
                        bool isUrl = _currentWord.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                                     _currentWord.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                        DictWordBadge.Text = (string.IsNullOrEmpty(_currentWord) || isUrl)
                            ? host
                            : $"查词: {_currentWord} ({host})";
                    }
                    if (host.Equals("vndb.org", StringComparison.OrdinalIgnoreCase) ||
                        host.EndsWith(".vndb.org", StringComparison.OrdinalIgnoreCase))
                    {
                        SearchBox.Text = WebPane.Source.AbsoluteUri;
                    }
                }
            };
            _yomitanId = await SharedWebViewEnv.EnsureYomitanAsync(YomitanView.CoreWebView2.Profile);

            RevealAfterFirstPaint(YomitanView);
            RevealAfterFirstPaint(WebPane);

            if (string.IsNullOrEmpty(_yomitanId))
                ShowYomitanHint();
            else if (string.IsNullOrEmpty(_currentWord))
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html");

            if (string.IsNullOrEmpty(_currentWord))
            {
                WebPane.CoreWebView2.NavigateToString(
                    "<!DOCTYPE html><html><body style='background:#1e1f22;color:#8c919b;font-family:\"Yu Gothic UI\",sans-serif;display:flex;align-items:center;justify-content:center;height:90vh;margin:0'><div>输入词条或网址开始查阅（点击上方引擎可手动搜索）</div></body></html>");
            }
            OnYomitanChanged?.Invoke();
        }

        private static void RevealAfterFirstPaint(Microsoft.Web.WebView2.Wpf.WebView2 wv)
        {
            if (wv.Visibility == Visibility.Visible) return;
            bool revealed = false;
            void Reveal()
            {
                if (revealed) return;
                revealed = true;
                wv.Visibility = Visibility.Visible;
            }
            if (wv.CoreWebView2 != null)
            {
                EventHandler<Microsoft.Web.WebView2.Core.CoreWebView2NavigationCompletedEventArgs> h = null;
                h = (_, __) =>
                {
                    wv.CoreWebView2.NavigationCompleted -= h;
                    Reveal();
                };
                wv.CoreWebView2.NavigationCompleted += h;
            }
            _ = Task.Delay(450).ContinueWith(_ => wv.Dispatcher.BeginInvoke(Reveal));
        }

        public async Task LookupAsync(string word, long gameHwnd)
        {
            if (gameHwnd != 0) _lastGameHwnd = gameHwnd;
            word = (word ?? "").Trim();
            _currentWord = word;
            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && MagpieInterop.IsMagpieScaling())
            {
                _tempTopmostForMagpie = true;
                Topmost = true;
            }
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            if (_tempTopmostForMagpie)
                MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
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
                WebPane.CoreWebView2.Navigate(word);
                return;
            }

            DictWordBadge.Text = $"查词: {word}";
            if (!string.IsNullOrEmpty(_yomitanId))
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(word)}");
            else
                ShowYomitanHint();

            if (SharedWebViewEnv.Config.AutoWebSearchOnLookup)
                WebPane.CoreWebView2.Navigate(BuildEngineUrl(_currentEngine, word));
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